using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildQuestPanel(RectTransform parent)
        {
            var root = CreateUiSurfacePanel(parent, "AdventureDiaryRoot", PanelColor);
            SetLayout(root, -1f, -1f, 1f, 1f);
            var layoutElement = root.gameObject.GetComponent<LayoutElement>() ?? root.gameObject.AddComponent<LayoutElement>();
            layoutElement.flexibleWidth = 1f;
            layoutElement.flexibleHeight = 1f;
            layoutElement.minHeight = 0f;
            var rootLayout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            rootLayout.padding = new RectOffset(16, 16, 16, 16);
            rootLayout.spacing = 14f;
            rootLayout.childControlWidth = true;
            rootLayout.childControlHeight = false;
            rootLayout.childForceExpandWidth = true;

            if (!IsAdventureDiaryUnlocked())
            {
                BuildQuestSummaryCard(root, Tr("TXT_UI_ADVENTURE_DIARY_LOCKED_TITLE"), Tr("TXT_UI_ADVENTURE_DIARY_LOCKED_BODY"), "fusion", false);
                return;
            }

            BuildQuestSummaryCard(root, Tr("TXT_UI_ADVENTURE_DIARY_CURRENT"), FormatAdventureDiaryCurrentGoal(), "quest", true);
            BuildQuestActionRow(root);
        }

        private void BuildQuestSummaryCard(RectTransform parent, string titleText, string bodyText, string iconKey, bool unlocked)
        {
            var card = CreateUiSurfacePanel(parent, "AdventureDiaryCurrentGoal", CardColor);
            SetLayout(card, -1f, unlocked ? 220f : 260f, 1f, 0f);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 18, 18);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(card, "AdventureDiaryHeader");
            SetLayout(header, -1f, 54f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 12f;
            headerLayout.childAlignment = TextAnchor.MiddleLeft;
            headerLayout.childControlHeight = false;
            headerLayout.childControlWidth = false;
            AddIconImage(header, iconKey, 46f);

            var title = AddText(header, titleText, 30, FontStyle.Bold, unlocked ? AccentColor : TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 50f, 1f, 0f);
            AddTextOutline(title);

            var body = AddText(card, bodyText, 24, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.lineSpacing = 1.25f;
            SetLayout(body.rectTransform, -1f, unlocked ? 92f : 126f, 1f, 0f);
            AddTextOutline(body);
        }

        private void BuildQuestActionRow(RectTransform parent)
        {
            var actions = CreateUiSurfacePanel(parent, "AdventureDiaryActions", new Color(0.170f, 0.135f, 0.100f, 0.96f));
            SetLayout(actions, -1f, 110f, 1f, 0f);
            var layout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;

            CreateUiTextButton(actions, Tr("TXT_UI_CAMP_GO_TOWER"), -1f, 74f, UiComponentButtonKind.Primary, delegate
            {
                activePanel = MainPanel.Tower;
                RefreshAll();
            });

            CreateUiTextButton(actions, Tr("TXT_UI_NAV_EXPLORATION"), -1f, 74f, UiComponentButtonKind.Secondary, delegate
            {
                activePanel = MainPanel.Exploration;
                RefreshAll();
            });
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
