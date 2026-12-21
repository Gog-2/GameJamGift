using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.Ports
{
    public interface IShopView
    {
        event Action<string> BuyRequested;
        event Action BackRequested;

        void Refresh();
        UniTask ShowAsync(CancellationToken ct);
        UniTask HideAsync(CancellationToken ct);
    }
}
