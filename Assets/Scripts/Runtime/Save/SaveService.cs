using System;
using System.Collections.Generic;
using System.IO;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Events;
using SuperTower.Runtime.Player;
using UnityEngine;

namespace SuperTower.Runtime.Save
{
    public sealed class SaveService
    {
        private const string DefaultFileName = "player_save.json";

        private readonly string saveDirectory;
        private readonly string fileName;

        public SaveService(string saveDirectory = "", string fileName = DefaultFileName)
        {
            this.saveDirectory = string.IsNullOrWhiteSpace(saveDirectory)
                ? Application.persistentDataPath
                : saveDirectory;
            this.fileName = string.IsNullOrWhiteSpace(fileName) ? DefaultFileName : fileName;
        }

        public string SavePath
        {
            get { return Path.Combine(saveDirectory, fileName); }
        }

        public bool HasSave()
        {
            return File.Exists(SavePath);
        }

        public SaveResult Save(PlayerRuntimeState state)
        {
            if (state == null)
            {
                return Fail("TXT_SAVE_ERROR_EMPTY_STATE");
            }

            try
            {
                Directory.CreateDirectory(saveDirectory);
                var data = ToSaveData(state);
                var json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SavePath, json);
                return Ok();
            }
            catch (Exception ex)
            {
                return Fail(ex.Message);
            }
        }

        public SaveResult Load(out PlayerRuntimeState state)
        {
            state = null;
            if (!File.Exists(SavePath))
            {
                return Fail("TXT_SAVE_ERROR_NOT_FOUND");
            }

            try
            {
                var json = File.ReadAllText(SavePath);
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                {
                    return Fail("TXT_SAVE_ERROR_PARSE_FAILED");
                }

                state = ToRuntimeState(data);
                return Ok();
            }
            catch (Exception ex)
            {
                return Fail(ex.Message);
            }
        }

        public SaveResult Delete()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    File.Delete(SavePath);
                }

                return Ok();
            }
            catch (Exception ex)
            {
                return Fail(ex.Message);
            }
        }

        private static SaveData ToSaveData(PlayerRuntimeState state)
        {
            var data = new SaveData
            {
                CurrentStage = state.CurrentStage,
                StageProgress = state.StageProgress,
                TowerNextStageReady = state.TowerNextStageReady,
                LegionReputation = state.LegionReputation,
                ExplorationLevel = Math.Max(1, state.ExplorationLevel),
                ExplorationExperience = Math.Max(0, state.ExplorationExperience),
                CurrentAutoTowerId = string.IsNullOrWhiteSpace(state.CurrentAutoTowerId) ? "tower_origin" : state.CurrentAutoTowerId,
                Gold = state.Gold,
                Diamond = state.Diamond,
                BattlePlaybackSpeed = state.BattlePlaybackSpeed,
                RecruitWishProgress = state.RecruitWishProgress,
                RecruitWishCharacterModelId = state.RecruitWishCharacterModelId,
                CurrentChapterId = state.CurrentChapterId,
                TutorialStep = state.TutorialStep,
                TutorialFullyUnlocked = state.TutorialFullyUnlocked,
                NextCharacterInstanceIndex = state.NextCharacterInstanceIndex,
                NextInscriptionInstanceIndex = state.NextInscriptionInstanceIndex,
                Characters = state.Characters,
                Inscriptions = state.Inscriptions,
                FamilyPrestiges = state.FamilyPrestiges,
                ClaimedCodexCharacterRewards = state.ClaimedCodexCharacterRewards,
                ClaimedFamilyPrestigeRewards = state.ClaimedFamilyPrestigeRewards,
                BattleCarryovers = state.BattleCarryovers,
                TowerSubStageRewards = state.TowerSubStageRewards,
                AutoTowerProgress = state.AutoTowerProgress,
                ChapterTaskProgress = state.ChapterTaskProgress,
                ChapterWildNodeProgress = state.ChapterWildNodeProgress,
                ChapterDungeonProgress = state.ChapterDungeonProgress,
                StackableItems = state.StackableItems,
                TeamPresets = state.TeamPresets,
                EventList = state.EventList,
                EventGarrisons = state.EventGarrisons,
            };

            return data;
        }

        private static PlayerRuntimeState ToRuntimeState(SaveData data)
        {
            var state = new PlayerRuntimeState
            {
                CurrentStage = data.CurrentStage,
                StageProgress = data.StageProgress,
                TowerNextStageReady = data.TowerNextStageReady,
                LegionReputation = data.LegionReputation > 0 ? data.LegionReputation : Math.Max(1, data.AccountLevel),
                ExplorationLevel = Math.Max(1, data.ExplorationLevel),
                ExplorationExperience = Math.Max(0, data.ExplorationExperience),
                CurrentAutoTowerId = string.IsNullOrWhiteSpace(data.CurrentAutoTowerId) ? "tower_origin" : data.CurrentAutoTowerId,
                Gold = data.Gold,
                Diamond = data.Diamond,
                BattlePlaybackSpeed = NormalizeBattlePlaybackSpeed(data.BattlePlaybackSpeed),
                RecruitWishProgress = data.RecruitWishProgress,
                RecruitWishCharacterModelId = data.RecruitWishCharacterModelId,
                CurrentChapterId = string.IsNullOrWhiteSpace(data.CurrentChapterId) ? "chapter_forest_01" : data.CurrentChapterId,
                TutorialStep = data.TutorialStep,
                TutorialFullyUnlocked = data.TutorialFullyUnlocked,
                NextCharacterInstanceIndex = data.NextCharacterInstanceIndex,
                NextInscriptionInstanceIndex = data.NextInscriptionInstanceIndex,
                Characters = data.Characters ?? throw new InvalidOperationException("Save missing Characters."),
                Inscriptions = data.Inscriptions ?? new List<InscriptionInstance>(),
                FamilyPrestiges = data.FamilyPrestiges ?? new List<FamilyPrestigeState>(),
                ClaimedCodexCharacterRewards = data.ClaimedCodexCharacterRewards ?? new List<string>(),
                ClaimedFamilyPrestigeRewards = data.ClaimedFamilyPrestigeRewards ?? new List<FamilyPrestigeRewardClaimState>(),
                BattleCarryovers = data.BattleCarryovers ?? throw new InvalidOperationException("Save missing BattleCarryovers."),
                TowerSubStageRewards = data.TowerSubStageRewards ?? new List<TowerSubStageRewardState>(),
                AutoTowerProgress = data.AutoTowerProgress ?? new List<AutoTowerProgressState>(),
                ChapterTaskProgress = data.ChapterTaskProgress ?? new List<ChapterTaskProgressState>(),
                ChapterWildNodeProgress = data.ChapterWildNodeProgress ?? new List<ChapterWildNodeProgressState>(),
                ChapterDungeonProgress = data.ChapterDungeonProgress ?? new List<ChapterDungeonProgressState>(),
                StackableItems = data.StackableItems ?? new List<StackableItemState>(),
                TeamPresets = data.TeamPresets ?? new List<TeamPresetState>(),
                EventList = data.EventList ?? new EventListState(),
                EventGarrisons = data.EventGarrisons ?? new List<EventGarrisonState>(),
            };

            ValidateCharacters(state);
            return state;
        }

        private static float NormalizeBattlePlaybackSpeed(float speed)
        {
            return 1.5f;
        }

        private static void ValidateCharacters(PlayerRuntimeState state)
        {
            foreach (var character in state.Characters)
            {
                if (character == null)
                {
                    throw new InvalidOperationException("Save has empty character.");
                }

                ValidateElement(character.Element, character.InstanceId);
                ValidateProfession(character.Profession, character.InstanceId);
                ValidateRow(character.Row, character.InstanceId);
                character.EnsureInscriptionSlots();
                character.EnsureSkillLevels(0);
                CharacterSkillService.SyncPlayerGrowthToCharacterLevel(character);
            }
        }

        private static void ValidateElement(string element, string characterId)
        {
            foreach (var known in RuntimeGameRules.Elements)
            {
                if (element == known)
                {
                    return;
                }
            }

            throw new InvalidOperationException("Save has invalid character element: " + characterId + " " + element);
        }

        private static void ValidateProfession(string profession, string characterId)
        {
            foreach (var known in RuntimeGameRules.Professions)
            {
                if (profession == known)
                {
                    return;
                }
            }

            throw new InvalidOperationException("Save has invalid character profession: " + characterId + " " + profession);
        }

        private static void ValidateRow(string row, string characterId)
        {
            if (row == RuntimeGameRules.RowFront || row == RuntimeGameRules.RowBack)
            {
                return;
            }

            throw new InvalidOperationException("Save has invalid character row: " + characterId + " " + row);
        }

        private SaveResult Ok()
        {
            return new SaveResult { Success = true, Path = SavePath };
        }

        private SaveResult Fail(string reason)
        {
            return new SaveResult { Success = false, Reason = reason, Path = SavePath };
        }
    }
}

