using System;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Events;

namespace SuperTower.Runtime.Player
{
    [Serializable]
    public sealed class PlayerRuntimeState
    {
        public int CurrentStage = 1;
        public int StageProgress;
        public bool TowerNextStageReady;
        public int LegionReputation = 1;
        public int SeasonReputation;
        public int ExplorationLevel = 1;
        public int ExplorationExperience;
        public string CurrentAutoTowerId = "tower_origin";
        public int Gold;
        public int Diamond;
        public int Stamina = 100;
        public long LastStaminaRecoverUnixSeconds;
        public long LastTerritoryGoldCollectUnixSeconds;
        public float TerritoryGoldCollectCarry;
        public int PendingTerritoryGold;
        public int TerritoryGoldStoredSeconds;
        public float BattlePlaybackSpeed = 1f;
        public int RecruitWishProgress;
        public string RecruitWishCharacterModelId;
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
        public List<StackableItemState> StackableItems = new List<StackableItemState>();
        public List<TeamPresetState> TeamPresets = new List<TeamPresetState>();
        public List<DungeonProgressState> DungeonProgress = new List<DungeonProgressState>();
        public List<TerritoryState> Territories = new List<TerritoryState>();
        public EventListState EventList = new EventListState();
        public List<EventGarrisonState> EventGarrisons = new List<EventGarrisonState>();

        public string CreateCharacterInstanceId(string prefix = "char")
        {
            NextCharacterInstanceIndex++;
            return prefix + "_" + NextCharacterInstanceIndex.ToString("D6");
        }

        public string CreateInscriptionInstanceId(string prefix = "ins")
        {
            NextInscriptionInstanceIndex++;
            return prefix + "_" + NextInscriptionInstanceIndex.ToString("D6");
        }
    }

    [Serializable]
    public sealed class CharacterBattleCarryoverState
    {
        public string CharacterInstanceId;
        public int CurrentHp;
        public List<BattleBuffState> Buffs = new List<BattleBuffState>();
    }

    [Serializable]
    public sealed class TowerSubStageRewardState
    {
        public string TowerId;
        public int StageId;
        public int SubStageIndex;
    }

    [Serializable]
    public sealed class AutoTowerProgressState
    {
        public string TowerId;
        public int CurrentStage = 1;
        public int StageProgress;
        public int HighestClearedStage;
        public int FarmingStage = 1;
        public bool NextStageReady;
        public List<CharacterBattleCarryoverState> BattleCarryovers = new List<CharacterBattleCarryoverState>();
    }

    [Serializable]
    public sealed class StackableItemState
    {
        public string ItemId;
        public int Count;
    }

    [Serializable]
    public sealed class FamilyPrestigeState
    {
        public string FamilyId;
        public int Prestige;
        public int SeasonPrestige;
        public int Level;
    }

    [Serializable]
    public sealed class FamilyPrestigeRewardClaimState
    {
        public string FamilyId;
        public int ClaimedLevel;
    }

    [Serializable]
    public sealed class InscriptionInstance
    {
        public string InstanceId;
        public string TemplateId;
        public string FamilyId;
        public string InscriptionType;
        public string QualityId;
        public string MainStat;
        public float MainValue;
        public string MainTier;
        public string SubStat1;
        public float SubValue1;
        public string SubTier1;
        public string SubStat2;
        public float SubValue2;
        public string SubTier2;
        public string SubStat3;
        public float SubValue3;
        public string SubTier3;
        public string SubStat4;
        public float SubValue4;
        public string SubTier4;
        public string RuneRarity;
        public int UpgradeLevel;
        public int SlotNumber;
        public string BonusConditionType;
        public string BonusConditionValue;
        public string ExclusiveCharacterModelId;
        public string SpecialEffectId;
        public float SpecialEffectValue;
    }

    [Serializable]
    public sealed class TeamPresetState
    {
        public string PresetId;
        public List<TeamPresetSlotState> Slots = new List<TeamPresetSlotState>();
    }

    [Serializable]
    public sealed class TeamPresetSlotState
    {
        public string CharacterInstanceId;
        public int TeamSlot;
        public string Row;
        public int Column;
    }

    [Serializable]
    public sealed class DungeonProgressState
    {
        public string DungeonId;
        public int HighestClearedStage;
    }

    [Serializable]
    public sealed class TerritoryState
    {
        public string TerritoryId;
        public int HighestClearedFloor;
        public List<TeamPresetSlotState> GuardSlots = new List<TeamPresetSlotState>();
        public List<TeamPresetSlotState> PendingGuardSlots = new List<TeamPresetSlotState>();
        public int PendingGuardFloor;
    }
}

