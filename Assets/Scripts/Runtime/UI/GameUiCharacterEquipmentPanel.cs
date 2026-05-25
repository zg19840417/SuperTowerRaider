using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private struct InscriptionSortScore
        {
            public readonly int RecommendedMatchCount;
            public readonly int QualitySortOrder;
            public readonly int EquipmentTier;
            public readonly float MainValue;
            public readonly float SubValueTotal;

            public InscriptionSortScore(
                int recommendedMatchCount,
                int qualitySortOrder,
                int equipmentTier,
                float mainValue,
                float subValueTotal)
            {
                RecommendedMatchCount = recommendedMatchCount;
                QualitySortOrder = qualitySortOrder;
                EquipmentTier = equipmentTier;
                MainValue = mainValue;
                SubValueTotal = subValueTotal;
            }
        }

        private void BuildInscriptionBookWriteSection(RectTransform parent, CharacterInstance character)
        {
            var panel = CreatePanel(parent, "InscriptionBookWriteSection", EmptyCardColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var header = AddText(panel, "选择装备", 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(header.rectTransform, -1f, 34f, 1f, 0f);

            BuildSelectedInscriptionBookPreview(panel, character);

            var listHost = CreatePanel(panel, "InscriptionBookWriteListHost", PanelColor);
            SetLayout(listHost, -1f, -1f, 1f, 1f);
            var list = CreateDetailScrollContent(listHost, "InscriptionBookWriteList");
            var listLayout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.padding = new RectOffset(0, 0, 0, 0);
            listLayout.spacing = 8f;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = false;

            var inscriptions = runtime.State.Inscriptions ?? new List<InscriptionInstance>();
            if (inscriptions.Count == 0)
            {
                var empty = AddText(list, "当前没有可用装备", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                SetLayout(empty.rectTransform, -1f, 80f, 1f, 0f);
                return;
            }

            foreach (var inscription in inscriptions)
            {
                BuildInscriptionBookWriteRow(list, inscription, character);
            }
        }

        private void BuildSelectedInscriptionBookPreview(RectTransform parent, CharacterInstance character)
        {
            var preview = CreatePanel(parent, "SelectedInscriptionBookPreview", CardColor);
            SetLayout(preview, -1f, 64f, 1f, 0f);
            var layout = preview.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            var selectedName = string.IsNullOrWhiteSpace(selectedSkillCultivationBookId)
                ? "未选择"
                : FormatInscriptionName(selectedSkillCultivationBookId);
            var selectedText = AddText(preview, selectedName, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            selectedText.horizontalOverflow = HorizontalWrapMode.Wrap;
            selectedText.verticalOverflow = VerticalWrapMode.Truncate;
            selectedText.resizeTextForBestFit = true;
            selectedText.resizeTextMinSize = 14;
            selectedText.resizeTextMaxSize = 24;
            SetLayout(selectedText.rectTransform, -1f, 46f, 1f, 0f);

            var landingText = AddText(preview, FormatInscriptionLandingSlots(character, selectedSkillCultivationBookId), 22, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleRight);
            landingText.horizontalOverflow = HorizontalWrapMode.Wrap;
            landingText.verticalOverflow = VerticalWrapMode.Truncate;
            landingText.resizeTextForBestFit = true;
            landingText.resizeTextMinSize = 13;
            landingText.resizeTextMaxSize = 22;
            SetLayout(landingText.rectTransform, -1f, 46f, 1f, 0f);
        }

        private void BuildInscriptionBookWriteRow(RectTransform parent, InscriptionInstance inscription, CharacterInstance character)
        {
            var selected = inscription != null && inscription.InstanceId == selectedSkillCultivationBookId;
            var canLand = GetInscriptionLandingSlotIndexes(character, inscription == null ? string.Empty : inscription.InstanceId).Count > 0;
            var row = CreatePanel(parent, "InscriptionBookWriteRow", selected ? AccentColor : canLand ? CardColor : EmptyCardColor);
            SetLayout(row, -1f, 72f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            AddCardButton(row, delegate
            {
                selectedSkillCultivationBookId = inscription == null ? string.Empty : inscription.InstanceId;
                RefreshSkillCultivationPanel();
            });

            var qualityId = inscription == null ? string.Empty : inscription.QualityId;
            var icon = CreatePanel(row, "InscriptionIcon", inscription == null ? CardColor : QualityColor(qualityId));
            SetLayout(icon, 54f, 54f, 0f, 0f);
            AddText(icon, "装", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            var suffix = selected ? "  已选" : canLand ? string.Empty : "  无可落槽";
            var text = AddText(row, FormatInscriptionName(inscription) + "  " + FormatInscriptionEffect(inscription) + suffix, 24, FontStyle.Bold, canLand ? TextColor : MutedTextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = 24;
            SetLayout(text.rectTransform, -1f, 54f, 1f, 0f);
        }

        private void BuildSkillCultivationActions(RectTransform parent)
        {
            var actions = CreateContainer(parent, "SkillCultivationActions");
            SetLayout(actions, -1f, 66f, 1f, 0f);
            var layout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;

            var write = CreateCompactTextButton(actions, "穿戴选中装备", -1f, 58f, string.IsNullOrWhiteSpace(selectedSkillCultivationBookId) ? EmptyCardColor : AccentColor, delegate
            {
                if (string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
                {
                    AddLog("请先选择装备");
                    return;
                }

                var result = runtime.UseInscription(selectedSkillCultivationBookId, selectedSkillCultivationCharacterId);
                AddLog(result.Success ? Tr("TXT_INSCRIPTION_EQUIP_SUCCESS") : FormatInventoryReason(result.Reason));
                if (result.Success)
                {
                    selectedSkillCultivationBookId = string.Empty;
                    SaveGameSilently();
                    RefreshAll();
                    RefreshSkillCultivationPanel();
                }
            });
            ApplyDetailActionButtonFrame(write.GetComponent<RectTransform>());

            var close = CreateCompactTextButton(actions, "关闭", -1f, 58f, CardColor, HideDetailModal);
            ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
        }

        private void BuildInscriptionWriteTitle(RectTransform parent)
        {
            var titlePlate = CreatePanel(parent, "InscriptionWriteTitlePlate", new Color(0.105f, 0.073f, 0.035f, 0.98f));
            Stretch(titlePlate);
            titlePlate.offsetMin = new Vector2(90f, 6f);
            titlePlate.offsetMax = new Vector2(-90f, -6f);
            var plateImage = titlePlate.GetComponent<Image>();
            plateImage.sprite = GetBattleCardShapeSprite();
            plateImage.type = Image.Type.Sliced;

            var title = AddText(titlePlate, "穿戴装备", 38, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform);
            AddTextOutline(title);
        }

        private void BuildInscriptionWriteHeader(RectTransform parent, CharacterInstance character)
        {
            var label = AddText(parent, "刻印角色", 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 1f);
            label.rectTransform.anchorMax = new Vector2(0f, 1f);
            label.rectTransform.pivot = new Vector2(0f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(12f, -16f);
            label.rectTransform.sizeDelta = new Vector2(130f, 34f);
            AddTextOutline(label);

            var cardHost = CreateContainer(parent, "InscriptionWriteCharacterCardHost");
            cardHost.anchorMin = new Vector2(0f, 1f);
            cardHost.anchorMax = new Vector2(0f, 1f);
            cardHost.pivot = new Vector2(0f, 1f);
            cardHost.anchoredPosition = new Vector2(18f, -74f);
            var spec = GetCharacterCardSpec(CharacterCardProfile.Preview);
            cardHost.sizeDelta = new Vector2(spec.Width, spec.Height);
            BuildCharacterRosterCardVisual(cardHost, BuildCharacterDisplayUnit(character), null, CharacterCardProfile.Preview);
        }

        private void BuildInscriptionWriteTopArea(RectTransform parent, CharacterInstance character)
        {
            BuildInscriptionWriteHeader(parent, character);
            BuildInscriptionPreviewGrid(parent, character);
            BuildPendingInscriptionSlot(parent);
        }

        private void BuildInscriptionPreviewGrid(RectTransform parent, CharacterInstance character)
        {
            var host = CreateContainer(parent, "InscriptionPreviewGridHost");
            host.anchorMin = new Vector2(0f, 1f);
            host.anchorMax = new Vector2(0f, 1f);
            host.pivot = new Vector2(0f, 1f);
            host.anchoredPosition = new Vector2(242f, -50f);
            host.sizeDelta = new Vector2(292f, 194f);
            ApplyInscriptionPreviewGridLayout(host);

            var nextLockedSlotIndex = FindNextLockedInscriptionSlotIndex(character);
            for (var slotIndex = 1; slotIndex <= CharacterSkillService.GetUnlockedInscriptionSlots(CharacterAttributeCalculator.MaxCharacterLevel); slotIndex++)
            {
                BuildInscriptionSlot(host, character, slotIndex, false, slotIndex == nextLockedSlotIndex);
                if (host.childCount > 0)
                {
                    host.GetChild(host.childCount - 1).name = "PreviewInscriptionSlot" + slotIndex;
                }
            }
        }

        private void BuildPendingInscriptionSlot(RectTransform parent)
        {
            var row = CreatePanel(parent, "PendingInscriptionRow", EmptyCardColor);
            row.anchorMin = new Vector2(0f, 0f);
            row.anchorMax = new Vector2(1f, 0f);
            row.offsetMin = new Vector2(574f, 36f);
            row.offsetMax = new Vector2(-18f, 210f);
            var frame = CreatePanel(row, "PendingInscriptionFrame", TransparentColor);
            Stretch(frame);
            frame.offsetMin = new Vector2(2f, 2f);
            frame.offsetMax = new Vector2(-2f, -2f);
            var frameImage = frame.GetComponent<Image>();
            frameImage.sprite = GetBattleCardBorderSprite();
            frameImage.type = Image.Type.Sliced;
            frameImage.color = new Color(0.30f, 0.92f, 0.08f, 1f);
            frameImage.raycastTarget = false;

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 20, 20);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            var slot = CreatePanel(row, "PendingInscriptionSlot", string.IsNullOrWhiteSpace(selectedSkillCultivationBookId) ? EmptyCardColor : AccentColor);
            SetLayout(slot, 134f, 134f, 0f, 0f);
            ApplyDetailGridCellStyle(slot);
            if (string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
            {
                return;
            }

            AddDetailGridCellIcon(slot, ResolveInscriptionIconKey(selectedSkillCultivationBookId), 10f);
        }

        private void BuildInscriptionBookTabs(RectTransform parent)
        {
            var tabs = CreateContainer(parent, "InscriptionBookTypeTabs");
            Stretch(tabs);
            var layout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            BuildInscriptionBookTabButton(tabs, "Weapon", "武器");
            BuildInscriptionBookTabButton(tabs, "Top", "上衣");
            BuildInscriptionBookTabButton(tabs, "Bottom", "裤子");
            BuildInscriptionBookTabButton(tabs, "Shoes", "鞋子");
            BuildInscriptionBookTabButton(tabs, "Hands", "手部");
            BuildInscriptionBookTabButton(tabs, "Accessory", "装饰");
        }

        private void BuildInscriptionBookTabButton(RectTransform parent, string type, string label)
        {
            var selected = selectedInscriptionBookTab == type;
            var button = CreateCompactTextButton(parent, label, -1f, 46f, selected ? AccentColor : CardColor, delegate
            {
                selectedInscriptionBookTab = type;
                RefreshSkillCultivationPanel();
            });
            ApplyDetailActionButtonFrame(button.GetComponent<RectTransform>());
        }

        private void BuildInscriptionBookTabList(RectTransform parent, CharacterInstance character, float slotSize)
        {
            var grid = CreateDetailScrollContent(parent, "InscriptionBookTabGrid");
            var gridElement = grid.GetComponent<LayoutElement>() ?? grid.gameObject.AddComponent<LayoutElement>();
            gridElement.minHeight = 360f;
            var gridImage = grid.gameObject.AddComponent<Image>();
            gridImage.color = new Color(0.045f, 0.033f, 0.022f, 0.88f);
            gridImage.sprite = GetBattleCardShapeSprite();
            gridImage.type = Image.Type.Sliced;
            var layout = grid.gameObject.AddComponent<BagSquareGridLayout>();
            layout.Columns = InscriptionBookWriteColumns;
            layout.Spacing = InscriptionBookBagSpacing;
            layout.FixedCellSize = slotSize;
            layout.padding = new RectOffset(0, 0, 0, 0);

            var visibleCount = 0;
            var inscriptions = runtime.State.Inscriptions ?? new List<InscriptionInstance>();
            foreach (var stack in inscriptions)
            {
                if (stack == null || stack.InscriptionType != selectedInscriptionBookTab)
                {
                    continue;
                }

                visibleCount++;
                BuildInscriptionBookGridItem(grid, stack, character);
            }

            var slotCount = Math.Max(10, Mathf.CeilToInt(Math.Max(1, visibleCount) / (float)InscriptionBookWriteColumns) * InscriptionBookWriteColumns);
            for (var index = visibleCount; index < slotCount; index++)
            {
                BuildInscriptionBookGridItem(grid, null, character);
            }
        }

        private void ShowEquippedInscriptionDetail(CharacterInstance character, int slotIndex)
        {
            if (modalLayer == null || character == null)
            {
                return;
            }

            var slot = FindInscriptionSlot(character, slotIndex);
            if (slot == null || string.IsNullOrWhiteSpace(slot.InscriptionInstanceId))
            {
                ShowInscriptionSlotPicker(character, slotIndex, false);
                return;
            }

            ShowInscriptionDetailModal(
                CreateInscriptionDetailView(slot, character, true),
                "EquippedInscriptionDetail",
                HideDetailModal,
                new List<InscriptionDetailAction>
                {
                    new InscriptionDetailAction(Tr("TXT_INSCRIPTION_REPLACE_BUTTON"), CardColor, delegate { ShowInscriptionSlotPicker(character, slotIndex, true); }),
                });
            RequestTutorialOverlayRefresh();
        }

        private void UpgradeEquippedInscription(CharacterInstance character, int slotIndex)
        {
            if (runtime == null || character == null)
            {
                return;
            }

            var result = runtime.UpgradeEquippedInscription(character.InstanceId, slotIndex);
            AddLog(result.Success ? Tr("TXT_INSCRIPTION_UPGRADE_SUCCESS") : FormatInventoryReason(result.Reason), !result.Success);
            if (result.Success)
            {
                SaveGameSilently();
                RefreshAll();
                ShowEquippedInscriptionDetail(character, slotIndex);
            }
        }
        private void ShowInscriptionSlotPicker(CharacterInstance character, int slotIndex, bool replacing)
        {
            if (modalLayer == null || character == null)
            {
                return;
            }

            var slot = FindInscriptionSlot(character, slotIndex);
            if (slot == null || !slot.Unlocked)
            {
                AddLog("装备栏位尚未解锁");
                return;
            }

            slot.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slot.SlotIndex);
            OpenModalLayer();
            var mask = CreatePanel(modalLayer, "InscriptionSlotPickerMask", new Color(0f, 0f, 0f, 0.55f));
            Stretch(mask);
            AddCardButton(mask, HideDetailModal);

            var panel = CreatePanel(modalLayer, "InscriptionSlotPickerPanel", PanelColor);
            panel.anchorMin = new Vector2(0.08f, 0.14f);
            panel.anchorMax = new Vector2(0.92f, 0.86f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var panelImage = panel.GetComponent<Image>();
            panelImage.sprite = GetBattleCardShapeSprite();
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(0.13f, 0.092f, 0.055f, 0.96f);

            var titleArea = CreatePanel(panel, "InscriptionSlotPickerTitle", new Color(0.060f, 0.043f, 0.028f, 0.68f));
            titleArea.GetComponent<Image>().raycastTarget = false;
            titleArea.anchorMin = new Vector2(0f, 1f);
            titleArea.anchorMax = new Vector2(1f, 1f);
            titleArea.offsetMin = new Vector2(14f, -82f);
            titleArea.offsetMax = new Vector2(-14f, -14f);
            var title = AddText(titleArea, (replacing ? "更换" : "穿戴") + "装备  栏位" + slotIndex + " " + FormatInscriptionType(slot.SlotType), 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            title.raycastTarget = false;
            Stretch(title.rectTransform);

            if (replacing)
            {
                var warning = AddText(titleArea, "新装备穿戴后，当前栏位内装备会直接消失。", 22, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleRight);
                warning.raycastTarget = false;
                Stretch(warning.rectTransform);
                warning.rectTransform.offsetMin = new Vector2(0f, 28f);
            }

            var listHost = CreatePanel(panel, "InscriptionSlotPickerListHost", EmptyCardColor);
            listHost.anchorMin = new Vector2(0f, 0f);
            listHost.anchorMax = new Vector2(1f, 1f);
            listHost.offsetMin = new Vector2(14f, 84f);
            listHost.offsetMax = new Vector2(-14f, -96f);
            BuildInscriptionSlotPickerList(listHost, character, slot, replacing);

            var close = CreateCompactTextButton(panel, "关闭", 180f, 54f, CardColor, HideDetailModal);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(0.5f, 0f);
            closeRect.anchorMax = new Vector2(0.5f, 0f);
            closeRect.pivot = new Vector2(0.5f, 0f);
            closeRect.anchoredPosition = new Vector2(0f, 18f);
            ApplyDetailActionButtonFrame(closeRect);
            RequestTutorialOverlayRefresh();
        }

        private void BuildInscriptionSlotPickerList(RectTransform parent, CharacterInstance character, InscriptionSlotState slot, bool replacing)
        {
            var grid = CreateDetailScrollContent(parent, "InscriptionSlotPickerGrid");
            var gridImage = grid.gameObject.AddComponent<Image>();
            gridImage.color = new Color(0.045f, 0.033f, 0.022f, 0.62f);
            gridImage.sprite = GetBattleCardShapeSprite();
            gridImage.type = Image.Type.Sliced;
            var layout = grid.gameObject.AddComponent<BagSquareGridLayout>();
            layout.Columns = InscriptionBookWriteColumns;
            layout.Spacing = InscriptionBookBagSpacing;
            layout.FixedCellSize = CalculateReferenceInscriptionBookBagSlotSize();
            layout.padding = new RectOffset(0, 0, 0, 0);

            var visibleCount = 0;
            var inscriptions = runtime.State.Inscriptions ?? new List<InscriptionInstance>();
            var candidates = new List<InscriptionInstance>();
            if (TryGetTutorialOnlyInscriptionCandidate(character, slot, out var tutorialOnlyInscription))
            {
                candidates.Add(tutorialOnlyInscription);
            }
            else
            {
                foreach (var inscription in inscriptions)
                {
                    if (!CanInscriptionEquipToSlot(inscription, slot)
                        || !CanInscriptionEquipToCharacter(inscription, character))
                    {
                        continue;
                    }

                    candidates.Add(inscription);
                }
            }

            SortRecommendedInscriptionCandidates(candidates, character);
            foreach (var inscription in candidates)
            {
                visibleCount++;
                BuildInscriptionSlotPickerItem(grid, character, slot.SlotIndex, inscription, replacing);
            }

            if (visibleCount == 0)
            {
                var empty = AddText(grid, "背包内没有可穿戴到该栏位的装备", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                empty.raycastTarget = false;
                SetLayout(empty.rectTransform, -1f, 80f, 1f, 0f);
                return;
            }

            var slotCount = Math.Max(10, Mathf.CeilToInt(visibleCount / (float)InscriptionBookWriteColumns) * InscriptionBookWriteColumns);
            for (var index = visibleCount; index < slotCount; index++)
            {
                BuildInscriptionSlotPickerItem(grid, character, slot.SlotIndex, null, replacing);
            }
        }

        private void BuildInscriptionSlotPickerItem(RectTransform parent, CharacterInstance character, int slotIndex, InscriptionInstance inscription, bool replacing)
        {
            var item = CreatePanel(parent, "InscriptionSlotPickerItem", inscription != null ? new Color(0.145f, 0.102f, 0.064f, 0.94f) : new Color(0.075f, 0.054f, 0.036f, 0.45f));
            var itemImage = item.GetComponent<Image>();
            itemImage.sprite = GetBattleCardShapeSprite();
            itemImage.type = Image.Type.Sliced;
            if (inscription == null)
            {
                return;
            }

            if (IsTutorialInscriptionCandidate(character, slotIndex, inscription))
            {
                item.name = "TutorialInscriptionCandidate";
                tutorialInscriptionCandidateRect = item;
            }

            AddCardButton(item, delegate { ShowBagInscriptionDetailForSlot(character, slotIndex, inscription, replacing); });
            AddDetailGridCellIcon(item, ResolveInscriptionIconKey(inscription.InstanceId), 12f);
            if (IsRecommendedInscriptionCandidate(character, inscription))
            {
                AddInscriptionRecommendedBadge(item);
            }
        }

        private void ShowBagInscriptionDetailForSlot(CharacterInstance character, int slotIndex, InscriptionInstance inscription, bool replacing)
        {
            if (modalLayer == null || character == null || inscription == null)
            {
                return;
            }

            tutorialInscriptionEquipButtonRect = null;
            ShowInscriptionDetailModal(
                CreateInscriptionDetailView(inscription, null, false),
                "BagInscriptionDetail",
                delegate { ShowInscriptionSlotPicker(character, slotIndex, replacing); },
                new List<InscriptionDetailAction>
                {
                    new InscriptionDetailAction(replacing ? Tr("TXT_INSCRIPTION_OVERWRITE_BUTTON") : Tr("TXT_INSCRIPTION_EQUIP_BUTTON"), AccentColor, delegate
                    {
                        if (replacing)
                        {
                            ShowInscriptionOverwriteConfirm(character, slotIndex, inscription, true);
                            return;
                        }

                        EquipInscriptionToSlot(character, slotIndex, inscription.InstanceId, false);
                    }),
                });
            RequestTutorialOverlayRefresh();
        }

        private void EquipInscriptionToSlot(CharacterInstance character, int slotIndex, string inscriptionInstanceId, bool replacing)
        {
            if (character == null || string.IsNullOrWhiteSpace(inscriptionInstanceId))
            {
                return;
            }

            var result = runtime.UseInscriptionInSlot(inscriptionInstanceId, character.InstanceId, slotIndex);
            if (!result.Success)
            {
                AddLog(FormatInventoryReason(result.Reason));
                ShowInscriptionSlotPicker(character, slotIndex, replacing);
                return;
            }

            SaveGameSilently();
            AddLog(result.ReplacedExistingInscription ? Tr("TXT_INSCRIPTION_REPLACE_SUCCESS") : Tr("TXT_INSCRIPTION_EQUIP_SUCCESS"), false);
            HideDetailModal();
            RefreshAll();
        }

        private int AutoEquipBestInscriptions(CharacterInstance character)
        {
            if (runtime == null || runtime.State == null || character == null)
            {
                return 0;
            }

            character.EnsureInscriptionSlots();
            CharacterSkillService.RefreshInscriptionSlotStates(character);
            var equippedCount = 0;
            for (var slotIndex = 1; slotIndex <= 6; slotIndex++)
            {
                var slot = FindInscriptionSlot(character, slotIndex);
                if (slot == null)
                {
                    continue;
                }

                slot.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slotIndex);
                var best = FindBetterAutoEquipInscription(character, slot);
                if (best == null)
                {
                    continue;
                }

                var result = runtime.UseInscriptionInSlot(best.InstanceId, character.InstanceId, slotIndex);
                if (result.Success)
                {
                    equippedCount++;
                }
            }

            return equippedCount;
        }

        private InscriptionInstance FindBetterAutoEquipInscription(CharacterInstance character, InscriptionSlotState slot)
        {
            var best = FindBestAutoEquipInscription(character, slot);
            return IsInscriptionBetterThanEquippedSlot(character, slot, best) ? best : null;
        }

        private InscriptionInstance FindBestAutoEquipInscription(CharacterInstance character, InscriptionSlotState slot)
        {
            var candidates = FindAutoEquipCandidates(character, slot);
            return candidates.Count > 0 ? candidates[0] : null;
        }

        private List<InscriptionInstance> FindAutoEquipCandidates(CharacterInstance character, InscriptionSlotState slot)
        {
            var candidates = new List<InscriptionInstance>();
            if (runtime == null || runtime.State == null || character == null || slot == null)
            {
                return candidates;
            }

            var inscriptions = runtime.State.Inscriptions ?? new List<InscriptionInstance>();
            foreach (var inscription in inscriptions)
            {
                if (!CanInscriptionEquipToSlot(inscription, slot)
                    || !CanInscriptionEquipToCharacter(inscription, character))
                {
                    continue;
                }

                candidates.Add(inscription);
            }

            SortRecommendedInscriptionCandidates(candidates, character);
            return candidates;
        }

        private bool CanAutoEquipAnyInscription(CharacterInstance character)
        {
            if (runtime == null || runtime.State == null || character == null)
            {
                return false;
            }

            character.EnsureInscriptionSlots();
            CharacterSkillService.RefreshInscriptionSlotStates(character);
            for (var slotIndex = 1; slotIndex <= 6; slotIndex++)
            {
                var slot = FindInscriptionSlot(character, slotIndex);
                if (slot == null)
                {
                    continue;
                }

                slot.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slotIndex);
                if (FindBetterAutoEquipInscription(character, slot) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private void AutoEquipCharacterFromDetail(CharacterInstance character)
        {
            var equippedCount = AutoEquipBestInscriptions(character);
            if (equippedCount <= 0)
            {
                AddLog(Tr("TXT_UI_CHARACTER_AUTO_EQUIP_NONE"), false);
                ShowCharacterDetailModal(character);
                return;
            }

            SaveGameSilently();
            AddLog(string.Format(Tr("TXT_UI_CHARACTER_AUTO_EQUIP_DONE"), equippedCount), false);
            RefreshAll();
            ShowCharacterDetailModal(character);
        }

        private bool IsTutorialInscriptionCandidate(CharacterInstance character, int slotIndex, InscriptionInstance inscription)
        {
            if (runtime == null || runtime.State == null || character == null || inscription == null)
            {
                return false;
            }

            var step = ResolveTutorialStep();
            if (GetTutorialAction(step).Kind != TutorialActionKind.SelectInscriptionCandidate)
            {
                return false;
            }

            var tutorialCharacter = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
            var tutorialSlot = FindTutorialInscriptionSlot(tutorialCharacter, TutorialInscriptionType(step));
            var tutorialInscription = FindTutorialBagInscriptionForSlot(TutorialInscriptionType(step), tutorialSlot);
            return tutorialCharacter != null
                && tutorialSlot != null
                && tutorialInscription != null
                && character.InstanceId == tutorialCharacter.InstanceId
                && slotIndex == tutorialSlot.SlotIndex
                && inscription.InstanceId == tutorialInscription.InstanceId;
        }

        private bool IsTutorialInscriptionSlot(CharacterInstance character, int slotIndex)
        {
            if (runtime == null || runtime.State == null || character == null)
            {
                return false;
            }

            var step = ResolveTutorialStep();
            if (GetTutorialAction(step).Kind != TutorialActionKind.OpenInscriptionSlotPicker)
            {
                return false;
            }

            var tutorialCharacter = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
            var tutorialSlot = FindTutorialInscriptionSlot(tutorialCharacter, TutorialInscriptionType(step));
            return tutorialCharacter != null
                && tutorialSlot != null
                && character.InstanceId == tutorialCharacter.InstanceId
                && slotIndex == tutorialSlot.SlotIndex;
        }

        private bool TryGetTutorialOnlyInscriptionCandidate(CharacterInstance character, InscriptionSlotState slot, out InscriptionInstance tutorialInscription)
        {
            tutorialInscription = null;
            if (runtime == null || runtime.State == null || character == null || slot == null)
            {
                return false;
            }

            var step = ResolveTutorialStep();
            var actionKind = GetTutorialAction(step).Kind;
            if (actionKind != TutorialActionKind.OpenInscriptionSlotPicker
                && actionKind != TutorialActionKind.SelectInscriptionCandidate)
            {
                return false;
            }

            var inscriptionType = TutorialInscriptionType(step);
            var tutorialCharacter = FindPlayerCharacterByModel(TutorialCharacterModelId(step));
            var tutorialSlot = FindTutorialInscriptionSlot(tutorialCharacter, inscriptionType);
            if (tutorialCharacter == null
                || tutorialSlot == null
                || character.InstanceId != tutorialCharacter.InstanceId
                || slot.SlotIndex != tutorialSlot.SlotIndex)
            {
                return false;
            }

            tutorialInscription = FindTutorialBagInscriptionForSlot(inscriptionType, slot);
            return tutorialInscription != null
                && CanInscriptionEquipToSlot(tutorialInscription, slot)
                && CanInscriptionEquipToCharacter(tutorialInscription, character);
        }

        private static bool CanInscriptionEquipToSlot(InscriptionInstance inscription, InscriptionSlotState slot)
        {
            return inscription != null
                && slot != null
                && InventoryService.CanWriteToSlot(inscription.InscriptionType, slot.SlotType);
        }

        private bool CanInscriptionEquipToCharacter(InscriptionInstance inscription, CharacterInstance character)
        {
            if (runtime == null
                || runtime.Store == null
                || inscription == null
                || character == null
                || string.IsNullOrWhiteSpace(inscription.TemplateId)
                || !runtime.Store.InscriptionBookById.TryGetValue(inscription.TemplateId, out var record))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(record.FamilyId)
                && !string.Equals(record.FamilyId, character.Profession, StringComparison.Ordinal))
            {
                return false;
            }

            return InventoryService.ResolveEquipmentTier(record) <= character.Level
                && InventoryService.ResolveEquipmentRequirementTier(record) == InventoryService.ResolveCurrentEquipmentTier(character.Level);
        }

        private List<string> GetInscriptionLandingSlotIndexes(CharacterInstance character, string inscriptionInstanceId)
        {
            var result = new List<string>();
            if (runtime == null
                || runtime.State == null
                || character == null
                || string.IsNullOrWhiteSpace(inscriptionInstanceId))
            {
                return result;
            }

            var inscription = runtime.State.Inscriptions.Find(item => item != null && item.InstanceId == inscriptionInstanceId);
            if (!CanInscriptionEquipToCharacter(inscription, character))
            {
                return result;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null || slot.SlotIndex < 1 || slot.SlotIndex > 6)
                {
                    continue;
                }

                slot.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slot.SlotIndex);
                if (InventoryService.CanWriteToSlot(inscription.InscriptionType, slot.SlotType))
                {
                    result.Add(slot.SlotIndex.ToString());
                }
            }

            return result;
        }

        private void SortRecommendedInscriptionCandidates(List<InscriptionInstance> inscriptions, CharacterInstance character)
        {
            if (inscriptions == null || inscriptions.Count <= 1)
            {
                return;
            }

            var ordered = inscriptions
                .Select((inscription, index) => new
                {
                    Inscription = inscription,
                    Index = index,
                    MatchCount = GetInscriptionRecommendedStatMatchCount(character, inscription),
                })
                .OrderByDescending(item => item.MatchCount)
                .ThenByDescending(item => ResolveInscriptionQualitySortOrder(item.Inscription))
                .ThenBy(item => item.Index)
                .Select(item => item.Inscription)
                .ToList();

            inscriptions.Clear();
            inscriptions.AddRange(ordered);
        }

        private bool IsRecommendedInscriptionCandidate(CharacterInstance character, InscriptionInstance inscription)
        {
            return GetInscriptionRecommendedStatMatchCount(character, inscription) > 0;
        }

        private bool IsInscriptionBetterThanEquippedSlot(CharacterInstance character, InscriptionSlotState slot, InscriptionInstance candidate)
        {
            if (character == null || slot == null || candidate == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(slot.TemplateId))
            {
                return true;
            }

            var candidateScore = ResolveInscriptionCandidateScore(character, candidate);
            var currentScore = ResolveEquippedInscriptionScore(character, slot);
            return CompareInscriptionScores(candidateScore, currentScore) > 0;
        }

        private InscriptionSortScore ResolveInscriptionCandidateScore(CharacterInstance character, InscriptionInstance inscription)
        {
            return new InscriptionSortScore(
                GetInscriptionRecommendedStatMatchCount(character, inscription),
                ResolveInscriptionQualitySortOrder(inscription),
                ResolveInscriptionTemplateTier(inscription == null ? string.Empty : inscription.TemplateId),
                inscription == null ? 0f : inscription.MainValue,
                inscription == null ? 0f : inscription.SubValue1 + inscription.SubValue2 + inscription.SubValue3 + inscription.SubValue4);
        }

        private InscriptionSortScore ResolveEquippedInscriptionScore(CharacterInstance character, InscriptionSlotState slot)
        {
            return new InscriptionSortScore(
                GetInscriptionRecommendedStatMatchCount(character, slot),
                ResolveInscriptionQualitySortOrder(slot == null ? string.Empty : slot.QualityId),
                ResolveInscriptionTemplateTier(slot == null ? string.Empty : slot.TemplateId),
                slot == null ? 0f : slot.MainValue,
                slot == null ? 0f : slot.SubValue1 + slot.SubValue2 + slot.SubValue3 + slot.SubValue4);
        }

        private static int CompareInscriptionScores(InscriptionSortScore left, InscriptionSortScore right)
        {
            var match = left.RecommendedMatchCount.CompareTo(right.RecommendedMatchCount);
            if (match != 0)
            {
                return match;
            }

            var quality = left.QualitySortOrder.CompareTo(right.QualitySortOrder);
            if (quality != 0)
            {
                return quality;
            }

            var tier = left.EquipmentTier.CompareTo(right.EquipmentTier);
            if (tier != 0)
            {
                return tier;
            }

            var main = left.MainValue.CompareTo(right.MainValue);
            if (main != 0)
            {
                return main;
            }

            return left.SubValueTotal.CompareTo(right.SubValueTotal);
        }

        private int GetInscriptionRecommendedStatMatchCount(CharacterInstance character, InscriptionInstance inscription)
        {
            var recommendedStats = GetRecommendedInscriptionStats(character);
            if (recommendedStats.Count == 0 || inscription == null)
            {
                return 0;
            }

            var matchedStats = new HashSet<string>(StringComparer.Ordinal);
            AddRecommendedInscriptionStatMatch(matchedStats, recommendedStats, inscription.MainStat);
            AddRecommendedInscriptionStatMatch(matchedStats, recommendedStats, inscription.SubStat1);
            AddRecommendedInscriptionStatMatch(matchedStats, recommendedStats, inscription.SubStat2);
            return matchedStats.Count;
        }

        private int GetInscriptionRecommendedStatMatchCount(CharacterInstance character, InscriptionSlotState slot)
        {
            var recommendedStats = GetRecommendedInscriptionStats(character);
            if (recommendedStats.Count == 0 || slot == null)
            {
                return 0;
            }

            var matchedStats = new HashSet<string>(StringComparer.Ordinal);
            AddRecommendedInscriptionStatMatch(matchedStats, recommendedStats, slot.MainStat);
            AddRecommendedInscriptionStatMatch(matchedStats, recommendedStats, slot.SubStat1);
            AddRecommendedInscriptionStatMatch(matchedStats, recommendedStats, slot.SubStat2);
            return matchedStats.Count;
        }

        private HashSet<string> GetRecommendedInscriptionStats(CharacterInstance character)
        {
            if (character == null
                || runtime == null
                || runtime.Store == null
                || runtime.Store.CharacterModelById == null
                || string.IsNullOrWhiteSpace(character.ModelId)
                || !runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model))
            {
                return new HashSet<string>(StringComparer.Ordinal);
            }

            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stat in SplitCommaSeparated(model.RecommendedInscriptionStats))
            {
                result.Add(stat);
            }

            return result;
        }

        private static void AddRecommendedInscriptionStatMatch(HashSet<string> matchedStats, HashSet<string> recommendedStats, string stat)
        {
            if (string.IsNullOrWhiteSpace(stat) || !recommendedStats.Contains(stat))
            {
                return;
            }

            matchedStats.Add(stat);
        }

        private static IEnumerable<string> SplitCommaSeparated(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                yield break;
            }

            var parts = value.Split(',');
            foreach (var part in parts)
            {
                var item = part.Trim();
                if (!string.IsNullOrWhiteSpace(item))
                {
                    yield return item;
                }
            }
        }

        private int ResolveInscriptionTemplateTier(string templateId)
        {
            if (runtime == null
                || runtime.Store == null
                || string.IsNullOrWhiteSpace(templateId)
                || !runtime.Store.InscriptionBookById.TryGetValue(templateId, out var record))
            {
                return 0;
            }

            return InventoryService.ResolveEquipmentTier(record);
        }

        private static int ResolveInscriptionQualitySortOrder(InscriptionInstance inscription)
        {
            return ResolveInscriptionQualitySortOrder(inscription == null ? string.Empty : inscription.QualityId);
        }

        private static int ResolveInscriptionQualitySortOrder(string qualityId)
        {
            switch (qualityId)
            {
                case "ORANGE": return 4;
                case "PURPLE": return 3;
                case "BLUE": return 2;
                case "GREEN": return 1;
                default: return 0;
            }
        }

        private void AddInscriptionRecommendedBadge(RectTransform parent)
        {
            var badge = CreatePanel(parent, "RecommendedBadge", new Color(0.92f, 0.55f, 0.12f, 0.96f));
            badge.anchorMin = new Vector2(1f, 1f);
            badge.anchorMax = new Vector2(1f, 1f);
            badge.pivot = new Vector2(1f, 1f);
            badge.sizeDelta = new Vector2(58f, 26f);
            badge.anchoredPosition = new Vector2(-6f, -6f);
            var image = badge.GetComponent<Image>();
            image.sprite = GetPixelButtonBodySprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;

            var text = AddText(badge, Tr("TXT_UI_RECOMMENDED"), 18, FontStyle.Bold, new Color(0.16f, 0.08f, 0.02f, 1f), TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = 18;
            Stretch(text.rectTransform);
            text.raycastTarget = false;
        }

        private void BuildInscriptionBookGridItem(RectTransform parent, InscriptionInstance stack, CharacterInstance character)
        {
            var selected = stack != null && stack.InstanceId == selectedSkillCultivationBookId;
            var item = CreatePanel(parent, "InscriptionBookGridItem", stack != null ? new Color(0.155f, 0.112f, 0.072f, 1f) : new Color(0.095f, 0.068f, 0.045f, 0.9f));
            var itemImage = item.GetComponent<Image>();
            itemImage.sprite = GetBattleCardShapeSprite();
            itemImage.type = Image.Type.Sliced;
            if (selected)
            {
                var selectedFrame = CreatePanel(item, "SelectedFrame", TransparentColor);
                Stretch(selectedFrame);
                var frameImage = selectedFrame.GetComponent<Image>();
                frameImage.sprite = GetBattleCardBorderSprite();
                frameImage.type = Image.Type.Sliced;
                frameImage.color = AccentColor;
                frameImage.raycastTarget = false;
            }
            if (stack == null)
            {
                return;
            }

            AddCardButton(item, delegate { ShowInscriptionBookPickDetail(character, stack); });
            AddDetailGridCellIcon(item, ResolveInscriptionIconKey(stack.InstanceId), 12f);
        }

        private void BuildInscriptionWriteFooter(RectTransform parent, CharacterInstance character)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var hint = AddText(parent, "将会<color=#F0B13A>随机</color>穿戴进对应种类的装备栏位内", 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(hint.rectTransform, -1f, 28f, 1f, 0f);

            var row = CreateContainer(parent, "InscriptionWriteActionRow");
            SetLayout(row, -1f, 46f, 1f, 0f);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 8f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;

            var write = CreateCompactTextButton(row, "穿戴", -1f, 44f, string.IsNullOrWhiteSpace(selectedSkillCultivationBookId) ? EmptyCardColor : AccentColor, delegate
            {
                if (string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
                {
                    AddLog("请先放入装备");
                    return;
                }

                ShowInscriptionWriteConfirm(character);
            });
            ApplyDetailActionButtonFrame(write.GetComponent<RectTransform>());

            var close = CreateCompactTextButton(row, "关闭", -1f, 44f, CardColor, HideDetailModal);
            ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
        }

        private static float CalculateReferenceInscriptionBookBagSlotSize()
        {
            var safeWidth = 1080f - 48f;
            var contentWidth = safeWidth - 8f;
            var bagPanelInnerWidth = contentWidth - InscriptionBookBagPanelHorizontalPadding * 2f;
            var referenceWidth = bagPanelInnerWidth - InscriptionBookBagHorizontalPadding * 2f - Math.Max(0, InscriptionBookBagColumns - 1) * InscriptionBookBagSpacing;
            return referenceWidth / Math.Max(1, InscriptionBookBagColumns);
        }

        private static float CalculateInscriptionBookWriteGridWidth(float slotSize)
        {
            return InscriptionBookWriteColumns * slotSize + Math.Max(0, InscriptionBookWriteColumns - 1) * InscriptionBookBagSpacing;
        }

        private void ShowInscriptionBookPickDetail(CharacterInstance character, InscriptionInstance stack)
        {
            if (modalLayer == null || character == null || stack == null)
            {
                return;
            }

            var canLand = GetInscriptionLandingSlotIndexes(character, stack.InstanceId).Count > 0;
            ActivateModalLayer();
            var overlay = CreateContainer(modalLayer, "InscriptionBookPickOverlay");
            Stretch(overlay);
            var mask = CreatePanel(overlay, "InscriptionBookPickMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            AddCardButton(mask, delegate { Destroy(overlay.gameObject); });

            var panel = CreatePanel(overlay, "InscriptionBookPickPanel", PanelColor);
            panel.anchorMin = new Vector2(0.12f, 0.28f);
            panel.anchorMax = new Vector2(0.88f, 0.72f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var title = AddText(panel, FormatInscriptionName(stack), 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 42f, 1f, 0f);

            var body = AddText(panel, FormatInscriptionEffect(stack) + "\n" + FormatInscriptionLandingSlots(character, stack.InstanceId), 24, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(body.rectTransform, -1f, -1f, 1f, 1f);

            if (!canLand)
            {
                var unavailable = AddText(panel, "该角色目前没有这种装备栏位可用", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                SetLayout(unavailable.rectTransform, -1f, 42f, 1f, 0f);
            }

            var actions = CreateContainer(panel, "InscriptionBookPickActions");
            SetLayout(actions, -1f, 54f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 10f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;

            if (canLand)
            {
                var put = CreateCompactTextButton(actions, "放入", -1f, 50f, AccentColor, delegate
                {
                    selectedSkillCultivationBookId = stack.InstanceId;
                    Destroy(overlay.gameObject);
                    ShowSkillCultivationPanel(character, -1);
                });
                ApplyDetailActionButtonFrame(put.GetComponent<RectTransform>());
            }

            var close = CreateCompactTextButton(actions, "返回", -1f, 50f, CardColor, delegate { Destroy(overlay.gameObject); });
            ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
        }

        private void ShowInscriptionWriteConfirm(CharacterInstance character)
        {
            if (modalLayer == null || character == null || string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
            {
                return;
            }

            var possibleSlots = GetInscriptionLandingSlotIndexes(character, selectedSkillCultivationBookId);
            if (possibleSlots.Count == 0)
            {
                AddLog("该角色目前没有这种装备栏位可用");
                return;
            }

            var bookId = selectedSkillCultivationBookId;
            OpenModalLayer();
            var mask = CreatePanel(modalLayer, "InscriptionConfirmMask", new Color(0f, 0f, 0f, 0.62f));
            Stretch(mask);

            var panel = CreatePanel(modalLayer, "InscriptionConfirmPanel", PanelColor);
            panel.anchorMin = new Vector2(0.08f, 0.22f);
            panel.anchorMax = new Vector2(0.92f, 0.78f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var title = AddText(panel, "确认穿戴", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            title.raycastTarget = false;
            SetLayout(title.rectTransform, -1f, 40f, 1f, 0f);
            var body = AddText(panel, "本次操作将左侧装备随机替换角色已有的装备栏位且不可逆，确认么？", 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            body.raycastTarget = false;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetLayout(body.rectTransform, -1f, 68f, 1f, 0f);

            BuildInscriptionConfirmPreview(panel, character, bookId);

            var actions = CreateContainer(panel, "InscriptionConfirmActions");
            SetLayout(actions, -1f, 56f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 10f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;

            var ok = CreateCompactTextButton(actions, "确定", -1f, 52f, AccentColor, delegate
            {
                var result = runtime.UseInscription(bookId, character.InstanceId);
                if (!result.Success)
                {
                    AddLog(FormatInventoryReason(result.Reason));
                    ShowSkillCultivationPanel(character, -1);
                    return;
                }

                pendingInscriptionAnimationResult = result;
                SaveGameSilently();
                RefreshAll();
                ShowSkillCultivationPanel(character, -1);
            });
            ApplyDetailActionButtonFrame(ok.GetComponent<RectTransform>());

            var cancel = CreateCompactTextButton(actions, "取消", -1f, 52f, CardColor, delegate { ShowSkillCultivationPanel(character, -1); });
            ApplyDetailActionButtonFrame(cancel.GetComponent<RectTransform>());
        }

        private void BuildInscriptionConfirmPreview(RectTransform parent, CharacterInstance character, string bookId)
        {
            var row = CreateContainer(parent, "InscriptionConfirmPreview");
            SetLayout(row, -1f, 120f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            var source = CreatePanel(row, "ConfirmSourceBook", AccentColor);
            source.GetComponent<Image>().raycastTarget = false;
            SetLayout(source, 76f, 76f, 0f, 0f);
            ApplyDetailGridCellStyle(source);
            AddDetailGridCellIcon(source, ResolveInscriptionIconKey(bookId), 10f);

            var arrow = AddText(row, ">", 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            arrow.raycastTarget = false;
            SetLayout(arrow.rectTransform, 34f, 76f, 0f, 0f);

            foreach (var slotIndexText in GetInscriptionLandingSlotIndexes(character, bookId))
            {
                if (!int.TryParse(slotIndexText, out var slotIndex))
                {
                    continue;
                }

                var slotState = FindInscriptionSlot(character, slotIndex);
                var slot = CreatePanel(row, "ConfirmTargetSlot" + slotIndex, CardColor);
                slot.GetComponent<Image>().raycastTarget = false;
                SetLayout(slot, 58f, 58f, 0f, 0f);
                ApplyDetailGridCellStyle(slot);
                if (slotState != null && !string.IsNullOrWhiteSpace(slotState.InscriptionInstanceId))
                {
                    AddDetailGridCellIcon(slot, ResolveInscriptionIconKey(slotState.InscriptionInstanceId), 8f);
                }
                else
                {
                    AddCompactText(slot, "空", 18, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                }
            }
        }

        private IEnumerator PlayInscriptionWriteResultAnimation(RectTransform panel, InventoryOperationResult result)
        {
            var source = FindChildRect(panel, "PendingInscriptionSlot");
            var target = FindChildRect(panel, "PreviewInscriptionSlot" + result.SlotIndex);
            if (source != null)
            {
                var start = source.anchoredPosition;
                for (var i = 0; i < 5; i++)
                {
                    source.anchoredPosition = start + new Vector2(i % 2 == 0 ? -5f : 5f, 0f);
                    yield return new WaitForSeconds(0.045f);
                }

                source.anchoredPosition = start;
            }

            if (source != null && target != null)
            {
                var flyer = CreatePanel(panel, "InscriptionFlyingIcon", AccentColor);
                flyer.sizeDelta = new Vector2(64f, 64f);
                flyer.position = source.position;
                AddDetailGridCellIcon(flyer, ResolveInscriptionIconKey(result.AppliedInscriptionInstanceId), 8f);
                var startPosition = flyer.position;
                var endPosition = target.position;
                var elapsed = 0f;
                const float duration = 0.42f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    var t = Mathf.Clamp01(elapsed / duration);
                    flyer.position = Vector3.Lerp(startPosition, endPosition, EaseOut(t));
                    yield return null;
                }

                Destroy(flyer.gameObject);
            }

            ShowInscriptionSuccessToast(panel);
            yield return new WaitForSeconds(0.75f);
            selectedSkillCultivationBookId = string.Empty;
            var character = runtime.State.Characters.Find(item => item != null && item.InstanceId == selectedSkillCultivationCharacterId);
            if (character != null)
            {
                ShowSkillCultivationPanel(character, -1);
            }
        }

        private void ShowInscriptionSuccessToast(RectTransform parent)
        {
            var toast = CreatePanel(parent, "InscriptionSuccessToast", new Color(0.035f, 0.025f, 0.018f, 0.78f));
            toast.anchorMin = new Vector2(0.5f, 0.5f);
            toast.anchorMax = new Vector2(0.5f, 0.5f);
            toast.pivot = new Vector2(0.5f, 0.5f);
            toast.anchoredPosition = Vector2.zero;
            toast.sizeDelta = new Vector2(220f, 72f);
            var text = AddText(toast, "穿戴成功", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
        }

        private RectTransform FindChildRect(Transform root, string childName)
        {
            if (root == null)
            {
                return null;
            }

            foreach (Transform child in root)
            {
                if (child.name == childName)
                {
                    return child as RectTransform;
                }

                var nested = FindChildRect(child, childName);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

    }
}
