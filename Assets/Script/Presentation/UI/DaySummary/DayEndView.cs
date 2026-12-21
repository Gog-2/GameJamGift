using System;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Script.GameLoop.Configs;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.DaySummary
{
    public sealed class DayEndView : MonoBehaviour, IDayEndView
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _summaryText;
        [SerializeField] private Button _nextDayButton;
        [SerializeField] private TMP_Text _nextDayButtonLabel;

        public event Action NextDayRequested;

        private IDayService _dayService;
        private IWalletService _walletService;
        private IRelationshipService _relationshipService;
        private bool _listenersBound;

        public void Initialize(
            IDayService dayService,
            IWalletService walletService,
            IRelationshipService relationshipService)
        {
            _dayService = dayService;
            _walletService = walletService;
            _relationshipService = relationshipService;
            _root.SetActive(false);
        }

        public void Refresh()
        {
            _titleText.text = $"Итоги дня {_dayService.CurrentDay} / {_dayService.MaxDays}";
            _nextDayButtonLabel.text = _dayService.IsFinalDay ? "К финалу" : "Новый день";

            var sb = new StringBuilder();
            sb.AppendLine($"Баланс: {_walletService.Balance}");
            sb.AppendLine($"Заработано сегодня: +{_walletService.EarnedToday}");
            sb.AppendLine($"Потрачено сегодня: -{_walletService.SpentToday}");
            sb.AppendLine();
            sb.AppendLine("Отношения:");

            foreach (GirlConfigSO girl in _relationshipService.AllGirls)
            {
                int points = _relationshipService.GetPoints(girl.GirlId);
                int delta = _relationshipService.GetPointsDeltaToday(girl.GirlId);
                string deltaText = delta > 0 ? $"+{delta}" : delta.ToString();
                sb.AppendLine($"- {girl.DisplayName}: {points} / {girl.MaxPoints} (за день: {deltaText})");
            }

            _summaryText.text = sb.ToString();
        }

        public async UniTask ShowAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            _root.SetActive(true);
            BindListeners();

            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;
            await TweenAwaiter.AwaitAsync(_canvasGroup.DOFade(1f, 0.22f).SetLink(gameObject), ct);
        }

        public UniTask HideAsync(CancellationToken ct)
        {
            UnbindListeners();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
            _root.SetActive(false);
            return UniTask.CompletedTask;
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        private void BindListeners()
        {
            if (_listenersBound)
            {
                return;
            }

            _nextDayButton.onClick.AddListener(HandleNextDayClicked);
            _listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!_listenersBound)
            {
                return;
            }

            _nextDayButton.onClick.RemoveListener(HandleNextDayClicked);
            _listenersBound = false;
        }

        private void HandleNextDayClicked()
        {
            NextDayRequested?.Invoke();
        }
    }
}
