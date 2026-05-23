using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildQuestPanel(RectTransform parent)
        {
            AddSectionHeader(parent, Tr("TXT_UI_ADVENTURE_DIARY_TITLE"), "fusion");
            if (!IsAdventureDiaryUnlocked())
            {
                BuildEmptyCard(parent, Tr("TXT_UI_ADVENTURE_DIARY_LOCKED_TITLE"), Tr("TXT_UI_ADVENTURE_DIARY_LOCKED_BODY"), "fusion", 220f);
                return;
            }

            var card = CreatePanel(parent, "AdventureDiaryCurrentGoal", EmptyCardColor);
            ApplyBattleCardShape(card, EmptyCardColor);
            SetLayout(card, -1f, 190f, 1f, 0f);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 18, 18);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = AddText(card, Tr("TXT_UI_ADVENTURE_DIARY_CURRENT"), 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 34f, 1f, 0f);
            AddTextOutline(title);

            var body = AddText(card, FormatAdventureDiaryCurrentGoal(), 22, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.lineSpacing = 1.25f;
            SetLayout(body.rectTransform, -1f, 82f, 1f, 0f);
            AddTextOutline(body);
        }

        private bool IsAdventureDiaryUnlocked()
        {
            if (runtime == null || runtime.State == null)
            {
                return false;
            }

            return IsTutorialFullyUnlocked()
                || runtime.State.TutorialStep >= 39
                || runtime.State.CurrentStage >= 7;
        }

        private string FormatAdventureDiaryCurrentGoal()
        {
            var stage = runtime == null || runtime.State == null ? 1 : Mathf.Max(1, runtime.State.CurrentStage);
            return string.Format(Tr("TXT_UI_ADVENTURE_DIARY_STAGE_BODY"), stage);
        }
    }
}
