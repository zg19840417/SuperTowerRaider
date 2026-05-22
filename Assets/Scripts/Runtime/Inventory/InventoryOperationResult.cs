namespace SuperTower.Runtime.Inventory
{
    public sealed class InventoryOperationResult
    {
        public bool Success;
        public string Reason;
        public int GoldChanged;
        public string AppliedInscriptionInstanceId;
        public int SlotIndex;
        public bool ReplacedExistingInscription;
        public string FragmentItemId;
        public int FragmentChanged;
        public int UpgradeLevel;
    }
}
