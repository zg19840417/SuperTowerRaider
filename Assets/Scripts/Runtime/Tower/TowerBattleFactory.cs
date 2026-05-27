using System;
using System.Collections.Generic;
using SuperTower.Runtime;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;

namespace SuperTower.Runtime.Tower
{
    public sealed class TowerBattleSetup
    {
        public TowerStageRecord Stage;
        public List<CharacterInstance> Players;
        public List<CharacterInstance> Enemies;
        public BattleOptions Options;
        public string EncounterType;
        public int SubStageIndex;
        public int EncounterLevel;
    }

    public sealed class TowerBattleFactory
    {
        private const int TimerDrivenBattleRoundLimit = 200;
        private const string ChapterWildRoleFamilyNormal = "FamilyNormal";
        private const string ChapterWildRoleMonsterFill = "MonsterFill";
        private const string ChapterWildRoleFamilyElite = "FamilyElite";
        private const string ChapterWildRoleFamilyBoss = "FamilyBoss";
        private readonly GameDataStore store;
        private readonly CharacterInstanceFactory characterFactory;
        private readonly CharacterAttributeCalculator attributeCalculator;
        private readonly BattleSimulator battleSimulator;
        private readonly Random random;

        public TowerBattleFactory(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            characterFactory = new CharacterInstanceFactory(store, seed);
            attributeCalculator = new CharacterAttributeCalculator(store);
            battleSimulator = new BattleSimulator(store);
            random = seed == 0 ? new Random() : new Random(seed);
        }

        public TowerBattleSetup CreateMonsterBattle(int stageId, List<CharacterInstance> players)
        {
            return CreateMonsterBattle(stageId, 0, players);
        }

        public TowerBattleSetup CreateMonsterBattle(int stageId, int completedSubStages, List<CharacterInstance> players)
        {
            return CreateMonsterBattle("stage_set_origin", stageId, completedSubStages, players);
        }

        public TowerBattleSetup CreateMonsterBattle(string stageSetId, int stageId, int completedSubStages, List<CharacterInstance> players)
        {
            var stage = GetStage(stageSetId, stageId);
            var pool = GetEnemyPool(stage);
            var encounterType = TowerStageRoute.GetEncounterType(stage.StageId, completedSubStages);
            if (encounterType == TowerStageRoute.EncounterBoss)
            {
                return CreateBossBattle(stageSetId, stageId, completedSubStages, players);
            }

            var encounterLevel = TowerStageRoute.GetEncounterLevel(stage.StageSetId, stage.StageId, completedSubStages);
            var subStage = GetSubStage(stageSetId, stage.StageId, completedSubStages + 1);
            var enemies = CreateFixedTowerEnemies(stage.StageSetId, stage.StageId, subStage);
            if (enemies == null)
            {
                enemies = encounterType == TowerStageRoute.EncounterElite
                    ? CreateEliteEnemies(stage.StageSetId, stage.StageId, encounterLevel, pool)
                    : CreateMonsterEnemies(stage.StageSetId, stage.StageId, encounterLevel, pool);
            }
            ApplySubStageEnemyMultiplier(enemies, subStage);
            return CreateSetup(stage, completedSubStages + 1, encounterLevel, players, enemies, encounterType);
        }

        public TowerBattleSetup CreateBossBattle(int stageId, List<CharacterInstance> players)
        {
            return CreateBossBattle(stageId, 0, players);
        }

        public TowerBattleSetup CreateBossBattle(int stageId, int completedSubStages, List<CharacterInstance> players)
        {
            return CreateBossBattle("stage_set_origin", stageId, completedSubStages, players);
        }

        public TowerBattleSetup CreateBossBattle(string stageSetId, int stageId, int completedSubStages, List<CharacterInstance> players)
        {
            var stage = GetStage(stageSetId, stageId);
            var group = GetBossGroup(stage);
            var pool = GetEnemyPool(stage);
            var encounterLevel = TowerStageRoute.GetEncounterLevel(stage.StageSetId, stage.StageId, completedSubStages);
            var subStage = GetSubStage(stageSetId, stage.StageId, completedSubStages + 1);
            var enemies = CreateFixedTowerEnemies(stage.StageSetId, stage.StageId, subStage) ?? CreateBossEnemies(stage.StageSetId, stage.StageId, encounterLevel, group, pool);
            ApplySubStageEnemyMultiplier(enemies, subStage);
            return CreateSetup(stage, completedSubStages + 1, encounterLevel, players, enemies, TowerStageRoute.EncounterBoss);
        }

        public BattleResult SimulateMonsterBattle(int stageId, List<CharacterInstance> players)
        {
            return Simulate(CreateMonsterBattle(stageId, players));
        }

        public BattleResult SimulateBossBattle(int stageId, List<CharacterInstance> players)
        {
            return Simulate(CreateBossBattle(stageId, players));
        }

        public BattleResult Simulate(TowerBattleSetup setup)
        {
            if (setup == null)
            {
                throw new ArgumentNullException(nameof(setup));
            }

            var result = battleSimulator.Simulate(setup.Players, setup.Enemies, setup.Options);
            result.EncounterType = setup.EncounterType;
            return result;
        }

        public TowerBattleSetup CreateChapterWildBattle(ChapterWildNodeRecord wildNode, List<CharacterInstance> players)
        {
            return CreateChapterWildBattle(wildNode, 0, players);
        }

        public TowerBattleSetup CreateChapterWildBattle(ChapterWildNodeRecord wildNode, int completedSubStages, List<CharacterInstance> players)
        {
            if (wildNode == null)
            {
                throw new ArgumentNullException(nameof(wildNode));
            }

            if (!store.ChapterWildEnemyPoolsByPoolId.TryGetValue(wildNode.EnemyPoolId, out var pool) || pool.Count == 0)
            {
                throw new InvalidOperationException("缺少章节野外敌人池：" + wildNode.EnemyPoolId);
            }

            var stage = new TowerStageRecord
            {
                StageSetId = string.IsNullOrWhiteSpace(wildNode.StageSetId) ? wildNode.WildNodeId : wildNode.StageSetId,
                StageId = Math.Max(1, wildNode.RecommendedLevelMin),
                RoundLimit = TimerDrivenBattleRoundLimit,
                EnemyPoolId = wildNode.EnemyPoolId,
                BossGroupId = wildNode.BossGroupId,
            };
            var encounterType = TowerStageRoute.GetEncounterType(stage.StageId, completedSubStages);
            var encounterLevel = ClampChapterWildLevel(wildNode, wildNode.RecommendedLevelMax);
            var enemies = encounterType == TowerStageRoute.EncounterBoss
                ? CreateChapterWildSpecialEnemy(wildNode, pool, ChapterWildRoleFamilyBoss, "首领", 1.4f, 1.1f)
                : encounterType == TowerStageRoute.EncounterElite
                    ? CreateChapterWildSpecialEnemy(wildNode, pool, ChapterWildRoleFamilyElite, "精英", 1.2f, 1.05f)
                    : CreateChapterWildEnemies(wildNode, pool, ResolveChapterWildEnemyCount(pool));
            ApplyChapterWildEnemyMultiplier(enemies, wildNode);
            return CreateSetup(stage, completedSubStages + 1, encounterLevel, players, enemies, encounterType);
        }

        private void ApplyChapterWildEnemyMultiplier(List<CharacterInstance> enemies, ChapterWildNodeRecord wildNode)
        {
            var slot = Math.Max(1, Math.Min(6, wildNode.TargetEquipmentSlot));
            var hpMultiplier = ResolveChapterWildHpMultiplier(wildNode, slot);
            var atkMultiplier = ResolveChapterWildAtkMultiplier(wildNode, slot);
            foreach (var enemy in enemies)
            {
                if (enemy == null)
                {
                    continue;
                }

                enemy.HpStatMultiplier *= hpMultiplier;
                enemy.AtkStatMultiplier *= atkMultiplier;
                attributeCalculator.RefreshRating(enemy);
            }
        }

        private float ResolveChapterWildHpMultiplier(ChapterWildNodeRecord wildNode, int targetEquipmentSlot)
        {
            // Slot 6 is anchored to the current data table's full equipment equivalent.
            // Earlier slots keep onboarding pressure lower because the team enters the node
            // before farming that node's target equipment slot.
            var fullEquipmentEquivalent = ResolveChapterWildFullEquipmentEquivalent(wildNode, true);
            switch (targetEquipmentSlot)
            {
                case 1:
                    return 0.38f;
                case 2:
                    return 0.70f;
                case 3:
                    return 0.95f;
                case 4:
                    return 1.15f;
                case 5:
                    return RoundMultiplier(Lerp(0.38f, fullEquipmentEquivalent, 4f / 5f));
                default:
                    return fullEquipmentEquivalent;
            }
        }

        private float ResolveChapterWildAtkMultiplier(ChapterWildNodeRecord wildNode, int targetEquipmentSlot)
        {
            // Slot 6 is anchored to the current data table's full equipment equivalent.
            // Earlier slots are discounted for entry flow.
            var fullEquipmentEquivalent = ResolveChapterWildFullEquipmentEquivalent(wildNode, false);
            switch (targetEquipmentSlot)
            {
                case 1:
                    return 0.30f;
                case 2:
                    return RoundMultiplier(Lerp(0.30f, fullEquipmentEquivalent, 1f / 5f));
                case 3:
                    return RoundMultiplier(Lerp(0.30f, fullEquipmentEquivalent, 2f / 5f));
                case 4:
                    return RoundMultiplier(Lerp(0.30f, fullEquipmentEquivalent, 3f / 5f));
                case 5:
                    return RoundMultiplier(Lerp(0.30f, fullEquipmentEquivalent, 4f / 5f));
                default:
                    return fullEquipmentEquivalent;
            }
        }

        private float ResolveChapterWildFullEquipmentEquivalent(ChapterWildNodeRecord wildNode, bool hp)
        {
            var level = Math.Max(1, wildNode?.RecommendedLevelMax ?? 1);
            var qualityIds = store.SplitIds(wildNode?.EquipmentQualityCsv);
            if (qualityIds.Length == 0)
            {
                qualityIds = new[] { RuntimeGameRules.InscriptionBookDefaultQualityId };
            }

            var total = 0f;
            var count = 0;
            foreach (var model in store.CharacterModels)
            {
                if (model == null || model.IsMonster || !model.PlayerObtainable || string.IsNullOrWhiteSpace(model.Profession))
                {
                    continue;
                }

                if (!store.CharacterInitRangeById.TryGetValue(model.InitRangeId, out var initRange))
                {
                    continue;
                }

                var nakedStat = CharacterAttributeCalculator.CalculateStatsAtLevel(
                    new CharacterStats(initRange.HpMax, initRange.AtkMax, 0, initRange.SpdMax, initRange.CritRateMax, initRange.CritDamageMax, initRange.AccuracyMax, initRange.ResistanceMax),
                    new CharacterAptitudes(initRange.HpMax, initRange.AtkMax, 0, initRange.SpdMax, initRange.CritRateMax, initRange.CritDamageMax, initRange.AccuracyMax, initRange.ResistanceMax),
                    level);
                var baseStat = hp ? Math.Max(1, nakedStat.Hp) : Math.Max(1, nakedStat.Atk);
                var equipmentStat = ResolveFullEquipmentFlatStat(model.Profession, level, qualityIds, hp);
                var expectedAffixPercent = ResolveExpectedRelevantEquipmentAffixPercent(qualityIds, hp);
                total += 1f + equipmentStat / baseStat + expectedAffixPercent;
                count++;
            }

            return count <= 0 ? 1f : RoundMultiplier(total / count);
        }

        private float ResolveFullEquipmentFlatStat(string profession, int level, string[] qualityIds, bool hp)
        {
            var currentTier = ResolveCurrentEquipmentTier(level);
            var total = 0f;
            for (var slot = 1; slot <= 6; slot++)
            {
                var best = FindBestEquipmentBook(profession, currentTier, level, slot, qualityIds);
                if (best != null)
                {
                    total += hp ? Math.Max(0f, best.MainMin) : Math.Max(0f, best.MainMax);
                }
            }

            return total;
        }

        private InscriptionBookRecord FindBestEquipmentBook(string profession, int currentTier, int level, int slot, string[] qualityIds)
        {
            InscriptionBookRecord best = null;
            foreach (var book in store.InscriptionBooks)
            {
                if (book == null
                    || !book.Enabled
                    || book.SlotNumber != slot
                    || !string.Equals(book.FamilyId, profession, StringComparison.Ordinal)
                    || ResolveEquipmentRequirementTier(book) != currentTier
                    || ResolveEquipmentTier(book) > level
                    || !ContainsQuality(qualityIds, book.QualityId))
                {
                    continue;
                }

                if (best == null || EquipmentQualityRank(book.QualityId) > EquipmentQualityRank(best.QualityId))
                {
                    best = book;
                }
            }

            return best;
        }

        private float ResolveExpectedRelevantEquipmentAffixPercent(string[] qualityIds, bool hp)
        {
            var bestQuality = ResolveBestQuality(qualityIds);
            var affixCount = EquipmentAffixCount(bestQuality);
            if (affixCount <= 0)
            {
                return 0f;
            }

            var relevantStatChance = hp ? 1f / 7f : 1f / 7f;
            return 6f * affixCount * ResolveExpectedPercentAffixValue() * relevantStatChance;
        }

        private float ResolveExpectedPercentAffixValue()
        {
            var maxPercent = ResolveConfigPermille("InscriptionAffixPercentMaxPermille", 180) / 1000f;
            var s = ResolveConfigPermille("InscriptionTierRateSPermille", 10);
            var a = ResolveConfigPermille("InscriptionTierRateAPermille", 30);
            var b = ResolveConfigPermille("InscriptionTierRateBPermille", 50);
            var c = ResolveConfigPermille("InscriptionTierRateCPermille", 80);
            var total = s + a + b + c;
            if (total <= 0)
            {
                return 0f;
            }

            return maxPercent * (s * 0.9f + a * 0.7f + b * 0.5f + c * 0.3f) / total;
        }

        private int ResolveConfigPermille(string id, int fallback)
        {
            return store.TryGetConfigInt(id, out var value) && value >= 0 ? value : fallback;
        }

        private static int ResolveCurrentEquipmentTier(int level)
        {
            return level < 10 ? 1 : Math.Min(90, (level / 10) * 10);
        }

        private static int ResolveEquipmentTier(InscriptionBookRecord record)
        {
            return record != null && int.TryParse(record.Tier, out var tier) ? Math.Max(1, tier) : 1;
        }

        private static int ResolveEquipmentRequirementTier(InscriptionBookRecord record)
        {
            return Math.Max(1, ResolveEquipmentTier(record) - EquipmentQualityOffset(record?.QualityId));
        }

        private static int EquipmentQualityOffset(string qualityId)
        {
            switch (qualityId)
            {
                case "BLUE": return 3;
                case "PURPLE": return 5;
                case "ORANGE": return 7;
                default: return 0;
            }
        }

        private static int EquipmentQualityRank(string qualityId)
        {
            switch (qualityId)
            {
                case "ORANGE": return 4;
                case "PURPLE": return 3;
                case "BLUE": return 2;
                default: return 1;
            }
        }

        private static int EquipmentAffixCount(string qualityId)
        {
            switch (qualityId)
            {
                case "ORANGE": return 3;
                case "PURPLE": return 2;
                case "BLUE": return 1;
                default: return 0;
            }
        }

        private static string ResolveBestQuality(string[] qualityIds)
        {
            var best = RuntimeGameRules.InscriptionBookDefaultQualityId;
            if (qualityIds == null)
            {
                return best;
            }

            foreach (var qualityId in qualityIds)
            {
                if (EquipmentQualityRank(qualityId) > EquipmentQualityRank(best))
                {
                    best = qualityId;
                }
            }

            return best;
        }

        private static bool ContainsQuality(string[] qualityIds, string qualityId)
        {
            if (qualityIds == null)
            {
                return false;
            }

            foreach (var item in qualityIds)
            {
                if (string.Equals(item, qualityId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static float Lerp(float from, float to, float t)
        {
            return from + (to - from) * Math.Max(0f, Math.Min(1f, t));
        }

        private static float RoundMultiplier(float value)
        {
            return (float)Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        private static int ResolveChapterWildEnemyCount(List<ChapterWildEnemyPoolRecord> pool)
        {
            var enemyCount = Math.Min(3, Math.Max(1, pool[0].MaxCount));
            foreach (var row in pool)
            {
                if (row != null)
                {
                    enemyCount = Math.Min(5, Math.Max(enemyCount, row.MaxCount));
                }
            }

            return enemyCount;
        }

        private List<CharacterInstance> CreateChapterWildSpecialEnemy(ChapterWildNodeRecord wildNode, List<ChapterWildEnemyPoolRecord> pool, string poolRole, string label, float hpMultiplier, float atkMultiplier)
        {
            var candidates = FilterChapterWildPool(pool, poolRole);
            if (candidates.Count == 0)
            {
                throw new InvalidOperationException("章节野外敌人池缺少职责：" + poolRole);
            }

            var picked = PickWeighted(candidates);
            var enemy = characterFactory.CreateEnemyBattleCharacter(
                picked.CharacterModelId,
                ClampChapterWildLevel(wildNode, wildNode.RecommendedLevelMax),
                RuntimeGameRules.RowBack,
                2,
                1f,
                null,
                label);
            enemy.Profession = RuntimeGameRules.ProfessionAllRound;
            enemy.HpStatMultiplier = hpMultiplier;
            enemy.AtkStatMultiplier = atkMultiplier;
            attributeCalculator.RefreshRating(enemy);
            return new List<CharacterInstance> { enemy };
        }

        private List<CharacterInstance> CreateChapterWildEnemies(ChapterWildNodeRecord wildNode, List<ChapterWildEnemyPoolRecord> pool, int count)
        {
            var enemies = new List<CharacterInstance>(count);
            var usedSlots = new HashSet<string>(StringComparer.Ordinal);
            var familyPool = FilterChapterWildFamilyNormalPool(pool);
            var monsterPool = FilterChapterWildPool(pool, ChapterWildRoleMonsterFill);
            if (familyPool.Count == 0)
            {
                throw new InvalidOperationException("章节野外敌人池缺少家族普通候选：" + wildNode.EnemyPoolId);
            }

            if (monsterPool.Count == 0)
            {
                throw new InvalidOperationException("章节野外敌人池缺少专属怪补位候选：" + wildNode.EnemyPoolId);
            }

            var familyCountMax = Math.Min(3, Math.Max(1, count - 1));
            var familyCount = random.Next(1, familyCountMax + 1);
            var pickedFamilyElements = new HashSet<string>(StringComparer.Ordinal);
            while (enemies.Count < familyCount && pickedFamilyElements.Count < 3)
            {
                var candidates = new List<ChapterWildEnemyPoolRecord>();
                foreach (var record in familyPool)
                {
                    if (!store.CharacterModelById.TryGetValue(record.CharacterModelId, out var model))
                    {
                        continue;
                    }

                    if (!pickedFamilyElements.Contains(model.Element))
                    {
                        candidates.Add(record);
                    }
                }

                if (candidates.Count == 0)
                {
                    break;
                }

                var picked = PickWeighted(candidates);
                if (store.CharacterModelById.TryGetValue(picked.CharacterModelId, out var pickedModel))
                {
                    pickedFamilyElements.Add(pickedModel.Element);
                }
                enemies.Add(CreateChapterWildEnemy(wildNode, picked, usedSlots, "小怪"));
            }

            while (enemies.Count < count)
            {
                enemies.Add(CreateChapterWildEnemy(wildNode, PickWeighted(monsterPool), usedSlots, "小怪"));
            }

            return enemies;
        }

        private CharacterInstance CreateChapterWildEnemy(ChapterWildNodeRecord wildNode, ChapterWildEnemyPoolRecord picked, HashSet<string> usedSlots, string label)
        {
            var enemyLevel = RollChapterWildEnemyLevel(wildNode, picked);
            var row = ResolveChapterWildRow(picked, usedSlots);
            var column = ResolveColumn(row, usedSlots);
            var enemy = characterFactory.CreateEnemyBattleCharacter(picked.CharacterModelId, enemyLevel, row, column, 1f, null, label);
            attributeCalculator.RefreshRating(enemy);
            return enemy;
        }

        private static List<ChapterWildEnemyPoolRecord> FilterChapterWildPool(List<ChapterWildEnemyPoolRecord> pool, string poolRole)
        {
            var result = new List<ChapterWildEnemyPoolRecord>();
            foreach (var record in pool)
            {
                if (record != null && record.PoolRole == poolRole)
                {
                    result.Add(record);
                }
            }

            return result;
        }

        private List<ChapterWildEnemyPoolRecord> FilterChapterWildFamilyNormalPool(List<ChapterWildEnemyPoolRecord> pool)
        {
            var result = new List<ChapterWildEnemyPoolRecord>();
            foreach (var record in pool)
            {
                if (record == null || record.PoolRole != ChapterWildRoleFamilyNormal)
                {
                    continue;
                }

                if (!store.CharacterModelById.TryGetValue(record.CharacterModelId, out var model))
                {
                    continue;
                }

                if (!model.IsMonster && (model.Element == "Water" || model.Element == "Fire" || model.Element == "Wind"))
                {
                    result.Add(record);
                }
            }

            return result;
        }

        private static int ClampChapterWildLevel(ChapterWildNodeRecord wildNode, int level)
        {
            var min = Math.Max(1, wildNode.RecommendedLevelMin);
            var max = Math.Max(min, wildNode.RecommendedLevelMax);
            return Math.Max(min, Math.Min(max, level));
        }

        private int RollChapterWildEnemyLevel(ChapterWildNodeRecord wildNode, ChapterWildEnemyPoolRecord poolRecord)
        {
            var recommendedMin = Math.Max(1, wildNode.RecommendedLevelMin);
            var recommendedMax = Math.Max(recommendedMin, wildNode.RecommendedLevelMax);
            var poolMin = Math.Max(1, poolRecord.MinLevel);
            var poolMax = Math.Max(poolMin, poolRecord.MaxLevel);
            var min = Math.Max(recommendedMin, poolMin);
            var max = Math.Min(recommendedMax, poolMax);
            if (max < min)
            {
                min = recommendedMin;
                max = recommendedMax;
            }

            return random.Next(min, max + 1);
        }

        private static string ResolveChapterWildRow(ChapterWildEnemyPoolRecord record, HashSet<string> usedSlots)
        {
            var preference = record == null ? string.Empty : record.RowPreference;
            if (preference == "Back")
            {
                return RuntimeGameRules.RowBack;
            }

            if (preference == "Front")
            {
                return RuntimeGameRules.RowFront;
            }

            return usedSlots.Count < 2 ? RuntimeGameRules.RowFront : RuntimeGameRules.RowBack;
        }

        private List<CharacterInstance> CreateMonsterEnemies(string stageSetId, int stageId, int encounterLevel, List<TowerEnemyPoolRecord> pool)
        {
            var count = GetMonsterUnitBudget(stageSetId, stageId);
            var usedSlots = new HashSet<string>(StringComparer.Ordinal);
            var enemies = new List<CharacterInstance>(count);
            var selectedRecords = SelectMonsterRecords(pool, CreateMonsterProfessionPlan(count), CreateMonsterQualityPlan(stageId, count));

            for (var i = 0; i < selectedRecords.Count; i++)
            {
                var enemyLevel = TowerStageRoute.GetEnemyLevelForUnit(stageSetId, stageId, i);
                var picked = selectedRecords[i];
                var row = ResolveMonsterRow(picked, usedSlots);
                var column = ResolveColumn(row, usedSlots);
                var enemy = characterFactory.CreateEnemyBattleCharacter(picked.CharacterModelId, enemyLevel, row, column, 1f, null, "小怪");
                attributeCalculator.RefreshRating(enemy);
                enemies.Add(enemy);
            }

            return enemies;
        }

        private List<CharacterInstance> CreateEliteEnemies(string stageSetId, int stageId, int encounterLevel, List<TowerEnemyPoolRecord> pool)
        {
            var enemyCount = Math.Min(3, TowerStageRoute.GetEnemyUnitCount(stageSetId, stageId));
            var enemies = new List<CharacterInstance>(enemyCount);
            var eliteRecord = PickWeighted(CreateEliteMonsterPool(GetSpecialEnemyQuality(stageId)));
            var eliteLevel = TowerStageRoute.GetEnemyLevelForUnit(stageSetId, stageId, 0);
            var elite = characterFactory.CreateEnemyBattleCharacter(eliteRecord.CharacterModelId, eliteLevel, RuntimeGameRules.RowBack, 2, 1f, null, "精英");
            elite.Profession = RuntimeGameRules.ProfessionAllRound;
            elite.HpStatMultiplier = 2.0f;
            elite.AtkStatMultiplier = 1.5f;
            attributeCalculator.RefreshRating(elite);
            enemies.Add(elite);

            AddFixedFrontMinions(enemies, pool, 1f, stageSetId, stageId, enemyCount);
            return enemies;
        }

        private List<CharacterInstance> CreateBossEnemies(string stageSetId, int stageId, int encounterLevel, List<BossGroupRecord> group, List<TowerEnemyPoolRecord> pool)
        {
            var earlyMultiplier = GetEarlyBossEncounterStrengthMultiplier(stageId);
            var enemyCount = Math.Min(3, TowerStageRoute.GetEnemyUnitCount(stageSetId, stageId));
            var enemies = new List<CharacterInstance>(enemyCount);
            group.Sort((left, right) => left.SlotIndex.CompareTo(right.SlotIndex));
            foreach (var row in group)
            {
                if (enemies.Count >= enemyCount)
                {
                    break;
                }

                var unitIndex = Math.Max(0, row.SlotIndex - 1);
                var level = row.Level > 0 ? row.Level : TowerStageRoute.GetEnemyLevelForUnit(stageSetId, stageId, unitIndex);
                var boss = characterFactory.CreateEnemyBattleCharacter(
                    row.CharacterModelId,
                    level,
                    row.Row,
                    row.Column,
                    1f,
                    store.SplitIds(row.SkillOverride),
                    "首领");
                boss.HpStatMultiplier = 2.5f * earlyMultiplier * Math.Max(0.01f, row.StatMultiplier);
                boss.AtkStatMultiplier = 1.75f * earlyMultiplier * Math.Max(0.01f, row.StatMultiplier);
                boss.Profession = RuntimeGameRules.ProfessionAllRound;
                attributeCalculator.RefreshRating(boss);
                enemies.Add(boss);
            }

            AddFixedFrontMinions(enemies, pool, earlyMultiplier, stageSetId, stageId, enemyCount);
            return enemies;
        }

        private void AddFixedFrontMinions(List<CharacterInstance> enemies, List<TowerEnemyPoolRecord> pool, float multiplier, string stageSetId, int stageId, int maxEnemies)
        {
            var minionRecords = SelectMonsterRecords(
                pool,
                new List<string> { RuntimeGameRules.ProfessionDefense, RuntimeGameRules.ProfessionAttack },
                CreateMonsterQualityPlan(stageId, 2));
            for (var i = 0; i < minionRecords.Count && enemies.Count < maxEnemies; i++)
            {
                var enemyLevel = TowerStageRoute.GetEnemyLevelForUnit(stageSetId, stageId, enemies.Count);
                var column = enemies.Count == 1 ? 1 : 3;
                var minion = characterFactory.CreateEnemyBattleCharacter(
                    minionRecords[i].CharacterModelId,
                    enemyLevel,
                    RuntimeGameRules.RowFront,
                    column,
                    1f,
                    null,
                    "小怪");
                minion.HpStatMultiplier = multiplier;
                minion.AtkStatMultiplier = multiplier;
                attributeCalculator.RefreshRating(minion);
                enemies.Add(minion);
            }
        }

        private List<CharacterInstance> CreateFixedTowerEnemies(string stageSetId, int stageId, TowerSubStageRecord subStage)
        {
            if (subStage == null || string.IsNullOrEmpty(subStage.EnemyGroupId))
            {
                return null;
            }

            if (!store.FixedEnemyGroupsByGroupId.TryGetValue(subStage.EnemyGroupId, out var group) || group.Count == 0)
            {
                throw new InvalidOperationException("Missing tower fixed enemy group: " + subStage.EnemyGroupId);
            }

            group.Sort((left, right) => left.SlotIndex.CompareTo(right.SlotIndex));
            var enemies = new List<CharacterInstance>(group.Count);
            foreach (var row in group)
            {
                var unitIndex = Math.Max(0, row.SlotIndex - 1);
                var enemyLevel = TowerStageRoute.GetEnemyLevelForUnit(stageSetId, stageId, unitIndex);
                var enemy = characterFactory.CreateEnemyBattleCharacter(
                    row.CharacterModelId,
                    enemyLevel,
                    row.Row,
                    row.Column,
                    1f,
                    store.SplitIds(row.SkillOverride),
                    row.EnemyType);
                if (row.EnemyType == "精英" || row.EnemyType == "首领")
                {
                    enemy.Profession = RuntimeGameRules.ProfessionAllRound;
                }

                enemy.HpStatMultiplier = Math.Max(0.01f, row.HpMultiplier);
                enemy.AtkStatMultiplier = Math.Max(0.01f, row.AtkMultiplier);
                attributeCalculator.RefreshRating(enemy);
                enemies.Add(enemy);
            }

            return enemies;
        }

        private void ApplySubStageEnemyMultiplier(List<CharacterInstance> enemies, TowerSubStageRecord subStage)
        {
            var hpMultiplier = Math.Max(0.01f, subStage.EnemyHpMultiplier);
            var atkMultiplier = Math.Max(0.01f, subStage.EnemyAtkMultiplier);
            foreach (var enemy in enemies)
            {
                enemy.HpStatMultiplier *= hpMultiplier;
                enemy.AtkStatMultiplier *= atkMultiplier;
                attributeCalculator.RefreshRating(enemy);
            }
        }

        private List<TowerEnemyPoolRecord> SelectMonsterRecords(List<TowerEnemyPoolRecord> pool, List<string> professions, List<CharacterQuality> qualities)
        {
            var selected = new List<TowerEnemyPoolRecord>(professions.Count);
            var usedRecords = new HashSet<TowerEnemyPoolRecord>();
            var normalPool = CreateNormalMonsterPool(pool);
            for (var i = 0; i < professions.Count; i++)
            {
                var quality = qualities != null && i < qualities.Count ? qualities[i] : CharacterQuality.R;
                var picked = PickWeightedByProfessionAndQuality(normalPool, professions[i], quality, usedRecords);
                selected.Add(picked);
                usedRecords.Add(picked);
            }

            return selected;
        }

        private List<TowerEnemyPoolRecord> CreateNormalMonsterPool(List<TowerEnemyPoolRecord> pool)
        {
            var result = new List<TowerEnemyPoolRecord>();
            foreach (var record in pool)
            {
                if (!IsLightDarkMonster(record))
                {
                    result.Add(record);
                }
            }

            return result.Count > 0 ? result : pool;
        }

        private List<TowerEnemyPoolRecord> CreateEliteMonsterPool(CharacterQuality quality)
        {
            var result = new List<TowerEnemyPoolRecord>();
            foreach (var model in store.CharacterModels)
            {
                if (!model.Enabled
                    || !model.IsMonster
                    || !RuntimeGameRules.IsLightDarkElement(model.Element)
                    || ParseQuality(model.QualityId) != quality)
                {
                    continue;
                }

                result.Add(new TowerEnemyPoolRecord
                {
                    PoolId = "elite_light_dark",
                    CharacterModelId = model.Id,
                    MinLevel = 1,
                    MaxLevel = CharacterAttributeCalculator.MaxCharacterLevel,
                    Weight = 100,
                    MinCount = 1,
                    MaxCount = 1,
                    RowPreference = model.DefaultRow,
                });
            }

            return result.Count > 0 ? result : CreateAnyEliteMonsterPool();
        }

        private List<TowerEnemyPoolRecord> CreateAnyEliteMonsterPool()
        {
            var result = new List<TowerEnemyPoolRecord>();
            foreach (var model in store.CharacterModels)
            {
                if (!model.Enabled || !model.IsMonster || !RuntimeGameRules.IsLightDarkElement(model.Element))
                {
                    continue;
                }

                result.Add(new TowerEnemyPoolRecord
                {
                    PoolId = "elite_light_dark",
                    CharacterModelId = model.Id,
                    MinLevel = 1,
                    MaxLevel = CharacterAttributeCalculator.MaxCharacterLevel,
                    Weight = 100,
                    MinCount = 1,
                    MaxCount = 1,
                    RowPreference = model.DefaultRow,
                });
            }

            return result;
        }

        private TowerEnemyPoolRecord PickWeightedByProfessionAndQuality(
            List<TowerEnemyPoolRecord> pool,
            string profession,
            CharacterQuality quality,
            HashSet<TowerEnemyPoolRecord> usedRecords)
        {
            var candidates = new List<TowerEnemyPoolRecord>();
            foreach (var record in pool)
            {
                if (!usedRecords.Contains(record)
                    && CanAddQualityToEnemyTeam(record, usedRecords)
                    && ResolveModelProfession(record) == profession
                    && ResolveModelQuality(record) == quality)
                {
                    candidates.Add(record);
                }
            }

            if (candidates.Count == 0)
            {
                foreach (var record in pool)
                {
                    if (CanAddQualityToEnemyTeam(record, usedRecords)
                        && ResolveModelProfession(record) == profession
                        && ResolveModelQuality(record) == quality)
                    {
                        candidates.Add(record);
                    }
                }
            }

            if (candidates.Count == 0)
            {
                foreach (var record in pool)
                {
                    if (!usedRecords.Contains(record)
                        && CanAddQualityToEnemyTeam(record, usedRecords)
                        && ResolveModelProfession(record) == profession)
                    {
                        candidates.Add(record);
                    }
                }
            }

            if (candidates.Count == 0)
            {
                foreach (var record in pool)
                {
                    if (CanAddQualityToEnemyTeam(record, usedRecords))
                    {
                        candidates.Add(record);
                    }
                }
            }

            return candidates.Count == 0 ? PickWeighted(pool) : PickWeighted(candidates);
        }

        private bool CanAddQualityToEnemyTeam(TowerEnemyPoolRecord candidate, HashSet<TowerEnemyPoolRecord> selectedRecords)
        {
            var quality = ResolveModelQuality(candidate);
            var highRankCount = IsAtLeastQuality(quality, CharacterQuality.SR) ? 1 : 0;
            var ssrRankCount = IsAtLeastQuality(quality, CharacterQuality.SSR) ? 1 : 0;
            var urRankCount = IsAtLeastQuality(quality, CharacterQuality.UR) ? 1 : 0;

            foreach (var selected in selectedRecords)
            {
                var selectedQuality = ResolveModelQuality(selected);
                if (IsAtLeastQuality(selectedQuality, CharacterQuality.SR))
                {
                    highRankCount++;
                }

                if (IsAtLeastQuality(selectedQuality, CharacterQuality.SSR))
                {
                    ssrRankCount++;
                }

                if (IsAtLeastQuality(selectedQuality, CharacterQuality.UR))
                {
                    urRankCount++;
                }
            }

            return highRankCount <= 3 && ssrRankCount <= 2 && urRankCount <= 1;
        }

        private static bool IsAtLeastQuality(CharacterQuality quality, CharacterQuality threshold)
        {
            return QualityRank(quality) >= QualityRank(threshold);
        }

        private static int QualityRank(CharacterQuality quality)
        {
            switch (quality)
            {
                case CharacterQuality.R:
                    return 1;
                case CharacterQuality.SR:
                    return 2;
                case CharacterQuality.SSR:
                    return 3;
                case CharacterQuality.UR:
                    return 4;
                case CharacterQuality.LE:
                    return 5;
                case CharacterQuality.SP:
                    return 6;
                default:
                    return 0;
            }
        }

        private TowerBattleSetup CreateSetup(
            TowerStageRecord stage,
            int subStageIndex,
            int encounterLevel,
            List<CharacterInstance> players,
            List<CharacterInstance> enemies,
            string encounterType)
        {
            if (players == null || players.Count == 0)
            {
                throw new ArgumentException("玩家队伍不能为空", nameof(players));
            }

            var options = new BattleOptions
            {
                RoundLimit = Math.Max(stage.RoundLimit, TimerDrivenBattleRoundLimit),
            };

            return new TowerBattleSetup
            {
                Stage = stage,
                Players = players,
                Enemies = enemies,
                EncounterType = encounterType,
                SubStageIndex = subStageIndex,
                EncounterLevel = encounterLevel,
                Options = options,
            };
        }

        private TowerStageRecord GetStage(int stageId)
        {
            if (!store.TowerStageById.TryGetValue(stageId, out var stage))
            {
                throw new InvalidOperationException("缺少塔层配置：" + stageId);
            }

            return stage;
        }

        private TowerStageRecord GetStage(string stageSetId, int stageId)
        {
            var key = GameDataStore.BuildTowerStageKey(stageSetId, stageId);
            if (!store.TowerStageBySetAndId.TryGetValue(key, out var stage))
            {
                throw new InvalidOperationException("缺少塔层配置：" + key);
            }

            return stage;
        }

        private List<TowerEnemyPoolRecord> GetEnemyPool(TowerStageRecord stage)
        {
            if (!store.TowerEnemyPoolsByPoolId.TryGetValue(stage.EnemyPoolId, out var pool) || pool.Count == 0)
            {
                throw new InvalidOperationException("缺少小怪池：" + stage.EnemyPoolId);
            }

            return pool;
        }

        private List<BossGroupRecord> GetBossGroup(TowerStageRecord stage)
        {
            if (!store.BossGroupsByGroupId.TryGetValue(stage.BossGroupId, out var group) || group.Count == 0)
            {
                throw new InvalidOperationException("缺少 BOSS 阵容：" + stage.BossGroupId);
            }

            return new List<BossGroupRecord>(group);
        }

        private TowerSubStageRecord GetSubStage(int stageId, int subStageIndex)
        {
            var key = stageId + ":" + subStageIndex;
            if (!store.TowerSubStageByKey.TryGetValue(key, out var subStage))
            {
                throw new InvalidOperationException("Missing tower substage: " + key);
            }

            return subStage;
        }

        private TowerSubStageRecord GetSubStage(string stageSetId, int stageId, int subStageIndex)
        {
            var key = GameDataStore.BuildTowerSubStageKey(stageSetId, stageId, subStageIndex);
            if (!store.TowerSubStageBySetAndKey.TryGetValue(key, out var subStage))
            {
                throw new InvalidOperationException("Missing tower substage: " + key);
            }

            return subStage;
        }

        private TowerEnemyPoolRecord PickWeighted(List<TowerEnemyPoolRecord> pool)
        {
            var totalWeight = 0;
            foreach (var record in pool)
            {
                totalWeight += Math.Max(0, record.Weight);
            }

            if (totalWeight <= 0)
            {
                return pool[0];
            }

            var roll = random.Next(1, totalWeight + 1);
            var cursor = 0;
            foreach (var record in pool)
            {
                cursor += Math.Max(0, record.Weight);
                if (roll <= cursor)
                {
                    return record;
                }
            }

            return pool[pool.Count - 1];
        }

        private ChapterWildEnemyPoolRecord PickWeighted(List<ChapterWildEnemyPoolRecord> pool)
        {
            var totalWeight = 0;
            foreach (var record in pool)
            {
                totalWeight += Math.Max(0, record.Weight);
            }

            if (totalWeight <= 0)
            {
                return pool[0];
            }

            var roll = random.Next(1, totalWeight + 1);
            var cursor = 0;
            foreach (var record in pool)
            {
                cursor += Math.Max(0, record.Weight);
                if (roll <= cursor)
                {
                    return record;
                }
            }

            return pool[pool.Count - 1];
        }

        private static int GetMonsterUnitBudget(string stageSetId, int stageId)
        {
            return TowerStageRoute.GetEnemyUnitCount(stageSetId, stageId);
        }

        private static List<CharacterQuality> CreateMonsterQualityPlan(int stageId, int count)
        {
            var result = new List<CharacterQuality>(Math.Max(0, count));
            var r = 5;
            var sr = 1;
            var ssr = 0;
            var ur = 0;
            if (stageId >= 90)
            {
                r = 2;
                sr = 2;
                ssr = 1;
                ur = 1;
            }
            else if (stageId >= 70)
            {
                r = 3;
                sr = 1;
                ssr = 1;
                ur = 1;
            }
            else if (stageId >= 50)
            {
                r = 3;
                sr = 2;
                ssr = 1;
            }
            else if (stageId >= 40)
            {
                r = 4;
                sr = 1;
                ssr = 1;
            }
            else if (stageId >= 10)
            {
                r = 4;
                sr = 2;
                ssr = 0;
            }

            AddQuality(result, CharacterQuality.R, r, count);
            AddQuality(result, CharacterQuality.SR, sr, count);
            AddQuality(result, CharacterQuality.SSR, ssr, count);
            AddQuality(result, CharacterQuality.UR, ur, count);
            while (result.Count < count)
            {
                result.Add(CharacterQuality.R);
            }

            return result;
        }

        private static void AddQuality(List<CharacterQuality> result, CharacterQuality quality, int amount, int maxCount)
        {
            for (var i = 0; i < amount && result.Count < maxCount; i++)
            {
                result.Add(quality);
            }
        }

        private static CharacterQuality GetSpecialEnemyQuality(int stageId)
        {
            if (stageId >= 70)
            {
                return CharacterQuality.UR;
            }

            return stageId >= 30 ? CharacterQuality.SSR : CharacterQuality.SR;
        }

        private List<string> CreateMonsterProfessionPlan(int actualUnitCount)
        {
            var professions = new List<string>(actualUnitCount);
            if (actualUnitCount <= 1)
            {
                professions.Add(RuntimeGameRules.ProfessionAttack);
            }
            else if (actualUnitCount == 2)
            {
                professions.Add(random.Next(2) == 0 ? RuntimeGameRules.ProfessionDefense : RuntimeGameRules.ProfessionSupport);
                professions.Add(RuntimeGameRules.ProfessionAttack);
            }
            else if (actualUnitCount == 3)
            {
                professions.Add(RuntimeGameRules.ProfessionDefense);
                professions.Add(RuntimeGameRules.ProfessionAttack);
                professions.Add(RuntimeGameRules.ProfessionSupport);
            }
            else if (actualUnitCount == 4)
            {
                professions.Add(RuntimeGameRules.ProfessionDefense);
                professions.Add(RuntimeGameRules.ProfessionAttack);
                professions.Add(RuntimeGameRules.ProfessionSupport);
                professions.Add(PickAnyProfession());
            }
            else
            {
                professions.Add(RuntimeGameRules.ProfessionDefense);
                professions.Add(RuntimeGameRules.ProfessionAttack);
                professions.Add(RuntimeGameRules.ProfessionSupport);
                var extras = PickTwoDifferentProfessions();
                professions.Add(extras[0]);
                professions.Add(extras[1]);
            }

            return professions;
        }

        private string PickAnyProfession()
        {
            return RuntimeGameRules.Professions[random.Next(RuntimeGameRules.Professions.Length)];
        }

        private string[] PickTwoDifferentProfessions()
        {
            var professions = new List<string>
            {
                RuntimeGameRules.ProfessionDefense,
                RuntimeGameRules.ProfessionAttack,
                RuntimeGameRules.ProfessionSupport,
            };
            var firstIndex = random.Next(professions.Count);
            var first = professions[firstIndex];
            professions.RemoveAt(firstIndex);
            return new[] { first, professions[random.Next(professions.Count)] };
        }

        private static float GetEarlyBossEncounterStrengthMultiplier(int stageId)
        {
            if (stageId <= 1)
            {
                return 0.40f;
            }

            if (stageId == 2)
            {
                return 0.60f;
            }

            if (stageId == 3)
            {
                return 0.80f;
            }

            return stageId == 4 ? 0.90f : 1f;
        }

        private string ResolveMonsterRow(TowerEnemyPoolRecord record, HashSet<string> usedSlots)
        {
            if (ResolveModelProfession(record) == RuntimeGameRules.ProfessionDefense && HasFreeSlot(RuntimeGameRules.RowFront, usedSlots))
            {
                return RuntimeGameRules.RowFront;
            }

            return ResolveRow(record.RowPreference, usedSlots);
        }

        private string ResolveRow(string preference, HashSet<string> usedSlots)
        {
            if (!string.IsNullOrWhiteSpace(preference) && preference != "Any" && HasFreeSlot(preference, usedSlots))
            {
                return preference;
            }

            return HasFreeSlot(RuntimeGameRules.RowFront, usedSlots) ? RuntimeGameRules.RowFront : RuntimeGameRules.RowBack;
        }

        private static int ResolveColumn(string row, HashSet<string> usedSlots)
        {
            for (var column = 1; column <= 3; column++)
            {
                if (usedSlots.Add(SlotKey(row, column)))
                {
                    return column;
                }
            }

            return 3;
        }

        private string ResolveModelProfession(TowerEnemyPoolRecord record)
        {
            return store.CharacterModelById.TryGetValue(record.CharacterModelId, out var model) ? model.Profession : string.Empty;
        }

        private CharacterQuality ResolveModelQuality(TowerEnemyPoolRecord record)
        {
            return store.CharacterModelById.TryGetValue(record.CharacterModelId, out var model)
                ? ParseQuality(model.QualityId)
                : CharacterQuality.N;
        }

        private static CharacterQuality ParseQuality(string value)
        {
            return Enum.TryParse(value, out CharacterQuality quality) ? quality : CharacterQuality.N;
        }

        private bool IsLightDarkMonster(TowerEnemyPoolRecord record)
        {
            return store.CharacterModelById.TryGetValue(record.CharacterModelId, out var model)
                && RuntimeGameRules.IsLightDarkElement(model.Element);
        }

        private static bool HasFreeSlot(string row, HashSet<string> usedSlots)
        {
            return !usedSlots.Contains(SlotKey(row, 1))
                || !usedSlots.Contains(SlotKey(row, 2))
                || !usedSlots.Contains(SlotKey(row, 3));
        }

        private static string SlotKey(string row, int column)
        {
            return row + ":" + column;
        }
    }
}
