using System;
using System.Collections.Generic;
using Script.Player.Inventory.Configs;

namespace Script.GameLoop.Services
{
    public interface IShopService
    {
        event Action<ItemConfigSO, int> ItemPurchased;

        IReadOnlyCollection<ItemConfigSO> AvailableItems { get; }

        int GetPrice(string itemId);
        int GetPrice(ItemConfigSO item);
        bool CanPurchase(string itemId);
        bool TryPurchase(string itemId, out int paidPrice);
    }
}
