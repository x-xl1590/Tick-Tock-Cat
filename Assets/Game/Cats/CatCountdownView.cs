using UnityEngine;
using TMPro;
using Game.Cats;

namespace Game.UI
{
    [DisallowMultipleComponent]
    public class CatCountdownView : MonoBehaviour
    {
        [Header("核心引用")]
        [SerializeField, Tooltip("拖入这只猫咪的 CatAlertController")]
        private CatAlertController alertController;

        [SerializeField, Tooltip("拖入这只猫咪的 CatController (用于读取配置)")]
        private CatController catController;

        [Header("UI 表现")]
        [SerializeField, Tooltip("用于显示时间的文本组件 (TextMeshPro)")]
        private TMP_Text countdownText;

        [SerializeField, Tooltip("倒计时结束时显示的文字")]
        private string fleeText = "逃跑中!";

        private RectTransform textRect;
        private Vector3 originalLocalScale;  // 记录初始缩放

        private void Awake()
        {
            if (countdownText != null)
            {
                textRect = countdownText.rectTransform;
                originalLocalScale = textRect.localScale;  // 保存原始缩放
            }
        }

        private void OnEnable()
        {
            if (alertController != null)
            {
                alertController.AlertChanged += HandleAlertChanged;
                alertController.AlertMaxed += HandleAlertMaxed;
            }
        }

        private void OnDisable()
        {
            if (alertController != null)
            {
                alertController.AlertChanged -= HandleAlertChanged;
                alertController.AlertMaxed -= HandleAlertMaxed;
            }
        }

        private void LateUpdate()
        {
            if (textRect == null) return;

            // 1. 强制文字不旋转
            textRect.rotation = Quaternion.identity;

            // 2. 只修正镜像：若父物体世界缩放某轴为负，则对应轴翻转本地缩放
            Vector3 parentSign = new Vector3(
                Mathf.Sign(transform.lossyScale.x),
                Mathf.Sign(transform.lossyScale.y),
                Mathf.Sign(transform.lossyScale.z)
            );

            textRect.localScale = new Vector3(
                originalLocalScale.x * parentSign.x,
                originalLocalScale.y * parentSign.y,
                originalLocalScale.z * parentSign.z
            );
        }

        // ---- 以下部分完全保留，无任何改动 ----
        private void HandleAlertChanged(float currentAlert, float maxAlert)
        {
            if (catController == null || !catController.IsInitialized || countdownText == null)
                return;

            float alertRemaining = maxAlert - currentAlert;
            float increaseRate = catController.Definition.AlertRecoveryRate;
            float timeRemainingSeconds = increaseRate > 0f ? alertRemaining / increaseRate : 0f;

            countdownText.text = $"{timeRemainingSeconds:F1}s";

            if (timeRemainingSeconds <= 3f)
                countdownText.color = Color.red;
            else
                countdownText.color = Color.white;
        }

        private void HandleAlertMaxed()
        {
            if (countdownText != null)
            {
                countdownText.text = fleeText;
                countdownText.color = Color.red;
            }
        }
    }
}