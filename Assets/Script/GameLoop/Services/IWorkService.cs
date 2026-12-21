using System;
using System.Collections.Generic;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;

namespace Script.GameLoop.Services
{
    public interface IWorkService
    {
        event Action<WorkUpgradeConfigSO> UpgradePurchased;
        event Action<WorkShiftConfigSO> ShiftSelected;

        IReadOnlyCollection<WorkUpgradeConfigSO> AllUpgrades { get; }
        IReadOnlyCollection<WorkShiftConfigSO> AvailableShifts { get; }
        WorkShiftConfigSO SelectedShift { get; }

        bool IsUpgradePurchased(string upgradeId);
        bool CanBuyUpgrade(string upgradeId);
        bool TryBuyUpgrade(string upgradeId);
        bool SelectShift(string shiftId);
        WorkShiftModifiers BuildShiftModifiers();
        void Reset();
    }
}
