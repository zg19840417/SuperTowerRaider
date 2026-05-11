using System;
using SuperTower.Runtime.Data;

namespace SuperTower.Runtime.UI
{
    internal static class GameUiCodexRules
    {
        public static int CompareModels(CharacterModelRecord left, CharacterModelRecord right)
        {
            var qualityOrder = GameUiDisplayRules.GetQualitySortOrder(right == null ? "" : right.QualityId)
                .CompareTo(GameUiDisplayRules.GetQualitySortOrder(left == null ? "" : left.QualityId));
            if (qualityOrder != 0)
            {
                return qualityOrder;
            }

            var elementOrder = GameUiDisplayRules.GetElementSortOrder(left == null ? "" : left.Element)
                .CompareTo(GameUiDisplayRules.GetElementSortOrder(right == null ? "" : right.Element));
            if (elementOrder != 0)
            {
                return elementOrder;
            }

            var professionOrder = GameUiDisplayRules.GetProfessionSortOrder(left == null ? "" : left.Profession)
                .CompareTo(GameUiDisplayRules.GetProfessionSortOrder(right == null ? "" : right.Profession));
            if (professionOrder != 0)
            {
                return professionOrder;
            }

            return string.Compare(left == null ? "" : left.Id, right == null ? "" : right.Id, StringComparison.Ordinal);
        }

        public static string[] GetQualitySections(bool monsters)
        {
            return new[] { "SP", "LE", "UR", "SSR", "SR", "R" };
        }

        public static int CompareModelsByFamilyElement(CharacterModelRecord left, CharacterModelRecord right)
        {
            var elementOrder = GameUiDisplayRules.GetElementSortOrder(left == null ? "" : left.Element)
                .CompareTo(GameUiDisplayRules.GetElementSortOrder(right == null ? "" : right.Element));
            if (elementOrder != 0)
            {
                return elementOrder;
            }

            var qualityOrder = GameUiDisplayRules.GetQualitySortOrder(right == null ? "" : right.QualityId)
                .CompareTo(GameUiDisplayRules.GetQualitySortOrder(left == null ? "" : left.QualityId));
            if (qualityOrder != 0)
            {
                return qualityOrder;
            }

            return string.Compare(left == null ? "" : left.Id, right == null ? "" : right.Id, StringComparison.Ordinal);
        }
    }
}
