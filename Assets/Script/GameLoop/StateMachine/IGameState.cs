using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.StateMachine
{
    public interface IGameState
    {
        GameStateId Id { get; }
        UniTask EnterAsync(CancellationToken ct);
        UniTask ExitAsync(CancellationToken ct);
    }
}
