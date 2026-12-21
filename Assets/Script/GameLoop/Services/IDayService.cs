using System;
using Script.GameLoop.Configs;
using Script.Player.Inventory;
using Script.Player.Inventory.Configs;

namespace Script.GameLoop.Services
{
    public interface IDayService
    {
        event Action<int> DayChanged;

        int CurrentDay { get; }
        int MaxDays { get; }
        bool IsFinalDay { get; }
        DayNewsConfigSO CurrentNews { get; }
        TypeItem? DiscountedItemType { get; }

        int GetEffectivePrice(ItemConfigSO item);
        bool AdvanceDay();
        void Reset();
    }
}
