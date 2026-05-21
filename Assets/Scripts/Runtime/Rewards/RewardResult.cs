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
        public int PermanentReputation;
        public int SeasonReputation;
        public List<StackableItemReward> StackableItems = new List<StackableItemReward>();
        public List<InscriptionReward> Inscriptions = new List<InscriptionReward>();
        public List<CharacterInstance> Characters = new List<CharacterInstance>();
        public List<FamilyPrestigeReward> FamilyPrestiges = new List<FamilyPrestigeReward>();
        public bool CharacterBagFull;
        public bool InscriptionBagFull;
        public bool StageAdvanced;
        public bool NextStageReady;
    }

    public sealed class FamilyPrestigeReward
    {
        public string FamilyId;
        public int Amount;
        public int SeasonAmount;
    }

    public sealed class InscriptionReward
    {
        public InscriptionInstance Inscription;
    }

    public sealed class StackableItemReward
    {
        public string ItemId;
        public int Count;
    }
}

