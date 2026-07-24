using Game.Photography;
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Game.Photography;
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

    private Camera photoCamera;
    private PhotoCameraController cameraController;
    private bool isCapturing;

    public bool IsCapturing => isCapturing;
    public string LastSavedPhotoPath { get; private set; }
    public string PhotoDirectory =>
        Path.Combine(Application.persistentDataPath, SanitizePathPart(photoFolderName, "Photos"));

    /// <summary>
    /// Provides the saved PNG path for the future album system.
    /// </summary>
    public event Action<string, PhotoContext> PhotoCompleted;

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
        StartCoroutine(CaptureAtEndOfFrame(capturedAt));
    }

    private IEnumerator CaptureAtEndOfFrame(DateTime capturedAt)
    {
        isCapturing = true;

        // Wait until movement and animation for this frame have finished.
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
            // ================= 新增检测逻辑 =================
            PhotoContext photoContext = PhotoDetector.AnalyzeScene(photoCamera);

            // 2. 写入硬盘
            Directory.CreateDirectory(PhotoDirectory);
            string filePath = CreateUniquePhotoPath(capturedAt);
            File.WriteAllBytes(filePath, photoTexture.EncodeToPNG());

            LastSavedPhotoPath = filePath;
            if (logSavedPath) Debug.Log($"Photo saved to: {filePath}", this);

            // 3. 触发结算界面事件 (把路径和检测结果一起发出去)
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
