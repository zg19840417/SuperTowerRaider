using SuperTower.Runtime.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private const float CampContentAreaTopRatio = 0.56f;
        private static readonly Color CampTowerPanelColor = new Color(0.210f, 0.180f, 0.150f, 0.96f);

        private void BuildCampPanel(RectTransform parent)
        {
            var root = CreateUiSurfacePanel(parent, "CampRoot", PanelColor);
            SetLayout(root, -1f, -1f, 1f, 1f);
            Stretch(root);
            var rootLayout = root.gameObject.GetComponent<LayoutElement>() ?? root.gameObject.AddComponent<LayoutElement>();
            rootLayout.flexibleWidth = 1f;
            rootLayout.flexibleHeight = 1f;
            rootLayout.minHeight = 0f;

            var topArea = CreateContainer(root, "CampTopArea");
            topArea.anchorMin = new Vector2(0f, CampContentAreaTopRatio);
            topArea.anchorMax = Vector2.one;
            topArea.offsetMin = new Vector2(0f, 1f);
            topArea.offsetMax = Vector2.zero;

            var bottomArea = CreateContainer(root, "CampBottomArea");
            bottomArea.anchorMin = Vector2.zero;
            bottomArea.anchorMax = new Vector2(1f, CampContentAreaTopRatio);
            bottomArea.offsetMin = Vector2.zero;
            bottomArea.offsetMax = new Vector2(0f, -1f);

            BuildCampTopSection(topArea);
            BuildCampBottomSection(bottomArea);
        }

        private void BuildCampTopSection(RectTransform parent)
        {
            var panel = CreateUiSurfacePanel(parent, "CampTowerStatus", CampTowerPanelColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            Stretch(panel);
            var panelImage = panel.GetComponent<Image>();
            var chapterArt = LoadChapterForestMapSprite();
            if (chapterArt != null)
            {
                panelImage.sprite = chapterArt;
                panelImage.type = Image.Type.Simple;
                panelImage.preserveAspect = true;
                panelImage.color = new Color(0.90f, 0.82f, 0.68f, 1f);
            }

            var shade = CreatePanel(panel, "CampTowerStatusShade", new Color(0.035f, 0.028f, 0.022f, 0.48f));
            Stretch(shade);
            shade.GetComponent<Image>().raycastTarget = false;

            var stage = runtime.GetCurrentAutoTowerStage();
            BuildCampStagePreview(panel, stage);
        }

        private void BuildCampStagePreview(RectTransform parent, TowerStageRecord stage)
        {
            var plate = CreateUiSurfacePanel(parent, "CampStageSummary", new Color(0.090f, 0.060f, 0.035f, 0.86f));
            plate.anchorMin = new Vector2(0.04f, 0.11f);
            plate.anchorMax = new Vector2(0.96f, 0.48f);
            plate.offsetMin = Vector2.zero;
            plate.offsetMax = Vector2.zero;

            var layout = plate.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 12, 12);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;

            var stageLabel = AddText(plate, Tr("TXT_UI_CAMP_STAGE_LABEL"), 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            SetLayout(stageLabel.rectTransform, -1f, 34f, 1f, 0f);
            AddTextOutline(stageLabel);

            var towerName = ResolveCampStageName(stage);
            var title = AddText(plate, towerName, 42, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 56f, 1f, 0f);
            AddTextOutline(title);

            var progress = GetTowerStageProgressText(stage);
            if (!string.IsNullOrWhiteSpace(progress))
            {
                var progressText = AddText(plate, progress, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
                SetLayout(progressText.rectTransform, -1f, 36f, 1f, 0f);
                AddTextOutline(progressText);
            }

            var hint = AddText(parent, Tr("TXT_UI_CAMP_NAV_HINT"), 22, FontStyle.Bold, MutedTextColor, TextAnchor.LowerRight);
            SetLayout(hint.rectTransform, -1f, 50f, 1f, 0f);
            SetOffset(hint.rectTransform, 24f, 8f, -24f, 0f);
            AddTextOutline(hint);
        }

        private void BuildCampBottomSection(RectTransform parent)
        {
            var panel = CreateUiSurfacePanel(parent, "CampInfoPanel", CardColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            Stretch(panel);

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 16, 16);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var gold = runtime == null ? "0" : GameUiDisplayRules.FormatLargeNumber(runtime.State.Gold);
            BuildCampInfoRow(panel, "gold", Tr("TXT_UI_CAMP_GOLD"), gold);
            BuildCampInfoRow(panel, "tower", Tr("TXT_UI_CAMP_CHAPTER"), GetCampChapterText());
            BuildCampInfoRow(panel, "team", Tr("TXT_UI_CAMP_CHARACTERS"), GetCampCharacterCount());

            var actions = CreateContainer(panel, "CampActions");
            SetLayout(actions, -1f, 80f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 12f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;

            CreateUiTextButton(actions, Tr("TXT_UI_CAMP_GO_TOWER"), -1f, 68f, UiComponentButtonKind.Primary, delegate
            {
                activePanel = MainPanel.Tower;
                RefreshAll();
            });

            CreateUiTextButton(actions, Tr("TXT_UI_NAV_RECRUIT"), -1f, 68f, UiComponentButtonKind.Secondary, delegate
            {
                activePanel = MainPanel.Recruit;
                RefreshAll();
            });

            CreateUiTextButton(actions, Tr("TXT_UI_NAV_EXPLORATION"), -1f, 68f, UiComponentButtonKind.Secondary, delegate
            {
                activePanel = MainPanel.Exploration;
                RefreshAll();
            });
        }

        private void BuildCampInfoRow(RectTransform parent, string iconKey, string label, string value)
        {
            var row = CreateContainer(parent, "CampInfoRow_" + label);
            SetLayout(row, -1f, 56f, 1f, 0f);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(8, 8, 4, 4);
            rowLayout.spacing = 12f;
            rowLayout.childAlignment = TextAnchor.MiddleLeft;
            rowLayout.childControlHeight = true;
            rowLayout.childControlWidth = false;

            AddIconImage(row, iconKey, 40f);
            var labelText = AddText(row, label, 26, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            SetLayout(labelText.rectTransform, 200f, 48f, 0f, 0f);

            var valueText = AddText(row, value, 26, FontStyle.Bold, TextColor, TextAnchor.MiddleRight);
            SetLayout(valueText.rectTransform, -1f, 48f, 1f, 0f);
        }

        private string GetTowerStageProgressText(TowerStageRecord stage)
        {
            if (runtime == null || runtime.State == null || runtime.AutoTowers == null)
            {
                return string.Empty;
            }

            var maxStage = runtime.AutoTowers.GetCurrentTower(runtime.State).MaxStage;
            return Tr("TXT_UI_CAMP_PROGRESS", runtime.State.CurrentStage, maxStage);
        }

        private string GetCampChapterText()
        {
            if (runtime == null || runtime.State == null)
            {
                return "1-1";
            }

            var stage = runtime.GetCurrentAutoTowerStage();
            if (stage != null)
            {
                return stage.StageSetId + "-" + stage.StageId;
            }

            return runtime.State.CurrentStage + Tr("TXT_UI_CAMP_STAGE_SUFFIX");
        }

        private string GetCampCharacterCount()
        {
            if (runtime == null || runtime.State == null || runtime.State.Characters == null)
            {
                return "0";
            }

            return runtime.State.Characters.Count.ToString();
        }

        private string ResolveCampStageName(TowerStageRecord stage)
        {
            if (stage == null)
            {
                return Tr("TXT_UI_CAMP_DEFAULT_NAME");
            }

            if (!string.IsNullOrWhiteSpace(stage.NameTextId) && runtime != null && runtime.Language != null)
            {
                return runtime.Language.Get(stage.NameTextId);
            }

            return Tr("TXT_UI_CAMP_DEFAULT_NAME");
        }
    }
}
