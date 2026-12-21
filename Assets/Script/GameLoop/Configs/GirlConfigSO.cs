using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Script.GameLoop.Configs
{
    [CreateAssetMenu(fileName = "GirlConfig", menuName = "GameJamGift/GameLoop/Girl Config")]
    public sealed class GirlConfigSO : ScriptableObject
    {
        [SerializeField] private string _girlId;
        [SerializeField] private string _displayName;

        [Header("Visuals")]
        [FormerlySerializedAs("_portrait")]
        [SerializeField] private Sprite _iconSprite;
        [SerializeField] private Sprite _characterSprite;

        [Header("Rules")]
        [SerializeField] private LocationId _dateLocation = LocationId.Cafe;
        [SerializeField, Range(0f, 1f)] private float _positiveThresholdRatio = 0.75f;
        [SerializeField, Min(1)] private int _maxPoints = 50;

        [Header("Dialogue CSVs")]
        [SerializeField] private TextAsset _giftReactionsCsv;
        [SerializeField] private List<TextAsset> _initialDialogues = new();
        [SerializeField] private List<TextAsset> _neutralDialogues = new();
        [SerializeField] private List<TextAsset> _positiveDialogues = new();

        public string GirlId => _girlId;
        public string DisplayName => _displayName;
        public Sprite IconSprite => _iconSprite;
        public Sprite CharacterSprite => _characterSprite;
        public LocationId DateLocation => _dateLocation;
        public float PositiveThresholdRatio => _positiveThresholdRatio;
        public int MaxPoints => _maxPoints;
        public TextAsset GiftReactionsCsv => _giftReactionsCsv;
        public IReadOnlyList<TextAsset> InitialDialogues => _initialDialogues;
        public IReadOnlyList<TextAsset> NeutralDialogues => _neutralDialogues;
        public IReadOnlyList<TextAsset> PositiveDialogues => _positiveDialogues;

        public Sprite ResolveIconSprite()
        {
            return _iconSprite != null ? _iconSprite : _characterSprite;
        }

        public Sprite ResolveCharacterSprite()
        {
            return _characterSprite != null ? _characterSprite : _iconSprite;
        }
    }
}
