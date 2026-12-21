using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace Script.Presentation.UI.Phone
{
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class PhoneRootAnimator : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _duration = 0.28f;
        [SerializeField] private float _hiddenOffsetY = -900f;

        private RectTransform _rectTransform;
        private CanvasGroup _canvasGroup;
        private float _shownY;
        private bool _isShown;
        private bool _initialized;
        private Sequence _activeSequence;

        public void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _rectTransform = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>();
            _shownY = _rectTransform.anchoredPosition.y;
            _initialized = true;
        }

        private void OnDestroy()
        {
            KillSequence();
        }

        public void SetHiddenImmediate()
        {
            KillSequence();
            Vector2 pos = _rectTransform.anchoredPosition;
            pos.y = _shownY + _hiddenOffsetY;
            _rectTransform.anchoredPosition = pos;
            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
            _isShown = false;
            gameObject.SetActive(false);
        }

        public async UniTask ShowPhoneAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (_isShown && gameObject.activeSelf && _activeSequence == null)
            {
                return;
            }

            KillSequence();
            gameObject.SetActive(true);
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = true;

            if (_duration <= 0f)
            {
                Vector2 pos = _rectTransform.anchoredPosition;
                pos.y = _shownY;
                _rectTransform.anchoredPosition = pos;
                _canvasGroup.alpha = 1f;
                _canvasGroup.interactable = true;
                _isShown = true;
                return;
            }

            if (!_isShown)
            {
                Vector2 startPos = _rectTransform.anchoredPosition;
                startPos.y = _shownY + _hiddenOffsetY;
                _rectTransform.anchoredPosition = startPos;
                _canvasGroup.alpha = 0f;
            }

            Sequence seq = DOTween.Sequence().SetLink(gameObject);
            seq.Join(_rectTransform.DOAnchorPosY(_shownY, _duration).SetEase(Ease.OutCubic));
            seq.Join(_canvasGroup.DOFade(1f, _duration * 0.7f));
            _activeSequence = seq;

            try
            {
                await TweenAwaiter.AwaitAsync(seq, ct);
            }
            finally
            {
                if (_activeSequence == seq)
                {
                    _activeSequence = null;
                }
            }

            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;
            _isShown = true;
        }

        public async UniTask HidePhoneAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (!_isShown && !gameObject.activeSelf)
            {
                return;
            }

            KillSequence();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            if (_duration <= 0f)
            {
                SetHiddenImmediate();
                return;
            }

            Sequence seq = DOTween.Sequence().SetLink(gameObject);
            seq.Join(_rectTransform.DOAnchorPosY(_shownY + _hiddenOffsetY, _duration).SetEase(Ease.InCubic));
            seq.Join(_canvasGroup.DOFade(0f, _duration * 0.7f));
            _activeSequence = seq;

            try
            {
                await TweenAwaiter.AwaitAsync(seq, ct);
            }
            finally
            {
                if (_activeSequence == seq)
                {
                    _activeSequence = null;
                }
            }

            _isShown = false;
            gameObject.SetActive(false);
        }

        private void KillSequence()
        {
            if (_activeSequence != null && _activeSequence.IsActive())
            {
                _activeSequence.Kill();
            }

            _activeSequence = null;
        }
    }
}
