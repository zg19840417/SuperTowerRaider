namespace SuperTower.Runtime.Territory
{
    public sealed class TerritoryClaimResult
    {
        public bool Success;
        public string TerritoryId;
        public string Reason;
        public int ClearedFloor;
        public int NextFloor;
        public int AdmissionPowerRequired;
        public int TeamPower;
        public int LegionReputationGained;
        public int TotalLegionReputation;
        public int SeasonReputationGained;
        public int TotalSeasonReputation;
        public bool FirstClear;
        public bool RepeatChallenge;
        public int StaminaCost;
        public string InscriptionInstanceId;
        public bool GuardChanged;
        public bool PendingGuardChoice;
    }
}
