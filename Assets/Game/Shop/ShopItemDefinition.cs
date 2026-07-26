using UnityEngine;

namespace Game.Shop
{
    public enum ShopItemId
    {
        CatFood,
        CatnipCandy,
        Map,
        SuperLens
    }

    /// <summary>
    /// 单个商店商品的数据配置。UI 和购买逻辑只读取配置，
    /// 新增或调整商品时不需要修改商店核心脚本。
    /// </summary>
    [CreateAssetMenu(
        fileName = "New Shop Item",
        menuName = "Tick Tock Cat/商店/商品配置")]
    public sealed class ShopItemDefinition : ScriptableObject
    {
        [Header("商品信息")]
        [SerializeField] private ShopItemId itemId;
        [SerializeField] private string displayName = "未命名商品";
        [SerializeField, TextArea(2, 4)] private string description;
        [SerializeField, Min(0)] private int price = 100;
        [SerializeField] private Sprite icon;

        [Header("商人反馈")]
        [SerializeField, TextArea(2, 4), Tooltip("指针悬停该商品时显示")]
        private string hoverDialogue;

        [SerializeField, Tooltip("指针悬停该商品时显示的商人表情")]
        private Sprite hoverMerchantSprite;

        [SerializeField, TextArea(2, 4), Tooltip("成功购买该商品时显示")]
        private string purchaseSuccessDialogue;

        [SerializeField, Tooltip("成功购买该商品时显示的商人表情；不填则使用商店通用成功表情")]
        private Sprite purchaseSuccessMerchantSprite;

        [Header("特殊配置")]
        [SerializeField, Tooltip("地图解锁后对应的场景名称")]
        private string unlockedSceneName = "gameScenes";

        public ShopItemId ItemId => itemId;
        public string DisplayName => displayName;
        public string Description => description;
        public int Price => price;
        public Sprite Icon => icon;
        public string HoverDialogue => hoverDialogue;
        public Sprite HoverMerchantSprite => hoverMerchantSprite;
        public string PurchaseSuccessDialogue => purchaseSuccessDialogue;
        public Sprite PurchaseSuccessMerchantSprite =>
            purchaseSuccessMerchantSprite;
        public string UnlockedSceneName => unlockedSceneName;

        public bool IsStackable =>
            itemId == ShopItemId.CatFood ||
            itemId == ShopItemId.CatnipCandy;

        private void OnValidate()
        {
            displayName = string.IsNullOrWhiteSpace(displayName)
                ? "未命名商品"
                : displayName.Trim();
            price = Mathf.Max(0, price);
            unlockedSceneName = string.IsNullOrWhiteSpace(unlockedSceneName)
                ? "gameScenes"
                : unlockedSceneName.Trim();
        }
    }
}
