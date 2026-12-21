using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.Ports
{
    public interface IDayEndView
    {
        event Action NextDayRequested;

        void Refresh();
        UniTask ShowAsync(CancellationToken ct);
        UniTask HideAsync(CancellationToken ct);
    }
}
