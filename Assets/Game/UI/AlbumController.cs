using System;
using System.IO;
using Game.Audio;
using Game.Photography;
using UnityEngine;

namespace Game.Album
{
    [DisallowMultipleComponent]
    public sealed class AlbumController : MonoBehaviour
    {
        [Header("配置")]
        [SerializeField, Tooltip("必须与拍照场景中的文件夹名称一致")]
        private string photoFolderName = "Photos";

        [SerializeField, Tooltip("单张照片的 UI 预制体")]
        private AlbumItemView photoItemPrefab;

        [SerializeField, Tooltip("Scroll View 的 Content 节点")]
        private Transform contentContainer;

        [SerializeField, Tooltip("没有照片时显示的提示节点")]
        private GameObject emptyStatePrompt;

        private void OnEnable()
        {
            LoadAlbum();
        }

        private void LoadAlbum()
        {
            if (contentContainer == null || photoItemPrefab == null)
            {
                Debug.LogWarning("[AlbumController] 缺少相册条目或 Content 引用。", this);
                return;
            }

            foreach (Transform child in contentContainer)
            {
                Destroy(child.gameObject);
            }

            string directory = Path.Combine(
                Application.persistentDataPath,
                photoFolderName);

            if (!Directory.Exists(directory))
            {
                SetEmptyState(true);
                return;
            }

            string[] files = Directory.GetFiles(directory, "*.png");
            if (files.Length == 0)
            {
                SetEmptyState(true);
                return;
            }

            SetEmptyState(false);
            Array.Sort(
                files,
                (left, right) =>
                    File.GetLastWriteTimeUtc(right)
                        .CompareTo(File.GetLastWriteTimeUtc(left)));

            foreach (string filePath in files)
            {
                PhotoRecord record;
                if (!PhotoRecordStorage.TryLoad(filePath, out record))
                {
                    record = PhotoRecordStorage.CreateLegacyFallback(filePath);
                }

                AlbumItemView itemView =
                    Instantiate(photoItemPrefab, contentContainer);
                itemView.Setup(filePath, record);

                // 兼容当前处于关闭状态的 PhotoItem 预制体。
                itemView.gameObject.SetActive(true);
            }

            // 相册条目目前同帧生成，只播放一次轻微的照片落位声。
            AudioManager.Instance.PlayDelayed(
                AudioCueId.AlbumPhotoReveal,
                0.15f);
        }

        private void SetEmptyState(bool visible)
        {
            if (emptyStatePrompt != null)
            {
                emptyStatePrompt.SetActive(visible);
            }
        }

        public void ReturnToGame()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainGameScene");
        }
    }
}
