using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.Ports
{
    public interface IPhoneHubView
    {
        event Action ShopRequested;
        event Action WorkHubRequested;
        event Action DateRequested;
        event Action<string> DateGirlSelected;

        void Refresh();
        UniTask ShowAsync(CancellationToken ct);
        UniTask HideAsync(CancellationToken ct);
    }
}
