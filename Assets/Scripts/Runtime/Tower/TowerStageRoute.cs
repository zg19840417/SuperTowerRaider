namespace SuperTower.Runtime.Tower
{
    public static class TowerStageRoute
    {
        public const string EncounterMonster = "Monster";
        public const string EncounterElite = "Elite";
        public const string EncounterBoss = "Boss";

        private const int MaxMainTowerEnemyLevel = 60;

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

        public static int GetEnemyLevelForUnit(int stageId, int unitIndex)
        {
            var index = unitIndex < 0 ? 0 : unitIndex > 4 ? 4 : unitIndex;
            var earlyLevel = GetEarlyEnemyLevel(stageId, index);
            if (earlyLevel > 0)
            {
                return earlyLevel;
            }

            var stage = stageId < 1 ? 1 : stageId;
            return GetProgressionEnemyLevel(stage, index);
        }

        public static int GetEnemyUnitCount(int stageId)
        {
            switch (stageId)
            {
                case 1:
                    return 1;
                case 2:
                    return 2;
                case 3:
                case 4:
                case 5:
                    return 3;
                default:
                    return stageId >= 11 ? 5 : 4;
            }
        }

        private static int GetProgressionEnemyLevel(int stageId, int unitIndex)
        {
            var levels = new[] { 4, 4, 4, 4, 4 };
            var priority = new[] { 0, 1, 2, 3, 4 };
            var increments = stageId - 16;
            for (var i = 0; i < increments; i++)
            {
                var slot = -1;
                var minLevel = MaxMainTowerEnemyLevel + 1;
                for (var j = 0; j < priority.Length; j++)
                {
                    var candidate = priority[j];
                    var level = levels[candidate];
                    if (level < MaxMainTowerEnemyLevel && level < minLevel)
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
                    return unitIndex <= 1 ? 1 : 0;
                case 3:
                    return unitIndex <= 1 ? 1 : unitIndex == 2 ? 2 : 0;
                case 4:
                    return unitIndex == 0 ? 1 : unitIndex <= 2 ? 2 : 0;
                case 5:
                    return unitIndex <= 2 ? 2 : 0;
                case 6:
                    return unitIndex <= 3 ? 2 : 0;
                case 7:
                    return unitIndex == 0 ? 3 : unitIndex <= 3 ? 2 : 0;
                case 8:
                    return unitIndex <= 1 ? 3 : unitIndex <= 3 ? 2 : 0;
                case 9:
                    return unitIndex <= 2 ? 3 : unitIndex == 3 ? 2 : 0;
                case 10:
                    return unitIndex <= 3 ? 3 : 0;
                case 11:
                    return unitIndex <= 4 ? 3 : 0;
                case 12:
                    return unitIndex == 0 ? 4 : unitIndex <= 4 ? 3 : 0;
                case 13:
                    return unitIndex <= 1 ? 4 : unitIndex <= 4 ? 3 : 0;
                case 14:
                    return unitIndex <= 2 ? 4 : unitIndex <= 4 ? 3 : 0;
                case 15:
                    return unitIndex <= 3 ? 4 : unitIndex == 4 ? 3 : 0;
                case 16:
                    return unitIndex <= 4 ? 4 : 0;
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
