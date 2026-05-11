namespace SuperTower.Runtime.Tower
{
    public static class TowerStageRoute
    {
        public const string EncounterMonster = "Monster";
        public const string EncounterElite = "Elite";
        public const string EncounterBoss = "Boss";

        public static int GetSubStageCount(int stageId)
        {
            if (stageId <= 2)
            {
                return 2;
            }

            if (stageId <= 4)
            {
                return 3;
            }

            if (stageId <= 9)
            {
                return 4;
            }

            return 5;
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
                || (stageId >= 10 && index == 3))
            {
                return EncounterElite;
            }

            return EncounterMonster;
        }

        public static int GetEncounterLevel(int stageId, int completedSubStages)
        {
            var index = ClampSubStageIndex(stageId, completedSubStages);
            if (stageId <= 1)
            {
                return 1;
            }

            if (stageId == 2)
            {
                return index == 1 ? 1 : 2;
            }

            if (stageId <= 4)
            {
                return index == 1 ? stageId - 2 : index == 2 ? stageId - 1 : stageId;
            }

            if (stageId <= 9)
            {
                if (index == 1)
                {
                    return stageId - 3;
                }

                if (index == 2)
                {
                    return stageId - 1;
                }

                return index == 3 ? stageId - 2 : stageId;
            }

            if (index == 1)
            {
                return stageId - 4;
            }

            if (index == 2)
            {
                return stageId - 3;
            }

            if (index == 3)
            {
                return stageId - 1;
            }

            return index == 4 ? stageId - 2 : stageId;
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
