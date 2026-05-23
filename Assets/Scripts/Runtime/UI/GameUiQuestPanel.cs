using UnityEngine;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildQuestPanel(RectTransform parent)
        {
            AddSectionHeader(parent, Tr("TXT_UI_QUEST_TITLE"), "fusion");
            BuildEmptyCard(parent, Tr("TXT_UI_QUEST_UNAVAILABLE_TITLE"), Tr("TXT_UI_QUEST_UNAVAILABLE_BODY"), "fusion", 220f);
        }
    }
}
