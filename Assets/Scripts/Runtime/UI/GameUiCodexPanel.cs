using System;
using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private sealed class CodexFamilyGroup
        {
            public string FamilyId;
            public int ReleaseOrderId = int.MaxValue;
            public int OwnedCount;
            public int Prestige;
            public int SeasonPrestige;
            public int PrestigeLevel;
            public readonly List<CharacterModelRecord> Models = new List<CharacterModelRecord>();
        }

        private void ShowCodexModal()
        {
            if (modalLayer != null)
            {
                CloseModalLayer();
            }

            activePanel = MainPanel.Codex;
            RequestRefreshAll();
        }

        private void BuildCodexPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "CodexPanel", PanelColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(
                (int)CodexPanelPaddingHorizontal,
                (int)CodexPanelPaddingHorizontal,
                12,
                12);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(panel, "CodexHeader");
            SetLayout(header, -1f, 64f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, "team", 50f);
            var title = AddText(header, BuildCodexTitle(), 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 60f, 1f, 0f);
            CreateTextButton(
                header,
                Tr("TXT_UI_CODEX_FAMILY_MODE"),
                150f,
                58f,
                selectedCodexFamilyMode ? AccentColor : CardColor,
                delegate
                {
                    selectedCodexFamilyMode = !selectedCodexFamilyMode;
                    if (selectedCodexFamilyMode)
                    {
                        selectedCodexMonsters = false;
                    }

                    ResetCodexScrollPosition();
                    ShowCodexModal();
                });
            if (!selectedCodexFamilyMode)
            {
                CreateTextButton(header, "筛选", 120f, 58f, CardColor, ShowCodexFilterModal);
            }
            CreateTextButton(header, "×", 58f, 58f, AccentColor, delegate
            {
                activePanel = MainPanel.Tower;
                RequestRefreshAll();
            });

            var models = new List<CharacterModelRecord>(runtime.Store.CharacterModels);
            models.Sort(CompareCodexModels);
            var filteredModels = new List<CharacterModelRecord>();
            foreach (var model in models)
            {
                if (!model.Enabled)
                {
                    continue;
                }

                if (selectedCodexFamilyMode)
                {
                    if (model.IsMonster || !model.PlayerObtainable || !FamilyPrestigeService.IsPrestigeQuality(model.QualityId))
                    {
                        continue;
                    }
                }
                else
                {
                    if (!selectedCodexMonsters && !model.PlayerObtainable)
                    {
                        continue;
                    }

                    if (model.IsMonster != selectedCodexMonsters || model.Element != selectedCodexElement)
                    {
                        continue;
                    }

                    if (selectedCodexProfession != "All" && model.Profession != selectedCodexProfession)
                    {
                        continue;
                    }
                }

                if (selectedCodexFamilyMode && string.IsNullOrWhiteSpace(FamilyPrestigeService.GetFamilyId(model.Id)))
                {
                    continue;
                }

                filteredModels.Add(model);
            }

            var content = CreateCodexSectionList(panel, "CodexList");
            if (filteredModels.Count == 0)
            {
                BuildEmptyCard(content, "暂无模板", "切换筛选", "team", 220f);
                return;
            }

            if (selectedCodexFamilyMode)
            {
                BuildCodexFamilySections(content, filteredModels);
            }
            else
            {
                BuildCodexQualitySections(content, filteredModels);
            }
        }

        private static int CompareCodexModels(CharacterModelRecord left, CharacterModelRecord right)
        {
            return GameUiCodexRules.CompareModels(left, right);
        }

        private static string[] GetCodexQualitySections(bool monsters)
        {
            return GameUiCodexRules.GetQualitySections(monsters);
        }

        private static int GetCodexElementSortOrder(string element)
        {
            return GameUiDisplayRules.GetElementSortOrder(element);
        }

        private static int CompareCodexModelsByFamilyElement(CharacterModelRecord left, CharacterModelRecord right)
        {
            return GameUiCodexRules.CompareModelsByFamilyElement(left, right);
        }

        private void ShowCodexFilterModal()
        {
            if (modalLayer == null)
            {
                return;
            }

            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "CodexFilterMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(ShowCodexModal);

            var panel = CreatePanel(modalLayer, "CodexFilterPanel", PanelColor);
            panel.anchorMin = new Vector2(0.08f, 0.44f);
            panel.anchorMax = new Vector2(0.92f, 0.78f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(panel, "CodexFilterHeader");
            SetLayout(header, -1f, 64f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, "settings", 48f);
            var title = AddText(header, "筛选", 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 60f, 1f, 0f);
            CreateTextButton(header, "应用", 96f, 58f, AccentColor, ShowCodexModal);

            BuildCodexTypeTabs(panel);
            BuildCodexElementTabs(panel);
            BuildCodexProfessionTabs(panel);
        }

        private string BuildCodexTitle()
        {
            if (selectedCodexFamilyMode)
            {
                return "人物图鉴 · " + Tr("TXT_UI_CODEX_FAMILY_MODE");
            }

            return (selectedCodexMonsters ? "怪物图鉴" : "人物图鉴")
                + " · "
                + ElementDisplayName(selectedCodexElement)
                + " · "
                + (selectedCodexProfession == "All" ? "全部" : ProfessionDisplayName(selectedCodexProfession));
        }

        private void BuildCodexTypeTabs(RectTransform parent)
        {
            var row = CreateContainer(parent, "CodexTypeTabs");
            SetLayout(row, -1f, 70f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;

            CreateCompactTextButton(
                row,
                "角色",
                160f,
                64f,
                selectedCodexMonsters ? CardColor : AccentColor,
                delegate
                {
                        selectedCodexMonsters = false;
                        ResetCodexScrollPosition();
                        ShowCodexFilterModal();
                    });

            CreateCompactTextButton(
                row,
                "怪物",
                160f,
                64f,
                selectedCodexMonsters ? AccentColor : CardColor,
                delegate
                {
                        selectedCodexMonsters = true;
                        ResetCodexScrollPosition();
                        ShowCodexFilterModal();
                    });
        }

        private void BuildCodexElementTabs(RectTransform parent)
        {
            var row = CreateContainer(parent, "ElementTabs");
            SetLayout(row, -1f, 70f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;

            foreach (var element in CodexElements)
            {
                var captured = element;
                CreateCompactTextButton(
                    row,
                    ElementDisplayName(element),
                    86f,
                    64f,
                    selectedCodexElement == element ? AccentColor : CardColor,
                    delegate
                    {
                        selectedCodexElement = captured;
                        ResetCodexScrollPosition();
                        ShowCodexFilterModal();
                    });
            }
        }

        private void BuildCodexProfessionTabs(RectTransform parent)
        {
            var row = CreateContainer(parent, "ProfessionTabs");
            SetLayout(row, -1f, 70f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;

            foreach (var profession in CodexProfessions)
            {
                var captured = profession;
                CreateCompactTextButton(
                    row,
                    profession == "All" ? "全部" : ProfessionDisplayName(profession),
                    110f,
                    64f,
                    selectedCodexProfession == profession ? AccentColor : CardColor,
                    delegate
                    {
                        selectedCodexProfession = captured;
                        ResetCodexScrollPosition();
                        ShowCodexFilterModal();
                    });
            }
        }

        private void BuildCodexQualitySections(RectTransform parent, List<CharacterModelRecord> models)
        {
            var sections = GetCodexQualitySections(selectedCodexMonsters);
            foreach (var qualityId in sections)
            {
                var sectionModels = new List<CharacterModelRecord>();
                foreach (var model in models)
                {
                    if (string.Equals(model.QualityId, qualityId, StringComparison.OrdinalIgnoreCase))
                    {
                        sectionModels.Add(model);
                    }
                }

                if (sectionModels.Count == 0)
                {
                    continue;
                }

                BuildCodexQualityHeader(parent, qualityId, sectionModels);
                var grid = CreateCodexSectionGrid(parent, "Codex" + qualityId + "Grid");
                foreach (var model in sectionModels)
                {
                    BuildCodexCharacterCard(grid, model);
                }
            }
        }

        private void BuildCodexFamilySections(RectTransform parent, List<CharacterModelRecord> models)
        {
            var groups = BuildCodexFamilyGroups(models);
            foreach (var group in groups)
            {
                if (group == null || group.Models.Count == 0)
                {
                    continue;
                }

                group.Models.Sort(CompareCodexModelsByFamilyElement);
                BuildCodexFamilyHeader(parent, group);
                var grid = CreateCodexSectionGrid(parent, "CodexFamily" + group.FamilyId + "Grid");
                foreach (var model in group.Models)
                {
                    BuildCodexCharacterCard(grid, model);
                }
            }
        }

        private List<CodexFamilyGroup> BuildCodexFamilyGroups(List<CharacterModelRecord> models)
        {
            var byFamily = new Dictionary<string, CodexFamilyGroup>(StringComparer.Ordinal);
            foreach (var model in models)
            {
                if (model == null)
                {
                    continue;
                }

                var familyId = FamilyPrestigeService.GetFamilyId(model.Id);
                if (string.IsNullOrWhiteSpace(familyId) || !FamilyPrestigeService.IsPrestigeQuality(model.QualityId))
                {
                    continue;
                }

                if (!byFamily.TryGetValue(familyId, out var group))
                {
                    group = new CodexFamilyGroup { FamilyId = familyId };
                    byFamily.Add(familyId, group);
                }

                group.Models.Add(model);
                if (IsCodexModelOwned(model.Id))
                {
                    group.OwnedCount++;
                }

                if (model.ReleaseOrderId > 0 && model.ReleaseOrderId < group.ReleaseOrderId)
                {
                    group.ReleaseOrderId = model.ReleaseOrderId;
                }
            }

            var groups = new List<CodexFamilyGroup>(byFamily.Values);
            foreach (var group in groups)
            {
                group.Prestige = FamilyPrestigeService.GetPrestige(runtime.State, group.FamilyId);
                group.SeasonPrestige = FamilyPrestigeService.GetSeasonPrestige(runtime.State, group.FamilyId);
                group.PrestigeLevel = FamilyPrestigeService.GetLevel(runtime.State, group.FamilyId);
            }

            groups.Sort(CompareCodexFamilyGroups);
            return groups;
        }

        private int CompareCodexFamilyGroups(CodexFamilyGroup left, CodexFamilyGroup right)
        {
            var ownedOrder = (right == null ? 0 : right.OwnedCount)
                .CompareTo(left == null ? 0 : left.OwnedCount);
            if (ownedOrder != 0)
            {
                return ownedOrder;
            }

            var prestigeOrder = (right == null ? 0 : right.Prestige)
                .CompareTo(left == null ? 0 : left.Prestige);
            if (prestigeOrder != 0)
            {
                return prestigeOrder;
            }

            var releaseOrder = (left == null ? int.MaxValue : left.ReleaseOrderId)
                .CompareTo(right == null ? int.MaxValue : right.ReleaseOrderId);
            if (releaseOrder != 0)
            {
                return releaseOrder;
            }

            return string.Compare(
                left == null ? "" : GetCodexFamilyDisplayName(left),
                right == null ? "" : GetCodexFamilyDisplayName(right),
                StringComparison.Ordinal);
        }

        private string GetCodexFamilyDisplayName(CodexFamilyGroup group)
        {
            if (group == null || group.Models.Count == 0)
            {
                return "";
            }

            CharacterModelRecord displayModel = null;
            foreach (var model in group.Models)
            {
                if (model == null)
                {
                    continue;
                }

                if (displayModel == null
                    || GetCodexElementSortOrder(model.Element) < GetCodexElementSortOrder(displayModel.Element))
                {
                    displayModel = model;
                }
            }

            var name = displayModel == null ? "" : runtime.Language.Get(displayModel.NameTextId);
            if (string.IsNullOrWhiteSpace(name))
            {
                name = GetModelCardDisplayName(displayModel);
            }

            name = StripElementPrefix(name);
            return string.IsNullOrWhiteSpace(name) ? group.FamilyId : name;
        }

        private void BuildCodexFamilyHeader(RectTransform parent, CodexFamilyGroup group)
        {
            var levelText = group.PrestigeLevel >= FamilyPrestigeService.MaxLevel
                ? "Max"
                : group.PrestigeLevel.ToString();
            var cost = FamilyPrestigeService.GetNextLevelCost(group.PrestigeLevel);
            BuildCodexFamilyPrestigeRow(parent, group, levelText, cost);
        }

        private void BuildCodexFamilyPrestigeRow(RectTransform parent, CodexFamilyGroup group, string levelText, int cost)
        {
            var rowColor = new Color(0.115f, 0.083f, 0.044f, 1f);
            var row = CreatePanel(parent, "CodexFamilyPrestigeRow", rowColor);
            SetLayout(row, -1f, 84f, 1f, 0f);
            ApplyBattleCardShape(row, rowColor);
            var rowImage = row.GetComponent<Image>();
            rowImage.sprite = GetBattleCardBorderSprite();
            rowImage.type = Image.Type.Sliced;
            rowImage.color = rowColor;
            rowImage.raycastTarget = false;
            BuildCodexFamilyHeaderBackdrop(row);

            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(18, 18, 12, 12);
            rowLayout.spacing = 10f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;

            BuildCodexFamilyNamePlate(row, GetCodexFamilyDisplayName(group));
            BuildCodexFamilyPrestigeProgress(row, group, cost, levelText);

            var canUpgrade = group.PrestigeLevel < FamilyPrestigeService.MaxLevel && group.Prestige >= cost;
            if (canUpgrade)
            {
                var button = CreateCompactTextButton(row, "升级", 88f, 50f, AccentColor, delegate
                {
                    var result = runtime.UpgradeFamilyPrestige(group.FamilyId);
                    AddLog(result.Success ? "家族之力 Lv." + result.NewLevel : result.Reason, false);
                    if (result.Success)
                    {
                        SaveGameSilently();
                    }

                    ShowCodexModal();
                });
                var buttonRect = button.GetComponent<RectTransform>();
                SetLayout(buttonRect, 88f, 50f, 0f, 0f);
                var buttonImage = button.GetComponent<Image>();
                buttonImage.sprite = GetBattleCardBorderSprite();
                buttonImage.type = Image.Type.Sliced;
                buttonImage.color = new Color(0.90f, 0.58f, 0.16f, 1f);
            }

            BuildCodexFamilyEffectBadge(row, group.PrestigeLevel);
        }

        private void BuildCodexFamilyHeaderBackdrop(RectTransform parent)
        {
            var top = CreatePanel(parent, "CodexFamilyHeaderTopSheen", new Color(0.95f, 0.70f, 0.28f, 0.10f));
            top.anchorMin = new Vector2(0.02f, 0.62f);
            top.anchorMax = new Vector2(0.98f, 0.96f);
            top.offsetMin = Vector2.zero;
            top.offsetMax = Vector2.zero;
            var topLayout = top.gameObject.AddComponent<LayoutElement>();
            topLayout.ignoreLayout = true;
            top.GetComponent<Image>().raycastTarget = false;

            var bottom = CreatePanel(parent, "CodexFamilyHeaderBottomShade", new Color(0.02f, 0.012f, 0.006f, 0.30f));
            bottom.anchorMin = new Vector2(0.02f, 0.08f);
            bottom.anchorMax = new Vector2(0.98f, 0.38f);
            bottom.offsetMin = Vector2.zero;
            bottom.offsetMax = Vector2.zero;
            var bottomLayout = bottom.gameObject.AddComponent<LayoutElement>();
            bottomLayout.ignoreLayout = true;
            bottom.GetComponent<Image>().raycastTarget = false;

            var line = CreatePanel(parent, "CodexFamilyHeaderGoldLine", new Color(0.92f, 0.63f, 0.20f, 0.78f));
            line.anchorMin = new Vector2(0.025f, 0.08f);
            line.anchorMax = new Vector2(0.975f, 0.08f);
            line.pivot = new Vector2(0.5f, 0.5f);
            line.sizeDelta = new Vector2(0f, 3f);
            line.anchoredPosition = Vector2.zero;
            var lineLayout = line.gameObject.AddComponent<LayoutElement>();
            lineLayout.ignoreLayout = true;
            line.GetComponent<Image>().raycastTarget = false;

            top.SetAsFirstSibling();
            bottom.SetAsFirstSibling();
            line.SetAsLastSibling();
        }

        private void BuildCodexFamilyNamePlate(RectTransform parent, string familyName)
        {
            var color = new Color(0.18f, 0.12f, 0.058f, 1f);
            var plate = CreatePanel(parent, "CodexFamilyNamePlate", color);
            SetLayout(plate, 208f, 56f, 0f, 0f);
            ApplyBattleCardShape(plate, color);
            var image = plate.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;

            var accent = CreatePanel(plate, "CodexFamilyNameAccent", AccentColor);
            accent.anchorMin = new Vector2(0f, 0.16f);
            accent.anchorMax = new Vector2(0f, 0.84f);
            accent.pivot = new Vector2(0f, 0.5f);
            accent.sizeDelta = new Vector2(5f, 0f);
            accent.anchoredPosition = new Vector2(8f, 0f);
            accent.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            accent.GetComponent<Image>().raycastTarget = false;

            var label = AddOverlayText(plate, familyName, 29, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetOffset(label.rectTransform, 18f, 0f, -10f, 1f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = 29;
            label.raycastTarget = false;
            AddTextOutline(label);
        }

        private void BuildCodexFamilyEffectBadge(RectTransform parent, int prestigeLevel)
        {
            var color = new Color(0.052f, 0.12f, 0.052f, 1f);
            var badge = CreatePanel(parent, "CodexFamilyEffectBadge", color);
            SetLayout(badge, 198f, 50f, 0f, 0f);
            ApplyBattleCardShape(badge, color);
            var image = badge.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;

            var glow = CreatePanel(badge, "CodexFamilyEffectGlow", new Color(0.42f, 0.95f, 0.34f, 0.18f));
            Stretch(glow);
            SetOffset(glow, 3f, 3f, -3f, -3f);
            glow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            glow.GetComponent<Image>().raycastTarget = false;

            var label = AddOverlayText(
                badge,
                "生命/攻击 + " + prestigeLevel + "%",
                22,
                FontStyle.Bold,
                new Color(0.62f, 1f, 0.52f, 1f),
                TextAnchor.MiddleCenter);
            SetOffset(label.rectTransform, 8f, 0f, -8f, 1f);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = 22;
            label.raycastTarget = false;
            AddTextOutline(label);
        }

        private void BuildCodexFamilyPrestigeProgress(RectTransform parent, CodexFamilyGroup group, int cost, string levelText)
        {
            var moduleColor = new Color(0.052f, 0.038f, 0.023f, 1f);
            var module = CreatePanel(parent, "PrestigeProgressModule", moduleColor);
            SetLayout(module, 342f, 56f, 0f, 0f);
            ApplyBattleCardShape(module, moduleColor);
            var moduleImage = module.GetComponent<Image>();
            moduleImage.sprite = GetBattleCardBorderSprite();
            moduleImage.type = Image.Type.Sliced;
            moduleImage.color = moduleColor;
            moduleImage.raycastTarget = false;

            var levelPlate = CreatePanel(module, "PrestigeLevelPlate", new Color(0.16f, 0.105f, 0.046f, 1f));
            levelPlate.anchorMin = new Vector2(0f, 0.5f);
            levelPlate.anchorMax = new Vector2(0f, 0.5f);
            levelPlate.pivot = new Vector2(0f, 0.5f);
            levelPlate.sizeDelta = new Vector2(116f, 42f);
            levelPlate.anchoredPosition = new Vector2(8f, 0f);
            levelPlate.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var levelImage = levelPlate.GetComponent<Image>();
            levelImage.sprite = GetBattleCardBorderSprite();
            levelImage.type = Image.Type.Sliced;
            levelImage.raycastTarget = false;

            var level = AddOverlayText(levelPlate, "家族Lv." + levelText, 21, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            level.resizeTextForBestFit = true;
            level.resizeTextMinSize = 15;
            level.resizeTextMaxSize = 21;
            level.raycastTarget = false;
            AddTextOutline(level);

            var barColor = new Color(0.020f, 0.014f, 0.009f, 1f);
            var bar = CreatePanel(module, "PrestigeProgressBar", barColor);
            bar.anchorMin = new Vector2(0f, 0.5f);
            bar.anchorMax = new Vector2(1f, 0.5f);
            bar.pivot = new Vector2(0.5f, 0.5f);
            bar.offsetMin = new Vector2(132f, -20f);
            bar.offsetMax = new Vector2(-10f, 20f);
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            ApplyBattleCardShape(bar, barColor);
            var barImage = bar.GetComponent<Image>();
            barImage.sprite = GetBattleCardBorderSprite();
            barImage.type = Image.Type.Sliced;
            barImage.raycastTarget = false;

            var ratio = cost <= 0 ? 1f : Mathf.Clamp01(group.Prestige / (float)Math.Max(1, cost));
            var fill = CreatePanel(bar, "Fill", AccentColor);
            Stretch(fill);
            fill.offsetMin = new Vector2(3f, 3f);
            fill.offsetMax = new Vector2(-3f, -3f);
            fill.anchorMax = new Vector2(ratio, 1f);
            var fillImage = fill.GetComponent<Image>();
            fillImage.color = new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.78f);
            fillImage.raycastTarget = false;

            var progressText = group.PrestigeLevel >= FamilyPrestigeService.MaxLevel
                ? "Max"
                : group.Prestige + "/" + cost + "  赛季" + group.SeasonPrestige;
            var progress = AddOverlayText(bar, progressText, 21, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            progress.horizontalOverflow = HorizontalWrapMode.Wrap;
            progress.verticalOverflow = VerticalWrapMode.Truncate;
            progress.resizeTextForBestFit = true;
            progress.resizeTextMinSize = 13;
            progress.resizeTextMaxSize = 21;
            progress.raycastTarget = false;
            AddTextOutline(progress);

            if (!runtime.CanClaimFamilyPrestigeDiamondReward(group.FamilyId))
            {
                return;
            }

            var reward = new GameObject("PrestigeDiamondReward", typeof(RectTransform), typeof(Image), typeof(Button));
            reward.transform.SetParent(module, false);
            var rect = reward.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(36f, 36f);
            rect.anchoredPosition = new Vector2(-8f, 0f);
            var image = reward.GetComponent<Image>();
            if (icons.TryGetValue("diamond", out var sprite))
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }
            else
            {
                image.color = new Color(0.36f, 0.88f, 1f, 1f);
            }

            var button = reward.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, delegate
            {
                var amount = runtime.ClaimFamilyPrestigeDiamondReward(group.FamilyId);
                if (amount > 0)
                {
                    AddLog("家族之力奖励 钻石+" + amount, false);
                    SaveGameSilently();
                }

                ShowCodexModal();
            });
        }

        private void BuildCodexQualityHeader(RectTransform parent, string qualityId, List<CharacterModelRecord> sectionModels)
        {
            var textColor = string.Equals(qualityId, "N", StringComparison.OrdinalIgnoreCase)
                ? TextColor
                : QualityIconColor(qualityId);
            BuildCodexSectionHeader(parent, "CodexQualityHeader", BuildCodexQualityHeaderText(qualityId, sectionModels), textColor, 340f, 30, 38);
        }

        private void BuildCodexSectionHeader(
            RectTransform parent,
            string name,
            string labelText,
            Color textColor,
            float labelWidth,
            int minFontSize,
            int maxFontSize)
        {
            var row = CreatePanel(parent, name, TransparentColor);
            SetLayout(row, -1f, 92f, 1f, 0f);
            row.GetComponent<Image>().raycastTarget = false;

            var line = CreatePanel(row, name + "Line", AccentColor);
            line.anchorMin = new Vector2(0f, 0.5f);
            line.anchorMax = new Vector2(1f, 0.5f);
            line.pivot = new Vector2(0.5f, 0.5f);
            line.offsetMin = new Vector2(8f, -2f);
            line.offsetMax = new Vector2(-8f, 2f);
            var lineImage = line.GetComponent<Image>();
            lineImage.color = new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.55f);
            lineImage.raycastTarget = false;

            var label = CreatePanel(row, name + "Label", PanelColor);
            label.anchorMin = new Vector2(0.5f, 0.5f);
            label.anchorMax = new Vector2(0.5f, 0.5f);
            label.pivot = new Vector2(0.5f, 0.5f);
            label.sizeDelta = new Vector2(labelWidth, 58f);
            label.anchoredPosition = Vector2.zero;
            ApplyBattleCardShape(label, PanelColor);
            label.GetComponent<Image>().raycastTarget = false;

            var text = AddText(label, labelText, maxFontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            SetOffset(text.rectTransform, 14f, 0f, -14f, 1f);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minFontSize;
            text.resizeTextMaxSize = maxFontSize;
            AddTextOutline(text);
        }

        private string BuildCodexQualityHeaderText(string qualityId, List<CharacterModelRecord> sectionModels)
        {
            if (selectedCodexMonsters || sectionModels == null)
            {
                return qualityId;
            }

            var owned = 0;
            foreach (var model in sectionModels)
            {
                if (model != null && IsCodexModelOwned(model.Id))
                {
                    owned++;
                }
            }

            return qualityId + " (" + owned + "/" + sectionModels.Count + ")";
        }

        private void BuildCodexCharacterCard(RectTransform parent, CharacterModelRecord model)
        {
            var unit = CreateCodexDisplayUnit(model);
            if (unit == null)
            {
                return;
            }

            RectTransform card = null;
            card = BuildCharacterDisplayCard(parent, unit, delegate { HandleCodexCharacterCardClick(model, card); }, false, CharacterCardProfile.Codex);
            if (!model.IsMonster && !IsCodexModelOwned(model.Id))
            {
                BuildCodexUnownedMask(card);
            }

            if (!model.IsMonster && runtime.CanClaimCodexCharacterDiamondReward(model.Id))
            {
                BuildCodexCharacterDiamondRewardButton(card, model);
            }
        }

        private void BuildCodexCharacterDiamondRewardButton(RectTransform parent, CharacterModelRecord model)
        {
            var buttonObject = new GameObject("CodexDiamondRewardButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(48f, 48f);
            rect.anchoredPosition = new Vector2(-8f, 8f);
            var image = buttonObject.GetComponent<Image>();
            if (icons.TryGetValue("diamond", out var sprite))
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }
            else
            {
                image.color = new Color(0.36f, 0.88f, 1f, 1f);
            }

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, delegate
            {
                ClaimCodexCharacterDiamondReward(model, rect);
            });
        }

        private void HandleCodexCharacterCardClick(CharacterModelRecord model, RectTransform source)
        {
            if (model != null && !model.IsMonster && runtime.CanClaimCodexCharacterDiamondReward(model.Id))
            {
                ClaimCodexCharacterDiamondReward(model, source);
                return;
            }

            ShowCodexCharacterDetailModal(model);
        }

        private void ClaimCodexCharacterDiamondReward(CharacterModelRecord model, RectTransform source)
        {
            if (model == null || runtime == null || !runtime.CanClaimCodexCharacterDiamondReward(model.Id))
            {
                ShowCodexCharacterDetailModal(model);
                return;
            }

            var beforeDiamond = runtime.State == null ? 0 : runtime.State.Diamond;
            var amount = runtime.ClaimCodexCharacterDiamondReward(model.Id);
            if (amount <= 0)
            {
                ShowCodexCharacterDetailModal(model);
                return;
            }

            AddLog("图鉴奖励 钻石+" + amount, false);
            SaveGameSilently();
            StartCoroutine(AnimateCodexDiamondRewardClaim(source, beforeDiamond, beforeDiamond + amount));
        }

        private IEnumerator AnimateCodexDiamondRewardClaim(RectTransform source, int beforeDiamond, int afterDiamond)
        {
            if (rewardFlightLayer != null && source != null)
            {
                ClearChildren(rewardFlightLayer);
                SetRewardFlightLayerVisible(true);
                var rewardSources = new List<RewardFlightSource>();
                rewardSources.Add(new RewardFlightSource
                {
                    Source = source,
                    IconKey = "diamond",
                    Color = new Color(0.36f, 0.88f, 1f, 1f),
                    Target = GetRewardTarget(RewardFlightTarget.Diamond),
                });

                yield return AnimateSettlementRewards(rewardSources, rewardFlightLayer);
                ClearChildren(rewardFlightLayer);
                SetRewardFlightLayerVisible(false);
            }

            AnimateDiamondHudNumber(beforeDiamond, afterDiamond);
            ShowCodexModal();
        }

        private bool IsCodexModelOwned(string modelId)
        {
            if (string.IsNullOrWhiteSpace(modelId) || runtime == null || runtime.State == null || runtime.State.Characters == null)
            {
                return false;
            }

            foreach (var character in runtime.State.Characters)
            {
                if (character != null && string.Equals(character.ModelId, modelId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private void BuildCodexUnownedMask(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            var mask = CreatePanel(parent, "CodexUnownedMask", new Color(0f, 0f, 0f, 0.24f));
            Stretch(mask);
            SetOffset(mask, 0f, 0f, 0f, 0f);
            mask.GetComponent<Image>().raycastTarget = false;

            var bottomShade = CreatePanel(parent, "CodexUnownedBottomShade", new Color(0f, 0f, 0f, 0.34f));
            bottomShade.anchorMin = new Vector2(0.06f, 0.04f);
            bottomShade.anchorMax = new Vector2(0.94f, 0.25f);
            bottomShade.offsetMin = Vector2.zero;
            bottomShade.offsetMax = Vector2.zero;
            ApplyBattleCardShape(bottomShade, new Color(0f, 0f, 0f, 0.34f));
            bottomShade.GetComponent<Image>().raycastTarget = false;

            var label = AddOverlayText(bottomShade, Tr("TXT_UI_LOCKED"), 22, FontStyle.Bold, new Color(0.84f, 0.82f, 0.76f, 1f), TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            label.raycastTarget = false;
            AddTextOutline(label);
        }

        private BattleDisplayUnit CreateCodexDisplayUnit(CharacterModelRecord model)
        {
            if (model == null)
            {
                return null;
            }

            if (!TryGetCodexDisplayStats(model, out var finalStats))
            {
                throw new InvalidOperationException("Missing codex display stats: " + model.Id);
            }

            if (finalStats.Hp <= 0 || finalStats.Atk <= 0 || finalStats.Spd <= 0)
            {
                return null;
            }

            var name = GetModelCardDisplayName(model);
            var level = model.CodexLevel > 0 ? model.CodexLevel : 99;

            return new BattleDisplayUnit
            {
                UnitId = "codex_" + model.Id,
                Side = BattleSide.Player,
                Row = model.DefaultRow,
                Column = 0,
                Name = string.IsNullOrWhiteSpace(name) ? ShortId(model.Id) : name,
                Level = level,
                Quality = string.IsNullOrWhiteSpace(model.QualityId) ? CharacterQuality.N.ToString() : model.QualityId,
                MaxHp = Math.Max(1, finalStats.Hp),
                CurrentHp = Math.Max(1, finalStats.Hp),
                Atk = finalStats.Atk,
                Def = 0,
                Spd = finalStats.Spd,
                Element = model.Element,
                Profession = model.Profession,
                ModelId = model.Id,
                PortraitId = model.SpriteId,
            };
        }

        private RectTransform CreateCodexSectionList(RectTransform parent, string name)
        {
            var scroll = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scroll.transform.SetParent(parent, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            SetLayout(scrollRect, -1f, -1f, 1f, 1f);
            AddImage(scroll, EmptyCardColor);

            var viewport = CreatePanel(scrollRect, "Viewport", EmptyCardColor);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateContainer(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(
                (int)CodexSectionListPaddingHorizontal,
                (int)CodexSectionListPaddingHorizontal,
                18,
                24);
            layout.spacing = 22f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollComponent = scroll.GetComponent<ScrollRect>();
            scrollComponent.viewport = viewport;
            scrollComponent.content = content;
            scrollComponent.horizontal = false;
            scrollComponent.vertical = true;
            scrollComponent.movementType = ScrollRect.MovementType.Clamped;
            scrollComponent.scrollSensitivity = 42f;
            scrollComponent.inertia = true;
            scrollComponent.decelerationRate = 0.18f;
            scrollComponent.verticalNormalizedPosition = Mathf.Clamp01(codexListScrollPosition);
            scrollComponent.onValueChanged.AddListener(position =>
            {
                codexListScrollPosition = Mathf.Clamp01(position.y);
            });
            RestoreCodexScrollNextFrame(scrollComponent);
            return content;
        }

        private void RestoreCodexScrollNextFrame(ScrollRect scroll)
        {
            if (restoreCodexScrollCoroutine != null)
            {
                StopCoroutine(restoreCodexScrollCoroutine);
            }

            restoreCodexScrollCoroutine = StartCoroutine(RestoreCodexScrollAfterLayout(scroll));
        }

        private IEnumerator RestoreCodexScrollAfterLayout(ScrollRect scroll)
        {
            yield return null;
            if (scroll != null)
            {
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = Mathf.Clamp01(codexListScrollPosition);
            }

            restoreCodexScrollCoroutine = null;
        }

        private RectTransform CreateCodexSectionGrid(RectTransform parent, string name)
        {
            var gridRoot = CreateContainer(parent, name);
            SetLayout(gridRoot, -1f, -1f, 1f, 0f);
            var grid = gridRoot.gameObject.AddComponent<GridLayoutGroup>();
            ApplyCodexRosterGridLayout(grid);
            gridRoot.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return gridRoot;
        }

    }
}
