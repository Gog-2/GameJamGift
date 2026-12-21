using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Services;

namespace Script.GameLoop.Ports
{
    public interface IDialogueRunner
    {
        UniTask PlayGiftReactionAsync(string girlId, string itemId, CancellationToken ct);
        UniTask PlayPoolDialogueAsync(string girlId, DialoguePoolType poolType, CancellationToken ct);
    }
}
