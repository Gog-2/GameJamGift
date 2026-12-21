using System.Collections.Generic;
using Script.Player.Inventory;
using Script.Player.Inventory.Services;
using TMPro;
using UnityEngine;

namespace Script.Presentation.UI.Phone
{
    public sealed class PhoneInventoryView : MonoBehaviour
    {
        [SerializeField] private Transform _itemsContainer;
        [SerializeField] private InventoryItemSlotView _slotTemplate;
        [SerializeField] private GameObject _emptyStateObject;
        [SerializeField] private TMP_Text _totalCountText;
        [SerializeField] private Sprite _fallbackIcon;

        private readonly List<InventoryItemSlotView> _spawnedSlots = new();
        private IItemCatalogService _catalogService;
        private IInventoryService _inventoryService;
        private bool _subscribed;

        public void Initialize(IItemCatalogService catalogService, IInventoryService inventoryService)
        {
            Unsubscribe();
            _catalogService = catalogService;
            _inventoryService = inventoryService;
            _slotTemplate.gameObject.SetActive(false);

            if (isActiveAndEnabled)
            {
                Subscribe();
                Refresh();
            }
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Refresh()
        {
            int index = 0;
            int totalAmount = 0;

            foreach (ItemModel item in _inventoryService.Items)
            {
                InventoryItemSlotView slot;
                if (index < _spawnedSlots.Count)
                {
                    slot = _spawnedSlots[index];
                }
                else
                {
                    slot = Instantiate(_slotTemplate, _itemsContainer);
                    _spawnedSlots.Add(slot);
                }

                Sprite icon = _fallbackIcon;
                if (_catalogService.TryGetConfig(item.ItemId, out var config) && config.Icon != null)
                {
                    icon = config.Icon;
                }

                slot.gameObject.SetActive(true);
                slot.Bind(item, icon);

                totalAmount += item.Amount;
                index++;
            }

            for (int i = index; i < _spawnedSlots.Count; i++)
            {
                _spawnedSlots[i].gameObject.SetActive(false);
            }

            _emptyStateObject.SetActive(index == 0);
            _totalCountText.text = $"{totalAmount} шт.";
        }

        private void Subscribe()
        {
            if (_subscribed)
            {
                return;
            }

            _inventoryService.InventoryChanged += Refresh;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            _inventoryService.InventoryChanged -= Refresh;
            _subscribed = false;
        }
    }
}
