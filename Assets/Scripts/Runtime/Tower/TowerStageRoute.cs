using System;

namespace SuperTower.Runtime.Tower
{
    public static class TowerStageRoute
    {
        public const string EncounterMonster = "Monster";
        public const string EncounterElite = "Elite";
        public const string EncounterBoss = "Boss";

        private const string OriginStageSetId = "stage_set_origin";
        private const int MaxMainTowerEnemyLevel = 99;
        private const int MaxLegacyTowerEnemyLevel = 60;

        public static int GetSubStageCount(int stageId)
        {
            if (stageId <= 0)
            {
                return 1;
            }

            if (stageId <= 4)
            {
                return 2;
            }

            if (stageId <= 9)
            {
                return 3;
            }

            return 4;
        }

        public static string GetEncounterType(int stageId, int completedSubStages)
        {
            var index = ClampSubStageIndex(stageId, completedSubStages);
            var count = GetSubStageCount(stageId);
            if (index == count)
            {
                return EncounterBoss;
            }

            if ((stageId >= 5 && stageId <= 9 && index == 2)
                || (stageId >= 10 && index == 2))
            {
                return EncounterElite;
            }

            return EncounterMonster;
        }

        public static int GetEncounterLevel(int stageId, int completedSubStages)
        {
            return GetEnemyLevelForUnit(stageId, 0);
        }

        public static int GetEncounterLevel(string stageSetId, int stageId, int completedSubStages)
        {
            return GetEnemyLevelForUnit(stageSetId, stageId, 0);
        }

        public static int GetEnemyLevelForUnit(int stageId, int unitIndex)
        {
            return GetEnemyLevelForUnit(OriginStageSetId, stageId, unitIndex);
        }

        public static int GetEnemyLevelForUnit(string stageSetId, int stageId, int unitIndex)
        {
            var index = unitIndex < 0 ? 0 : unitIndex > 4 ? 4 : unitIndex;
            var originStage = string.IsNullOrWhiteSpace(stageSetId) || stageSetId == OriginStageSetId;
            var earlyLevel = originStage
                ? GetEarlyEnemyLevel(stageId, index)
                : GetLegacyEarlyEnemyLevel(stageId, index);
            if (earlyLevel > 0)
            {
                return earlyLevel;
            }

            var stage = stageId < 1 ? 1 : stageId;
            return originStage
                ? GetProgressionEnemyLevel(stage, index)
                : GetLegacyProgressionEnemyLevel(stage, index);
        }

        public static int GetEnemyUnitCount(int stageId)
        {
            return GetEnemyUnitCount(OriginStageSetId, stageId);
        }

        public static int GetEnemyUnitCount(string stageSetId, int stageId)
        {
            if (!string.IsNullOrWhiteSpace(stageSetId) && stageSetId != OriginStageSetId)
            {
                return stageId >= 11 ? 5 : stageId >= 6 ? 4 : Math.Max(1, Math.Min(3, stageId));
            }

            switch (stageId)
            {
                case 1:
                    return 1;
                case 2:
                    return 2;
                case 3:
                    return 3;
                case 4:
                case 5:
                case 6:
                case 7:
                    return 3;
                default:
                    return 5;
            }
        }

        private static int GetProgressionEnemyLevel(int stageId, int unitIndex)
        {
            var leadingLevel = (stageId + 1) / 2;
            var trailingLevel = stageId / 2;
            var level = unitIndex <= 1 ? leadingLevel : trailingLevel;
            return Math.Max(1, Math.Min(MaxMainTowerEnemyLevel, level));
        }

        private static int GetLegacyProgressionEnemyLevel(int stageId, int unitIndex)
        {
            var levels = new[] { 11, 11, 11, 11, 11 };
            var priority = new[] { 0, 1, 2, 3, 4 };
            var increments = stageId - 14;
            for (var i = 0; i < increments; i++)
            {
                var slot = -1;
                var minLevel = MaxLegacyTowerEnemyLevel + 1;
                for (var j = 0; j < priority.Length; j++)
                {
                    var candidate = priority[j];
                    var level = levels[candidate];
                    if (level < MaxLegacyTowerEnemyLevel && level < minLevel)
                    {
                        minLevel = level;
                        slot = candidate;
                    }
                }

                if (slot < 0)
                {
                    break;
                }

                levels[slot]++;
            }

            return levels[unitIndex];
        }

        private static int GetEarlyEnemyLevel(int stageId, int unitIndex)
        {
            switch (stageId)
            {
                case 1:
                    return unitIndex == 0 ? 1 : 0;
                case 2:
                    return unitIndex <= 1 ? 2 : 0;
                case 3:
                    return unitIndex <= 2 ? 2 : 0;
                case 4:
                    return unitIndex == 0 ? 3 : unitIndex <= 2 ? 2 : 0;
                case 5:
                    return unitIndex <= 2 ? 3 : 0;
                case 6:
                    return unitIndex <= 1 ? 4 : unitIndex == 2 ? 3 : 0;
                case 7:
                    return unitIndex <= 2 ? 4 : 0;
                default:
                    return 0;
            }
        }

        private static int GetLegacyEarlyEnemyLevel(int stageId, int unitIndex)
        {
            switch (stageId)
            {
                case 1:
                    return unitIndex == 0 ? 1 : 0;
                case 2:
                    return unitIndex <= 1 ? 2 : 0;
                case 3:
                    return unitIndex <= 2 ? 2 : 0;
                case 4:
                    return unitIndex <= 2 ? 3 : 0;
                case 5:
                    return unitIndex <= 2 ? 4 : 0;
                case 6:
                    return unitIndex <= 3 ? 4 : 0;
                case 7:
                    return unitIndex <= 3 ? 5 : 0;
                case 8:
                    return unitIndex <= 4 ? 5 : 0;
                case 9:
                    return unitIndex <= 4 ? 6 : 0;
                case 10:
                    return unitIndex <= 4 ? 7 : 0;
                case 11:
                    return unitIndex <= 4 ? 8 : 0;
                case 12:
                    return unitIndex <= 4 ? 9 : 0;
                case 13:
                    return unitIndex <= 4 ? 10 : 0;
                case 14:
                    return unitIndex <= 4 ? 11 : 0;
                default:
                    return 0;
            }
        }

        private static int ClampSubStageIndex(int stageId, int completedSubStages)
        {
            var count = GetSubStageCount(stageId);
            var index = completedSubStages + 1;
            if (index < 1)
            {
                return 1;
            }

            return index > count ? count : index;
        }
    }
}
