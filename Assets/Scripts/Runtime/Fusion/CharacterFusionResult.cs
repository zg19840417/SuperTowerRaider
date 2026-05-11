using SuperTower.Runtime.Characters;

namespace SuperTower.Runtime.Fusion
{
    public sealed class CharacterFusionResult
    {
        public bool Success;
        public string Reason;
        public CharacterInstance NewCharacter;
        public string Mode;
    }
}
