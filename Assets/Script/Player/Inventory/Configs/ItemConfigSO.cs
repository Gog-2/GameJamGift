using UnityEngine;

namespace Script.Player.Inventory.Configs
{
    [CreateAssetMenu(fileName = "ItemConfig", menuName = "GameJamGift/Inventory/Item Config")]
    public sealed class ItemConfigSO : ScriptableObject
    {
        [SerializeField] private string _itemId;
        [SerializeField] private string _itemName;
        [SerializeField] private TypeItem _itemType;
        [SerializeField] private int _price;
        [SerializeField] private Sprite _icon;

        public string ItemId => _itemId;
        public string ItemName => _itemName;
        public TypeItem ItemType => _itemType;
        public int Price => _price;
        public Sprite Icon => _icon;
    }
}
