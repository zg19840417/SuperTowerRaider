namespace SuperTower.Runtime
{
    public static class RuntimeGameRules
    {
        public const int MaxSkillLevel = 4;
        public const int MaxSkillOneLevel = 4;
        public const int MaxSkillOtherLevel = 3;
        public const int DefaultCritRatePercent = 15;
        public const int DefaultCritDamagePercent = 130;
        public const int DefaultAccuracyPercent = 0;
        public const int DefaultResistancePercent = 15;

        public const string ElementWater = "Water";
        public const string ElementFire = "Fire";
        public const string ElementWind = "Wind";
        public const string ElementLight = "Light";
        public const string ElementDark = "Dark";

        public const string ProfessionDefense = "Defense";
        public const string ProfessionAttack = "Attack";
        public const string ProfessionSupport = "Support";

        public const string RowFront = "Front";
        public const string RowBack = "Back";


        public const string InscriptionBookDefaultQualityId = "blue";

        public static readonly string[] Elements =
        {
            ElementWater,
            ElementFire,
            ElementWind,
            ElementLight,
            ElementDark,
        };

        public static readonly string[] CoreRewardElements =
        {
            ElementWater,
            ElementFire,
            ElementWind,
        };

        public static readonly string[] Professions =
        {
            ProfessionDefense,
            ProfessionAttack,
            ProfessionSupport,
        };

        public static readonly string[] ElementIdPrefixes =
        {
            "water_",
            "fire_",
            "wind_",
            "light_",
            "dark_",
        };

        public static bool IsLightDarkElement(string element)
        {
            return element == ElementLight || element == ElementDark;
        }

        public static bool IsCoreRewardElement(string element)
        {
            return element == ElementWater || element == ElementFire || element == ElementWind;
        }
    }
}

