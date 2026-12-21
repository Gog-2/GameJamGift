using System.Collections.Generic;
using UnityEngine;

namespace Script.GameLoop.Configs
{
    [CreateAssetMenu(fileName = "WorkUpgradeCatalog", menuName = "GameJamGift/GameLoop/Work Upgrade Catalog")]
    public sealed class WorkUpgradeCatalogSO : ScriptableObject
    {
        [SerializeField] private List<WorkUpgradeConfigSO> _upgrades = new();

        public IReadOnlyList<WorkUpgradeConfigSO> Upgrades => _upgrades;
    }
}
