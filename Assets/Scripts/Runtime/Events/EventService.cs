using System;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Tower;

namespace SuperTower.Runtime.Events
{
    public sealed class EventService
    {
        public const int EventListSize = 6;
        public const int RefreshIntervalSeconds = 4 * 60 * 60;
        public const int StorageMaxSeconds = 8 * 60 * 60;
        public const int MaxGarrisonCount = 3;
        public const int MinExplorationLevel = 1;
        public const int MaxExplorationLevel = 60;
        public const int EventLevelVariance = 2;

        private static readonly string[] Difficulties = { "N", "R", "SR", "SSR" };
        private static readonly string[] ThemeIds = { "SNAKE_CAVE", "BANDIT_CAMP", "MIST_FOREST", "RUIN_FIRE" };

        private readonly GameDataStore store;
        private readonly CharacterInstanceFactory characterFactory;
        private readonly CharacterAttributeCalculator attributeCalculator;
        private readonly BattleSimulator battleSimulator;
        private readonly InventoryService inventory;
        private readonly Random random;

        public EventService(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            characterFactory = new CharacterInstanceFactory(store, seed == 0 ? 0 : seed + 101);
            attributeCalculator = new CharacterAttributeCalculator(store);
            battleSimulator = new BattleSimulator(store);
            inventory = new InventoryService(store, seed == 0 ? 0 : seed + 103);
            random = seed == 0 ? new Random() : new Random(seed + 107);
        }

        public List<EventInstance> GetEvents(PlayerRuntimeState state, long nowUnixSeconds)
        {
            EnsureEventList(state, nowUnixSeconds);
            var result = new List<EventInstance>();
            foreach (var item in state.EventList.Events)
            {
                if (item != null)
                {
                    result.Add(ToInstance(item));
                }
            }

            return result;
        }

        public void EnsureEventList(PlayerRuntimeState state, long nowUnixSeconds)
        {
            if (state == null)
            {
                return;
            }

            state.EventList = state.EventList ?? new EventListState();
            NormalizeExplorationProgress(state);
            state.EventList.Events = state.EventList.Events ?? new List<EventInstanceState>();
            if (state.EventList.Events.Count > 0 && state.EventList.ExplorationLevelAtRefresh > 0 && nowUnixSeconds < state.EventList.NextRefreshUnixSeconds)
            {
                return;
            }

            state.EventList.RefreshIndex++;
            state.EventList.ExplorationLevelAtRefresh = state.ExplorationLevel;
            state.EventList.NextRefreshUnixSeconds = nowUnixSeconds + RefreshIntervalSeconds;
            state.EventList.Events.Clear();
            for (var i = 0; i < EventListSize; i++)
            {
                state.EventList.Events.Add(CreateEventState(state, state.EventList.RefreshIndex, i));
            }
        }

        public EventInstance GetEvent(PlayerRuntimeState state, string eventId, long nowUnixSeconds)
        {
            EnsureEventList(state, nowUnixSeconds);
            var found = FindEventState(state, eventId);
            return found == null ? null : ToInstance(found);
        }

        public EventRunResult CreateRunPlan(PlayerRuntimeState state, string eventId, List<string> teamCharacterIds, long nowUnixSeconds)
        {
            EnsureEventList(state, nowUnixSeconds);
            var eventState = FindEventState(state, eventId);
            if (eventState == null)
            {
                return FailRun(eventId, "TXT_EVENT_ERROR_NOT_FOUND");
            }

            var evt = ToInstance(eventState);
            if (!TryResolveTeam(state, teamCharacterIds, evt.RequiredMembers, out var team, out var reason))
            {
                return FailRun(eventId, reason);
            }

            var result = new EventRunResult
            {
                Success = true,
                EventId = eventId,
                Event = evt,
                TeamCharacterIds = new List<string>(teamCharacterIds ?? new List<string>()),
            };

            var carryoverHp = new Dictionary<string, int>(StringComparer.Ordinal);
            var carryoverBuffs = new Dictionary<string, List<BattleBuffState>>(StringComparer.Ordinal);
            for (var subStage = 1; subStage <= 4; subStage++)
            {
                var setup = CreateBattleSetup(evt, subStage, team, carryoverHp, carryoverBuffs);
                var battle = battleSimulator.Simulate(setup.Players, setup.Enemies, setup.Options);
                battle.EncounterType = setup.EncounterType;
                if (setup.EncounterType != TowerStageRoute.EncounterBoss)
                {
                    ApplyPostBattleRecovery(battle);
                }

                result.Records.Add(new TowerStageRunRecord
                {
                    Setup = setup,
                    Battle = battle,
                    SubStageIndex = subStage,
                    Boss = setup.EncounterType == TowerStageRoute.EncounterBoss,
                });

                if (battle.Status != BattleResultStatus.PlayerWin)
                {
                    break;
                }

                SaveCarryover(battle, carryoverHp, carryoverBuffs);
            }

            return result;
        }

        public RewardResult SettleVictory(PlayerRuntimeState state, EventRunResult result, long nowUnixSeconds)
        {
            if (state == null || result == null || !result.Success || result.Event == null || !IsRunWin(result))
            {
                return new RewardResult();
            }

            var rewards = GrantVictoryRewards(state, result.Event);
            GrantExplorationExperience(state, result);
            result.Rewards = rewards;
            RemoveEvent(state, result.EventId);
            return rewards;
        }

        public EventGarrisonResult CreateGarrison(PlayerRuntimeState state, EventRunResult result, string replaceGarrisonId, long nowUnixSeconds)
        {
            if (state == null || result == null || result.Event == null || !IsRunWin(result))
            {
                return new EventGarrisonResult { Success = false, Reason = "TXT_EVENT_ERROR_NOT_WON" };
            }

            state.EventGarrisons = state.EventGarrisons ?? new List<EventGarrisonState>();
            EventClaimResult replacedClaim = null;
            if (state.EventGarrisons.Count >= MaxGarrisonCount)
            {
                if (string.IsNullOrWhiteSpace(replaceGarrisonId))
                {
                    return new EventGarrisonResult { Success = false, Reason = "TXT_EVENT_ERROR_GARRISON_FULL" };
                }

                replacedClaim = RecallGarrison(state, replaceGarrisonId, nowUnixSeconds);
                if (replacedClaim == null || !replacedClaim.Success)
                {
                    return new EventGarrisonResult { Success = false, Reason = replacedClaim == null ? "TXT_EVENT_ERROR_REPLACE_NOT_FOUND" : replacedClaim.Reason };
                }
            }

            var conflict = FindOccupiedCharacter(state, result.TeamCharacterIds);
            if (!string.IsNullOrWhiteSpace(conflict))
            {
                return new EventGarrisonResult { Success = false, Reason = "TXT_EVENT_ERROR_CHARACTER_OCCUPIED" };
            }

            var garrison = new EventGarrisonState
            {
                GarrisonId = "event_garrison_" + nowUnixSeconds + "_" + Math.Max(0, state.EventGarrisons.Count + 1),
                EventId = result.Event.EventId,
                EventName = result.Event.NameTextId,
                Difficulty = result.Event.Difficulty,
                Level = result.Event.Level,
                RequiredMembers = result.Event.RequiredMembers,
                GoldPerMinute = result.Event.GoldPerMinute,
                RewardQualityId = result.Event.RewardQualityId,
                LastCollectUnixSeconds = nowUnixSeconds,
                StoredSeconds = 0,
                PendingGold = 0,
                GoldCarry = 0f,
                CharacterInstanceIds = new List<string>(result.TeamCharacterIds),
            };
            state.EventGarrisons.Add(garrison);

            return new EventGarrisonResult
            {
                Success = true,
                Garrison = garrison,
                ReplacedClaim = replacedClaim,
            };
        }

        public EventClaimResult ClaimGarrison(PlayerRuntimeState state, string garrisonId, long nowUnixSeconds)
        {
            var garrison = FindGarrison(state, garrisonId);
            if (garrison == null)
            {
                return new EventClaimResult { Success = false, Reason = "TXT_EVENT_ERROR_GARRISON_NOT_FOUND" };
            }

            AccrueGarrison(garrison, nowUnixSeconds);
            var gold = Math.Max(0, garrison.PendingGold);
            var equipment = GrantStoredEquipment(state, garrison);
            state.Gold += gold;
            garrison.PendingGold = 0;
            garrison.GoldCarry = 0f;
            garrison.StoredSeconds = 0;
            garrison.LastCollectUnixSeconds = nowUnixSeconds;
            return new EventClaimResult
            {
                Success = true,
                Gold = gold,
                InscriptionCount = equipment,
            };
        }

        public EventClaimResult RecallGarrison(PlayerRuntimeState state, string garrisonId, long nowUnixSeconds)
        {
            var claim = ClaimGarrison(state, garrisonId, nowUnixSeconds);
            if (!claim.Success)
            {
                return claim;
            }

            var garrison = FindGarrison(state, garrisonId);
            if (garrison != null)
            {
                state.EventGarrisons.Remove(garrison);
            }

            return claim;
        }

        public void RefreshGarrisons(PlayerRuntimeState state, long nowUnixSeconds)
        {
            if (state == null || state.EventGarrisons == null)
            {
                return;
            }

            foreach (var garrison in state.EventGarrisons)
            {
                AccrueGarrison(garrison, nowUnixSeconds);
            }
        }

        public bool IsEventGarrisoned(PlayerRuntimeState state, string characterInstanceId)
        {
            if (state == null || state.EventGarrisons == null || string.IsNullOrWhiteSpace(characterInstanceId))
            {
                return false;
            }

            foreach (var garrison in state.EventGarrisons)
            {
                if (garrison != null && garrison.CharacterInstanceIds != null && garrison.CharacterInstanceIds.Contains(characterInstanceId))
                {
                    return true;
                }
            }

            return false;
        }

        private EventInstanceState CreateEventState(PlayerRuntimeState state, int refreshIndex, int index)
        {
            NormalizeExplorationProgress(state);
            var explorationLevel = Math.Max(MinExplorationLevel, state == null ? MinExplorationLevel : state.ExplorationLevel);
            var level = Math.Max(MinExplorationLevel, Math.Min(MaxExplorationLevel, explorationLevel + random.Next(-EventLevelVariance, EventLevelVariance + 1)));
            var difficulty = Difficulties[Math.Min(Difficulties.Length - 1, Math.Abs(refreshIndex + index) % Difficulties.Length)];
            var requiredMembers = 1 + Math.Abs(refreshIndex * 17 + index * 7) % 5;
            var themeId = PickThemeId(refreshIndex, index);
            var rewardQuality = PickRewardQuality(difficulty);
            var boss = PickBossModel(level);
            var goldPerMinute = Math.Max(1, (level + 9) * requiredMembers * DifficultyValue(difficulty));
            return new EventInstanceState
            {
                EventId = "event_" + refreshIndex + "_" + index,
                NameTextId = "TXT_EVENT_" + themeId + "_NAME",
                ShortDescriptionTextId = "TXT_EVENT_" + themeId + "_SHORT",
                DetailDescriptionTextId = "TXT_EVENT_" + themeId + "_DETAIL",
                BossDescriptionTextId = "TXT_EVENT_" + themeId + "_BOSS",
                Difficulty = difficulty,
                Level = level,
                RequiredMembers = requiredMembers,
                GoldPerMinute = goldPerMinute,
                VictoryGold = Math.Max(10, goldPerMinute * 5),
                RewardQualityId = rewardQuality,
                BossModelId = boss,
                ConditionTextId = DifficultyValue(difficulty) <= 1 ? "TXT_EVENT_CONDITION_NONE" : "TXT_EVENT_CONDITION_ENEMY_HP",
            };
        }

        private static void NormalizeExplorationProgress(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return;
            }

            state.ExplorationLevel = Math.Max(MinExplorationLevel, Math.Min(MaxExplorationLevel, state.ExplorationLevel));
            state.ExplorationExperience = Math.Max(0, state.ExplorationExperience);
            while (state.ExplorationLevel < MaxExplorationLevel && state.ExplorationExperience >= GetExplorationExperienceToNextLevel(state.ExplorationLevel))
            {
                state.ExplorationExperience -= GetExplorationExperienceToNextLevel(state.ExplorationLevel);
                state.ExplorationLevel++;
            }

            if (state.ExplorationLevel >= MaxExplorationLevel)
            {
                state.ExplorationExperience = 0;
            }
        }

        private static void GrantExplorationExperience(PlayerRuntimeState state, EventRunResult result)
        {
            if (state == null || result == null || result.Event == null)
            {
                return;
            }

            NormalizeExplorationProgress(state);
            result.ExplorationLevelBefore = state.ExplorationLevel;
            result.ExplorationExperienceGained = CalculateExplorationExperienceReward(result.Event);
            state.ExplorationExperience += result.ExplorationExperienceGained;
            NormalizeExplorationProgress(state);
            result.ExplorationLevelAfter = state.ExplorationLevel;
        }

        public static int CalculateExplorationExperienceReward(EventInstance evt)
        {
            if (evt == null)
            {
                return 0;
            }

            return Math.Max(1, (Math.Max(1, evt.Level) + 9) * DifficultyValue(evt.Difficulty) * Math.Max(1, evt.RequiredMembers));
        }

        public static int GetExplorationExperienceToNextLevel(int explorationLevel)
        {
            return Math.Max(100, Math.Max(1, explorationLevel) * 100);
        }

        private TowerBattleSetup CreateBattleSetup(
            EventInstance evt,
            int subStage,
            List<CharacterInstance> team,
            Dictionary<string, int> carryoverHp,
            Dictionary<string, List<BattleBuffState>> carryoverBuffs)
        {
            var encounterType = subStage == 4
                ? TowerStageRoute.EncounterBoss
                : subStage == 2 ? TowerStageRoute.EncounterElite : TowerStageRoute.EncounterMonster;
            var players = new List<CharacterInstance>(team);
            var enemies = CreateEnemies(evt, subStage, encounterType);
            var options = new BattleOptions { RoundLimit = 220 };
            foreach (var item in carryoverHp)
            {
                options.InitialPlayerHpByCharacterId[item.Key] = item.Value;
            }
            foreach (var item in carryoverBuffs)
            {
                options.InitialPlayerBuffsByCharacterId[item.Key] = item.Value;
            }

            return new TowerBattleSetup
            {
                Players = players,
                Enemies = enemies,
                Options = options,
                EncounterType = encounterType,
                SubStageIndex = subStage,
                EncounterLevel = evt.Level,
            };
        }

        private List<CharacterInstance> CreateEnemies(EventInstance evt, int subStage, string encounterType)
        {
            var count = Math.Max(1, Math.Min(5, evt.RequiredMembers));
            var conditionHpMultiplier = GetConditionHpMultiplier(evt);
            var enemies = new List<CharacterInstance>();
            if (encounterType == TowerStageRoute.EncounterBoss)
            {
                enemies.Add(CreateEnemy(evt.BossModelId, evt.Level, RuntimeGameRules.RowBack, 2, "首领", 2.5f * conditionHpMultiplier, 1.75f));
                AddMinions(enemies, evt.Level, count, conditionHpMultiplier, 1f);
                return enemies;
            }

            if (encounterType == TowerStageRoute.EncounterElite)
            {
                enemies.Add(CreateEnemy(PickEliteModel(), evt.Level, RuntimeGameRules.RowBack, 2, "精英", 2f * conditionHpMultiplier, 1.5f));
                AddMinions(enemies, evt.Level, count, conditionHpMultiplier, 1f);
                return enemies;
            }

            AddMinions(enemies, evt.Level, count, conditionHpMultiplier, 1f);
            return enemies;
        }

        private static float GetConditionHpMultiplier(EventInstance evt)
        {
            if (evt == null || evt.ConditionTextId != "TXT_EVENT_CONDITION_ENEMY_HP")
            {
                return 1f;
            }

            var bonus = Math.Max(0, DifficultyValue(evt.Difficulty) - 1) * 0.05f;
            return 1f + bonus;
        }

        private void AddMinions(List<CharacterInstance> enemies, int level, int count, float hpMultiplier, float atkMultiplier)
        {
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var enemy in enemies)
            {
                used.Add(enemy.Row + ":" + enemy.Column);
            }

            while (enemies.Count < count)
            {
                var row = enemies.Count % 2 == 0 ? RuntimeGameRules.RowFront : RuntimeGameRules.RowBack;
                var column = FirstFreeColumn(row, used);
                used.Add(row + ":" + column);
                enemies.Add(CreateEnemy(PickMonsterModel(), level, row, column, "小怪", hpMultiplier, atkMultiplier));
            }
        }

        private CharacterInstance CreateEnemy(string modelId, int level, string row, int column, string enemyType, float hpMultiplier, float atkMultiplier)
        {
            var enemy = characterFactory.CreateEnemyBattleCharacter(modelId, level, row, column, 1f, null, enemyType);
            if (enemyType == "精英" || enemyType == "首领")
            {
                enemy.Profession = RuntimeGameRules.ProfessionAllRound;
            }

            enemy.HpStatMultiplier = Math.Max(0.01f, hpMultiplier);
            enemy.AtkStatMultiplier = Math.Max(0.01f, atkMultiplier);
            attributeCalculator.RefreshRating(enemy);
            return enemy;
        }

        private RewardResult GrantVictoryRewards(PlayerRuntimeState state, EventInstance evt)
        {
            var result = new RewardResult { Gold = evt.VictoryGold };
            state.Gold += result.Gold;
            var template = PickEquipmentTemplate(evt.RewardQualityId);
            if (template != null)
            {
                var inscription = inventory.CreateInscriptionInstance(state, template);
                state.Inscriptions.Add(inscription);
                result.Inscriptions.Add(new InscriptionReward { Inscription = inscription });
            }

            return result;
        }

        private int GrantStoredEquipment(PlayerRuntimeState state, EventGarrisonState garrison)
        {
            if (state == null || garrison == null || garrison.StoredSeconds < StorageMaxSeconds)
            {
                return 0;
            }

            var template = PickEquipmentTemplate(garrison.RewardQualityId);
            if (template == null)
            {
                return 0;
            }

            var inscription = inventory.CreateInscriptionInstance(state, template);
            state.Inscriptions.Add(inscription);
            return 1;
        }

        private void AccrueGarrison(EventGarrisonState garrison, long nowUnixSeconds)
        {
            if (garrison == null)
            {
                return;
            }

            if (garrison.LastCollectUnixSeconds <= 0)
            {
                garrison.LastCollectUnixSeconds = nowUnixSeconds;
                return;
            }

            var elapsed = Math.Max(0, nowUnixSeconds - garrison.LastCollectUnixSeconds);
            var remaining = Math.Max(0, StorageMaxSeconds - Math.Max(0, garrison.StoredSeconds));
            var effective = Math.Min(elapsed, remaining);
            if (effective <= 0)
            {
                garrison.LastCollectUnixSeconds = nowUnixSeconds;
                return;
            }

            var goldFloat = garrison.GoldCarry + Math.Max(0, garrison.GoldPerMinute) * (effective / 60f);
            var gold = (int)Math.Floor(goldFloat);
            garrison.GoldCarry = goldFloat - gold;
            garrison.PendingGold += gold;
            garrison.StoredSeconds = Math.Min(StorageMaxSeconds, garrison.StoredSeconds + (int)effective);
            garrison.LastCollectUnixSeconds = nowUnixSeconds;
        }

        private bool TryResolveTeam(PlayerRuntimeState state, List<string> ids, int requiredMembers, out List<CharacterInstance> team, out string reason)
        {
            team = new List<CharacterInstance>();
            reason = string.Empty;
            if (state == null)
            {
                reason = "TXT_EVENT_ERROR_EMPTY_STATE";
                return false;
            }

            if (ids == null || ids.Count != requiredMembers)
            {
                reason = "TXT_EVENT_ERROR_TEAM_COUNT";
                return false;
            }

            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in ids)
            {
                if (string.IsNullOrWhiteSpace(id) || !used.Add(id))
                {
                    reason = "TXT_EVENT_ERROR_DUPLICATE_CHARACTER";
                    return false;
                }

                var character = state.Characters.Find(item => item != null && item.InstanceId == id);
                if (character == null)
                {
                    reason = "TXT_EVENT_ERROR_CHARACTER_NOT_FOUND";
                    return false;
                }

                if (character.TeamSlot > 0)
                {
                    reason = "TXT_EVENT_ERROR_MAIN_CHARACTER";
                    return false;
                }

                if (IsEventGarrisoned(state, id))
                {
                    reason = "TXT_EVENT_ERROR_GARRISON_CHARACTER";
                    return false;
                }

                team.Add(character);
            }

            return true;
        }

        private string FindOccupiedCharacter(PlayerRuntimeState state, List<string> ids)
        {
            if (ids == null)
            {
                return string.Empty;
            }

            foreach (var id in ids)
            {
                var character = state.Characters.Find(item => item != null && item.InstanceId == id);
                if (character != null && character.TeamSlot > 0)
                {
                    return id;
                }

                if (IsEventGarrisoned(state, id))
                {
                    return id;
                }
            }

            return string.Empty;
        }

        private EventInstanceState FindEventState(PlayerRuntimeState state, string eventId)
        {
            return state == null || state.EventList == null || state.EventList.Events == null
                ? null
                : state.EventList.Events.Find(item => item != null && item.EventId == eventId);
        }

        private void RemoveEvent(PlayerRuntimeState state, string eventId)
        {
            var found = FindEventState(state, eventId);
            if (found != null)
            {
                state.EventList.Events.Remove(found);
            }
        }

        private EventGarrisonState FindGarrison(PlayerRuntimeState state, string garrisonId)
        {
            return state == null || state.EventGarrisons == null
                ? null
                : state.EventGarrisons.Find(item => item != null && item.GarrisonId == garrisonId);
        }

        private static bool IsRunWin(EventRunResult result)
        {
            return result != null
                && result.Records != null
                && result.Records.Count == 4
                && result.Records[result.Records.Count - 1].Battle != null
                && result.Records[result.Records.Count - 1].Battle.Status == BattleResultStatus.PlayerWin;
        }

        private EventRunResult FailRun(string eventId, string reason)
        {
            return new EventRunResult
            {
                Success = false,
                EventId = eventId,
                Reason = reason,
            };
        }

        private EventInstance ToInstance(EventInstanceState state)
        {
            return new EventInstance
            {
                EventId = state.EventId,
                NameTextId = state.NameTextId,
                ShortDescriptionTextId = state.ShortDescriptionTextId,
                DetailDescriptionTextId = state.DetailDescriptionTextId,
                BossDescriptionTextId = state.BossDescriptionTextId,
                ConditionTextId = state.ConditionTextId,
                Name = state.Name,
                ShortDescription = state.ShortDescription,
                DetailDescription = state.DetailDescription,
                BossDescription = state.BossDescription,
                Difficulty = state.Difficulty,
                Level = state.Level,
                RequiredMembers = state.RequiredMembers,
                GoldPerMinute = state.GoldPerMinute,
                VictoryGold = state.VictoryGold,
                RewardQualityId = state.RewardQualityId,
                BossModelId = state.BossModelId,
                ConditionText = state.ConditionText,
            };
        }

        private string PickThemeId(int refreshIndex, int index)
        {
            return ThemeIds[Math.Abs(refreshIndex + index) % ThemeIds.Length];
        }

        private static int DifficultyValue(string difficulty)
        {
            switch (difficulty)
            {
                case "SSR": return 4;
                case "SR": return 3;
                case "R": return 2;
                default: return 1;
            }
        }

        private string PickRewardQuality(string difficulty)
        {
            switch (difficulty)
            {
                case "SSR": return random.Next(100) < 20 ? "SSR" : "SR";
                case "SR": return random.Next(100) < 40 ? "SR" : "R";
                case "R": return "R";
                default: return "R";
            }
        }

        private string PickBossModel(int stage)
        {
            var candidates = new List<string>();
            foreach (var model in store.CharacterModels)
            {
                if (model != null && model.Enabled && model.IsMonster && RuntimeGameRules.IsLightDarkElement(model.Element))
                {
                    candidates.Add(model.Id);
                }
            }

            return candidates.Count == 0 ? PickMonsterModel() : candidates[Math.Abs(stage + random.Next()) % candidates.Count];
        }

        private string PickEliteModel()
        {
            var candidates = new List<string>();
            foreach (var model in store.CharacterModels)
            {
                if (model != null && model.Enabled && model.IsMonster && RuntimeGameRules.IsLightDarkElement(model.Element))
                {
                    candidates.Add(model.Id);
                }
            }

            return candidates.Count == 0 ? PickMonsterModel() : candidates[random.Next(candidates.Count)];
        }

        private string PickMonsterModel()
        {
            var candidates = new List<string>();
            foreach (var model in store.CharacterModels)
            {
                if (model != null && model.Enabled && model.IsMonster && !RuntimeGameRules.IsLightDarkElement(model.Element))
                {
                    candidates.Add(model.Id);
                }
            }

            if (candidates.Count == 0)
            {
                foreach (var model in store.CharacterModels)
                {
                    if (model != null && model.Enabled && model.IsMonster)
                    {
                        candidates.Add(model.Id);
                    }
                }
            }

            if (candidates.Count == 0)
            {
                throw new InvalidOperationException("Missing event monster candidates.");
            }

            return candidates[random.Next(candidates.Count)];
        }

        private InscriptionBookRecord PickEquipmentTemplate(string qualityId)
        {
            var quality = string.IsNullOrWhiteSpace(qualityId) ? "R" : qualityId;
            if (!store.InscriptionBooksByQualityId.TryGetValue(quality, out var books) || books.Count == 0)
            {
                return null;
            }

            var candidates = new List<InscriptionBookRecord>();
            foreach (var book in books)
            {
                if (book != null && book.Enabled && IsNowTimeSpaceEquipmentType(book.InscriptionType))
                {
                    candidates.Add(book);
                }
            }

            return candidates.Count == 0 ? books[random.Next(books.Count)] : candidates[random.Next(candidates.Count)];
        }

        private static bool IsNowTimeSpaceEquipmentType(string inscriptionType)
        {
            return !string.IsNullOrWhiteSpace(inscriptionType)
                && (inscriptionType.StartsWith("Weapon", StringComparison.Ordinal)
                    || inscriptionType.StartsWith("Top", StringComparison.Ordinal)
                    || inscriptionType.StartsWith("Bottom", StringComparison.Ordinal)
                    || inscriptionType.StartsWith("Shoes", StringComparison.Ordinal));
        }

        private static int FirstFreeColumn(string row, HashSet<string> used)
        {
            for (var column = 1; column <= 3; column++)
            {
                if (!used.Contains(row + ":" + column))
                {
                    return column;
                }
            }

            return 3;
        }

        private static void SaveCarryover(BattleResult battle, Dictionary<string, int> hp, Dictionary<string, List<BattleBuffState>> buffs)
        {
            hp.Clear();
            buffs.Clear();
            if (battle == null || battle.FinalUnits == null)
            {
                return;
            }

            foreach (var unit in battle.FinalUnits)
            {
                if (unit == null || unit.Side != BattleSide.Player)
                {
                    continue;
                }

                var id = StripPlayerUnitPrefix(unit.UnitId);
                hp[id] = unit.CurrentHp;
                buffs[id] = unit.Buffs ?? new List<BattleBuffState>();
            }
        }

        private static string StripPlayerUnitPrefix(string unitId)
        {
            const string prefix = "player:";
            return !string.IsNullOrWhiteSpace(unitId) && unitId.StartsWith(prefix, StringComparison.Ordinal)
                ? unitId.Substring(prefix.Length)
                : unitId;
        }

        private static void ApplyPostBattleRecovery(BattleResult battle)
        {
            if (battle == null || battle.Status != BattleResultStatus.PlayerWin || battle.FinalUnits == null)
            {
                return;
            }

            var changes = new List<BattleTargetChangeLog>();
            foreach (var unit in battle.FinalUnits)
            {
                if (unit == null || unit.Side != BattleSide.Player || unit.CurrentHp <= 0)
                {
                    continue;
                }

                var maxHp = Math.Max(1, unit.MaxHp);
                var before = Math.Max(0, Math.Min(maxHp, unit.CurrentHp));
                var recover = Math.Max(1, (int)Math.Round(maxHp * 0.20f));
                var after = Math.Min(maxHp, before + recover);
                unit.CurrentHp = after;
                changes.Add(new BattleTargetChangeLog
                {
                    TargetId = unit.UnitId,
                    BeforeHp = before,
                    AfterHp = after,
                    MaxHp = maxHp,
                    Value = after - before,
                    DisplayKind = "Heal",
                });
            }

            if (changes.Count == 0)
            {
                return;
            }

            var log = new BattleActionLog
            {
                Round = Math.Max(1, battle.Rounds),
                SkillId = "post_battle_recovery",
                ActionType = "Heal",
            };
            foreach (var change in changes)
            {
                log.TargetIds.Add(change.TargetId);
                log.TargetChanges.Add(change);
            }

            battle.Logs.Add(log);
        }
    }
}
