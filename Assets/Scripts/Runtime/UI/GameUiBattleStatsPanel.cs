using System;
using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void CaptureBattleHpSnapshot(BattleResult battle)
        {
            battleCurrentHpByUnitId.Clear();
            battleActionGaugeByUnitId.Clear();
            if (battle == null)
            {
                return;
            }

            foreach (var unit in battle.InitialUnits)
            {
                battleCurrentHpByUnitId[unit.UnitId] = unit.CurrentHp;
                battleActionGaugeByUnitId[unit.UnitId] = Mathf.Clamp01(unit.ActionGaugeRatio);
            }
        }

        private void ResetBattleRuntimeStats(BattleResult battle)
        {
            battleStatsByUnitId.Clear();
            battleStatsMetricRatios.Clear();
            if (battle == null)
            {
                return;
            }

            foreach (var unit in battle.InitialUnits)
            {
                var character = FindBattleUnit(unit.UnitId, unit.Side);
                battleStatsByUnitId[unit.UnitId] = new BattleRuntimeStats
                {
                    UnitId = unit.UnitId,
                    Side = unit.Side,
                    Name = ShortBattleUnitName(unit.UnitId, unit.Side),
                    Level = character == null ? 1 : character.Level,
                    Element = character == null ? RuntimeGameRules.ElementWater : ResolveCharacterElement(character),
                    Profession = character == null ? RuntimeGameRules.ProfessionAttack : ResolveCharacterProfession(character),
                };
            }
        }

        private void AccumulateBattleRuntimeStats(BattleActionLog log, BattleTargetChangeLog change)
        {
            if (log == null || change == null || string.IsNullOrWhiteSpace(change.TargetId))
            {
                return;
            }

            var delta = change.AfterHp - change.BeforeHp;
            if (delta == 0)
            {
                return;
            }

            if (!battleStatsByUnitId.TryGetValue(change.TargetId, out var targetStats))
            {
                targetStats = EnsureBattleRuntimeStats(change.TargetId, BattleSide.Enemy);
            }

            if (delta < 0)
            {
                var damage = -delta;
                targetStats.DamageTaken += damage;
                if (!string.IsNullOrWhiteSpace(log.ActorId)
                    && log.ActorId != change.TargetId
                    && TryGetBattleRuntimeStats(log.ActorId, out var actorStats))
                {
                    actorStats.DamageDealt += damage;
                }
            }
            else
            {
                targetStats.HealingTaken += delta;
                if (!string.IsNullOrWhiteSpace(log.ActorId)
                    && TryGetBattleRuntimeStats(log.ActorId, out var actorStats))
                {
                    actorStats.HealingDone += delta;
                }
            }
        }

        private bool TryGetBattleRuntimeStats(string unitId, out BattleRuntimeStats stats)
        {
            stats = null;
            if (string.IsNullOrWhiteSpace(unitId))
            {
                return false;
            }

            if (battleStatsByUnitId.TryGetValue(unitId, out stats))
            {
                return true;
            }

            var side = unitId.StartsWith("player-", StringComparison.Ordinal)
                ? BattleSide.Player
                : BattleSide.Enemy;
            stats = EnsureBattleRuntimeStats(unitId, side);
            return stats != null;
        }

        private BattleRuntimeStats EnsureBattleRuntimeStats(string unitId, BattleSide fallbackSide)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                return null;
            }

            if (battleStatsByUnitId.TryGetValue(unitId, out var stats))
            {
                return stats;
            }

            var character = FindBattleUnit(unitId, fallbackSide);
            stats = new BattleRuntimeStats
            {
                UnitId = unitId,
                Side = fallbackSide,
                Name = ShortBattleUnitName(unitId, fallbackSide),
                Level = character == null ? 1 : character.Level,
                Element = character == null ? RuntimeGameRules.ElementWater : ResolveCharacterElement(character),
                Profession = character == null ? RuntimeGameRules.ProfessionAttack : ResolveCharacterProfession(character),
            };
            battleStatsByUnitId[unitId] = stats;
            return stats;
        }

        private void BuildBattleStatsPanel(RectTransform parent)
        {
            battleStatsPanel = CreatePanel(parent, "BattleStatsPanel", new Color(0.090f, 0.064f, 0.038f, 0.88f));
            var layoutElement = battleStatsPanel.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
            battleStatsPanel.anchorMin = Vector2.zero;
            battleStatsPanel.anchorMax = Vector2.one;
            battleStatsPanel.pivot = new Vector2(0.5f, 0.5f);
            battleStatsPanel.offsetMin = Vector2.zero;
            battleStatsPanel.offsetMax = Vector2.zero;
            battleStatsPanel.SetAsLastSibling();

            RenderBattleStatsPanel();
        }

        private void RenderBattleStatsPanel()
        {
            if (battleStatsRenderCoroutine != null)
            {
                StopCoroutine(battleStatsRenderCoroutine);
                battleStatsRenderCoroutine = null;
            }

            if (battleStatsPanel == null || !battleStatsPanelVisible)
            {
                return;
            }

            var stats = new List<BattleRuntimeStats>(battleStatsByUnitId.Values);
            stats.Sort(CompareBattleRuntimeStats);
            var subtotalStats = BuildBattleStatsSubtotalRows(stats);
            var maxValue = 1;
            foreach (var item in stats)
            {
                maxValue = Math.Max(maxValue, item.DamageDealt);
                maxValue = Math.Max(maxValue, item.HealingDone);
                maxValue = Math.Max(maxValue, item.DamageTaken);
                maxValue = Math.Max(maxValue, item.HealingTaken);
            }

            var subtotalMaxValue = 1;
            foreach (var item in subtotalStats)
            {
                subtotalMaxValue = Math.Max(subtotalMaxValue, item.DamageDealt);
                subtotalMaxValue = Math.Max(subtotalMaxValue, item.HealingDone);
                subtotalMaxValue = Math.Max(subtotalMaxValue, item.DamageTaken);
                subtotalMaxValue = Math.Max(subtotalMaxValue, item.HealingTaken);
            }

            battleStatsPanel.offsetMin = Vector2.zero;
            battleStatsPanel.offsetMax = Vector2.zero;

            var rootLayout = battleStatsPanel.GetComponent<VerticalLayoutGroup>();
            if (rootLayout == null)
            {
                rootLayout = battleStatsPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            }
            rootLayout.padding = new RectOffset(12, 12, 8, 10);
            rootLayout.spacing = 4f;
            rootLayout.childControlWidth = true;
            rootLayout.childControlHeight = true;
            rootLayout.childForceExpandWidth = true;
            rootLayout.childForceExpandHeight = false;

            ClearChildren(battleStatsPanel);
            BuildBattleStatsTitleRow(battleStatsPanel);
            BuildBattleStatsColumnHeader(battleStatsPanel);

            var renderedVisualRows = 0;
            renderedVisualRows = BuildBattleStatsSideRows(battleStatsPanel, stats, BattleSide.Enemy, maxValue, renderedVisualRows);
            BuildBattleStatsEmptyRow(battleStatsPanel, renderedVisualRows, true);
            renderedVisualRows++;
            renderedVisualRows = BuildBattleStatsSideRows(battleStatsPanel, stats, BattleSide.Player, maxValue, renderedVisualRows);
            BuildBattleStatsEmptyRow(battleStatsPanel, renderedVisualRows, true);
            foreach (var subtotal in subtotalStats)
            {
                BuildBattleStatsTableRow(battleStatsPanel, subtotal, subtotalMaxValue);
            }

            ScheduleBattleStatsLayoutRefresh();
        }

        private void ScheduleBattleStatsLayoutRefresh()
        {
            if (battleStatsPanel == null)
            {
                return;
            }

            if (battleStatsRenderCoroutine != null)
            {
                StopCoroutine(battleStatsRenderCoroutine);
            }

            battleStatsRenderCoroutine = StartCoroutine(RefreshBattleStatsLayoutNextFrame());
        }

        private IEnumerator RefreshBattleStatsLayoutNextFrame()
        {
            yield return null;
            if (battleStatsPanel != null)
            {
                LayoutRebuilder.MarkLayoutForRebuild(battleStatsPanel);
            }

            battleStatsRenderCoroutine = null;
        }

        private int BuildBattleStatsSideRows(RectTransform parent, List<BattleRuntimeStats> stats, BattleSide side, int maxValue, int renderedVisualRows)
        {
            var renderedUnitRows = 0;
            for (var i = 0; i < stats.Count && renderedUnitRows < BattleStatsFixedRowsPerSide; i++)
            {
                if (stats[i].Side != side)
                {
                    continue;
                }

                BuildBattleStatsTableRow(parent, stats[i], maxValue);
                renderedUnitRows++;
                renderedVisualRows++;
            }

            while (renderedUnitRows < BattleStatsFixedRowsPerSide)
            {
                BuildBattleStatsEmptyRow(parent, renderedVisualRows, false);
                renderedUnitRows++;
                renderedVisualRows++;
            }

            return renderedVisualRows;
        }

        private static List<BattleRuntimeStats> BuildBattleStatsSubtotalRows(List<BattleRuntimeStats> stats)
        {
            var rows = new List<BattleRuntimeStats>();
            AppendBattleStatsSubtotalRow(rows, stats, BattleSide.Enemy, "敌方总计");
            AppendBattleStatsSubtotalRow(rows, stats, BattleSide.Player, "我方总计");
            return rows;
        }

        private static void AppendBattleStatsSubtotalRow(List<BattleRuntimeStats> rows, List<BattleRuntimeStats> stats, BattleSide side, string totalName)
        {
            var total = new BattleRuntimeStats
            {
                UnitId = side == BattleSide.Enemy ? "total_enemy" : "total_player",
                Side = side,
                Name = totalName,
                IsTotal = true,
            };

            var hasAny = false;
            foreach (var item in stats)
            {
                if (item.Side != side)
                {
                    continue;
                }

                hasAny = true;
                total.DamageDealt += item.DamageDealt;
                total.HealingDone += item.HealingDone;
                total.DamageTaken += item.DamageTaken;
                total.HealingTaken += item.HealingTaken;
            }

            if (hasAny)
            {
                rows.Add(total);
            }
        }

        private int CompareBattleRuntimeStats(BattleRuntimeStats left, BattleRuntimeStats right)
        {
            var side = GetBattleStatsSideSort(left.Side).CompareTo(GetBattleStatsSideSort(right.Side));
            if (side != 0)
            {
                return side;
            }

            return string.CompareOrdinal(left.UnitId, right.UnitId);
        }

        private static int GetBattleStatsSideSort(BattleSide side)
        {
            return side == BattleSide.Enemy ? 0 : 1;
        }

        private void BuildBattleStatsTitleRow(RectTransform parent)
        {
            var row = CreateContainer(parent, "StatsTitleRow");
            SetLayout(row, -1f, BattleStatsTitleRowHeight, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            var titleCell = CreatePanel(row, "StatsTitleCell", new Color(0.055f, 0.040f, 0.026f, 0.78f));
            titleCell.GetComponent<Image>().raycastTarget = false;
            SetLayout(titleCell, -1f, BattleStatsTitleRowHeight, 1f, 0f);
            var text = AddCompactText(titleCell, "实时统计", BattleStatsTitleFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            AddTextOutline(text);
            Stretch(text.rectTransform);

            var close = CreateCompactTextButton(row, "X", BattleStatsCloseButtonWidth, BattleStatsTitleRowHeight, EmptyCardColor, ToggleBattleStatsPanel);
            AddTextOutline(close.GetComponentInChildren<Text>());
            SetLayout(close.GetComponent<RectTransform>(), BattleStatsCloseButtonWidth, BattleStatsTitleRowHeight, 0f, 0f);
        }

        private void BuildBattleStatsColumnHeader(RectTransform parent)
        {
            var row = CreateContainer(parent, "StatsColumnHeader");
            SetLayout(row, -1f, 44f, 1f, 0f);
            AddBattleStatsTableLayout(row);
            BuildBattleStatsTextCell(row, "", BattleStatsNameColumnWidth, TextColor, TextAnchor.MiddleCenter, false, BattleStatsHeaderFontSize);
            BuildBattleStatsTextCell(row, "伤害", -1f, AccentColor, TextAnchor.MiddleCenter, true, BattleStatsHeaderFontSize);
            BuildBattleStatsTextCell(row, "承伤", -1f, AccentColor, TextAnchor.MiddleCenter, true, BattleStatsHeaderFontSize);
            BuildBattleStatsTextCell(row, "治疗", -1f, AccentColor, TextAnchor.MiddleCenter, true, BattleStatsHeaderFontSize);
            BuildBattleStatsTextCell(row, "受疗", -1f, AccentColor, TextAnchor.MiddleCenter, true, BattleStatsHeaderFontSize);
        }

        private void BuildBattleStatsTableRow(RectTransform parent, BattleRuntimeStats stats, int maxValue)
        {
            var row = CreatePanel(parent, "StatsRow_" + stats.UnitId.Replace(':', '_'), new Color(0.105f, 0.074f, 0.044f, stats.IsTotal ? 0.86f : 0.72f));
            row.GetComponent<Image>().raycastTarget = false;
            SetLayout(row, -1f, BattleStatsRowHeight, 1f, 0f);
            AddBattleStatsTableLayout(row);

            var nameColor = stats.Side == BattleSide.Player ? AccentColor : new Color(1f, 0.42f, 0.34f, 1f);

            BuildBattleStatsNameCell(row, stats, nameColor);
            BuildBattleStatsMetric(row, stats.UnitId, "伤", stats.DamageDealt, maxValue, new Color(0.94f, 0.18f, 0.14f, 1f));
            BuildBattleStatsMetric(row, stats.UnitId, "承", stats.DamageTaken, maxValue, new Color(0.95f, 0.58f, 0.22f, 1f));
            BuildBattleStatsMetric(row, stats.UnitId, "疗", stats.HealingDone, maxValue, new Color(0.28f, 0.88f, 0.36f, 1f));
            BuildBattleStatsMetric(row, stats.UnitId, "受", stats.HealingTaken, maxValue, new Color(0.34f, 0.72f, 1f, 1f));
        }

        private void BuildBattleStatsEmptyRow(RectTransform parent, int index, bool separator)
        {
            var row = CreatePanel(parent, "StatsEmptyRow_" + index, separator ? new Color(0.075f, 0.052f, 0.032f, 0.20f) : new Color(0.095f, 0.066f, 0.040f, 0.14f));
            row.GetComponent<Image>().raycastTarget = false;
            SetLayout(row, -1f, BattleStatsRowHeight, 1f, 0f);
            AddBattleStatsTableLayout(row);
            var cellAlpha = separator ? 0.14f : 0.08f;
            BuildBattleStatsTextCell(row, "", BattleStatsNameColumnWidth, MutedTextColor, TextAnchor.MiddleLeft, false, BattleStatsNameFontSize, cellAlpha);
            for (var i = 0; i < 4; i++)
            {
                BuildBattleStatsTextCell(row, "", -1f, MutedTextColor, TextAnchor.MiddleCenter, false, BattleStatsValueFontSize, cellAlpha);
            }
        }

        private void AddBattleStatsTableLayout(RectTransform row)
        {
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(2, 2, 0, 0);
            layout.spacing = BattleStatsColumnSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
        }

        private void BuildBattleStatsTextCell(RectTransform parent, string value, float width, Color color, TextAnchor anchor, bool outline, int fontSize, float cellAlpha = 0.38f)
        {
            var cell = CreatePanel(parent, "StatsTextCell", new Color(0.125f, 0.086f, 0.052f, cellAlpha));
            cell.GetComponent<Image>().raycastTarget = false;
            SetLayout(cell, width, -1f, width < 0f ? 1f : 0f, 1f);
            var text = AddCompactText(cell, value, fontSize, FontStyle.Bold, color, anchor);
            if (outline)
            {
                AddTextOutline(text);
            }

            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(6f, 0f);
            text.rectTransform.offsetMax = new Vector2(-6f, 0f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = UiFontSizeCompactMin;
            text.resizeTextMaxSize = fontSize;
        }

        private void BuildBattleStatsNameCell(RectTransform parent, BattleRuntimeStats stats, Color color)
        {
            var cell = CreatePanel(parent, "StatsNameCell", new Color(0.125f, 0.086f, 0.052f, 0.42f));
            cell.GetComponent<Image>().raycastTarget = false;
            SetLayout(cell, BattleStatsNameColumnWidth, -1f, 0f, 1f);
            var layout = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 0, 0);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            if (stats.IsTotal)
            {
                var badgeSpacer = CreateContainer(cell, "StatsTotalSpacer");
                SetFixedLayout(badgeSpacer, BattleStatsRoleTagSize, BattleStatsRoleTagSize);
            }
            else
            {
                var badgeHost = CreateContainer(cell, "StatsRoleTagHost");
                SetFixedLayout(badgeHost, BattleStatsRoleTagSize, BattleStatsRoleTagSize);
                BuildRoleLevelBadge(
                    badgeHost,
                    new BattleDisplayUnit
                    {
                        Level = stats.Level,
                        Element = stats.Element,
                        Profession = stats.Profession,
                    },
                    new Vector2(0.5f, 0.5f),
                    BattleStatsRoleTagSize,
                    15);
            }

            var text = AddCompactText(cell, stats.Name, BattleStatsNameFontSize, FontStyle.Bold, color, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = UiFontSizeCompactMin;
            text.resizeTextMaxSize = BattleStatsNameFontSize;
            SetLayout(text.rectTransform, -1f, BattleStatsRowHeight, 1f, 0f);
            AddTextOutline(text);
        }

        private void BuildBattleStatsMetric(RectTransform parent, string unitId, string label, int value, int maxValue, Color color)
        {
            var cell = CreatePanel(parent, "Metric_" + label, new Color(0.125f, 0.086f, 0.052f, 0.42f));
            cell.GetComponent<Image>().raycastTarget = false;
            SetLayout(cell, -1f, -1f, 1f, 1f);
            var track = CreatePanel(cell, "MetricTrack", new Color(0.040f, 0.028f, 0.018f, 0.74f));
            track.GetComponent<Image>().raycastTarget = false;
            track.anchorMin = Vector2.zero;
            track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(7f, 9f);
            track.offsetMax = new Vector2(-7f, -9f);
            var fill = CreatePanel(track, "MetricFill", color);
            fill.GetComponent<Image>().raycastTarget = false;
            fill.anchorMin = Vector2.zero;
            var targetRatio = Mathf.Clamp01(value / (float)Math.Max(1, maxValue));
            var metricKey = unitId + "|" + label;
            battleStatsMetricRatios.TryGetValue(metricKey, out var previousRatio);
            fill.anchorMax = new Vector2(previousRatio, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var text = AddCompactText(cell, value > 0 ? GameUiDisplayRules.FormatLargeNumber(value) : "", BattleStatsValueFontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            AddTextOutline(text);
            Stretch(text.rectTransform);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = UiFontSizeCompactMin;
            text.resizeTextMaxSize = BattleStatsValueFontSize;
            battleStatsMetricRatios[metricKey] = targetRatio;
            StartCoroutine(AnimateBattleStatsMetricFill(fill, previousRatio, targetRatio));
        }

        private IEnumerator AnimateBattleStatsMetricFill(RectTransform fill, float from, float to)
        {
            var elapsed = 0f;
            const float duration = 0.22f;
            while (elapsed < duration)
            {
                if (fill == null)
                {
                    yield break;
                }

                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                t = 1f - Mathf.Pow(1f - t, 3f);
                fill.anchorMax = new Vector2(Mathf.Lerp(from, to, t), 1f);
                yield return null;
            }

            if (fill != null)
            {
                fill.anchorMax = new Vector2(to, 1f);
            }
        }

        private sealed class BattleRuntimeStats
        {
            public string UnitId;
            public BattleSide Side;
            public string Name;
            public int Level;
            public string Element;
            public string Profession;
            public int DamageDealt;
            public int HealingDone;
            public int DamageTaken;
            public int HealingTaken;
            public bool IsTotal;
        }
    }
}

