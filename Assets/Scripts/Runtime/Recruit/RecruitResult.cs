using System.Collections.Generic;
using SuperTower.Runtime.Characters;

namespace SuperTower.Runtime.Recruit
{
    public sealed class RecruitResult
    {
        public bool Success;
        public string Reason;
        public int DiamondCost;
        public int DrawCount;
        public int WishProgress;
        public bool CharacterBagFull;
        public readonly List<RecruitReward> Rewards = new List<RecruitReward>();
    }

    public sealed class RecruitReward
    {
        public CharacterInstance Character;
        public string ModelId;
        public string QualityId;
        public bool IsNewCharacter;
        public bool IsWishReward;
        public int FamilyPrestige;
        public int SeasonFamilyPrestige;
        public int BonusDiamond;
    }
}
