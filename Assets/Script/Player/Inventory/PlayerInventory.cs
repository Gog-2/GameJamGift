using Script.Player.Inventory.Configs;
using Script.Player.Inventory.Services;
using UnityEngine;

namespace Script.Player.Inventory
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField] private ItemCatalogSO _itemCatalog;

        public IItemCatalogService CatalogService { get; private set; }
        public IInventoryService InventoryService { get; private set; }

        private void Awake()
        {
            CatalogService = new ItemCatalogService(_itemCatalog);
            InventoryService = new InventoryService(CatalogService);
        }
    }
}
