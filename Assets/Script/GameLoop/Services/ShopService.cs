using System;
using System.Collections.Generic;
using Script.Player.Inventory.Configs;
using Script.Player.Inventory.Services;

namespace Script.GameLoop.Services
{
    public sealed class ShopService : IShopService
    {
        private readonly IItemCatalogService _catalogService;
        private readonly IInventoryService _inventoryService;
        private readonly IWalletService _walletService;
        private readonly IDayService _dayService;

        public event Action<ItemConfigSO, int> ItemPurchased;

        public IReadOnlyCollection<ItemConfigSO> AvailableItems => _catalogService.AllConfigs;

        public ShopService(
            IItemCatalogService catalogService,
            IInventoryService inventoryService,
            IWalletService walletService,
            IDayService dayService)
        {
            _catalogService = catalogService;
            _inventoryService = inventoryService;
            _walletService = walletService;
            _dayService = dayService;
        }

        public int GetPrice(string itemId)
        {
            var config = _catalogService.GetConfig(itemId);
            return _dayService.GetEffectivePrice(config);
        }

        public int GetPrice(ItemConfigSO item)
        {
            return _dayService.GetEffectivePrice(item);
        }

        public bool CanPurchase(string itemId)
        {
            if (!_catalogService.TryGetConfig(itemId, out var config))
            {
                return false;
            }

            int price = _dayService.GetEffectivePrice(config);
            return _walletService.CanAfford(price);
        }

        public bool TryPurchase(string itemId, out int paidPrice)
        {
            paidPrice = 0;
            if (!_catalogService.TryGetConfig(itemId, out var config))
            {
                return false;
            }

            int price = _dayService.GetEffectivePrice(config);
            if (!_walletService.TrySpend(price))
            {
                return false;
            }

            _inventoryService.AddItem(config, 1);
            paidPrice = price;
            ItemPurchased?.Invoke(config, paidPrice);
            return true;
        }
    }
}
