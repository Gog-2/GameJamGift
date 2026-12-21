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
    public sealed class GameOverView : MonoBehaviour, IGameOverView
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _summaryText;
        [SerializeField] private Button _restartButton;

        public event Action RestartRequested;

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
            _titleText.text = $"Финал: пройдено {_dayService.MaxDays} дней";

            var sb = new StringBuilder();
            sb.AppendLine($"Итоговый баланс: {_walletService.Balance}");
            sb.AppendLine();
            sb.AppendLine("Итоги отношений:");

            foreach (GirlConfigSO girl in _relationshipService.AllGirls)
            {
                int points = _relationshipService.GetPoints(girl.GirlId);
                float progress = _relationshipService.GetNormalizedProgress(girl.GirlId);
                string status;
                if (points >= girl.MaxPoints)
                {
                    status = "Полная симпатия";
                }
                else if (progress >= girl.PositiveThresholdRatio)
                {
                    status = "Хорошие отношения";
                }
                else if (points >= 0)
                {
                    status = "Нейтрально";
                }
                else
                {
                    status = "Холодно";
                }

                sb.AppendLine($"- {girl.DisplayName}: {points} / {girl.MaxPoints} ({status})");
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
            await TweenAwaiter.AwaitAsync(_canvasGroup.DOFade(1f, 0.25f).SetLink(gameObject), ct);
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

            _restartButton.onClick.AddListener(HandleRestartClicked);
            _listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!_listenersBound)
            {
                return;
            }

            _restartButton.onClick.RemoveListener(HandleRestartClicked);
            _listenersBound = false;
        }

        private void HandleRestartClicked()
        {
            RestartRequested?.Invoke();
        }
    }
}
