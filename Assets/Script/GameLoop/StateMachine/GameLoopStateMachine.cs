using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.StateMachine
{
    public sealed class GameLoopStateMachine : IGameLoopStateMachine
    {
        private static readonly Dictionary<GameStateId, HashSet<GameStateId>> AllowedTransitions = new()
        {
            [GameStateId.None] = new HashSet<GameStateId> { GameStateId.DayStart },
            [GameStateId.DayStart] = new HashSet<GameStateId> { GameStateId.PhoneHub },
            [GameStateId.PhoneHub] = new HashSet<GameStateId> { GameStateId.Shop, GameStateId.WorkHub, GameStateId.Date },
            [GameStateId.Shop] = new HashSet<GameStateId> { GameStateId.PhoneHub },
            [GameStateId.WorkHub] = new HashSet<GameStateId> { GameStateId.PhoneHub, GameStateId.WorkShift },
            [GameStateId.WorkShift] = new HashSet<GameStateId> { GameStateId.DayEnd },
            [GameStateId.Date] = new HashSet<GameStateId> { GameStateId.DayEnd },
            [GameStateId.DayEnd] = new HashSet<GameStateId> { GameStateId.DayStart, GameStateId.GameOver },
            [GameStateId.GameOver] = new HashSet<GameStateId> { GameStateId.DayStart }
        };

        private readonly Dictionary<GameStateId, IGameState> _states = new();
        private IGameState _currentState;
        private bool _isTransitioning;

        public event Action<GameStateId, GameStateId> StateChanged;

        public GameStateId CurrentStateId => _currentState != null ? _currentState.Id : GameStateId.None;
        public bool IsTransitioning => _isTransitioning;

        public GameLoopStateMachine()
        {
        }

        public GameLoopStateMachine(IReadOnlyList<IGameState> states)
        {
            RegisterStates(states);
        }

        public void RegisterState(IGameState state)
        {
            _states.Add(state.Id, state);
        }

        public void RegisterStates(IReadOnlyList<IGameState> states)
        {
            for (int i = 0; i < states.Count; i++)
            {
                RegisterState(states[i]);
            }
        }

        public bool IsTransitionAllowed(GameStateId from, GameStateId to)
        {
            return AllowedTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to);
        }

        public async UniTask<bool> TransitionToAsync(GameStateId targetStateId, CancellationToken ct)
        {
            if (_isTransitioning)
            {
                return false;
            }

            GameStateId previousId = CurrentStateId;
            if (!IsTransitionAllowed(previousId, targetStateId))
            {
                throw new InvalidOperationException(
                    $"Transition from '{previousId}' to '{targetStateId}' is not allowed.");
            }

            if (!_states.TryGetValue(targetStateId, out var nextState))
            {
                throw new KeyNotFoundException($"State '{targetStateId}' is not registered.");
            }

            _isTransitioning = true;
            try
            {
                if (_currentState != null)
                {
                    await _currentState.ExitAsync(ct);
                }

                _currentState = nextState;
                await _currentState.EnterAsync(ct);
            }
            finally
            {
                _isTransitioning = false;
            }

            StateChanged?.Invoke(previousId, targetStateId);

            if (nextState is IPostEnterState postEnterState)
            {
                await postEnterState.OnAfterEnterAsync(ct);
            }

            return true;
        }
    }
}
