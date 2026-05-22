using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private void BuildQuestPanel(RectTransform parent)
        {
            AddSectionHeader(parent, "任务", "fusion");
            BuildInfoList(parent, "任务目标", "日常任务、活动任务、成就和登录奖励", new[]
            {
                new Tuple<string, string>("完成 3 次探险", "2 / 3"),
                new Tuple<string, string>("升级 1 名角色", "0 / 1"),
                new Tuple<string, string>("击败本层首领", runtime.CanChallengeBoss() ? "可挑战" : "未完成"),
                new Tuple<string, string>("登录奖励", "可领取"),
            });
        }

        private void BuildInfoList(RectTransform parent, string title, string subtitle, IEnumerable<Tuple<string, string>> rows)
        {
            var panel = CreatePanel(parent, title + "Panel", CardColor);
            SetLayout(panel, -1f, 300f, 1f, 0f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 14, 14);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            AddText(panel, title, 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            AddText(panel, subtitle, 22, FontStyle.Normal, MutedTextColor, TextAnchor.MiddleLeft);
            foreach (var row in rows)
            {
                BuildInfoRow(panel, row.Item1, row.Item2);
            }
        }

        private void BuildInfoRow(RectTransform parent, string label, string value)
        {
            var row = CreatePanel(parent, "InfoRow", EmptyCardColor);
            SetLayout(row, -1f, 44f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 3, 3);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            var labelText = AddText(row, label, 23, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(labelText.rectTransform, -1f, 38f, 1f, 0f);
            var valueText = AddText(row, value, 23, FontStyle.Bold, AccentColor, TextAnchor.MiddleRight);
            SetLayout(valueText.rectTransform, 300f, 38f, 0f, 0f);
        }
    }
}
