using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Script.GameLoop.Ports
{
    public interface IWorkShiftActivity
    {
        event Action<float> RemainingTimeChanged;
        event Action<int> EarnedMoneyChanged;

        UniTask<WorkShiftResult> RunShiftAsync(WorkShiftModifiers modifiers, CancellationToken ct);
    }
}
