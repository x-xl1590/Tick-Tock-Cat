using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Shop
{
    /// <summary>
    /// 主界面中的新场景入口。地图购买后解锁；
    /// 场景尚未创建或未加入 Build Settings 时保持不可点击。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class UnlockedSceneButton : MonoBehaviour
    {
        [SerializeField] private string sceneName = "gameScenes";
        [SerializeField] private GameObject lockedVisual;
        [SerializeField] private GameObject unlockedVisual;
        [SerializeField, Tooltip("地图已买但场景尚未加入 Build Settings 时显示")]
        private GameObject sceneUnavailableVisual;

        private Button button;
        private PlayerProgressService progress;

        private void Awake()
        {
            button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            progress = PlayerProgressService.Instance;
            progress.ProgressChanged += Refresh;
            button.onClick.AddListener(LoadUnlockedScene);
            Refresh();
        }

        private void OnDisable()
        {
            if (progress != null)
            {
                progress.ProgressChanged -= Refresh;
            }

            button.onClick.RemoveListener(LoadUnlockedScene);
        }

        private void Refresh()
        {
            bool unlocked = progress.IsMapUnlocked;
            bool sceneAvailable =
                Application.CanStreamedLevelBeLoaded(sceneName);

            button.interactable = unlocked && sceneAvailable;
            SetActive(lockedVisual, !unlocked);
            SetActive(unlockedVisual, unlocked && sceneAvailable);
            SetActive(
                sceneUnavailableVisual,
                unlocked && !sceneAvailable);
        }

        private void LoadUnlockedScene()
        {
            if (!progress.IsMapUnlocked)
            {
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning(
                    $"地图已经解锁，但场景“{sceneName}”尚未加入 Build Settings。",
                    this);
                Refresh();
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        private static void SetActive(
            GameObject target,
            bool active)
        {
            if (target != null)
            {
                target.SetActive(active);
            }
        }

        private void OnValidate()
        {
            sceneName = string.IsNullOrWhiteSpace(sceneName)
                ? "gameScenes"
                : sceneName.Trim();
        }
    }
}
