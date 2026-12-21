using Script.Player.Inventory.Services;
using UnityEngine;

namespace Script.Player.Inventory
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        public IItemCatalogService CatalogService { get; private set; }
        public IInventoryService InventoryService { get; private set; }

        public void Initialize(IItemCatalogService catalogService, IInventoryService inventoryService)
        {
            CatalogService = catalogService;
            InventoryService = inventoryService;
        }
    }
}
