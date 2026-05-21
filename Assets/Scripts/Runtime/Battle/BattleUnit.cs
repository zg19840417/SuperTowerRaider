using System.Collections.Generic;
using SuperTower.Runtime.Characters;

namespace SuperTower.Runtime.Battle
{
    public sealed class BattleUnit
    {
        public string UnitId;
        public CharacterInstance Character;
        public BattleSide Side;
        public CharacterStats BaseFinalStats;
        public CharacterStats BaseLevelStats;
        public int CurrentHp;
        public float ActionGauge;
        public Dictionary<string, int> Cooldowns = new Dictionary<string, int>();
        public Dictionary<string, float> InscriptionResonanceBonuses = new Dictionary<string, float>();
        public Dictionary<string, int> TagSuppressActions = new Dictionary<string, int>();
        public List<BattleBuff> Buffs = new List<BattleBuff>();
        public bool InscriptionEndureOnFatalUsed;
        public bool InscriptionDebuffResistDamageTriggeredThisAction;
        public int GhostReviveRounds;
        public float GhostReviveHpRatio;
        public bool GhostReviveBlocked;
        public bool BossPhaseTriggered;
        public bool IsAlive
        {
            get { return CurrentHp > 0; }
        }
    }

    public sealed class BattleBuff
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
}
