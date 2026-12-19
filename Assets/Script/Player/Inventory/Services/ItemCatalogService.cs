using System;
using System.Collections.Generic;
using Script.Player.Inventory.Configs;

namespace Script.Player.Inventory.Services
{
    public sealed class ItemCatalogService : IItemCatalogService
    {
        private readonly Dictionary<string, ItemConfigSO> _configs;

        public IReadOnlyCollection<ItemConfigSO> AllConfigs => _configs.Values;

        public ItemCatalogService(ItemCatalogSO catalog) : this(catalog.Items)
        {
        }

        public ItemCatalogService(IReadOnlyList<ItemConfigSO> configs)
        {
            _configs = new Dictionary<string, ItemConfigSO>(configs.Count, StringComparer.Ordinal);
            for (int i = 0; i < configs.Count; i++)
            {
                var config = configs[i];
                _configs.Add(config.ItemId, config);
            }
        }

        public ItemConfigSO GetConfig(string itemId) => _configs[itemId];

        public bool TryGetConfig(string itemId, out ItemConfigSO config) => _configs.TryGetValue(itemId, out config);

        public bool Contains(string itemId) => _configs.ContainsKey(itemId);
    }
}
