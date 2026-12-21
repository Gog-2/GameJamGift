using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Script.Presentation.WorkFactory
{
    [RequireComponent(typeof(RectTransform), typeof(Image), typeof(CanvasGroup))]
    public sealed class ConveyorItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform _rectTransform;
        private Image _image;
        private CanvasGroup _canvasGroup;
        private RectTransform _playfieldRect;
        private float _beltY;
        private Tween _scaleTween;

        public FactoryTrashItemConfigSO Config { get; private set; }
        public bool IsBeingDragged { get; private set; }
        public bool IsConsumed { get; private set; }
        public RectTransform RectTransform => _rectTransform;

        public void Initialize()
        {
            _rectTransform = GetComponent<RectTransform>();
            _image = GetComponent<Image>();
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        public void Setup(FactoryTrashItemConfigSO config, RectTransform playfieldRect, float startX, float beltY)
        {
            KillScaleTween();

            Config = config;
            _playfieldRect = playfieldRect;
            _beltY = beltY;
            IsBeingDragged = false;
            IsConsumed = false;

            _image.sprite = config.Sprite;
            _image.preserveAspect = true;
            _image.raycastTarget = true;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.alpha = 1f;

            _rectTransform.localScale = Vector3.one;
            _rectTransform.localPosition = new Vector3(startX, beltY, 0f);
        }

        public void MarkConsumed()
        {
            IsConsumed = true;
            IsBeingDragged = false;
            KillScaleTween();
        }

        public void ResetForPool()
        {
            KillScaleTween();
            IsBeingDragged = false;
            IsConsumed = false;
            Config = null;
            _canvasGroup.blocksRaycasts = true;
            _rectTransform.localScale = Vector3.one;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (IsConsumed)
            {
                return;
            }

            IsBeingDragged = true;
            _canvasGroup.blocksRaycasts = false;
            _rectTransform.SetAsLastSibling();

            KillScaleTween();
            _scaleTween = _rectTransform.DOScale(1.12f, 0.1f).SetEase(Ease.OutQuad).SetLink(gameObject);
            UpdateDragPosition(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsBeingDragged || IsConsumed)
            {
                return;
            }

            UpdateDragPosition(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!IsBeingDragged || IsConsumed)
            {
                return;
            }

            IsBeingDragged = false;
            _canvasGroup.blocksRaycasts = true;

            KillScaleTween();
            _scaleTween = _rectTransform.DOScale(1f, 0.1f).SetEase(Ease.OutQuad).SetLink(gameObject);

            Vector3 pos = _rectTransform.localPosition;
            pos.y = _beltY;
            _rectTransform.localPosition = pos;
        }

        private void OnDestroy()
        {
            KillScaleTween();
        }

        private void UpdateDragPosition(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _playfieldRect,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                _rectTransform.localPosition = localPoint;
            }
        }

        private void KillScaleTween()
        {
            if (_scaleTween != null && _scaleTween.IsActive())
            {
                _scaleTween.Kill();
            }

            _scaleTween = null;
        }
    }
}
