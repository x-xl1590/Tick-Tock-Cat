using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.Shop
{
    /// <summary>
    /// 控制商店开关、暂停、购买和商人对话反馈。
    /// 可以在开始场景与游戏场景分别配置一套相同的 UI。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShopController : MonoBehaviour
    {
        [Header("商店开关")]
        [SerializeField, Tooltip("场景中的商店按钮")]
        private Button openShopButton;

        [SerializeField, Tooltip("整个商店界面的根节点")]
        private GameObject shopPanelRoot;

        [SerializeField, Tooltip("商店界面的关闭按钮")]
        private Button closeShopButton;

        [Header("商店信息")]
        [SerializeField, Tooltip("显示玩家当前可消费分数")]
        private Text scoreBalanceText;

        [SerializeField, Tooltip("四个商品 UI 槽位")]
        private ShopItemView[] itemViews;

        [Header("商人对话")]
        [SerializeField] private Text merchantDialogueText;
        [SerializeField] private Image merchantExpressionImage;
        [SerializeField, TextArea(2, 4)] private string defaultDialogue =
            "欢迎光临！拿照片分数来，我这里什么好东西都有。";
        [SerializeField] private Sprite defaultExpression;

        [SerializeField, TextArea(2, 4)] private string successDialogue =
            "成交！这东西现在归你了。";
        [SerializeField] private Sprite successExpression;

        [SerializeField, TextArea(2, 4)] private string insufficientDialogue =
            "分数不够哦。先去拍几张真正的好照片吧！";
        [SerializeField] private Sprite insufficientExpression;

        [SerializeField, TextArea(2, 4)] private string alreadyOwnedDialogue =
            "这个你已经买过啦，我可不能收你两次钱。";
        [SerializeField] private Sprite alreadyOwnedExpression;

        [SerializeField, Min(0f), Tooltip("购买反馈停留时间，商店暂停时也会正常计时")]
        private float feedbackDuration = 1.5f;

        [Header("可选事件")]
        [SerializeField] private UnityEvent shopOpened;
        [SerializeField] private UnityEvent shopClosed;

        private ShopItemView hoveredItem;
        private Coroutine feedbackCoroutine;
        private PlayerProgressService progress;
        private float previousTimeScale = 1f;
        private bool isOpen;

        public bool IsOpen => isOpen;
        public event Action<bool> ShopVisibilityChanged;

        private void OnEnable()
        {
            if (openShopButton != null)
            {
                openShopButton.onClick.AddListener(OpenShop);
            }

            if (closeShopButton != null)
            {
                closeShopButton.onClick.AddListener(CloseShop);
            }

            if (itemViews != null)
            {
                foreach (ShopItemView itemView in itemViews)
                {
                    if (itemView != null)
                    {
                        itemView.Bind(
                            HandlePurchaseRequested,
                            HandleHoverEntered,
                            HandleHoverExited);
                    }
                }
            }

            progress = PlayerProgressService.Instance;
            progress.ProgressChanged += RefreshShop;
        }

        private void Start()
        {
            SetPanelVisible(false);
            RefreshShop();
        }

        private void OnDisable()
        {
            if (openShopButton != null)
            {
                openShopButton.onClick.RemoveListener(OpenShop);
            }

            if (closeShopButton != null)
            {
                closeShopButton.onClick.RemoveListener(CloseShop);
            }

            if (itemViews != null)
            {
                foreach (ShopItemView itemView in itemViews)
                {
                    if (itemView != null)
                    {
                        itemView.Unbind();
                    }
                }
            }

            if (progress != null)
            {
                progress.ProgressChanged -=
                    RefreshShop;
            }

            StopFeedback();
            if (isOpen)
            {
                Time.timeScale = previousTimeScale;
                isOpen = false;
                ShopVisibilityChanged?.Invoke(false);
            }
        }

        public void OpenShop()
        {
            if (isOpen || Time.timeScale <= 0f)
            {
                return;
            }

            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            isOpen = true;
            hoveredItem = null;

            SetPanelVisible(true);
            RefreshShop();
            ShowMerchant(defaultDialogue, defaultExpression);
            ShopVisibilityChanged?.Invoke(true);
            shopOpened?.Invoke();
        }

        public void CloseShop()
        {
            if (!isOpen)
            {
                SetPanelVisible(false);
                return;
            }

            StopFeedback();
            hoveredItem = null;
            isOpen = false;
            Time.timeScale = previousTimeScale;
            SetPanelVisible(false);
            ShopVisibilityChanged?.Invoke(false);
            shopClosed?.Invoke();
        }

        private void HandlePurchaseRequested(ShopItemView itemView)
        {
            if (!isOpen || itemView == null)
            {
                return;
            }

            ShopItemDefinition definition = itemView.Definition;
            PurchaseResult result =
                progress.TryPurchase(definition);

            switch (result)
            {
                case PurchaseResult.Success:
                    string successText =
                        definition != null &&
                        !string.IsNullOrWhiteSpace(
                            definition.PurchaseSuccessDialogue)
                            ? definition.PurchaseSuccessDialogue
                            : successDialogue;
                    Sprite successSprite =
                        definition != null &&
                        definition.PurchaseSuccessMerchantSprite != null
                            ? definition.PurchaseSuccessMerchantSprite
                            : successExpression;
                    ShowTemporaryFeedback(
                        successText,
                        successSprite);
                    break;
                case PurchaseResult.InsufficientScore:
                    ShowTemporaryFeedback(
                        insufficientDialogue,
                        insufficientExpression);
                    break;
                case PurchaseResult.AlreadyOwned:
                    ShowTemporaryFeedback(
                        alreadyOwnedDialogue,
                        alreadyOwnedExpression);
                    break;
                default:
                    ShowTemporaryFeedback(
                        "这个商品还没有配置好。",
                        insufficientExpression);
                    break;
            }

            RefreshShop();
        }

        private void HandleHoverEntered(ShopItemView itemView)
        {
            hoveredItem = itemView;
            if (feedbackCoroutine == null)
            {
                ShowHoveredItemOrDefault();
            }
        }

        private void HandleHoverExited(ShopItemView itemView)
        {
            if (hoveredItem == itemView)
            {
                hoveredItem = null;
            }

            if (feedbackCoroutine == null)
            {
                ShowHoveredItemOrDefault();
            }
        }

        private void ShowHoveredItemOrDefault()
        {
            ShopItemDefinition definition =
                hoveredItem == null ? null : hoveredItem.Definition;
            if (definition == null)
            {
                ShowMerchant(defaultDialogue, defaultExpression);
                return;
            }

            string dialogue =
                string.IsNullOrWhiteSpace(definition.HoverDialogue)
                    ? definition.Description
                    : definition.HoverDialogue;
            Sprite expression =
                definition.HoverMerchantSprite != null
                    ? definition.HoverMerchantSprite
                    : defaultExpression;
            ShowMerchant(dialogue, expression);
        }

        private void ShowTemporaryFeedback(
            string dialogue,
            Sprite expression)
        {
            StopFeedback();
            ShowMerchant(dialogue, expression);
            feedbackCoroutine = StartCoroutine(
                RestoreMerchantAfterDelay());
        }

        private IEnumerator RestoreMerchantAfterDelay()
        {
            if (feedbackDuration > 0f)
            {
                yield return new WaitForSecondsRealtime(
                    feedbackDuration);
            }

            feedbackCoroutine = null;
            ShowHoveredItemOrDefault();
        }

        private void StopFeedback()
        {
            if (feedbackCoroutine == null)
            {
                return;
            }

            StopCoroutine(feedbackCoroutine);
            feedbackCoroutine = null;
        }

        private void ShowMerchant(
            string dialogue,
            Sprite expression)
        {
            if (merchantDialogueText != null)
            {
                merchantDialogueText.text = dialogue ?? string.Empty;
            }

            if (merchantExpressionImage != null)
            {
                merchantExpressionImage.sprite = expression;
                merchantExpressionImage.enabled = expression != null;
            }
        }

        private void RefreshShop()
        {
            if (scoreBalanceText != null)
            {
                scoreBalanceText.text =
                    progress.ScoreBalance.ToString();
            }

            if (itemViews == null)
            {
                return;
            }

            foreach (ShopItemView itemView in itemViews)
            {
                if (itemView != null)
                {
                    itemView.Refresh();
                }
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (shopPanelRoot != null &&
                shopPanelRoot.activeSelf != visible)
            {
                shopPanelRoot.SetActive(visible);
            }
        }

        private void OnValidate()
        {
            feedbackDuration = Mathf.Max(0f, feedbackDuration);
        }
    }
}
