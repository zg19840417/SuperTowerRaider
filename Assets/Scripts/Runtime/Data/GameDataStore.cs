using System;
using System.Collections.Generic;
using System.Globalization;

namespace SuperTower.Runtime.Data
{
    public sealed class GameDataStore
    {
        public LanguageTextRecord[] LanguageTexts { get; private set; }
        public GlobalConfigRecord[] GlobalConfigs { get; private set; }
        public CharacterModelRecord[] CharacterModels { get; private set; }
        public CharacterInitRangeRecord[] CharacterInitRanges { get; private set; }
        public CharacterAptitudeRangeRecord[] CharacterAptitudeRanges { get; private set; }
        public CharacterRatingWeightRecord[] CharacterRatingWeights { get; private set; }
        public CharacterExpRecord[] CharacterExps { get; private set; }
        public SkillRecord[] Skills { get; private set; }
        public SkillEffectRecord[] SkillEffects { get; private set; }
        public InscriptionBookQualityRecord[] InscriptionBookQualities { get; private set; }
        public InscriptionBookRecord[] InscriptionBooks { get; private set; }
        public InscriptionResonanceRecord[] InscriptionResonances { get; private set; }
        public StackableItemDefinitionRecord[] StackableItemDefinitions { get; private set; }
        public AutoTowerDefinitionRecord[] AutoTowerDefinitions { get; private set; }
        public TowerStageRecord[] TowerStages { get; private set; }
        public TowerPowerTargetRecord[] TowerPowerTargets { get; private set; }
        public TowerSubStageRecord[] TowerSubStages { get; private set; }
        public TowerBossCharacterRewardRecord[] TowerBossCharacterRewards { get; private set; }
        public TowerEnemyPoolRecord[] TowerEnemyPools { get; private set; }
        public BossGroupRecord[] BossGroups { get; private set; }
        public DungeonDefinitionRecord[] DungeonDefinitions { get; private set; }
        public DungeonStageRecord[] DungeonStages { get; private set; }
        public DungeonEncounterRecord[] DungeonEncounters { get; private set; }
        public DungeonEnemyGroupRecord[] DungeonEnemyGroups { get; private set; }
        public TerritoryDefinitionRecord[] TerritoryDefinitions { get; private set; }
        public DropTableRecord[] DropTables { get; private set; }
        public InitialPlayerDataRecord[] InitialPlayerData { get; private set; }

        public Dictionary<string, LanguageTextRecord> LanguageTextById { get; private set; }
        public Dictionary<string, GlobalConfigRecord> GlobalConfigById { get; private set; }
        public Dictionary<string, CharacterModelRecord> CharacterModelById { get; private set; }
        public Dictionary<string, CharacterInitRangeRecord> CharacterInitRangeById { get; private set; }
        public Dictionary<string, CharacterAptitudeRangeRecord> CharacterAptitudeRangeById { get; private set; }
        public Dictionary<string, CharacterRatingWeightRecord> CharacterRatingWeightById { get; private set; }
        public Dictionary<int, CharacterExpRecord> CharacterExpByLevel { get; private set; }
        public Dictionary<string, SkillRecord> SkillById { get; private set; }
        public Dictionary<string, SkillEffectRecord> SkillEffectById { get; private set; }
        public Dictionary<string, InscriptionBookQualityRecord> InscriptionBookQualityById { get; private set; }
        public Dictionary<string, InscriptionBookRecord> InscriptionBookById { get; private set; }
        public Dictionary<string, List<InscriptionBookRecord>> InscriptionBooksByQualityId { get; private set; }
        public Dictionary<string, InscriptionResonanceRecord> InscriptionResonanceById { get; private set; }
        public Dictionary<string, StackableItemDefinitionRecord> StackableItemDefinitionById { get; private set; }
        public Dictionary<string, AutoTowerDefinitionRecord> AutoTowerDefinitionById { get; private set; }
        public Dictionary<int, TowerStageRecord> TowerStageById { get; private set; }
        public Dictionary<string, TowerStageRecord> TowerStageBySetAndId { get; private set; }
        public Dictionary<int, TowerPowerTargetRecord> TowerPowerTargetByStageId { get; private set; }
        public Dictionary<string, TowerPowerTargetRecord> TowerPowerTargetBySetAndStageId { get; private set; }
        public Dictionary<string, TowerSubStageRecord> TowerSubStageByKey { get; private set; }
        public Dictionary<string, TowerSubStageRecord> TowerSubStageBySetAndKey { get; private set; }
        public Dictionary<int, TowerBossCharacterRewardRecord> TowerBossCharacterRewardByStageId { get; private set; }
        public Dictionary<string, TowerBossCharacterRewardRecord> TowerBossCharacterRewardBySetAndStageId { get; private set; }
        public Dictionary<string, List<TowerEnemyPoolRecord>> TowerEnemyPoolsByPoolId { get; private set; }
        public Dictionary<string, List<BossGroupRecord>> BossGroupsByGroupId { get; private set; }
        public Dictionary<string, DungeonDefinitionRecord> DungeonDefinitionById { get; private set; }
        public Dictionary<string, DungeonStageRecord> DungeonStageByKey { get; private set; }
        public Dictionary<string, DungeonEncounterRecord> DungeonEncounterByKey { get; private set; }
        public Dictionary<string, List<DungeonEnemyGroupRecord>> DungeonEnemyGroupsByGroupId { get; private set; }
        public Dictionary<string, TerritoryDefinitionRecord> TerritoryDefinitionById { get; private set; }
        public Dictionary<string, List<DropTableRecord>> DropTablesByTableId { get; private set; }

        public static GameDataStore Load(GameDataJsonFiles files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var store = new GameDataStore
            {
                LanguageTexts = JsonArrayParser.FromJsonArray<LanguageTextRecord>(files.LanguageText),
                GlobalConfigs = JsonArrayParser.FromJsonArray<GlobalConfigRecord>(files.GlobalConfig),
                CharacterModels = FilterEnabledCharacterModels(JsonArrayParser.FromJsonArray<CharacterModelRecord>(files.CharacterModel)),
                CharacterInitRanges = JsonArrayParser.FromJsonArray<CharacterInitRangeRecord>(files.CharacterInitRange),
                CharacterAptitudeRanges = JsonArrayParser.FromJsonArray<CharacterAptitudeRangeRecord>(files.CharacterAptitudeRange),
                CharacterRatingWeights = JsonArrayParser.FromJsonArray<CharacterRatingWeightRecord>(files.CharacterRatingWeight),
                CharacterExps = JsonArrayParser.FromJsonArray<CharacterExpRecord>(files.CharacterExp),
                Skills = JsonArrayParser.FromJsonArray<SkillRecord>(files.Skill),
                SkillEffects = JsonArrayParser.FromJsonArray<SkillEffectRecord>(files.SkillEffect),
                InscriptionBookQualities = JsonArrayParser.FromJsonArray<InscriptionBookQualityRecord>(files.InscriptionBookQuality),
                InscriptionBooks = JsonArrayParser.FromJsonArray<InscriptionBookRecord>(files.InscriptionBook),
                InscriptionResonances = JsonArrayParser.FromJsonArray<InscriptionResonanceRecord>(files.InscriptionResonance),
                StackableItemDefinitions = FilterEnabledStackableItems(JsonArrayParser.FromJsonArray<StackableItemDefinitionRecord>(files.StackableItemDefinition)),
                AutoTowerDefinitions = FilterEnabledAutoTowers(JsonArrayParser.FromJsonArray<AutoTowerDefinitionRecord>(files.AutoTowerDefinition)),
                TowerStages = JsonArrayParser.FromJsonArray<TowerStageRecord>(files.TowerStage),
                TowerPowerTargets = JsonArrayParser.FromJsonArray<TowerPowerTargetRecord>(files.TowerPowerTarget),
                TowerSubStages = JsonArrayParser.FromJsonArray<TowerSubStageRecord>(files.TowerSubStage),
                TowerBossCharacterRewards = JsonArrayParser.FromJsonArray<TowerBossCharacterRewardRecord>(files.TowerBossCharacterReward),
                TowerEnemyPools = JsonArrayParser.FromJsonArray<TowerEnemyPoolRecord>(files.TowerEnemyPool),
                BossGroups = JsonArrayParser.FromJsonArray<BossGroupRecord>(files.BossGroup),
                DungeonDefinitions = JsonArrayParser.FromJsonArray<DungeonDefinitionRecord>(files.DungeonDefinition),
                DungeonStages = JsonArrayParser.FromJsonArray<DungeonStageRecord>(files.DungeonStage),
                DungeonEncounters = JsonArrayParser.FromJsonArray<DungeonEncounterRecord>(files.DungeonEncounter),
                DungeonEnemyGroups = JsonArrayParser.FromJsonArray<DungeonEnemyGroupRecord>(files.DungeonEnemyGroup),
                TerritoryDefinitions = FilterEnabledTerritories(JsonArrayParser.FromJsonArray<TerritoryDefinitionRecord>(files.TerritoryDefinition)),
                DropTables = JsonArrayParser.FromJsonArray<DropTableRecord>(files.DropTable),
                InitialPlayerData = JsonArrayParser.FromJsonArray<InitialPlayerDataRecord>(files.InitialPlayerData),
            };

            store.BuildIndexes();
            return store;
        }

        public bool TryGetConfigInt(string id, out int value)
        {
            value = 0;
            return GlobalConfigById.TryGetValue(id, out var record)
                && int.TryParse(record.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        public bool TryGetConfigFloat(string id, out float value)
        {
            value = 0f;
            return GlobalConfigById.TryGetValue(id, out var record)
                && float.TryParse(record.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public bool TryGetConfigBool(string id, out bool value)
        {
            value = false;
            return GlobalConfigById.TryGetValue(id, out var record) && bool.TryParse(record.Value, out value);
        }

        public string[] SplitIds(string idList)
        {
            if (string.IsNullOrWhiteSpace(idList))
            {
                return Array.Empty<string>();
            }

            var rawItems = idList.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < rawItems.Length; i++)
            {
                rawItems[i] = rawItems[i].Trim();
            }

            return rawItems;
        }

        private void BuildIndexes()
        {
            LanguageTextById = BuildStringIndex(LanguageTexts, item => item.Id);
            GlobalConfigById = BuildStringIndex(GlobalConfigs, item => item.Id);
            CharacterModelById = BuildStringIndex(CharacterModels, item => item.Id);
            CharacterInitRangeById = BuildStringIndex(CharacterInitRanges, item => item.Id);
            CharacterAptitudeRangeById = BuildStringIndex(CharacterAptitudeRanges, item => item.Id);
            CharacterRatingWeightById = BuildStringIndex(CharacterRatingWeights, item => item.Id);
            CharacterExpByLevel = BuildIntIndex(CharacterExps, item => item.Level);
            SkillById = BuildStringIndex(Skills, item => item.Id);
            SkillEffectById = BuildStringIndex(SkillEffects, item => item.Id);
            InscriptionBookQualityById = BuildStringIndex(InscriptionBookQualities, item => item.Id);
            InscriptionBookById = BuildStringIndex(InscriptionBooks, item => item.Id);
            InscriptionBooksByQualityId = BuildStringGroup(InscriptionBooks, item => item.QualityId);
            InscriptionResonanceById = BuildStringIndex(InscriptionResonances, item => item.Id);
            StackableItemDefinitionById = BuildStringIndex(StackableItemDefinitions, item => item.Id);
            AutoTowerDefinitionById = BuildStringIndex(AutoTowerDefinitions, item => item.Id);
            TowerStageById = BuildIntIndex(FilterDefaultStageSet(TowerStages), item => item.StageId);
            TowerStageBySetAndId = BuildStringIndex(TowerStages, item => BuildTowerStageKey(item.StageSetId, item.StageId));
            TowerPowerTargetByStageId = BuildIntIndex(FilterDefaultStageSet(TowerPowerTargets), item => item.StageId);
            TowerPowerTargetBySetAndStageId = BuildStringIndex(TowerPowerTargets, item => BuildTowerStageKey(item.StageSetId, item.StageId));
            TowerSubStageByKey = BuildStringIndex(FilterDefaultStageSet(TowerSubStages), item => item.StageId + ":" + item.SubStageIndex);
            TowerSubStageBySetAndKey = BuildStringIndex(TowerSubStages, item => BuildTowerSubStageKey(item.StageSetId, item.StageId, item.SubStageIndex));
            TowerBossCharacterRewardByStageId = BuildIntIndex(FilterDefaultStageSet(TowerBossCharacterRewards), item => item.StageId);
            TowerBossCharacterRewardBySetAndStageId = BuildStringIndex(TowerBossCharacterRewards, item => BuildTowerStageKey(item.StageSetId, item.StageId));
            TowerEnemyPoolsByPoolId = BuildStringGroup(TowerEnemyPools, item => item.PoolId);
            BossGroupsByGroupId = BuildStringGroup(BossGroups, item => item.GroupId);
            DungeonDefinitionById = BuildStringIndex(DungeonDefinitions, item => item.Id);
            DungeonStageByKey = BuildStringIndex(DungeonStages, item => item.DungeonId + ":" + item.StageIndex);
            DungeonEncounterByKey = BuildStringIndex(DungeonEncounters, item => item.DungeonId + ":" + item.StageIndex + ":" + item.SubStageIndex);
            DungeonEnemyGroupsByGroupId = BuildStringGroup(DungeonEnemyGroups, item => item.GroupId);
            TerritoryDefinitionById = BuildStringIndex(TerritoryDefinitions, item => item.Id);
            DropTablesByTableId = BuildStringGroup(DropTables, item => item.DropTableId);
        }

        private static Dictionary<string, T> BuildStringIndex<T>(IEnumerable<T> items, Func<T, string> keySelector)
        {
            var result = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                var key = keySelector(item);
                if (!string.IsNullOrWhiteSpace(key))
                {
                    result[key] = item;
                }
            }

            return result;
        }

        private static CharacterModelRecord[] FilterEnabledCharacterModels(CharacterModelRecord[] items)
        {
            if (items == null || items.Length == 0)
            {
                return Array.Empty<CharacterModelRecord>();
            }

            var result = new List<CharacterModelRecord>();
            foreach (var item in items)
            {
                if (item != null && item.Enabled)
                {
                    result.Add(item);
                }
            }

            return result.ToArray();
        }

        private static TerritoryDefinitionRecord[] FilterEnabledTerritories(TerritoryDefinitionRecord[] items)
        {
            if (items == null || items.Length == 0)
            {
                return Array.Empty<TerritoryDefinitionRecord>();
            }

            var result = new List<TerritoryDefinitionRecord>();
            foreach (var item in items)
            {
                if (item != null && item.Enabled)
                {
                    result.Add(item);
                }
            }

            result.Sort((left, right) => left.SortOrder.CompareTo(right.SortOrder));
            return result.ToArray();
        }

        private static StackableItemDefinitionRecord[] FilterEnabledStackableItems(StackableItemDefinitionRecord[] items)
        {
            if (items == null || items.Length == 0)
            {
                return Array.Empty<StackableItemDefinitionRecord>();
            }

            var result = new List<StackableItemDefinitionRecord>();
            foreach (var item in items)
            {
                if (item != null && item.Enabled)
                {
                    result.Add(item);
                }
            }

            result.Sort((left, right) => left.SortOrder.CompareTo(right.SortOrder));
            return result.ToArray();
        }

        private static AutoTowerDefinitionRecord[] FilterEnabledAutoTowers(AutoTowerDefinitionRecord[] items)
        {
            if (items == null || items.Length == 0)
            {
                return Array.Empty<AutoTowerDefinitionRecord>();
            }

            var result = new List<AutoTowerDefinitionRecord>();
            foreach (var item in items)
            {
                if (item != null && item.Enabled)
                {
                    result.Add(item);
                }
            }

            return result.ToArray();
        }

        public static string ResolveStageSetId(AutoTowerDefinitionRecord tower)
        {
            return tower == null || string.IsNullOrWhiteSpace(tower.StageSetId)
                ? "stage_set_origin"
                : tower.StageSetId;
        }

        public static string BuildTowerStageKey(string stageSetId, int stageId)
        {
            return (string.IsNullOrWhiteSpace(stageSetId) ? "stage_set_origin" : stageSetId) + ":" + stageId;
        }

        public static string BuildTowerSubStageKey(string stageSetId, int stageId, int subStageIndex)
        {
            return BuildTowerStageKey(stageSetId, stageId) + ":" + subStageIndex;
        }

        private static List<TowerStageRecord> FilterDefaultStageSet(IEnumerable<TowerStageRecord> items)
        {
            var result = new List<TowerStageRecord>();
            foreach (var item in items)
            {
                if (item != null && ResolveStageSetIdValue(item.StageSetId) == "stage_set_origin")
                {
                    result.Add(item);
                }
            }

            return result;
        }

        private static List<TowerPowerTargetRecord> FilterDefaultStageSet(IEnumerable<TowerPowerTargetRecord> items)
        {
            var result = new List<TowerPowerTargetRecord>();
            foreach (var item in items)
            {
                if (item != null && ResolveStageSetIdValue(item.StageSetId) == "stage_set_origin")
                {
                    result.Add(item);
                }
            }

            return result;
        }

        private static List<TowerSubStageRecord> FilterDefaultStageSet(IEnumerable<TowerSubStageRecord> items)
        {
            var result = new List<TowerSubStageRecord>();
            foreach (var item in items)
            {
                if (item != null && ResolveStageSetIdValue(item.StageSetId) == "stage_set_origin")
                {
                    result.Add(item);
                }
            }

            return result;
        }

        private static List<TowerBossCharacterRewardRecord> FilterDefaultStageSet(IEnumerable<TowerBossCharacterRewardRecord> items)
        {
            var result = new List<TowerBossCharacterRewardRecord>();
            foreach (var item in items)
            {
                if (item != null && ResolveStageSetIdValue(item.StageSetId) == "stage_set_origin")
                {
                    result.Add(item);
                }
            }

            return result;
        }

        private static string ResolveStageSetIdValue(string stageSetId)
        {
            return string.IsNullOrWhiteSpace(stageSetId) ? "stage_set_origin" : stageSetId;
        }

        private static Dictionary<int, T> BuildIntIndex<T>(IEnumerable<T> items, Func<T, int> keySelector)
        {
            var result = new Dictionary<int, T>();
            foreach (var item in items)
            {
                result[keySelector(item)] = item;
            }

            return result;
        }

        private static Dictionary<string, List<T>> BuildStringGroup<T>(IEnumerable<T> items, Func<T, string> keySelector)
        {
            var result = new Dictionary<string, List<T>>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                var key = keySelector(item);
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                if (!result.TryGetValue(key, out var list))
                {
                    list = new List<T>();
                    result[key] = list;
                }

                list.Add(item);
            }

            return result;
        }
    }
}

