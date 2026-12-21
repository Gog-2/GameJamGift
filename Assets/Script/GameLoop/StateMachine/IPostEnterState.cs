using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.StateMachine
{
    public interface IPostEnterState
    {
        UniTask OnAfterEnterAsync(CancellationToken ct);
    }
}
