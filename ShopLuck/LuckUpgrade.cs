#if MELONLOADER
using Il2Cpp;
using Il2CppAssets.Scripts._Data.ShopItems;
using Il2CppAssets.Scripts.Inventory__Items__Pickups.Items;
using Il2CppAssets.Scripts.Inventory__Items__Pickups.Stats;
using Il2CppAssets.Scripts.Menu.Shop;
using Il2CppAssets.Scripts.Saves___Serialization.Progression.Achievements;
using Il2CppAssets.Scripts.Saves___Serialization.Progression.Unlocks;
using Il2CppAssets.Scripts.Saves___Serialization.SaveFiles;
using Il2CppAssets.Scripts.UI.Localization;
#else
using Assets.Scripts._Data.ShopItems;
using Assets.Scripts.Inventory__Items__Pickups.Items;
using Assets.Scripts.Inventory__Items__Pickups.Stats;
using Assets.Scripts.Menu.Shop;
using Assets.Scripts.Saves___Serialization.Progression.Achievements;
using Assets.Scripts.Saves___Serialization.Progression.Unlocks;
using Assets.Scripts.Saves___Serialization.SaveFiles;
using Assets.Scripts.UI.Localization;
#endif
using HarmonyLib;

namespace ShopLuck
{
    [HarmonyPatch]
    internal static class LuckUpgrade
    {
        static ShopWindow _window;
        static ShopItemData _luck;
        static MyAchievement _secondWeaponSlot;

        [HarmonyPostfix, HarmonyPatch(typeof(MainMenu), nameof(MainMenu.Start))]
        static void LoadUnlockRequirement()
        {
            var manager = DataManager.Instance;
            var weapons = manager.GetShopItemData(EShopItem.Weapons);
            _secondWeaponSlot = manager.GetAchievement(weapons.unlockRequirement.internalName + "2");
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ShopWindow), nameof(ShopWindow.Start))]
        static void Register(ShopWindow __instance)
        {
            if (_secondWeaponSlot == null)
                return;

            var items = DataManager.Instance.shopItems;
            var item = PrepareItem();
            _window = __instance;
            if (items.TryGetValue(item.eShopItem, out var existing) && existing == item)
                return;

            var id = Enum.GetValues<EShopItem>().Max() + 1;
            while (items.ContainsKey(id))
                id++;

            item.eShopItem = id;
            items[id] = item;
        }

        internal static ShopItemData PrepareItem()
        {
            if (_luck == null)
            {
                var manager = DataManager.Instance;
                _luck = UnityEngine.Object.Instantiate(manager.GetShopItemData(EShopItem.Silver));
                _luck.name = "ShopLuck";
                _luck.icon = manager.GetItem(EItem.Clover).GetIcon();
                _luck.sortingOrder = 1000;
                _luck.localizedName = LocalizationUtility.GetLocalizedStringReference("Stats", "Luck_NAME");
                _luck.canRefund = true;
                _luck.showInUnlocks = false;
            }

            _luck.unlockRequirement = _secondWeaponSlot;
            _luck.maxLevel = Options.Levels.Value;
            _luck.price = Options.Price.Value;
            _luck.linearIncrease = Options.Increase.Value;
            _luck.exponentialMultiplier = 1f + Options.Growth.Value / 100f;
            _luck.value = BonusPercent(1) / 100f;
            return _luck;
        }

        internal static void Refresh()
        {
            if (_window == null || _window.shopContainers == null)
                return;

            foreach (var row in _window.shopContainers)
            {
                if (!IsLuck(row.data))
                    continue;

                row.Set(PrepareItem());
                if (_window.currentContainer == row)
                    _window.OnShopSelect(row);
                break;
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(MyAchievement), nameof(MyAchievement.GetDisplayName))]
        static void ShowMilestoneName(MyAchievement __instance, ref string __result)
        {
            if (__instance == _secondWeaponSlot)
                __result += " + " + LocalizationUtility.GetStatName(EStat.Luck);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(MyAchievement), nameof(MyAchievement.GetUnlockedString))]
        static void ShowQuestReward(MyAchievement __instance, ref string __result)
        {
            if (__instance != _secondWeaponSlot)
                return;

            var weapons = DataManager.Instance.GetShopItemData(EShopItem.Weapons);
            __result = $"<sprite name=unlock> {weapons.GetUnlockableTypeDisplayString()} - {__instance.GetDisplayName()}";
        }

        [HarmonyPostfix, HarmonyPatch(typeof(MyAchievements), nameof(MyAchievements.TryUnlock))]
        static void RefreshOnUnlock(string unlockName, bool __result)
        {
            if (__result && _secondWeaponSlot != null && unlockName == _secondWeaponSlot.internalName)
                Refresh();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ShopFooter), nameof(ShopFooter.Set))]
        static void ShowDescription(ShopFooter __instance, ShopContainer shopContainerClicked)
        {
            if (IsLuck(shopContainerClicked?.data))
                __instance.t_description.text = "Increase base Luck";
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ShopItemData), nameof(ShopItemData.GetLevel))]
        static bool GetLevel(ShopItemData __instance, ref int __result)
        {
            if (!IsLuck(__instance))
                return true;

            __result = GetPurchasedLevel();
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ShopItemData), nameof(ShopItemData.IsMaxLevel))]
        static bool IsMaxLevel(ShopItemData __instance, ref bool __result)
        {
            if (!IsLuck(__instance))
                return true;

            __result = __instance.GetLevel() >= __instance.GetMaxLevel();
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ShopItemData), nameof(ShopItemData.CanBuy))]
        static void CheckRequirement(ShopItemData __instance, ref bool __result)
        {
            if (__result && IsLuck(__instance))
                __result = Purchases.GetCurrent() != null && MyAchievements.IsUnlocked(__instance, out _);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ProgressionSaveFile), nameof(ProgressionSaveFile.PurchaseShopItem))]
        static bool Purchase(ProgressionSaveFile __instance, ShopItemData shopItemData, ref bool __result)
        {
            if (!IsLuck(shopItemData))
                return true;

            __result = shopItemData.CanBuy() && Purchases.GetCurrent()?.TryBuy(__instance, shopItemData.GetPrice()) == true;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ProgressionSaveFile), nameof(ProgressionSaveFile.RefundShopItem))]
        static bool Refund(ProgressionSaveFile __instance, ShopItemData shopItemData, ref bool __result)
        {
            if (!IsLuck(shopItemData))
                return true;

            __result = shopItemData.CanRefund() && Purchases.GetCurrent()?.TryRefund(__instance, shopItemData.GetRefundPrice()) == true;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(PlayerStatsNew), nameof(PlayerStatsNew.UpdateStat))]
        static void ApplyBonus(PlayerStatsNew __instance, EStat stat)
        {
            if (stat != EStat.Luck || __instance.ignoreShopItems)
                return;

            var inventory = __instance.playerInventory?.statInventory;
            if (inventory == null || inventory.movingStats.ContainsKey("ShopLuck"))
                return;

            var level = GetPurchasedLevel();
            if (level <= 0)
                return;

            inventory.ChangeMovingStat("ShopLuck", new StatModifier
            {
                stat = EStat.Luck,
                modifyType = EStatModifyType.Flat,
                modification = BonusPercent(level) / 100f
            });
        }

        static bool IsLuck(ShopItemData item)
        {
            return _luck != null && item == _luck;
        }

        static int GetPurchasedLevel()
        {
            return Purchases.GetCurrent()?.Level ?? 0;
        }

        internal static float BonusPercent(int level)
        {
            var levels = Options.Levels.Value;
            return Options.Maximum.Value * Math.Clamp(level, 0, levels) / (float)levels;
        }
    }
}