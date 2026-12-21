using Script.Player.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Script.Presentation.UI.Date
{
    public sealed class DraggableGiftSlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _amountText;

        private static readonly Color FallbackGhostColor = new(1f, 0.9f, 0.7f, 0.9f);

        private RectTransform _dragLayer;
        private GameObject _dragGhost;
        private RectTransform _dragGhostRect;
        private bool _interactable = true;

        public string ItemId { get; private set; }

        public void Bind(ItemModel item, Sprite icon, RectTransform dragLayer)
        {
            ItemId = item.ItemId;
            _dragLayer = dragLayer;
            _nameText.text = item.ItemName;
            _amountText.text = $"x{item.Amount}";
            _iconImage.sprite = icon;
            _iconImage.enabled = icon != null;
        }

        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            if (!interactable)
            {
                DestroyGhost();
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!_interactable || string.IsNullOrEmpty(ItemId))
            {
                return;
            }

            DestroyGhost();

            _dragGhost = new GameObject("GiftDragGhost", typeof(RectTransform), typeof(Image));
            _dragGhost.transform.SetParent(_dragLayer, false);
            _dragGhostRect = _dragGhost.GetComponent<RectTransform>();
            _dragGhostRect.sizeDelta = new Vector2(110f, 110f);

            Image ghostImage = _dragGhost.GetComponent<Image>();
            ghostImage.sprite = _iconImage.sprite;
            ghostImage.color = _iconImage.sprite != null ? Color.white : FallbackGhostColor;
            ghostImage.preserveAspect = true;
            ghostImage.raycastTarget = false;

            UpdateGhostPosition(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragGhostRect == null)
            {
                return;
            }

            UpdateGhostPosition(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            DestroyGhost();
        }

        private void OnDisable()
        {
            DestroyGhost();
        }

        private void OnDestroy()
        {
            DestroyGhost();
        }

        private void UpdateGhostPosition(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _dragLayer,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                _dragGhostRect.localPosition = localPoint;
            }
        }

        private void DestroyGhost()
        {
            if (_dragGhost != null)
            {
                Destroy(_dragGhost);
                _dragGhost = null;
                _dragGhostRect = null;
            }
        }
    }
}
