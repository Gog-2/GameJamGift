using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Cysharp.Threading.Tasks;
using Script.GameLoop.Configs;
using Script.GameLoop.Csv;
using Script.GameLoop.Ports;
using Script.GameLoop.Services;
using UnityEngine;

namespace Script.Presentation.UI.Date
{
    public sealed class CsvDialogueRunner : IDialogueRunner
    {
        private const string EndMarker = "Конец";
        private const int MaxStepsSafety = 256;

        private readonly IRelationshipService _relationshipService;
        private readonly DialogueBoxView _dialogueBox;

        private readonly struct DialogueRow
        {
            public readonly string Id;
            public readonly string Character;
            public readonly string Line;
            public readonly int ChoiceCost;
            public readonly string NextLine;

            public DialogueRow(string id, string character, string line, int choiceCost, string nextLine)
            {
                Id = id;
                Character = character;
                Line = line;
                ChoiceCost = choiceCost;
                NextLine = nextLine;
            }

            public bool IsPlayerChoice => string.IsNullOrWhiteSpace(Character) && Id.Contains('.');
        }

        public CsvDialogueRunner(IRelationshipService relationshipService, DialogueBoxView dialogueBox)
        {
            _relationshipService = relationshipService;
            _dialogueBox = dialogueBox;
        }

        public async UniTask PlayGiftReactionAsync(string girlId, string itemId, CancellationToken ct)
        {
            GirlConfigSO girl = _relationshipService.GetGirlConfig(girlId);
            string speaker = girl.DisplayName;
            string reaction = "Спасибо за подарок.";
            int points = 0;

            if (girl.GiftReactionsCsv != null)
            {
                List<string[]> rows = CsvReader.Parse(girl.GiftReactionsCsv.text);
                for (int i = 0; i < rows.Count; i++)
                {
                    string[] row = rows[i];
                    if (row.Length < 2)
                    {
                        continue;
                    }

                    if (i == 0 && string.Equals(row[0].Trim(), "Gift", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (string.Equals(row[0].Trim(), itemId, StringComparison.OrdinalIgnoreCase))
                    {
                        reaction = row[1].Trim();
                        if (row.Length >= 4)
                        {
                            int.TryParse(row[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out points);
                        }

                        break;
                    }
                }
            }

            if (points != 0)
            {
                _relationshipService.AddPoints(girlId, points);
            }

            string speakerWithDelta = speaker;
            if (points > 0)
            {
                speakerWithDelta = $"{speaker} (+{points})";
            }
            else if (points < 0)
            {
                speakerWithDelta = $"{speaker} ({points})";
            }

            try
            {
                await _dialogueBox.ShowLineAsync(speakerWithDelta, reaction, ct);
            }
            finally
            {
                _dialogueBox.Hide();
            }
        }

        public async UniTask PlayPoolDialogueAsync(string girlId, DialoguePoolType poolType, CancellationToken ct)
        {
            GirlConfigSO girl = _relationshipService.GetGirlConfig(girlId);
            TextAsset asset = SelectDialogueAsset(girl, girlId, poolType);

            if (asset == null)
            {
                try
                {
                    await _dialogueBox.ShowLineAsync(girl.DisplayName, "Сегодня было приятно пообщаться.", ct);
                }
                finally
                {
                    _dialogueBox.Hide();
                }

                return;
            }

            List<DialogueRow> nodes = ParseDialogueNodes(asset.text);
            if (nodes.Count == 0)
            {
                _relationshipService.MarkDialogueCompleted(girlId, asset.name);
                return;
            }

            var indexById = new Dictionary<string, int>(nodes.Count, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!string.IsNullOrEmpty(nodes[i].Id) && !indexById.ContainsKey(nodes[i].Id))
                {
                    indexById.Add(nodes[i].Id, i);
                }
            }

            try
            {
                string currentId = nodes[0].Id;
                int steps = 0;

                while (!string.IsNullOrEmpty(currentId) &&
                       !string.Equals(currentId, EndMarker, StringComparison.OrdinalIgnoreCase) &&
                       steps < MaxStepsSafety)
                {
                    steps++;

                    if (TryCollectChoiceGroup(nodes, indexById, currentId, out List<DialogueRow> choices))
                    {
                        var labels = new List<string>(choices.Count);
                        for (int i = 0; i < choices.Count; i++)
                        {
                            labels.Add(choices[i].Line);
                        }

                        int picked = await _dialogueBox.ShowChoicesAsync(labels, ct);
                        DialogueRow chosen = choices[picked];
                        if (chosen.ChoiceCost != 0)
                        {
                            _relationshipService.AddPoints(girlId, chosen.ChoiceCost);
                        }

                        currentId = chosen.NextLine;
                        continue;
                    }

                    if (!indexById.TryGetValue(currentId, out int nodeIndex))
                    {
                        break;
                    }

                    DialogueRow row = nodes[nodeIndex];
                    if (row.ChoiceCost != 0)
                    {
                        _relationshipService.AddPoints(girlId, row.ChoiceCost);
                    }

                    await _dialogueBox.ShowLineAsync(row.Character, row.Line, ct);
                    currentId = row.NextLine;
                }

                _relationshipService.MarkDialogueCompleted(girlId, asset.name);
            }
            finally
            {
                _dialogueBox.Hide();
            }
        }

        private TextAsset SelectDialogueAsset(GirlConfigSO girl, string girlId, DialoguePoolType poolType)
        {
            IReadOnlyList<TextAsset> primaryPool = GetPool(girl, poolType);
            TextAsset picked = PickFromPool(primaryPool, girlId);
            if (picked != null)
            {
                return picked;
            }

            DialoguePoolType[] fallbacks = { DialoguePoolType.Neutral, DialoguePoolType.Initial, DialoguePoolType.Positive };
            for (int i = 0; i < fallbacks.Length; i++)
            {
                if (fallbacks[i] == poolType)
                {
                    continue;
                }

                picked = PickFromPool(GetPool(girl, fallbacks[i]), girlId);
                if (picked != null)
                {
                    return picked;
                }
            }

            return null;
        }

        private TextAsset PickFromPool(IReadOnlyList<TextAsset> pool, string girlId)
        {
            TextAsset firstValid = null;
            for (int i = 0; i < pool.Count; i++)
            {
                TextAsset candidate = pool[i];
                if (candidate == null)
                {
                    continue;
                }

                if (firstValid == null)
                {
                    firstValid = candidate;
                }

                if (!_relationshipService.IsDialogueCompleted(girlId, candidate.name))
                {
                    return candidate;
                }
            }

            return firstValid;
        }

        private static IReadOnlyList<TextAsset> GetPool(GirlConfigSO girl, DialoguePoolType poolType)
        {
            switch (poolType)
            {
                case DialoguePoolType.Initial:
                    return girl.InitialDialogues;
                case DialoguePoolType.Positive:
                    return girl.PositiveDialogues;
                default:
                    return girl.NeutralDialogues;
            }
        }

        private static List<DialogueRow> ParseDialogueNodes(string csvText)
        {
            List<string[]> rows = CsvReader.Parse(csvText);
            var nodes = new List<DialogueRow>(rows.Count);

            for (int i = 0; i < rows.Count; i++)
            {
                string[] row = rows[i];
                if (row.Length < 3)
                {
                    continue;
                }

                string id = row[0].Trim();
                if (i == 0 && id == "#")
                {
                    continue;
                }

                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }

                string character = row[1].Trim();
                string line = row[2].Trim();
                int choiceCost = 0;
                if (row.Length >= 4 && !string.IsNullOrWhiteSpace(row[3]))
                {
                    int.TryParse(row[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out choiceCost);
                }

                string nextLine = row.Length >= 5 ? row[4].Trim() : string.Empty;
                nodes.Add(new DialogueRow(id, character, line, choiceCost, nextLine));
            }

            return nodes;
        }

        private static bool TryCollectChoiceGroup(
            List<DialogueRow> nodes,
            Dictionary<string, int> indexById,
            string targetId,
            out List<DialogueRow> group)
        {
            if (indexById.TryGetValue(targetId, out int exactIndex) && !nodes[exactIndex].IsPlayerChoice)
            {
                group = null;
                return false;
            }

            int dotIndex = targetId.IndexOf('.');
            string groupPrefix = dotIndex >= 0
                ? targetId.Substring(0, dotIndex + 1)
                : targetId + ".";

            group = new List<DialogueRow>();
            for (int i = 0; i < nodes.Count; i++)
            {
                DialogueRow row = nodes[i];
                if (row.IsPlayerChoice && row.Id.StartsWith(groupPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    group.Add(row);
                }
            }

            return group.Count > 0;
        }
    }
}
