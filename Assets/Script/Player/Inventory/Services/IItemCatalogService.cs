using System.Collections.Generic;
using Script.Player.Inventory.Configs;

namespace Script.Player.Inventory.Services
{
    public interface IItemCatalogService
    {
        IReadOnlyCollection<ItemConfigSO> AllConfigs { get; }
        ItemConfigSO GetConfig(string itemId);
        bool TryGetConfig(string itemId, out ItemConfigSO config);
        bool Contains(string itemId);
    }
}
