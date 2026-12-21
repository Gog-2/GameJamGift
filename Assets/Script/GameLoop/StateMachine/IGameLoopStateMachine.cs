using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.StateMachine
{
    public interface IGameLoopStateMachine
    {
        event Action<GameStateId, GameStateId> StateChanged;

        GameStateId CurrentStateId { get; }
        bool IsTransitioning { get; }

        bool IsTransitionAllowed(GameStateId from, GameStateId to);
        UniTask<bool> TransitionToAsync(GameStateId targetStateId, CancellationToken ct);
    }
}
