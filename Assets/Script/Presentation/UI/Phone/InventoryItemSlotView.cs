using Script.Player.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Phone
{
    public sealed class InventoryItemSlotView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _typeText;
        [SerializeField] private TMP_Text _amountText;

        public void Bind(ItemModel item, Sprite icon)
        {
            _nameText.text = item.ItemName;
            _typeText.text = ItemTypeLabels.GetRussianLabel(item.ItemType);
            _amountText.text = $"x{item.Amount}";
            _iconImage.sprite = icon;
            _iconImage.enabled = icon != null;
        }
    }
}
