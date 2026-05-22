namespace SuperTower.Runtime
{
    public static class RuntimeGameRules
    {
        public const int MaxSkillLevel = 3;
        public const int MaxSkillOneLevel = 3;
        public const int MaxSkillOtherLevel = 3;
        public const int DefaultCritRatePercent = 0;
        public const int DefaultCritDamagePercent = 130;
        public const int DefaultMasteryPercent = 0;
        public const int MaxMasteryPercent = 100;
        public const float DefenseBaseBlockChance = 0.30f;
        public const float DefenseMasteryBlockChancePerPercent = 0.005f;
        public const float DefenseBlockDamageReduction = 0.50f;
        public const float SupportBaseChaseChance = 0.10f;
        public const float SupportMasteryChaseChancePerPercent = 0.003f;
        public const float AttackMasteryCritDamagePerPercent = 0.005f;
        public const int DefaultAccuracyPercent = 0;
        public const int DefaultResistancePercent = 0;

        public const string ElementWater = "Water";
        public const string ElementFire = "Fire";
        public const string ElementWind = "Wind";
        public const string ElementLight = "Light";
        public const string ElementDark = "Dark";

        public const string ProfessionDefense = "Defense";
        public const string ProfessionAttack = "Attack";
        public const string ProfessionSupport = "Support";
        public const string ProfessionAllRound = "AllRound";

        public const string RowFront = "Front";
        public const string RowBack = "Back";


        public const string InscriptionBookDefaultQualityId = "GREEN";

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

        public static bool IsKnownProfession(string profession)
        {
            if (profession == ProfessionAllRound)
            {
                return true;
            }

            foreach (var known in Professions)
            {
                if (profession == known)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool HasDefenseProfessionEffect(string profession)
        {
            return profession == ProfessionDefense || profession == ProfessionAllRound;
        }

        public static bool HasAttackProfessionEffect(string profession)
        {
            return profession == ProfessionAttack || profession == ProfessionAllRound;
        }

        public static bool HasSupportProfessionEffect(string profession)
        {
            return profession == ProfessionSupport || profession == ProfessionAllRound;
        }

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

