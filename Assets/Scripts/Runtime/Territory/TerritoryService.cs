using System;
using System.Collections.Generic;
using SuperTower.Runtime;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Territory
{
    public sealed class TerritoryService
    {
        public const int RepeatChallengeStaminaCost = 5;
        public const int GoldAccrualIntervalSeconds = 60;
        public const int GoldStorageMaxSeconds = 8 * 60 * 60;

        private readonly GameDataStore store;
        private readonly InventoryService inventory;

        public TerritoryService(GameDataStore store, int seed = 0)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            inventory = new InventoryService(store, seed == 0 ? 0 : seed + 31);
        }

        public TerritoryClaimResult ChallengeNextFloor(
            PlayerRuntimeState state,
            string territoryId,
            List<CharacterInstance> team,
            List<TeamPresetSlotState> teamSlots)
        {
            if (!TryResolveTerritory(state, territoryId, out var definition, out var territory, out var fail))
            {
                return fail;
            }

            var nextFloor = Math.Max(1, territory.HighestClearedFloor + 1);
            if (nextFloor > Math.Max(1, definition.MaxFloor))
            {
                return ChallengeClearedFloor(state, definition, territory, territory.HighestClearedFloor, team);
            }

            var validation = ValidateChallenge(state, definition, nextFloor, team);
            if (validation != null)
            {
                return validation;
            }

            territory.HighestClearedFloor = nextFloor;
            var reputationReward = GetLegionReputationReward(nextFloor);
            state.SeasonReputation += reputationReward;
            var inscription = GrantFirstClearInscription(state, definition, nextFloor);

            var guardChanged = territory.GuardSlots != null
                && territory.GuardSlots.Count > 0
                && !SameSlots(territory.GuardSlots, teamSlots);

            if (territory.GuardSlots == null || territory.GuardSlots.Count == 0)
            {
                territory.GuardSlots = CloneSlots(teamSlots);
                territory.PendingGuardSlots = new List<TeamPresetSlotState>();
                territory.PendingGuardFloor = 0;
            }
            else if (guardChanged)
            {
                territory.PendingGuardSlots = CloneSlots(teamSlots);
                territory.PendingGuardFloor = nextFloor;
            }

            return new TerritoryClaimResult
            {
                Success = true,
                TerritoryId = definition.Id,
                ClearedFloor = nextFloor,
                NextFloor = Math.Min(nextFloor + 1, Math.Max(1, definition.MaxFloor)),
                AdmissionPowerRequired = GetAdmissionPowerRequired(definition, nextFloor),
                TeamPower = CalculateTeamPower(team),
                LegionReputationGained = 0,
                TotalLegionReputation = state.LegionReputation,
                SeasonReputationGained = reputationReward,
                TotalSeasonReputation = state.SeasonReputation,
                FirstClear = true,
                RepeatChallenge = false,
                StaminaCost = 0,
                InscriptionInstanceId = inscription == null ? string.Empty : inscription.InstanceId,
                GuardChanged = guardChanged,
                PendingGuardChoice = guardChanged,
            };
        }

        public TerritoryClaimResult ChallengeClearedFloor(
            PlayerRuntimeState state,
            string territoryId,
            int floor,
            List<CharacterInstance> team)
        {
            if (!TryResolveTerritory(state, territoryId, out var definition, out var territory, out var fail))
            {
                return fail;
            }

            return ChallengeClearedFloor(state, definition, territory, floor, team);
        }

        public bool AcceptPendingGuard(PlayerRuntimeState state, string territoryId)
        {
            var territory = GetState(state, territoryId);
            if (territory == null || territory.PendingGuardSlots == null || territory.PendingGuardSlots.Count == 0)
            {
                return false;
            }

            territory.GuardSlots = CloneSlots(territory.PendingGuardSlots);
            territory.PendingGuardSlots = new List<TeamPresetSlotState>();
            territory.PendingGuardFloor = 0;
            return true;
        }

        public string GetLockReason(
            PlayerRuntimeState state,
            TerritoryDefinitionRecord definition,
            int floor,
            List<CharacterInstance> team)
        {
            if (state == null || definition == null)
            {
                return "塔不存在";
            }

            if (state.LegionReputation < definition.UnlockLegionReputation)
            {
                return "TXT_UI_REPUTATION_LOCK_REASON";
            }

            var requiredElementCount = GetRequiredElementCount(definition, floor);
            if (requiredElementCount > 0 && CountElement(team, definition.RequiredElement) < requiredElementCount)
            {
                return "属性人数不足";
            }

            return string.Empty;
        }

        public TerritoryState GetState(PlayerRuntimeState state, string territoryId)
        {
            if (state == null || state.Territories == null)
            {
                return null;
            }

            return state.Territories.Find(item => item != null && item.TerritoryId == territoryId);
        }

        public int AccrueGold(PlayerRuntimeState state, long nowUnixSeconds)
        {
            if (state == null)
            {
                return 0;
            }

            if (state.LastTerritoryGoldCollectUnixSeconds <= 0)
            {
                state.LastTerritoryGoldCollectUnixSeconds = nowUnixSeconds;
                return 0;
            }

            var elapsed = Math.Max(0, nowUnixSeconds - state.LastTerritoryGoldCollectUnixSeconds);
            var remainingStorageSeconds = Math.Max(0, GoldStorageMaxSeconds - Math.Max(0, state.TerritoryGoldStoredSeconds));
            var effectiveElapsed = Math.Min(elapsed, remainingStorageSeconds);
            if (effectiveElapsed <= 0)
            {
                state.LastTerritoryGoldCollectUnixSeconds = nowUnixSeconds;
                return 0;
            }

            var perMinute = CalculateTotalGoldPerMinute(state);
            if (perMinute <= 0)
            {
                state.LastTerritoryGoldCollectUnixSeconds = nowUnixSeconds;
                return 0;
            }

            var goldFloat = state.TerritoryGoldCollectCarry + perMinute * (effectiveElapsed / 60f);
            var gold = (int)Math.Floor(goldFloat);
            state.TerritoryGoldCollectCarry = goldFloat - gold;
            if (gold > 0)
            {
                state.PendingTerritoryGold += gold;
            }

            state.TerritoryGoldStoredSeconds = Math.Min(GoldStorageMaxSeconds, state.TerritoryGoldStoredSeconds + (int)effectiveElapsed);
            state.LastTerritoryGoldCollectUnixSeconds = nowUnixSeconds;
            return gold;
        }

        public int ClaimGold(PlayerRuntimeState state, long nowUnixSeconds)
        {
            AccrueGold(state, nowUnixSeconds);
            if (state == null || state.PendingTerritoryGold <= 0)
            {
                return 0;
            }

            var gold = state.PendingTerritoryGold;
            state.PendingTerritoryGold = 0;
            state.TerritoryGoldCollectCarry = 0f;
            state.TerritoryGoldStoredSeconds = 0;
            state.LastTerritoryGoldCollectUnixSeconds = nowUnixSeconds;
            state.Gold += gold;
            return gold;
        }

        public int CalculateTotalGoldPerMinute(PlayerRuntimeState state)
        {
            if (state == null || state.Territories == null)
            {
                return 0;
            }

            var total = 0;
            foreach (var territory in state.Territories)
            {
                total += GetGoldPerMinute(territory);
            }

            return total;
        }

        public static int GetAdmissionPowerRequired(TerritoryDefinitionRecord definition, int floor)
        {
            if (definition == null)
            {
                return 0;
            }

            return Math.Max(0, definition.AdmissionPowerBase + Math.Max(0, floor - 1) * definition.AdmissionPowerPerFloor);
        }

        public static int GetLegionReputationReward(int floor)
        {
            return Math.Max(1, 9 + Math.Max(1, floor));
        }

        public static int GetGoldPerMinute(int floor)
        {
            return floor <= 0 ? 0 : (floor + 9) * 10;
        }

        public static int GetGoldPerMinute(TerritoryState state)
        {
            return state == null ? 0 : GetGoldPerMinute(state.HighestClearedFloor);
        }

        public static int GetRequiredElementCount(TerritoryDefinitionRecord definition, int floor)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.RequiredElement))
            {
                return 0;
            }

            if (floor >= 23)
            {
                return 4;
            }

            if (floor >= 15)
            {
                return 3;
            }

            if (floor >= 8)
            {
                return 2;
            }

            return 1;
        }

        public static int GetEnemyCount(int floor)
        {
            if (floor <= 1)
            {
                return 1;
            }

            if (floor <= 4)
            {
                return floor;
            }

            return 5;
        }

        public static int CalculateTeamPower(List<CharacterInstance> team)
        {
            if (team == null || team.Count == 0)
            {
                return 0;
            }

            var total = 0;
            foreach (var character in team)
            {
                if (character == null)
                {
                    continue;
                }

                total += (int)Math.Round(Math.Max(0f, character.RatingScore));
            }

            return total;
        }

        public static int CountElement(List<CharacterInstance> team, string element)
        {
            if (team == null || string.IsNullOrWhiteSpace(element))
            {
                return 0;
            }

            var count = 0;
            foreach (var character in team)
            {
                if (character != null && character.Element == element)
                {
                    count++;
                }
            }

            return count;
        }

        public static List<TeamPresetSlotState> CloneSlots(List<TeamPresetSlotState> slots)
        {
            var result = new List<TeamPresetSlotState>();
            if (slots == null)
            {
                return result;
            }

            foreach (var slot in slots)
            {
                if (slot == null)
                {
                    continue;
                }

                result.Add(new TeamPresetSlotState
                {
                    CharacterInstanceId = slot.CharacterInstanceId,
                    TeamSlot = slot.TeamSlot,
                    Row = slot.Row,
                    Column = slot.Column,
                });
            }

            return result;
        }

        private TerritoryClaimResult ChallengeClearedFloor(
            PlayerRuntimeState state,
            TerritoryDefinitionRecord definition,
            TerritoryState territory,
            int floor,
            List<CharacterInstance> team)
        {
            var targetFloor = Math.Max(1, Math.Min(floor, territory == null ? 0 : territory.HighestClearedFloor));
            if (targetFloor <= 0)
            {
                return Fail(definition == null ? string.Empty : definition.Id, "尚未通关");
            }

            if (state.Stamina < RepeatChallengeStaminaCost)
            {
                return Fail(definition.Id, "体力不足");
            }

            var validation = ValidateChallenge(state, definition, targetFloor, team);
            if (validation != null)
            {
                return validation;
            }

            state.Stamina -= RepeatChallengeStaminaCost;
            var inscription = GrantFirstClearInscription(state, definition, targetFloor);
            return new TerritoryClaimResult
            {
                Success = true,
                TerritoryId = definition.Id,
                ClearedFloor = targetFloor,
                NextFloor = Math.Min(territory.HighestClearedFloor + 1, Math.Max(1, definition.MaxFloor)),
                AdmissionPowerRequired = GetAdmissionPowerRequired(definition, targetFloor),
                TeamPower = CalculateTeamPower(team),
                LegionReputationGained = 0,
                TotalLegionReputation = state.LegionReputation,
                SeasonReputationGained = 0,
                TotalSeasonReputation = state.SeasonReputation,
                FirstClear = false,
                RepeatChallenge = true,
                StaminaCost = RepeatChallengeStaminaCost,
                InscriptionInstanceId = inscription == null ? string.Empty : inscription.InstanceId,
            };
        }

        private TerritoryClaimResult ValidateChallenge(
            PlayerRuntimeState state,
            TerritoryDefinitionRecord definition,
            int floor,
            List<CharacterInstance> team)
        {
            var lockReason = GetLockReason(state, definition, floor, team);
            if (!string.IsNullOrWhiteSpace(lockReason))
            {
                return Fail(definition == null ? string.Empty : definition.Id, lockReason);
            }

            var teamPower = CalculateTeamPower(team);
            var requiredPower = GetAdmissionPowerRequired(definition, floor);
            return teamPower < requiredPower ? Fail(definition.Id, "队伍评分不足") : null;
        }

        private bool TryResolveTerritory(
            PlayerRuntimeState state,
            string territoryId,
            out TerritoryDefinitionRecord definition,
            out TerritoryState territory,
            out TerritoryClaimResult fail)
        {
            definition = null;
            territory = null;
            fail = null;
            if (state == null)
            {
                fail = Fail(territoryId, "玩家状态为空");
                return false;
            }

            if (string.IsNullOrWhiteSpace(territoryId) || !store.TerritoryDefinitionById.TryGetValue(territoryId, out definition))
            {
                fail = Fail(territoryId, "塔不存在");
                return false;
            }

            territory = FindOrCreateState(state, definition.Id);
            return true;
        }

        private TerritoryState FindOrCreateState(PlayerRuntimeState state, string territoryId)
        {
            state.Territories = state.Territories ?? new List<TerritoryState>();
            var territory = state.Territories.Find(item => item != null && item.TerritoryId == territoryId);
            if (territory != null)
            {
                territory.GuardSlots = territory.GuardSlots ?? new List<TeamPresetSlotState>();
                territory.PendingGuardSlots = territory.PendingGuardSlots ?? new List<TeamPresetSlotState>();
                return territory;
            }

            territory = new TerritoryState { TerritoryId = territoryId };
            state.Territories.Add(territory);
            return territory;
        }

        private InscriptionInstance GrantFirstClearInscription(PlayerRuntimeState state, TerritoryDefinitionRecord definition, int floor)
        {
            var template = PickInscriptionTemplate(definition, floor);
            if (template == null || !template.Enabled)
            {
                return null;
            }

            var inscription = inventory.CreateInscriptionInstance(state, template);
            state.Inscriptions.Add(inscription);
            return inscription;
        }

        private InscriptionBookRecord PickInscriptionTemplate(TerritoryDefinitionRecord definition, int floor)
        {
            var qualityId = floor >= 23 ? "UR" : floor >= 15 ? "SSR" : floor >= 5 ? "SR" : "R";
            var preferredBias = string.IsNullOrWhiteSpace(definition.RequiredElement) ? string.Empty : ElementToInscriptionBias(definition.RequiredElement);
            var candidates = new List<InscriptionBookRecord>();
            foreach (var template in store.InscriptionBooks)
            {
                if (template == null || !template.Enabled || template.QualityId != qualityId)
                {
                    continue;
                }

                if (!IsPastTimeSpaceEquipmentType(template.InscriptionType))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(preferredBias) && !template.InscriptionType.EndsWith(preferredBias, StringComparison.Ordinal))
                {
                    continue;
                }

                candidates.Add(template);
            }

            if (candidates.Count == 0 && store.InscriptionBooksByQualityId.TryGetValue(qualityId, out var fallback))
            {
                foreach (var template in fallback)
                {
                    if (template != null && template.Enabled)
                    {
                        candidates.Add(template);
                    }
                }
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            var index = Math.Abs((definition.Id + ":" + floor).GetHashCode()) % candidates.Count;
            return candidates[index];
        }

        private static bool IsPastTimeSpaceEquipmentType(string inscriptionType)
        {
            return !string.IsNullOrWhiteSpace(inscriptionType)
                && inscriptionType.StartsWith("Hands", StringComparison.Ordinal);
        }

        private static string ElementToInscriptionBias(string element)
        {
            switch (element)
            {
                case RuntimeGameRules.ElementWater: return RuntimeGameRules.ProfessionDefense;
                case RuntimeGameRules.ElementFire: return RuntimeGameRules.ProfessionAttack;
                case RuntimeGameRules.ElementWind: return RuntimeGameRules.ProfessionSupport;
                default: return string.Empty;
            }
        }

        private static bool SameSlots(List<TeamPresetSlotState> left, List<TeamPresetSlotState> right)
        {
            var leftSlots = CloneSlots(left);
            var rightSlots = CloneSlots(right);
            if (leftSlots.Count != rightSlots.Count)
            {
                return false;
            }

            leftSlots.Sort(CompareSlots);
            rightSlots.Sort(CompareSlots);
            for (var i = 0; i < leftSlots.Count; i++)
            {
                if (leftSlots[i].CharacterInstanceId != rightSlots[i].CharacterInstanceId
                    || leftSlots[i].TeamSlot != rightSlots[i].TeamSlot
                    || leftSlots[i].Row != rightSlots[i].Row
                    || leftSlots[i].Column != rightSlots[i].Column)
                {
                    return false;
                }
            }

            return true;
        }

        private static int CompareSlots(TeamPresetSlotState left, TeamPresetSlotState right)
        {
            var slotCompare = left.TeamSlot.CompareTo(right.TeamSlot);
            return slotCompare != 0
                ? slotCompare
                : string.Compare(left.CharacterInstanceId, right.CharacterInstanceId, StringComparison.Ordinal);
        }

        private static TerritoryClaimResult Fail(string territoryId, string reason)
        {
            return new TerritoryClaimResult
            {
                Success = false,
                TerritoryId = territoryId,
                Reason = reason,
            };
        }
    }
}
