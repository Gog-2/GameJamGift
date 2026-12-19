using System;
using System.Collections.Generic;
using Script.Player.Inventory.Configs;

namespace Script.Player.Inventory.Services
{
    public sealed class InventoryService : IInventoryService
    {
        private readonly IItemCatalogService _catalogService;
        private readonly Dictionary<string, ItemModel> _items = new(StringComparer.Ordinal);

        public event Action<ItemModel, int> ItemAdded;
        public event Action<ItemModel, int> ItemRemoved;
        public event Action InventoryChanged;

        public IReadOnlyCollection<ItemModel> Items => _items.Values;
        public int UniqueItemCount => _items.Count;

        public InventoryService(IItemCatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        public bool HasItem(string itemId, int minAmount = 1)
        {
            return _items.TryGetValue(itemId, out var item) && item.Amount >= minAmount;
        }

        public int GetAmount(string itemId)
        {
            return _items.TryGetValue(itemId, out var item) ? item.Amount : 0;
        }

        public ItemModel GetItem(string itemId) => _items[itemId];

        public bool TryGetItem(string itemId, out ItemModel item) => _items.TryGetValue(itemId, out item);

        public void AddItem(string itemId, int amount = 1)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (_items.TryGetValue(itemId, out var existing))
            {
                existing.IncreaseAmount(amount);
                ItemAdded?.Invoke(existing, amount);
                InventoryChanged?.Invoke();
                return;
            }

            var config = _catalogService.GetConfig(itemId);
            var created = new ItemModel(config.ItemId, config.ItemName, config.ItemType, amount);
            _items.Add(config.ItemId, created);
            ItemAdded?.Invoke(created, amount);
            InventoryChanged?.Invoke();
        }

        public void AddItem(ItemConfigSO config, int amount = 1)
        {
            AddItem(config.ItemId, amount);
        }

        public void RemoveItem(string itemId, int amount = 1)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            var item = _items[itemId];
            if (item.Amount < amount)
            {
                throw new InvalidOperationException($"Not enough '{itemId}' in inventory: requested {amount}, available {item.Amount}.");
            }

            ConsumeItem(item, itemId, amount);
        }

        public bool TryRemoveItem(string itemId, int amount = 1)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (!_items.TryGetValue(itemId, out var item) || item.Amount < amount)
            {
                return false;
            }

            ConsumeItem(item, itemId, amount);
            return true;
        }

        private void ConsumeItem(ItemModel item, string itemId, int amount)
        {
            item.DecreaseAmount(amount);
            if (item.Amount == 0)
            {
                _items.Remove(itemId);
            }

            ItemRemoved?.Invoke(item, amount);
            InventoryChanged?.Invoke();
        }

        public void Clear()
        {
            if (_items.Count == 0)
            {
                return;
            }

            _items.Clear();
            InventoryChanged?.Invoke();
        }

        public InventorySaveData ExportSaveData()
        {
            var list = new List<ItemModel>(_items.Count);
            foreach (var item in _items.Values)
            {
                list.Add(item.Clone());
            }

            return new InventorySaveData(list);
        }

        public void ImportSaveData(InventorySaveData saveData)
        {
            _items.Clear();
            var source = saveData.Items;
            _items.EnsureCapacity(source.Count);

            for (int i = 0; i < source.Count; i++)
            {
                var entry = source[i];
                if (entry.Amount <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(saveData), $"Invalid amount {entry.Amount} for item '{entry.ItemId}'.");
                }

                var config = _catalogService.GetConfig(entry.ItemId);
                _items.Add(config.ItemId, new ItemModel(config.ItemId, config.ItemName, config.ItemType, entry.Amount));
            }

            InventoryChanged?.Invoke();
        }
    }
}
