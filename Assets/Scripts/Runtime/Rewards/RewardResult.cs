using System.Collections.Generic;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Player;

namespace SuperTower.Runtime.Rewards
{
    public sealed class RewardResult
    {
        public int Gold;
        public int Diamond;
        public int Exp;
        public List<InscriptionBookReward> InscriptionBooks = new List<InscriptionBookReward>();
        public List<CharacterInstance> Characters = new List<CharacterInstance>();
        public List<FamilyPrestigeReward> FamilyPrestiges = new List<FamilyPrestigeReward>();
        public bool CharacterBagFull;
        public bool InscriptionBookBagFull;
        public bool StageAdvanced;
        public bool AccountLevelUp;
        public int AccountLevelRewardItems;
    }

    public sealed class FamilyPrestigeReward
    {
        public string FamilyId;
        public int Amount;
    }

    public sealed class InscriptionBookReward
    {
        public string InscriptionBookId;
        public int Count;
    }
}

