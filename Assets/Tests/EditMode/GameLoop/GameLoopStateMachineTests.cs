using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.GameLoop.StateMachine;
using Script.GameLoop.States;
using Script.Player.Inventory;
using Script.Player.Inventory.Configs;
using Script.Player.Inventory.Services;
using UnityEngine;

namespace Script.GameLoop.Tests
{
    public sealed class GameLoopStateMachineTests
    {
        private static readonly FieldInfo ItemIdField = typeof(ItemConfigSO).GetField("_itemId", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ItemNameField = typeof(ItemConfigSO).GetField("_itemName", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo ItemTypeField = typeof(ItemConfigSO).GetField("_itemType", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo PriceField = typeof(ItemConfigSO).GetField("_price", BindingFlags.NonPublic | BindingFlags.Instance);

        private static readonly FieldInfo UpgradeIdField = typeof(WorkUpgradeConfigSO).GetField("_upgradeId", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo UpgradeCostField = typeof(WorkUpgradeConfigSO).GetField("_cost", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo UpgradeRewardField = typeof(WorkUpgradeConfigSO).GetField("_rewardPerItemBonus", BindingFlags.NonPublic | BindingFlags.Instance);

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
        public void TransitionMatrix_EnforcesRulesAndBlocksRollbackFromWorkShiftAndDate()
        {
            var fsm = new GameLoopStateMachine();

            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.None, GameStateId.DayStart));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.DayStart, GameStateId.PhoneHub));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.PhoneHub, GameStateId.Shop));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.PhoneHub, GameStateId.WorkHub));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.PhoneHub, GameStateId.Date));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.Shop, GameStateId.PhoneHub));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.WorkHub, GameStateId.PhoneHub));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.WorkHub, GameStateId.WorkShift));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.WorkShift, GameStateId.DayEnd));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.Date, GameStateId.DayEnd));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.DayEnd, GameStateId.DayStart));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.DayEnd, GameStateId.GameOver));
            Assert.IsTrue(fsm.IsTransitionAllowed(GameStateId.GameOver, GameStateId.DayStart));

            Assert.IsFalse(fsm.IsTransitionAllowed(GameStateId.WorkShift, GameStateId.PhoneHub));
            Assert.IsFalse(fsm.IsTransitionAllowed(GameStateId.Date, GameStateId.PhoneHub));
            Assert.IsFalse(fsm.IsTransitionAllowed(GameStateId.Shop, GameStateId.DayEnd));
            Assert.IsFalse(fsm.IsTransitionAllowed(GameStateId.PhoneHub, GameStateId.GameOver));
        }

        [Test]
        public void TransitionToAsync_BlocksReentrantDoubleClickWhileTransitioning()
        {
            var gate = new UniTaskCompletionSource();
            var fsm = new GameLoopStateMachine();
            fsm.RegisterState(new BlockingState(GameStateId.DayStart, gate));
            fsm.RegisterState(new DummyState(GameStateId.PhoneHub));

            UniTask<bool> first = fsm.TransitionToAsync(GameStateId.DayStart, CancellationToken.None);
            Assert.IsTrue(fsm.IsTransitioning);

            bool second = fsm.TransitionToAsync(GameStateId.PhoneHub, CancellationToken.None).GetAwaiter().GetResult();
            Assert.IsFalse(second);

            gate.TrySetResult();
            Assert.IsTrue(first.GetAwaiter().GetResult());
            Assert.IsFalse(fsm.IsTransitioning);
            Assert.AreEqual(GameStateId.DayStart, fsm.CurrentStateId);
        }

        [Test]
        public void FullLoop_ShopWorkDate_SevenDays_GameOverAndCleanRestart()
        {
            var book = CreateItem("book", "Book", TypeItem.Books, 50);
            var upgrade = CreateUpgrade("upg_glove", 50, 5);
            var girl = CreateGirl("zombie", LocationId.Cafe, 0.75f, 20);

            var rig = CreateRig(
                maxDays: 7,
                startingMoney: 100,
                items: new[] { book },
                upgrades: new[] { upgrade },
                girls: new[] { girl });

            // Start Day 1 -> auto transitions to PhoneHub
            rig.Fsm.TransitionToAsync(GameStateId.DayStart, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(GameStateId.PhoneHub, rig.Fsm.CurrentStateId);
            Assert.AreEqual(1, rig.DayService.CurrentDay);
            Assert.AreEqual(LocationId.Bedroom, rig.Background.LastLocation);

            // Shop: buy book without advancing day and return to PhoneHub
            rig.PhoneView.RaiseShopRequested();
            Assert.AreEqual(GameStateId.Shop, rig.Fsm.CurrentStateId);
            Assert.AreEqual(LocationId.Shop, rig.Background.LastLocation);
            rig.ShopView.RaiseBuyRequested("book");
            Assert.AreEqual(50, rig.WalletService.Balance);
            Assert.AreEqual(1, rig.InventoryService.GetAmount("book"));
            Assert.AreEqual(1, rig.DayService.CurrentDay);
            rig.ShopView.RaiseBackRequested();
            Assert.AreEqual(GameStateId.PhoneHub, rig.Fsm.CurrentStateId);

            // WorkHub: buy upgrade, start shift, verify salary and forbidden rollback
            rig.PhoneView.RaiseWorkHubRequested();
            Assert.AreEqual(GameStateId.WorkHub, rig.Fsm.CurrentStateId);
            rig.WorkHubView.RaiseUpgradeBuyRequested("upg_glove");
            Assert.IsTrue(rig.WorkService.IsUpgradePurchased("upg_glove"));
            Assert.AreEqual(0, rig.WalletService.Balance);

            rig.WorkActivity.NextResult = new WorkShiftResult(earnedMoney: 120, sortedCount: 8, missedCount: 1);
            rig.WorkHubView.RaiseStartShiftRequested();
            Assert.AreEqual(GameStateId.DayEnd, rig.Fsm.CurrentStateId);
            Assert.AreEqual(120, rig.WalletService.Balance);
            Assert.AreEqual(15, rig.WorkActivity.LastModifiers.BaseRewardPerItem);

            // Advance to Day 2
            rig.DayEndView.RaiseNextDayRequested();
            Assert.AreEqual(GameStateId.PhoneHub, rig.Fsm.CurrentStateId);
            Assert.AreEqual(2, rig.DayService.CurrentDay);

            // Day 2: Date with gift -> Initial pool first time, removes gift, applies points -> DayEnd
            rig.PhoneView.RaiseDateRequested();
            Assert.AreEqual(GameStateId.Date, rig.Fsm.CurrentStateId);
            Assert.Throws<InvalidOperationException>(() =>
                rig.Fsm.TransitionToAsync(GameStateId.PhoneHub, CancellationToken.None).GetAwaiter().GetResult());

            rig.DateView.RaiseGirlSelected("zombie");
            Assert.AreEqual(LocationId.Cafe, rig.Background.LastLocation);
            Assert.IsTrue(rig.DateView.LastHasGiftsAvailable);

            rig.DialogueRunner.GiftPointsToAdd = 15;
            rig.DateView.RaiseGiftDroppedOnCharacter("book");
            Assert.AreEqual(0, rig.InventoryService.GetAmount("book"));
            Assert.AreEqual("book", rig.DialogueRunner.LastGiftItemId);
            Assert.AreEqual(DialoguePoolType.Initial, rig.DialogueRunner.LastPoolType);
            Assert.IsTrue(rig.RelationshipService.HasMet("zombie"));
            Assert.AreEqual(15, rig.RelationshipService.GetPoints("zombie"));
            Assert.AreEqual(GameStateId.DayEnd, rig.Fsm.CurrentStateId);

            // Days 3..7 via quick talk-without-gift dates (verifies Positive pool on repeat date)
            for (int expectedDay = 3; expectedDay <= 7; expectedDay++)
            {
                rig.DayEndView.RaiseNextDayRequested();
                Assert.AreEqual(expectedDay, rig.DayService.CurrentDay);
                Assert.AreEqual(GameStateId.PhoneHub, rig.Fsm.CurrentStateId);

                rig.PhoneView.RaiseDateRequested();
                rig.DateView.RaiseGirlSelected("zombie");
                rig.DateView.RaiseTalkWithoutGiftRequested();
                Assert.AreEqual(DialoguePoolType.Positive, rig.DialogueRunner.LastPoolType);
                Assert.AreEqual(GameStateId.DayEnd, rig.Fsm.CurrentStateId);
            }

            // Final Day -> GameOver
            Assert.IsTrue(rig.DayService.IsFinalDay);
            rig.DayEndView.RaiseNextDayRequested();
            Assert.AreEqual(GameStateId.GameOver, rig.Fsm.CurrentStateId);
            Assert.AreEqual(LocationId.GameOver, rig.Background.LastLocation);

            // Put an item back in inventory before restart to verify Clear()
            rig.InventoryService.AddItem("book", 2);

            // Restart -> Day 1, everything cleanly reset
            rig.GameOverView.RaiseRestartRequested();
            Assert.AreEqual(GameStateId.PhoneHub, rig.Fsm.CurrentStateId);
            Assert.AreEqual(1, rig.DayService.CurrentDay);
            Assert.AreEqual(100, rig.WalletService.Balance);
            Assert.AreEqual(0, rig.InventoryService.UniqueItemCount);
            Assert.IsFalse(rig.WorkService.IsUpgradePurchased("upg_glove"));
            Assert.AreEqual(0, rig.RelationshipService.GetPoints("zombie"));
            Assert.IsFalse(rig.RelationshipService.HasMet("zombie"));
        }

        [Test]
        public void WorkShiftAndDate_TransitionToDayEnd_DoesNotCancelNextStateToken()
        {
            var book = CreateItem("book", "Book", TypeItem.Books, 50);
            var girl = CreateGirl("zombie", LocationId.Cafe, 0.75f, 20);
            var rig = CreateRig(
                maxDays: 7,
                startingMoney: 100,
                items: new[] { book },
                upgrades: Array.Empty<WorkUpgradeConfigSO>(),
                girls: new[] { girl });

            using var sessionCts = new CancellationTokenSource();

            rig.Fsm.TransitionToAsync(GameStateId.DayStart, sessionCts.Token).GetAwaiter().GetResult();
            rig.PhoneView.RaiseWorkHubRequested();
            rig.WorkActivity.NextResult = new WorkShiftResult(earnedMoney: 50, sortedCount: 5, missedCount: 0);
            rig.WorkHubView.RaiseStartShiftRequested();

            Assert.AreEqual(GameStateId.DayEnd, rig.Fsm.CurrentStateId);
            Assert.AreEqual(LocationId.DayEnd, rig.Background.LastLocation);

            rig.DayEndView.RaiseNextDayRequested();
            rig.PhoneView.RaiseShopRequested();
            rig.ShopView.RaiseBuyRequested("book");
            rig.ShopView.RaiseBackRequested();

            rig.PhoneView.RaiseDateRequested();
            rig.DateView.RaiseGirlSelected("zombie");
            rig.DialogueRunner.GiftPointsToAdd = 5;
            rig.DateView.RaiseGiftDroppedOnCharacter("book");

            Assert.AreEqual(GameStateId.DayEnd, rig.Fsm.CurrentStateId);
            Assert.AreEqual(LocationId.DayEnd, rig.Background.LastLocation);
            Assert.AreEqual(5, rig.RelationshipService.GetPoints("zombie"));
        }

        [Test]
        public void DayEndAndGameOver_DoubleClickDuringTransition_DoesNotSkipDayOrDoubleReset()
        {
            var rig = CreateRig(
                maxDays: 2,
                startingMoney: 100,
                items: Array.Empty<ItemConfigSO>(),
                upgrades: Array.Empty<WorkUpgradeConfigSO>(),
                girls: Array.Empty<GirlConfigSO>());

            rig.Fsm.TransitionToAsync(GameStateId.DayStart, CancellationToken.None).GetAwaiter().GetResult();
            rig.PhoneView.RaiseWorkHubRequested();
            rig.WorkActivity.NextResult = new WorkShiftResult(earnedMoney: 10, sortedCount: 1, missedCount: 0);
            rig.WorkHubView.RaiseStartShiftRequested();
            Assert.AreEqual(GameStateId.DayEnd, rig.Fsm.CurrentStateId);
            Assert.AreEqual(1, rig.DayService.CurrentDay);

            var nextDayGate = new UniTaskCompletionSource();
            rig.Background.LocationGate = nextDayGate;

            rig.DayEndView.RaiseNextDayRequested();
            Assert.IsTrue(rig.Fsm.IsTransitioning);

            rig.DayEndView.RaiseNextDayRequested();
            nextDayGate.TrySetResult();

            Assert.AreEqual(GameStateId.PhoneHub, rig.Fsm.CurrentStateId);
            Assert.AreEqual(2, rig.DayService.CurrentDay);

            rig.PhoneView.RaiseWorkHubRequested();
            rig.WorkHubView.RaiseStartShiftRequested();
            rig.DayEndView.RaiseNextDayRequested();
            Assert.AreEqual(GameStateId.GameOver, rig.Fsm.CurrentStateId);

            int balanceResetCount = 0;
            rig.WalletService.BalanceChanged += _ => balanceResetCount++;

            var restartGate = new UniTaskCompletionSource();
            rig.Background.LocationGate = restartGate;

            rig.GameOverView.RaiseRestartRequested();
            Assert.IsTrue(rig.Fsm.IsTransitioning);

            rig.GameOverView.RaiseRestartRequested();
            restartGate.TrySetResult();

            Assert.AreEqual(GameStateId.PhoneHub, rig.Fsm.CurrentStateId);
            Assert.AreEqual(1, rig.DayService.CurrentDay);
            Assert.AreEqual(1, balanceResetCount);
        }

        [Test]
        public void PhoneHub_DateGirlSelected_EntersDateStageDirectlyAndClearsOnExit()
        {
            var girl = CreateGirl("zombie", LocationId.Cafe, 0.75f, 30);
            var rig = CreateRig(
                maxDays: 7,
                startingMoney: 100,
                items: Array.Empty<ItemConfigSO>(),
                upgrades: Array.Empty<WorkUpgradeConfigSO>(),
                girls: new[] { girl });

            rig.Fsm.TransitionToAsync(GameStateId.DayStart, CancellationToken.None).GetAwaiter().GetResult();
            rig.PhoneView.RaiseDateGirlSelected("zombie");

            Assert.AreEqual(GameStateId.Date, rig.Fsm.CurrentStateId);
            Assert.AreEqual(LocationId.Cafe, rig.Background.LastLocation);
            Assert.AreEqual(0, rig.DateView.ShowGirlSelectionCount);
            Assert.AreSame(girl, rig.DateView.LastStageGirl);

            rig.DateView.RaiseTalkWithoutGiftRequested();
            Assert.AreEqual(GameStateId.DayEnd, rig.Fsm.CurrentStateId);
            Assert.IsNull(rig.RelationshipService.SelectedDateGirl);
        }

        private TestRig CreateRig(
            int maxDays,
            int startingMoney,
            IReadOnlyList<ItemConfigSO> items,
            IReadOnlyList<WorkUpgradeConfigSO> upgrades,
            IReadOnlyList<GirlConfigSO> girls)
        {
            var catalog = new ItemCatalogService(items);
            var inventory = new InventoryService(catalog);
            var wallet = new WalletService(startingMoney);
            var day = new DayService(maxDays);
            var shop = new ShopService(catalog, inventory, wallet, day);
            var work = new WorkService(wallet, new WorkShiftModifiers(30f, 10, 1f, 1.5f), upgrades);
            var relationships = new RelationshipService(girls);

            var bg = new FakeBackgroundView();
            var phone = new FakePhoneHubView();
            var shopView = new FakeShopView();
            var workHub = new FakeWorkHubView();
            var workActivity = new FakeWorkShiftActivity();
            var dateView = new FakeDateView();
            var dialogue = new FakeDialogueRunner(relationships);
            var dayEnd = new FakeDayEndView();
            var gameOver = new FakeGameOverView();

            var fsm = new GameLoopStateMachine();
            fsm.RegisterStates(new IGameState[]
            {
                new DayStartState(fsm, bg, wallet, relationships),
                new PhoneHubState(fsm, bg, phone, relationships),
                new ShopState(fsm, bg, shopView, shop),
                new WorkHubState(fsm, bg, workHub, work),
                new WorkShiftState(fsm, bg, work, workActivity, wallet),
                new DateState(fsm, bg, dateView, inventory, relationships, dialogue),
                new DayEndState(fsm, bg, dayEnd, day),
                new GameOverState(fsm, bg, gameOver, day, wallet, work, relationships, inventory)
            });

            return new TestRig(
                fsm,
                bg,
                phone,
                shopView,
                workHub,
                workActivity,
                dateView,
                dialogue,
                dayEnd,
                gameOver,
                wallet,
                day,
                work,
                relationships,
                inventory);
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

        private WorkUpgradeConfigSO CreateUpgrade(string id, int cost, int rewardBonus)
        {
            var cfg = ScriptableObject.CreateInstance<WorkUpgradeConfigSO>();
            UpgradeIdField.SetValue(cfg, id);
            UpgradeCostField.SetValue(cfg, cost);
            UpgradeRewardField.SetValue(cfg, rewardBonus);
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

        private sealed class TestRig
        {
            public readonly GameLoopStateMachine Fsm;
            public readonly FakeBackgroundView Background;
            public readonly FakePhoneHubView PhoneView;
            public readonly FakeShopView ShopView;
            public readonly FakeWorkHubView WorkHubView;
            public readonly FakeWorkShiftActivity WorkActivity;
            public readonly FakeDateView DateView;
            public readonly FakeDialogueRunner DialogueRunner;
            public readonly FakeDayEndView DayEndView;
            public readonly FakeGameOverView GameOverView;
            public readonly WalletService WalletService;
            public readonly DayService DayService;
            public readonly WorkService WorkService;
            public readonly RelationshipService RelationshipService;
            public readonly InventoryService InventoryService;

            public TestRig(
                GameLoopStateMachine fsm,
                FakeBackgroundView background,
                FakePhoneHubView phoneView,
                FakeShopView shopView,
                FakeWorkHubView workHubView,
                FakeWorkShiftActivity workActivity,
                FakeDateView dateView,
                FakeDialogueRunner dialogueRunner,
                FakeDayEndView dayEndView,
                FakeGameOverView gameOverView,
                WalletService walletService,
                DayService dayService,
                WorkService workService,
                RelationshipService relationshipService,
                InventoryService inventoryService)
            {
                Fsm = fsm;
                Background = background;
                PhoneView = phoneView;
                ShopView = shopView;
                WorkHubView = workHubView;
                WorkActivity = workActivity;
                DateView = dateView;
                DialogueRunner = dialogueRunner;
                DayEndView = dayEndView;
                GameOverView = gameOverView;
                WalletService = walletService;
                DayService = dayService;
                WorkService = workService;
                RelationshipService = relationshipService;
                InventoryService = inventoryService;
            }
        }

        private sealed class BlockingState : IGameState
        {
            private readonly UniTaskCompletionSource _gate;
            public GameStateId Id { get; }

            public BlockingState(GameStateId id, UniTaskCompletionSource gate)
            {
                Id = id;
                _gate = gate;
            }

            public UniTask EnterAsync(CancellationToken ct) => _gate.Task;
            public UniTask ExitAsync(CancellationToken ct) => UniTask.CompletedTask;
        }

        private sealed class DummyState : IGameState
        {
            public GameStateId Id { get; }
            public DummyState(GameStateId id) => Id = id;
            public UniTask EnterAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask ExitAsync(CancellationToken ct) => UniTask.CompletedTask;
        }

        private sealed class FakeBackgroundView : IBackgroundView
        {
            public LocationId LastLocation { get; private set; }
            public UniTaskCompletionSource LocationGate { get; set; }

            public async UniTask SetLocationAsync(LocationId locationId, CancellationToken ct)
            {
                ct.ThrowIfCancellationRequested();
                var gate = LocationGate;
                LocationGate = null;
                if (gate != null)
                {
                    await gate.Task.AttachExternalCancellation(ct);
                }

                LastLocation = locationId;
            }
        }

        private sealed class FakePhoneHubView : IPhoneHubView
        {
            public event Action ShopRequested;
            public event Action WorkHubRequested;
            public event Action DateRequested;
            public event Action<string> DateGirlSelected;

            public void RaiseDateGirlSelected(string girlId) => DateGirlSelected?.Invoke(girlId);
            public void RaiseShopRequested() => ShopRequested?.Invoke();
            public void RaiseWorkHubRequested() => WorkHubRequested?.Invoke();
            public void RaiseDateRequested() => DateRequested?.Invoke();
            public void Refresh() { }
            public UniTask ShowAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask HideAsync(CancellationToken ct) => UniTask.CompletedTask;
        }

        private sealed class FakeShopView : IShopView
        {
            public event Action<string> BuyRequested;
            public event Action BackRequested;

            public void RaiseBuyRequested(string itemId) => BuyRequested?.Invoke(itemId);
            public void RaiseBackRequested() => BackRequested?.Invoke();
            public void Refresh() { }
            public UniTask ShowAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask HideAsync(CancellationToken ct) => UniTask.CompletedTask;
        }

        private sealed class FakeWorkHubView : IWorkHubView
        {
            public event Action<string> UpgradeBuyRequested;
            public event Action<string> ShiftSelected;
            public event Action StartShiftRequested;
            public event Action BackRequested;

            public void RaiseUpgradeBuyRequested(string upgradeId) => UpgradeBuyRequested?.Invoke(upgradeId);
            public void RaiseShiftSelected(string shiftId) => ShiftSelected?.Invoke(shiftId);
            public void RaiseStartShiftRequested() => StartShiftRequested?.Invoke();
            public void RaiseBackRequested() => BackRequested?.Invoke();
            public void Refresh() { }
            public UniTask ShowAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask HideAsync(CancellationToken ct) => UniTask.CompletedTask;
        }

        private sealed class FakeWorkShiftActivity : IWorkShiftActivity
        {
            public event Action<float> RemainingTimeChanged;
            public event Action<int> EarnedMoneyChanged;

            public WorkShiftModifiers LastModifiers { get; private set; }
            public WorkShiftResult NextResult { get; set; }

            public UniTask<WorkShiftResult> RunShiftAsync(WorkShiftModifiers modifiers, CancellationToken ct)
            {
                LastModifiers = modifiers;
                RemainingTimeChanged?.Invoke(0f);
                EarnedMoneyChanged?.Invoke(NextResult.EarnedMoney);
                return UniTask.FromResult(NextResult);
            }
        }

        private sealed class FakeDateView : IDateView
        {
            public event Action<string> GirlSelected;
            public event Action<string> GiftDroppedOnCharacter;
            public event Action TalkWithoutGiftRequested;

            public bool LastHasGiftsAvailable { get; private set; }
            public int ShowGirlSelectionCount { get; private set; }
            public GirlConfigSO LastStageGirl { get; private set; }

            public void RaiseGirlSelected(string girlId) => GirlSelected?.Invoke(girlId);
            public void RaiseGiftDroppedOnCharacter(string itemId) => GiftDroppedOnCharacter?.Invoke(itemId);
            public void RaiseTalkWithoutGiftRequested() => TalkWithoutGiftRequested?.Invoke();
            public void ShowGirlSelection(IReadOnlyCollection<GirlConfigSO> girls) => ShowGirlSelectionCount++;
            public void ShowDateStage(GirlConfigSO girl, bool hasGiftsAvailable)
            {
                LastStageGirl = girl;
                LastHasGiftsAvailable = hasGiftsAvailable;
            }
            public void SetGiftPhaseInteractable(bool interactable) { }
            public void RefreshRelationshipBar(string girlId) { }
            public UniTask ShowAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask HideAsync(CancellationToken ct) => UniTask.CompletedTask;
        }

        private sealed class FakeDialogueRunner : IDialogueRunner
        {
            private readonly IRelationshipService _relationshipService;

            public int GiftPointsToAdd { get; set; }
            public string LastGiftItemId { get; private set; }
            public DialoguePoolType LastPoolType { get; private set; }

            public FakeDialogueRunner(IRelationshipService relationshipService)
            {
                _relationshipService = relationshipService;
            }

            public UniTask PlayGiftReactionAsync(string girlId, string itemId, CancellationToken ct)
            {
                LastGiftItemId = itemId;
                if (GiftPointsToAdd != 0)
                {
                    _relationshipService.AddPoints(girlId, GiftPointsToAdd);
                    GiftPointsToAdd = 0;
                }

                return UniTask.CompletedTask;
            }

            public UniTask PlayPoolDialogueAsync(string girlId, DialoguePoolType poolType, CancellationToken ct)
            {
                LastPoolType = poolType;
                return UniTask.CompletedTask;
            }
        }

        private sealed class FakeDayEndView : IDayEndView
        {
            public event Action NextDayRequested;
            public void RaiseNextDayRequested() => NextDayRequested?.Invoke();
            public void Refresh() { }
            public UniTask ShowAsync(CancellationToken ct)
            {
                ct.ThrowIfCancellationRequested();
                return UniTask.CompletedTask;
            }
            public UniTask HideAsync(CancellationToken ct) => UniTask.CompletedTask;
        }

        private sealed class FakeGameOverView : IGameOverView
        {
            public event Action RestartRequested;
            public void RaiseRestartRequested() => RestartRequested?.Invoke();
            public void Refresh() { }
            public UniTask ShowAsync(CancellationToken ct) => UniTask.CompletedTask;
            public UniTask HideAsync(CancellationToken ct) => UniTask.CompletedTask;
        }
    }
}
