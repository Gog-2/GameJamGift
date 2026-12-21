using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Script.Presentation.UI.Date
{
    public sealed class CharacterGiftDropZone : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _highlightImage;
        [SerializeField] private Color _normalColor = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color _hoverColor = new Color(1f, 0.92f, 0.55f, 0.35f);

        public event Action<string> GiftDropped;

        public void SetHighlightSprite(Sprite sprite)
        {
            _highlightImage.sprite = sprite;
            _highlightImage.enabled = sprite != null;
            ResetHighlight();
        }

        public void Initialize()
        {
            ResetHighlight();
        }

        private void OnDisable()
        {
            ResetHighlight();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData.pointerDrag != null &&
                eventData.pointerDrag.TryGetComponent<DraggableGiftSlot>(out _))
            {
                _highlightImage.color = _hoverColor;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ResetHighlight();
        }

        public void OnDrop(PointerEventData eventData)
        {
            ResetHighlight();

            if (eventData.pointerDrag == null)
            {
                return;
            }

            if (eventData.pointerDrag.TryGetComponent(out DraggableGiftSlot slot) &&
                !string.IsNullOrEmpty(slot.ItemId))
            {
                GiftDropped?.Invoke(slot.ItemId);
            }
        }

        private void ResetHighlight()
        {
            _highlightImage.color = _normalColor;
        }
    }
}
