using System;
using System.Collections.Generic;
using SuperTower.Runtime;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Tower;

namespace SuperTower.Runtime.Rewards
{
    public sealed class RewardSettlementService
    {
        private readonly GameDataStore store;
        private readonly Random random;
        private readonly CharacterInstanceFactory characterFactory;

        public RewardSettlementService(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            random = seed == 0 ? new Random() : new Random(seed);
            characterFactory = new CharacterInstanceFactory(store, seed);
        }

        public bool CanChallengeBoss(PlayerRuntimeState state)
        {
            var stage = GetStage(state.CurrentStage);
            return state.StageProgress >= Math.Max(0, stage.ProgressRequired - 1);
        }

        public RewardResult SettleMonsterBattle(PlayerRuntimeState state, BattleResult battleResult)
        {
            ApplyPlayerSkillCooldowns(state, battleResult);
            if (battleResult.Status != BattleResultStatus.PlayerWin)
            {
                ResetStageRun(state);
                return new RewardResult();
            }

            var stage = GetStage(state.CurrentStage);
            var subStage = GetSubStage(state.CurrentStage, state.StageProgress);
            SaveBattleCarryover(state, battleResult);
            state.StageProgress = Math.Min(Math.Max(1, stage.ProgressRequired - 1), state.StageProgress + 1);
            var encounterType = battleResult.EncounterType == TowerStageRoute.EncounterElite
                ? TowerStageRoute.EncounterElite
                : TowerStageRoute.EncounterMonster;
            return GrantMonsterRewards(
                state,
                stage,
                subStage,
                encounterType);
        }

        public RewardResult SettleBossBattle(PlayerRuntimeState state, BattleResult battleResult)
        {
            ApplyPlayerSkillCooldowns(state, battleResult);
            if (battleResult.Status != BattleResultStatus.PlayerWin || !CanChallengeBoss(state))
            {
                ResetStageRun(state);
                return new RewardResult();
            }

            var stage = GetStage(state.CurrentStage);
            var result = GrantBossRewards(state, stage, GetSubStage(state.CurrentStage, state.StageProgress));

            result.AccountLevelRewardItems = 1;
            result.AccountLevelUp = true;
            result.StageAdvanced = state.CurrentStage < GetMaxStage();

            state.AccountLevel++;
            state.BattleCarryovers.Clear();

            if (state.CurrentStage < GetMaxStage())
            {
                state.CurrentStage++;
                state.StageProgress = 0;
            }

            return result;
        }

        private static void ResetStageRun(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return;
            }

            state.StageProgress = 0;
            state.BattleCarryovers.Clear();
        }

        private static void SaveBattleCarryover(PlayerRuntimeState state, BattleResult battleResult)
        {
            state.BattleCarryovers.Clear();
            if (battleResult == null || battleResult.FinalUnits == null)
            {
                return;
            }

            foreach (var unit in battleResult.FinalUnits)
            {
                if (unit == null || unit.Side != BattleSide.Player)
                {
                    continue;
                }

                var characterId = StripPlayerUnitPrefix(unit.UnitId);
                if (string.IsNullOrWhiteSpace(characterId))
                {
                    continue;
                }

                state.BattleCarryovers.Add(new CharacterBattleCarryoverState
                {
                    CharacterInstanceId = characterId,
                    CurrentHp = unit.CurrentHp,
                    Buffs = unit.Buffs ?? new List<BattleBuffState>(),
                });
            }
        }

        private static void ApplyPlayerSkillCooldowns(PlayerRuntimeState state, BattleResult battleResult)
        {
            if (state == null || battleResult == null || battleResult.FinalSkillCooldowns == null)
            {
                return;
            }

            var cooldownsByCharacterId = new Dictionary<string, List<SkillCooldownState>>(StringComparer.Ordinal);
            foreach (var cooldown in battleResult.FinalSkillCooldowns)
            {
                if (cooldown == null || string.IsNullOrWhiteSpace(cooldown.SkillId) || cooldown.RemainingRounds <= 0)
                {
                    continue;
                }

                var characterId = StripPlayerUnitPrefix(cooldown.UnitId);
                if (string.IsNullOrWhiteSpace(characterId))
                {
                    continue;
                }

                if (!cooldownsByCharacterId.TryGetValue(characterId, out var list))
                {
                    list = new List<SkillCooldownState>();
                    cooldownsByCharacterId[characterId] = list;
                }

                list.Add(new SkillCooldownState
                {
                    SkillId = cooldown.SkillId,
                    RemainingRounds = cooldown.RemainingRounds,
                });
            }

            var participants = new HashSet<string>(StringComparer.Ordinal);
            if (battleResult.InitialUnits != null)
            {
                foreach (var unit in battleResult.InitialUnits)
                {
                    if (unit.Side == BattleSide.Player)
                    {
                        var characterId = StripPlayerUnitPrefix(unit.UnitId);
                        if (!string.IsNullOrWhiteSpace(characterId))
                        {
                            participants.Add(characterId);
                        }
                    }
                }
            }

            if (battleResult.FinalUnits != null)
            {
                foreach (var unit in battleResult.FinalUnits)
                {
                    if (unit.Side == BattleSide.Player)
                    {
                        var characterId = StripPlayerUnitPrefix(unit.UnitId);
                        if (!string.IsNullOrWhiteSpace(characterId))
                        {
                            participants.Add(characterId);
                        }
                    }
                }
            }

            foreach (var character in state.Characters)
            {
                if (character == null || string.IsNullOrWhiteSpace(character.InstanceId))
                {
                    continue;
                }

                if (!participants.Contains(character.InstanceId))
                {
                    continue;
                }

                character.SkillCooldowns = cooldownsByCharacterId.TryGetValue(character.InstanceId, out var cooldowns)
                    ? cooldowns
                    : new List<SkillCooldownState>();
            }
        }

        private static string StripPlayerUnitPrefix(string unitId)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                return string.Empty;
            }

            const string prefix = "player:";
            return unitId.StartsWith(prefix, StringComparison.Ordinal)
                ? unitId.Substring(prefix.Length)
                : unitId;
        }

        private RewardResult GrantMonsterRewards(
            PlayerRuntimeState state,
            TowerStageRecord stage,
            TowerSubStageRecord subStage,
            string encounterType)
        {
            var gold = RollMonsterGold(stage.StageId);
            var result = new RewardResult
            {
                Gold = gold,
                Exp = 0,
            };

            state.Gold += gold;

            TryGrantCurrencyDrops(state, result, subStage == null ? stage.MonsterDropTableId : subStage.DropTableId);
            TryGrantInscriptionBookDrop(state, result, subStage == null ? stage.MonsterDropTableId : subStage.DropTableId, stage.StageId);
            return result;
        }

        private RewardResult GrantBossRewards(PlayerRuntimeState state, TowerStageRecord stage, TowerSubStageRecord subStage)
        {
            var result = new RewardResult
            {
                Gold = 0,
                Exp = 0,
            };

            TryGrantCurrencyDrops(state, result, subStage == null ? stage.BossDropTableId : subStage.DropTableId);
            TryGrantInscriptionBookDrop(state, result, subStage == null ? stage.BossDropTableId : subStage.DropTableId, stage.StageId);
            TryGrantBossCharacter(state, result, stage.StageId);
            return result;
        }

        private void TryGrantCurrencyDrops(PlayerRuntimeState state, RewardResult result, string dropTableId)
        {
            if (state == null || result == null || string.IsNullOrWhiteSpace(dropTableId)
                || !store.DropTablesByTableId.TryGetValue(dropTableId, out var entries))
            {
                return;
            }

            foreach (var entry in entries)
            {
                if (entry == null || entry.DropType != "Currency" || entry.Weight <= 0)
                {
                    continue;
                }

                if (random.Next(1000) >= Math.Min(1000, entry.Weight))
                {
                    continue;
                }

                var count = RollCount(entry.MinCount, entry.MaxCount);
                if (entry.RefId == "Diamond")
                {
                    result.Diamond += count;
                    state.Diamond += count;
                }
                else if (entry.RefId == "Gold")
                {
                    result.Gold += count;
                    state.Gold += count;
                }
            }
        }

        public void GrantDropTable(PlayerRuntimeState state, RewardResult result, string dropTableId)
        {
            TryGrantCurrencyDrops(state, result, dropTableId);
            TryGrantInscriptionBookDrop(state, result, dropTableId, 1);
        }

        private void TryGrantInscriptionBookDrop(PlayerRuntimeState state, RewardResult result, string dropTableId, int stageId)
        {
            if (state == null || result == null || string.IsNullOrWhiteSpace(dropTableId)
                || !store.DropTablesByTableId.TryGetValue(dropTableId, out var entries))
            {
                return;
            }

            var candidates = new List<DropTableRecord>();
            var totalWeight = 0;
            foreach (var entry in entries)
            {
                if (entry == null || entry.DropType != "InscriptionBook" || entry.Weight <= 0)
                {
                    continue;
                }

                candidates.Add(entry);
                totalWeight += entry.Weight;
            }

            if (candidates.Count == 0 || totalWeight <= 0 || random.Next(1000) >= Math.Min(1000, totalWeight))
            {
                return;
            }

            var roll = random.Next(1, totalWeight + 1);
            var cursor = 0;
            DropTableRecord selectedDrop = null;
            foreach (var entry in candidates)
            {
                cursor += entry.Weight;
                if (roll <= cursor)
                {
                    selectedDrop = entry;
                    break;
                }
            }

            selectedDrop = selectedDrop ?? candidates[candidates.Count - 1];
            var qualityId = string.IsNullOrWhiteSpace(selectedDrop.QualityId) ? RuntimeGameRules.InscriptionBookDefaultQualityId : selectedDrop.QualityId;
            var bookRecord = ResolveInscriptionBookDrop(selectedDrop, qualityId);
            if (bookRecord == null || !bookRecord.Enabled)
            {
                return;
            }

            var count = RollCount(selectedDrop.MinCount, selectedDrop.MaxCount);
            AddInscriptionBookStack(state, bookRecord.Id, count);
            result.InscriptionBooks.Add(new InscriptionBookReward
            {
                InscriptionBookId = bookRecord.Id,
                Count = count,
            });
        }

        private InscriptionBookRecord ResolveInscriptionBookDrop(DropTableRecord selectedDrop, string qualityId)
        {
            if (selectedDrop != null
                && !string.IsNullOrWhiteSpace(selectedDrop.RefId)
                && selectedDrop.RefId != "InscriptionBook")
            {
                return store.InscriptionBookById.TryGetValue(selectedDrop.RefId, out var fixedBook) ? fixedBook : null;
            }

            if (!store.InscriptionBooksByQualityId.TryGetValue(qualityId, out var books) || books.Count == 0)
            {
                return null;
            }

            return books[random.Next(books.Count)];
        }

        private static void AddInscriptionBookStack(PlayerRuntimeState state, string bookId, int count)
        {
            var stack = state.InscriptionBookBag.Find(item => item != null && item.InscriptionBookId == bookId);
            if (stack == null)
            {
                state.InscriptionBookBag.Add(new InscriptionBookStack
                {
                    InscriptionBookId = bookId,
                    Count = Math.Max(1, count),
                });
                return;
            }

            stack.Count += Math.Max(1, count);
        }

        private void TryGrantBossCharacter(PlayerRuntimeState state, RewardResult result, int stageId)
        {
            var selected = PickBossRewardCharacterModel(stageId);
            if (selected == null)
            {
                return;
            }

            if (HasCharacterModel(state, selected.Id))
            {
                var quality = ResolveModelQuality(selected.Id);
                if (FamilyPrestigeService.IsPrestigeQuality(quality))
                {
                    var familyId = FamilyPrestigeService.GetFamilyId(selected.Id);
                    var prestige = FamilyPrestigeService.GetPrestigeGain(store, quality);
                    var diamond = FamilyPrestigeService.AddDuplicatePrestigeOrConvertToDiamond(state, familyId, prestige, out var addedPrestige);
                    result.Diamond += diamond;
                    if (addedPrestige > 0)
                    {
                        result.FamilyPrestiges.Add(new FamilyPrestigeReward { FamilyId = familyId, Amount = addedPrestige });
                    }
                }

                return;
            }

            if (state.Characters.Count >= GetMaxCharacterBag())
            {
                result.CharacterBagFull = true;
                return;
            }

            var character = characterFactory.CreateFromModel(selected.Id, 1);
            character.InstanceId = state.CreateCharacterInstanceId("char");
            TryAutoDeployRewardCharacter(state, character);
            state.Characters.Add(character);
            result.Characters.Add(character);
        }

        private static bool HasCharacterModel(PlayerRuntimeState state, string modelId)
        {
            if (state == null || state.Characters == null)
            {
                return false;
            }

            foreach (var character in state.Characters)
            {
                if (character != null && character.ModelId == modelId)
                {
                    return true;
                }
            }

            return false;
        }

        private CharacterQuality ResolveModelQuality(string modelId)
        {
            if (store.CharacterModelById.TryGetValue(modelId, out var model)
                && Enum.TryParse(model.QualityId, out CharacterQuality quality))
            {
                return quality;
            }

            return CharacterQuality.N;
        }

        private CharacterModelRecord PickBossRewardCharacterModel(int stageId)
        {
            if (!store.TowerBossCharacterRewardByStageId.TryGetValue(stageId, out var reward)
                || reward == null
                || string.IsNullOrWhiteSpace(reward.CharacterModelId))
            {
                return null;
            }

            if (store.CharacterModelById.TryGetValue(reward.CharacterModelId, out var model) && model.Enabled)
            {
                return model;
            }

            throw new InvalidOperationException("Missing boss character reward model: " + reward.CharacterModelId);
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

            throw new InvalidOperationException("No available formation position for rewarded character: " + character.InstanceId);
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

        private int RollMonsterGold(int stageId)
        {
            return Math.Max(1, stageId) * 10;
        }

        private int RollCount(int minCount, int maxCount)
        {
            var min = Math.Max(0, minCount);
            var max = Math.Max(min, maxCount);
            return max <= min ? min : random.Next(min, max + 1);
        }

        private TowerStageRecord GetStage(int stageId)
        {
            if (!store.TowerStageById.TryGetValue(stageId, out var stage))
            {
                throw new InvalidOperationException("Missing tower stage config: " + stageId);
            }

            return stage;
        }

        private TowerSubStageRecord GetSubStage(int stageId, int completedSubStages)
        {
            var key = stageId + ":" + (completedSubStages + 1);
            return store.TowerSubStageByKey.TryGetValue(key, out var subStage) ? subStage : null;
        }

        private int GetMaxStage()
        {
            return GetRequiredConfigInt("TowerMaxStage");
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
    }
}


