using System;
using System.Collections.Generic;
using SuperTower.Runtime.Characters;

namespace SuperTower.Runtime.Battle
{
    public enum BattleSide
    {
        Player,
        Enemy
    }

    public enum BattleResultStatus
    {
        PlayerWin,
        EnemyWin,
        RoundLimitReached
    }

    public sealed class BattleOptions
    {
        public int RoundLimit = 20;
        public int RandomSeed;
        public bool IsPvp;
        public Dictionary<string, int> InitialPlayerHpByCharacterId = new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, List<BattleBuffState>> InitialPlayerBuffsByCharacterId = new Dictionary<string, List<BattleBuffState>>(StringComparer.Ordinal);
        public Dictionary<string, int> TagChanceBonusByTag = new Dictionary<string, int>(StringComparer.Ordinal);
    }

    public sealed class BattleResult
    {
        public BattleResultStatus Status;
        public int Rounds;
        public string EncounterType;
        public List<BattleUnitStateLog> InitialUnits = new List<BattleUnitStateLog>();
        public List<BattleUnitStateLog> FinalUnits = new List<BattleUnitStateLog>();
        public List<BattleSkillCooldownLog> FinalSkillCooldowns = new List<BattleSkillCooldownLog>();
        public List<BattleActionLog> Logs = new List<BattleActionLog>();
    }

    public sealed class BattleSkillCooldownLog
    {
        public string UnitId;
        public string SkillId;
        public int RemainingRounds;
    }

    public sealed class BattleUnitStateLog
    {
        public string UnitId;
        public BattleSide Side;
        public string EnemyType;
        public string Row;
        public int Column;
        public int MaxHp;
        public int CurrentHp;
        public int Atk;
        public int Def;
        public int Spd;
        public float ActionGaugeRatio;
        public List<BattleBuffState> Buffs = new List<BattleBuffState>();
    }

    [Serializable]
    public sealed class BattleBuffState
    {
        public string SourceSkillId;
        public string EffectId;
        public string EffectKind;
        public string EffectType;
        public string Stat;
        public float Value;
        public int RemainingRounds;
        public int StackCount;
    }

    public sealed class BattleActionLog
    {
        public int Round;
        public string ActorId;
        public string SkillId;
        public string ActionType;
        public List<string> TargetIds = new List<string>();
        public List<string> AssistActorIds = new List<string>();
        public List<BattleTargetChangeLog> TargetChanges = new List<BattleTargetChangeLog>();
        public List<BattleActionGaugeLog> GaugeStates = new List<BattleActionGaugeLog>();
        public int Value;
    }

    public sealed class BattleActionGaugeLog
    {
        public string UnitId;
        public float Ratio;
    }

    public sealed class BattleTargetChangeLog
    {
        public string TargetId;
        public int BeforeHp;
        public int AfterHp;
        public int MaxHp;
        public int Value;
        public int DisplayValue;
        public string DisplaySkillId;
        public string DisplayEffectId;
        public string DisplayTextId;
        public string DisplayKind;
        public string DisplayEvent;
        public int DisplayDuration;
        public int DisplayStacks;
        public string DisplayText;
    }

    public sealed class BattleTeam
    {
        public BattleSide Side;
        public List<CharacterInstance> Members = new List<CharacterInstance>();
    }
}
