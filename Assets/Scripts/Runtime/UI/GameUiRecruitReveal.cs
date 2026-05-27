using System.Collections;
using System.Collections.Generic;
using SuperTower.Runtime.Recruit;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed partial class GameUiRoot
    {
        private sealed class RecruitRevealCardState
        {
            public RectTransform Slot;
            public RecruitReward Reward;
            public bool Revealed;
            public bool Revealing;
        }

        private readonly List<RecruitRevealCardState> recruitRevealCards = new List<RecruitRevealCardState>();
        private Coroutine recruitRevealCoroutine;
        private RectTransform recruitRevealActionsRoot;
        private RecruitResult recruitRevealResult;

        private void ShowRecruitResultReveal(RecruitResult result)
        {
            if (modalLayer == null || result == null || !result.Success)
            {
                return;
            }

            if (recruitRevealCoroutine != null)
            {
                StopCoroutine(recruitRevealCoroutine);
                recruitRevealCoroutine = null;
            }

            recruitRevealCards.Clear();
            recruitRevealResult = result;
            recruitRevealActionsRoot = null;
            OpenModalLayer();

            var mask = CreatePanel(modalLayer, "RecruitRevealMask", new Color(0f, 0f, 0f, 0.62f));
            Stretch(mask);

            var panelColor = new Color(0.114f, 0.102f, 0.090f, 0.98f);
            var panel = CreatePanel(modalLayer, "RecruitRevealPanel", panelColor);
            panel.anchorMin = new Vector2(0.03f, 0.04f);
            panel.anchorMax = new Vector2(0.97f, 0.92f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            ApplyBattleCardShape(panel, panelColor);

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 14);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var headerColor = new Color(0.190f, 0.158f, 0.130f, 0.96f);
            var header = CreatePanel(panel, "RecruitRevealTitleBar", headerColor);
            SetLayout(header, -1f, 84f, 1f, 0f);
            ApplyBattleCardShape(header, headerColor);
            var title = AddText(header, result.DrawCount > 0 ? "召唤结果" : "心愿结果", 42, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform);
            SetOffset(title.rectTransform, 80f, 0f, -80f, 0f);
            AddTextOutline(title);
            var close = CreateTextButton(header, "×", 58f, 58f, new Color(0.190f, 0.158f, 0.130f, 0.96f), CloseRecruitRevealOverlay);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 0.5f);
            closeRect.anchorMax = new Vector2(1f, 0.5f);
            closeRect.pivot = new Vector2(1f, 0.5f);
            closeRect.anchoredPosition = new Vector2(-10f, 0f);

            var gridHost = CreatePanel(panel, "RecruitRevealGridHost", new Color(0.082f, 0.071f, 0.060f, 0.72f));
            SetRecruitGraphicRaycastTarget(gridHost, false);
            SetLayout(gridHost, -1f, 1380f, 1f, 0f);
            BuildRecruitRevealLadder(gridHost, result);

            var actions = CreateContainer(panel, "RecruitRevealActions");
            SetLayout(actions, -1f, 108f, 1f, 0f);
            recruitRevealActionsRoot = actions;
            BuildRecruitRevealActions(false);
        }

        private void BuildRecruitRevealActions(bool revealed)
        {
            if (recruitRevealActionsRoot == null)
            {
                return;
            }

            ClearChildren(recruitRevealActionsRoot);
            var actions = recruitRevealActionsRoot;
            var actionsLayout = actions.GetComponent<HorizontalLayoutGroup>();
            if (actionsLayout == null)
            {
                actionsLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            actionsLayout.spacing = 12f;
            actionsLayout.childControlWidth = true;
            actionsLayout.childControlHeight = true;
            actionsLayout.childForceExpandWidth = true;
            if (revealed)
            {
                var tenDraw = recruitRevealResult != null && recruitRevealResult.DrawCount >= 10;
                var cost = tenDraw ? runtime.Recruit.TenDrawCost : runtime.Recruit.SingleDrawCost;
                CreateRecruitRevealActionButton(actions, (tenDraw ? "再次十连" : "再次单抽") + "\n" + cost + "钻石", AccentColor, delegate { RecruitDraw(tenDraw); });
            }
            else
            {
                CreateRecruitRevealActionButton(actions, "一键翻卡", AccentColor, RevealAllRecruitCards);
            }

            CreateRecruitRevealActionButton(actions, "返回", new Color(0.190f, 0.158f, 0.130f, 0.96f), CloseRecruitRevealOverlay);
        }

        private Button CreateRecruitRevealActionButton(RectTransform parent, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var button = CreateCompactTextButton(parent, label, -1f, 108f, color, onClick);
            var outline = button.gameObject.GetComponent<Outline>();
            if (outline == null)
            {
                outline = button.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = new Color(0.02f, 0.014f, 0.008f, 1f);
            outline.effectDistance = new Vector2(3f, -3f);
            var text = button.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.fontSize = 30;
                text.lineSpacing = 1.08f;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Truncate;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 22;
                text.resizeTextMaxSize = 30;
                Stretch(text.rectTransform);
                SetOffset(text.rectTransform, 12f, 8f, -12f, -8f);
                AddTextOutline(text);
            }

            return button;
        }

        private void BuildRecruitRevealLadder(RectTransform parent, RecruitResult result)
        {
            var content = CreateContainer(parent, "RecruitRevealGrid");
            Stretch(content);
            SetOffset(content, 8f, 8f, -8f, -8f);
            var layout = content.gameObject.AddComponent<RecruitResultLadderLayout>();
            layout.CardAspect = CodexRosterCardAspect;
            layout.TagHeight = RecruitResultTagHeight;
            layout.TagGap = RecruitResultTagGap;
            layout.ColumnGap = 36f;
            layout.TwoColumnCenterOffsetRatio = 0.34f;
            layout.RowGap = 18f;
            layout.CardWidth = CalculateCodexRosterCardWidth();
            layout.OverlapRows = true;
            layout.padding = new RectOffset(6, 6, 6, 6);

            for (var i = 0; i < result.Rewards.Count; i++)
            {
                var slot = CreateContainer(content, "RecruitRevealSlot");
                var state = new RecruitRevealCardState
                {
                    Slot = slot,
                    Reward = result.Rewards[i],
                    Revealed = false,
                    Revealing = false,
                };
                recruitRevealCards.Add(state);
                BuildRecruitRevealCardBack(state, i);
            }
        }

        private void BuildRecruitRevealCardBack(RecruitRevealCardState state, int index)
        {
            if (state == null || state.Slot == null)
            {
                return;
            }

            ClearChildren(state.Slot);
            var qualityColor = QualityIconColor(state.Reward == null ? "" : state.Reward.QualityId);
            var backColor = new Color(0.115f, 0.073f, 0.042f, 1f);
            var back = CreatePanel(state.Slot, "RecruitCardBack", backColor);
            Stretch(back);
            SetOffset(back, 0f, RecruitResultTagHeight + RecruitResultTagGap, 0f, 0f);
            ApplyBattleCardShape(back, backColor);

            var glow = CreatePanel(back, "RecruitCardBackGlow", qualityColor);
            Stretch(glow);
            var glowImage = glow.GetComponent<Image>();
            glowImage.sprite = GetBattleCardBorderSprite();
            glowImage.type = Image.Type.Sliced;
            glowImage.color = new Color(qualityColor.r, qualityColor.g, qualityColor.b, 0.48f);
            glowImage.raycastTarget = false;

            var inner = CreatePanel(back, "RecruitCardBackInner", new Color(0.050f, 0.036f, 0.026f, 0.78f));
            inner.anchorMin = new Vector2(0.10f, 0.10f);
            inner.anchorMax = new Vector2(0.90f, 0.90f);
            inner.offsetMin = Vector2.zero;
            inner.offsetMax = Vector2.zero;
            ApplyBattleCardShape(inner, new Color(0.050f, 0.036f, 0.026f, 0.78f));
            SetRecruitGraphicRaycastTarget(inner, false);

            var mark = AddText(inner, "契约", 30, FontStyle.Bold, qualityColor, TextAnchor.MiddleCenter);
            Stretch(mark.rectTransform);
            mark.resizeTextForBestFit = true;
            mark.resizeTextMinSize = 18;
            mark.resizeTextMaxSize = 30;
            AddTextOutline(mark);

            var quality = AddText(back, state.Reward == null ? "" : state.Reward.QualityId, 22, FontStyle.Bold, qualityColor, TextAnchor.MiddleCenter);
            quality.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            quality.rectTransform.anchorMax = new Vector2(1f, 0.20f);
            quality.rectTransform.offsetMin = Vector2.zero;
            quality.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(quality);

            AddCardButton(back, delegate { RevealRecruitCard(index); });
        }

        private void RevealRecruitCard(int index)
        {
            if (index < 0 || index >= recruitRevealCards.Count)
            {
                return;
            }

            var state = recruitRevealCards[index];
            if (state == null || state.Revealed || state.Revealing)
            {
                return;
            }

            StartCoroutine(RevealRecruitCardRoutine(state));
        }

        private IEnumerator RevealRecruitCardRoutine(RecruitRevealCardState state)
        {
            if (state == null || state.Slot == null || state.Reward == null || state.Revealed || state.Revealing)
            {
                yield break;
            }

            state.Revealing = true;
            var slot = state.Slot;
            for (var elapsed = 0f; elapsed < 0.12f; elapsed += Time.deltaTime)
            {
                var t = Mathf.Clamp01(elapsed / 0.12f);
                slot.localScale = new Vector3(Mathf.Lerp(1f, 0f, t), 1f, 1f);
                yield return null;
            }

            slot.localScale = new Vector3(0f, 1f, 1f);
            ClearChildren(slot);
            BuildRecruitRewardCard(slot, state.Reward, CharacterCardProfile.RecruitReveal);

            for (var elapsed = 0f; elapsed < 0.16f; elapsed += Time.deltaTime)
            {
                var t = Mathf.Clamp01(elapsed / 0.16f);
                slot.localScale = new Vector3(Mathf.Lerp(0f, 1f, t), 1f, 1f);
                yield return null;
            }

            slot.localScale = Vector3.one;
            state.Revealed = true;
            state.Revealing = false;
        }

        private void RevealAllRecruitCards()
        {
            if (recruitRevealCoroutine != null)
            {
                return;
            }

            recruitRevealCoroutine = StartCoroutine(RevealAllRecruitCardsRoutine());
        }

        private IEnumerator RevealAllRecruitCardsRoutine()
        {
            for (var i = 0; i < recruitRevealCards.Count; i++)
            {
                var state = recruitRevealCards[i];
                if (state != null && !state.Revealed)
                {
                    yield return RevealRecruitCardRoutine(state);
                    yield return new WaitForSeconds(0.08f);
                }
            }

            recruitRevealCoroutine = null;
            BuildRecruitRevealActions(true);
        }

        private void CloseRecruitRevealOverlay()
        {
            if (recruitRevealCoroutine != null)
            {
                StopCoroutine(recruitRevealCoroutine);
                recruitRevealCoroutine = null;
            }

            recruitRevealCards.Clear();
            recruitRevealActionsRoot = null;
            recruitRevealResult = null;
            HideDetailModal();
            RefreshAll();
        }
    }
}
