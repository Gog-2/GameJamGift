using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Script.Presentation.UI.Phone;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Script.Presentation.UI.MainMenu
{
    public sealed class MainMenuView : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] private string _gameplaySceneName = "GamePlay";

        [Header("UI")]
        [SerializeField] private UnityEngine.UI.Button _playButton;
        [SerializeField] private PhoneRootAnimator _phoneAnimator;

        [Header("Audio")]
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioClip _clickSfx;

        private bool _isStarting;

        private void Awake()
        {
            if (_phoneAnimator != null)
            {
                _phoneAnimator.Initialize();
            }
        }

        private void OnEnable()
        {
            if (_playButton != null)
            {
                _playButton.onClick.AddListener(HandlePlayClicked);
            }
        }

        private void OnDisable()
        {
            if (_playButton != null)
            {
                _playButton.onClick.RemoveListener(HandlePlayClicked);
            }
        }

        private void Start()
        {
            if (_phoneAnimator != null)
            {
                _phoneAnimator.SetHiddenImmediate();
                ShowPhoneOnStartAsync(destroyCancellationToken).Forget();
            }
        }

        private async UniTaskVoid ShowPhoneOnStartAsync(CancellationToken ct)
        {
            try
            {
                await _phoneAnimator.ShowPhoneAsync(ct);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void HandlePlayClicked()
        {
            if (_isStarting)
            {
                return;
            }

            _isStarting = true;
            if (_playButton != null)
            {
                _playButton.interactable = false;
            }

            if (_sfxSource != null && _clickSfx != null)
            {
                _sfxSource.PlayOneShot(_clickSfx);
            }

            StartGameAsync(destroyCancellationToken).Forget();
        }

        private async UniTaskVoid StartGameAsync(CancellationToken ct)
        {
            try
            {
                if (_phoneAnimator != null)
                {
                    await _phoneAnimator.HidePhoneAsync(ct);
                }

                SceneManager.LoadScene(_gameplaySceneName);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
