namespace SuperTower.Runtime.Inventory
{
    public sealed class InventoryOperationResult
    {
        public bool Success;
        public string Reason;
        public int GoldChanged;
        public string AppliedInscriptionBookId;
        public int SlotIndex;
        public bool ReplacedExistingInscription;
    }
}
