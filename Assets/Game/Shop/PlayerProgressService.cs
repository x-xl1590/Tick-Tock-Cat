using System;
using System.IO;
using UnityEngine;

namespace Game.Shop
{
    public enum PurchaseResult
    {
        Success,
        InsufficientScore,
        AlreadyOwned,
        InvalidItem
    }

    [Serializable]
    internal sealed class PlayerProgressData
    {
        public int scoreBalance;
        public int catFoodCount;
        public int catnipCandyCount;
        public bool mapUnlocked;
        public bool superLensUnlocked;
    }

    /// <summary>
    /// 永久保存玩家可消费分数、道具数量和一次性解锁状态。
    /// 相册中的照片分数保持不变，消费只影响钱包余额。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerProgressService : MonoBehaviour
    {
        private const string SaveFileName = "player_progress.json";

        private static PlayerProgressService instance;
        private PlayerProgressData data;

        public static PlayerProgressService Instance
        {
            get
            {
                EnsureInstance();
                return instance;
            }
        }

        public int ScoreBalance => data == null ? 0 : data.scoreBalance;
        public bool IsMapUnlocked => data != null && data.mapUnlocked;
        public bool IsSuperLensUnlocked =>
            data != null && data.superLensUnlocked;

        public event Action ProgressChanged;

        private string SavePath =>
            Path.Combine(Application.persistentDataPath, SaveFileName);

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstance()
        {
            if (instance != null)
            {
                return;
            }

            PlayerProgressService existing =
                FindObjectOfType<PlayerProgressService>();
            if (existing != null)
            {
                instance = existing;
                return;
            }

            GameObject serviceObject =
                new GameObject("PlayerProgressService");
            instance =
                serviceObject.AddComponent<PlayerProgressService>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        public void AddPhotoScore(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            long newBalance = (long)data.scoreBalance + amount;
            data.scoreBalance = (int)Math.Min(
                int.MaxValue,
                Math.Max(0L, newBalance));
            SaveAndNotify();
        }

        public int GetOwnedCount(ShopItemId itemId)
        {
            switch (itemId)
            {
                case ShopItemId.CatFood:
                    return data.catFoodCount;
                case ShopItemId.CatnipCandy:
                    return data.catnipCandyCount;
                case ShopItemId.Map:
                    return data.mapUnlocked ? 1 : 0;
                case ShopItemId.SuperLens:
                    return data.superLensUnlocked ? 1 : 0;
                default:
                    return 0;
            }
        }

        public bool IsOwned(ShopItemId itemId)
        {
            return GetOwnedCount(itemId) > 0;
        }

        public PurchaseResult TryPurchase(
            ShopItemDefinition definition)
        {
            if (definition == null)
            {
                return PurchaseResult.InvalidItem;
            }

            if (!Enum.IsDefined(
                    typeof(ShopItemId),
                    definition.ItemId))
            {
                return PurchaseResult.InvalidItem;
            }

            if (!definition.IsStackable &&
                IsOwned(definition.ItemId))
            {
                return PurchaseResult.AlreadyOwned;
            }

            if (data.scoreBalance < definition.Price)
            {
                return PurchaseResult.InsufficientScore;
            }

            data.scoreBalance -= definition.Price;
            switch (definition.ItemId)
            {
                case ShopItemId.CatFood:
                    data.catFoodCount++;
                    break;
                case ShopItemId.CatnipCandy:
                    data.catnipCandyCount++;
                    break;
                case ShopItemId.Map:
                    data.mapUnlocked = true;
                    break;
                case ShopItemId.SuperLens:
                    data.superLensUnlocked = true;
                    break;
                default:
                    return PurchaseResult.InvalidItem;
            }

            SaveAndNotify();
            return PurchaseResult.Success;
        }

        public bool TryConsume(ShopItemId itemId)
        {
            switch (itemId)
            {
                case ShopItemId.CatFood:
                    if (data.catFoodCount <= 0)
                    {
                        return false;
                    }

                    data.catFoodCount--;
                    break;
                case ShopItemId.CatnipCandy:
                    if (data.catnipCandyCount <= 0)
                    {
                        return false;
                    }

                    data.catnipCandyCount--;
                    break;
                default:
                    return false;
            }

            SaveAndNotify();
            return true;
        }

        private void Load()
        {
            data = new PlayerProgressData();
            if (!File.Exists(SavePath))
            {
                return;
            }

            try
            {
                PlayerProgressData loaded =
                    JsonUtility.FromJson<PlayerProgressData>(
                        File.ReadAllText(SavePath));
                if (loaded != null)
                {
                    data = loaded;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"玩家商店存档读取失败，将使用新存档。\n{exception.Message}",
                    this);
            }

            SanitizeData();
        }

        private void SaveAndNotify()
        {
            SanitizeData();

            try
            {
                File.WriteAllText(
                    SavePath,
                    JsonUtility.ToJson(data, true));
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"玩家商店存档写入失败：{SavePath}\n{exception.Message}",
                    this);
            }

            ProgressChanged?.Invoke();
        }

        private void SanitizeData()
        {
            data.scoreBalance = Mathf.Max(0, data.scoreBalance);
            data.catFoodCount = Mathf.Max(0, data.catFoodCount);
            data.catnipCandyCount =
                Mathf.Max(0, data.catnipCandyCount);
        }
    }
}
