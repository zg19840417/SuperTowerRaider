using System;
using System.Collections.Generic;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Events;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Save
{
    [Serializable]
    public sealed class SaveData
    {
        public int Version = 27;
        public int CurrentStage;
        public int StageProgress;
        public bool TowerNextStageReady;
        public int LegionReputation;
        public int AccountLevel;
        public int ExplorationLevel = 1;
        public int ExplorationExperience;
        public string CurrentAutoTowerId = "tower_origin";
        public int Gold;
        public int Diamond;
        public float BattlePlaybackSpeed = 1.5f;
        public int RecruitWishProgress;
        public string RecruitWishCharacterModelId;
        public string CurrentChapterId = "chapter_forest_01";
        public int TutorialStep;
        public bool TutorialFullyUnlocked;
        public int NextCharacterInstanceIndex;
        public int NextInscriptionInstanceIndex;
        public List<CharacterInstance> Characters = new List<CharacterInstance>();
        public List<InscriptionInstance> Inscriptions = new List<InscriptionInstance>();
        public List<FamilyPrestigeState> FamilyPrestiges = new List<FamilyPrestigeState>();
        public List<string> ClaimedCodexCharacterRewards = new List<string>();
        public List<FamilyPrestigeRewardClaimState> ClaimedFamilyPrestigeRewards = new List<FamilyPrestigeRewardClaimState>();
        public List<CharacterBattleCarryoverState> BattleCarryovers = new List<CharacterBattleCarryoverState>();
        public List<TowerSubStageRewardState> TowerSubStageRewards = new List<TowerSubStageRewardState>();
        public List<AutoTowerProgressState> AutoTowerProgress = new List<AutoTowerProgressState>();
        public List<ChapterTaskProgressState> ChapterTaskProgress = new List<ChapterTaskProgressState>();
        public List<ChapterWildNodeProgressState> ChapterWildNodeProgress = new List<ChapterWildNodeProgressState>();
        public List<ChapterDungeonProgressState> ChapterDungeonProgress = new List<ChapterDungeonProgressState>();
        public List<StackableItemState> StackableItems = new List<StackableItemState>();
        public List<TeamPresetState> TeamPresets = new List<TeamPresetState>();
        public EventListState EventList = new EventListState();
        public List<EventGarrisonState> EventGarrisons = new List<EventGarrisonState>();
    }
}

