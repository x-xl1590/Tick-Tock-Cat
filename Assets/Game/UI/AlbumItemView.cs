using System.IO;
using Game.Photography;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Album
{
    [DisallowMultipleComponent]
    public sealed class AlbumItemView : MonoBehaviour
    {
        [Header("照片")]
        [SerializeField, Tooltip("照片缩略图")]
        private Image photoImage;

        [Header("相册文本槽位")]
        [SerializeField, Tooltip("拍摄日期和时间")]
        private Text captureTimeText;

        [SerializeField, Tooltip("照片中所有小猫名称")]
        private Text catNameText;

        [SerializeField, Tooltip("整张照片总得分")]
        private Text scoreText;

        [SerializeField, Tooltip("照片中所有小猫动作")]
        private Text actionText;

        private Texture2D loadedTexture;
        private Sprite generatedSprite;

        public void Setup(string filePath, PhotoRecord record)
        {
            if (!File.Exists(filePath))
            {
                return;
            }

            LoadThumbnail(filePath);
            DisplayRecord(record);
        }

        private void LoadThumbnail(string filePath)
        {
            byte[] fileData = File.ReadAllBytes(filePath);
            loadedTexture = new Texture2D(2, 2);
            loadedTexture.LoadImage(fileData);

            generatedSprite = Sprite.Create(
                loadedTexture,
                new Rect(0f, 0f, loadedTexture.width, loadedTexture.height),
                new Vector2(0.5f, 0.5f));

            if (photoImage != null)
            {
                photoImage.sprite = generatedSprite;
            }
        }

        private void DisplayRecord(PhotoRecord record)
        {
            SetText(captureTimeText, PhotoRecordFormatter.FormatCaptureTime(record));
            SetText(catNameText, PhotoRecordFormatter.FormatCatNames(record));
            SetText(scoreText, record == null ? "0" : record.totalScore.ToString());
            SetText(actionText, PhotoRecordFormatter.FormatActions(record));
        }

        private void OnDestroy()
        {
            if (photoImage != null)
            {
                photoImage.sprite = null;
            }

            if (generatedSprite != null)
            {
                Destroy(generatedSprite);
            }

            if (loadedTexture != null)
            {
                Destroy(loadedTexture);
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
