using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using Script.Player.Inventory;
using Script.Player.Inventory.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Date
{
    public sealed class DateView : MonoBehaviour, IDateView
    {
        [Header("Root")]
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _dragLayer;

        [Header("Girl Selection")]
        [SerializeField] private GameObject _girlSelectionPanel;
        [SerializeField] private Transform _girlCardsContainer;
        [SerializeField] private DateGirlCardView _girlCardTemplate;

        [Header("Date Stage")]
        [SerializeField] private GameObject _dateStagePanel;
        [SerializeField] private Image _characterPortraitImage;
        [SerializeField] private TMP_Text _characterNameText;
        [SerializeField] private CharacterGiftDropZone _giftDropZone;
        [SerializeField] private Image _relationshipFillImage;
        [SerializeField] private RectTransform _relationshipThresholdMarker;
        [SerializeField] private Color _normalRelationshipColor = new Color(0.96f, 0.79f, 0.34f, 1f);
        [SerializeField] private Color _positiveRelationshipColor = new Color(0.96f, 0.45f, 0.64f, 1f);
        [SerializeField] private TMP_Text _relationshipPointsText;

        [Header("Gifts")]
        [SerializeField] private GameObject _giftTrayPanel;
        [SerializeField] private Transform _giftSlotsContainer;
        [SerializeField] private DraggableGiftSlot _giftSlotTemplate;
        [SerializeField] private GameObject _emptyGiftsHint;
        [SerializeField] private Button _talkWithoutGiftButton;
        [SerializeField] private Sprite _fallbackGiftIcon;

        public event Action<string> GirlSelected;
        public event Action<string> GiftDroppedOnCharacter;
        public event Action TalkWithoutGiftRequested;

        private static readonly Color MissingPortraitTint = new(0.86f, 0.80f, 0.94f, 0.90f);

        private readonly List<DateGirlCardView> _spawnedGirlCards = new();
        private readonly List<DraggableGiftSlot> _spawnedGiftSlots = new();
        private IInventoryService _inventoryService;
        private IItemCatalogService _catalogService;
        private IRelationshipService _relationshipService;
        private string _activeGirlId;
        private Sequence _barSequence;
        private Sequence _arrivalSequence;
        private bool _listenersBound;

        public void Initialize(
            IInventoryService inventoryService,
            IItemCatalogService catalogService,
            IRelationshipService relationshipService)
        {
            _inventoryService = inventoryService;
            _catalogService = catalogService;
            _relationshipService = relationshipService;
            _giftDropZone.Initialize();
            _girlCardTemplate.gameObject.SetActive(false);
            _giftSlotTemplate.gameObject.SetActive(false);
            _root.SetActive(false);
        }

        public void ShowGirlSelection(IReadOnlyCollection<GirlConfigSO> girls)
        {
            _girlSelectionPanel.SetActive(true);
            _dateStagePanel.SetActive(false);

            int index = 0;
            foreach (GirlConfigSO girl in girls)
            {
                DateGirlCardView card;
                if (index < _spawnedGirlCards.Count)
                {
                    card = _spawnedGirlCards[index];
                }
                else
                {
                    card = Instantiate(_girlCardTemplate, _girlCardsContainer);
                    _spawnedGirlCards.Add(card);
                }

                card.gameObject.SetActive(true);
                card.Bind(
                    girl,
                    _relationshipService.GetPoints(girl.GirlId),
                    _relationshipService.GetNormalizedProgress(girl.GirlId),
                    HandleGirlSelected);
                index++;
            }

            for (int i = index; i < _spawnedGirlCards.Count; i++)
            {
                _spawnedGirlCards[i].gameObject.SetActive(false);
            }
        }

        public void ShowDateStage(GirlConfigSO girl, bool hasGiftsAvailable)
        {
            _activeGirlId = girl.GirlId;
            _girlSelectionPanel.SetActive(false);
            _dateStagePanel.SetActive(true);

            _characterNameText.text = girl.DisplayName;
            Sprite characterSprite = girl.ResolveCharacterSprite();
            _characterPortraitImage.sprite = characterSprite;
            _giftDropZone.SetHighlightSprite(characterSprite);

            Color targetColor = characterSprite != null ? Color.white : MissingPortraitTint;
            PlayCharacterArrival(targetColor);

            RefreshGifts();
            _emptyGiftsHint.SetActive(!hasGiftsAvailable);
            _giftTrayPanel.SetActive(true);
            _talkWithoutGiftButton.gameObject.SetActive(true);
        }

        public void SetGiftPhaseInteractable(bool interactable)
        {
            _giftTrayPanel.SetActive(interactable);
            _talkWithoutGiftButton.gameObject.SetActive(interactable);
            _talkWithoutGiftButton.interactable = interactable;

            for (int i = 0; i < _spawnedGiftSlots.Count; i++)
            {
                _spawnedGiftSlots[i].SetInteractable(interactable);
            }
        }

        public void RefreshRelationshipBar(string girlId)
        {
            if (!_relationshipService.TryGetGirlConfig(girlId, out GirlConfigSO config))
            {
                return;
            }

            int points = _relationshipService.GetPoints(girlId);
            float targetFill = _relationshipService.GetNormalizedProgress(girlId);
            float threshold = Mathf.Clamp01(config.PositiveThresholdRatio);
            Color targetColor = targetFill >= threshold ? _positiveRelationshipColor : _normalRelationshipColor;

            _relationshipPointsText.text = $"{points} / {config.MaxPoints}";
            _relationshipThresholdMarker.anchorMin = new Vector2(threshold, 0f);
            _relationshipThresholdMarker.anchorMax = new Vector2(threshold, 1f);
            _relationshipThresholdMarker.anchoredPosition = Vector2.zero;

            KillBarTween();
            Sequence sequence = DOTween.Sequence().SetLink(gameObject);
            sequence.Join(_relationshipFillImage.DOFillAmount(targetFill, 0.3f).SetEase(Ease.OutCubic));
            sequence.Join(_relationshipFillImage.DOColor(targetColor, 0.3f).SetEase(Ease.OutCubic));
            sequence.OnKill(() =>
            {
                if (_barSequence == sequence)
                {
                    _barSequence = null;
                }
            });
            _barSequence = sequence;
        }

        public async UniTask ShowAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _root.SetActive(true);
            BindListeners();

            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;
            await TweenAwaiter.AwaitAsync(_canvasGroup.DOFade(1f, 0.2f).SetLink(gameObject), ct);
        }

        public UniTask HideAsync(CancellationToken ct)
        {
            UnbindListeners();
            KillBarTween();
            KillArrivalSequence();
            _activeGirlId = null;
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
            _root.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnDestroy()
        {
            UnbindListeners();
            KillBarTween();
            KillArrivalSequence();
        }

        private void RefreshGifts()
        {
            int index = 0;
            foreach (ItemModel item in _inventoryService.Items)
            {
                DraggableGiftSlot slot;
                if (index < _spawnedGiftSlots.Count)
                {
                    slot = _spawnedGiftSlots[index];
                }
                else
                {
                    slot = Instantiate(_giftSlotTemplate, _giftSlotsContainer);
                    _spawnedGiftSlots.Add(slot);
                }

                Sprite icon = _fallbackGiftIcon;
                if (_catalogService.TryGetConfig(item.ItemId, out var config) && config.Icon != null)
                {
                    icon = config.Icon;
                }

                slot.gameObject.SetActive(true);
                slot.Bind(item, icon, _dragLayer);
                slot.SetInteractable(true);
                index++;
            }

            for (int i = index; i < _spawnedGiftSlots.Count; i++)
            {
                _spawnedGiftSlots[i].gameObject.SetActive(false);
            }
        }

        private void BindListeners()
        {
            if (_listenersBound)
            {
                return;
            }

            _giftDropZone.GiftDropped += HandleGiftDropped;
            _talkWithoutGiftButton.onClick.AddListener(HandleTalkWithoutGiftClicked);
            _relationshipService.PointsChanged += HandlePointsChanged;
            _listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!_listenersBound)
            {
                return;
            }

            _giftDropZone.GiftDropped -= HandleGiftDropped;
            _talkWithoutGiftButton.onClick.RemoveListener(HandleTalkWithoutGiftClicked);
            _relationshipService.PointsChanged -= HandlePointsChanged;
            _listenersBound = false;
        }

        private void HandlePointsChanged(string girlId, int totalPoints, int delta)
        {
            if (!string.IsNullOrEmpty(_activeGirlId) &&
                string.Equals(_activeGirlId, girlId, StringComparison.OrdinalIgnoreCase))
            {
                RefreshRelationshipBar(girlId);
            }
        }

        private void PlayCharacterArrival(Color targetColor)
        {
            KillArrivalSequence();

            RectTransform portraitRect = _characterPortraitImage.rectTransform;
            portraitRect.localScale = new Vector3(0.95f, 0.95f, 1f);
            Color startColor = targetColor;
            startColor.a = 0f;
            _characterPortraitImage.color = startColor;

            Sequence sequence = DOTween.Sequence().SetLink(gameObject);
            sequence.Join(_characterPortraitImage.DOFade(targetColor.a, 0.25f).SetEase(Ease.OutQuad));
            sequence.Join(portraitRect.DOScale(Vector3.one, 0.28f).SetEase(Ease.OutBack));
            sequence.OnKill(() =>
            {
                if (_arrivalSequence == sequence)
                {
                    _arrivalSequence = null;
                }
            });
            _arrivalSequence = sequence;
        }

        private void KillArrivalSequence()
        {
            if (_arrivalSequence != null && _arrivalSequence.IsActive())
            {
                _arrivalSequence.Kill();
            }

            _arrivalSequence = null;
        }

        private void HandleGirlSelected(string girlId)
        {
            GirlSelected?.Invoke(girlId);
        }

        private void HandleGiftDropped(string itemId)
        {
            GiftDroppedOnCharacter?.Invoke(itemId);
        }

        private void HandleTalkWithoutGiftClicked()
        {
            TalkWithoutGiftRequested?.Invoke();
        }

        private void KillBarTween()
        {
            if (_barSequence != null && _barSequence.IsActive())
            {
                _barSequence.Kill();
            }

            _barSequence = null;
        }
    }
}
