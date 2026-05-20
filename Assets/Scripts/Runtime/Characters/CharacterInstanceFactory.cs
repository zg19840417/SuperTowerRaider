using System;
using System.Collections.Generic;
using SuperTower.Runtime.Data;

namespace SuperTower.Runtime.Characters
{
    public sealed class CharacterInstanceFactory
    {
        private readonly GameDataStore store;
        private readonly CharacterAttributeCalculator calculator;
        private readonly Random random;
        private int nextInstanceIndex;

        public CharacterInstanceFactory(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            calculator = new CharacterAttributeCalculator(store);
            random = seed == 0 ? new Random() : new Random(seed);
        }

        public CharacterInstance CreateFromModel(string modelId, int level = 1)
        {
            return CreateFromModel(modelId, level, 0, string.Empty, 0, 1f, null);
        }

        public CharacterInstance CreateBattleCharacter(
            string modelId,
            int level,
            string row,
            int column,
            float statMultiplier,
            string[] skillOverride = null)
        {
            return CreateFromModel(modelId, level, 0, row, column, statMultiplier, skillOverride);
        }

        public CharacterInstance CreateEnemyBattleCharacter(
            string modelId,
            int level,
            string row,
            int column,
            float extraStatMultiplier = 1f,
            string[] skillOverride = null,
            string enemyType = "")
        {
            return CreateFromModel(
                modelId,
                level,
                0,
                row,
                column,
                extraStatMultiplier <= 0f ? 1f : extraStatMultiplier,
                skillOverride,
                true,
                enemyType);
        }

        public CharacterInstance CreateFromInitialData(InitialPlayerDataRecord initialData)
        {
            if (initialData == null)
            {
                throw new ArgumentNullException(nameof(initialData));
            }

            return CreateFromModel(
                initialData.RefId,
                Math.Max(1, initialData.Level),
                initialData.TeamSlot,
                initialData.Row,
                initialData.Column,
                1f,
                null);
        }

        public List<CharacterInstance> CreateInitialCharacters()
        {
            var result = new List<CharacterInstance>();
            var usedRandomModels = new HashSet<string>(StringComparer.Ordinal);
            foreach (var initialData in store.InitialPlayerData)
            {
                if (initialData.DataType != "Character" && initialData.DataType != "RandomCharacter")
                {
                    continue;
                }

                for (var i = 0; i < Math.Max(1, initialData.Count); i++)
                {
                    result.Add(initialData.DataType == "RandomCharacter"
                        ? CreateFromRandomInitialData(initialData, usedRandomModels)
                        : CreateFromInitialData(initialData));
                }
            }

            return result;
        }

        private CharacterInstance CreateFromRandomInitialData(
            InitialPlayerDataRecord initialData,
            HashSet<string> usedRandomModels)
        {
            var candidates = store.SplitIds(initialData.RefId);
            if (candidates.Length == 0)
            {
                throw new InvalidOperationException("RandomCharacter initial data requires at least one RefId.");
            }

            var available = new List<string>();
            foreach (var modelId in candidates)
            {
                if (!usedRandomModels.Contains(modelId))
                {
                    available.Add(modelId);
                }
            }

            if (available.Count == 0)
            {
                available.AddRange(candidates);
            }

            var selected = available[random.Next(available.Count)];
            usedRandomModels.Add(selected);
            return CreateFromModel(
                selected,
                Math.Max(1, initialData.Level),
                initialData.TeamSlot,
                initialData.Row,
                initialData.Column,
                1f,
                null);
        }

        private CharacterInstance CreateFromModel(
            string modelId,
            int level,
            int teamSlot,
            string row,
            int column,
            float statMultiplier,
            string[] skillOverride)
        {
            return CreateFromModel(modelId, level, teamSlot, row, column, statMultiplier, skillOverride, false);
        }

        private CharacterInstance CreateFromModel(
            string modelId,
            int level,
            int teamSlot,
            string row,
            int column,
            float statMultiplier,
            string[] skillOverride,
            bool enemyScaling)
        {
            return CreateFromModel(modelId, level, teamSlot, row, column, statMultiplier, skillOverride, enemyScaling, string.Empty);
        }

        private CharacterInstance CreateFromModel(
            string modelId,
            int level,
            int teamSlot,
            string row,
            int column,
            float statMultiplier,
            string[] skillOverride,
            bool enemyScaling,
            string enemyType)
        {
            if (!store.CharacterModelById.TryGetValue(modelId, out var model))
            {
                throw new InvalidOperationException("Missing character model: " + modelId);
            }

            if (!model.Enabled)
            {
                throw new InvalidOperationException("Character model is disabled: " + modelId);
            }

            if (!enemyScaling && model.IsMonster)
            {
                throw new InvalidOperationException("Monster model cannot be added to player characters: " + modelId);
            }

            level = Math.Max(1, Math.Min(CharacterAttributeCalculator.MaxCharacterLevel, level));
            var maxAptitudes = GetMaxAptitudes(model);
            var aptitudes = maxAptitudes;
            var baseStats = GetBaseStats(model);
            var quality = Enum.TryParse(model.QualityId, out CharacterQuality fixedQuality)
                ? fixedQuality
                : CharacterQuality.N;
            var skillIds = skillOverride != null && skillOverride.Length > 0
                ? skillOverride
                : RollInitialSkills(model, quality, enemyScaling, level, enemyType);

            var character = new CharacterInstance
            {
                InstanceId = CreateInstanceId(model.Id),
                ModelId = model.Id,
                Profession = model.Profession,
                Element = model.Element,
                Level = level,
                Exp = 0,
                BaseStats = baseStats,
                Aptitudes = aptitudes,
                MaxAptitudes = maxAptitudes,
                StatMultiplier = statMultiplier <= 0f ? 1f : statMultiplier,
                HpStatMultiplier = 1f,
                AtkStatMultiplier = 1f,
                DefStatMultiplier = 1f,
                SpdStatMultiplier = 1f,
                SkillIds = skillIds,
                RatingScore = 0f,
                Quality = quality,
                TeamSlot = teamSlot,
                Row = string.IsNullOrWhiteSpace(row) ? model.DefaultRow : row,
                Column = column,
                EnemyType = enemyType,
            };
            character.EnsureSkillLevels(0);
            if (enemyScaling)
            {
                character.InscriptionSlots.Clear();
                CharacterSkillService.SyncEnemySkillLevelsToCharacterLevel(character);
            }
            else
            {
                character.EnsureInscriptionSlots();
                CharacterSkillService.SyncPlayerGrowthToCharacterLevel(character);
            }
            calculator.RefreshRating(character);
            return character;
        }

        private CharacterAptitudes GetMaxAptitudes(CharacterModelRecord model)
        {
            if (!store.CharacterAptitudeRangeById.TryGetValue(model.AptitudeRangeId, out var range))
            {
                throw new InvalidOperationException("Missing character aptitude range: " + model.AptitudeRangeId);
            }

            return new CharacterAptitudes(
                range.HpAptMax,
                range.AtkAptMax,
                0f,
                range.SpdAptMax,
                range.CritRateAptMax,
                range.CritDamageAptMax,
                range.AccuracyAptMax,
                range.ResistanceAptMax);
        }

        private CharacterStats GetBaseStats(CharacterModelRecord model)
        {
            if (!store.CharacterInitRangeById.TryGetValue(model.InitRangeId, out var range))
            {
                throw new InvalidOperationException("Missing character init range: " + model.InitRangeId);
            }

            return CharacterAttributeCalculator.CalculateBaseStatsFromInitRange(range);
        }

        private string[] RollInitialSkills(
            CharacterModelRecord model,
            CharacterQuality quality,
            bool isEnemy,
            int level,
            string enemyType)
        {
            var result = new List<string>();
            var templateSkills = store.SplitIds(model.TemplateSkillIds);
            var maxSkillCount = GetInitialSkillLimit();
            for (var i = 0; i < templateSkills.Length && result.Count < maxSkillCount; i++)
            {
                var skillId = templateSkills[i];
                if (string.IsNullOrWhiteSpace(skillId))
                {
                    continue;
                }

                AddUniqueSkill(result, skillId);
            }

            return result.ToArray();
        }

        private int GetInitialSkillLimit()
        {
            if (!store.TryGetConfigInt("MaxSkillSlot", out var value) || value <= 0)
            {
                throw new InvalidOperationException("Missing or invalid global config: MaxSkillSlot");
            }

            return value;
        }

        private static bool AddUniqueSkill(List<string> result, string skillId)
        {
            if (string.IsNullOrWhiteSpace(skillId) || result.Contains(skillId))
            {
                return false;
            }

            result.Add(skillId);
            return true;
        }

        private string CreateInstanceId(string modelId)
        {
            nextInstanceIndex++;
            return modelId + "_" + nextInstanceIndex.ToString("D4");
        }

        private int NextInt(int minInclusive, int maxInclusive)
        {
            if (maxInclusive <= minInclusive)
            {
                return minInclusive;
            }

            return random.Next(minInclusive, maxInclusive + 1);
        }

    }
}

