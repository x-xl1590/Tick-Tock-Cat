using UnityEngine;
using TMPro;
using Game.Cats;
using Game.Audio;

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
        private string fleeText = "!";

        private RectTransform textRect;
        private Canvas targetCanvas;
        private Vector3 originalLocalScale;  // 记录初始缩放
        private bool hasSavedSorting;
        private bool originalOverrideSorting;
        private int originalSortingLayerId;
        private int originalSortingOrder;
        private int lastTickSecond = int.MinValue;
        private bool hasPlayedTimerZero;
        private bool hasPlayedTimeout;

        private void Awake()
        {
            if (alertController == null)
            {
                alertController = GetComponentInParent<CatAlertController>();
            }

            if (catController == null)
            {
                catController = GetComponentInParent<CatController>();
            }

            if (countdownText == null)
            {
                countdownText = GetComponentInChildren<TMP_Text>(true);
            }

            targetCanvas = GetComponent<Canvas>();
            if (targetCanvas == null)
            {
                targetCanvas = GetComponentInParent<Canvas>();
            }

            if (countdownText != null)
            {
                textRect = countdownText.rectTransform;
                originalLocalScale = textRect.localScale;  // 保存原始缩放
            }
        }

        private void OnEnable()
        {
            lastTickSecond = int.MinValue;
            hasPlayedTimerZero = false;
            hasPlayedTimeout = false;

            if (alertController != null)
            {
                alertController.AlertChanged += HandleAlertChanged;
                alertController.AlertMaxed += HandleAlertMaxed;
            }

            if (catController != null)
            {
                catController.StateChanged += HandleCatStateChanged;
            }
        }

        private void OnDisable()
        {
            if (alertController != null)
            {
                alertController.AlertChanged -= HandleAlertChanged;
                alertController.AlertMaxed -= HandleAlertMaxed;
            }

            if (catController != null)
            {
                catController.StateChanged -= HandleCatStateChanged;
            }

            RestoreEntranceSorting();
        }

        /// <summary>
        /// 入场期间让倒计时 Canvas 与猫一起切换到栅栏后的排序。
        /// 原有 Canvas 排序会被保存，猫到达出生点上方后再恢复。
        /// </summary>
        public void ApplyEntranceHiddenSorting(
            int sortingLayerId,
            int sortingOrder)
        {
            if (targetCanvas == null)
            {
                return;
            }

            if (!hasSavedSorting)
            {
                originalOverrideSorting = targetCanvas.overrideSorting;
                originalSortingLayerId = targetCanvas.sortingLayerID;
                originalSortingOrder = targetCanvas.sortingOrder;
                hasSavedSorting = true;
            }

            targetCanvas.overrideSorting = true;
            targetCanvas.sortingLayerID = sortingLayerId;
            targetCanvas.sortingOrder = sortingOrder;
        }

        /// <summary>
        /// 恢复倒计时 Canvas 在预制体中原本的排序设置。
        /// </summary>
        public void RestoreEntranceSorting()
        {
            if (targetCanvas == null || !hasSavedSorting)
            {
                return;
            }

            targetCanvas.overrideSorting = originalOverrideSorting;
            targetCanvas.sortingLayerID = originalSortingLayerId;
            targetCanvas.sortingOrder = originalSortingOrder;
            hasSavedSorting = false;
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

        // 根据警惕值变化刷新显示，并在整数秒边界播放滴答。
        private void HandleAlertChanged(float currentAlert, float maxAlert)
        {
            if (catController == null || !catController.IsInitialized || countdownText == null)
                return;

            float alertRemaining = maxAlert - currentAlert;
            float increaseRate =
                alertController.CurrentNaturalGrowthRate;
            if (increaseRate <= 0f)
            {
                countdownText.text = "∞";
                countdownText.color = Color.white;
                return;
            }

            float timeRemainingSeconds =
                alertRemaining / increaseRate;

            countdownText.text = $"{timeRemainingSeconds:F1}s";
            PlayCountdownTick(timeRemainingSeconds);

            if (timeRemainingSeconds <= 3f)
                countdownText.color = Color.red;
            else
                countdownText.color = Color.white;
        }

        private void HandleAlertMaxed()
        {
            if (countdownText != null)
            {
                countdownText.text =
                    string.IsNullOrWhiteSpace(fleeText)
                        ? "!"
                        : fleeText;
                countdownText.color = Color.red;
            }

            if (!hasPlayedTimerZero)
            {
                hasPlayedTimerZero = true;
                AudioManager.Instance.PlayAtPosition(
                    AudioCueId.TimerZero,
                    transform.position);
            }
        }

        private void PlayCountdownTick(float timeRemainingSeconds)
        {
            int displayedSecond = Mathf.CeilToInt(
                Mathf.Max(0f, timeRemainingSeconds));
            if (displayedSecond <= 0 || displayedSecond == lastTickSecond)
            {
                return;
            }

            lastTickSecond = displayedSecond;
            AudioCueId cue = displayedSecond <= 3
                ? AudioCueId.UrgentClockTick
                : AudioCueId.ClockTick;
            AudioManager.Instance.PlayAtPosition(cue, transform.position);
        }

        private void HandleCatStateChanged(
            CatStateType previousState,
            CatStateType nextState)
        {
            if (nextState != CatStateType.Fleeing || hasPlayedTimeout)
            {
                return;
            }

            hasPlayedTimeout = true;
            AudioManager.Instance.PlayAtPosition(
                AudioCueId.TimeoutMiss,
                transform.position);
        }
    }
}
