using System;
using System.Collections.Generic;
using SuperTower.Runtime;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Fusion
{
    public sealed class CharacterFusionService
    {
        private readonly GameDataStore store;
        private readonly CharacterAttributeCalculator calculator;
        private readonly Random random;

        public CharacterFusionService(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            calculator = new CharacterAttributeCalculator(store);
            random = seed == 0 ? new Random() : new Random(seed);
        }

        public CharacterFusionResult Fuse(
            PlayerRuntimeState state,
            string firstCharacterId,
            string secondCharacterId)
        {
            var first = FindCharacter(state, firstCharacterId);
            var second = FindCharacter(state, secondCharacterId);
            if (first == null || second == null)
            {
                return Fail("TXT_FUSION_ERROR_CHARACTER_NOT_FOUND");
            }

            if (first == second)
            {
                return Fail("TXT_FUSION_ERROR_SAME_INSTANCE");
            }

            if (first.TeamSlot > 0 || second.TeamSlot > 0)
            {
                return Fail("TXT_FUSION_ERROR_DEPLOYED_CHARACTER");
            }

            var sameHero = IsSameHeroName(first, second);
            var newCharacter = sameHero
                ? CreateRefinedCharacter(state, first, second)
                : CreateFusedCharacter(state, first, second);
            state.Characters.Remove(first);
            state.Characters.Remove(second);
            state.Characters.Add(newCharacter);

            return new CharacterFusionResult
            {
                Success = true,
                NewCharacter = newCharacter,
                Mode = sameHero ? "Refine" : "Fusion",
            };
        }

        private CharacterInstance CreateRefinedCharacter(PlayerRuntimeState state, CharacterInstance first, CharacterInstance second)
        {
            var modelId = SelectMaterialModelId(first, second);
            return CreateFreshCharacter(state, modelId, "refine");
        }

        private CharacterInstance CreateFusedCharacter(PlayerRuntimeState state, CharacterInstance first, CharacterInstance second)
        {
            if (random.NextDouble() < 0.2)
            {
                return CreateFreshCharacter(state, PickRandomCoreHeroModelId(), "fusion");
            }

            var modelId = SelectMaterialModelId(first, second);
            return CreateFreshCharacter(state, modelId, "fusion");
        }

        private CharacterInstance CreateFreshCharacter(PlayerRuntimeState state, string modelId, string idPrefix)
        {
            var maxAptitudes = ResolveTemplateMaxAptitudes(modelId);
            var character = CreateCharacterFromAptitudes(state, modelId, maxAptitudes, maxAptitudes, idPrefix);
            if (store.CharacterModelById.TryGetValue(modelId, out var model))
            {
                character.SkillIds = RollInitialSkills(model);
                character.EnsureSkillLevels(0);
                CharacterSkillService.InitializePlayerSkillLevels(character);
            }

            calculator.RefreshRating(character);
            return character;
        }

        private CharacterInstance CreateCharacterFromAptitudes(
            PlayerRuntimeState state,
            string modelId,
            CharacterAptitudes aptitudes,
            CharacterAptitudes maxAptitudes,
            string idPrefix)
        {
            var baseStats = ResolveTemplateBaseStats(modelId);
            var character = new CharacterInstance
            {
                InstanceId = state.CreateCharacterInstanceId(idPrefix),
                ModelId = modelId,
                Profession = ResolveProfession(modelId),
                Element = ResolveElement(modelId),
                Level = 1,
                Exp = 0,
                BaseStats = baseStats,
                Aptitudes = aptitudes,
                MaxAptitudes = maxAptitudes,
                StatMultiplier = 1f,
                HpStatMultiplier = 1f,
                AtkStatMultiplier = 1f,
                DefStatMultiplier = 1f,
                SpdStatMultiplier = 1f,
                SkillIds = Array.Empty<string>(),
                TeamSlot = 0,
                Row = ResolveDefaultRow(modelId),
                Column = 0,
            };
            character.EnsureSkillLevels(0);
            character.EnsureInscriptionSlots();
            return character;
        }

        private string[] RollInitialSkills(CharacterModelRecord model)
        {
            var result = new List<string>();
            var templateSkills = store.SplitIds(model.TemplateSkillIds);
            var maxSkillCount = GetRequiredConfigInt("MaxSkillSlot");
            for (var i = 0; i < templateSkills.Length && result.Count < maxSkillCount; i++)
            {
                var skillId = templateSkills[i];
                AddUnique(result, skillId);
            }

            return result.ToArray();
        }

        private string SelectMaterialModelId(CharacterInstance first, CharacterInstance second)
        {
            var firstLightDark = IsLightDark(first.Element);
            var secondLightDark = IsLightDark(second.Element);
            if (firstLightDark == secondLightDark)
            {
                return random.Next(2) == 0 ? first.ModelId : second.ModelId;
            }

            var lightDark = firstLightDark ? first : second;
            var core = firstLightDark ? second : first;
            return random.NextDouble() < 0.2 ? lightDark.ModelId : core.ModelId;
        }

        private string PickRandomCoreHeroModelId()
        {
            var candidates = new List<CharacterModelRecord>();
            foreach (var model in store.CharacterModels)
            {
                if (!model.IsMonster && model.Enabled && model.PlayerObtainable && !IsLightDark(model.Element))
                {
                    candidates.Add(model);
                }
            }

            if (candidates.Count == 0)
            {
                throw new InvalidOperationException("Missing player obtainable core hero model.");
            }

            return candidates[random.Next(candidates.Count)].Id;
        }

        private CharacterAptitudes ResolveTemplateMaxAptitudes(string modelId)
        {
            var model = GetCharacterModel(modelId);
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

        private CharacterStats ResolveTemplateBaseStats(string modelId)
        {
            var model = GetCharacterModel(modelId);
            if (!store.CharacterInitRangeById.TryGetValue(model.InitRangeId, out var range))
            {
                throw new InvalidOperationException("Missing character init range: " + model.InitRangeId);
            }

            return CharacterAttributeCalculator.CalculateBaseStatsFromInitRange(range);
        }

        private bool IsSameHeroName(CharacterInstance first, CharacterInstance second)
        {
            return first.ModelId == second.ModelId;
        }

        private string ResolveHeroNameKey(string modelId)
        {
            var model = GetCharacterModel(modelId);

            if (!store.LanguageTextById.TryGetValue(model.NameTextId, out var text) || string.IsNullOrWhiteSpace(text.ZhCN))
            {
                throw new InvalidOperationException("Missing character name text: " + model.NameTextId);
            }

            return text.ZhCN;
        }

        private static bool IsLightDark(string element)
        {
            return RuntimeGameRules.IsLightDarkElement(element);
        }

        private string ResolveDefaultRow(string modelId)
        {
            var model = GetCharacterModel(modelId);
            if (string.IsNullOrWhiteSpace(model.DefaultRow))
            {
                throw new InvalidOperationException("Missing character default row: " + modelId);
            }

            return model.DefaultRow;
        }

        private string ResolveElement(string modelId)
        {
            var model = GetCharacterModel(modelId);
            if (string.IsNullOrWhiteSpace(model.Element))
            {
                throw new InvalidOperationException("Missing character element: " + modelId);
            }

            return model.Element;
        }

        private string ResolveProfession(string modelId)
        {
            var model = GetCharacterModel(modelId);
            if (string.IsNullOrWhiteSpace(model.Profession))
            {
                throw new InvalidOperationException("Missing character profession: " + modelId);
            }

            return model.Profession;
        }

        private CharacterModelRecord GetCharacterModel(string modelId)
        {
            if (!store.CharacterModelById.TryGetValue(modelId, out var model))
            {
                throw new InvalidOperationException("Missing character model: " + modelId);
            }

            return model;
        }

        private int GetRequiredConfigInt(string id)
        {
            if (!store.TryGetConfigInt(id, out var value) || value <= 0)
            {
                throw new InvalidOperationException("Missing or invalid global config: " + id);
            }

            return value;
        }

        private void Shuffle<T>(List<T> items)
        {
            for (var i = items.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var temp = items[i];
                items[i] = items[j];
                items[j] = temp;
            }
        }

        private static CharacterInstance FindCharacter(PlayerRuntimeState state, string characterInstanceId)
        {
            return state.Characters.Find(character => character.InstanceId == characterInstanceId);
        }

        private static void AddUnique(List<string> target, string[] source)
        {
            if (source == null)
            {
                return;
            }

            foreach (var item in source)
            {
                if (!string.IsNullOrWhiteSpace(item) && !target.Contains(item))
                {
                    target.Add(item);
                }
            }
        }

        private static void AddUnique(List<string> target, string item)
        {
            if (!string.IsNullOrWhiteSpace(item) && !target.Contains(item))
            {
                target.Add(item);
            }
        }

        private static CharacterFusionResult Fail(string reason)
        {
            return new CharacterFusionResult { Success = false, Reason = reason };
        }
    }
}

