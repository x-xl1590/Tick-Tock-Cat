using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ReturnToStartButton : MonoBehaviour
    {
        [SerializeField, Tooltip("点击按钮后进入的开始场景名称")]
        private string startSceneName = "Start Scene";

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            button.onClick.AddListener(ReturnToStartScene);
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(ReturnToStartScene);
        }

        private void ReturnToStartScene()
        {
            if (!Application.CanStreamedLevelBeLoaded(startSceneName))
            {
                Debug.LogError(
                    $"无法返回开始界面：场景“{startSceneName}”未加入 Build Settings。",
                    this);
                return;
            }

            // 防止从暂停状态返回后，开始界面仍保持 timeScale 为 0。
            Time.timeScale = 1f;
            SceneManager.LoadScene(startSceneName);
        }
    }
}
