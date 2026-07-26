using System.Collections;
using Game.Cats;
using Game.Cats.Animation;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Shop
{
    /// <summary>
    /// 游戏场景中的消耗品入口。玩家点击按钮后对所有仍在场的猫生效，
    /// 并在效果成功应用后消耗一个对应道具。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InventoryHUDController : MonoBehaviour
    {
        [Header("界面显隐")]
        [SerializeField, Tooltip("控制整个物品 HUD 的 CanvasGroup")]
        private CanvasGroup inventoryHudCanvasGroup;
        [SerializeField, Tooltip("场景中的拍照镜头控制器")]
        private PhotoCameraController photoCameraController;
        [SerializeField, Tooltip("游戏场景中的商店控制器")]
        private ShopController shopController;

        [Header("猫粮")]
        [SerializeField] private Button useCatFoodButton;
        [SerializeField] private Text catFoodCountText;
        [SerializeField, Range(0f, 1f)] private float alertReductionRatio = 0.3f;
        [SerializeField, Min(0f)] private float alertSlowDuration = 8f;
        [SerializeField, Range(0f, 1f)] private float alertGrowthMultiplier = 0.5f;

        [Header("猫薄荷糖")]
        [SerializeField] private Button useCatnipButton;
        [SerializeField] private Text catnipCountText;
        [SerializeField, Min(0f)] private float catnipDuration = 15f;
        [SerializeField, Min(1f)] private float specialActionChanceMultiplier = 3f;

        [Header("使用反馈")]
        [SerializeField] private Text feedbackText;
        [SerializeField, Min(0f)] private float feedbackDuration = 1.5f;
        [SerializeField] private string noItemText = "这个道具已经用完了。";
        [SerializeField] private string noCatText = "现在没有可以受到影响的小猫。";
        [SerializeField] private string catFoodUsedText = "猫粮的香味让小猫们放松了下来。";
        [SerializeField] private string catnipUsedText = "空气里充满了猫薄荷的味道！";

        private Coroutine feedbackCoroutine;
        private PlayerProgressService progress;
        private bool isPhotoMode;
        private bool isShopOpen;

        private void Awake()
        {
            if (inventoryHudCanvasGroup == null)
            {
                inventoryHudCanvasGroup =
                    GetComponent<CanvasGroup>();
            }

            if (inventoryHudCanvasGroup == null)
            {
                inventoryHudCanvasGroup =
                    gameObject.AddComponent<CanvasGroup>();
            }

            if (photoCameraController == null)
            {
                photoCameraController =
                    FindObjectOfType<PhotoCameraController>();
            }

            if (shopController == null)
            {
                shopController = FindObjectOfType<ShopController>();
            }
        }

        private void OnEnable()
        {
            progress = PlayerProgressService.Instance;
            progress.ProgressChanged += RefreshCounts;

            if (useCatFoodButton != null)
            {
                useCatFoodButton.onClick.AddListener(UseCatFood);
            }

            if (useCatnipButton != null)
            {
                useCatnipButton.onClick.AddListener(UseCatnip);
            }

            if (photoCameraController != null)
            {
                photoCameraController.PhotoModeChanged +=
                    HandlePhotoModeChanged;
                isPhotoMode = photoCameraController.IsPhotoMode;
            }

            if (shopController != null)
            {
                shopController.ShopVisibilityChanged +=
                    HandleShopVisibilityChanged;
                isShopOpen = shopController.IsOpen;
            }

            RefreshCounts();
            RefreshHudVisibility();
        }

        private void OnDisable()
        {
            if (progress != null)
            {
                progress.ProgressChanged -= RefreshCounts;
            }

            if (useCatFoodButton != null)
            {
                useCatFoodButton.onClick.RemoveListener(UseCatFood);
            }

            if (useCatnipButton != null)
            {
                useCatnipButton.onClick.RemoveListener(UseCatnip);
            }

            if (photoCameraController != null)
            {
                photoCameraController.PhotoModeChanged -=
                    HandlePhotoModeChanged;
            }

            if (shopController != null)
            {
                shopController.ShopVisibilityChanged -=
                    HandleShopVisibilityChanged;
            }

            if (feedbackCoroutine != null)
            {
                StopCoroutine(feedbackCoroutine);
                feedbackCoroutine = null;
            }
        }

        private void HandlePhotoModeChanged(bool enabled)
        {
            isPhotoMode = enabled;
            RefreshHudVisibility();
        }

        private void HandleShopVisibilityChanged(bool visible)
        {
            isShopOpen = visible;
            RefreshHudVisibility();
        }

        private void RefreshHudVisibility()
        {
            if (inventoryHudCanvasGroup == null)
            {
                return;
            }

            bool visible = !isPhotoMode && !isShopOpen;
            inventoryHudCanvasGroup.alpha = visible ? 1f : 0f;
            inventoryHudCanvasGroup.interactable = visible;
            inventoryHudCanvasGroup.blocksRaycasts = visible;
        }

        public void UseCatFood()
        {
            if (progress.GetOwnedCount(ShopItemId.CatFood) <= 0)
            {
                ShowFeedback(noItemText);
                return;
            }

            int affectedCount = 0;
            CatAlertController[] cats =
                FindObjectsOfType<CatAlertController>();
            foreach (CatAlertController cat in cats)
            {
                if (cat.ApplyCatFoodEffect(
                        alertReductionRatio,
                        alertSlowDuration,
                        alertGrowthMultiplier))
                {
                    affectedCount++;
                }
            }

            if (affectedCount == 0)
            {
                ShowFeedback(noCatText);
                return;
            }

            progress.TryConsume(ShopItemId.CatFood);
            ShowFeedback(catFoodUsedText);
        }

        public void UseCatnip()
        {
            if (progress.GetOwnedCount(ShopItemId.CatnipCandy) <= 0)
            {
                ShowFeedback(noItemText);
                return;
            }

            int affectedCount = 0;
            CatAnimationController[] cats =
                FindObjectsOfType<CatAnimationController>();
            foreach (CatAnimationController cat in cats)
            {
                if (cat.ApplyCatnipBoost(
                        catnipDuration,
                        specialActionChanceMultiplier))
                {
                    affectedCount++;
                }
            }

            if (affectedCount == 0)
            {
                ShowFeedback(noCatText);
                return;
            }

            progress.TryConsume(ShopItemId.CatnipCandy);
            ShowFeedback(catnipUsedText);
        }

        private void RefreshCounts()
        {
            int catFoodCount =
                progress.GetOwnedCount(ShopItemId.CatFood);
            int catnipCount =
                progress.GetOwnedCount(ShopItemId.CatnipCandy);

            if (catFoodCountText != null)
            {
                catFoodCountText.text = catFoodCount.ToString();
            }

            if (catnipCountText != null)
            {
                catnipCountText.text = catnipCount.ToString();
            }

            if (useCatFoodButton != null)
            {
                useCatFoodButton.interactable = catFoodCount > 0;
            }

            if (useCatnipButton != null)
            {
                useCatnipButton.interactable = catnipCount > 0;
            }
        }

        private void ShowFeedback(string message)
        {
            if (feedbackText == null)
            {
                return;
            }

            if (feedbackCoroutine != null)
            {
                StopCoroutine(feedbackCoroutine);
            }

            feedbackText.text = message ?? string.Empty;
            feedbackText.gameObject.SetActive(true);
            feedbackCoroutine =
                StartCoroutine(HideFeedbackAfterDelay());
        }

        private IEnumerator HideFeedbackAfterDelay()
        {
            if (feedbackDuration > 0f)
            {
                yield return new WaitForSecondsRealtime(
                    feedbackDuration);
            }

            feedbackText.gameObject.SetActive(false);
            feedbackCoroutine = null;
        }

        private void OnValidate()
        {
            alertReductionRatio = Mathf.Clamp01(alertReductionRatio);
            alertSlowDuration = Mathf.Max(0f, alertSlowDuration);
            alertGrowthMultiplier =
                Mathf.Clamp01(alertGrowthMultiplier);
            catnipDuration = Mathf.Max(0f, catnipDuration);
            specialActionChanceMultiplier = Mathf.Max(
                1f,
                specialActionChanceMultiplier);
            feedbackDuration = Mathf.Max(0f, feedbackDuration);
        }
    }
}
