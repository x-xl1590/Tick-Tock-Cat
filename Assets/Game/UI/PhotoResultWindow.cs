using System.IO;
using Game.Photography;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.UI
{
    [DisallowMultipleComponent]
    public sealed class PhotoResultWindow : MonoBehaviour
    {
        [Header("核心引用")]
        [SerializeField, Tooltip("场景中的拍照服务模块")]
        private PhotoCaptureService captureService;

        [SerializeField, Tooltip("整个结算界面的根节点")]
        private GameObject uiRoot;

        [SerializeField, Tooltip("显示刚拍摄照片的 Image")]
        private Image photoPreview;

        [SerializeField, Tooltip("关闭或继续按钮")]
        private Button continueButton;

        [Header("结算文本槽位")]
        [FormerlySerializedAs("evaluationText")]
        [SerializeField, Tooltip("结算标题，例如“精彩抓拍”")]
        private Text resultTitleText;

        [SerializeField, Tooltip("拍摄日期和时间")]
        private Text captureTimeText;

        [SerializeField, Tooltip("照片中所有小猫名称")]
        private Text catNameText;

        [SerializeField, Tooltip("照片中所有小猫状态")]
        private Text catStateText;

        [SerializeField, Tooltip("整张照片总得分")]
        private Text scoreText;

        [SerializeField, Tooltip("照片评级")]
        private Text ratingText;

        private Texture2D temporaryTexture;

        private void OnEnable()
        {
            if (captureService != null)
            {
                captureService.PhotoCompleted += ShowResult;
            }

            if (continueButton != null)
            {
                continueButton.onClick.AddListener(CloseWindow);
            }

            if (uiRoot != null)
            {
                uiRoot.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (captureService != null)
            {
                captureService.PhotoCompleted -= ShowResult;
            }

            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(CloseWindow);
            }
        }

        private void ShowResult(string filePath, PhotoContext context)
        {
            Time.timeScale = 0f;
            if (uiRoot != null)
            {
                uiRoot.SetActive(true);
            }

            LoadAndDisplayImage(filePath);

            PhotoRecord record = context.Record;
            if (record == null)
            {
                record = PhotoScoringService.CreateRecord(filePath, context);
            }

            DisplayRecord(record);
        }

        private void DisplayRecord(PhotoRecord record)
        {
            int catCount = record.cats == null ? 0 : record.cats.Count;
            string title;
            if (catCount == 0)
            {
                title = "什么都没拍到……";
            }
            else if (ContainsAction(record, "PerfectMoment"))
            {
                title = "完美瞬间！";
            }
            else if (AllCatsAreBlurred(record))
            {
                title = "拍到了模糊身影……";
            }
            else
            {
                title = catCount == 1
                    ? "精彩抓拍！"
                    : $"精彩合影！拍到了 {catCount} 只小猫";
            }

            SetText(resultTitleText, title);
            SetText(captureTimeText, PhotoRecordFormatter.FormatCaptureTime(record));
            SetText(catNameText, PhotoRecordFormatter.FormatCatNames(record));
            SetText(catStateText, PhotoRecordFormatter.FormatStates(record));
            SetText(scoreText, record.totalScore.ToString());
            SetText(ratingText, record.rating);
        }

        private static bool ContainsAction(PhotoRecord record, string action)
        {
            foreach (PhotoCatRecord cat in record.cats)
            {
                if (cat.action == action)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool AllCatsAreBlurred(PhotoRecord record)
        {
            foreach (PhotoCatRecord cat in record.cats)
            {
                if (!cat.isBlurred)
                {
                    return false;
                }
            }

            return record.cats.Count > 0;
        }

        private void LoadAndDisplayImage(string filePath)
        {
            if (photoPreview == null || !File.Exists(filePath))
            {
                return;
            }

            ReleaseLoadedImage();

            byte[] fileData = File.ReadAllBytes(filePath);
            temporaryTexture = new Texture2D(2, 2);
            temporaryTexture.LoadImage(fileData);
            photoPreview.sprite = Sprite.Create(
                temporaryTexture,
                new Rect(0f, 0f, temporaryTexture.width, temporaryTexture.height),
                new Vector2(0.5f, 0.5f));
        }

        private void CloseWindow()
        {
            if (uiRoot != null)
            {
                uiRoot.SetActive(false);
            }

            ReleaseLoadedImage();
            Time.timeScale = 1f;
        }

        private void ReleaseLoadedImage()
        {
            if (photoPreview != null && photoPreview.sprite != null)
            {
                Destroy(photoPreview.sprite);
                photoPreview.sprite = null;
            }

            if (temporaryTexture != null)
            {
                Destroy(temporaryTexture);
                temporaryTexture = null;
            }
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
            {
                target.text = value ?? string.Empty;
            }
        }
    }
}
