using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Script.GameLoop;
using Script.GameLoop.Ports;
using Script.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.Background
{
    public sealed class LocationBackgroundView : MonoBehaviour, IBackgroundView
    {
        [Serializable]
        public struct LocationEntry
        {
            public LocationId LocationId;
            public Sprite Sprite;
            public Color Tint;
            public bool KeepCurrentSprite;
        }

        [SerializeField] private Image _currentLayer;
        [SerializeField] private Image _nextLayer;
        [SerializeField] private AspectRatioFitter _currentFitter;
        [SerializeField] private AspectRatioFitter _nextFitter;
        [SerializeField, Min(0f)] private float _fadeDuration = 0.25f;
        [SerializeField] private LocationEntry[] _locations;

        private LocationId _currentLocation;
        private bool _hasLocation;
        private Tween _activeTween;

        public void Initialize()
        {
            SetAlpha(_nextLayer, 0f);
            _nextLayer.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            KillActiveTween();
        }

        public async UniTask SetLocationAsync(LocationId locationId, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            if (_hasLocation && _currentLocation == locationId)
            {
                return;
            }

            if (!TryGetEntry(locationId, out LocationEntry entry))
            {
                _currentLocation = locationId;
                _hasLocation = true;
                return;
            }

            if (entry.KeepCurrentSprite && _currentLayer.sprite != null)
            {
                _currentLocation = locationId;
                _hasLocation = true;
                return;
            }

            Sprite targetSprite = entry.Sprite != null ? entry.Sprite : _currentLayer.sprite;
            Color targetTint = entry.Tint.a > 0f ? entry.Tint : Color.white;

            if (_hasLocation && _currentLayer.sprite == targetSprite && _currentLayer.color == targetTint)
            {
                _currentLocation = locationId;
                return;
            }

            KillActiveTween();

            if (!_hasLocation || _fadeDuration <= 0f)
            {
                ApplyToLayer(_currentLayer, _currentFitter, targetSprite, targetTint, 1f);
                _nextLayer.gameObject.SetActive(false);
                _currentLocation = locationId;
                _hasLocation = true;
                return;
            }

            _nextLayer.gameObject.SetActive(true);
            ApplyToLayer(_nextLayer, _nextFitter, targetSprite, targetTint, 0f);

            Tween tween = _nextLayer.DOFade(1f, _fadeDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
            tween.OnKill(() =>
            {
                if (_activeTween == tween)
                {
                    _activeTween = null;
                }
            });
            _activeTween = tween;

            try
            {
                await TweenAwaiter.AwaitAsync(tween, ct);
            }
            finally
            {
                if (_activeTween == tween)
                {
                    _activeTween = null;
                }
            }

            ApplyToLayer(_currentLayer, _currentFitter, targetSprite, targetTint, 1f);
            SetAlpha(_nextLayer, 0f);
            _nextLayer.gameObject.SetActive(false);

            _currentLocation = locationId;
            _hasLocation = true;
        }

        private bool TryGetEntry(LocationId locationId, out LocationEntry entry)
        {
            for (int i = 0; i < _locations.Length; i++)
            {
                if (_locations[i].LocationId == locationId)
                {
                    entry = _locations[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        private static void ApplyToLayer(Image layer, AspectRatioFitter fitter, Sprite sprite, Color tint, float alpha)
        {
            layer.sprite = sprite;
            tint.a = alpha;
            layer.color = tint;

            float ratio = 16f / 9f;
            if (sprite != null && sprite.rect.height > 0f)
            {
                ratio = sprite.rect.width / sprite.rect.height;
            }

            fitter.aspectRatio = ratio;
        }

        private static void SetAlpha(Image image, float alpha)
        {
            Color color = image.color;
            color.a = alpha;
            image.color = color;
        }

        private void KillActiveTween()
        {
            if (_activeTween != null && _activeTween.IsActive())
            {
                _activeTween.Kill();
            }

            _activeTween = null;
        }
    }
}
