using SuperTower.Runtime.Data;
using SuperTower.Runtime.Territory;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildTerritoryAdventureEntry(RectTransform parent)
        {
            var row = CreatePanel(parent, "TerritoryAdventureEntry", CardColor);
            SetLayout(row, -1f, 58f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 6, 6);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            AddCardButton(row, delegate
            {
                selectedAdventureView = AdventureView.Territory;
                RefreshAll();
            });

            AddIconImage(row, "tower_flag", 42f);
            var text = AddText(row, Tr("TXT_UI_TERRITORY_TOWER_LIST"), 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 46f, 1f, 0f);
        }

        private void BuildTerritoryPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "TerritoryPanel", CardColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            BuildAdventureBackRow(panel, Tr("TXT_UI_TERRITORY_TOWER_LIST"), delegate
            {
                selectedAdventureView = AdventureView.Map;
                RefreshAll();
            });

            AddText(panel, Tr("TXT_UI_TERRITORY_TOWER_HINT"), 20, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            AddText(panel, "金币产出 " + runtime.GetTerritoryGoldPerMinute() + "/分钟，最多存 8 小时，主界面收取", 20, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            BuildTerritoryTimeMap(panel);
        }

        private void BuildTerritoryTimeMap(RectTransform parent)
        {
            var map = CreatePanel(parent, "PastTimeSpaceMap", new Color(0.13f, 0.12f, 0.10f, 1f));
            SetLayout(map, -1f, -1f, 1f, 1f);
            map.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            AddCardButton(map, delegate { });

            BuildTerritoryMapBackground(map);
            BuildWorldMapRoute(map, new Vector2(0.50f, 0.84f), new Vector2(0.23f, 0.66f), 0.26f);
            BuildWorldMapRoute(map, new Vector2(0.50f, 0.84f), new Vector2(0.76f, 0.66f), 0.26f);
            BuildWorldMapRoute(map, new Vector2(0.23f, 0.66f), new Vector2(0.25f, 0.43f), 0.22f);
            BuildWorldMapRoute(map, new Vector2(0.76f, 0.66f), new Vector2(0.74f, 0.43f), 0.22f);
            BuildWorldMapRoute(map, new Vector2(0.25f, 0.43f), new Vector2(0.50f, 0.24f), 0.26f);
            BuildWorldMapRoute(map, new Vector2(0.74f, 0.43f), new Vector2(0.50f, 0.24f), 0.26f);

            foreach (var territory in runtime.Store.TerritoryDefinitions)
            {
                if (territory != null)
                {
                    BuildTerritoryTowerMapNode(map, territory);
                }
            }
        }

        private void BuildTerritoryMapBackground(RectTransform parent)
        {
            BuildWorldMapLand(parent, "PastTimeSpaceLandNorth", new Vector2(0.50f, 0.72f), new Vector2(600f, 320f), new Color(0.28f, 0.29f, 0.20f, 1f));
            BuildWorldMapLand(parent, "PastTimeSpaceLandCenter", new Vector2(0.50f, 0.47f), new Vector2(690f, 410f), new Color(0.32f, 0.26f, 0.16f, 1f));
            BuildWorldMapLand(parent, "PastTimeSpaceLandSouth", new Vector2(0.50f, 0.22f), new Vector2(570f, 300f), new Color(0.22f, 0.20f, 0.23f, 1f));
        }

        private void BuildTerritoryTowerMapNode(RectTransform parent, TerritoryDefinitionRecord territory)
        {
            var state = runtime.GetTerritoryState(territory.Id);
            var cleared = state == null ? 0 : state.HighestClearedFloor;
            var nextFloor = Mathf.Clamp(cleared + 1, 1, Mathf.Max(1, territory.MaxFloor));
            var teamPower = runtime.GetTerritoryTeamPower(territory);
            var requiredPower = TerritoryService.GetAdmissionPowerRequired(territory, nextFloor);
            var lockReason = cleared >= territory.MaxFloor ? string.Empty : runtime.GetTerritoryLockReason(territory, nextFloor);
            var canChallenge = cleared < territory.MaxFloor
                && string.IsNullOrWhiteSpace(lockReason)
                && teamPower >= requiredPower;
            var canRepeat = cleared > 0 && runtime.State.Stamina >= TerritoryService.RepeatChallengeStaminaCost;
            var hasPendingGuard = state != null && state.PendingGuardSlots != null && state.PendingGuardSlots.Count > 0;

            var node = CreatePanel(parent, "PastTimeSpaceNode_" + territory.Id, canChallenge || canRepeat ? TerritoryMapNodeColor(territory) : EmptyCardColor);
            node.anchorMin = TerritoryMapAnchor(territory);
            node.anchorMax = node.anchorMin;
            node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = new Vector2(230f, hasPendingGuard ? 132f : 112f);
            node.anchoredPosition = Vector2.zero;
            AddCardButton(node, delegate { OpenTerritoryTowerEntry(territory.Id); });

            var layout = node.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var header = CreateContainer(node, "PastTimeSpaceNodeHeader");
            SetLayout(header, -1f, 38f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 6f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, TerritoryIconKey(territory), 34f);
            var title = AddText(header, runtime.Language.Get(territory.NameTextId), 19, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(title.rectTransform, -1f, 36f, 1f, 0f);

            var status = BuildTerritoryMapNodeStatus(territory, state, nextFloor, teamPower, requiredPower, lockReason);
            var detail = AddText(node, status, 16, FontStyle.Bold, canChallenge || canRepeat ? TextColor : MutedTextColor, TextAnchor.UpperLeft);
            detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            detail.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(detail.rectTransform, -1f, 46f, 1f, 0f);

            if (hasPendingGuard)
            {
                CreateCompactTextButton(node, Tr("TXT_UI_TERRITORY_ACCEPT_GUARD"), -1f, 30f, AccentColor, delegate { AcceptTerritoryGuard(territory.Id); });
            }
        }

        private string BuildTerritoryMapNodeStatus(TerritoryDefinitionRecord territory, SuperTower.Runtime.Player.TerritoryState state, int nextFloor, int teamPower, int requiredPower, string lockReason)
        {
            var cleared = state == null ? 0 : state.HighestClearedFloor;
            var action = string.IsNullOrWhiteSpace(lockReason)
                ? cleared >= territory.MaxFloor ? Tr("TXT_UI_CLEARED") : Tr("TXT_UI_TERRITORY_CHALLENGE")
                : Tr(lockReason);
            return Tr("TXT_UI_TERRITORY_FLOOR_PROGRESS", cleared, territory.MaxFloor)
                + "  "
                + Tr("TXT_UI_TERRITORY_NEXT_FLOOR", nextFloor)
                + "\n"
                + Tr("TXT_UI_TERRITORY_POWER_VALUE", teamPower, requiredPower)
                + "  "
                + BuildTerritoryElementRuleText(territory, nextFloor)
                + "\n"
                + action;
        }

        private void OpenTerritoryTowerEntry(string territoryId)
        {
            var territory = runtime.Store.TerritoryDefinitionById.TryGetValue(territoryId, out var record) ? record : null;
            if (territory == null)
            {
                AddLog("过去时空入口不存在：" + territoryId);
                return;
            }

            var state = runtime.GetTerritoryState(territory.Id);
            var cleared = state == null ? 0 : state.HighestClearedFloor;
            var nextFloor = Mathf.Clamp(cleared + 1, 1, Mathf.Max(1, territory.MaxFloor));
            var teamPower = runtime.GetTerritoryTeamPower(territory);
            var requiredPower = TerritoryService.GetAdmissionPowerRequired(territory, nextFloor);
            var lockReason = cleared >= territory.MaxFloor ? string.Empty : runtime.GetTerritoryLockReason(territory, nextFloor);
            var canChallenge = cleared < territory.MaxFloor
                && string.IsNullOrWhiteSpace(lockReason)
                && teamPower >= requiredPower;
            if (canChallenge)
            {
                ChallengeTerritoryTower(territory.Id);
                return;
            }

            if (cleared > 0)
            {
                RepeatTerritoryTower(territory.Id);
                return;
            }

            AddLog(string.IsNullOrWhiteSpace(lockReason) ? "队伍评分不足：" + teamPower + "/" + requiredPower : Tr(lockReason));
            RefreshAll();
        }

        private static Vector2 TerritoryMapAnchor(TerritoryDefinitionRecord territory)
        {
            if (territory == null || string.IsNullOrWhiteSpace(territory.Id))
            {
                return new Vector2(0.5f, 0.5f);
            }

            switch (territory.Id)
            {
                case "territory_beginner_tower": return new Vector2(0.50f, 0.84f);
                case "territory_water_tower": return new Vector2(0.23f, 0.66f);
                case "territory_fire_tower": return new Vector2(0.76f, 0.66f);
                case "territory_wind_tower": return new Vector2(0.25f, 0.43f);
                case "territory_ancient_rock_throne": return new Vector2(0.74f, 0.43f);
                case "territory_crimson_abyss": return new Vector2(0.30f, 0.22f);
                case "territory_soul_sanctum": return new Vector2(0.68f, 0.22f);
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        private static Color TerritoryMapNodeColor(TerritoryDefinitionRecord territory)
        {
            if (territory == null)
            {
                return CardColor;
            }

            if (territory.Id.Contains("water"))
            {
                return new Color(0.14f, 0.34f, 0.47f, 1f);
            }

            if (territory.Id.Contains("fire") || territory.Id.Contains("crimson"))
            {
                return new Color(0.48f, 0.18f, 0.10f, 1f);
            }

            if (territory.Id.Contains("wind"))
            {
                return new Color(0.18f, 0.38f, 0.19f, 1f);
            }

            if (territory.Id.Contains("soul"))
            {
                return new Color(0.27f, 0.18f, 0.34f, 1f);
            }

            if (territory.Id.Contains("rock"))
            {
                return new Color(0.38f, 0.31f, 0.20f, 1f);
            }

            return CardColor;
        }

        private void BuildTerritoryTowerRow(RectTransform parent, TerritoryDefinitionRecord territory)
        {
            var state = runtime.GetTerritoryState(territory.Id);
            var cleared = state == null ? 0 : state.HighestClearedFloor;
            var nextFloor = Mathf.Clamp(cleared + 1, 1, Mathf.Max(1, territory.MaxFloor));
            var teamPower = runtime.GetTerritoryTeamPower(territory);
            var requiredPower = TerritoryService.GetAdmissionPowerRequired(territory, nextFloor);
            var lockReason = cleared >= territory.MaxFloor ? string.Empty : runtime.GetTerritoryLockReason(territory, nextFloor);
            var canChallenge = cleared < territory.MaxFloor
                && string.IsNullOrWhiteSpace(lockReason)
                && teamPower >= requiredPower;
            var canRepeat = cleared > 0 && runtime.State.Stamina >= TerritoryService.RepeatChallengeStaminaCost;
            var actionLabel = canChallenge ? Tr("TXT_UI_TERRITORY_CHALLENGE") : "重复";

            var row = CreatePanel(parent, "TerritoryTowerRow", canChallenge || canRepeat ? CardColor : EmptyCardColor);
            SetLayout(row, -1f, 82f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 7, 7);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = false;

            AddIconImage(row, TerritoryIconKey(territory), 48f);
            var info = AddText(row, BuildTerritoryTowerText(territory, state, nextFloor, teamPower, requiredPower, lockReason), 19, FontStyle.Bold, canChallenge || canRepeat ? TextColor : MutedTextColor, TextAnchor.MiddleLeft);
            SetLayout(info.rectTransform, -1f, 68f, 1f, 0f);

            CreateCompactTextButton(row, actionLabel, 104f, 64f, canChallenge || canRepeat ? AccentColor : CardColor, delegate
            {
                if (canChallenge)
                {
                    ChallengeTerritoryTower(territory.Id);
                }
                else
                {
                    RepeatTerritoryTower(territory.Id);
                }
            });

            if (state != null && state.PendingGuardSlots != null && state.PendingGuardSlots.Count > 0)
            {
                CreateCompactTextButton(row, Tr("TXT_UI_TERRITORY_ACCEPT_GUARD"), 104f, 64f, AccentColor, delegate { AcceptTerritoryGuard(territory.Id); });
            }
        }

        private string BuildTerritoryTowerText(TerritoryDefinitionRecord territory, SuperTower.Runtime.Player.TerritoryState state, int nextFloor, int teamPower, int requiredPower, string lockReason)
        {
            var cleared = state == null ? 0 : state.HighestClearedFloor;
            var status = string.IsNullOrWhiteSpace(lockReason) ? Tr("TXT_UI_AVAILABLE") : Tr(lockReason);
            var elementRule = BuildTerritoryElementRuleText(territory, nextFloor);
            var guard = state != null && state.GuardSlots != null && state.GuardSlots.Count > 0
                ? Tr("TXT_UI_TERRITORY_GUARDED")
                : Tr("TXT_UI_TERRITORY_UNGUARDED");
            var reward = TerritoryService.GetLegionReputationReward(nextFloor);
            var goldRate = TerritoryService.GetGoldPerMinute(cleared);
            return runtime.Language.Get(territory.NameTextId)
                + "  "
                + Tr("TXT_UI_TERRITORY_FLOOR_PROGRESS", cleared, territory.MaxFloor)
                + "  "
                + Tr("TXT_UI_TERRITORY_NEXT_FLOOR", nextFloor)
                + "\n"
                + Tr("TXT_UI_TERRITORY_POWER_VALUE", teamPower, requiredPower)
                + "  "
                + elementRule
                + "  "
                + Tr("TXT_UI_TERRITORY_REPUTATION_REWARD", reward)
                + "  金币+" + goldRate + "/分钟"
                + "  "
                + guard
                + "  "
                + status;
        }

        private string BuildTerritoryElementRuleText(TerritoryDefinitionRecord territory, int floor)
        {
            var required = TerritoryService.GetRequiredElementCount(territory, floor);
            if (required <= 0)
            {
                return Tr("TXT_UI_TERRITORY_NO_ELEMENT_LIMIT");
            }

            return ElementName(territory.RequiredElement) + runtime.GetTerritoryElementCount(territory) + "/" + required;
        }

        private void ChallengeTerritoryTower(string territoryId)
        {
            HandleTerritoryChallengeResult(runtime.ChallengeTerritoryFloor(territoryId));
        }

        private void RepeatTerritoryTower(string territoryId)
        {
            HandleTerritoryChallengeResult(runtime.RepeatTerritoryFloor(territoryId));
        }

        private void HandleTerritoryChallengeResult(TerritoryClaimResult result)
        {
            if (!result.Success)
            {
                AddLog("挑战失败：" + Tr(result.Reason));
                RefreshAll();
                return;
            }

            AddLog(result.RepeatChallenge
                ? "重复挑战完成：第 " + result.ClearedFloor + " 层，体力-" + result.StaminaCost
                : Tr("TXT_UI_TERRITORY_CLEAR_LOG", result.ClearedFloor, result.SeasonReputationGained));
            if (!string.IsNullOrWhiteSpace(result.InscriptionInstanceId))
            {
                AddLog((result.FirstClear ? "首次通关奖励：" : "重复挑战掉落：") + "成品装备 x1");
            }
            if (result.PendingGuardChoice)
            {
                AddLog(Tr("TXT_UI_TERRITORY_PENDING_GUARD_LOG"));
            }

            SaveGameSilently();
            RefreshAll();
        }

        private void AcceptTerritoryGuard(string territoryId)
        {
            if (runtime.AcceptTerritoryPendingGuard(territoryId))
            {
                AddLog(Tr("TXT_UI_TERRITORY_ACCEPT_GUARD_LOG"));
                SaveGameSilently();
            }

            RefreshAll();
        }

        private static string TerritoryIconKey(TerritoryDefinitionRecord territory)
        {
            if (territory == null || string.IsNullOrWhiteSpace(territory.IconId))
            {
                return "tower";
            }

            if (territory.IconId.Contains("fire"))
            {
                return "role_fire_attack";
            }

            if (territory.IconId.Contains("water"))
            {
                return "role_water_defense";
            }

            if (territory.IconId.Contains("wind"))
            {
                return "role_wind_support";
            }

            if (territory.IconId.Contains("soul"))
            {
                return "fusion";
            }

            return "tower";
        }

        private static string ElementName(string element)
        {
            switch (element)
            {
                case "Water": return "水";
                case "Fire": return "火";
                case "Wind": return "风";
                case "Light": return "光";
                case "Dark": return "暗";
                default: return "";
            }
        }
    }
}
