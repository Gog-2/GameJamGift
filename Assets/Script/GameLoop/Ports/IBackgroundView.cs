using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.Ports
{
    public interface IBackgroundView
    {
        UniTask SetLocationAsync(LocationId locationId, CancellationToken ct);
    }
}
