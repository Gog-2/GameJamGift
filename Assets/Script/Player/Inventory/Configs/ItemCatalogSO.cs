using System.Collections.Generic;
using UnityEngine;

namespace Script.Player.Inventory.Configs
{
    [CreateAssetMenu(fileName = "ItemCatalog", menuName = "GameJamGift/Inventory/Item Catalog")]
    public sealed class ItemCatalogSO : ScriptableObject
    {
        [SerializeField] private List<ItemConfigSO> _items = new();

        public IReadOnlyList<ItemConfigSO> Items => _items;
    }
}
