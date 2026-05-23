using System;
using System.Collections.Generic;
using SuperTower.Runtime;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Tower;

namespace SuperTower.Runtime.Rewards
{
    public sealed class RewardSettlementService
    {
        private readonly GameDataStore store;
        private readonly Random random;
        private readonly CharacterInstanceFactory characterFactory;
        private readonly InventoryService inventory;
        private readonly AutoTowerService autoTowers;

        public RewardSettlementService(GameDataStore store, int seed = 0, AutoTowerService autoTowers = null)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            random = seed == 0 ? new Random() : new Random(seed);
            characterFactory = new CharacterInstanceFactory(store, seed);
            inventory = new InventoryService(store, seed == 0 ? 0 : seed + 17);
            this.autoTowers = autoTowers ?? new AutoTowerService(store);
        }

        public bool CanChallengeBoss(PlayerRuntimeState state)
        {
            var stage = GetStage(state);
            return !state.TowerNextStageReady
                && state.StageProgress >= GetBossProgressRequirement(stage);
        }

        public RewardResult SettleMonsterBattle(PlayerRuntimeState state, BattleResult battleResult)
        {
            ApplyPlayerSkillCooldowns(state, battleResult);
            if (battleResult.Status != BattleResultStatus.PlayerWin)
            {
                ResetStageRun(state);
                autoTowers.SaveMirrorProgress(state);
                return new RewardResult();
            }

            var stage = GetStage(state);
            var subStage = GetSubStage(state, state.StageProgress);
            var firstClearReward = MarkTowerSubStageRewardClaimed(state, subStage);
            SaveBattleCarryover(state, battleResult);
            var bossProgress = GetBossProgressRequirement(stage);
            if (state.TowerNextStageReady && bossProgress > 0)
            {
                state.StageProgress = state.StageProgress + 1 >= bossProgress ? 0 : state.StageProgress + 1;
            }
            else
            {
                state.StageProgress = Math.Min(Math.Max(1, bossProgress), state.StageProgress + 1);
            }
            var encounterType = battleResult.EncounterType == TowerStageRoute.EncounterElite
                ? TowerStageRoute.EncounterElite
                : TowerStageRoute.EncounterMonster;
            var result = GrantMonsterRewards(
                state,
                stage,
                subStage,
                encounterType,
                firstClearReward);
            autoTowers.SaveMirrorProgress(state);
            return result;
        }

        public RewardResult SettleBossBattle(PlayerRuntimeState state, BattleResult battleResult)
        {
            ApplyPlayerSkillCooldowns(state, battleResult);
            if (battleResult.Status != BattleResultStatus.PlayerWin || !CanChallengeBoss(state))
            {
                ResetStageRun(state);
                autoTowers.SaveMirrorProgress(state);
                return new RewardResult();
            }

            var stage = GetStage(state);
            var subStage = GetSubStage(state, state.StageProgress);
            var firstClearReward = MarkTowerSubStageRewardClaimed(state, subStage);
            var result = GrantBossRewards(state, stage, subStage, firstClearReward);
            autoTowers.MarkCurrentStageCleared(state);

            result.StageAdvanced = false;
            result.NextStageReady = state.CurrentStage < autoTowers.GetCurrentTower(state).MaxStage;

            state.BattleCarryovers.Clear();
            state.StageProgress = 0;
            state.TowerNextStageReady = state.CurrentStage < autoTowers.GetCurrentTower(state).MaxStage;
            autoTowers.SaveMirrorProgress(state);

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

        private static int GetBossProgressRequirement(TowerStageRecord stage)
        {
            var stageId = stage == null ? 1 : stage.StageId;
            return Math.Max(0, TowerStageRoute.GetSubStageCount(stageId) - 1);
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
            string encounterType,
            bool firstClearReward)
        {
            var tower = autoTowers.GetCurrentTower(state);
            var gold = RollAutoTowerGold(tower, stage.StageId);
            var result = new RewardResult
            {
                Gold = gold,
                Exp = 0,
            };

            state.Gold += gold;

            GrantAutoTowerMaterial(state, result, tower, stage.StageId);
            return result;
        }

        private RewardResult GrantBossRewards(PlayerRuntimeState state, TowerStageRecord stage, TowerSubStageRecord subStage, bool firstClearReward)
        {
            var tower = autoTowers.GetCurrentTower(state);
            var gold = RollAutoTowerGold(tower, stage.StageId);
            var result = new RewardResult
            {
                Gold = gold,
                Exp = 0,
            };

            state.Gold += gold;
            if (firstClearReward)
            {
                result.Diamond += 50;
                state.Diamond += 50;
            }

            GrantAutoTowerMaterial(state, result, tower, stage.StageId);
            if (tower.RewardMode == "Origin")
            {
                TryGrantReputationDrops(state, result, subStage.DropTableId, firstClearReward);
                TryGrantInscriptionDrop(state, result, tower, subStage.DropTableId, stage.StageId, firstClearReward);
            }
            else if (tower.RewardMode == "Trial")
            {
                TryGrantTrialInscriptionDrop(state, result, tower, stage.StageId, true);
            }

            if (firstClearReward)
            {
                TryGrantBossCharacter(state, result, stage.StageSetId, stage.StageId);
            }
            return result;
        }

        private int RollAutoTowerGold(AutoTowerDefinitionRecord tower, int stageId)
        {
            var baseGold = Math.Max(1, stageId + 9);
            return tower != null && tower.RewardMode == "Origin" ? baseGold * 2 : baseGold;
        }

        private void GrantAutoTowerMaterial(PlayerRuntimeState state, RewardResult result, AutoTowerDefinitionRecord tower, int stageId)
        {
            if (tower == null || result == null || state == null)
            {
                return;
            }

            if (tower.RewardMode == "Origin")
            {
                var item = PickElementMaterial(string.Empty);
                AddStackableItem(state, result, item, stageId + 4);
                return;
            }

            if (tower.RewardMode == "Element")
            {
                AddStackableItem(state, result, PickElementMaterial(tower.Element), (stageId + 4) * 2);
            }
        }

        private string PickElementMaterial(string element)
        {
            var candidates = new List<StackableItemDefinitionRecord>();
            foreach (var item in store.StackableItemDefinitions)
            {
                if (item == null || item.ItemType != "Currency")
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(element) || item.Element == element)
                {
                    candidates.Add(item);
                }
            }

            if (candidates.Count == 0)
            {
                return string.Empty;
            }

            return candidates[random.Next(candidates.Count)].Id;
        }

        private static void AddStackableItem(PlayerRuntimeState state, RewardResult result, string itemId, int count)
        {
            if (string.IsNullOrWhiteSpace(itemId) || count <= 0)
            {
                return;
            }

            state.StackableItems = state.StackableItems ?? new List<StackableItemState>();
            foreach (var item in state.StackableItems)
            {
                if (item != null && item.ItemId == itemId)
                {
                    item.Count += count;
                    result.StackableItems.Add(new StackableItemReward { ItemId = itemId, Count = count });
                    return;
                }
            }

            state.StackableItems.Add(new StackableItemState { ItemId = itemId, Count = count });
            result.StackableItems.Add(new StackableItemReward { ItemId = itemId, Count = count });
        }

        private void TryGrantTrialInscriptionDrop(PlayerRuntimeState state, RewardResult result, AutoTowerDefinitionRecord tower, int stageId, bool boss)
        {
            if (state == null || result == null || tower == null)
            {
                return;
            }

            if (!boss && random.Next(1000) >= 120)
            {
                return;
            }

            var qualityId = PickTrialInscriptionQuality(stageId);
            var candidates = new List<InscriptionBookRecord>();
            foreach (var book in store.InscriptionBooks)
            {
                if (book == null || !book.Enabled || book.QualityId != qualityId)
                {
                    continue;
                }

                candidates.Add(book);
            }

            if (candidates.Count == 0)
            {
                return;
            }

            var template = candidates[random.Next(candidates.Count)];
            var inscription = inventory.CreateInscriptionInstance(state, template);
            state.Inscriptions.Add(inscription);
            result.Inscriptions.Add(new InscriptionReward { Inscription = inscription });
        }

        private string PickTrialInscriptionQuality(int stageId)
        {
            if (stageId >= 45)
            {
                return "ORANGE";
            }

            if (stageId >= 20)
            {
                return random.Next(100) < 35 ? "ORANGE" : "PURPLE";
            }

            return random.Next(100) < 25 ? "PURPLE" : "BLUE";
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

        private void TryGrantReputationDrops(PlayerRuntimeState state, RewardResult result, string dropTableId, bool firstClearReward)
        {
            if (!firstClearReward || state == null || result == null || string.IsNullOrWhiteSpace(dropTableId)
                || !store.DropTablesByTableId.TryGetValue(dropTableId, out var entries))
            {
                return;
            }

            foreach (var entry in entries)
            {
                if (entry == null || entry.DropType != "ReputationItem" || entry.Weight <= 0)
                {
                    continue;
                }

                if (random.Next(1000) >= Math.Min(1000, entry.Weight))
                {
                    continue;
                }

                var count = RollCount(entry.MinCount, entry.MaxCount);
                result.PermanentReputation += count;
                state.LegionReputation += count;
            }
        }

        public void GrantDropTable(PlayerRuntimeState state, RewardResult result, string dropTableId)
        {
            GrantDropTable(state, result, dropTableId, true);
        }

        public void GrantDropTable(PlayerRuntimeState state, RewardResult result, string dropTableId, bool firstClearReward)
        {
            TryGrantCurrencyDrops(state, result, dropTableId);
            TryGrantReputationDrops(state, result, dropTableId, firstClearReward);
            TryGrantInscriptionDrop(state, result, null, dropTableId, 1, true);
        }

        private void TryGrantInscriptionDrop(PlayerRuntimeState state, RewardResult result, AutoTowerDefinitionRecord tower, string dropTableId, int stageId, bool firstClearReward)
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

            if (candidates.Count == 0 || totalWeight <= 0 || !RollInscriptionDrop(stageId, tower, firstClearReward))
            {
                return;
            }

            if (firstClearReward && GrantFixedInscriptionDrops(state, result, candidates))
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
            var template = ResolveInscriptionDrop(selectedDrop, qualityId);
            if (template == null || !template.Enabled)
            {
                return;
            }

            var count = RollCount(selectedDrop.MinCount, selectedDrop.MaxCount);
            for (var i = 0; i < Math.Max(1, count); i++)
            {
                var inscription = inventory.CreateInscriptionInstance(state, template);
                state.Inscriptions.Add(inscription);
                result.Inscriptions.Add(new InscriptionReward { Inscription = inscription });
            }
        }

        private bool GrantFixedInscriptionDrops(PlayerRuntimeState state, RewardResult result, List<DropTableRecord> candidates)
        {
            var granted = false;
            foreach (var entry in candidates)
            {
                if (entry == null
                    || string.IsNullOrWhiteSpace(entry.RefId)
                    || entry.RefId == "InscriptionBook"
                    || !store.InscriptionBookById.TryGetValue(entry.RefId, out var template)
                    || template == null
                    || !template.Enabled)
                {
                    continue;
                }

                var count = RollCount(entry.MinCount, entry.MaxCount);
                for (var i = 0; i < Math.Max(1, count); i++)
                {
                    var inscription = inventory.CreateInscriptionInstance(state, template);
                    state.Inscriptions.Add(inscription);
                    result.Inscriptions.Add(new InscriptionReward { Inscription = inscription });
                    granted = true;
                }
            }

            return granted;
        }

        private InscriptionBookRecord ResolveInscriptionDrop(DropTableRecord selectedDrop, string qualityId)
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

        private void TryGrantBossCharacter(PlayerRuntimeState state, RewardResult result, string stageSetId, int stageId)
        {
            var selected = PickBossRewardCharacterModel(stageSetId, stageId);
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

        private CharacterModelRecord PickBossRewardCharacterModel(string stageSetId, int stageId)
        {
            var key = GameDataStore.BuildTowerStageKey(stageSetId, stageId);
            if (!store.TowerBossCharacterRewardBySetAndStageId.TryGetValue(key, out var reward)
                || reward == null
                || string.IsNullOrWhiteSpace(reward.CharacterModelId))
            {
                return null;
            }

            if (store.CharacterModelById.TryGetValue(reward.CharacterModelId, out var model) && model.Enabled && model.PlayerObtainable)
            {
                return model;
            }

            throw new InvalidOperationException("Missing player obtainable boss character reward model: " + reward.CharacterModelId);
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
            if (TryAssignTutorialRewardPosition(state, character))
            {
                return;
            }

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

        private static bool TryAssignTutorialRewardPosition(PlayerRuntimeState state, CharacterInstance character)
        {
            if (state == null || character == null)
            {
                return false;
            }

            if (character.ModelId == "char_sw_fire_warbear")
            {
                character.Row = RuntimeGameRules.RowBack;
                character.Column = 3;
                return true;
            }

            if (character.ModelId == "char_sw_water_warbear")
            {
                character.Row = RuntimeGameRules.RowBack;
                character.Column = 3;
                return true;
            }

            return false;
        }

        private static Tuple<string, int>[] GetAutoDeployPositionPriority(CharacterInstance character)
        {
            if (character != null && character.ModelId == "char_sw_water_warbear")
            {
                return new[]
                {
                    Tuple.Create(RuntimeGameRules.RowBack, 3),
                    Tuple.Create(RuntimeGameRules.RowFront, 1),
                    Tuple.Create(RuntimeGameRules.RowFront, 2),
                    Tuple.Create(RuntimeGameRules.RowFront, 3),
                    Tuple.Create(RuntimeGameRules.RowBack, 1),
                    Tuple.Create(RuntimeGameRules.RowBack, 2),
                };
            }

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

        private int RollTowerGold(int stageId, bool firstClearReward)
        {
            var repeatGold = Math.Max(1, stageId) + 9;
            return firstClearReward
                ? Math.Max(repeatGold, (int)Math.Round(repeatGold * GetTowerFirstRepeatRewardRatio(stageId, null)))
                : Math.Max(1, (int)Math.Round(repeatGold * RollRewardVariance()));
        }

        private float RollRewardVariance()
        {
            return 0.8f + (float)random.NextDouble() * 0.4f;
        }

        private float GetTowerFirstRepeatRewardRatio(int stageId, AutoTowerDefinitionRecord tower)
        {
            var maxStage = Math.Max(1, tower == null || tower.MaxStage <= 0 ? GetMaxStage() : tower.MaxStage);
            var progress = maxStage <= 1 ? 0f : (Math.Max(1, Math.Min(maxStage, stageId)) - 1f) / (maxStage - 1f);
            return 10f + progress * 90f;
        }

        private bool RollInscriptionDrop(int stageId, AutoTowerDefinitionRecord tower, bool firstClearReward)
        {
            if (firstClearReward)
            {
                return true;
            }

            const int precision = 1000000;
            var threshold = precision / GetTowerFirstRepeatRewardRatio(stageId, tower);
            return threshold > 0f && random.Next(precision) < threshold;
        }

        private static bool MarkTowerSubStageRewardClaimed(PlayerRuntimeState state, TowerSubStageRecord subStage)
        {
            if (state == null || subStage == null)
            {
                return true;
            }

            if (state.TowerSubStageRewards == null)
            {
                state.TowerSubStageRewards = new List<TowerSubStageRewardState>();
            }

            var towerId = string.IsNullOrWhiteSpace(state.CurrentAutoTowerId) ? AutoTowerService.DefaultTowerId : state.CurrentAutoTowerId;

            foreach (var reward in state.TowerSubStageRewards)
            {
                var rewardTowerId = string.IsNullOrWhiteSpace(reward.TowerId) ? AutoTowerService.DefaultTowerId : reward.TowerId;
                if (reward != null && rewardTowerId == towerId && reward.StageId == subStage.StageId && reward.SubStageIndex == subStage.SubStageIndex)
                {
                    return false;
                }
            }

            state.TowerSubStageRewards.Add(new TowerSubStageRewardState
            {
                TowerId = towerId,
                StageId = subStage.StageId,
                SubStageIndex = subStage.SubStageIndex,
            });
            return true;
        }

        private int RollCount(int minCount, int maxCount)
        {
            var min = Math.Max(0, minCount);
            var max = Math.Max(min, maxCount);
            return max <= min ? min : random.Next(min, max + 1);
        }

        private TowerStageRecord GetStage(PlayerRuntimeState state)
        {
            var stageSetId = GameDataStore.ResolveStageSetId(autoTowers.GetCurrentTower(state));
            var stageId = state == null ? 1 : state.CurrentStage;
            var key = GameDataStore.BuildTowerStageKey(stageSetId, stageId);
            if (!store.TowerStageBySetAndId.TryGetValue(key, out var stage))
            {
                throw new InvalidOperationException("Missing tower stage config: " + key);
            }

            return stage;
        }

        private TowerSubStageRecord GetSubStage(PlayerRuntimeState state, int completedSubStages)
        {
            var stageSetId = GameDataStore.ResolveStageSetId(autoTowers.GetCurrentTower(state));
            var stageId = state == null ? 1 : state.CurrentStage;
            var key = GameDataStore.BuildTowerSubStageKey(stageSetId, stageId, completedSubStages + 1);
            if (!store.TowerSubStageBySetAndKey.TryGetValue(key, out var subStage))
            {
                throw new InvalidOperationException("Missing tower sub-stage config: " + key);
            }

            return subStage;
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


