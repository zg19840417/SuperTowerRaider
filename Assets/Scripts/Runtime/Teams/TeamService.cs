using System;
using System.Collections.Generic;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Teams
{
    public sealed class TeamService
    {
        private readonly GameDataStore store;

        public TeamService(GameDataStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public TeamOperationResult Deploy(
            PlayerRuntimeState state,
            string characterInstanceId,
            int teamSlot,
            string row,
            int column)
        {
            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("TXT_TEAM_ERROR_CHARACTER_NOT_FOUND");
            }

            if (!IsValidTeamSlot(teamSlot))
            {
                return Fail("TXT_TEAM_ERROR_INVALID_SLOT");
            }

            if (!IsValidPosition(row, column))
            {
                return Fail("TXT_TEAM_ERROR_INVALID_POSITION");
            }

            var occupant = state.Characters.Find(item => item.TeamSlot == teamSlot && item != character);
            if (IsPositionOccupied(state, row, column, character, occupant))
            {
                return Fail("TXT_TEAM_ERROR_POSITION_OCCUPIED");
            }

            var oldTeamSlot = character.TeamSlot;
            var oldRow = character.Row;
            var oldColumn = character.Column;
            if (occupant != null)
            {
                occupant.TeamSlot = oldTeamSlot;
                occupant.Row = oldRow;
                occupant.Column = oldColumn;
            }

            character.TeamSlot = teamSlot;
            character.Row = row;
            character.Column = column;
            return Ok();
        }

        public TeamOperationResult Undeploy(PlayerRuntimeState state, string characterInstanceId)
        {
            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("TXT_TEAM_ERROR_CHARACTER_NOT_FOUND");
            }

            character.TeamSlot = 0;
            character.Column = 0;
            return Ok();
        }

        public TeamOperationResult MovePosition(
            PlayerRuntimeState state,
            string characterInstanceId,
            string row,
            int column)
        {
            var character = FindCharacter(state, characterInstanceId);
            if (character == null)
            {
                return Fail("TXT_TEAM_ERROR_CHARACTER_NOT_FOUND");
            }

            if (character.TeamSlot <= 0)
            {
                return Fail("TXT_TEAM_ERROR_NOT_DEPLOYED");
            }

            if (!IsValidPosition(row, column))
            {
                return Fail("TXT_TEAM_ERROR_INVALID_POSITION");
            }

            if (IsPositionOccupied(state, row, column, character, null))
            {
                return Fail("TXT_TEAM_ERROR_POSITION_OCCUPIED");
            }

            character.Row = row;
            character.Column = column;
            return Ok();
        }

        public TeamOperationResult SwapTeamSlot(
            PlayerRuntimeState state,
            string firstCharacterId,
            string secondCharacterId)
        {
            var first = FindCharacter(state, firstCharacterId);
            var second = FindCharacter(state, secondCharacterId);
            if (first == null || second == null)
            {
                return Fail("TXT_TEAM_ERROR_CHARACTER_NOT_FOUND");
            }

            var firstSlot = first.TeamSlot;
            var firstRow = first.Row;
            var firstColumn = first.Column;

            first.TeamSlot = second.TeamSlot;
            first.Row = second.Row;
            first.Column = second.Column;

            second.TeamSlot = firstSlot;
            second.Row = firstRow;
            second.Column = firstColumn;
            return Ok();
        }

        public List<CharacterInstance> GetDeployedTeam(PlayerRuntimeState state)
        {
            var team = state.Characters.FindAll(item => item.TeamSlot > 0);
            team.Sort((left, right) => left.TeamSlot.CompareTo(right.TeamSlot));
            return team;
        }

        public TeamOperationResult ValidateTeam(PlayerRuntimeState state)
        {
            var usedSlots = new HashSet<int>();
            var usedPositions = new HashSet<string>(StringComparer.Ordinal);
            foreach (var character in state.Characters)
            {
                if (character.TeamSlot <= 0)
                {
                    continue;
                }

                if (!IsValidTeamSlot(character.TeamSlot))
                {
                    return Fail("TXT_TEAM_ERROR_INVALID_SLOT");
                }

                if (!usedSlots.Add(character.TeamSlot))
                {
                    return Fail("TXT_TEAM_ERROR_DUPLICATE_SLOT");
                }

                if (!IsValidPosition(character.Row, character.Column))
                {
                    return Fail("TXT_TEAM_ERROR_INVALID_POSITION");
                }

                if (!usedPositions.Add(PositionKey(character.Row, character.Column)))
                {
                    return Fail("TXT_TEAM_ERROR_DUPLICATE_POSITION");
                }
            }

            return Ok();
        }

        public List<CharacterInstance> GetPresetTeam(PlayerRuntimeState state, string presetId)
        {
            var result = new List<CharacterInstance>();
            var preset = FindPreset(state, presetId);
            if (preset == null)
            {
                return result;
            }

            foreach (var slot in preset.Slots)
            {
                var character = FindCharacter(state, slot.CharacterInstanceId);
                if (character == null)
                {
                    continue;
                }

                var copy = CloneForPreset(character, slot);
                result.Add(copy);
            }

            result.Sort((left, right) => left.TeamSlot.CompareTo(right.TeamSlot));
            return result;
        }

        public TeamOperationResult SavePreset(PlayerRuntimeState state, string presetId, List<TeamPresetSlotState> slots)
        {
            if (state == null)
            {
                return Fail("TXT_TEAM_ERROR_EMPTY_STATE");
            }

            if (string.IsNullOrWhiteSpace(presetId))
            {
                return Fail("TXT_TEAM_ERROR_PRESET_NOT_FOUND");
            }

            slots = slots ?? new List<TeamPresetSlotState>();
            var usedSlots = new HashSet<int>();
            var usedPositions = new HashSet<string>(StringComparer.Ordinal);
            foreach (var slot in slots)
            {
                if (slot == null || FindCharacter(state, slot.CharacterInstanceId) == null)
                {
                    return Fail("TXT_TEAM_ERROR_INVALID_CHARACTER");
                }

                if (!IsValidTeamSlot(slot.TeamSlot))
                {
                    return Fail("TXT_TEAM_ERROR_INVALID_SLOT");
                }

                if (!IsValidPosition(slot.Row, slot.Column))
                {
                    return Fail("TXT_TEAM_ERROR_INVALID_POSITION");
                }

                if (!usedSlots.Add(slot.TeamSlot))
                {
                    return Fail("TXT_TEAM_ERROR_DUPLICATE_SLOT");
                }

                if (!usedPositions.Add(PositionKey(slot.Row, slot.Column)))
                {
                    return Fail("TXT_TEAM_ERROR_DUPLICATE_POSITION");
                }
            }

            var preset = FindPreset(state, presetId);
            if (preset == null)
            {
                preset = new TeamPresetState { PresetId = presetId };
                state.TeamPresets.Add(preset);
            }

            preset.Slots = slots;
            return Ok();
        }

        public TeamOperationResult ClearPreset(PlayerRuntimeState state, string presetId)
        {
            var preset = FindPreset(state, presetId);
            if (preset != null)
            {
                state.TeamPresets.Remove(preset);
            }

            return Ok();
        }

        private bool IsValidTeamSlot(int teamSlot)
        {
            if (!store.TryGetConfigInt("MaxTeamSize", out var maxTeamSize) || maxTeamSize <= 0)
            {
                throw new InvalidOperationException("Missing or invalid global config: MaxTeamSize");
            }

            return teamSlot >= 1 && teamSlot <= maxTeamSize;
        }

        private static bool IsValidPosition(string row, int column)
        {
            return (row == "Front" || row == "Back") && column >= 1 && column <= 3;
        }

        private static bool IsPositionOccupied(
            PlayerRuntimeState state,
            string row,
            int column,
            CharacterInstance except,
            CharacterInstance swappingOccupant)
        {
            return state.Characters.Exists(item =>
                item != except &&
                item != swappingOccupant &&
                item.TeamSlot > 0 &&
                item.Row == row &&
                item.Column == column);
        }

        private static CharacterInstance FindCharacter(PlayerRuntimeState state, string characterInstanceId)
        {
            return state.Characters.Find(character => character.InstanceId == characterInstanceId);
        }

        private static TeamPresetState FindPreset(PlayerRuntimeState state, string presetId)
        {
            return state == null || state.TeamPresets == null
                ? null
                : state.TeamPresets.Find(item => item != null && item.PresetId == presetId);
        }

        private static CharacterInstance CloneForPreset(CharacterInstance source, TeamPresetSlotState slot)
        {
            return new CharacterInstance
            {
                InstanceId = source.InstanceId,
                ModelId = source.ModelId,
                Profession = source.Profession,
                Element = source.Element,
                EnemyType = source.EnemyType,
                Level = source.Level,
                Exp = source.Exp,
                BaseStats = source.BaseStats,
                Aptitudes = source.Aptitudes,
                MaxAptitudes = source.MaxAptitudes,
                StatMultiplier = source.StatMultiplier,
                HpStatMultiplier = source.HpStatMultiplier,
                AtkStatMultiplier = source.AtkStatMultiplier,
                DefStatMultiplier = source.DefStatMultiplier,
                SpdStatMultiplier = source.SpdStatMultiplier,
                SkillIds = source.SkillIds == null ? null : (string[])source.SkillIds.Clone(),
                SkillLevels = source.SkillLevels == null ? new List<SkillLevelState>() : new List<SkillLevelState>(source.SkillLevels),
                SkillCooldowns = new List<SkillCooldownState>(),
                InscriptionSlots = source.InscriptionSlots == null ? new List<InscriptionSlotState>() : new List<InscriptionSlotState>(source.InscriptionSlots),
                RatingScore = source.RatingScore,
                Quality = source.Quality,
                TeamSlot = slot.TeamSlot,
                Row = slot.Row,
                Column = slot.Column,
            };
        }

        private static string PositionKey(string row, int column)
        {
            return row + ":" + column;
        }

        private static TeamOperationResult Ok()
        {
            return new TeamOperationResult { Success = true };
        }

        private static TeamOperationResult Fail(string reason)
        {
            return new TeamOperationResult { Success = false, Reason = reason };
        }
    }
}
