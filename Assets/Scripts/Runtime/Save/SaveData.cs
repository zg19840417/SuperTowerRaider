using System;
using System.Collections.Generic;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Save
{
    [Serializable]
    public sealed class SaveData
    {
        public int Version = 15;
        public int CurrentStage;
        public int StageProgress;
        public int AccountLevel;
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
    }

    [Serializable]
    public sealed class StringIntPair
    {
        public string Key;
        public int Value;
    }
}

