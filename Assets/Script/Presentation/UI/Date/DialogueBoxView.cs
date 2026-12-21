using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Script.Presentation.UI.Date
{
    public sealed class DialogueBoxView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private GameObject _speakerBadge;
        [SerializeField] private TMP_Text _speakerText;
        [SerializeField] private TMP_Text _lineText;
        [SerializeField] private Button _continueButton;
        [SerializeField] private GameObject _continueHint;
        [SerializeField] private Transform _choicesContainer;
        [SerializeField] private Button _choiceButtonTemplate;

        private readonly List<Button> _spawnedChoiceButtons = new();
        private readonly List<TMP_Text> _spawnedChoiceLabels = new();
        private bool _isDestroyed;

        public void Initialize()
        {
            _choiceButtonTemplate.gameObject.SetActive(false);
            _root.SetActive(false);
        }

        private void OnDestroy()
        {
            _isDestroyed = true;
        }

        public async UniTask ShowLineAsync(string speaker, string line, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            _choiceButtonTemplate.gameObject.SetActive(false);
            _root.SetActive(true);
            HideChoices();

            bool hasSpeaker = !string.IsNullOrWhiteSpace(speaker);
            _speakerBadge.SetActive(hasSpeaker);
            _speakerText.text = hasSpeaker ? speaker : string.Empty;
            _lineText.gameObject.SetActive(true);
            _lineText.text = line;
            _continueHint.SetActive(true);
            _continueButton.interactable = true;

            var tcs = new UniTaskCompletionSource();
            void OnContinue() => tcs.TrySetResult();

            _continueButton.onClick.AddListener(OnContinue);
            try
            {
                using (ct.Register(() => tcs.TrySetCanceled(ct)))
                {
                    await tcs.Task;
                }
            }
            finally
            {
                if (!_isDestroyed)
                {
                    _continueButton.onClick.RemoveListener(OnContinue);
                }
            }
        }

        public async UniTask<int> ShowChoicesAsync(IReadOnlyList<string> options, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            _choiceButtonTemplate.gameObject.SetActive(false);
            _root.SetActive(true);
            _speakerBadge.SetActive(false);
            _lineText.gameObject.SetActive(false);
            _continueHint.SetActive(false);
            _continueButton.interactable = false;
            _choicesContainer.gameObject.SetActive(true);

            var tcs = new UniTaskCompletionSource<int>();

            for (int i = 0; i < options.Count; i++)
            {
                int capturedIndex = i;
                Button btn;
                TMP_Text label;
                if (i < _spawnedChoiceButtons.Count)
                {
                    btn = _spawnedChoiceButtons[i];
                    label = _spawnedChoiceLabels[i];
                }
                else
                {
                    btn = Instantiate(_choiceButtonTemplate, _choicesContainer);
                    label = btn.GetComponentInChildren<TMP_Text>(true);
                    _spawnedChoiceButtons.Add(btn);
                    _spawnedChoiceLabels.Add(label);
                }

                btn.gameObject.SetActive(true);
                label.text = options[i];

                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => tcs.TrySetResult(capturedIndex));
            }

            for (int i = options.Count; i < _spawnedChoiceButtons.Count; i++)
            {
                _spawnedChoiceButtons[i].gameObject.SetActive(false);
            }

            try
            {
                using (ct.Register(() => tcs.TrySetCanceled(ct)))
                {
                    return await tcs.Task;
                }
            }
            finally
            {
                HideChoices();
            }
        }

        public void Hide()
        {
            if (_isDestroyed)
            {
                return;
            }

            HideChoices();
            _root.SetActive(false);
        }

        private void HideChoices()
        {
            if (_isDestroyed)
            {
                return;
            }

            for (int i = 0; i < _spawnedChoiceButtons.Count; i++)
            {
                Button btn = _spawnedChoiceButtons[i];
                btn.onClick.RemoveAllListeners();
                btn.gameObject.SetActive(false);
            }

            _choicesContainer.gameObject.SetActive(false);
        }
    }
}
