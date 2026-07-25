using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Game.Audio;

namespace Game.UI
{
    [DisallowMultipleComponent]
    public class MainMenuView : MonoBehaviour
    {
        [Header("主菜单按钮")]
        [SerializeField, Tooltip("开始游戏按钮（切换到游玩场景）")]
        private Button startButton;

        [SerializeField, Tooltip("打开相册按钮")]
        private Button albumButton;

        [SerializeField, Tooltip("退出游戏按钮")]
        private Button exitButton;

        [Header("相册面板控制")]
        [SerializeField, Tooltip("相册界面的根节点（Panel）")]
        private GameObject albumPanel;

        [SerializeField, Tooltip("相册界面里的关闭按钮")]
        private Button closeAlbumButton;

        [Header("场景配置")]
        [SerializeField, Tooltip("拍照/游戏主场景的名称")]
        private string gameSceneName = "MainGameScene";

        private void Start()
        {
            // 游戏启动时，确保相册面板是关闭的
            if (albumPanel != null)
            {
                albumPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            // 绑定按钮点击事件
            if (startButton != null) startButton.onClick.AddListener(OnStartGameClicked);
            if (albumButton != null) albumButton.onClick.AddListener(OnOpenAlbumClicked);
            if (exitButton != null) exitButton.onClick.AddListener(OnExitGameClicked);
            if (closeAlbumButton != null) closeAlbumButton.onClick.AddListener(OnCloseAlbumClicked);
        }

        private void OnDisable()
        {
            // 解绑事件，防止内存泄漏
            if (startButton != null) startButton.onClick.RemoveListener(OnStartGameClicked);
            if (albumButton != null) albumButton.onClick.RemoveListener(OnOpenAlbumClicked);
            if (exitButton != null) exitButton.onClick.RemoveListener(OnExitGameClicked);
            if (closeAlbumButton != null) closeAlbumButton.onClick.RemoveListener(OnCloseAlbumClicked);
        }

        private void OnStartGameClicked()
        {
            Debug.Log("[MainMenuView] 切换至游戏主场景...");
            SceneManager.LoadScene(gameSceneName);
        }

        private void OnOpenAlbumClicked()
        {
            // 显示相册面板
            if (albumPanel != null)
            {
                albumPanel.SetActive(true);
                AudioManager.Instance.PlayOneShot(AudioCueId.AlbumOpen);
                AudioManager.Instance.PlayLoop(AudioCueId.AlbumMusic);
            }
        }

        private void OnCloseAlbumClicked()
        {
            // 隐藏相册面板
            if (albumPanel != null)
            {
                albumPanel.SetActive(false);
                AudioManager.Instance.PlayLoop(AudioCueId.TitleMusic);
            }
        }

        private void OnExitGameClicked()
        {
            Debug.Log("[MainMenuView] 退出游戏。");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
