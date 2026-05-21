using System;
using System.Collections.Generic;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Tower;

namespace SuperTower.Runtime.Events
{
    public sealed class EventInstance
    {
        public string EventId;
        public string NameTextId;
        public string ShortDescriptionTextId;
        public string DetailDescriptionTextId;
        public string BossDescriptionTextId;
        public string ConditionTextId;
        public string Name;
        public string ShortDescription;
        public string DetailDescription;
        public string BossDescription;
        public string Difficulty;
        public int Level;
        public int RequiredMembers;
        public int GoldPerMinute;
        public int VictoryGold;
        public string RewardQualityId;
        public string BossModelId;
        public string ConditionText;
    }

    public sealed class EventRunResult
    {
        public bool Success;
        public string Reason;
        public string EventId;
        public EventInstance Event;
        public RewardResult Rewards = new RewardResult();
        public List<TowerStageRunRecord> Records = new List<TowerStageRunRecord>();
        public List<string> TeamCharacterIds = new List<string>();
        public int ExplorationExperienceGained;
        public int ExplorationLevelBefore;
        public int ExplorationLevelAfter;
    }

    public sealed class EventClaimResult
    {
        public bool Success;
        public string Reason;
        public int Gold;
        public int InscriptionCount;
    }

    public sealed class EventGarrisonResult
    {
        public bool Success;
        public string Reason;
        public EventGarrisonState Garrison;
        public EventClaimResult ReplacedClaim;
    }

    [Serializable]
    public sealed class EventListState
    {
        public long NextRefreshUnixSeconds;
        public int RefreshIndex;
        public int ExplorationLevelAtRefresh;
        public List<EventInstanceState> Events = new List<EventInstanceState>();
    }

    [Serializable]
    public sealed class EventInstanceState
    {
        public string EventId;
        public string NameTextId;
        public string ShortDescriptionTextId;
        public string DetailDescriptionTextId;
        public string BossDescriptionTextId;
        public string ConditionTextId;
        public string Name;
        public string ShortDescription;
        public string DetailDescription;
        public string BossDescription;
        public string Difficulty;
        public int Level;
        public int RequiredMembers;
        public int GoldPerMinute;
        public int VictoryGold;
        public string RewardQualityId;
        public string BossModelId;
        public string ConditionText;
    }

    [Serializable]
    public sealed class EventGarrisonState
    {
        public string GarrisonId;
        public string EventId;
        public string EventName;
        public string Difficulty;
        public int Level;
        public int RequiredMembers;
        public int GoldPerMinute;
        public string RewardQualityId;
        public long LastCollectUnixSeconds;
        public int StoredSeconds;
        public float GoldCarry;
        public int PendingGold;
        public List<string> CharacterInstanceIds = new List<string>();
    }
}
