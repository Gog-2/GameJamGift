using System;
using System.Collections.Generic;
using Script.Player.Inventory.Configs;

namespace Script.Player.Inventory.Services
{
    public interface IInventoryService
    {
        event Action<ItemModel, int> ItemAdded;
        event Action<ItemModel, int> ItemRemoved;
        event Action InventoryChanged;

        IReadOnlyCollection<ItemModel> Items { get; }
        int UniqueItemCount { get; }

        bool HasItem(string itemId, int minAmount = 1);
        int GetAmount(string itemId);
        ItemModel GetItem(string itemId);
        bool TryGetItem(string itemId, out ItemModel item);

        void AddItem(string itemId, int amount = 1);
        void AddItem(ItemConfigSO config, int amount = 1);
        void RemoveItem(string itemId, int amount = 1);
        bool TryRemoveItem(string itemId, int amount = 1);
        void Clear();

        InventorySaveData ExportSaveData();
        void ImportSaveData(InventorySaveData saveData);
    }
}
