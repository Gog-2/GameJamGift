using System;
using System.Collections.Generic;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;
using UnityEngine;

namespace Script.GameLoop.Services
{
    public sealed class WorkService : IWorkService
    {
        private readonly IWalletService _walletService;
        private readonly WorkShiftModifiers _defaultModifiers;
        private readonly Dictionary<string, WorkUpgradeConfigSO> _upgrades;
        private readonly Dictionary<string, WorkShiftConfigSO> _shifts;
        private readonly HashSet<string> _purchasedUpgradeIds = new(StringComparer.Ordinal);
        private readonly WorkShiftConfigSO _defaultShift;

        public event Action<WorkUpgradeConfigSO> UpgradePurchased;
        public event Action<WorkShiftConfigSO> ShiftSelected;

        public IReadOnlyCollection<WorkUpgradeConfigSO> AllUpgrades => _upgrades.Values;
        public IReadOnlyCollection<WorkShiftConfigSO> AvailableShifts => _shifts.Values;
        public WorkShiftConfigSO SelectedShift { get; private set; }

        public WorkService(
            IWalletService walletService,
            GameRulesConfigSO rules,
            IReadOnlyList<WorkUpgradeConfigSO> upgrades = null,
            IReadOnlyList<WorkShiftConfigSO> shifts = null)
            : this(
                walletService,
                new WorkShiftModifiers(
                    rules.DefaultShiftDurationSeconds,
                    rules.DefaultBaseRewardPerItem,
                    rules.DefaultConveyorSpeedMultiplier,
                    rules.DefaultSpawnIntervalSeconds),
                upgrades,
                shifts)
        {
        }

        public WorkService(
            IWalletService walletService,
            WorkShiftModifiers defaultModifiers,
            IReadOnlyList<WorkUpgradeConfigSO> upgrades = null,
            IReadOnlyList<WorkShiftConfigSO> shifts = null)
        {
            _walletService = walletService;
            _defaultModifiers = defaultModifiers;

            int upgradeCount = upgrades != null ? upgrades.Count : 0;
            _upgrades = new Dictionary<string, WorkUpgradeConfigSO>(upgradeCount, StringComparer.Ordinal);
            if (upgrades != null)
            {
                for (int i = 0; i < upgrades.Count; i++)
                {
                    var upgrade = upgrades[i];
                    _upgrades.Add(upgrade.UpgradeId, upgrade);
                }
            }

            int shiftCount = shifts != null ? shifts.Count : 0;
            _shifts = new Dictionary<string, WorkShiftConfigSO>(shiftCount, StringComparer.Ordinal);
            if (shifts != null)
            {
                for (int i = 0; i < shifts.Count; i++)
                {
                    var shift = shifts[i];
                    _shifts.Add(shift.ShiftId, shift);
                }

                if (shifts.Count > 0)
                {
                    _defaultShift = shifts[0];
                    SelectedShift = _defaultShift;
                }
            }
        }

        public bool IsUpgradePurchased(string upgradeId)
        {
            return upgradeId != null && _purchasedUpgradeIds.Contains(upgradeId);
        }

        public bool CanBuyUpgrade(string upgradeId)
        {
            return TryGetAvailableUpgrade(upgradeId, out var upgrade) && _walletService.CanAfford(upgrade.Cost);
        }

        public bool TryBuyUpgrade(string upgradeId)
        {
            if (!TryGetAvailableUpgrade(upgradeId, out var upgrade))
            {
                return false;
            }

            if (!_walletService.TrySpend(upgrade.Cost))
            {
                return false;
            }

            _purchasedUpgradeIds.Add(upgrade.UpgradeId);
            UpgradePurchased?.Invoke(upgrade);
            return true;
        }

        private bool TryGetAvailableUpgrade(string upgradeId, out WorkUpgradeConfigSO upgrade)
        {
            if (upgradeId == null || !_upgrades.TryGetValue(upgradeId, out upgrade))
            {
                upgrade = null;
                return false;
            }

            return !_purchasedUpgradeIds.Contains(upgrade.UpgradeId);
        }

        public bool SelectShift(string shiftId)
        {
            if (shiftId == null || !_shifts.TryGetValue(shiftId, out var shift))
            {
                return false;
            }

            SelectedShift = shift;
            ShiftSelected?.Invoke(shift);
            return true;
        }

        public WorkShiftModifiers BuildShiftModifiers()
        {
            float duration = SelectedShift != null ? SelectedShift.DurationSeconds : _defaultModifiers.ShiftDurationSeconds;
            int reward = SelectedShift != null ? SelectedShift.BaseRewardPerItem : _defaultModifiers.BaseRewardPerItem;
            float speedMultiplier = SelectedShift != null ? SelectedShift.ConveyorSpeedMultiplier : _defaultModifiers.ConveyorSpeedMultiplier;
            float spawnInterval = SelectedShift != null ? SelectedShift.SpawnIntervalSeconds : _defaultModifiers.SpawnIntervalSeconds;

            foreach (var upgradeId in _purchasedUpgradeIds)
            {
                var upgrade = _upgrades[upgradeId];
                duration += upgrade.ShiftDurationBonusSeconds;
                reward += upgrade.RewardPerItemBonus;
                speedMultiplier += upgrade.ConveyorSpeedMultiplierDelta;
                spawnInterval += upgrade.SpawnIntervalDeltaSeconds;
            }

            return new WorkShiftModifiers(
                Mathf.Max(1f, duration),
                Math.Max(0, reward),
                Mathf.Max(0.1f, speedMultiplier),
                Mathf.Max(0.1f, spawnInterval));
        }

        public void Reset()
        {
            _purchasedUpgradeIds.Clear();
            SelectedShift = _defaultShift;
        }
    }
}
