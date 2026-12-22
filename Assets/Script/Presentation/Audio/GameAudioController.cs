using System;
using DG.Tweening;
using Script.GameLoop.StateMachine;
using UnityEngine;

namespace Script.Presentation.Audio
{
    public sealed class GameAudioController : MonoBehaviour
    {
        [Serializable]
        public struct StateMusicEntry
        {
            public GameStateId StateId;
            public AudioClip Clip;
        }

        [Header("Sources")]
        [SerializeField] private AudioSource _musicSourceA;
        [SerializeField] private AudioSource _musicSourceB;
        [SerializeField] private AudioSource _sfxSource;

        [Header("Clips")]
        [SerializeField] private AudioClip _clickSfx;
        [SerializeField] private StateMusicEntry[] _stateMusic;

        [Header("Settings")]
        [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float _sfxVolume = 1f;
        [SerializeField, Min(0f)] private float _musicFadeDuration = 0.5f;

        private IGameLoopStateMachine _stateMachine;
        private AudioSource _activeMusicSource;
        private AudioSource _inactiveMusicSource;
        private AudioClip _currentClip;
        private Sequence _fadeSequence;
        private bool _initialized;

        public void Initialize(IGameLoopStateMachine stateMachine)
        {
            if (_initialized)
            {
                return;
            }

            _stateMachine = stateMachine;
            _activeMusicSource = _musicSourceA;
            _inactiveMusicSource = _musicSourceB;

            ConfigureMusicSource(_musicSourceA);
            ConfigureMusicSource(_musicSourceB);
            ConfigureSfxSource(_sfxSource);
            PreloadMusicClips();

            _stateMachine.StateChanged += OnStateChanged;
            _initialized = true;
        }

        public void PlayClick()
        {
            _sfxSource.PlayOneShot(_clickSfx, _sfxVolume);
        }

        private void OnDestroy()
        {
            KillFadeSequence();

            if (!_initialized)
            {
                return;
            }

            _stateMachine.StateChanged -= OnStateChanged;
            _stateMachine = null;
            _initialized = false;
        }

        private void PreloadMusicClips()
        {
            for (int i = 0; i < _stateMusic.Length; i++)
            {
                AudioClip clip = _stateMusic[i].Clip;
                if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
                {
                    clip.LoadAudioData();
                }
            }
        }

        private void OnStateChanged(GameStateId previousState, GameStateId nextState)
        {
            if (!TryGetMusicClip(nextState, out AudioClip targetClip))
            {
                return;
            }

            TransitionMusic(targetClip);
        }

        private void TransitionMusic(AudioClip targetClip)
        {
            if (_currentClip == targetClip)
            {
                return;
            }

            KillFadeSequence();
            _currentClip = targetClip;

            if (targetClip == null)
            {
                FadeOutActiveSource();
                return;
            }

            if (_musicFadeDuration <= 0f || !_activeMusicSource.isPlaying)
            {
                _inactiveMusicSource.Stop();
                _inactiveMusicSource.clip = null;
                _inactiveMusicSource.volume = 0f;

                _activeMusicSource.clip = targetClip;
                _activeMusicSource.volume = _musicVolume;
                _activeMusicSource.Play();
                return;
            }

            AudioSource outgoing = _activeMusicSource;
            AudioSource incoming = _inactiveMusicSource;
            _activeMusicSource = incoming;
            _inactiveMusicSource = outgoing;

            incoming.Stop();
            incoming.clip = targetClip;
            incoming.volume = 0f;
            incoming.Play();

            Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            sequence.Join(incoming.DOFade(_musicVolume, _musicFadeDuration).SetEase(Ease.OutQuad));
            sequence.Join(outgoing.DOFade(0f, _musicFadeDuration).SetEase(Ease.InQuad));
            sequence.OnComplete(() =>
            {
                outgoing.Stop();
                outgoing.clip = null;
            });
            sequence.OnKill(() =>
            {
                if (_fadeSequence == sequence)
                {
                    _fadeSequence = null;
                }
            });
            _fadeSequence = sequence;
        }

        private void FadeOutActiveSource()
        {
            _inactiveMusicSource.Stop();
            _inactiveMusicSource.clip = null;
            _inactiveMusicSource.volume = 0f;

            if (!_activeMusicSource.isPlaying)
            {
                _activeMusicSource.clip = null;
                _activeMusicSource.volume = 0f;
                return;
            }

            if (_musicFadeDuration <= 0f)
            {
                _activeMusicSource.Stop();
                _activeMusicSource.clip = null;
                _activeMusicSource.volume = 0f;
                return;
            }

            AudioSource outgoing = _activeMusicSource;
            Sequence sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            sequence.Join(outgoing.DOFade(0f, _musicFadeDuration).SetEase(Ease.InQuad));
            sequence.OnComplete(() =>
            {
                outgoing.Stop();
                outgoing.clip = null;
            });
            sequence.OnKill(() =>
            {
                if (_fadeSequence == sequence)
                {
                    _fadeSequence = null;
                }
            });
            _fadeSequence = sequence;
        }

        private bool TryGetMusicClip(GameStateId stateId, out AudioClip clip)
        {
            for (int i = 0; i < _stateMusic.Length; i++)
            {
                if (_stateMusic[i].StateId == stateId)
                {
                    clip = _stateMusic[i].Clip;
                    return true;
                }
            }

            clip = null;
            return false;
        }

        private void KillFadeSequence()
        {
            if (_fadeSequence != null && _fadeSequence.IsActive())
            {
                _fadeSequence.Kill();
            }

            _fadeSequence = null;
        }

        private static void ConfigureMusicSource(AudioSource source)
        {
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
        }

        private static void ConfigureSfxSource(AudioSource source)
        {
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
        }
    }
}
