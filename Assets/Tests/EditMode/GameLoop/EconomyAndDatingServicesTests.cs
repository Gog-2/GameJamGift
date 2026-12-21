using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.Player.Inventory;
using Script.Player.Inventory.Configs;
using Script.Player.Inventory.Services;
using UnityEngine;

namespace Script.GameLoop.Tests
{
    public sealed class EconomyAndDatingServicesTests
    {
        private static readonly FieldInfo ItemIdField = typeof(ItemConfigSO).GetField("_itemId", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ItemNameField = typeof(ItemConfigSO).GetField("_itemName", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ItemTypeField = typeof(ItemConfigSO).GetField("_itemType", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo PriceField = typeof(ItemConfigSO).GetField("_price", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo NewsHasDiscountField = typeof(DayNewsConfigSO).GetField("_hasDiscount", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo NewsDiscountTypeField = typeof(DayNewsConfigSO).GetField("_discountedItemType", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo NewsMultiplierField = typeof(DayNewsConfigSO).GetField("_priceMultiplier", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo UpgradeIdField = typeof(WorkUpgradeConfigSO).GetField("_upgradeId", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo UpgradeCostField = typeof(WorkUpgradeConfigSO).GetField("_cost", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo UpgradeDurationField = typeof(WorkUpgradeConfigSO).GetField("_shiftDurationBonusSeconds", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo UpgradeRewardField = typeof(WorkUpgradeConfigSO).GetField("_rewardPerItemBonus", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo UpgradeSpeedField = typeof(WorkUpgradeConfigSO).GetField("_conveyorSpeedMultiplierDelta", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo UpgradeSpawnField = typeof(WorkUpgradeConfigSO).GetField("_spawnIntervalDeltaSeconds", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo ShiftIdField = typeof(WorkShiftConfigSO).GetField("_shiftId", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ShiftDurationField = typeof(WorkShiftConfigSO).GetField("_durationSeconds", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ShiftRewardField = typeof(WorkShiftConfigSO).GetField("_baseRewardPerItem", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ShiftSpeedField = typeof(WorkShiftConfigSO).GetField("_conveyorSpeedMultiplier", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ShiftSpawnField = typeof(WorkShiftConfigSO).GetField("_spawnIntervalSeconds", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo GirlIdField = typeof(GirlConfigSO).GetField("_girlId", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo GirlLocationField = typeof(GirlConfigSO).GetField("_dateLocation", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo GirlThresholdRatioField = typeof(GirlConfigSO).GetField("_positiveThresholdRatio", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo GirlMaxPointsField = typeof(GirlConfigSO).GetField("_maxPoints", BindingFlags.NonPublic | BindingFlags.Instance);

        private readonly List<UnityEngine.Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void WalletService_TracksBalanceDailyStatsAndResets()
        {
            var wallet = new WalletService(100);
            int lastBalance = -1;
            wallet.BalanceChanged += value => lastBalance = value;

            Assert.IsTrue(wallet.CanAfford(100));
            Assert.IsFalse(wallet.CanAfford(101));

            Assert.IsFalse(wallet.TrySpend(150));
            Assert.AreEqual(100, wallet.Balance);
            Assert.AreEqual(0, wallet.SpentToday);

            Assert.IsTrue(wallet.TrySpend(40));
            Assert.AreEqual(60, wallet.Balance);
            Assert.AreEqual(40, wallet.SpentToday);
            Assert.AreEqual(60, lastBalance);

            wallet.Add(90);
            Assert.AreEqual(150, wallet.Balance);
            Assert.AreEqual(90, wallet.EarnedToday);
            Assert.AreEqual(150, lastBalance);

            wallet.ResetDailyStats();
            Assert.AreEqual(150, wallet.Balance);
            Assert.AreEqual(0, wallet.EarnedToday);
            Assert.AreEqual(0, wallet.SpentToday);

            wallet.Reset();
            Assert.AreEqual(100, wallet.Balance);
            Assert.AreEqual(0, wallet.EarnedToday);
            Assert.AreEqual(0, wallet.SpentToday);
            Assert.AreEqual(100, lastBalance);

            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Add(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.TrySpend(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.CanAfford(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WalletService(-5));
        }

        [Test]
        public void DayService_AppliesDailyDiscount_EnforcesMaxDays_AndResets()
        {
            var book = CreateItem("book_albion", "Albion", TypeItem.Books, 100);
            var game = CreateItem("game_retro", "Retro", TypeItem.Games, 100);
            var day1News = CreateNews(true, TypeItem.Books, 0.7f);
            var day2News = CreateNews(false, TypeItem.Games, 0.5f);

            var dayService = new DayService(3, new[] { day1News, day2News });

            Assert.AreEqual(1, dayService.CurrentDay);
            Assert.IsFalse(dayService.IsFinalDay);
            Assert.AreEqual(TypeItem.Books, dayService.DiscountedItemType);
            Assert.AreEqual(70, dayService.GetEffectivePrice(book));
            Assert.AreEqual(100, dayService.GetEffectivePrice(game));

            Assert.IsTrue(dayService.AdvanceDay());
            Assert.AreEqual(2, dayService.CurrentDay);
            Assert.IsNull(dayService.DiscountedItemType);
            Assert.AreEqual(100, dayService.GetEffectivePrice(book));

            Assert.IsTrue(dayService.AdvanceDay());
            Assert.AreEqual(3, dayService.CurrentDay);
            Assert.IsTrue(dayService.IsFinalDay);
            Assert.IsNull(dayService.CurrentNews);

            Assert.IsFalse(dayService.AdvanceDay());
            Assert.AreEqual(3, dayService.CurrentDay);

            dayService.Reset();
            Assert.AreEqual(1, dayService.CurrentDay);
            Assert.IsFalse(dayService.IsFinalDay);
            Assert.AreEqual(70, dayService.GetEffectivePrice(book));
        }

        [Test]
        public void ShopService_BuysAtomicallyWithDiscount_WithoutAdvancingDay()
        {
            var book = CreateItem("book_albion", "Albion", TypeItem.Books, 100);
            var catalog = new ItemCatalogService(new[] { book });
            var inventory = new InventoryService(catalog);
            var wallet = new WalletService(120);
            var dayService = new DayService(7, new[] { CreateNews(true, TypeItem.Books, 0.8f) });
            var shop = new ShopService(catalog, inventory, wallet, dayService);

            ItemConfigSO purchasedConfig = null;
            int paidFromEvent = 0;
            shop.ItemPurchased += (cfg, paid) =>
            {
                purchasedConfig = cfg;
                paidFromEvent = paid;
            };

            Assert.IsTrue(shop.CanPurchase("book_albion"));
            Assert.IsTrue(shop.TryPurchase("book_albion", out int paidPrice));
            Assert.AreEqual(80, paidPrice);
            Assert.AreEqual(80, paidFromEvent);
            Assert.AreSame(book, purchasedConfig);
            Assert.AreEqual(40, wallet.Balance);
            Assert.AreEqual(1, inventory.GetAmount("book_albion"));
            Assert.AreEqual(1, dayService.CurrentDay);

            Assert.IsFalse(shop.CanPurchase("book_albion"));
            Assert.IsFalse(shop.TryPurchase("book_albion", out int failedPrice));
            Assert.AreEqual(0, failedPrice);
            Assert.AreEqual(40, wallet.Balance);
            Assert.AreEqual(1, inventory.GetAmount("book_albion"));
        }

        [Test]
        public void WorkService_BuysUpgradesOnce_BuildsModifiers_AndResets()
        {
            var wallet = new WalletService(200);
            var fastHands = CreateUpgrade("upg_reward", 100, 10f, 5, 0.25f, -0.3f);
            var expensive = CreateUpgrade("upg_expensive", 500, 20f, 50, 0f, -1f);
            var shiftA = CreateShift("shift_a", 30f, 10, 1f, 1.5f);
            var shiftB = CreateShift("shift_b", 45f, 15, 1.2f, 1.2f);
            var defaults = new WorkShiftModifiers(20f, 8, 1f, 2f);

            var work = new WorkService(wallet, defaults, new[] { fastHands, expensive }, new[] { shiftA, shiftB });

            Assert.AreSame(shiftA, work.SelectedShift);
            Assert.IsTrue(work.TryBuyUpgrade("upg_reward"));
            Assert.IsFalse(work.TryBuyUpgrade("upg_reward"));
            Assert.IsFalse(work.TryBuyUpgrade("upg_expensive"));
            Assert.AreEqual(100, wallet.Balance);

            Assert.IsTrue(work.SelectShift("shift_b"));
            WorkShiftModifiers mods = work.BuildShiftModifiers();
            Assert.AreEqual(55f, mods.ShiftDurationSeconds, 0.001f);
            Assert.AreEqual(20, mods.BaseRewardPerItem);
            Assert.AreEqual(1.45f, mods.ConveyorSpeedMultiplier, 0.001f);
            Assert.AreEqual(0.9f, mods.SpawnIntervalSeconds, 0.001f);

            work.Reset();
            Assert.IsFalse(work.IsUpgradePurchased("upg_reward"));
            Assert.AreSame(shiftA, work.SelectedShift);
            WorkShiftModifiers resetMods = work.BuildShiftModifiers();
            Assert.AreEqual(30f, resetMods.ShiftDurationSeconds, 0.001f);
            Assert.AreEqual(10, resetMods.BaseRewardPerItem);
        }

        [Test]
        public void RelationshipService_HandlesSignedPoints_PoolSelection_CompletedIds_AndReset()
        {
            var zombie = CreateGirl("zombie", LocationId.Cafe, 0.75f, 30);
            var exactGirl = CreateGirl("catgirl", LocationId.Cafe, 0.75f, 20);
            var service = new RelationshipService(new[] { zombie, exactGirl });

            int lastPoints = 0;
            int lastDelta = 0;
            service.PointsChanged += (_, points, delta) =>
            {
                lastPoints = points;
                lastDelta = delta;
            };

            Assert.AreEqual(DialoguePoolType.Initial, service.SelectDialoguePool("ZOMBIE"));

            service.AddPoints("zombie", -3);
            Assert.AreEqual(-3, service.GetPoints("zombie"));
            Assert.AreEqual(-3, service.GetPointsDeltaToday("zombie"));
            Assert.AreEqual(0f, service.GetNormalizedProgress("zombie"), 0.001f);
            Assert.AreEqual(-3, lastPoints);
            Assert.AreEqual(-3, lastDelta);
            Assert.AreEqual(DialoguePoolType.Initial, service.SelectDialoguePool("zombie"));

            service.MarkMet("zombie");
            Assert.AreEqual(DialoguePoolType.Neutral, service.SelectDialoguePool("zombie"));

            // 22 / 30 = 73.3% < 75% -> Neutral
            service.AddPoints("zombie", 25);
            Assert.AreEqual(22, service.GetPoints("zombie"));
            Assert.AreEqual(22, service.GetPointsDeltaToday("zombie"));
            Assert.AreEqual(22f / 30f, service.GetNormalizedProgress("zombie"), 0.001f);
            Assert.AreEqual(DialoguePoolType.Neutral, service.SelectDialoguePool("zombie"));

            // 23 / 30 = 76.7% >= 75% -> Positive
            service.AddPoints("zombie", 1);
            Assert.AreEqual(23, service.GetPoints("zombie"));
            Assert.AreEqual(23, service.GetPointsDeltaToday("zombie"));
            Assert.AreEqual(23f / 30f, service.GetNormalizedProgress("zombie"), 0.001f);
            Assert.AreEqual(DialoguePoolType.Positive, service.SelectDialoguePool("zombie"));

            // Exact 75% boundary: 14 / 20 = 70% -> Neutral, 15 / 20 = 75% -> Positive
            service.MarkMet("catgirl");
            service.AddPoints("catgirl", 14);
            Assert.AreEqual(DialoguePoolType.Neutral, service.SelectDialoguePool("catgirl"));
            service.AddPoints("catgirl", 1);
            Assert.AreEqual(0.75f, service.GetNormalizedProgress("catgirl"), 0.001f);
            Assert.AreEqual(DialoguePoolType.Positive, service.SelectDialoguePool("catgirl"));

            service.AddPoints("zombie", 50);
            Assert.AreEqual(1f, service.GetNormalizedProgress("zombie"), 0.001f);

            service.MarkDialogueCompleted("zombie", "zombie_neutral1");
            Assert.IsTrue(service.IsDialogueCompleted("zombie", "ZOMBIE_NEUTRAL1"));

            service.ResetDailyStats();
            Assert.AreEqual(0, service.GetPointsDeltaToday("zombie"));
            Assert.AreEqual(73, service.GetPoints("zombie"));

            service.Reset();
            Assert.AreEqual(0, service.GetPoints("zombie"));
            Assert.AreEqual(0, service.GetPointsDeltaToday("zombie"));
            Assert.IsFalse(service.HasMet("zombie"));
            Assert.IsFalse(service.IsDialogueCompleted("zombie", "zombie_neutral1"));
            Assert.AreEqual(DialoguePoolType.Initial, service.SelectDialoguePool("zombie"));
        }

        private ItemConfigSO CreateItem(string id, string itemName, TypeItem type, int price)
        {
            var cfg = ScriptableObject.CreateInstance<ItemConfigSO>();
            ItemIdField.SetValue(cfg, id);
            ItemNameField.SetValue(cfg, itemName);
            ItemTypeField.SetValue(cfg, type);
            PriceField.SetValue(cfg, price);
            _createdObjects.Add(cfg);
            return cfg;
        }

        private DayNewsConfigSO CreateNews(bool hasDiscount, TypeItem type, float multiplier)
        {
            var cfg = ScriptableObject.CreateInstance<DayNewsConfigSO>();
            NewsHasDiscountField.SetValue(cfg, hasDiscount);
            NewsDiscountTypeField.SetValue(cfg, type);
            NewsMultiplierField.SetValue(cfg, multiplier);
            _createdObjects.Add(cfg);
            return cfg;
        }

        private WorkUpgradeConfigSO CreateUpgrade(
            string id,
            int cost,
            float durationBonus,
            int rewardBonus,
            float speedDelta,
            float spawnDelta)
        {
            var cfg = ScriptableObject.CreateInstance<WorkUpgradeConfigSO>();
            UpgradeIdField.SetValue(cfg, id);
            UpgradeCostField.SetValue(cfg, cost);
            UpgradeDurationField.SetValue(cfg, durationBonus);
            UpgradeRewardField.SetValue(cfg, rewardBonus);
            UpgradeSpeedField.SetValue(cfg, speedDelta);
            UpgradeSpawnField.SetValue(cfg, spawnDelta);
            _createdObjects.Add(cfg);
            return cfg;
        }

        private WorkShiftConfigSO CreateShift(
            string id,
            float duration,
            int reward,
            float speed,
            float spawnInterval)
        {
            var cfg = ScriptableObject.CreateInstance<WorkShiftConfigSO>();
            ShiftIdField.SetValue(cfg, id);
            ShiftDurationField.SetValue(cfg, duration);
            ShiftRewardField.SetValue(cfg, reward);
            ShiftSpeedField.SetValue(cfg, speed);
            ShiftSpawnField.SetValue(cfg, spawnInterval);
            _createdObjects.Add(cfg);
            return cfg;
        }

        private GirlConfigSO CreateGirl(string id, LocationId location, float positiveThresholdRatio, int maxPoints)
        {
            var cfg = ScriptableObject.CreateInstance<GirlConfigSO>();
            GirlIdField.SetValue(cfg, id);
            GirlLocationField.SetValue(cfg, location);
            GirlThresholdRatioField.SetValue(cfg, positiveThresholdRatio);
            GirlMaxPointsField.SetValue(cfg, maxPoints);
            _createdObjects.Add(cfg);
            return cfg;
        }
    }
}
