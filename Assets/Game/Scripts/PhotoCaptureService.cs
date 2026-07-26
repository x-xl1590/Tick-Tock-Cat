using Game.Photography;
using Game.Shop;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[RequireComponent(typeof(PhotoCameraController))]
public sealed class PhotoCaptureService : MonoBehaviour
{
    [Header("Image")]
    [SerializeField, Range(1, 4)] private int resolutionScale = 1;

    [Header("File")]
    [SerializeField] private string photoFolderName = "Photos";
    [SerializeField] private string fileNamePrefix = "Photo";
    [SerializeField] private bool logSavedPath = true;

    [Header("近距离受惊")]
    [SerializeField, Range(0f, 1f), Tooltip(
        "镜头接近程度达到该值时，拍摄正在行走的猫会触发受惊并逃离。")]
    private float scareProximityThreshold = 0.95f;

    private Camera photoCamera;
    private PhotoCameraController cameraController;
    private bool isCapturing;

    public bool IsCapturing => isCapturing;
    public string LastSavedPhotoPath { get; private set; }
    public string PhotoDirectory =>
        Path.Combine(Application.persistentDataPath, SanitizePathPart(photoFolderName, "Photos"));

    /// <summary>
    /// 拍照完成后提供 PNG 路径和本次拍摄上下文。
    /// </summary>
    public event Action<string, PhotoContext> PhotoCompleted;

    /// <summary>
    /// 一次有效拍摄开始时触发。正在保存上一张照片时重复按键不会触发。
    /// </summary>
    public event Action PhotoStarted;

    public event Action<Exception> PhotoSaveFailed;

    private void Awake()
    {
        photoCamera = GetComponent<Camera>();
        cameraController = GetComponent<PhotoCameraController>();
    }

    private void OnEnable()
    {
        cameraController.PhotoRequested += CapturePhoto;
    }

    private void OnDisable()
    {
        cameraController.PhotoRequested -= CapturePhoto;
    }

    public void CapturePhoto()
    {
        if (!isActiveAndEnabled || isCapturing)
        {
            return;
        }

        DateTime capturedAt = DateTime.Now;
        HashSet<CatController> scaredCats =
            TriggerCloseRangeScares();
        PhotoStarted?.Invoke();
        StartCoroutine(CaptureAtEndOfFrame(
            capturedAt,
            scaredCats));
    }

    private HashSet<CatController> TriggerCloseRangeScares()
    {
        HashSet<CatController> scaredCats =
            new HashSet<CatController>();
        if (cameraController.CameraProximity01 <
            scareProximityThreshold)
        {
            return scaredCats;
        }

        PhotoContext previewContext =
            PhotoDetector.AnalyzeScene(photoCamera);
        foreach (PhotographedCat photographedCat in
                 previewContext.CatsInFrame)
        {
            if (photographedCat.CurrentState ==
                    CatStateType.Walking &&
                photographedCat.ActionTag == "Walk" &&
                photographedCat.Cat.TryTriggerCloseRangeScare())
            {
                scaredCats.Add(photographedCat.Cat);
            }
        }

        return scaredCats;
    }

    private IEnumerator CaptureAtEndOfFrame(
        DateTime capturedAt,
        HashSet<CatController> scaredCats)
    {
        isCapturing = true;

        // 等待本帧的移动和动画更新结束，确保截图与记录的猫咪状态属于同一时刻。
        yield return new WaitForEndOfFrame();

        RenderTexture temporaryTarget = null;
        Texture2D photoTexture = null;
        RenderTexture previousActiveTarget = RenderTexture.active;
        RenderTexture previousCameraTarget = photoCamera.targetTexture;

        try
        {
            int safeScale = Mathf.Clamp(resolutionScale, 1, 4);
            int width = Mathf.Max(1, Screen.width) * safeScale;
            int height = Mathf.Max(1, Screen.height) * safeScale;

            temporaryTarget = RenderTexture.GetTemporary(
                width,
                height,
                24,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default);

            photoCamera.targetTexture = temporaryTarget;
            photoCamera.Render();

            RenderTexture.active = temporaryTarget;
            photoTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
            photoTexture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            photoTexture.Apply(false, false);
            // 在写入照片前记录快门时刻的猫咪状态。
            PhotoContext photoContext = PhotoDetector.AnalyzeScene(photoCamera);
            ApplyScareCaptureOverrides(
                photoContext,
                scaredCats);
            photoContext.CaptureTime = capturedAt;

            // PNG 与同名 JSON 放在同一目录，方便相册一起读取。
            Directory.CreateDirectory(PhotoDirectory);
            string filePath = CreateUniquePhotoPath(capturedAt);
            File.WriteAllBytes(filePath, photoTexture.EncodeToPNG());

            PhotoRecord record =
                PhotoScoringService.CreateRecord(filePath, photoContext);
            photoContext.Record = record;
            PhotoRecordStorage.Save(filePath, record);
            // 只在新照片成功保存时入账，不追溯相册中的旧照片。
            PlayerProgressService.Instance.AddPhotoScore(
                record.totalScore);

            LastSavedPhotoPath = filePath;
            if (logSavedPath) Debug.Log($"Photo saved to: {filePath}", this);

            // 把路径和拍摄结果一起交给结算窗口。
            PhotoCompleted?.Invoke(filePath, photoContext);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
            PhotoSaveFailed?.Invoke(exception);
        }
        finally
        {
            photoCamera.targetTexture = previousCameraTarget;
            RenderTexture.active = previousActiveTarget;

            if (photoTexture != null)
            {
                Destroy(photoTexture);
            }

            if (temporaryTarget != null)
            {
                RenderTexture.ReleaseTemporary(temporaryTarget);
            }

            isCapturing = false;
        }
    }

    private static void ApplyScareCaptureOverrides(
        PhotoContext photoContext,
        HashSet<CatController> scaredCats)
    {
        if (scaredCats == null || scaredCats.Count == 0)
        {
            return;
        }

        foreach (PhotographedCat photographedCat in
                 photoContext.CatsInFrame)
        {
            if (!scaredCats.Contains(photographedCat.Cat))
            {
                continue;
            }

            // 本次快门是受惊的直接原因，因此固定记录为逃跑且不得分。
            photographedCat.CurrentState = CatStateType.Fleeing;
            photographedCat.ActionTag = "Scare";
            photographedCat.ScoreMultiplier = 0f;
        }
    }

    private string CreateUniquePhotoPath(DateTime capturedAt)
    {
        string prefix = SanitizePathPart(fileNamePrefix, "Photo");
        string timestamp = capturedAt.ToString("yyyyMMdd_HHmmss_fff");
        string filePath = Path.Combine(PhotoDirectory, $"{prefix}_{timestamp}.png");
        int suffix = 1;

        while (File.Exists(filePath))
        {
            filePath = Path.Combine(PhotoDirectory, $"{prefix}_{timestamp}_{suffix}.png");
            suffix++;
        }

        return filePath;
    }

    private static string SanitizePathPart(string value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        string sanitized = value.Trim();
        foreach (char invalidCharacter in Path.GetInvalidFileNameChars())
        {
            sanitized = sanitized.Replace(invalidCharacter, '_');
        }

        return string.IsNullOrWhiteSpace(sanitized) ? fallback : sanitized;
    }
}
