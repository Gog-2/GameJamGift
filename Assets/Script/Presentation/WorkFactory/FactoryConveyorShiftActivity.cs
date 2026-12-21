using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Ports;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Script.Presentation.WorkFactory
{
    public sealed class FactoryConveyorShiftActivity : MonoBehaviour, IWorkShiftActivity
    {
        [Header("Root & Layout")]
        [SerializeField] private GameObject _root;
        [SerializeField] private RectTransform _playfieldRect;
        [SerializeField] private RectTransform _itemsLayer;
        [SerializeField] private ConveyorItem _itemTemplate;

        [Header("Gameplay")]
        [SerializeField] private FactoryTrashItemConfigSO[] _trashItems;
        [SerializeField] private TrashBinDropZone[] _bins;
        [SerializeField, Min(50f)] private float _baseSpeedPixelsPerSecond = 260f;
        [SerializeField, Range(-0.5f, 0.5f)] private float _beltNormalizedY = -0.27f;
        [SerializeField, Range(-0.6f, 0f)] private float _spawnNormalizedX = -0.54f;
        [SerializeField, Range(0f, 0.6f)] private float _shredderNormalizedX = 0.36f;

        [Header("HUD")]
        [SerializeField] private TMP_Text _timerText;
        [SerializeField] private Image _timerFillImage;
        [SerializeField] private TMP_Text _earnedText;
        [SerializeField] private TMP_Text _statsText;
        [SerializeField] private TMP_Text _feedbackText;

        public event Action<float> RemainingTimeChanged;
        public event Action<int> EarnedMoneyChanged;

        private readonly List<ConveyorItem> _activeItems = new();
        private ObjectPool<ConveyorItem> _pool;
        private UniTaskCompletionSource<WorkShiftResult> _shiftTcs;
        private WorkShiftModifiers _modifiers;
        private float _remainingTime;
        private float _spawnTimer;
        private int _lastDisplayedSeconds = -1;
        private int _earnedMoney;
        private int _sortedCount;
        private int _missedCount;
        private bool _isRunning;
        private bool _binsSubscribed;
        private bool _isDestroyed;

        public void Initialize()
        {
            _itemTemplate.gameObject.SetActive(false);
            for (int i = 0; i < _bins.Length; i++)
            {
                _bins[i].Initialize();
            }

            _pool = new ObjectPool<ConveyorItem>(
                CreatePoolItem,
                OnGetPoolItem,
                OnReleasePoolItem,
                OnDestroyPoolItem,
                collectionCheck: true,
                defaultCapacity: 12,
                maxSize: 32);
            _root.SetActive(false);
        }

        private void OnDestroy()
        {
            _isDestroyed = true;
            UnsubscribeBins();
            _activeItems.Clear();
            _pool.Dispose();
        }

        public async UniTask<WorkShiftResult> RunShiftAsync(WorkShiftModifiers modifiers, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            _modifiers = modifiers;
            _remainingTime = modifiers.ShiftDurationSeconds;
            _spawnTimer = 0.35f;
            _lastDisplayedSeconds = -1;
            _earnedMoney = 0;
            _sortedCount = 0;
            _missedCount = 0;
            _isRunning = true;

            _root.SetActive(true);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_playfieldRect);

            SubscribeBins();
            _feedbackText.text = "Перетаскивайте мусор с нижней ленты в правильную урну";
            RefreshTimerHud();
            RefreshScoreHud();

            _shiftTcs = new UniTaskCompletionSource<WorkShiftResult>();
            try
            {
                using (ct.Register(CancelShift))
                {
                    return await _shiftTcs.Task;
                }
            }
            finally
            {
                StopShiftInternal();
            }
        }

        private void Update()
        {
            if (!_isRunning)
            {
                return;
            }

            float dt = Time.deltaTime;
            _remainingTime -= dt;
            if (_remainingTime <= 0f)
            {
                _remainingTime = 0f;
                RefreshTimerHud();
                RemainingTimeChanged?.Invoke(0f);

                var result = new WorkShiftResult(_earnedMoney, _sortedCount, _missedCount);
                _isRunning = false;
                _shiftTcs.TrySetResult(result);
                return;
            }

            RemainingTimeChanged?.Invoke(_remainingTime);

            _spawnTimer -= dt;
            if (_spawnTimer <= 0f && _trashItems.Length > 0)
            {
                SpawnItem();
                _spawnTimer = _modifiers.SpawnIntervalSeconds;
            }

            float width = _playfieldRect.rect.width;
            float shredderX = width * _shredderNormalizedX;
            float speed = _baseSpeedPixelsPerSecond * _modifiers.ConveyorSpeedMultiplier;
            bool scoreChanged = false;

            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                ConveyorItem item = _activeItems[i];
                if (item.IsBeingDragged || item.IsConsumed)
                {
                    continue;
                }

                Vector3 pos = item.RectTransform.localPosition;
                pos.x += speed * dt;
                item.RectTransform.localPosition = pos;

                if (pos.x >= shredderX)
                {
                    _missedCount++;
                    scoreChanged = true;
                    _feedbackText.text = "Предмет попал в шредер";
                    ReleaseItemAt(i);
                }
            }

            RefreshTimerHud();
            if (scoreChanged)
            {
                RefreshScoreHud();
            }
        }

        private void SpawnItem()
        {
            int index = Random.Range(0, _trashItems.Length);
            FactoryTrashItemConfigSO config = _trashItems[index];

            float width = _playfieldRect.rect.width;
            float height = _playfieldRect.rect.height;
            float startX = width * _spawnNormalizedX;
            float beltY = height * _beltNormalizedY;

            ConveyorItem item = _pool.Get();
            item.Setup(config, _playfieldRect, startX, beltY);
            _activeItems.Add(item);
        }

        private void HandleItemDroppedOnBin(TrashBinDropZone bin, ConveyorItem item)
        {
            if (!_isRunning || item.IsConsumed)
            {
                return;
            }

            int activeIndex = _activeItems.IndexOf(item);
            if (activeIndex < 0)
            {
                return;
            }

            item.MarkConsumed();

            if (bin.Category == item.Config.Category)
            {
                int reward = _modifiers.BaseRewardPerItem + item.Config.BonusReward;
                _sortedCount++;
                _earnedMoney += reward;
                _feedbackText.text = $"Верно! +{reward}";
                bin.PlayCorrectFeedback();
                EarnedMoneyChanged?.Invoke(_earnedMoney);
            }
            else
            {
                _missedCount++;
                _feedbackText.text = "Не та урна";
                bin.PlayWrongFeedback();
            }

            ReleaseItemAt(activeIndex);
            RefreshScoreHud();
        }

        private void RefreshTimerHud()
        {
            float duration = Mathf.Max(1f, _modifiers.ShiftDurationSeconds);
            _timerFillImage.fillAmount = Mathf.Clamp01(_remainingTime / duration);

            int seconds = Mathf.CeilToInt(_remainingTime);
            if (seconds != _lastDisplayedSeconds)
            {
                _lastDisplayedSeconds = seconds;
                _timerText.text = $"{seconds} сек";
            }
        }

        private void RefreshScoreHud()
        {
            _earnedText.text = $"+{_earnedMoney}";
            _statsText.text = $"Верно: {_sortedCount}, мимо: {_missedCount}";
        }

        private void CancelShift()
        {
            _isRunning = false;
            _shiftTcs.TrySetCanceled();
        }

        private void StopShiftInternal()
        {
            _isRunning = false;
            UnsubscribeBins();
            if (!_isDestroyed)
            {
                ReleaseAllActiveItems();
                _root.SetActive(false);
            }
        }

        private void ReleaseItemAt(int index)
        {
            ConveyorItem item = _activeItems[index];
            _activeItems.RemoveAt(index);
            _pool.Release(item);
        }

        private void ReleaseAllActiveItems()
        {
            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                ConveyorItem item = _activeItems[i];
                _activeItems.RemoveAt(i);
                _pool.Release(item);
            }
        }

        private ConveyorItem CreatePoolItem()
        {
            ConveyorItem instance = Instantiate(_itemTemplate, _itemsLayer);
            instance.Initialize();
            instance.gameObject.SetActive(false);
            return instance;
        }

        private static void OnGetPoolItem(ConveyorItem item)
        {
            item.gameObject.SetActive(true);
        }

        private static void OnReleasePoolItem(ConveyorItem item)
        {
            item.ResetForPool();
            item.gameObject.SetActive(false);
        }

        private static void OnDestroyPoolItem(ConveyorItem item)
        {
            if (item != null)
            {
                Destroy(item.gameObject);
            }
        }

        private void SubscribeBins()
        {
            if (_binsSubscribed)
            {
                return;
            }

            for (int i = 0; i < _bins.Length; i++)
            {
                _bins[i].ItemDropped += HandleItemDroppedOnBin;
            }

            _binsSubscribed = true;
        }

        private void UnsubscribeBins()
        {
            if (!_binsSubscribed)
            {
                return;
            }

            for (int i = 0; i < _bins.Length; i++)
            {
                _bins[i].ItemDropped -= HandleItemDroppedOnBin;
            }

            _binsSubscribed = false;
        }
    }
}
