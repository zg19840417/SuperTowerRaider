using System;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;

namespace SuperTower.Runtime.Player
{
    [Serializable]
    public sealed class PlayerRuntimeState
    {
        public int CurrentStage = 1;
        public int StageProgress;
        public int AccountLevel = 1;
        public int Gold;
        public int Diamond;
        public int Stamina = 100;
        public long LastStaminaRecoverUnixSeconds;
        public float BattlePlaybackSpeed = 1f;
        public int RecruitWishProgress;
        public string RecruitWishCharacterModelId;
        public int NextCharacterInstanceIndex;
        public List<CharacterInstance> Characters = new List<CharacterInstance>();
        public List<InscriptionBookStack> InscriptionBookBag = new List<InscriptionBookStack>();
        public List<FamilyPrestigeState> FamilyPrestiges = new List<FamilyPrestigeState>();
        public List<string> ClaimedCodexCharacterRewards = new List<string>();
        public List<FamilyPrestigeRewardClaimState> ClaimedFamilyPrestigeRewards = new List<FamilyPrestigeRewardClaimState>();
        public List<CharacterBattleCarryoverState> BattleCarryovers = new List<CharacterBattleCarryoverState>();
        public List<TeamPresetState> TeamPresets = new List<TeamPresetState>();
        public List<DungeonProgressState> DungeonProgress = new List<DungeonProgressState>();

        public string CreateCharacterInstanceId(string prefix = "char")
        {
            NextCharacterInstanceIndex++;
            return prefix + "_" + NextCharacterInstanceIndex.ToString("D6");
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
    public sealed class FamilyPrestigeState
    {
        public string FamilyId;
        public int Prestige;
        public int Level;
    }

    [Serializable]
    public sealed class FamilyPrestigeRewardClaimState
    {
        public string FamilyId;
        public int ClaimedLevel;
    }

    [Serializable]
    public sealed class InscriptionBookStack
    {
        public string InscriptionBookId;
        public int Count;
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
}

