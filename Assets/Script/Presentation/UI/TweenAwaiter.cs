using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;

namespace Script.Presentation.UI
{
    public static class TweenAwaiter
    {
        public static async UniTask AwaitAsync(Tween tween, CancellationToken ct)
        {
            if (tween == null || !tween.IsActive())
            {
                ct.ThrowIfCancellationRequested();
                return;
            }

            var tcs = new UniTaskCompletionSource();
            tween.OnComplete(() => tcs.TrySetResult());
            tween.OnKill(() => tcs.TrySetResult());

            using (ct.Register(() =>
            {
                tcs.TrySetCanceled(ct);
                if (tween.IsActive())
                {
                    tween.Kill();
                }
            }))
            {
                await tcs.Task;
            }
        }
    }
}
