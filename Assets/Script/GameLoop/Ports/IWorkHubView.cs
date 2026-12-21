using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.Ports
{
    public interface IWorkHubView
    {
        event Action<string> UpgradeBuyRequested;
        event Action<string> ShiftSelected;
        event Action StartShiftRequested;
        event Action BackRequested;

        void Refresh();
        UniTask ShowAsync(CancellationToken ct);
        UniTask HideAsync(CancellationToken ct);
    }
}
