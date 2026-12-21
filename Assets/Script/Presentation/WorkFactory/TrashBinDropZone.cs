using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Script.Presentation.WorkFactory
{
    public sealed class TrashBinDropZone : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private TrashCategory _category;
        [SerializeField] private Image _highlightImage;
        [SerializeField] private Color _normalColor = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color _hoverColor = new Color(1f, 1f, 1f, 0.25f);
        [SerializeField] private Color _correctColor = new Color(0.35f, 1f, 0.45f, 0.48f);
        [SerializeField] private Color _wrongColor = new Color(1f, 0.35f, 0.35f, 0.48f);

        public event Action<TrashBinDropZone, ConveyorItem> ItemDropped;

        public TrashCategory Category => _category;

        private RectTransform _rectTransform;
        private Tween _colorTween;
        private Tween _motionTween;
        private Vector3 _baseLocalPosition;

        public void Initialize()
        {
            _rectTransform = GetComponent<RectTransform>();
            _baseLocalPosition = _rectTransform.localPosition;
            _highlightImage.color = _normalColor;
        }

        private void OnDestroy()
        {
            KillTweens();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData.pointerDrag == null)
            {
                return;
            }

            if (eventData.pointerDrag.TryGetComponent<ConveyorItem>(out _))
            {
                KillColorTween();
                _highlightImage.color = _hoverColor;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            KillColorTween();
            _highlightImage.color = _normalColor;
        }

        public void OnDrop(PointerEventData eventData)
        {
            KillColorTween();
            _highlightImage.color = _normalColor;

            if (eventData.pointerDrag == null)
            {
                return;
            }

            if (eventData.pointerDrag.TryGetComponent(out ConveyorItem item) && !item.IsConsumed)
            {
                ItemDropped?.Invoke(this, item);
            }
        }

        public void PlayCorrectFeedback()
        {
            KillTweens();
            _rectTransform.localScale = Vector3.one;
            _rectTransform.localPosition = _baseLocalPosition;

            _highlightImage.color = _correctColor;
            _colorTween = _highlightImage.DOColor(_normalColor, 0.28f).SetLink(gameObject);
            _motionTween = _rectTransform.DOPunchScale(new Vector3(0.10f, 0.12f, 0f), 0.22f, 6, 0.6f).SetLink(gameObject);
        }

        public void PlayWrongFeedback()
        {
            KillTweens();
            _rectTransform.localScale = Vector3.one;
            _rectTransform.localPosition = _baseLocalPosition;

            _highlightImage.color = _wrongColor;
            _colorTween = _highlightImage.DOColor(_normalColor, 0.30f).SetLink(gameObject);
            _motionTween = _rectTransform.DOPunchPosition(new Vector3(14f, 0f, 0f), 0.24f, 12, 0.8f).SetLink(gameObject);
        }

        private void KillColorTween()
        {
            if (_colorTween != null && _colorTween.IsActive())
            {
                _colorTween.Kill();
            }

            _colorTween = null;
        }

        private void KillTweens()
        {
            KillColorTween();
            if (_motionTween != null && _motionTween.IsActive())
            {
                _motionTween.Kill();
            }

            _motionTween = null;
        }
    }
}
