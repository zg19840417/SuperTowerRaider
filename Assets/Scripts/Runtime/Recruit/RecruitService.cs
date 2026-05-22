using System;
using System.Collections.Generic;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Recruit
{
    public sealed class RecruitService
    {
        private readonly GameDataStore store;
        private readonly CharacterInstanceFactory characterFactory;
        private readonly Random random;
        private readonly RecruitRateTable normalRates;
        private readonly RecruitRateTable pityRates;

        public int SingleDrawCost { get; private set; }
        public int TenDrawCost { get; private set; }
        public int WishTargetDraws { get; private set; }

        public RecruitService(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            characterFactory = new CharacterInstanceFactory(store, seed);
            random = seed == 0 ? new Random() : new Random(seed);
            SingleDrawCost = GetRequiredConfigInt("RecruitSingleDiamondCost");
            TenDrawCost = GetRequiredConfigInt("RecruitTenDiamondCost");
            WishTargetDraws = GetRequiredConfigInt("RecruitWishTargetDraws");
            normalRates = new RecruitRateTable(
                GetConfigInt("RecruitNormalRateRPermille"),
                GetConfigInt("RecruitNormalRateSRPermille"),
                GetConfigInt("RecruitNormalRateSSRPermille"),
                GetConfigInt("RecruitNormalRateURPermille"));
            pityRates = new RecruitRateTable(
                GetConfigInt("RecruitPityRateRPermille"),
                GetConfigInt("RecruitPityRateSRPermille"),
                GetConfigInt("RecruitPityRateSSRPermille"),
                GetConfigInt("RecruitPityRateURPermille"));
            ValidateRates(normalRates, "normal");
            ValidateRates(pityRates, "pity");
        }

        public RecruitResult DrawSingle(PlayerRuntimeState state)
        {
            return Draw(state, 1);
        }

        public RecruitResult DrawTen(PlayerRuntimeState state)
        {
            return Draw(state, 10);
        }

        public bool SetWishCharacter(PlayerRuntimeState state, string modelId)
        {
            if (state == null || !IsWishCandidate(modelId))
            {
                return false;
            }

            state.RecruitWishCharacterModelId = modelId;
            return true;
        }

        public RecruitResult ClaimWishReward(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return Fail("TXT_RECRUIT_ERROR_EMPTY_STATE");
            }

            if (state.RecruitWishProgress < WishTargetDraws)
            {
                return Fail("TXT_RECRUIT_ERROR_WISH_PROGRESS_NOT_ENOUGH");
            }

            if (string.IsNullOrWhiteSpace(state.RecruitWishCharacterModelId)
                || !store.CharacterModelById.TryGetValue(state.RecruitWishCharacterModelId, out var model)
                || !IsWishCandidate(model))
            {
                return Fail("TXT_RECRUIT_ERROR_WISH_NOT_SELECTED");
            }

            if (state.Characters.Count + 1 > GetMaxCharacterBag())
            {
                return new RecruitResult
                {
                    Success = false,
                    Reason = "TXT_RECRUIT_ERROR_CHARACTER_BAG_FULL",
                    CharacterBagFull = true,
                    WishProgress = state.RecruitWishProgress,
                };
            }

            var result = new RecruitResult
            {
                Success = true,
                DrawCount = 0,
            };
            state.RecruitWishProgress -= WishTargetDraws;
            GrantModel(state, model, result, true);
            result.WishProgress = state.RecruitWishProgress;
            return result;
        }

        public List<CharacterModelRecord> GetWishCandidates()
        {
            var result = new List<CharacterModelRecord>();
            foreach (var model in store.CharacterModels)
            {
                if (IsWishCandidate(model))
                {
                    result.Add(model);
                }
            }

            result.Sort(CompareCharacterModels);
            return result;
        }

        private RecruitResult Draw(PlayerRuntimeState state, int drawCount)
        {
            if (state == null)
            {
                return Fail("TXT_RECRUIT_ERROR_EMPTY_STATE");
            }

            var cost = drawCount >= 10 ? TenDrawCost : SingleDrawCost;
            if (state.Diamond < cost)
            {
                return Fail("TXT_RECRUIT_ERROR_DIAMOND_NOT_ENOUGH");
            }

            if (state.Characters.Count + drawCount > GetMaxCharacterBag())
            {
                return new RecruitResult
                {
                    Success = false,
                    Reason = "TXT_RECRUIT_ERROR_CHARACTER_BAG_FULL",
                    CharacterBagFull = true,
                    WishProgress = state.RecruitWishProgress,
                };
            }

            state.Diamond -= cost;
            var result = new RecruitResult
            {
                Success = true,
                DiamondCost = cost,
                DrawCount = drawCount,
            };

            for (var i = 0; i < drawCount; i++)
            {
                var quality = RollQuality(drawCount >= 10 && i == drawCount - 1 ? pityRates : normalRates);
                GrantModel(state, PickCharacterModel(quality), result, false);
            }

            if (drawCount >= 10)
            {
                ShuffleRewards(result.Rewards);
            }

            state.RecruitWishProgress = Math.Min(WishTargetDraws, state.RecruitWishProgress + drawCount);
            result.WishProgress = state.RecruitWishProgress;
            return result;
        }

        private void GrantModel(
            PlayerRuntimeState state,
            CharacterModelRecord model,
            RecruitResult result,
            bool isWishReward)
        {
            if (model == null)
            {
                return;
            }

            var reward = new RecruitReward
            {
                ModelId = model.Id,
                QualityId = model.QualityId,
                IsWishReward = isWishReward,
            };

            if (HasCharacterModel(state, model.Id))
            {
                var quality = ParseQuality(model.QualityId);
                if (FamilyPrestigeService.IsPrestigeQuality(quality))
                {
                    var familyId = FamilyPrestigeService.GetFamilyId(model.Id);
                    var prestige = FamilyPrestigeService.GetPrestigeGain(store, quality);
                    var diamond = FamilyPrestigeService.AddDuplicatePrestigeOrConvertToDiamond(state, familyId, prestige, out var addedPrestige);
                    reward.FamilyPrestige = addedPrestige;
                    reward.BonusDiamond = diamond;
                }

                result.Rewards.Add(reward);
                return;
            }

            if (state.Characters.Count >= GetMaxCharacterBag())
            {
                result.CharacterBagFull = true;
                result.Rewards.Add(reward);
                return;
            }

            var character = characterFactory.CreateFromModel(model.Id, 1);
            character.InstanceId = state.CreateCharacterInstanceId("char");
            TryAutoDeployRewardCharacter(state, character);
            state.Characters.Add(character);
            reward.Character = character;
            reward.IsNewCharacter = true;
            result.Rewards.Add(reward);
        }

        private CharacterQuality RollQuality(RecruitRateTable rates)
        {
            var roll = random.Next(1000);
            if (roll < rates.R)
            {
                return CharacterQuality.R;
            }

            if (roll < rates.R + rates.SR)
            {
                return CharacterQuality.SR;
            }

            return roll < rates.R + rates.SR + rates.SSR
                ? CharacterQuality.SSR
                : CharacterQuality.UR;
        }

        private CharacterModelRecord PickCharacterModel(CharacterQuality quality)
        {
            var candidates = new List<CharacterModelRecord>();
            foreach (var model in store.CharacterModels)
            {
                if (!model.Enabled || !model.PlayerObtainable || model.IsMonster || ParseQuality(model.QualityId) != quality)
                {
                    continue;
                }

                candidates.Add(model);
            }

            if (candidates.Count == 0)
            {
                throw new InvalidOperationException("Missing recruit pool quality: " + quality);
            }

            return candidates[random.Next(candidates.Count)];
        }

        private bool IsWishCandidate(string modelId)
        {
            return !string.IsNullOrWhiteSpace(modelId)
                && store.CharacterModelById.TryGetValue(modelId, out var model)
                && IsWishCandidate(model);
        }

        private static bool IsWishCandidate(CharacterModelRecord model)
        {
            return model != null
                && model.Enabled
                && model.PlayerObtainable
                && !model.IsMonster
                && model.QualityId == CharacterQuality.SSR.ToString()
                && RuntimeGameRules.IsCoreRewardElement(model.Element);
        }

        private void ShuffleRewards(List<RecruitReward> rewards)
        {
            if (rewards == null)
            {
                return;
            }

            for (var i = rewards.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var temp = rewards[i];
                rewards[i] = rewards[j];
                rewards[j] = temp;
            }
        }

        private static bool HasCharacterModel(PlayerRuntimeState state, string modelId)
        {
            foreach (var character in state.Characters)
            {
                if (character != null && character.ModelId == modelId)
                {
                    return true;
                }
            }

            return false;
        }

        private static void TryAutoDeployRewardCharacter(PlayerRuntimeState state, CharacterInstance character)
        {
            for (var slot = 1; slot <= 5; slot++)
            {
                if (state.Characters.Exists(item => item.TeamSlot == slot))
                {
                    continue;
                }

                character.TeamSlot = slot;
                AssignFirstOpenBattlePosition(state, character);
                return;
            }
        }

        private static void AssignFirstOpenBattlePosition(PlayerRuntimeState state, CharacterInstance character)
        {
            var positions = GetAutoDeployPositionPriority(character);

            foreach (var position in positions)
            {
                if (state.Characters.Exists(item => item.TeamSlot > 0 && item.Row == position.Item1 && item.Column == position.Item2))
                {
                    continue;
                }

                character.Row = position.Item1;
                character.Column = position.Item2;
                return;
            }
        }

        private static Tuple<string, int>[] GetAutoDeployPositionPriority(CharacterInstance character)
        {
            if (character != null && character.Profession == RuntimeGameRules.ProfessionDefense)
            {
                return new[]
                {
                    Tuple.Create(RuntimeGameRules.RowFront, 1),
                    Tuple.Create(RuntimeGameRules.RowFront, 2),
                    Tuple.Create(RuntimeGameRules.RowFront, 3),
                    Tuple.Create(RuntimeGameRules.RowBack, 1),
                    Tuple.Create(RuntimeGameRules.RowBack, 2),
                    Tuple.Create(RuntimeGameRules.RowBack, 3),
                };
            }

            return new[]
            {
                Tuple.Create(RuntimeGameRules.RowBack, 1),
                Tuple.Create(RuntimeGameRules.RowBack, 2),
                Tuple.Create(RuntimeGameRules.RowBack, 3),
                Tuple.Create(RuntimeGameRules.RowFront, 1),
                Tuple.Create(RuntimeGameRules.RowFront, 2),
                Tuple.Create(RuntimeGameRules.RowFront, 3),
            };
        }

        private int GetMaxCharacterBag()
        {
            return GetRequiredConfigInt("MaxCharacterBag");
        }

        private int GetRequiredConfigInt(string id)
        {
            if (!store.TryGetConfigInt(id, out var value) || value <= 0)
            {
                throw new InvalidOperationException("Missing or invalid global config: " + id);
            }

            return value;
        }

        private int GetConfigInt(string id)
        {
            if (!store.TryGetConfigInt(id, out var value) || value < 0)
            {
                throw new InvalidOperationException("Missing or invalid global config: " + id);
            }

            return value;
        }

        private static CharacterQuality ParseQuality(string value)
        {
            return Enum.TryParse(value, out CharacterQuality quality) ? quality : CharacterQuality.N;
        }

        private static int CompareCharacterModels(CharacterModelRecord left, CharacterModelRecord right)
        {
            var element = ElementRank(left.Element).CompareTo(ElementRank(right.Element));
            if (element != 0)
            {
                return element;
            }

            return string.CompareOrdinal(left.Id, right.Id);
        }

        private static int ElementRank(string element)
        {
            if (element == "Water") return 0;
            if (element == "Fire") return 1;
            if (element == "Wind") return 2;
            return 9;
        }

        private static RecruitResult Fail(string reason)
        {
            return new RecruitResult { Success = false, Reason = reason };
        }

        private static void ValidateRates(RecruitRateTable rates, string name)
        {
            if (rates.R + rates.SR + rates.SSR + rates.UR != 1000)
            {
                throw new InvalidOperationException("Recruit " + name + " rates must sum to 1000 permille.");
            }
        }

        private struct RecruitRateTable
        {
            public readonly int R;
            public readonly int SR;
            public readonly int SSR;
            public readonly int UR;

            public RecruitRateTable(int r, int sr, int ssr, int ur)
            {
                R = r;
                SR = sr;
                SSR = ssr;
                UR = ur;
            }
        }
    }
}
