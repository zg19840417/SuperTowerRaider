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
            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

            var mask = CreatePanel(modalLayer, "RecruitRevealMask", new Color(0f, 0f, 0f, 0.72f));
            Stretch(mask);

            var panel = CreatePanel(modalLayer, "RecruitRevealPanel", new Color(0.030f, 0.032f, 0.052f, 1f));
            panel.anchorMin = new Vector2(0.03f, 0.04f);
            panel.anchorMax = new Vector2(0.97f, 0.96f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            ApplyBattleCardShape(panel, new Color(0.030f, 0.032f, 0.052f, 1f));

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 14);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(panel, "RecruitRevealHeader");
            SetLayout(header, -1f, 64f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, "diamond", 50f);
            var title = AddText(header, result.DrawCount > 0 ? "召唤结果" : "心愿结果", 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 60f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, CardColor, CloseRecruitRevealOverlay);

            var summary = AddText(panel, BuildRecruitResultSummary(result), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(summary.rectTransform, -1f, 32f, 1f, 0f);

            var gridHost = CreatePanel(panel, "RecruitRevealGridHost", EmptyCardColor);
            SetLayout(gridHost, -1f, -1f, 1f, 1f);
            BuildRecruitRevealGrid(gridHost, result);

            var actions = CreateContainer(panel, "RecruitRevealActions");
            SetLayout(actions, -1f, 58f, 1f, 0f);
            var actionsLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionsLayout.spacing = 12f;
            actionsLayout.childControlWidth = true;
            actionsLayout.childControlHeight = true;
            actionsLayout.childForceExpandWidth = true;
            CreateCompactTextButton(actions, "一键翻卡", -1f, 54f, AccentColor, RevealAllRecruitCards);
            CreateCompactTextButton(actions, "关闭", -1f, 54f, CardColor, CloseRecruitRevealOverlay);
        }

        private void BuildRecruitRevealGrid(RectTransform parent, RecruitResult result)
        {
            var content = CreateContainer(parent, "RecruitRevealGrid");
            Stretch(content);
            SetOffset(content, 8f, 8f, -8f, -8f);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            ApplyCharacterCardGridLayout(grid, CharacterCardProfile.RecruitReveal);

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
            var back = CreatePanel(state.Slot, "RecruitCardBack", new Color(0.045f, 0.048f, 0.075f, 1f));
            Stretch(back);
            ApplyBattleCardShape(back, new Color(0.045f, 0.048f, 0.075f, 1f));

            var glow = CreatePanel(back, "RecruitCardBackGlow", qualityColor);
            Stretch(glow);
            var glowImage = glow.GetComponent<Image>();
            glowImage.sprite = GetBattleCardBorderSprite();
            glowImage.type = Image.Type.Sliced;
            glowImage.color = new Color(qualityColor.r, qualityColor.g, qualityColor.b, 0.48f);
            glowImage.raycastTarget = false;

            var inner = CreatePanel(back, "RecruitCardBackInner", new Color(0.020f, 0.024f, 0.040f, 0.92f));
            inner.anchorMin = new Vector2(0.10f, 0.10f);
            inner.anchorMax = new Vector2(0.90f, 0.90f);
            inner.offsetMin = Vector2.zero;
            inner.offsetMax = Vector2.zero;
            ApplyBattleCardShape(inner, new Color(0.020f, 0.024f, 0.040f, 0.92f));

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
        }

        private void CloseRecruitRevealOverlay()
        {
            if (recruitRevealCoroutine != null)
            {
                StopCoroutine(recruitRevealCoroutine);
                recruitRevealCoroutine = null;
            }

            recruitRevealCards.Clear();
            HideDetailModal();
            RefreshAll();
        }
    }
}
