using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Shop
{
    /// <summary>
    /// 单个商品的 UI 槽位。所有组件均由用户在 Inspector 中拖入，
    /// 本脚本不创建或调整任何排版。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShopItemView :
        MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        [Header("商品配置")]
        [SerializeField] private ShopItemDefinition definition;

        [Header("UI 组件")]
        [SerializeField] private Image iconImage;
        [SerializeField] private Text nameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text priceText;
        [SerializeField] private Text ownedCountText;
        [SerializeField] private Button purchaseButton;
        [SerializeField, Tooltip("一次性商品已经购买时显示")]
        private GameObject ownedVisual;

        private Action<ShopItemView> purchaseRequested;
        private Action<ShopItemView> hoverEntered;
        private Action<ShopItemView> hoverExited;

        public ShopItemDefinition Definition => definition;

        public void Bind(
            Action<ShopItemView> onPurchaseRequested,
            Action<ShopItemView> onHoverEntered,
            Action<ShopItemView> onHoverExited)
        {
            Unbind();
            purchaseRequested = onPurchaseRequested;
            hoverEntered = onHoverEntered;
            hoverExited = onHoverExited;

            if (purchaseButton != null)
            {
                purchaseButton.onClick.AddListener(
                    HandlePurchaseClicked);
            }

            Refresh();
        }

        public void Unbind()
        {
            if (purchaseButton != null)
            {
                purchaseButton.onClick.RemoveListener(
                    HandlePurchaseClicked);
            }

            purchaseRequested = null;
            hoverEntered = null;
            hoverExited = null;
        }

        public void Refresh()
        {
            if (definition == null)
            {
                SetText(nameText, "未配置商品");
                SetText(descriptionText, string.Empty);
                SetText(priceText, "-");
                SetText(ownedCountText, "-");
                if (purchaseButton != null)
                {
                    purchaseButton.interactable = false;
                }

                SetActive(ownedVisual, false);
                return;
            }

            if (iconImage != null)
            {
                iconImage.sprite = definition.Icon;
                iconImage.enabled = definition.Icon != null;
            }

            SetText(nameText, definition.DisplayName);
            SetText(descriptionText, definition.Description);
            SetText(priceText, definition.Price.ToString());

            int ownedCount =
                PlayerProgressService.Instance.GetOwnedCount(
                    definition.ItemId);
            SetText(
                ownedCountText,
                definition.IsStackable
                    ? $"{ownedCount}"
                    : ownedCount > 0
                        ? "已购买"
                        : "未购买");

            bool isPermanentOwned =
                !definition.IsStackable && ownedCount > 0;
            SetActive(ownedVisual, isPermanentOwned);

            // 一次性商品买过后仍允许点击，以显示商人的“已经买过”反馈。
            if (purchaseButton != null)
            {
                purchaseButton.interactable = true;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hoverEntered?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hoverExited?.Invoke(this);
        }

        private void HandlePurchaseClicked()
        {
            purchaseRequested?.Invoke(this);
        }

        private static void SetText(Text target, string value)
        {
            if (target != null)
            {
                target.text = value ?? string.Empty;
            }
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null)
            {
                target.SetActive(active);
            }
        }
    }
}
