using System.Collections.Generic;

namespace DriveAheadBossRush.Gameplay.Upgrades
{
    public enum UpgradeType { Wheels, Bumper, Nitro, Armor }

    public sealed class UpgradeDef
    {
        public UpgradeType Type;
        public string Name;
        public string Description;
        public int MaxLevel;
        public int BaseCost;
        public int CostStep;

        public int CostForLevel(int level)
        {
             return BaseCost + (level - 1) * CostStep;
        }
    }

    public static class UpgradeCatalog
    {
        public static readonly List<UpgradeDef> All = new List<UpgradeDef>
        {
            new UpgradeDef{ Type=UpgradeType.Wheels, Name="Wheels", Description="Speed + grip + jump (bigger wheels).", MaxLevel=5, BaseCost=80, CostStep=55 },
            new UpgradeDef{ Type=UpgradeType.Bumper, Name="Front Bumper", Description="More ramming power; high levels add spear.", MaxLevel=5, BaseCost=90, CostStep=65 },
            new UpgradeDef{ Type=UpgradeType.Nitro, Name="Nitro Boost", Description="Short speed burst (adds exhaust).", MaxLevel=3, BaseCost=120, CostStep=90 },
            new UpgradeDef{ Type=UpgradeType.Armor, Name="Head Armor", Description="Absorbs lethal head hits (incl. laser).", MaxLevel=5, BaseCost=140, CostStep=90 },
        };
    }
}
