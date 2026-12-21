using System;
using System.Collections.Generic;

namespace Script.GameLoop.Services
{
    public sealed class GirlRelationshipState
    {
        private readonly HashSet<string> _completedDialogueIds = new(StringComparer.OrdinalIgnoreCase);

        public string GirlId { get; }
        public int Points { get; private set; }
        public int PointsDeltaToday { get; private set; }
        public bool HasMet { get; private set; }
        public IReadOnlyCollection<string> CompletedDialogueIds => _completedDialogueIds;

        public GirlRelationshipState(string girlId)
        {
            GirlId = girlId;
        }

        public void AddPoints(int delta)
        {
            Points += delta;
            PointsDeltaToday += delta;
        }

        public void MarkMet()
        {
            HasMet = true;
        }

        public void MarkDialogueCompleted(string dialogueId)
        {
            if (!string.IsNullOrEmpty(dialogueId))
            {
                _completedDialogueIds.Add(dialogueId);
            }
        }

        public bool IsDialogueCompleted(string dialogueId)
        {
            return !string.IsNullOrEmpty(dialogueId) && _completedDialogueIds.Contains(dialogueId);
        }

        public void ResetDailyDelta()
        {
            PointsDeltaToday = 0;
        }

        public void Reset()
        {
            Points = 0;
            PointsDeltaToday = 0;
            HasMet = false;
            _completedDialogueIds.Clear();
        }
    }
}
