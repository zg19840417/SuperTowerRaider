using System;
using SuperTower.Runtime.Characters;
using UnityEngine;

namespace SuperTower.Runtime.UI
{
    internal static class GameUiDisplayRules
    {
        private static readonly string[] ElementOrder = { "Water", "Fire", "Wind", "Light", "Dark" };
        private static readonly string[] ProfessionOrder = { "All", "AllRound", "Defense", "Attack", "Support" };

        public static Color ElementIconColor(string element)
        {
            element = NormalizeElement(element);
            if (element == "Fire")
            {
                return new Color(1f, 0.12f, 0.10f, 1f);
            }

            if (element == "Wind")
            {
                return new Color(0.18f, 0.85f, 0.22f, 1f);
            }

            if (element == "Light")
            {
                return new Color(1f, 0.78f, 0.16f, 1f);
            }

            if (element == "Dark")
            {
                return new Color(0.62f, 0.28f, 1f, 1f);
            }

            return new Color(0.20f, 0.55f, 1f, 1f);
        }

        public static Color QualityIconColor(string quality)
        {
            if (quality == "SP")
            {
                return new Color(1f, 0.78f, 0.16f, 1f);
            }

            if (quality == "LE")
            {
                return new Color(1f, 0.42f, 0.76f, 1f);
            }

            if (quality == "R")
            {
                return new Color(0.18f, 0.95f, 0.28f, 1f);
            }

            if (quality == "SR")
            {
                return new Color(0.20f, 0.55f, 1f, 1f);
            }

            if (quality == "SSR")
            {
                return new Color(0.62f, 0.28f, 1f, 1f);
            }

            if (quality == "UR")
            {
                return new Color(1f, 0.55f, 0.08f, 1f);
            }

            return Color.white;
        }

        public static Color ProfessionIconColor(string profession)
        {
            if (profession == "AllRound")
            {
                return new Color(1f, 0.78f, 0.22f, 1f);
            }

            if (profession == "Defense")
            {
                return new Color(0.48f, 0.78f, 1f, 1f);
            }

            if (profession == "Support")
            {
                return new Color(0.35f, 0.92f, 0.55f, 1f);
            }

            return new Color(1f, 0.42f, 0.22f, 1f);
        }

        public static int GetQualitySortOrder(string qualityId)
        {
            if (string.Equals(qualityId, "SP", StringComparison.OrdinalIgnoreCase))
            {
                return 6;
            }

            if (string.Equals(qualityId, "LE", StringComparison.OrdinalIgnoreCase))
            {
                return 5;
            }

            if (string.Equals(qualityId, "UR", StringComparison.OrdinalIgnoreCase))
            {
                return 4;
            }

            if (string.Equals(qualityId, "SSR", StringComparison.OrdinalIgnoreCase))
            {
                return 3;
            }

            if (string.Equals(qualityId, "SR", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }

            if (string.Equals(qualityId, "R", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            return 0;
        }

        public static int GetQualitySortOrder(CharacterQuality quality)
        {
            return GetQualitySortOrder(quality.ToString());
        }

        public static int GetElementSortOrder(string element)
        {
            for (var i = 0; i < ElementOrder.Length; i++)
            {
                if (string.Equals(ElementOrder[i], element, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return ElementOrder.Length;
        }

        public static int GetProfessionSortOrder(string profession)
        {
            for (var i = 0; i < ProfessionOrder.Length; i++)
            {
                if (string.Equals(ProfessionOrder[i], profession, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return ProfessionOrder.Length;
        }

        public static string FormatLargeNumber(int value)
        {
            return FormatLargeNumber((long)value);
        }

        public static string FormatLargeNumber(float value)
        {
            return FormatLargeNumber((double)value);
        }

        public static string FormatLargeNumber(long value)
        {
            return FormatLargeNumber((double)value);
        }

        private static string FormatLargeNumber(double value)
        {
            var absValue = Math.Abs(value);
            if (absValue < 10000d)
            {
                return Math.Round(value, MidpointRounding.AwayFromZero).ToString("0");
            }

            if (absValue >= 10000000000000d)
            {
                return (value / 1000000000000d).ToString("0.0") + "T";
            }

            if (absValue >= 10000000000d)
            {
                return (value / 1000000000d).ToString("0.0") + "B";
            }

            if (absValue >= 10000000d)
            {
                return (value / 1000000d).ToString("0.0") + "M";
            }

            return (value / 1000d).ToString("0.0") + "K";
        }

        public static string ElementIconKey(string element)
        {
            element = NormalizeElement(element);
            if (element == "Fire")
            {
                return "element_fire";
            }

            if (element == "Wind")
            {
                return "element_wind";
            }

            if (element == "Light")
            {
                return "element_light";
            }

            if (element == "Dark")
            {
                return "element_dark";
            }

            return "element_water";
        }

        public static string QualityIconKey(string quality)
        {
            if (quality == "SP")
            {
                return "quality_sp";
            }

            if (quality == "LE")
            {
                return "quality_le";
            }

            if (quality == "R")
            {
                return "quality_r";
            }

            if (quality == "SR")
            {
                return "quality_sr";
            }

            if (quality == "SSR")
            {
                return "quality_ssr";
            }

            if (quality == "UR")
            {
                return "quality_ur";
            }

            return "quality_n";
        }

        public static string ProfessionIconKey(string profession)
        {
            if (profession == "AllRound")
            {
                return "profession_allround";
            }

            if (profession == "Defense")
            {
                return "profession_defense";
            }

            if (profession == "Support")
            {
                return "profession_support";
            }

            return "profession_attack";
        }

        public static string RoleIconKey(string element, string profession)
        {
            return "role_" + RoleElementKey(element) + "_" + RoleProfessionKey(profession);
        }

        public static string RoleElementKey(string element)
        {
            element = NormalizeElement(element);
            if (element == "Fire")
            {
                return "fire";
            }

            if (element == "Wind")
            {
                return "wind";
            }

            if (element == "Light")
            {
                return "light";
            }

            if (element == "Dark")
            {
                return "dark";
            }

            return "water";
        }

        public static string RoleProfessionKey(string profession)
        {
            if (profession == "AllRound")
            {
                return "allround";
            }

            if (profession == "Defense")
            {
                return "defense";
            }

            if (profession == "Support")
            {
                return "support";
            }

            return "attack";
        }

        public static string ElementDisplayName(string element)
        {
            element = NormalizeElement(element);
            if (element == "Water")
            {
                return "水";
            }

            if (element == "Fire")
            {
                return "火";
            }

            if (element == "Wind")
            {
                return "风";
            }

            if (element == "Light")
            {
                return "光";
            }

            if (element == "Dark")
            {
                return "暗";
            }

            return "水";
        }

        public static string ProfessionDisplayName(string profession)
        {
            if (profession == "AllRound")
            {
                return "全能";
            }

            if (profession == "Defense")
            {
                return "防御";
            }

            if (profession == "Attack")
            {
                return "攻击";
            }

            if (profession == "Support")
            {
                return "辅助";
            }

            return "攻击";
        }

        public static string ProfessionTagText(string profession)
        {
            if (profession == "AllRound")
            {
                return "全";
            }

            if (profession == "Defense")
            {
                return "坦";
            }

            if (profession == "Support")
            {
                return "辅";
            }

            return "攻";
        }

        public static string NormalizeElement(string element)
        {
            foreach (var known in RuntimeGameRules.Elements)
            {
                if (element == known)
                {
                    return element;
                }
            }

            throw new InvalidOperationException("Invalid element: " + element);
        }
    }
}
