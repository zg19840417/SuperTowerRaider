using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Events;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Tower;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private const int EventButtonFontMax = 30;
        private const int EventButtonFontMin = 24;
        private const int EventSmallButtonFontMax = 28;
        private const int EventSmallButtonFontMin = 22;
        private const int EventBodyFontSize = 30;
        private const int EventTitleFontSize = 32;
        private const float EventTabBarHeight = 76f;
        private const float EventTabButtonHeight = 70f;
        private const float EventRefreshRowHeight = 44f;
        private const float EventExplorationRowHeight = 46f;
        private const float EventRowHeight = 146f;
        private const float EventRowIconSize = 36f;
        private const float EventInfoBadgeWidth = 88f;
        private const float EventInfoBadgeHeight = 40f;
        private static readonly Color EventBoardColor = new Color(0.255f, 0.175f, 0.092f, 0.98f);
        private static readonly Color EventPaperColor = new Color(0.555f, 0.405f, 0.215f, 0.96f);
        private static readonly Color EventPaperMutedColor = new Color(0.300f, 0.205f, 0.108f, 0.84f);
        private static readonly Color EventPaperEdgeColor = new Color(0.420f, 0.285f, 0.135f, 0.62f);
        private static readonly Color EventPinColor = new Color(0.900f, 0.630f, 0.205f, 0.95f);
        private static readonly Color EventBadgeColor = new Color(0.235f, 0.155f, 0.078f, 0.90f);
        private static readonly Color EventStorageTrackColor = new Color(0.165f, 0.108f, 0.056f, 0.88f);

        private void BuildEventPanel(RectTransform parent)
        {
            runtime.RefreshEvents();
            AddSectionHeader(parent, Tr("TXT_UI_EVENT"), "nav_explore");

            var panel = CreatePanel(parent, "EventPanel", EventBoardColor);
            ApplyBattleCardShape(panel, EventBoardColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 14, 14);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var content = CreateContainer(panel, "EventContent");
            SetLayout(content, -1f, -1f, 1f, 1f);
            var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 10f;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandHeight = false;

            if (eventListTabSelected)
            {
                BuildEventListTab(content);
            }
            else
            {
                BuildEventGarrisonTab(content);
            }

            BuildEventTabs(panel);
        }

        private void BuildEventTabs(RectTransform parent)
        {
            var tabs = CreateContainer(parent, "EventTabs");
            SetLayout(tabs, -1f, EventTabBarHeight, 1f, 0f);
            var layout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreateEventButton(tabs, Tr("TXT_UI_EVENT_LIST"), -1f, EventTabButtonHeight, eventListTabSelected ? AccentColor : EventPaperColor, delegate
            {
                eventListTabSelected = true;
                RefreshAll();
            });
            CreateEventButton(tabs, Tr("TXT_UI_EVENT_GARRISON_TAB_COUNT", runtime.State.EventGarrisons.Count, EventService.MaxGarrisonCount), -1f, EventTabButtonHeight, eventListTabSelected ? EventPaperColor : AccentColor, delegate
            {
                eventListTabSelected = false;
                RefreshAll();
            });
        }

        private void BuildEventListTab(RectTransform parent)
        {
            var events = runtime.GetEvents();
            var refresh = AddText(parent, BuildEventRefreshLine(), EventBodyFontSize, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            SetLayout(refresh.rectTransform, -1f, EventRefreshRowHeight, 1f, 0f);

            var exploration = AddText(parent, BuildEventExplorationLine(), EventBodyFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(exploration.rectTransform, -1f, EventExplorationRowHeight, 1f, 0f);

            var list = CreateEventScrollList(parent, "EventList");

            if (events.Count == 0)
            {
                BuildEmptyCard(list, Tr("TXT_UI_EVENT_EMPTY"), Tr("TXT_UI_EVENT_EMPTY_HINT"), "nav_explore", 150f);
                return;
            }

            foreach (var evt in events)
            {
                BuildEventRow(list, evt);
            }
        }

        private void BuildEventRow(RectTransform parent, EventInstance evt)
        {
            var row = CreatePanel(parent, "EventRow_" + evt.EventId, EventPaperColor);
            ApplyBattleCardShape(row, EventPaperColor);
            SetLayout(row, -1f, EventRowHeight, 1f, 0f);
            AddCardButton(row, delegate { OpenEventPreview(evt.EventId); });
            AddEventPaperDecoration(row);

            var layout = row.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 12, 12);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(row, "EventRowHeader");
            SetLayout(header, -1f, 52f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 9f;
            headerLayout.childAlignment = TextAnchor.MiddleLeft;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandHeight = false;
            headerLayout.childForceExpandWidth = false;

            var pin = CreatePanel(header, "EventPinMark", EventPinColor);
            pin.GetComponent<Image>().raycastTarget = false;
            ApplyBattleCardShape(pin, EventPinColor);
            SetLayout(pin, 18f, 34f, 0f, 0f);

            AddIconImage(header, "tower_gate", EventRowIconSize);
            var title = AddText(header, EventText(evt.NameTextId, evt.Name), EventTitleFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(title.rectTransform, -1f, 50f, 1f, 0f);

            var badges = CreateContainer(header, "EventBadges");
            SetLayout(badges, 314f, EventInfoBadgeHeight, 0f, 0f);
            var badgeLayout = badges.gameObject.AddComponent<HorizontalLayoutGroup>();
            badgeLayout.spacing = 7f;
            badgeLayout.childAlignment = TextAnchor.MiddleRight;
            badgeLayout.childControlWidth = false;
            badgeLayout.childControlHeight = true;
            badgeLayout.childForceExpandWidth = false;
            badgeLayout.childForceExpandHeight = false;
            BuildEventInfoBadge(badges, "tower", evt.Level.ToString(), AccentColor);
            BuildEventInfoBadge(badges, "team", evt.RequiredMembers.ToString(), TextColor);
            BuildEventInfoBadge(badges, QualityIconKey(evt.Difficulty), evt.Difficulty, QualityColor(evt.Difficulty), 112f);

            var desc = AddText(row, EventText(evt.ShortDescriptionTextId, evt.ShortDescription), 26, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(desc.rectTransform, -1f, 58f, 1f, 0f);
        }

        private void BuildEventInfoBadge(RectTransform parent, string iconKey, string value, Color valueColor, float width = EventInfoBadgeWidth)
        {
            var badge = CreatePanel(parent, "EventInfoBadge", EventBadgeColor);
            badge.GetComponent<Image>().raycastTarget = false;
            ApplyBattleCardShape(badge, EventBadgeColor);
            SetLayout(badge, width, EventInfoBadgeHeight, 0f, 0f);
            var layout = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 4, 4);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            AddIconImage(badge, iconKey, 27f);
            var text = AddText(badge, value, 25, FontStyle.Bold, valueColor, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(text.rectTransform, width - 44f, 32f, 0f, 0f);
        }

        private void AddEventPaperDecoration(RectTransform row)
        {
            var topTape = CreatePanel(row, "EventPaperTopTape", EventPaperEdgeColor);
            topTape.GetComponent<Image>().raycastTarget = false;
            var topTapeLayout = topTape.gameObject.AddComponent<LayoutElement>();
            topTapeLayout.ignoreLayout = true;
            topTape.anchorMin = new Vector2(0.08f, 1f);
            topTape.anchorMax = new Vector2(0.32f, 1f);
            topTape.pivot = new Vector2(0.5f, 1f);
            topTape.offsetMin = new Vector2(0f, -10f);
            topTape.offsetMax = new Vector2(0f, -2f);

            var corner = CreatePanel(row, "EventPaperCornerFold", EventPaperEdgeColor);
            corner.GetComponent<Image>().raycastTarget = false;
            var cornerLayout = corner.gameObject.AddComponent<LayoutElement>();
            cornerLayout.ignoreLayout = true;
            corner.anchorMin = new Vector2(1f, 1f);
            corner.anchorMax = new Vector2(1f, 1f);
            corner.pivot = new Vector2(1f, 1f);
            corner.sizeDelta = new Vector2(34f, 22f);
            corner.anchoredPosition = new Vector2(-10f, -10f);
        }

        private void OpenEventPreview(string eventId)
        {
            selectedEventId = eventId ?? string.Empty;
            selectedEventTeamCharacterIds.Clear();
            ShowEventPreviewModal(runtime.GetEvent(selectedEventId));
        }

        private void ShowEventPreviewModal(EventInstance evt)
        {
            if (evt == null || modalLayer == null)
            {
                AddLog(Tr("TXT_EVENT_ERROR_NOT_FOUND"));
                return;
            }

            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "EventPreviewMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "EventPreviewPanel", PanelColor);
            panel.anchorMin = new Vector2(0.05f, 0.10f);
            panel.anchorMax = new Vector2(0.95f, 0.90f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            BuildEventModalHeader(panel, EventText(evt.NameTextId, evt.Name), delegate { HideDetailModal(); });
            AddText(panel, evt.Difficulty + "  Lv." + evt.Level + "  " + Tr("TXT_UI_EVENT_REQUIRED_MEMBERS", evt.RequiredMembers), EventBodyFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            AddText(panel, EventText(evt.DetailDescriptionTextId, evt.DetailDescription), EventBodyFontSize, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            AddText(panel, Tr("TXT_UI_EVENT_CONDITION_LABEL") + "  " + FormatEventCondition(evt), EventBodyFontSize, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            BuildEventBossPreview(panel, evt);
            AddText(panel, Tr("TXT_UI_EVENT_REWARD_LABEL") + "  " + Tr("TXT_UI_EVENT_REWARD_FORMAT", evt.VictoryGold, evt.RewardQualityId), EventBodyFontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            AddText(panel, Tr("TXT_UI_EVENT_GARRISON_RATE_LABEL") + "  " + evt.GoldPerMinute + Tr("TXT_UI_GOLD_PER_MINUTE"), EventBodyFontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            BuildEventLineup(panel, evt);

            var actions = CreateContainer(panel, "EventPreviewActions");
            SetLayout(actions, -1f, 70f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            CreateEventButton(actions, Tr("TXT_UI_EVENT_SELECT_TEAM"), -1f, 66f, CardColor, delegate { ShowEventTeamPicker(evt); });
            CreateEventButton(actions, Tr("TXT_UI_EVENT_CHALLENGE"), -1f, 66f, CanStartEvent(evt) ? AccentColor : EmptyCardColor, delegate { StartEventRun(evt); });
        }

        private void BuildEventModalHeader(RectTransform parent, string title, UnityEngine.Events.UnityAction onClose)
        {
            var header = CreateContainer(parent, "EventModalHeader");
            SetLayout(header, -1f, 58f, 1f, 0f);
            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            AddIconImage(header, "nav_explore", 46f);
            var text = AddText(header, title, 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 54f, 1f, 0f);
            CreateEventButton(header, "X", 58f, 54f, CardColor, onClose, true);
        }

        private void BuildEventBossPreview(RectTransform parent, EventInstance evt)
        {
            var boss = CreateEventBossPreviewCharacter(evt);
            if (boss == null)
            {
                AddText(parent, Tr("TXT_UI_EVENT_BOSS_LABEL") + "  " + FormatEventBoss(evt), EventBodyFontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
                return;
            }

            var row = CreatePanel(parent, "EventBossPreview", EmptyCardColor);
            SetLayout(row, -1f, 252f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            var cardHost = CreateContainer(row, "EventBossCardHost");
            SetLayout(cardHost, 180f, 232f, 0f, 0f);
            var unit = BuildCharacterDisplayUnit(boss);
            BuildCharacterRosterCardVisual(cardHost, unit, delegate
            {
                ShowCharacterDetailModal(boss, false, delegate { ShowEventPreviewModal(evt); });
            }, CharacterCardProfile.Preview);

            var info = CreateContainer(row, "EventBossInfo");
            SetLayout(info, -1f, 232f, 1f, 0f);
            var infoLayout = info.gameObject.AddComponent<VerticalLayoutGroup>();
            infoLayout.spacing = 8f;
            infoLayout.childControlWidth = true;
            infoLayout.childControlHeight = false;

            AddText(info, Tr("TXT_UI_EVENT_BOSS_LABEL") + "  " + FullCharacterName(boss), EventTitleFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            var detail = AddText(info, EventText(evt.BossDescriptionTextId, evt.BossDescription), EventBodyFontSize, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            detail.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(detail.rectTransform, -1f, 120f, 1f, 0f);
        }

        private void BuildEventLineup(RectTransform parent, EventInstance evt)
        {
            var row = CreatePanel(parent, "EventLineup", EmptyCardColor);
            SetLayout(row, -1f, 78f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = false;

            AddText(row, Tr("TXT_UI_EVENT_TEAM"), EventBodyFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            for (var i = 0; i < evt.RequiredMembers; i++)
            {
                var character = i < selectedEventTeamCharacterIds.Count ? FindCharacter(selectedEventTeamCharacterIds[i]) : null;
                var cell = CreatePanel(row, "EventLineupSlot", character == null ? BackgroundColor : CardColor);
                SetLayout(cell, 58f, 58f, 0f, 0f);
                if (character == null)
                {
                    AddText(cell, "+", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                }
                else
                {
                    AddIconImage(cell, RoleIconKey(character.Element, character.Profession), 38f);
                }
                AddCardButton(cell, delegate { ShowEventTeamPicker(evt); });
            }
        }

        private void ShowEventTeamPicker(EventInstance evt)
        {
            if (evt == null || modalLayer == null)
            {
                return;
            }

            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "EventTeamMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var panel = CreatePanel(modalLayer, "EventTeamPanel", PanelColor);
            panel.anchorMin = new Vector2(0.04f, 0.08f);
            panel.anchorMax = new Vector2(0.96f, 0.92f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            BuildEventModalHeader(panel, Tr("TXT_UI_EVENT_SELECT_TEAM"), delegate { ShowEventPreviewModal(evt); });
            AddText(panel, Tr("TXT_UI_EVENT_TEAM_COUNT", selectedEventTeamCharacterIds.Count, evt.RequiredMembers), EventBodyFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            BuildEventLineup(panel, evt);

            var content = CreateScrollGrid(panel, "EventTeamGrid", -1f, 3);
            foreach (var character in runtime.State.Characters)
            {
                if (character != null)
                {
                    BuildEventCharacterChoice(content, character, evt);
                }
            }

            var actions = CreateContainer(panel, "EventTeamActions");
            SetLayout(actions, -1f, 70f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            CreateEventButton(actions, Tr("TXT_UI_CANCEL"), -1f, 66f, CardColor, delegate { ShowEventPreviewModal(evt); });
            CreateEventButton(actions, Tr("TXT_UI_CONFIRM"), -1f, 66f, CanStartEvent(evt) ? AccentColor : EmptyCardColor, delegate { ShowEventPreviewModal(evt); });
        }

        private void BuildEventCharacterChoice(RectTransform parent, CharacterInstance character, EventInstance evt)
        {
            var selected = selectedEventTeamCharacterIds.Contains(character.InstanceId);
            var occupied = GetEventCharacterStatus(character) != "Free";
            var row = CreatePanel(parent, "EventCharacterChoice", occupied ? EmptyCardColor : selected ? AccentColor : CardColor);
            AddCardButton(row, delegate
            {
                if (occupied)
                {
                    return;
                }

                if (selected)
                {
                    selectedEventTeamCharacterIds.Remove(character.InstanceId);
                }
                else if (selectedEventTeamCharacterIds.Count < evt.RequiredMembers)
                {
                    selectedEventTeamCharacterIds.Add(character.InstanceId);
                }

                ShowEventTeamPicker(evt);
            });

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            AddIconImage(row, RoleIconKey(character.Element, character.Profession), 44f);
            var status = FormatEventCharacterStatus(character);
            var text = AddText(row, FullCharacterName(character) + "\n" + status, EventBodyFontSize, FontStyle.Bold, occupied ? MutedTextColor : TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(text.rectTransform, -1f, 82f, 1f, 0f);
        }

        private void StartEventRun(EventInstance evt)
        {
            if (evt == null || dungeonBattlePlaying || battlePlaying)
            {
                AddLog(Tr("TXT_EVENT_ERROR_BATTLE_BUSY"));
                return;
            }

            if (!CanStartEvent(evt))
            {
                AddLog(Tr("TXT_EVENT_ERROR_TEAM_COUNT", evt.RequiredMembers));
                ShowEventPreviewModal(evt);
                return;
            }

            var result = runtime.CreateEventRunPlan(evt.EventId, new List<string>(selectedEventTeamCharacterIds));
            lastEventRunResult = result;
            if (!result.Success)
            {
                AddLog(Tr("TXT_UI_EVENT_FAILED") + ": " + FormatEventReason(result.Reason, evt.RequiredMembers));
                ShowEventPreviewModal(evt);
                return;
            }

            HideDetailModal();
            AddLog(Tr("TXT_UI_EVENT_START_LOG", EventText(evt.NameTextId, evt.Name)), false);
            if (dungeonBattleCoroutine != null)
            {
                StopCoroutine(dungeonBattleCoroutine);
            }

            dungeonBattleCoroutine = StartCoroutine(PlayEventRunResult(result));
        }

        private IEnumerator PlayEventRunResult(EventRunResult result)
        {
            if (result == null || result.Records == null || result.Records.Count == 0)
            {
                yield break;
            }

            autoMonsterRunning = false;
            dungeonBattlePlaying = true;
            activePanel = MainPanel.Tower;
            battleTimeLimitReached = false;
            battleTimerRemaining = BattleTimeLimitSeconds;
            RefreshAll();

            var win = false;
            foreach (var record in result.Records)
            {
                if (battleTimeLimitReached)
                {
                    win = false;
                    break;
                }

                if (record == null || record.Battle == null || record.Setup == null)
                {
                    continue;
                }

                var run = new TowerRunResult
                {
                    Setup = record.Setup,
                    Battle = record.Battle,
                };

                yield return PlayResolvedBattle(run, record.Boss, null, true);
                if (battleTimeLimitReached || record.Battle.Status != BattleResultStatus.PlayerWin)
                {
                    win = false;
                    break;
                }

                win = record.Boss;
            }

            activeBattle = null;
            battlePlaying = false;
            bossBattleActive = false;
            dungeonBattlePlaying = false;
            dungeonBattleCoroutine = null;
            battleTimerRemaining = 0f;
            battleTimeLimitReached = false;

            if (win)
            {
                var rewards = runtime.SettleEventVictory(result);
                result.Rewards = rewards;
                SaveGameSilently();
                RefreshStatus();
                if (HasHudRewards(rewards))
                {
                    yield return ShowBattleHudNotice(Tr("TXT_UI_EVENT_VICTORY_REWARD"), rewards, 1.35f);
                }

                ShowEventVictoryChoice(result);
            }
            else
            {
                AddLog(Tr("TXT_UI_EVENT_FAILED"));
                SaveGameSilently();
                activePanel = MainPanel.Dungeon;
                RefreshAll();
                EnsureTowerAutomationRunning();
            }
        }

        private void ShowEventVictoryChoice(EventRunResult result)
        {
            if (modalLayer == null || result == null || result.Event == null)
            {
                return;
            }

            activePanel = MainPanel.Dungeon;
            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "EventVictoryMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);

            var panel = CreatePanel(modalLayer, "EventVictoryPanel", PanelColor);
            panel.anchorMin = new Vector2(0.08f, 0.28f);
            panel.anchorMax = new Vector2(0.92f, 0.72f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 18, 18);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            AddText(panel, Tr("TXT_UI_EVENT_VICTORY_TITLE"), 32, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            AddText(panel, Tr("TXT_UI_EVENT_VICTORY_BODY", FormatDungeonRewards(result.Rewards)), 22, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            AddText(panel, Tr("TXT_UI_EVENT_GARRISON_RATE_LABEL") + "  " + result.Event.GoldPerMinute + Tr("TXT_UI_GOLD_PER_MINUTE"), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);

            var actions = CreateContainer(panel, "EventVictoryActions");
            SetLayout(actions, -1f, 70f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            CreateEventButton(actions, Tr("TXT_UI_EVENT_ABANDON_GARRISON"), -1f, 66f, CardColor, delegate
            {
                HideDetailModal();
                RefreshAll();
                EnsureTowerAutomationRunning();
            });
            CreateEventButton(actions, Tr("TXT_UI_EVENT_GARRISON"), -1f, 66f, AccentColor, delegate { TryCreateEventGarrison(result, string.Empty); });
        }

        private void TryCreateEventGarrison(EventRunResult result, string replaceGarrisonId)
        {
            var create = runtime.CreateEventGarrison(result, replaceGarrisonId);
            if (!create.Success && create.Reason == "TXT_EVENT_ERROR_GARRISON_FULL")
            {
                ShowEventReplaceGarrisonModal(result);
                return;
            }

            if (!create.Success)
            {
                AddLog(FormatEventReason(create.Reason, result == null || result.Event == null ? 0 : result.Event.RequiredMembers));
                return;
            }

            AddLog(Tr("TXT_UI_EVENT_GARRISON_SUCCESS"));
            HideDetailModal();
            eventListTabSelected = false;
            SaveGameSilently();
            RefreshAll();
            EnsureTowerAutomationRunning();
        }

        private void ShowEventReplaceGarrisonModal(EventRunResult result)
        {
            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "EventReplaceMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var panel = CreatePanel(modalLayer, "EventReplacePanel", PanelColor);
            panel.anchorMin = new Vector2(0.07f, 0.16f);
            panel.anchorMax = new Vector2(0.93f, 0.84f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            BuildEventModalHeader(panel, Tr("TXT_UI_EVENT_REPLACE_GARRISON"), delegate { ShowEventVictoryChoice(result); });
            AddText(panel, Tr("TXT_UI_EVENT_REPLACE_HINT"), EventBodyFontSize, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            foreach (var garrison in runtime.State.EventGarrisons)
            {
                BuildEventReplaceGarrisonRow(panel, result, garrison);
            }
        }

        private void BuildEventReplaceGarrisonRow(RectTransform parent, EventRunResult result, EventGarrisonState garrison)
        {
            var row = CreatePanel(parent, "EventReplaceGarrisonRow", CardColor);
            SetLayout(row, -1f, 94f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            AddIconImage(row, "tower_flag", 50f);
            var text = AddText(row, EventText(garrison.EventName, garrison.EventName) + "  " + garrison.PendingGold + Tr("TXT_UI_GOLD_SUFFIX"), EventBodyFontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 70f, 1f, 0f);
            CreateEventButton(row, Tr("TXT_UI_EVENT_REPLACE"), 118f, 66f, AccentColor, delegate { TryCreateEventGarrison(result, garrison.GarrisonId); });
        }

        private void BuildEventGarrisonTab(RectTransform parent)
        {
            runtime.RefreshEvents();
            var list = CreateEventScrollList(parent, "EventGarrisonList");

            var garrisons = runtime.State.EventGarrisons;
            AddText(list, Tr("TXT_UI_EVENT_GARRISON_LIMIT", garrisons.Count, EventService.MaxGarrisonCount), EventBodyFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            if (garrisons.Count == 0)
            {
                BuildEmptyCard(list, Tr("TXT_UI_EVENT_NO_GARRISON"), Tr("TXT_UI_EVENT_NO_GARRISON_HINT"), "tower_flag", 160f);
                return;
            }

            foreach (var garrison in garrisons)
            {
                BuildEventGarrisonRow(list, garrison);
            }
        }

        private void BuildEventGarrisonRow(RectTransform parent, EventGarrisonState garrison)
        {
            var row = CreatePanel(parent, "EventGarrisonRow_" + garrison.GarrisonId, EventPaperColor);
            ApplyBattleCardShape(row, EventPaperColor);
            row.GetComponent<Image>().raycastTarget = false;
            SetLayout(row, -1f, 188f, 1f, 0f);
            var layout = row.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var progress = Mathf.Clamp01(garrison.StoredSeconds / (float)EventService.StorageMaxSeconds);
            AddText(row, EventText(garrison.EventName, garrison.EventName) + "  " + garrison.Difficulty + "  Lv." + garrison.Level, EventTitleFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            AddText(row, BuildGarrisonTeamText(garrison) + "  " + Tr("TXT_UI_EVENT_STORED_GOLD", garrison.PendingGold), EventBodyFontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);

            var bar = CreatePanel(row, "EventStorageBar", EventStorageTrackColor);
            ApplyBattleCardShape(bar, EventStorageTrackColor);
            bar.GetComponent<Image>().raycastTarget = false;
            SetLayout(bar, -1f, 18f, 1f, 0f);
            var fill = CreatePanel(bar, "Fill", progress >= 1f ? AccentColor : new Color(0.52f, 0.78f, 0.36f, 1f));
            fill.GetComponent<Image>().raycastTarget = false;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(progress, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            var actions = CreateContainer(row, "EventGarrisonActions");
            SetLayout(actions, -1f, 60f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            CreateEventButton(actions, Tr("TXT_UI_EVENT_CLAIM"), -1f, 56f, garrison.PendingGold > 0 || progress >= 1f ? AccentColor : CardColor, delegate { ClaimEventGarrison(garrison.GarrisonId); });
            CreateEventButton(actions, Tr("TXT_UI_EVENT_RECALL"), -1f, 56f, CardColor, delegate { RecallEventGarrison(garrison.GarrisonId); });
        }

        private void ClaimEventGarrison(string garrisonId)
        {
            var result = runtime.ClaimEventGarrison(garrisonId);
            AddLog(result.Success ? Tr("TXT_UI_EVENT_CLAIM_LOG", result.Gold, result.InscriptionCount) : FormatEventReason(result.Reason, 0));
            if (result.Success)
            {
                SaveGameSilently();
            }
            RefreshAll();
        }

        private void RecallEventGarrison(string garrisonId)
        {
            var result = runtime.RecallEventGarrison(garrisonId);
            AddLog(result.Success ? Tr("TXT_UI_EVENT_RECALL_LOG", result.Gold, result.InscriptionCount) : FormatEventReason(result.Reason, 0));
            if (result.Success)
            {
                SaveGameSilently();
            }
            RefreshAll();
        }

        private bool CanStartEvent(EventInstance evt)
        {
            return evt != null && selectedEventTeamCharacterIds.Count == evt.RequiredMembers;
        }

        private CharacterInstance FindCharacter(string instanceId)
        {
            return runtime.State.Characters.Find(item => item != null && item.InstanceId == instanceId);
        }

        private string GetEventCharacterStatus(CharacterInstance character)
        {
            if (character == null)
            {
                return "Free";
            }

            if (character.TeamSlot > 0)
            {
                return "Main";
            }

            return runtime.IsEventGarrisoned(character.InstanceId) ? "Garrison" : "Free";
        }

        private string FormatEventCharacterStatus(CharacterInstance character)
        {
            switch (GetEventCharacterStatus(character))
            {
                case "Main": return Tr("TXT_UI_EVENT_STATUS_MAIN");
                case "Garrison": return Tr("TXT_UI_EVENT_STATUS_GARRISON");
                default: return Tr("TXT_UI_EVENT_STATUS_FREE");
            }
        }

        private string BuildGarrisonTeamText(EventGarrisonState garrison)
        {
            var builder = new StringBuilder();
            foreach (var id in garrison.CharacterInstanceIds)
            {
                var character = FindCharacter(id);
                if (character == null)
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append(" / ");
                }

                builder.Append(FullCharacterName(character));
            }

            return builder.Length == 0 ? Tr("TXT_UI_EVENT_TEAM") : builder.ToString();
        }

        private string BuildEventRefreshLine()
        {
            var remaining = runtime.State.EventList == null
                ? 0
                : Math.Max(0, runtime.State.EventList.NextRefreshUnixSeconds - CurrentUnixSecondsForUi());
            var hours = remaining / 3600;
            var minutes = (remaining % 3600) / 60;
            return Tr("TXT_UI_EVENT_REFRESH_REMAINING", hours, minutes);
        }

        private string BuildEventExplorationLine()
        {
            var level = runtime == null || runtime.State == null ? 1 : Math.Max(1, runtime.State.ExplorationLevel);
            var experience = runtime == null || runtime.State == null ? 0 : Math.Max(0, runtime.State.ExplorationExperience);
            var next = EventService.GetExplorationExperienceToNextLevel(level);
            return Tr("TXT_UI_EVENT_EXPLORATION_PROGRESS", level, experience, next);
        }

        private string FormatEventCondition(EventInstance evt)
        {
            if (evt == null)
            {
                return string.Empty;
            }

            if (evt.ConditionTextId == "TXT_EVENT_CONDITION_ENEMY_HP")
            {
                var bonus = (Math.Max(1, EventDifficultyValue(evt.Difficulty)) - 1) * 5;
                return Tr(evt.ConditionTextId, evt.RequiredMembers, bonus);
            }

            return EventText(evt.ConditionTextId, evt.ConditionText);
        }

        private string FormatEventBoss(EventInstance evt)
        {
            var bossName = evt.BossModelId;
            if (!string.IsNullOrWhiteSpace(evt.BossModelId) && runtime.Store.CharacterModelById.TryGetValue(evt.BossModelId, out var model))
            {
                bossName = runtime.Language.Get(model.NameTextId);
            }

            return bossName + ": " + EventText(evt.BossDescriptionTextId, evt.BossDescription);
        }

        private CharacterInstance CreateEventBossPreviewCharacter(EventInstance evt)
        {
            if (evt == null
                || runtime == null
                || runtime.Store == null
                || string.IsNullOrWhiteSpace(evt.BossModelId)
                || !runtime.Store.CharacterModelById.ContainsKey(evt.BossModelId))
            {
                return null;
            }

            try
            {
                var factory = new CharacterInstanceFactory(runtime.Store);
                var boss = factory.CreateEnemyBattleCharacter(
                    evt.BossModelId,
                    Math.Max(1, evt.Level),
                    RuntimeGameRules.RowBack,
                    2,
                    1f,
                    null,
                    "首领");
                boss.InstanceId = "event_boss:" + evt.EventId + ":" + evt.BossModelId;
                boss.Profession = RuntimeGameRules.ProfessionAllRound;
                boss.HpStatMultiplier = 2.5f * GetEventConditionHpMultiplier(evt);
                boss.AtkStatMultiplier = 1.75f;
                new CharacterAttributeCalculator(runtime.Store).RefreshRating(boss);
                return boss;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static float GetEventConditionHpMultiplier(EventInstance evt)
        {
            if (evt == null || evt.ConditionTextId != "TXT_EVENT_CONDITION_ENEMY_HP")
            {
                return 1f;
            }

            return 1f + Math.Max(0, EventDifficultyValue(evt.Difficulty) - 1) * 0.05f;
        }

        private string EventText(string textId, string fallback)
        {
            return string.IsNullOrWhiteSpace(textId) || !textId.StartsWith("TXT_", StringComparison.Ordinal)
                ? fallback
                : Tr(textId);
        }

        private string FormatEventReason(string reasonTextId, int requiredMembers)
        {
            if (string.IsNullOrWhiteSpace(reasonTextId))
            {
                return string.Empty;
            }

            return reasonTextId == "TXT_EVENT_ERROR_TEAM_COUNT"
                ? Tr(reasonTextId, requiredMembers)
                : Tr(reasonTextId);
        }

        private Button CreateEventButton(RectTransform parent, string label, float width, float height, Color color, UnityEngine.Events.UnityAction onClick, bool small = false)
        {
            var button = CreateCompactTextButton(parent, label, width, height, color, onClick);
            var text = button == null ? null : button.GetComponentInChildren<Text>();
            if (text != null)
            {
                ApplyButtonTextFit(
                    text,
                    small ? EventSmallButtonFontMax : EventButtonFontMax,
                    small ? EventSmallButtonFontMin : EventButtonFontMin);
            }

            return button;
        }

        private RectTransform CreateEventScrollList(RectTransform parent, string name)
        {
            var scroll = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scroll.transform.SetParent(parent, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            SetLayout(scrollRect, -1f, -1f, 1f, 1f);
            AddImage(scroll, EventPaperMutedColor);

            var viewport = CreatePanel(scrollRect, "Viewport", EmptyCardColor);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateContainer(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 14, 14);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollComponent = scroll.GetComponent<ScrollRect>();
            scrollComponent.viewport = viewport;
            scrollComponent.content = content;
            scrollComponent.horizontal = false;
            scrollComponent.vertical = true;
            scrollComponent.movementType = ScrollRect.MovementType.Clamped;
            scrollComponent.scrollSensitivity = 40f;
            scrollComponent.inertia = true;
            scrollComponent.decelerationRate = 0.12f;
            return content;
        }

        private static int EventDifficultyValue(string difficulty)
        {
            switch (difficulty)
            {
                case "SSR": return 4;
                case "SR": return 3;
                case "R": return 2;
                default: return 1;
            }
        }

        private static long CurrentUnixSecondsForUi()
        {
            return (long)Math.Floor((DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds);
        }
    }
}
