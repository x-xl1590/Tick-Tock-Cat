using System.IO;
using UnityEngine;

namespace Game.Album
{
    [DisallowMultipleComponent]
    public class AlbumController : MonoBehaviour
    {
        [Header("配置")]
        [SerializeField, Tooltip("必须与拍照场景中配置的文件夹名称完全一致")]
        private string photoFolderName = "Photos";

        [SerializeField, Tooltip("单张照片的 UI 预制体")]
        private AlbumItemView photoItemPrefab;

        [SerializeField, Tooltip("Scroll View 里的 Content 节点（挂载了 GridLayoutGroup）")]
        private Transform contentContainer;

        [SerializeField, Tooltip("当没有照片时显示的提示文字节点")]
        private GameObject emptyStatePrompt;

        private void OnEnable()
        {
            LoadAlbum();
        }

        private void LoadAlbum()
        {
            foreach (Transform child in contentContainer)
            {
                Destroy(child.gameObject);
            }
            // 1. 获取持久化数据路径
            string directory = Path.Combine(Application.persistentDataPath, photoFolderName);

            // 2. 检查文件夹是否存在
            if (!Directory.Exists(directory))
            {
                emptyStatePrompt.SetActive(true);
                return;
            }

            // 3. 获取所有 .png 结尾的文件路径
            string[] files = Directory.GetFiles(directory, "*.png");

            if (files.Length == 0)
            {
                emptyStatePrompt.SetActive(true);
                return;
            }

            emptyStatePrompt.SetActive(false);

            // 4. 倒序遍历文件（让最新拍的照片显示在相册最前面）
            for (int i = files.Length - 1; i >= 0; i--)
            {
                // 实例化预制体到 Content 节点下
                AlbumItemView itemView = Instantiate(photoItemPrefab, contentContainer);
                itemView.Setup(files[i]);
            }
        }

        /// <summary>
        /// 提供给 UI 按钮返回主场景的接口
        /// </summary>
        public void ReturnToGame()
        {
            // 这里替换成你的主场景名字
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainGameScene");
        }
    }
}