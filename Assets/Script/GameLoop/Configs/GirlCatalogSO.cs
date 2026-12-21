using System.Collections.Generic;
using UnityEngine;

namespace Script.GameLoop.Configs
{
    [CreateAssetMenu(fileName = "GirlCatalog", menuName = "GameJamGift/GameLoop/Girl Catalog")]
    public sealed class GirlCatalogSO : ScriptableObject
    {
        [SerializeField] private List<GirlConfigSO> _girls = new();

        public IReadOnlyList<GirlConfigSO> Girls => _girls;
    }
}
