using System;
using UnityEngine;

namespace SuperTower.Runtime.Data
{
    [Serializable]
    public sealed class LanguageTextRecord
    {
        public string Id;
        public string ZhCN;
        public string EnUS;
    }

    [Serializable]
    public sealed class GlobalConfigRecord
    {
        public string Id;
        public string Value;
        public string ValueType;
    }

    [Serializable]
    public sealed class CharacterModelRecord
    {
        public string Id;
        public string PrefixTextId;
        public string NameTextId;
        public string DescTextId;
        public bool IsMonster;
        public string RoleType;
        public string Profession;
        public string Element;
        public string QualityId;
        public string SpriteId;
        public string DefaultRow;
        public string TemplateSkillIds;
        public string GuaranteedSkillIds;
        public string WeightId;
        public string InitRangeId;
        public string AptitudeRangeId;
        public int CodexLevel;
        public int CodexSkillLevel;
        public int CodexMaxHp;
        public int CodexMaxAtk;
        public int CodexMaxDef;
        public int CodexMaxSpd;
        public float ShadowAnchorY;
        public int ReleaseOrderId;
        public bool IsCollabFamily;
        public bool Enabled;
        public bool PlayerObtainable;
        public bool EnemyPoolEligible;
        public string RecommendedInscriptionStats;
    }

    [Serializable]
    public sealed class CharacterInitRangeRecord
    {
        public string Id;
        public int HpMin;
        public int HpMax;
        public int AtkMin;
        public int AtkMax;
        public int DefMin;
        public int DefMax;
        public int SpdMin;
        public int SpdMax;
        public int CritRateMin;
        public int CritRateMax;
        public int CritDamageMin;
        public int CritDamageMax;
        public int AccuracyMin;
        public int AccuracyMax;
        public int ResistanceMin;
        public int ResistanceMax;
    }

    [Serializable]
    public sealed class CharacterAptitudeRangeRecord
    {
        public string Id;
        public float HpAptMin;
        public float HpAptMax;
        public float AtkAptMin;
        public float AtkAptMax;
        public float DefAptMin;
        public float DefAptMax;
        public float SpdAptMin;
        public float SpdAptMax;
        public float CritRateAptMin;
        public float CritRateAptMax;
        public float CritDamageAptMin;
        public float CritDamageAptMax;
        public float AccuracyAptMin;
        public float AccuracyAptMax;
        public float ResistanceAptMin;
        public float ResistanceAptMax;
    }

    [Serializable]
    public sealed class CharacterRatingWeightRecord
    {
        public string Id;
        public string RoleType;
        public float HpWeight;
        public float AtkWeight;
        public float SpdWeight;
    }

    [Serializable]
    public sealed class CharacterExpRecord
    {
        public int Level;
        public int ExpToNext;
        public int TotalExp;
    }

    [Serializable]
    public sealed class SkillRecord
    {
        public string Id;
        public string NameTextId;
        public string DescTextId;
        public string SkillTier;
        public string SkillCategory;
        public string SkillType;
        public string TargetType;
        public float Power;
        public int FlatValue;
        public int Cooldown;
        public int Duration;
        public string BuffStat;
        public int ReleaseChance;
        public string EffectIds;
        public string IconId;
        public string EffectId;
        public bool Enabled;
        public string Tags;
        public string ExclusiveGroup;
        public string AcquireType;
        public string PowerSource;
        public float PowerLevel1;
        public float PowerLevel2;
        public float PowerLevel3;
        public int CooldownLevel1;
        public int CooldownLevel2;
        public int CooldownLevel3;
        public string Mechanics;
        public string MechanicParams;
        public string SkillVfxMotionTag;
        public string SkillVfxThemeTag;
        public string SkillVfxImpactTag;
        public string Comment;
    }

    [Serializable]
    public sealed class SkillEffectRecord
    {
        public string Id;
        public string NameTextId;
        public string EffectKind;
        public string EffectType;
        public float Value;
        public int Duration;
        public bool Enabled;
        public string DispelType;
        public bool IsMechanic;
    }

    [Serializable]
    public sealed class InscriptionBookQualityRecord
    {
        public string Id;
        public string NameTextId;
        public string Color;
        public int SellGoldBase;
        public int SortOrder;
    }

    [Serializable]
    public sealed class InscriptionBookRecord
    {
        public string Id;
        public string FamilyId;
        public string Tier;
        public string InscriptionType;
        public string NameTextId;
        public string DescTextId;
        public string QualityId;
        public string RuneRarity;
        public int SlotNumber;
        public string MainStat;
        public float MainMin;
        public float MainMax;
        public string SubStatPool;
        public int SubStatCount;
        public int SellGold;
        public string IconId;
        public bool Enabled;
    }

    [Serializable]
    public sealed class StackableItemDefinitionRecord
    {
        public string Id;
        public string NameTextId;
        public string ItemType;
        public string Element;
        public string IconId;
        public int SortOrder;
        public bool Enabled;
    }

    [Serializable]
    public sealed class RedDotRuleRecord
    {
        public string Id;
        public string AppearRule;
        public string DisappearRule;
        public string TargetControl;
        public string Scope;
        public bool Enabled;
        public string Comment;
    }

    [Serializable]
    public sealed class ChapterDefinitionRecord
    {
        public string ChapterId;
        public string NameTextId;
        public string DescTextId;
        public int LevelMin;
        public int LevelMax;
        public string UnlockType;
        public string UnlockChapterId;
        public string UnlockTaskId;
        public string VillageNodeId;
        public string MapTheme;
        public string MapAssetId;
        public int SortOrder;
        public bool Enabled;
    }

    [Serializable]
    public sealed class ChapterTaskRecord
    {
        public string TaskId;
        public string ChapterId;
        public string TitleTextId;
        public string DescTextId;
        public string TaskType;
        public string AcceptMode;
        public string ObjectiveType;
        public string ObjectiveRefId;
        public int TargetCount;
        public string RewardDropTableId;
        public string NextTaskId;
        public string RequiredTaskIds;
        public int SortOrder;
        public bool Enabled;
    }

    [Serializable]
    public sealed class ChapterMapNodeRecord
    {
        public string NodeId;
        public string ChapterId;
        public string NodeType;
        public string NameTextId;
        public string DescTextId;
        public int MapX;
        public int MapY;
        public string IconId;
        public string UnlockTaskId;
        public string RefId;
        public bool Enabled;
    }

    [Serializable]
    public sealed class ChapterWildNodeRecord
    {
        public string WildNodeId;
        public string ChapterId;
        public string NameTextId;
        public string DescTextId;
        public int RecommendedLevelMin;
        public int RecommendedLevelMax;
        public int TargetEquipmentSlot;
        public string PrimaryFamilyIds;
        public string AmbientFamilyIds;
        public string StageSetId;
        public string EnemyPoolId;
        public string BossGroupId;
        public string DropTableId;
        public float GoldMultiplier;
        public string EquipmentQualityCsv;
        public bool Enabled;
    }

    [Serializable]
    public sealed class ChapterWildEnemyPoolRecord
    {
        public string PoolId;
        public string CharacterModelId;
        public string FamilyId;
        public string PoolRole;
        public int Weight;
        public int MinLevel;
        public int MaxLevel;
        public int MinCount;
        public int MaxCount;
        public string RowPreference;
    }

    [Serializable]
    public sealed class ChapterDungeonRecord
    {
        public string DungeonId;
        public string ChapterId;
        public string NameTextId;
        public string DescTextId;
        public int RecommendedLevelMin;
        public int RecommendedLevelMax;
        public int FoodCost;
        public int FirstClearFoodCost;
        public int ProgressRequired;
        public string BossEventId;
        public string FirstClearDropTableId;
        public string RepeatDropTableId;
        public bool SweepEnabled;
        public bool Enabled;
    }

    [Serializable]
    public sealed class ChapterDungeonEventRecord
    {
        public string EventId;
        public string DungeonId;
        public string EventType;
        public string TitleTextId;
        public string DescTextId;
        public string ChoiceGroupId;
        public string EnemyPoolId;
        public string BossGroupId;
        public int ProgressValue;
        public string DropTableId;
        public int Weight;
        public bool Enabled;
    }

    [Serializable]
    public sealed class AutoTowerDefinitionRecord
    {
        public string Id;
        public string NameTextId;
        public string TowerType;
        public string Element;
        public string UnlockType;
        public string UnlockTowerId;
        public int UnlockStage;
        public int MaxStage;
        public string TeamPresetId;
        public string RuleType;
        public string RuleElement;
        public string RewardMode;
        public string StageSetId;
        public int MapNodeX;
        public int MapNodeY;
        public string IconId;
        public bool Enabled;
    }

    [Serializable]
    public sealed class TowerStageRecord
    {
        public string StageSetId;
        public int StageId;
        public string NameTextId;
        public int ProgressRequired;
        public string EnemyPoolId;
        public string BossGroupId;
        public int RoundLimit;
    }

    [Serializable]
    public sealed class TowerEnemyPoolRecord
    {
        public string PoolId;
        public string CharacterModelId;
        public int MinLevel;
        public int MaxLevel;
        public int Weight;
        public int MinCount;
        public int MaxCount;
        public string RowPreference;
    }

    [Serializable]
    public sealed class TowerPowerTargetRecord
    {
        public string StageSetId;
        public int StageId;
        public int ExpectedPlayerLevel;
        public int ExpectedMemberCount;
        public int ExpectedSkill1Level;
        public int ExpectedSkill2Level;
        public int ExpectedSkill3Level;
        public float ExpectedSkillRatingMultiplier;
        public int ExpectedUnlockedInscriptionSlots;
        public int ExpectedInscriptionCount;
        public string ExpectedInscriptionQuality;
        public float ExpectedInscriptionRatingMultiplier;
        public int ExpectedFamilyPrestigeLevel;
        public float ExpectedFamilyPrestigeRatingMultiplier;
        public float ExpectedMemberPower;
        public float ExpectedTeamPower;
        public float MonsterPowerRatio;
        public float ElitePowerRatio;
        public float BossPowerRatio;
        public float MonsterRequiredTeamPower;
        public float EliteRequiredTeamPower;
        public float BossRequiredTeamPower;
    }

    [Serializable]
    public sealed class TowerSubStageRecord
    {
        public string StageSetId;
        public int StageId;
        public int SubStageIndex;
        public string EncounterType;
        public int EnemyLevel;
        public float EnemyHpMultiplier;
        public float EnemyAtkMultiplier;
        public string EnemyGroupId;
        public string DropTableId;
    }

    [Serializable]
    public sealed class TowerBossCharacterRewardRecord
    {
        public string StageSetId;
        public int StageId;
        public string CharacterModelId;
    }

    [Serializable]
    public sealed class BossGroupRecord
    {
        public string GroupId;
        public int SlotIndex;
        public string CharacterModelId;
        public int Level;
        public string Row;
        public int Column;
        public float StatMultiplier;
        public string SkillOverride;
    }

    [Serializable]
    public sealed class DropTableRecord
    {
        public string DropTableId;
        public string DropItemId;
        public string DropType;
        public string RefId;
        public int Weight;
        public int MinCount;
        public int MaxCount;
        public string QualityId;
        public int StageMin;
        public int StageMax;
    }

    [Serializable]
    public sealed class FixedEnemyGroupRecord
    {
        public string GroupId;
        public int SlotIndex;
        public string CharacterModelId;
        public string Row;
        public int Column;
        public string EnemyType;
        public float HpMultiplier;
        public float AtkMultiplier;
        public string SkillOverride;
        public string MechanicIconIds;
    }

    [Serializable]
    public sealed class InitialPlayerDataRecord
    {
        public string Id;
        public string DataType;
        public string RefId;
        public int Count;
        public int Level;
        public int TeamSlot;
        public string Row;
        public int Column;
    }

    [Serializable]
    public sealed class GameDataJsonFiles
    {
        public TextAsset LanguageText;
        public TextAsset GlobalConfig;
        public TextAsset CharacterModel;
        public TextAsset CharacterInitRange;
        public TextAsset CharacterAptitudeRange;
        public TextAsset CharacterRatingWeight;
        public TextAsset CharacterExp;
        public TextAsset Skill;
        public TextAsset SkillEffect;
        public TextAsset InscriptionBookQuality;
        public TextAsset InscriptionBook;
        public TextAsset StackableItemDefinition;
        public TextAsset RedDotRule;
        public TextAsset ChapterDefinition;
        public TextAsset ChapterTask;
        public TextAsset ChapterMapNode;
        public TextAsset ChapterWildNode;
        public TextAsset ChapterWildEnemyPool;
        public TextAsset ChapterDungeon;
        public TextAsset ChapterDungeonEvent;
        public TextAsset AutoTowerDefinition;
        public TextAsset TowerStage;
        public TextAsset TowerPowerTarget;
        public TextAsset TowerSubStage;
        public TextAsset TowerBossCharacterReward;
        public TextAsset TowerEnemyPool;
        public TextAsset BossGroup;
        public TextAsset FixedEnemyGroup;
        public TextAsset DropTable;
        public TextAsset InitialPlayerData;
    }
}

