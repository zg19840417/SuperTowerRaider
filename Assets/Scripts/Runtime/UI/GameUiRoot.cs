using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using SuperTower.Runtime;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Dungeons;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Recruit;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Smoke;
using SuperTower.Runtime.Teams;
using SuperTower.Runtime.Tower;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed class GameUiRoot : MonoBehaviour
    {
        private enum MainPanel
        {
            Role,
            Team,
            Dungeon,
            Tower,
            Quest,
            Bag,
            Recruit,
            Fusion,
            Codex,
            Settings
        }

        private enum BattleStyleUnitGridMode
        {
            Board,
            List
        }

        private enum UiTextStyle
        {
            MainTitle,
            EmphasisValue,
            StatLabel,
            StatValue,
            StatBonus,
            Button,
            Hint,
            Body
        }

        private enum UiTextSurface
        {
            Dark,
            Light,
            ElementDark,
            Button
        }

        private enum CharacterCardProfile
        {
            Roster,
            Codex,
            Preview,
            RecruitResult,
            TeamStandby
        }

        private struct CharacterCardSpec
        {
            public CharacterCardSpec(
                float width,
                float height,
                float gap,
                float topHeight,
                float spriteSize,
                float pawnBottomAnchorY,
                int nameFontSize,
                int nameMinFontSize,
                RectOffset gridPadding)
            {
                Width = width;
                Height = height;
                Gap = gap;
                TopHeight = topHeight;
                SpriteSize = spriteSize;
                PawnBottomAnchorY = pawnBottomAnchorY;
                NameFontSize = nameFontSize;
                NameMinFontSize = nameMinFontSize;
                GridPadding = gridPadding;
            }

            public float Width { get; }
            public float Height { get; }
            public float Gap { get; }
            public float TopHeight { get; }
            public float SpriteSize { get; }
            public float PawnBottomAnchorY { get; }
            public int NameFontSize { get; }
            public int NameMinFontSize { get; }
            public RectOffset GridPadding { get; }
        }

        private sealed class DungeonRewardItemView
        {
            public readonly string Label;
            public readonly string IconKey;
            public readonly Color Color;
            public readonly string CountText;

            public DungeonRewardItemView(string label, string iconKey, Color color, string countText)
            {
                Label = label;
                IconKey = iconKey;
                Color = color;
                CountText = countText;
            }
        }

        private sealed class CodexFamilyGroup
        {
            public string FamilyId;
            public int ReleaseOrderId = int.MaxValue;
            public int OwnedCount;
            public int Prestige;
            public int PrestigeLevel;
            public readonly List<CharacterModelRecord> Models = new List<CharacterModelRecord>();
        }

        private sealed class DetailSquareGridLayout : LayoutGroup
        {
            public int Columns = 3;
            public int Rows = 4;
            public float Spacing = 6f;

            public override void CalculateLayoutInputHorizontal()
            {
                base.CalculateLayoutInputHorizontal();
                SetLayoutInputForAxis(0f, 0f, 1f, 0);
            }

            public override void CalculateLayoutInputVertical()
            {
                var cellSize = CalculateCellSize();
                var height = padding.vertical + Rows * cellSize + Math.Max(0, Rows - 1) * Spacing;
                SetLayoutInputForAxis(height, height, 1f, 1);
            }

            public override void SetLayoutHorizontal()
            {
                ApplyLayout();
            }

            public override void SetLayoutVertical()
            {
                ApplyLayout();
            }

            private float CalculateCellSize()
            {
                var availableWidth = rectTransform.rect.width - padding.horizontal - Math.Max(0, Columns - 1) * Spacing;
                var availableHeight = rectTransform.rect.height - padding.vertical - Math.Max(0, Rows - 1) * Spacing;
                if (availableWidth <= 0f)
                {
                    return 0f;
                }

                if (availableHeight <= 0f)
                {
                    return availableWidth / Math.Max(1, Columns);
                }

                return Math.Min(availableWidth / Math.Max(1, Columns), availableHeight / Math.Max(1, Rows));
            }

            private void ApplyLayout()
            {
                var cellSize = CalculateCellSize();
                var totalWidth = Columns * cellSize + Math.Max(0, Columns - 1) * Spacing;
                var totalHeight = Rows * cellSize + Math.Max(0, Rows - 1) * Spacing;
                var startX = padding.left + Math.Max(0f, (rectTransform.rect.width - padding.horizontal - totalWidth) * 0.5f);
                var startY = padding.top + Math.Max(0f, (rectTransform.rect.height - padding.vertical - totalHeight) * 0.5f);

                for (var i = 0; i < rectChildren.Count; i++)
                {
                    var child = rectChildren[i];
                    var row = i / Math.Max(1, Columns);
                    var column = i % Math.Max(1, Columns);
                    SetChildAlongAxis(child, 0, startX + column * (cellSize + Spacing), cellSize);
                    SetChildAlongAxis(child, 1, startY + row * (cellSize + Spacing), cellSize);
                }
            }
        }

        private sealed class SkillSkillGridLayout : LayoutGroup
        {
            public float MinTitleHeight = 24f;
            public float CellSpacing = 5f;
            public float CellScale = 0.95f;
            public bool IncludeInscription = true;

            public override void CalculateLayoutInputHorizontal()
            {
                base.CalculateLayoutInputHorizontal();
                SetLayoutInputForAxis(0f, 0f, 1f, 0);
            }

            public override void CalculateLayoutInputVertical()
            {
                var cellSize = CalculateCellSize(out var titleHeight);
                var height = IncludeInscription
                    ? padding.vertical + titleHeight * 2f + cellSize * 4f + CellSpacing * 3f
                    : padding.vertical + titleHeight + cellSize;
                SetLayoutInputForAxis(height, height, 1f, 1);
            }

            public override void SetLayoutHorizontal()
            {
                ApplyLayout();
            }

            public override void SetLayoutVertical()
            {
                ApplyLayout();
            }

            private float CalculateCellSize(out float titleHeight)
            {
                var widthCell = (rectTransform.rect.width - padding.horizontal - CellSpacing * 2f) / 3f;
                var heightCell = IncludeInscription
                    ? (rectTransform.rect.height - padding.vertical - MinTitleHeight * 2f - CellSpacing * 3f) / 4f
                    : rectTransform.rect.height - padding.vertical - MinTitleHeight;
                var baseCell = Math.Max(0f, Math.Min(widthCell, heightCell));
                var cellSize = baseCell * Mathf.Clamp(CellScale, 0.1f, 1f);
                if (!IncludeInscription)
                {
                    titleHeight = MinTitleHeight;
                    return cellSize;
                }

                var availableHeight = rectTransform.rect.height - padding.vertical - CellSpacing * 3f;
                titleHeight = Math.Max(MinTitleHeight, (availableHeight - cellSize * 4f) * 0.5f);
                return cellSize;
            }

            private void ApplyLayout()
            {
                var cellSize = CalculateCellSize(out var titleHeight);
                var gridWidth = cellSize * 3f + CellSpacing * 2f;
                var totalHeight = IncludeInscription
                    ? titleHeight * 2f + cellSize * 4f + CellSpacing * 3f
                    : titleHeight + cellSize + CellSpacing;
                var startX = padding.left + Math.Max(0f, (rectTransform.rect.width - padding.horizontal - gridWidth) * 0.5f);
                var startY = padding.top + Math.Max(0f, (rectTransform.rect.height - padding.vertical - totalHeight) * 0.5f);

                if (rectChildren.Count <= 0)
                {
                    return;
                }

                SetChildAlongAxis(rectChildren[0], 0, startX, gridWidth);
                SetChildAlongAxis(rectChildren[0], 1, startY, titleHeight);

                var SkillY = startY + titleHeight;
                for (var i = 0; i < 3 && i + 1 < rectChildren.Count; i++)
                {
                    SetChildAlongAxis(rectChildren[i + 1], 0, startX + i * (cellSize + CellSpacing), cellSize);
                    SetChildAlongAxis(rectChildren[i + 1], 1, SkillY, cellSize);
                }

                if (!IncludeInscription)
                {
                    return;
                }

                var skillTitleIndex = 4;
                var skillTitleY = SkillY + cellSize + CellSpacing;
                if (skillTitleIndex < rectChildren.Count)
                {
                    SetChildAlongAxis(rectChildren[skillTitleIndex], 0, startX, gridWidth);
                    SetChildAlongAxis(rectChildren[skillTitleIndex], 1, skillTitleY, titleHeight);
                }

                var skillStartY = skillTitleY + titleHeight;
                for (var i = 0; i < 9 && i + 5 < rectChildren.Count; i++)
                {
                    var row = i / 3;
                    var column = i % 3;
                    SetChildAlongAxis(rectChildren[i + 5], 0, startX + column * (cellSize + CellSpacing), cellSize);
                    SetChildAlongAxis(rectChildren[i + 5], 1, skillStartY + row * (cellSize + CellSpacing), cellSize);
                }
            }
        }

        private sealed class BagSquareGridLayout : LayoutGroup
        {
            public int Columns = 6;
            public float Spacing = 14f;
            public float FixedCellSize = 0f;

            public override void CalculateLayoutInputHorizontal()
            {
                base.CalculateLayoutInputHorizontal();
                SetLayoutInputForAxis(0f, 0f, 1f, 0);
            }

            public override void CalculateLayoutInputVertical()
            {
                var cellSize = CalculateCellSize();
                var rows = Mathf.CeilToInt(rectChildren.Count / (float)Math.Max(1, Columns));
                var height = padding.vertical + rows * cellSize + Math.Max(0, rows - 1) * Spacing;
                SetLayoutInputForAxis(height, height, 1f, 1);
            }

            public override void SetLayoutHorizontal()
            {
                ApplyLayout();
            }

            public override void SetLayoutVertical()
            {
                ApplyLayout();
            }

            private float CalculateCellSize()
            {
                if (FixedCellSize > 0f)
                {
                    return FixedCellSize;
                }

                var availableWidth = rectTransform.rect.width - padding.horizontal - Math.Max(0, Columns - 1) * Spacing;
                return availableWidth <= 0f ? 0f : availableWidth / Math.Max(1, Columns);
            }

            private void ApplyLayout()
            {
                var cellSize = CalculateCellSize();
                for (var i = 0; i < rectChildren.Count; i++)
                {
                    var child = rectChildren[i];
                    var row = i / Math.Max(1, Columns);
                    var column = i % Math.Max(1, Columns);
                    SetChildAlongAxis(child, 0, padding.left + column * (cellSize + Spacing), cellSize);
                    SetChildAlongAxis(child, 1, padding.top + row * (cellSize + Spacing), cellSize);
                }
            }
        }

        private static readonly Color BackgroundColor = new Color(0.075f, 0.055f, 0.04f, 1f);
        private static readonly Color PanelColor = new Color(0.19f, 0.14f, 0.09f, 0.96f);
        private static readonly Color CardColor = new Color(0.34f, 0.27f, 0.17f, 1f);
        private static readonly Color EmptyCardColor = new Color(0.20f, 0.18f, 0.14f, 1f);
        private static readonly Color TransparentColor = new Color(0f, 0f, 0f, 0f);
        private static readonly Color AccentColor = new Color(0.91f, 0.67f, 0.25f, 1f);
        private static readonly Color MainSectionBorderColor = new Color(0.56f, 0.42f, 0.18f, 1f);
        private static readonly Color MainSectionInnerBorderColor = new Color(0.08f, 0.055f, 0.035f, 1f);
        private static readonly Color PurpleColor = new Color(0.55f, 0.38f, 0.83f, 1f);
        private static readonly Color TextColor = new Color(0.98f, 0.91f, 0.76f, 1f);
        private static readonly Color MutedTextColor = new Color(0.74f, 0.66f, 0.51f, 1f);
        private static Font cachedUiFont;
        private const int MinReadableFontSize = 30;
        private const int BattlePrepareSeconds = 2;
        private const float BattleTimeLimitSeconds = 120f;
        private const float BattleAttackActionSeconds = 1.93f;
        private const float BattleCastActionSeconds = 1.36f;
        private const float BattleCastPositionMoveSeconds = 0.24f;
        private const float BattleCastPositionSettleSeconds = 0.6f;
        private const float BattleAttackWindupPullDistance = 7f;
        private const float BattleEndingDeathMaxWaitSeconds = 4.2f;
        private const float BattleBaseAnimationSpeed = 1.3f;
        private const float TowerTravelSeconds = 3f;
        private const float BottomNavHeight = 112f;
        private const float TopStatusHeight = 96f;
        private const float ShellHorizontalInset = 10f;
        private const float ShellVerticalInset = 24f;
        private const float BattleCardHpBarHeight = 34f;
        private const float BattleCardActionGaugeHeight = BattleCardHpBarHeight * 0.25f;
        private const float BattleActionGaugeTweenSeconds = 0.28f;
        private const float BattleActionGaugeReadyTweenSeconds = 0.18f;
        private const float BattleCardQualityBorderOutset = 5f;
        private const float BattleCardPortraitSourceWidth = 1024f;
        private const float BattleCardPortraitSourceHeight = 1312f;
        private const float BattleCardGridWidth = 292f;
        private const float BattleCardBodyWidth = 292f;
        private const float BattleCardGridHeight = BattleCardGridWidth * BattleCardPortraitSourceHeight / BattleCardPortraitSourceWidth;
        private const float BattleCardGridMinGap = 6f;
        private const float BattleStyleUnitListGap = 12f;
        private const int BattleStyleUnitGridColumns = 3;
        private const int BattleStyleUnitGridRows = 2;
        private const float BattleCardBattleWidthScale = 0.82f;
        private const float BattleCardBattleHeightScale = 0.93f;
        private const float BattleCardChatterHeight = 54f;
        private const float BattleCardChatterBottomInset = 4f;
        private const bool ShowBattlePawnBounds = false;
        private const bool ShowBattleHpBarBounds = false;
        private const int BattleStatsFixedRows = 10;
        private const int BattleStatsFixedRowsPerSide = BattleStatsFixedRows / 2;
        private const float BattleStatsRowHeight = 42f;
        private const float BattleStatsNameColumnWidth = 238f;
        private const float BattleStatsColumnSpacing = 10f;
        private const float BattleStatsRoleTagSize = 38f;
        private const float BattleStatsTitleRowHeight = 64f;
        private const float BattleStatsCloseButtonWidth = 66f;
        private const int BattleStatsTitleFontSize = 40;
        private const float RecruitPoolHeroHeight = 208f;
        private const float RecruitActionHeight = 124f;
        private const float RecruitResultCardGap = 18f;
        private const float RecruitResultTagHeight = 38f;
        private const float RecruitResultTagGap = 14f;
        private const float RecruitResultPanelPaddingHorizontal = 10f;
        private const float RecruitResultGridPaddingHorizontal = 10f;
        private const float RecruitResultGridPaddingVertical = 10f;
        private const int BattleStatsHeaderFontSize = 28;
        private const int BattleStatsNameFontSize = 30;
        private const int BattleStatsValueFontSize = 23;
        private const float TeamFormationSectionHeight = 610f;
        private const float TeamStandbySectionHeight = 310f;
        private const float TeamBattlefieldPawnWidth = 176f;
        private const float TeamBattlefieldPawnHeight = 228f;
        private const float TeamBattlefieldPawnVerticalOffset = 16f;
        private const float TeamBattlefieldSpriteSize = 216f;
        private const float TeamBattlefieldBackRowAnchorX = 0.34f;
        private const float TeamBattlefieldFrontRowAnchorX = 0.66f;
        private const float TeamStandbyCardWidth = 176f;
        private const float TeamStandbyCardHeight = 232f;
        private const float TeamStandbyCardGap = 18f;
        private const float TeamSectionHeaderHeight = 34f;
        private const float CastInPlaceLiftHeight = 24f;
        private const float BattleCardBadgeHeight = 50f;
        private const float BattleCardIconSize = 40f;
        private const float BattleCardQualityIconWidth = 78f;
        private const float BattleCardQualityIconHeight = 34f;
        private const float BattleCardQualityBadgeWidth = 96f;
        private const float BattleCardElementBadgeWidth = 96f;
        private const float BattleCardStatBadgeWidth = 135f;
        private const float BattleCardHealthBadgeWidth = 44f;
        private const float PlaneBattleUnitWidth = 160f;
        private const float PlaneBattleUnitHeight = 198f;
        private const float PlaneBattleUnitVerticalOffset = 30f;
        private const float PlaneBattleTopLaneAnchorY = 0.67f;
        private const float PlaneBattleMiddleLaneAnchorY = 0.43f;
        private const float PlaneBattleBottomLaneAnchorY = 0.19f;
        private const float PlaneBattlePlayerSideMinX = 0.04f;
        private const float PlaneBattlePlayerSideMaxX = 0.44f;
        private const float PlaneBattleEnemySideMinX = 0.56f;
        private const float PlaneBattleEnemySideMaxX = 0.96f;
        private const float PlaneBattlePlayerCastAnchorX = 0.47f;
        private const float PlaneBattleEnemyCastAnchorX = 0.53f;
        private const float PlaneBattleFeedbackLayerSize = 118f;
        private const float PlaneBattleFeedbackScale = 0.68f;
        private const int PlaneBattleSkillTextFontSize = 32;
        private const int PlaneBattleFloatingTextFontSize = 38;
        private const int PlaneBattleDamageTextFontSize = 46;
        private const int PlaneBattleCriticalTextFontSize = 54;
        private const float PlaneBattleBackgroundScrollPadding = 240f;
        private const float PlaneBattleBackgroundTopOverscan = 24f;
        private const float PlaneBattleBackgroundBottomOverscan = 12f;
        private const float PlaneBattleBackgroundMarchOffset = 156f;
        private const float EnemyBattleEntrySeconds = 0.52f;
        private const float EnemyBattleEntryOffsetX = 360f;
        private const float EnemyBattleEntryStaggerSeconds = 0.08f;
        private const float PlaneBattlefieldFlex = 0.56f;
        private const float BattleHudBottomAnchorY = 0f;
        private const float BattleHudBottomOffsetY = 8f;
        private const float ProminentEnemyPawnScale = 1.5f;
        private const float ProminentEnemyPawnVisualCenterLift = 42f;
        private const float ProminentEnemyBarAnchorMinY = 0.86f;
        private const float ProminentEnemyBarAnchorMaxY = 0.995f;
        private static readonly Vector2 PlaneBattleHudAnchorMin = new Vector2(0.045f, 0.895f);
        private static readonly Vector2 PlaneBattleHudAnchorMax = new Vector2(0.955f, 1.015f);
        private const float PlaneBattleNoticeEnterSeconds = 0.22f;
        private const float PlaneBattleNoticeExitSeconds = 0.28f;
        private const string BattleStatsTagPrefsKey = "SuperTower.BattleStatsTagVisible";
        private const string BattleSpeedTagPrefsKey = "SuperTower.BattlePlaybackSpeed";
        private const float CharacterDetailReferenceWidth = 1080f;
        private const float CharacterDetailPanelWidthRatio = 0.80f;
        private const float CharacterDetailPanelPaddingHorizontal = 20f;
        private const float CharacterDetailPanelPaddingVertical = 16f;
        private const float CharacterDetailMaskInset = 8f;
        private const float CharacterDetailSpacing = 2f;
        private const float CharacterDetailHeaderHeight = 75f;
        private const float CharacterDetailPortraitSourceWidth = 1024f;
        private const float CharacterDetailPortraitSourceHeight = 1312f;
        private const float CharacterDetailInfoHeight = 156f;
        private const float CharacterDetailSkillPaddingVertical = 12f;
        private const float CharacterDetailSkillIconGap = 6f;
        private const float CharacterDetailActionHeight = 88f;
        private const float DetailActionButtonWidth = CharacterDetailReferenceWidth * 0.15f;
        private const float DetailActionButtonHeight = 68f;
        private const int CharacterRosterGridColumns = 5;
        private const float CharacterRosterCardWidth = 176f;
        private const float CharacterRosterCardHeight = 232f;
        private const float CharacterRosterCardGap = 18f;
        private const float CodexRosterCardWidth = 194f;
        private const float CodexRosterCardHeight = 256f;
        private const float CodexRosterCardGap = 18f;
        private const float CodexRosterCardAspect = CodexRosterCardHeight / CodexRosterCardWidth;
        private const float CharacterRosterCardTopHeight = 46f;
        private const float CharacterRosterGridPaddingHorizontal = 10f;
        private const float CharacterRosterGridPaddingVertical = 18f;
        private const float CodexPanelPaddingHorizontal = 14f;
        private const float CodexSectionListPaddingHorizontal = 12f;
        private const float CodexSectionGridPaddingHorizontal = 0f;
        private const int InscriptionBookBagColumns = 6;
        private const float InscriptionBookBagSpacing = 14f;
        private const float InscriptionBookBagPanelHorizontalPadding = 12f;
        private const float InscriptionBookBagHorizontalPadding = 18f;
        private const int InscriptionBookWriteColumns = 5;
        private const float CharacterRosterSpriteSize = 210f;
        private const float RoleDetailPanelHeight = 645f;
        private const float CharacterSummaryLeftWeight = 50f;
        private const float CharacterSummaryRightWeight = 50f;
        private const float PlaneBattleSpriteSize = 198f;
        private static readonly string[] FormationRows = { "Front", "Back" };
        private static readonly string[] EnemyBattleRows = { "Back", "Front" };
        private static readonly string[] PlayerBattleRows = { "Front", "Back" };
        private static readonly string[] CodexElements = { "Water", "Fire", "Wind", "Light", "Dark" };
        private static readonly string[] CodexProfessions = { "All", "Defense", "Attack", "Support" };

        private GameRuntimeFacade runtime;
        private RectTransform contentRoot;
        private RectTransform navRoot;
        private RectTransform statusRoot;
        private RectTransform modalLayer;
        private RectTransform rewardFlightLayer;
        private RectTransform narrativeLayer;
        private RectTransform towerPerspectiveArea;
        private Text statusText;
        private Text resourceText;
        private Text diamondText;
        private Text staminaText;
        private Text battleRoundText;
        private Text battleSpeedText;
        private Image battleStatsTagImage;
        private RectTransform topBattleNotice;
        private RectTransform battleAnimationLayer;
        private RectTransform battleDefeatFadeOverlay;
        private RectTransform battleStatsPanel;
        private RectTransform battleStatsPanelHost;
        private RectTransform battleCharacterDetailPanel;
        private readonly List<string> logs = new List<string>();
        private readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> cardPortraits = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> battlePawnSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<Sprite>> battleEffectFrames = new Dictionary<string, List<Sprite>>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> roleLevelBadgeSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private Sprite battleCardShapeSprite;
        private Sprite battleCardBorderSprite;
        private Sprite battleCardInnerBorderSprite;
        private Sprite hitExplosionCircleSprite;
        private Sprite healCrossSprite;
        private Sprite buffDiamondSprite;
        private Sprite debuffMarkSprite;
        private Sprite reviveHeartSprite;
        private Sprite planeBattleBackgroundSprite;
        private Sprite planePawnShadowSprite;
        private Sprite planePawnContactBaseSprite;
        private readonly Dictionary<string, BattleUnitView> battleUnitViews = new Dictionary<string, BattleUnitView>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> battleCurrentHpByUnitId = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> battleActionGaugeByUnitId = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly Dictionary<string, BattleRuntimeStats> battleStatsByUnitId = new Dictionary<string, BattleRuntimeStats>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> battleStatsMetricRatios = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly Dictionary<string, Coroutine> battleActionGaugeCoroutines = new Dictionary<string, Coroutine>(StringComparer.Ordinal);
        private readonly Dictionary<RectTransform, Coroutine> activeShakeCoroutines = new Dictionary<RectTransform, Coroutine>();
        private readonly Dictionary<RectTransform, Vector2> shakeStartPositions = new Dictionary<RectTransform, Vector2>();
        private readonly List<RectTransform> planeBattleBackgroundLayers = new List<RectTransform>();
        private readonly List<Coroutine> floatingNumberCoroutines = new List<Coroutine>();
        private readonly List<Coroutine> battleFeedbackCoroutines = new List<Coroutine>();
        private readonly List<RectTransform> persistentCorpseLootDrops = new List<RectTransform>();
        private RectTransform planeBattleHudRoot;
        private Text planeBattleHudText;
        private string planeBattleHudDefaultText = string.Empty;
        private Coroutine activeUnitAnimation;
        private RectTransform activeAnimatedRoot;
        private RectTransform activeAnimatedOriginalParent;
        private int activeAnimatedOriginalSiblingIndex;
        private Vector2 activeAnimatedOriginalAnchorMin;
        private Vector2 activeAnimatedOriginalAnchorMax;
        private Vector2 activeAnimatedOriginalAnchoredPosition;
        private Vector2 activeAnimatedOriginalSizeDelta;
        private Vector2 activeAnimatedOriginalOffsetMin;
        private Vector2 activeAnimatedOriginalOffsetMax;
        private Vector2 activeAnimatedOriginalPivot;
        private Vector3 activeAnimatedOriginalScale;
        private Vector3 activeAnimatedOriginalRotation;
        private Vector2 activeAnimatedStartPosition;
        private Vector3 activeAnimatedStartScale;
        private Vector3 activeAnimatedStartRotation;
        private MainPanel activePanel = MainPanel.Tower;
        private string status = "运行中";
        private TowerRunResult activeBattle;
        private Coroutine battleCoroutine;
        private bool autoMonsterRunning;
        private bool battlePlaying;
        private bool bossBattleActive;
        private bool battlePreparing;
        private bool battleInterrupted;
        private bool battleTimeLimitReached;
        private bool battleEndingSlowDeathStarted;
        private int battleEndingSlowDeathCount;
        private bool lastBattlePlayerWon;
        private bool lastBattleWasBoss;
        private bool battleStatsPanelVisible;
        private bool dungeonBattlePlaying;
        private bool dungeonStopRequested;
        private bool dungeonResultCountdownActive;
        private float dungeonResultCountdownRemaining;
        private Coroutine dungeonBattleCoroutine;
        private float battlePlaybackSpeed = 1f;
        private string selectedBattleDetailUnitId;
        private bool pendingMonsterTravel;
        private int lastEntryStoryStage;
        private bool suppressEntryStory;
        private Coroutine narrativeBannerCoroutine;
        private Coroutine idleChatterCoroutine;
        private Coroutine activeChatterBubbleCoroutine;
        private Coroutine deferredRefreshCoroutine;
        private int displayRound;
        private float battleTimerRemaining;
        private bool selectedCodexMonsters;
        private bool selectedCodexFamilyMode;
        private string selectedCodexElement = "Water";
        private string selectedCodexProfession = "All";
        private ScrollRect roleRosterScrollRect;
        private float roleRosterScrollPosition = 1f;
        private string selectedRoleCharacterId;
        private string selectedCharacterDetailInfoKind = string.Empty;
        private string selectedCharacterDetailInfoId = string.Empty;
        private int selectedCharacterDetailSkillIndex = -1;
        private string selectedSkillCultivationCharacterId = string.Empty;
        private int selectedSkillCultivationSlotIndex = -1;
        private string selectedSkillCultivationBookId = string.Empty;
        private string selectedInscriptionBookTab = "Defense";
        private InventoryOperationResult pendingInscriptionAnimationResult;
        private string draggingTeamCharacterId;
        private string pendingDeployCharacterId;
        private string firstFusionMaterialId;
        private string secondFusionMaterialId;
        private RecruitResult lastRecruitResult;
        private string selectedDungeonId = "dungeon_ancient_rock_throne";
        private int selectedDungeonStage = 1;
        private DungeonRunResult lastDungeonRunResult;
        private string selectedTeamPresetId = "team_main";

        public void Initialize(GameRuntimeFacade gameRuntime, string initialStatus, IEnumerable<string> initialLogs)
        {
            runtime = gameRuntime ?? throw new ArgumentNullException(nameof(gameRuntime));
            status = string.IsNullOrWhiteSpace(initialStatus) ? "运行中" : initialStatus;
            firstFusionMaterialId = string.Empty;
            secondFusionMaterialId = string.Empty;
            LoadBattleTagPreferences();
            logs.Clear();
            if (initialLogs != null)
            {
                logs.AddRange(initialLogs);
            }

            ResetCurrentStageRunForOnlineEntry();
            LoadIcons();
            BuildShell();
            RefreshAll();
            StartAutomaticTowerRun();
        }

        private void LoadIcons()
        {
            AddIcon("tower", "icon_tower");
            AddIcon("team", "icon_team");
            AddIcon("bag", "nav_bag");
            AddIcon("skill", "icon_skill");
            AddIcon("fusion", "icon_fusion");
            AddIcon("battle", "icon_battle");
            AddIcon("save", "icon_save");
            AddIcon("load", "icon_load");
            AddIcon("test", "icon_test");
            AddIcon("settings", "icon_settings");
            AddIcon("nav_role", "nav_role");
            AddIcon("nav_team", "nav_team");
            AddIcon("nav_dungeon", "nav_dungeon");
            AddIcon("nav_explore", "nav_explore");
            AddIcon("nav_quest", "nav_quest");
            AddIcon("nav_bag", "nav_bag");
            AddIcon("nav_recruit", "nav_recruit");
            if (!icons.ContainsKey("settings"))
            {
                icons["settings"] = CreateGearSprite();
            }

            icons["gold"] = CreateCircleSprite(new Color(0.95f, 0.70f, 0.18f, 1f), new Color(0.36f, 0.20f, 0.05f, 1f));
            icons["diamond"] = CreateCircleSprite(new Color(0.36f, 0.88f, 1f, 1f), new Color(0.05f, 0.22f, 0.36f, 1f));
            icons["stat_atk"] = CreateStatIconSprite(true);
            icons["stat_spd"] = CreateStatIconSprite(false);
            icons["stat_hp"] = CreateHealthIconSprite();
            icons["crit"] = CreateCriticalIconSprite();
            icons["quality_n"] = CreateQualityIconSprite("N");
            icons["quality_r"] = CreateQualityIconSprite("R");
            icons["quality_sr"] = CreateQualityIconSprite("SR");
            icons["quality_ssr"] = CreateQualityIconSprite("SSR");
            icons["quality_ur"] = CreateQualityIconSprite("UR");
            icons["quality_le"] = CreateQualityIconSprite("LE");
            icons["quality_sp"] = CreateQualityIconSprite("SP");
            icons["element_water"] = CreateElementIconSprite("Water");
            icons["element_fire"] = CreateElementIconSprite("Fire");
            icons["element_wind"] = CreateElementIconSprite("Wind");
            icons["element_light"] = CreateElementIconSprite("Light");
            icons["element_dark"] = CreateElementIconSprite("Dark");
            icons["profession_defense"] = CreateProfessionIconSprite("Defense");
            icons["profession_attack"] = CreateProfessionIconSprite("Attack");
            icons["profession_support"] = CreateProfessionIconSprite("Support");
            AddRoleIcons();
            AddRoleLevelBadgeSprites();
            AddSkillIcons();
            AddInscriptionIcons();
            icons["tower_flag"] = CreateTowerFlagSprite();
            icons["tower_gate"] = CreateTowerGateSprite();
            icons["legion"] = CreateTowerFlagSprite();
            AddPartIcons();
            LoadBattleEffectFrames();
        }

        private void AddIcon(string key, string resourceName)
        {
            var texture = Resources.Load<Texture2D>("UI/Pixel/" + resourceName);
            if (texture == null)
            {
                return;
            }

            icons[key] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void AddRoleIcons()
        {
            var elements = new[] { "water", "fire", "wind", "light", "dark" };
            var professions = new[] { "attack", "defense", "support" };
            foreach (var element in elements)
            {
                foreach (var profession in professions)
                {
                    AddIcon("role_" + element + "_" + profession, "icon_role_" + element + "_" + profession);
                }
            }
        }

        private void AddRoleLevelBadgeSprites()
        {
            var elements = new[] { "Water", "Fire", "Wind", "Light", "Dark" };
            var professions = new[] { "Attack", "Defense", "Support" };
            foreach (var element in elements)
            {
                foreach (var profession in professions)
                {
                    roleLevelBadgeSprites[element + "_" + profession] = CreateRoleLevelBadgeSprite(element, profession);
                }
            }
        }

        private void AddSkillIcons()
        {
            if (runtime == null || runtime.Store == null || runtime.Store.Skills == null)
            {
                return;
            }

            foreach (var skill in runtime.Store.Skills)
            {
                if (skill == null)
                {
                    continue;
                }

                icons[ResolveRuntimeSkillIconKey(skill, false)] = CreateSkillIconSprite(skill, false);
            }
        }

        private void LoadBattleEffectFrames()
        {
            LoadBattleEffectFrames("fx_attack");
        }

        private void LoadBattleEffectFrames(string prefix)
        {
            var frames = new List<Sprite>();
            for (var index = 0; index < 120; index++)
            {
                var texture = Resources.Load<Texture2D>("UI/Effects/" + prefix + "_" + index.ToString("00"));
                if (texture == null)
                {
                    break;
                }

                texture.filterMode = FilterMode.Point;
                frames.Add(Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f));
            }

            if (frames.Count > 0)
            {
                battleEffectFrames[prefix] = frames;
            }
        }

        private static Sprite CreateCircleSprite(Color fill, Color border)
        {
            const int size = 32;
            var texture = new Texture2D(size, size);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    if (distance > 15f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                    else if (distance > 12.5f)
                    {
                        texture.SetPixel(x, y, border);
                    }
                    else
                    {
                        texture.SetPixel(x, y, fill);
                    }
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateStatIconSprite(bool attack)
        {
            const int size = 40;
            var texture = new Texture2D(size, size);
            var fill = attack ? new Color(0.95f, 0.32f, 0.24f, 1f) : new Color(0.30f, 0.70f, 1f, 1f);
            var border = new Color(0.08f, 0.05f, 0.03f, 1f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var sourceX = x * 32 / size;
                    var sourceY = y * 32 / size;
                    var draw = attack ? IsAttackIconPixel(sourceX, sourceY) : IsSpeedIconPixel(sourceX, sourceY);
                    var edge = draw && (
                        !(attack ? IsAttackIconPixel((x - 1) * 32 / size, sourceY) : IsSpeedIconPixel((x - 1) * 32 / size, sourceY)) ||
                        !(attack ? IsAttackIconPixel((x + 1) * 32 / size, sourceY) : IsSpeedIconPixel((x + 1) * 32 / size, sourceY)) ||
                        !(attack ? IsAttackIconPixel(sourceX, (y - 1) * 32 / size) : IsSpeedIconPixel(sourceX, (y - 1) * 32 / size)) ||
                        !(attack ? IsAttackIconPixel(sourceX, (y + 1) * 32 / size) : IsSpeedIconPixel(sourceX, (y + 1) * 32 / size)));
                    texture.SetPixel(x, y, draw ? edge ? border : fill : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static bool IsAttackIconPixel(int x, int y)
        {
            if (x < 0 || x >= 32 || y < 0 || y >= 32)
            {
                return false;
            }

            var blade = Math.Abs((x + y) - 29) <= 2 && x >= 10 && x <= 27 && y >= 3 && y <= 20;
            var tip = x >= 24 && x <= 29 && y >= 1 && y <= 7 && x + y <= 32;
            var guard = x >= 7 && x <= 18 && y >= 17 && y <= 21 && Math.Abs((x - y) + 11) <= 5;
            var handle = Math.Abs((x + y) - 29) <= 2 && x >= 3 && x <= 11 && y >= 20 && y <= 28;
            var pommel = x >= 2 && x <= 7 && y >= 25 && y <= 30;
            return blade || tip || guard || handle || pommel;
        }

        private static bool IsSpeedIconPixel(int x, int y)
        {
            if (x < 0 || x >= 32 || y < 0 || y >= 32)
            {
                return false;
            }

            var boltTop = x >= 14 && x <= 25 && y >= 2 && y <= 15 && x + y <= 31;
            var boltMid = x >= 8 && x <= 20 && y >= 12 && y <= 19 && x + y >= 24 && x + y <= 35;
            var boltLow = x >= 6 && x <= 17 && y >= 17 && y <= 30 && x + y >= 28 && x + y <= 40;
            var cut = x >= 15 && x <= 23 && y >= 17 && y <= 25 && x + y >= 39;
            return (boltTop || boltMid || boltLow) && !cut;
        }

        private static Sprite CreateHealthIconSprite()
        {
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                var left = Vector2.Distance(new Vector2(x, y), new Vector2(11f, 11f)) <= 6f;
                var right = Vector2.Distance(new Vector2(x, y), new Vector2(21f, 11f)) <= 6f;
                var lower = y >= 11 && y <= 28 && Math.Abs(x - 16) <= 15 - y / 2;
                return left || right || lower;
            }, new Color(0.90f, 0.10f, 0.10f, 1f), new Color(0.08f, 0.05f, 0.03f, 1f));
        }

        private static Sprite CreateCriticalIconSprite()
        {
            const int sourceSize = 16;
            const int scale = 2;
            const int size = sourceSize * scale;
            var texture = new Texture2D(size, size);
            var rows = new[]
            {
                "......DD........",
                ".....DYYD.......",
                "....DYYYYD......",
                "...DYYYYYYD.....",
                "..DOYYYYYYOD....",
                ".DOOYYWWYYOOD...",
                "DOOOYWWWWYOOOD..",
                ".DOOYYWWYYOOD...",
                "..DOYYYDYYOD....",
                "...DYYDDYYD.....",
                "..DOYYDDYYOD....",
                ".DOOYYYYYYOOD...",
                "DOOOYYWWYYOOOD..",
                "..D.DYWWYD.D....",
                ".....DYYD.......",
                "......DD........",
            };
            var colors = new Dictionary<char, Color>
            {
                { 'D', new Color(0.46f, 0.02f, 0.02f, 1f) },
                { 'O', new Color(1f, 0.42f, 0.05f, 1f) },
                { 'Y', new Color(1f, 0.92f, 0.10f, 1f) },
                { 'W', new Color(1f, 1f, 0.78f, 1f) },
            };

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }

            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < rows[row].Length; column++)
                {
                    var key = rows[row][column];
                    if (!colors.TryGetValue(key, out var color))
                    {
                        continue;
                    }

                    for (var py = 0; py < scale; py++)
                    {
                        for (var px = 0; px < scale; px++)
                        {
                            texture.SetPixel(column * scale + px, size - 1 - (row * scale + py), color);
                        }
                    }
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateSoftCircleSprite()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var radius = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                    var alpha = distance <= 0.58f
                        ? 1f
                        : Mathf.Clamp01(1f - Mathf.SmoothStep(0.58f, 0.96f, distance));
                    texture.SetPixel(x, y, alpha <= 0f ? Color.clear : new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateQualityIconSprite(string quality)
        {
            const int width = 78;
            const int height = 34;
            var texture = new Texture2D(width, height);
            var fill = QualityIconColor(quality);
            var scale = 4;
            var letterWidth = 5;
            var letterHeight = 7;
            var spacing = 1;
            var textWidth = (quality.Length * letterWidth + (quality.Length - 1) * spacing) * scale;
            var textHeight = letterHeight * scale;
            var startX = (width - textWidth) / 2;
            var startY = (height - textHeight) / 2;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }

            for (var i = 0; i < quality.Length; i++)
            {
                DrawPixelLetter(texture, quality[i], startX + i * (letterWidth + spacing) * scale, startY, scale, fill);
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void DrawPixelLetter(Texture2D texture, char letter, int startX, int startY, int scale, Color color)
        {
            var rows = PixelLetterRows(letter);
            for (var y = 0; y < rows.Length; y++)
            {
                for (var x = 0; x < rows[y].Length; x++)
                {
                    if (rows[y][x] != '1')
                    {
                        continue;
                    }

                    for (var py = 0; py < scale; py++)
                    {
                        for (var px = 0; px < scale; px++)
                        {
                            texture.SetPixel(startX + x * scale + px, startY + (rows.Length - 1 - y) * scale + py, color);
                        }
                    }
                }
            }
        }

        private static string[] PixelLetterRows(char letter)
        {
            if (letter == 'R')
            {
                return new[]
                {
                    "11110",
                    "10001",
                    "10001",
                    "11110",
                    "10100",
                    "10010",
                    "10001",
                };
            }

            if (letter == 'S')
            {
                return new[]
                {
                    "01111",
                    "10000",
                    "10000",
                    "01110",
                    "00001",
                    "00001",
                    "11110",
                };
            }

            if (letter == 'U')
            {
                return new[]
                {
                    "10001",
                    "10001",
                    "10001",
                    "10001",
                    "10001",
                    "10001",
                    "01110",
                };
            }

            if (letter == 'L')
            {
                return new[]
                {
                    "10000",
                    "10000",
                    "10000",
                    "10000",
                    "10000",
                    "10000",
                    "11111",
                };
            }

            if (letter == 'E')
            {
                return new[]
                {
                    "11111",
                    "10000",
                    "10000",
                    "11110",
                    "10000",
                    "10000",
                    "11111",
                };
            }

            return new[]
            {
                "10001",
                "11001",
                "10101",
                "10011",
                "10001",
                "10001",
                "10001",
            };
        }

        private static Sprite CreateElementIconSprite(string element)
        {
            var fill = ElementIconColor(element);
            var border = new Color(0.08f, 0.05f, 0.03f, 1f);
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                if (element == "Fire")
                {
                    var outer = y >= 5 && y <= 27 && Math.Abs(x - 16) <= 8 - Math.Abs(y - 18) / 3;
                    var tip = y >= 4 && y <= 14 && x >= 13 && x <= 20 && x + y <= 31;
                    var leftCut = y >= 6 && y <= 15 && x <= 15 && x + y <= 22;
                    var innerCut = y >= 15 && y <= 22 && x >= 15 && x <= 20 && x + y >= 35;
                    return (outer || tip) && !leftCut && !innerCut;
                }

                if (element == "Wind")
                {
                    var leaf = Math.Pow((x - 15) / 8f, 2f) + Math.Pow((y - 17) / 10f, 2f) <= 1f && x + y >= 21 && x + y <= 42;
                    var point = x >= 20 && x <= 25 && y >= 21 && y <= 26 && x + y >= 43;
                    var stem = Math.Abs(x - y + 4) <= 1 && x >= 8 && x <= 17 && y >= 14 && y <= 24;
                    return leaf || point || stem;
                }

                if (element == "Light")
                {
                    var center = new Vector2(15.5f, 15.5f);
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    var core = distance <= 6.5f;
                    var ray = (Math.Abs(x - 16) <= 1 || Math.Abs(y - 16) <= 1 || Math.Abs(x - y) <= 1 || Math.Abs(x + y - 31) <= 1) && distance >= 9f && distance <= 13f;
                    return core || ray;
                }

                if (element == "Dark")
                {
                    var outer = Vector2.Distance(new Vector2(x, y), new Vector2(14f, 16f)) <= 11f;
                    var inner = Vector2.Distance(new Vector2(x, y), new Vector2(20f, 13f)) <= 9.5f;
                    return outer && !inner;
                }

                var dropletTop = y >= 5 && y <= 16 && Math.Abs(x - 16) <= (y - 4) / 2;
                var dropletBody = Vector2.Distance(new Vector2(x, y), new Vector2(16f, 20f)) <= 8f && y >= 13 && y <= 28;
                return dropletTop || dropletBody;
            }, fill, border);
        }

        private static Sprite CreateProfessionIconSprite(string profession)
        {
            var fill = ProfessionIconColor(profession);
            var border = new Color(0.08f, 0.05f, 0.03f, 1f);
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                if (profession == "Defense")
                {
                    var shield = y >= 4 && y <= 28 && x >= 7 && x <= 25 && Math.Abs(x - 16) <= 11 - Math.Max(0, y - 12) / 2;
                    var top = y >= 4 && y <= 10 && x >= 7 && x <= 25;
                    return shield || top;
                }

                if (profession == "Support")
                {
                    var vertical = x >= 13 && x <= 18 && y >= 6 && y <= 26;
                    var horizontal = y >= 13 && y <= 18 && x >= 6 && x <= 26;
                    var sparkle = Math.Abs(x - 24) + Math.Abs(y - 8) <= 4;
                    return vertical || horizontal || sparkle;
                }

                return IsAttackIconPixel(x, y) || IsAttackIconPixel(31 - x, y);
            }, fill, border);
        }

        private static Sprite CreateSkillIconSprite(SkillRecord skill, bool innate)
        {
            const int size = 48;
            var texture = new Texture2D(size, size);
            var palette = ResolveSkillIconPalette(skill, innate);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 23.5f));
                    if (distance > 22.5f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                    else if (distance > 19.5f)
                    {
                        texture.SetPixel(x, y, palette.Border);
                    }
                    else
                    {
                        var shade = ((x / 4 + y / 4) % 2 == 0) ? 0.02f : -0.02f;
                        texture.SetPixel(x, y, ShiftColor(palette.Back, shade));
                    }
                }
            }

            DrawSkillSymbol(texture, skill, palette);
            DrawSkillTierPips(texture, skill, palette);
            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateInscriptionIconSprite(InscriptionBookRecord book)
        {
            const int size = 48;
            var texture = new Texture2D(size, size);
            var back = book.InscriptionType == "Attack"
                ? new Color(0.42f, 0.12f, 0.10f, 1f)
                : book.InscriptionType == "Defense"
                    ? new Color(0.10f, 0.24f, 0.38f, 1f)
                    : new Color(0.18f, 0.32f, 0.18f, 1f);
            var main = book.QualityId == "orange"
                ? new Color(1f, 0.72f, 0.24f, 1f)
                : book.QualityId == "purple"
                    ? new Color(0.78f, 0.48f, 1f, 1f)
                    : new Color(0.35f, 0.72f, 1f, 1f);

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(23.5f, 23.5f));
                    if (distance > 22.5f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                    }
                    else if (distance > 19.5f)
                    {
                        texture.SetPixel(x, y, main);
                    }
                    else
                    {
                        texture.SetPixel(x, y, back);
                    }
                }
            }

            for (var y = 11; y <= 36; y++)
            {
                for (var x = 11; x <= 36; x++)
                {
                    var diamond = Math.Abs(x - 23) + Math.Abs(y - 23) <= 15;
                    var hollow = Math.Abs(x - 23) + Math.Abs(y - 23) <= 8;
                    if (diamond && !hollow)
                    {
                        texture.SetPixel(x, y, main);
                    }
                }
            }

            var pips = book.QualityId == "orange" ? 3 : book.QualityId == "purple" ? 2 : 1;
            for (var i = 0; i < pips; i++)
            {
                var cx = 18 + i * 6;
                for (var y = 36; y <= 39; y++)
                {
                    for (var x = cx - 1; x <= cx + 1; x++)
                    {
                        texture.SetPixel(x, y, Color.white);
                    }
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private struct SkillIconPalette
        {
            public Color Back;
            public Color Main;
            public Color Accent;
            public Color Border;
        }

        private static SkillIconPalette ResolveSkillIconPalette(SkillRecord skill, bool innate)
        {
            if (innate || IsExclusiveSkill(skill))
            {
                return new SkillIconPalette
                {
                    Back = new Color(0.34f, 0.10f, 0.52f, 1f),
                    Main = new Color(0.95f, 0.62f, 1f, 1f),
                    Accent = new Color(0.64f, 0.30f, 1f, 1f),
                    Border = new Color(0.16f, 0.04f, 0.25f, 1f),
                };
            }

            if (skill.AcquireType == "BossOnly" || skill.Id.Contains("_boss_"))
            {
                return new SkillIconPalette
                {
                    Back = new Color(0.18f, 0.06f, 0.08f, 1f),
                    Main = new Color(1f, 0.38f, 0.24f, 1f),
                    Accent = new Color(1f, 0.78f, 0.18f, 1f),
                    Border = new Color(0.06f, 0.02f, 0.02f, 1f),
                };
            }

            if (skill.SkillTier == "Advanced")
            {
                return new SkillIconPalette
                {
                    Back = new Color(0.36f, 0.08f, 0.06f, 1f),
                    Main = new Color(1f, 0.30f, 0.18f, 1f),
                    Accent = new Color(1f, 0.74f, 0.18f, 1f),
                    Border = new Color(0.12f, 0.02f, 0.02f, 1f),
                };
            }

            return new SkillIconPalette
            {
                Back = new Color(0.08f, 0.17f, 0.36f, 1f),
                Main = new Color(0.30f, 0.64f, 1f, 1f),
                Accent = new Color(0.72f, 0.94f, 1f, 1f),
                Border = new Color(0.02f, 0.05f, 0.12f, 1f),
            };
        }

        private static string ResolveRuntimeSkillIconKey(SkillRecord skill, bool innate)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.Id))
            {
                return "skill";
            }

            return "skill_runtime_" + skill.Id + (innate ? "_innate" : "");
        }

        private static bool IsExclusiveSkill(SkillRecord skill)
        {
            if (skill == null)
            {
                return false;
            }

            return EqualsIgnoreCase(skill.AcquireType, "Exclusive")
                || EqualsIgnoreCase(skill.SkillTier, "Exclusive")
                || ContainsIgnoreCase(skill.Id, "Skill")
                || ContainsIgnoreCase(skill.Id, "exclusive")
                || ContainsIgnoreCase(skill.IconId, "Skill")
                || ContainsIgnoreCase(skill.IconId, "exclusive");
        }

        private static Color ShiftColor(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r + amount),
                Mathf.Clamp01(color.g + amount),
                Mathf.Clamp01(color.b + amount),
                color.a);
        }

        private static void DrawSkillSymbol(Texture2D texture, SkillRecord skill, SkillIconPalette palette)
        {
            var id = skill.Id;
            var effectIds = skill.EffectIds ?? string.Empty;
            if (id.Contains("critical"))
            {
                FillDiamond(texture, 24, 22, 12, palette.Accent);
                FillCircle(texture, 24, 22, 5, Color.white);
            }
            else if (id.Contains("combo"))
            {
                DrawSlash(texture, 14, 33, 30, 13, 4, palette.Main);
                DrawSlash(texture, 20, 35, 36, 15, 3, palette.Accent);
            }
            else if (id.Contains("chase"))
            {
                DrawArrow(texture, 11, 30, 31, 16, palette.Main);
                DrawArrow(texture, 17, 34, 37, 20, palette.Accent);
            }
            else if (id.Contains("block") || id.Contains("guard") || id.Contains("shield") || effectIds.Contains("shield_wall"))
            {
                FillShield(texture, palette.Main, palette.Accent);
            }
            else if (id.Contains("ghost") || id.Contains("revival"))
            {
                FillGhost(texture, palette.Main, palette.Accent);
            }
            else if (id.Contains("exorcism") || id.Contains("summon_slayer"))
            {
                FillDiamond(texture, 24, 24, 14, palette.Main);
                DrawCross(texture, 24, 24, 9, 4, palette.Accent);
            }
            else if (id.Contains("flying"))
            {
                FillWing(texture, 15, palette.Main);
                FillWing(texture, 33, palette.Accent);
            }
            else if (id.Contains("lifesteal") || id.Contains("blood"))
            {
                FillDroplet(texture, palette.Main);
                FillCircle(texture, 28, 18, 4, palette.Accent);
            }
            else if (id.Contains("heal") || id.Contains("aid") || id.Contains("regen") || skill.SkillType == "Heal")
            {
                DrawCross(texture, 24, 24, 13, 6, palette.Main);
                FillCircle(texture, 33, 15, 3, palette.Accent);
            }
            else if (skill.SkillType == "Buff")
            {
                FillDiamond(texture, 24, 24, 13, palette.Main);
                DrawArrow(texture, 24, 32, 24, 14, palette.Accent);
            }
            else if (skill.SkillType == "Debuff" || effectIds.Contains("down") || effectIds.Contains("vulnerable"))
            {
                FillDiamond(texture, 24, 24, 13, palette.Main);
                DrawArrow(texture, 24, 14, 24, 32, palette.Accent);
            }
            else if (id.Contains("reflect") || id.Contains("counter"))
            {
                DrawArc(texture, 24, 24, 12, palette.Main);
                DrawArrow(texture, 13, 23, 21, 13, palette.Accent);
            }
            else if (id.Contains("element"))
            {
                FillCircle(texture, 24, 24, 13, palette.Main);
                DrawCross(texture, 24, 24, 10, 3, palette.Accent);
            }
            else
            {
                DrawSlash(texture, 13, 35, 35, 13, 5, palette.Main);
                FillDiamond(texture, 32, 15, 5, palette.Accent);
            }
        }

        private static void DrawSkillTierPips(Texture2D texture, SkillRecord skill, SkillIconPalette palette)
        {
            var count = skill.SkillTier == "Advanced" ? 2 : 1;
            if (skill.AcquireType == "Exclusive" || skill.Id.Contains("_Skill_"))
            {
                count = 3;
            }

            if (skill.AcquireType == "BossOnly")
            {
                count = 0;
            }

            for (var i = 0; i < count; i++)
            {
                FillCircle(texture, 16 + i * 8, 39, 2, palette.Accent);
            }
        }

        private static void FillCircle(Texture2D texture, int cx, int cy, int radius, Color color)
        {
            for (var y = cy - radius; y <= cy + radius; y++)
            {
                for (var x = cx - radius; x <= cx + radius; x++)
                {
                    if (x >= 0 && y >= 0 && x < texture.width && y < texture.height && Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= radius)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void FillDiamond(Texture2D texture, int cx, int cy, int radius, Color color)
        {
            for (var y = cy - radius; y <= cy + radius; y++)
            {
                for (var x = cx - radius; x <= cx + radius; x++)
                {
                    if (x >= 0 && y >= 0 && x < texture.width && y < texture.height && Math.Abs(x - cx) + Math.Abs(y - cy) <= radius)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void DrawSlash(Texture2D texture, int x0, int y0, int x1, int y1, int thickness, Color color)
        {
            var steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            for (var i = 0; i <= steps; i++)
            {
                var t = i / (float)Math.Max(1, steps);
                FillCircle(texture, Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), thickness, color);
            }
        }

        private static void DrawArrow(Texture2D texture, int x0, int y0, int x1, int y1, Color color)
        {
            DrawSlash(texture, x0, y0, x1, y1, 2, color);
            var dx = Math.Sign(x1 - x0);
            var dy = Math.Sign(y1 - y0);
            DrawSlash(texture, x1, y1, x1 - dx * 7, y1, 2, color);
            DrawSlash(texture, x1, y1, x1, y1 - dy * 7, 2, color);
        }

        private static void DrawCross(Texture2D texture, int cx, int cy, int radius, int thickness, Color color)
        {
            for (var y = cy - radius; y <= cy + radius; y++)
            {
                for (var x = cx - radius; x <= cx + radius; x++)
                {
                    var draw = Math.Abs(x - cx) <= thickness / 2 && Math.Abs(y - cy) <= radius
                        || Math.Abs(y - cy) <= thickness / 2 && Math.Abs(x - cx) <= radius;
                    if (draw && x >= 0 && y >= 0 && x < texture.width && y < texture.height)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void FillShield(Texture2D texture, Color main, Color accent)
        {
            for (var y = 11; y <= 36; y++)
            {
                for (var x = 13; x <= 35; x++)
                {
                    var width = 12 - Math.Max(0, y - 18) / 2;
                    if (Math.Abs(x - 24) <= width)
                    {
                        texture.SetPixel(x, y, main);
                    }
                }
            }

            DrawSlash(texture, 24, 14, 24, 32, 2, accent);
        }

        private static void FillGhost(Texture2D texture, Color main, Color accent)
        {
            FillCircle(texture, 24, 19, 10, main);
            for (var y = 19; y <= 35; y++)
            {
                for (var x = 15; x <= 33; x++)
                {
                    if (Math.Abs(x - 24) <= 10)
                    {
                        texture.SetPixel(x, y, main);
                    }
                }
            }

            FillCircle(texture, 20, 18, 2, accent);
            FillCircle(texture, 28, 18, 2, accent);
        }

        private static void FillWing(Texture2D texture, int cx, Color color)
        {
            for (var y = 14; y <= 32; y++)
            {
                for (var x = cx - 11; x <= cx + 11; x++)
                {
                    if (x >= 0 && x < texture.width && Math.Abs(x - cx) + Math.Abs(y - 23) <= 13 && ((x < 24) == (cx < 24)))
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void FillDroplet(Texture2D texture, Color color)
        {
            for (var y = 10; y <= 35; y++)
            {
                for (var x = 14; x <= 32; x++)
                {
                    var top = y <= 20 && Math.Abs(x - 23) <= (y - 8) / 2;
                    var body = Vector2.Distance(new Vector2(x, y), new Vector2(23f, 25f)) <= 10f;
                    if (top || body)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
        }

        private static void DrawArc(Texture2D texture, int cx, int cy, int radius, Color color)
        {
            for (var degree = 30; degree <= 300; degree += 6)
            {
                var angle = degree * Mathf.Deg2Rad;
                var x = cx + Mathf.RoundToInt(Mathf.Cos(angle) * radius);
                var y = cy + Mathf.RoundToInt(Mathf.Sin(angle) * radius);
                FillCircle(texture, x, y, 2, color);
            }
        }

        private static Sprite CreatePixelIconSprite(Func<int, int, bool> isFilled, Color fill, Color border)
        {
            const int size = 40;
            var texture = new Texture2D(size, size);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var sourceX = x * 32 / size;
                    var sourceY = y * 32 / size;
                    var draw = isFilled(sourceX, sourceY);
                    var edge = draw && (
                        !isFilled((x - 1) * 32 / size, sourceY) ||
                        !isFilled((x + 1) * 32 / size, sourceY) ||
                        !isFilled(sourceX, (y - 1) * 32 / size) ||
                        !isFilled(sourceX, (y + 1) * 32 / size));
                    texture.SetPixel(x, y, draw ? edge ? border : fill : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Color ElementIconColor(string element)
        {
            element = NormalizeElement(element);
            if (element == "Fire")
            {
                return new Color(1f, 0.12f, 0.10f, 1f);
            }

            if (element == "Wind")
            {
                return new Color(0.18f, 0.85f, 0.22f, 1f);
            }

            if (element == "Light")
            {
                return new Color(1f, 0.78f, 0.16f, 1f);
            }

            if (element == "Dark")
            {
                return new Color(0.62f, 0.28f, 1f, 1f);
            }

            return new Color(0.20f, 0.55f, 1f, 1f);
        }

        private static Color QualityIconColor(string quality)
        {
            if (quality == "SP")
            {
                return new Color(1f, 0.78f, 0.16f, 1f);
            }

            if (quality == "LE")
            {
                return new Color(1f, 0.42f, 0.76f, 1f);
            }

            if (quality == "R")
            {
                return new Color(0.18f, 0.95f, 0.28f, 1f);
            }

            if (quality == "SR")
            {
                return new Color(0.20f, 0.55f, 1f, 1f);
            }

            if (quality == "SSR")
            {
                return new Color(0.62f, 0.28f, 1f, 1f);
            }

            if (quality == "UR")
            {
                return new Color(1f, 0.55f, 0.08f, 1f);
            }

            return Color.white;
        }

        private static Color ProfessionIconColor(string profession)
        {
            if (profession == "Defense")
            {
                return new Color(0.48f, 0.78f, 1f, 1f);
            }

            if (profession == "Support")
            {
                return new Color(0.35f, 0.92f, 0.55f, 1f);
            }

            return new Color(1f, 0.42f, 0.22f, 1f);
        }

        private static Sprite CreateGearSprite()
        {
            const int size = 32;
            var texture = new Texture2D(size, size);
            var fill = new Color(0.95f, 0.82f, 0.45f, 1f);
            var border = new Color(0.30f, 0.20f, 0.08f, 1f);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var offset = new Vector2(x, y) - center;
                    var distance = offset.magnitude;
                    var angle = Mathf.Atan2(offset.y, offset.x);
                    var tooth = Mathf.Abs(Mathf.Sin(angle * 6f)) > 0.72f && distance >= 10f && distance <= 15f;
                    var ring = distance >= 7f && distance <= 12.5f;
                    var hole = distance < 4.5f;
                    var draw = (tooth || ring) && !hole;
                    var edge = draw && (distance < 7.8f || distance > 11.7f || distance > 14.1f);
                    texture.SetPixel(x, y, draw ? edge ? border : fill : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateTowerFlagSprite()
        {
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                var pole = x >= 8 && x <= 10 && y >= 5 && y <= 28;
                var flag = x >= 10 && x <= 25 && y >= 6 && y <= 17 && x + y <= 39;
                var foot = y >= 27 && y <= 29 && x >= 5 && x <= 17;
                return pole || flag || foot;
            }, new Color(0.98f, 0.78f, 0.20f, 1f), new Color(0.12f, 0.07f, 0.03f, 1f));
        }

        private static Sprite CreateTowerGateSprite()
        {
            return CreatePixelIconSprite(delegate(int x, int y)
            {
                var wall = x >= 5 && x <= 27 && y >= 8 && y <= 29;
                var arch = Math.Pow((x - 16) / 9f, 2f) + Math.Pow((y - 18) / 11f, 2f) <= 1f && y >= 11;
                var door = x >= 11 && x <= 21 && y >= 9 && y <= 22;
                var crenel = y >= 25 && y <= 29 && ((x >= 5 && x <= 9) || (x >= 14 && x <= 18) || (x >= 23 && x <= 27));
                return (wall || crenel) && !(arch && door);
            }, new Color(0.72f, 0.30f, 0.20f, 1f), new Color(0.12f, 0.07f, 0.03f, 1f));
        }

        private void AddPartIcons()
        {
            AddPartIcon("weapon", 0);
            AddPartIcon("helmet", 1);
            AddPartIcon("armor", 2);
            AddPartIcon("leggings", 3);
            AddPartIcon("boots", 4);
            AddPartIcon("belt", 5);
            AddPartIcon("necklace", 6);
            AddPartIcon("ring", 7);
            AddPartIcon("bracer", 8);
            AddPartIcon("cloak", 9);
            AddPartIcon("offhand", 10);
            AddPartIcon("talisman", 11);
        }

        private void AddPartIcon(string partId, int shape)
        {
            icons["part_" + partId] = CreatePartSprite(shape);
        }

        private static Sprite CreatePartSprite(int shape)
        {
            const int size = 32;
            var texture = new Texture2D(size, size);
            var fill = new Color(0.82f, 0.96f, 0.62f, 1f);
            var border = new Color(0.14f, 0.29f, 0.14f, 1f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var draw = IsPartPixel(shape, x, y);
                    var edge = draw && (
                        !IsPartPixel(shape, x - 1, y) ||
                        !IsPartPixel(shape, x + 1, y) ||
                        !IsPartPixel(shape, x, y - 1) ||
                        !IsPartPixel(shape, x, y + 1));
                    texture.SetPixel(x, y, draw ? edge ? border : fill : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static bool IsPartPixel(int shape, int x, int y)
        {
            if (x < 0 || x >= 32 || y < 0 || y >= 32)
            {
                return false;
            }

            var cx = x - 16;
            var cy = y - 16;
            switch (shape)
            {
                case 0:
                    return Math.Abs(cx + cy) <= 2 && x > 8 && x < 27 && y > 5 && y < 25;
                case 1:
                    return y >= 8 && y <= 22 && x >= 7 && x <= 25 && (y < 14 || x < 11 || x > 21);
                case 2:
                    return y >= 7 && y <= 25 && x >= 8 && x <= 24 && !(y < 13 && x > 12 && x < 20);
                case 3:
                    return y >= 6 && y <= 26 && ((x >= 9 && x <= 14) || (x >= 18 && x <= 23));
                case 4:
                    return (y >= 18 && y <= 24 && x >= 7 && x <= 25) || (y >= 10 && y < 18 && x >= 15 && x <= 23);
                case 5:
                    return y >= 13 && y <= 19 && x >= 5 && x <= 27 || (x >= 13 && x <= 19 && y >= 10 && y <= 22);
                case 6:
                    return Math.Abs(cx) + Math.Abs(cy) <= 11 && Math.Abs(cx) + Math.Abs(cy) >= 7;
                case 7:
                    return cx * cx + cy * cy <= 100 && cx * cx + cy * cy >= 42;
                case 8:
                    return x >= 8 && x <= 24 && y >= 9 && y <= 23 && !(x > 12 && x < 20 && y > 12 && y < 20);
                case 9:
                    return y >= 5 && y <= 27 && x >= 9 + y / 7 && x <= 23 - y / 9;
                case 10:
                    return x >= 9 && x <= 23 && y >= 6 && y <= 26 && Math.Abs(cx) + Math.Abs(cy) <= 13;
                case 11:
                    return (Math.Abs(cx) + Math.Abs(cy) <= 9 && y >= 9 && y <= 24)
                        || (x >= 15 && x <= 17 && y >= 5 && y <= 10);
                default:
                    return x >= 9 && x <= 23 && y >= 9 && y <= 23;
            }
        }

        private void BuildShell()
        {
            ClearChildren(transform);
            EnsureEventSystem();

            var canvasObject = new GameObject("UGUI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 1f;

            var root = canvasObject.GetComponent<RectTransform>();
            Stretch(root);
            AddImage(canvasObject, BackgroundColor);

            var safe = CreatePanel(root, "SafeArea", BackgroundColor);
            Stretch(safe);
            SetOffset(safe, ShellHorizontalInset, ShellVerticalInset + BottomNavHeight + 8f, -ShellHorizontalInset, -ShellVerticalInset);
            var safeLayout = safe.gameObject.AddComponent<VerticalLayoutGroup>();
            safeLayout.spacing = 4f;
            safeLayout.padding = new RectOffset(0, 0, 0, 0);
            safeLayout.childControlWidth = true;
            safeLayout.childControlHeight = true;
            safeLayout.childForceExpandWidth = true;
            safeLayout.childForceExpandHeight = false;

            statusRoot = CreatePanel(safe, "TopStatus", PanelColor);
            SetLayout(statusRoot, -1f, TopStatusHeight, 1f, 0f);
            BuildStatusBar(statusRoot);
            AddMainSectionFrame(statusRoot);

            contentRoot = CreatePanel(safe, "Content", PanelColor);
            SetLayout(contentRoot, -1f, -1f, 1f, 1f);
            var contentLayout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.spacing = 4f;
            contentLayout.childControlHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            navRoot = CreatePanel(root, "BottomNav", PanelColor);
            navRoot.anchorMin = new Vector2(0f, 0f);
            navRoot.anchorMax = new Vector2(1f, 0f);
            navRoot.pivot = new Vector2(0.5f, 0f);
            navRoot.offsetMin = new Vector2(ShellHorizontalInset, ShellVerticalInset);
            navRoot.offsetMax = new Vector2(-ShellHorizontalInset, ShellVerticalInset + BottomNavHeight);
            var navLayout = navRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            navLayout.padding = new RectOffset(6, 6, 6, 6);
            navLayout.spacing = 4f;
            navLayout.childControlHeight = true;
            navLayout.childControlWidth = true;
            navLayout.childForceExpandHeight = true;
            navLayout.childForceExpandWidth = true;
            BuildBottomNav();

            rewardFlightLayer = CreateContainer(root, "RewardFlightLayer");
            Stretch(rewardFlightLayer);
            rewardFlightLayer.gameObject.SetActive(false);

            modalLayer = CreateContainer(root, "ModalLayer");
            Stretch(modalLayer);
            modalLayer.gameObject.SetActive(false);

            narrativeLayer = CreateContainer(root, "NarrativeLayer");
            Stretch(narrativeLayer);
        }

        private void BuildStatusBar(RectTransform parent)
        {
            var layout = parent.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.spacing = 0f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleCenter;

            var left = CreateContainer(parent, "StatusLeft");
            SetLayout(left, 260f, 60f, 0f, 0f);
            var leftLayout = left.gameObject.AddComponent<HorizontalLayoutGroup>();
            leftLayout.childAlignment = TextAnchor.MiddleLeft;
            leftLayout.childControlHeight = true;
            leftLayout.childControlWidth = true;
            statusText = AddText(left, "", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            ApplyUiTextStyle(statusText, UiTextStyle.EmphasisValue, UiTextSurface.Dark);
            SetLayout(statusText.rectTransform, -1f, 48f, 1f, 0f);

            var center = CreateContainer(parent, "StatusCenter");
            SetLayout(center, -1f, 60f, 1f, 0f);
            var centerLayout = center.gameObject.AddComponent<HorizontalLayoutGroup>();
            centerLayout.spacing = 22f;
            centerLayout.childAlignment = TextAnchor.MiddleCenter;
            centerLayout.childControlWidth = true;
            centerLayout.childControlHeight = true;
            centerLayout.childForceExpandWidth = false;
            staminaText = BuildStatusResource(center, "stat_spd", 212f, 158f);
            diamondText = BuildStatusResource(center, "diamond", 150f, 96f);
            resourceText = BuildStatusResource(center, "gold", 150f, 96f);

            var right = CreateContainer(parent, "StatusRight");
            SetLayout(right, 76f, 60f, 0f, 0f);
            var rightLayout = right.gameObject.AddComponent<HorizontalLayoutGroup>();
            rightLayout.spacing = 8f;
            rightLayout.childControlWidth = true;
            rightLayout.childControlHeight = true;
            rightLayout.childForceExpandWidth = false;
            rightLayout.childAlignment = TextAnchor.MiddleRight;
            var settingsButton = CreateSquareIconButton(right, "settings", activePanel == MainPanel.Settings ? AccentColor : CardColor, delegate
            {
                ToggleDrawerPanel(MainPanel.Settings);
            });
            SetLayout(settingsButton.GetComponent<RectTransform>(), 60f, 60f, 0f, 0f);
        }

        private Text BuildStatusResource(RectTransform parent, string iconKey, float groupWidth, float textWidth)
        {
            var group = CreateContainer(parent, iconKey + "Resource");
            SetLayout(group, groupWidth, 54f, 0f, 0f);
            var layout = group.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            AddIconImage(group, iconKey, 34f);
            var text = AddText(group, "", 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            ApplyUiTextStyle(text, UiTextStyle.StatValue, UiTextSurface.Dark);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(text.rectTransform, textWidth, 48f, 0f, 0f);
            return text;
        }

        private void BuildBottomNav()
        {
            ClearChildren(navRoot);

            AddNavButton(MainPanel.Role, "角色", "nav_role");
            AddNavButton(MainPanel.Team, "队伍", "nav_team");
            AddNavButton(MainPanel.Dungeon, "副本", "nav_dungeon");
            AddNavButton(MainPanel.Quest, "任务", "nav_quest");
            AddNavButton(MainPanel.Bag, "背包", "nav_bag");
            AddNavButton(MainPanel.Recruit, "招募", "nav_recruit");
        }

        private void AddNavButton(MainPanel panel, string label, string iconKey)
        {
            var button = CreateNavButton(navRoot, label, iconKey, activePanel == panel ? AccentColor : CardColor, delegate
            {
                ToggleDrawerPanel(panel);
            });
            SetLayout(button.GetComponent<RectTransform>(), -1f, -1f, 1f, 1f);
        }

        private void ToggleDrawerPanel(MainPanel panel)
        {
            CancelDungeonResultCountdown();
            activePanel = activePanel == panel ? MainPanel.Tower : panel;
            RequestRefreshAll();
        }

        private void RequestRefreshAll()
        {
            if (deferredRefreshCoroutine != null)
            {
                StopCoroutine(deferredRefreshCoroutine);
            }

            deferredRefreshCoroutine = StartCoroutine(RefreshAllNextFrame());
        }

        private IEnumerator RefreshAllNextFrame()
        {
            yield return null;
            deferredRefreshCoroutine = null;
            RefreshAll();
        }

        private void RefreshAll()
        {
            if (runtime == null || runtime.State == null)
            {
                return;
            }

            RefreshStatus();
            BuildBottomNav();
            StopFloatingFeedback();
            StopBattleActionGaugeAnimations();
            battleRoundText = null;
            battleSpeedText = null;
            battleStatsTagImage = null;
            towerPerspectiveArea = null;
            battleAnimationLayer = null;
            battleStatsPanelHost = null;
            planeBattleBackgroundLayers.Clear();
            planeBattleHudRoot = null;
            planeBattleHudText = null;
            planeBattleHudDefaultText = string.Empty;
            topBattleNotice = null;
            battleUnitViews.Clear();
            ClearChildren(contentRoot);

            if (activePanel == MainPanel.Role)
            {
                BuildRolePanel(contentRoot);
            }
            else if (activePanel == MainPanel.Team)
            {
                BuildTeamPanel(contentRoot);
            }
            else if (activePanel == MainPanel.Dungeon)
            {
                BuildDungeonPanel(contentRoot);
            }
            else if (activePanel == MainPanel.Tower)
            {
                BuildTowerPanel(contentRoot);
            }
            else if (activePanel == MainPanel.Quest)
            {
                BuildQuestPanel(contentRoot);
            }
            else if (activePanel == MainPanel.Bag)
            {
                BuildBagPanel(contentRoot);
            }
            else if (activePanel == MainPanel.Recruit)
            {
                BuildRecruitPanel(contentRoot);
            }
            else if (activePanel == MainPanel.Fusion)
            {
                BuildFusionPanel(contentRoot);
            }
            else if (activePanel == MainPanel.Codex)
            {
                BuildCodexPanel(contentRoot);
            }
            else
            {
                BuildSettingsPanel(contentRoot);
            }

            UpdateIdleChatterLoop();
        }

        private void RefreshStatus()
        {
            var state = runtime.State;
            runtime.RefreshStamina();
            statusText.text = "军团等级：" + state.AccountLevel;
            staminaText.text = state.Stamina + "/" + runtime.GetTowerStaminaMax();
            resourceText.text = state.Gold.ToString();
            diamondText.text = state.Diamond.ToString();
        }

        private void RefreshAutoTowerUi()
        {
            if (activePanel == MainPanel.Tower && (modalLayer == null || !modalLayer.gameObject.activeSelf))
            {
                suppressEntryStory = true;
                RefreshAll();
                suppressEntryStory = false;
                return;
            }

            RefreshStatus();
        }

        private void BuildTowerPanel(RectTransform parent)
        {
            var state = runtime.State;
            var stage = runtime.Store.TowerStageById[state.CurrentStage];
            var splitRoot = CreatePanel(parent, "TowerSplitRoot", PanelColor);
            SetLayout(splitRoot, -1f, -1f, 1f, 1f);

            var battleArea = CreateContainer(splitRoot, "TowerBattleHalf");
            battleArea.anchorMin = new Vector2(0f, 0.5f);
            battleArea.anchorMax = new Vector2(1f, 1f);
            battleArea.offsetMin = new Vector2(0f, 1f);
            battleArea.offsetMax = Vector2.zero;

            var bottomArea = CreateContainer(splitRoot, "TowerBottomHalf");
            bottomArea.anchorMin = Vector2.zero;
            bottomArea.anchorMax = new Vector2(1f, 0.5f);
            bottomArea.offsetMin = Vector2.zero;
            bottomArea.offsetMax = new Vector2(0f, -1f);

            BuildBattleModule(battleArea, stage);
            BuildTowerBottomModule(bottomArea);
            TryShowEntryStory(stage);
        }

        private void BuildTowerBottomModule(RectTransform parent)
        {
            var module = CreatePanel(parent, "TowerBottomModule", PanelColor);
            SetLayout(module, -1f, 0f, 1f, 1f);
            Stretch(module);

            battleStatsPanelHost = module;
            if (battleStatsPanelVisible)
            {
                BuildBattleStatsPanel(battleStatsPanelHost);
            }
            else if (!TryBuildBattleCharacterDetailPanel(battleStatsPanelHost) && lastDungeonRunResult != null)
            {
                BuildDungeonLootPanel(battleStatsPanelHost, lastDungeonRunResult);
            }

            AddMainSectionFrame(module);
        }

        private void BuildRolePanel(RectTransform parent)
        {
            var characters = new List<CharacterInstance>(runtime.State.Characters);
            characters.Sort(CompareRolePanelCharacters);

            var selected = ResolveSelectedRoleCharacter(characters);
            var splitRoot = CreatePanel(parent, "RoleSplitRoot", PanelColor);
            SetLayout(splitRoot, -1f, -1f, 1f, 1f);

            var detailModule = CreateContainer(splitRoot, "RoleDetailModule");
            detailModule.anchorMin = new Vector2(0f, 0.5f);
            detailModule.anchorMax = new Vector2(1f, 1f);
            detailModule.offsetMin = new Vector2(0f, 4f);
            detailModule.offsetMax = Vector2.zero;

            var bagModule = CreateContainer(splitRoot, "RoleBagModule");
            bagModule.anchorMin = Vector2.zero;
            bagModule.anchorMax = new Vector2(1f, 0.5f);
            bagModule.offsetMin = Vector2.zero;
            bagModule.offsetMax = new Vector2(0f, -4f);

            BuildRoleSelectedPanel(detailModule, selected);
            BuildRoleBagModule(bagModule, characters, selected);
        }

        private void BuildRoleBagModule(RectTransform parent, List<CharacterInstance> characters, CharacterInstance selected)
        {
            var panel = CreatePanel(parent, "RoleBagPanel", PanelColor);
            Stretch(panel);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var list = CreateCharacterRosterGrid(panel, "RoleCharacterList");
            AttachRoleRosterScrollKeeper(list);
            foreach (var character in characters)
            {
                BuildRoleCharacterCard(list, character, selected != null && character.InstanceId == selected.InstanceId);
            }
        }

        private void AttachRoleRosterScrollKeeper(RectTransform content)
        {
            roleRosterScrollRect = content == null ? null : content.GetComponentInParent<ScrollRect>();
            if (roleRosterScrollRect == null)
            {
                return;
            }

            roleRosterScrollRect.verticalNormalizedPosition = roleRosterScrollPosition;
            roleRosterScrollRect.onValueChanged.AddListener(delegate(Vector2 value)
            {
                roleRosterScrollPosition = Mathf.Clamp01(value.y);
            });
            StartCoroutine(RestoreRoleRosterScrollNextFrame(roleRosterScrollRect, roleRosterScrollPosition));
        }

        private IEnumerator RestoreRoleRosterScrollNextFrame(ScrollRect scrollRect, float position)
        {
            yield return null;
            if (scrollRect == null)
            {
                yield break;
            }

            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = Mathf.Clamp01(position);
        }

        private void AddInscriptionIcons()
        {
            if (runtime == null || runtime.Store == null || runtime.Store.InscriptionBooks == null)
            {
                return;
            }

            foreach (var book in runtime.Store.InscriptionBooks)
            {
                if (book == null || string.IsNullOrWhiteSpace(book.IconId))
                {
                    continue;
                }

                icons[book.IconId] = CreateInscriptionIconSprite(book);
            }
        }

        private CharacterInstance ResolveSelectedRoleCharacter(List<CharacterInstance> characters)
        {
            if (characters == null || characters.Count == 0)
            {
                selectedRoleCharacterId = string.Empty;
                return null;
            }

            if (!string.IsNullOrWhiteSpace(selectedRoleCharacterId))
            {
                foreach (var character in characters)
                {
                    if (character != null && character.InstanceId == selectedRoleCharacterId)
                    {
                        return character;
                    }
                }
            }

            selectedRoleCharacterId = characters[0].InstanceId;
            return characters[0];
        }

        private void SelectRoleCharacter(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            CaptureRoleRosterScrollPosition();
            selectedRoleCharacterId = character.InstanceId;
            ClearSelectedCharacterDetailInfo();
            RefreshAll();
        }

        private void CaptureRoleRosterScrollPosition()
        {
            if (roleRosterScrollRect == null)
            {
                return;
            }

            roleRosterScrollPosition = Mathf.Clamp01(roleRosterScrollRect.verticalNormalizedPosition);
        }

        private void BuildRoleSelectedPanel(RectTransform parent, CharacterInstance character)
        {
            var panel = CreatePanel(parent, "RoleSelectedPanel", PanelColor);
            Stretch(panel);
            BuildCharacterSummaryDetailModule(panel, character, true, null);
        }

        private void BuildCharacterSummaryDetailModule(
            RectTransform panel,
            CharacterInstance character,
            bool showActions,
            UnityEngine.Events.UnityAction closeAction)
        {
            if (character == null)
            {
                AddText(panel, "暂无角色", 34, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                return;
            }

            var left = CreateContainer(panel, "CharacterBaseInfoHost");
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0.5f, 1f);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-3f, 0f);
            BuildCharacterBaseInfoModule(left, character, showActions);

            var right = CreatePanel(panel, "CharacterPagedModule", CardColor);
            right.anchorMin = new Vector2(0.5f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(3f, 0f);
            right.offsetMax = Vector2.zero;
            BuildCharacterPagedModule(right, character, showActions, closeAction);
        }

        private void BuildCharacterBaseInfoModule(RectTransform parent, CharacterInstance character, bool showActions)
        {
            var unit = BuildCharacterDisplayUnit(character);
            var bodyColor = CodexCardBodyColor(unit);
            var panel = CreatePanel(parent, "CharacterBaseInfoModule", bodyColor);
            Stretch(panel);
            ApplyBattleCardShape(panel, bodyColor);
            BuildCharacterBaseInfoElementFrame(panel, unit);
            if (!string.IsNullOrWhiteSpace(selectedCharacterDetailInfoKind))
            {
                BuildCharacterDetailInfoOverlay(panel, character, showActions);
                ApplyCharacterBaseInfoTextOutline(panel);
                return;
            }

            BuildCharacterBaseHeader(panel, character);
            BuildCharacterBasePortrait(panel, character);
            BuildCharacterBaseScore(panel, character);
            BuildCharacterBaseStats(panel, character);
            ApplyCharacterBaseInfoTextOutline(panel);
        }

        private void BuildCharacterBaseInfoElementFrame(RectTransform parent, BattleDisplayUnit unit)
        {
            var quality = QualityIconColor(unit.Quality);
            var glowColor = quality;
            glowColor.a = 0.26f;
            var glow = CreatePanel(parent, "CharacterBaseElementGlow", glowColor);
            Stretch(glow);
            SetOffset(glow, 1f, 1f, -1f, -1f);
            var glowImage = glow.GetComponent<Image>();
            glowImage.sprite = GetBattleCardBorderSprite();
            glowImage.type = Image.Type.Sliced;
            glowImage.raycastTarget = false;

            var borderColor = quality;
            borderColor.a = 0.92f;
            var border = CreatePanel(parent, "CharacterBaseElementBorder", borderColor);
            Stretch(border);
            SetOffset(border, 3f, 3f, -3f, -3f);
            var borderImage = border.GetComponent<Image>();
            borderImage.sprite = GetBattleCardBorderSprite();
            borderImage.type = Image.Type.Sliced;
            borderImage.raycastTarget = false;

            var inner = CreatePanel(parent, "CharacterBaseInnerRim", new Color(0.02f, 0.014f, 0.01f, 0.72f));
            Stretch(inner);
            SetOffset(inner, 5f, 5f, -5f, -5f);
            var innerImage = inner.GetComponent<Image>();
            innerImage.sprite = GetBattleCardInnerBorderSprite();
            innerImage.type = Image.Type.Sliced;
            innerImage.raycastTarget = false;
        }

        private static void ApplyCharacterBaseInfoTextOutline(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            var texts = parent.GetComponentsInChildren<Text>(true);
            for (var i = 0; i < texts.Length; i++)
            {
                ApplyCharacterBaseInfoTextOutline(texts[i]);
            }
        }

        private static void ApplyCharacterBaseInfoTextOutline(Text text)
        {
            if (text == null)
            {
                return;
            }

            ApplyUiTextStyle(text, UiTextStyle.StatLabel, UiTextSurface.ElementDark);
        }

        private void BuildCharacterBaseHeader(RectTransform parent, CharacterInstance character)
        {
            var row = CreateContainer(parent, "CharacterBaseHeader");
            row.anchorMin = new Vector2(0f, 0.872f);
            row.anchorMax = new Vector2(1f, 1f);
            row.offsetMin = new Vector2(28f, 0f);
            row.offsetMax = new Vector2(-28f, -6f);

            var title = AddStyledCompactText(row, FullCharacterName(character), 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.MainTitle, UiTextSurface.ElementDark);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.rectTransform.anchorMin = new Vector2(0f, 0f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = new Vector2(-74f, 0f);

            BuildRoleTriTag(row, character, 66f, 66f);

            var divider = CreatePanel(parent, "CharacterBaseHeaderDivider", AccentColor);
            divider.anchorMin = new Vector2(0f, 0.872f);
            divider.anchorMax = new Vector2(1f, 0.872f);
            divider.pivot = new Vector2(0.5f, 1f);
            divider.offsetMin = new Vector2(28f, -1f);
            divider.offsetMax = new Vector2(-28f, 1f);
        }

        private void BuildRoleTriTag(RectTransform parent, CharacterInstance character, float width, float height)
        {
            var tag = CreateContainer(parent, "RoleTriTag");
            tag.anchorMin = new Vector2(1f, 0.5f);
            tag.anchorMax = new Vector2(1f, 0.5f);
            tag.pivot = new Vector2(1f, 0.5f);
            tag.sizeDelta = new Vector2(width, height);
            tag.anchoredPosition = Vector2.zero;
            var hitArea = tag.gameObject.AddComponent<Image>();
            hitArea.color = TransparentColor;
            hitArea.raycastTarget = true;
            var unit = BuildCharacterDisplayUnit(character);
            var badgeSize = Math.Min(width, height);
            BuildRoleLevelBadge(tag, unit, new Vector2(0.5f, 0.5f), badgeSize, Mathf.RoundToInt(badgeSize * 0.36f));
            AddCardButton(tag, delegate { ShowRoleTriTagTip(character, tag); });
        }

        private void BuildCharacterBaseScore(RectTransform parent, CharacterInstance character)
        {
            var score = AddStyledCompactText(parent, "评分 " + Mathf.RoundToInt(CalculateDisplayedRatingScore(character)), 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleRight, UiTextStyle.EmphasisValue, UiTextSurface.ElementDark);
            score.rectTransform.anchorMin = new Vector2(1f, 0.872f);
            score.rectTransform.anchorMax = new Vector2(1f, 0.872f);
            score.rectTransform.pivot = new Vector2(1f, 1f);
            score.rectTransform.sizeDelta = new Vector2(250f, 42f);
            score.rectTransform.anchoredPosition = new Vector2(-28f, -6f);
            score.transform.SetAsLastSibling();
        }

        private void BuildCharacterBasePortrait(RectTransform parent, CharacterInstance character)
        {
            var frame = CreateContainer(parent, "CharacterBasePortraitFrame");
            frame.anchorMin = new Vector2(0f, 0.35f);
            frame.anchorMax = new Vector2(1f, 0.852f);
            frame.offsetMin = new Vector2(10f, 0f);
            frame.offsetMax = new Vector2(-10f, 0f);

            var pawn = CreateContainer(frame, "CharacterBasePortraitPawn");
            pawn.anchorMin = new Vector2(0.5f, 0.5f);
            pawn.anchorMax = new Vector2(0.5f, 0.5f);
            pawn.pivot = new Vector2(0.5f, 0.5f);
            pawn.sizeDelta = new Vector2(420f, 420f);
            pawn.anchoredPosition = new Vector2(0f, -8f);
            var unit = BuildCharacterDisplayUnit(character);
            if (!BuildSpriteBattlePawn(pawn, unit, 420f, 0f, false, false))
            {
                BuildProceduralBattlePawn(pawn, unit);
            }
        }

        private void BuildCharacterBaseStats(RectTransform parent, CharacterInstance character)
        {
            var finalStats = CalculateDisplayedFinalStats(character);
            var levelOnly = CalculateDisplayedLevelOnlyStats(character);
            var showBonus = character == null || string.IsNullOrWhiteSpace(character.EnemyType);
            var baseStats = showBonus ? levelOnly : finalStats;
            var list = CreatePanel(parent, "CharacterBaseStats", CharacterDetailStatsPanelColor());
            list.anchorMin = new Vector2(0f, 0.005f);
            list.anchorMax = new Vector2(1f, 0.35f);
            list.offsetMin = new Vector2(10f, 2f);
            list.offsetMax = new Vector2(-10f, -4f);
            var listImage = list.GetComponent<Image>();
            listImage.sprite = GetBattleCardShapeSprite();
            listImage.type = Image.Type.Sliced;
            BuildCharacterBaseStatLine(list, 0, "生命", baseStats.Hp.ToString(), showBonus ? FormatStatBonus(finalStats.Hp - levelOnly.Hp) : string.Empty);
            BuildCharacterBaseStatLine(list, 1, "攻击", baseStats.Atk.ToString(), showBonus ? FormatStatBonus(finalStats.Atk - levelOnly.Atk) : string.Empty);
            BuildCharacterBaseStatLine(list, 2, "速度", baseStats.Spd.ToString(), showBonus ? FormatStatBonus(finalStats.Spd - levelOnly.Spd) : string.Empty);
            BuildCharacterBaseDualStatLine(
                list,
                3,
                "暴击几率",
                finalStats.CritRate + "%",
                IsFinalPercentStatCapped("CritRate", finalStats.CritRate),
                "效果命中",
                finalStats.Accuracy + "%",
                IsFinalPercentStatCapped("Accuracy", finalStats.Accuracy));
            BuildCharacterBaseDualStatLine(
                list,
                4,
                "暴击伤害",
                finalStats.CritDamage + "%",
                IsFinalPercentStatCapped("CritDamage", finalStats.CritDamage),
                "效果抵抗",
                finalStats.Resistance + "%",
                IsFinalPercentStatCapped("Resistance", finalStats.Resistance));
        }

        private static Color CharacterDetailStatsPanelColor()
        {
            return new Color(0.18f, 0.135f, 0.095f, 0.86f);
        }

        private void BuildCharacterBaseStatLine(RectTransform parent, int rowIndex, string label, string value, string bonus)
        {
            var row = CreateContainer(parent, "CharacterBaseStatLine");
            PositionCharacterBaseStatRow(row, rowIndex);

            BuildCharacterBaseStatCell(row, label, 0.02f, 0.30f, 27, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel);
            BuildCharacterBaseStatCell(row, value, 0.30f, 0.49f, 27, TextColor, TextAnchor.MiddleRight, UiTextStyle.StatValue);
            BuildCharacterBaseStatCell(row, bonus, 0.55f, 0.78f, 27, new Color(0.65f, 1f, 0.32f, 1f), TextAnchor.MiddleLeft, UiTextStyle.StatBonus);
        }

        private static string FormatStatBonus(int value)
        {
            return (value >= 0 ? "+" : "") + value;
        }

        private void BuildCharacterBaseDualStatLine(RectTransform parent, int rowIndex, string leftLabel, string leftValue, bool leftCapped, string rightLabel, string rightValue, bool rightCapped)
        {
            var row = CreateContainer(parent, "CharacterBaseDualStatLine");
            PositionCharacterBaseStatRow(row, rowIndex);

            BuildCharacterBaseStatCell(row, leftLabel, 0.02f, 0.30f, 27, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel);
            BuildCharacterBaseStatCell(row, leftValue, 0.30f, 0.49f, 27, leftCapped ? StatCapTextColor() : TextColor, TextAnchor.MiddleRight, UiTextStyle.StatValue);
            BuildCharacterBaseStatCell(row, rightLabel, 0.55f, 0.84f, 27, TextColor, TextAnchor.MiddleLeft, UiTextStyle.StatLabel);
            BuildCharacterBaseStatCell(row, rightValue, 0.84f, 0.98f, 27, rightCapped ? StatCapTextColor() : TextColor, TextAnchor.MiddleRight, UiTextStyle.StatValue);
        }

        private bool IsFinalPercentStatCapped(string stat, int value)
        {
            return value >= ResolveFinalPercentStatMax(stat);
        }

        private int ResolveFinalPercentStatMax(string stat)
        {
            var id = "CharacterStatMax" + stat;
            return runtime != null && runtime.Store != null && runtime.Store.TryGetConfigInt(id, out var max) && max > 0
                ? max
                : stat == "CritDamage" ? 999 : 100;
        }

        private static Color StatCapTextColor()
        {
            return new Color(1f, 0.24f, 0.16f, 1f);
        }

        private Text BuildCharacterBaseStatCell(RectTransform parent, string text, float minX, float maxX, int fontSize, Color color, TextAnchor alignment, UiTextStyle style)
        {
            var cell = AddStyledCompactText(parent, text, fontSize, FontStyle.Bold, color, alignment, style, UiTextSurface.ElementDark);
            cell.horizontalOverflow = HorizontalWrapMode.Overflow;
            cell.verticalOverflow = VerticalWrapMode.Overflow;
            cell.rectTransform.anchorMin = new Vector2(minX, 0f);
            cell.rectTransform.anchorMax = new Vector2(maxX, 1f);
            cell.rectTransform.offsetMin = Vector2.zero;
            cell.rectTransform.offsetMax = Vector2.zero;
            return cell;
        }

        private static void PositionCharacterBaseStatRow(RectTransform row, int rowIndex)
        {
            const float rowCount = 5f;
            var rowHeight = 1f / rowCount;
            row.anchorMin = new Vector2(0f, 1f - (rowIndex + 1f) * rowHeight);
            row.anchorMax = new Vector2(1f, 1f - rowIndex * rowHeight);
            row.pivot = new Vector2(0.5f, 0.5f);
            row.offsetMin = new Vector2(18f, 2f);
            row.offsetMax = new Vector2(-18f, -2f);
        }

        private void BuildCharacterDetailInfoOverlay(RectTransform parent, CharacterInstance character, bool showActions)
        {
            var overlay = CreatePanel(parent, "CharacterDetailInfoOverlay", new Color(0.13f, 0.095f, 0.055f, 1f));
            Stretch(overlay);

            var titleFontSize = selectedCharacterDetailInfoKind == "CharacterSkill" ? 26 : 22;
            var title = AddText(overlay, ResolveSelectedCharacterDetailTitle(character), titleFontSize, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.offsetMin = new Vector2(12f, -46f);
            title.rectTransform.offsetMax = new Vector2(-12f, -8f);

            if (selectedCharacterDetailInfoKind == "CharacterSkill")
            {
                BuildCharacterSkillDetailOverlayBody(overlay, character);
                return;
            }

            var desc = AddText(overlay, ResolveSelectedCharacterDetailDescription(character), 16, FontStyle.Normal, TextColor, TextAnchor.UpperLeft);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Truncate;
            desc.lineSpacing = 1.18f;
            desc.rectTransform.anchorMin = new Vector2(0f, 0f);
            desc.rectTransform.anchorMax = new Vector2(1f, 1f);
            desc.rectTransform.offsetMin = new Vector2(14f, 14f);
            desc.rectTransform.offsetMax = new Vector2(-14f, -54f);
        }

        private void BuildCharacterSkillDetailOverlayBody(RectTransform overlay, CharacterInstance character)
        {
            if (character == null || string.IsNullOrWhiteSpace(selectedCharacterDetailInfoId))
            {
                return;
            }

            var body = CreateDetailScrollContent(overlay, "SkillDetailBody");
            var scroll = body.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                var scrollRect = scroll.GetComponent<RectTransform>();
                scrollRect.anchorMin = new Vector2(0f, 0f);
                scrollRect.anchorMax = new Vector2(1f, 1f);
                scrollRect.offsetMin = new Vector2(14f, 14f);
                scrollRect.offsetMax = new Vector2(-14f, -54f);
                scroll.verticalScrollbar = null;
                scroll.horizontalScrollbar = null;
            }

            var layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 18f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var cap = Math.Max(0, CharacterSkillService.GetSkillLevelCap(character.Level, selectedCharacterDetailSkillIndex));
            var level = Mathf.Clamp(character.GetSkillLevel(selectedCharacterDetailInfoId), 0, cap);
            if (!runtime.Store.SkillById.TryGetValue(selectedCharacterDetailInfoId, out var skill))
            {
                return;
            }

            BuildSkillLevelOneInfoModule(body, skill, level, selectedCharacterDetailSkillIndex);
            BuildSkillLevelChangeBlocks(body, skill, level, selectedCharacterDetailSkillIndex);
            BuildSkillEffectDescriptionModule(body, skill, GetSkillDisplayMaxLevel(skill, selectedCharacterDetailSkillIndex));
        }

        private void AddSkillDetailParagraph(RectTransform parent, string text, Color color)
        {
            AddSkillDetailParagraph(parent, text, color, 26f);
        }

        private Text AddSkillDetailParagraph(RectTransform parent, string text, Color color, float height)
        {
            var label = AddText(parent, ColorizeSkillAttributeKeywords(text), 16, FontStyle.Normal, color, TextAnchor.UpperLeft);
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.32f;
            SetFixedHeightLayout(label.rectTransform, height);
            return label;
        }

        private static float EstimateSkillDetailTextHeight(string text, float minHeight, float maxHeight)
        {
            var plain = StripRichText(text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(plain))
            {
                return minHeight;
            }

            var explicitLines = plain.Split('\n').Length;
            var estimatedWrappedLines = Math.Max(1, Mathf.CeilToInt(plain.Length / 11f));
            var lineCount = Math.Max(explicitLines, estimatedWrappedLines);
            return Mathf.Clamp(12f + lineCount * 28f, minHeight, maxHeight);
        }

        private void BuildSkillLevelOneInfoModule(RectTransform parent, SkillRecord skill, int level, int skillIndex)
        {
            if (parent == null || skill == null)
            {
                return;
            }

            var previewLevel = Mathf.Clamp(level <= 0 ? 1 : level, 1, GetSkillDisplayMaxLevel(skill, skillIndex));
            var semanticText = ColorizeSkillEffectNames(BuildCurrentStructuredSkillDescription(skill, previewLevel), skill).Trim();
            var formulaText = BuildSkillFormulaDescription(skill, previewLevel, true).Trim();
            var applicationText = BuildSkillEffectApplicationSummary(skill, previewLevel);
            var currentDesc = BuildOrderedSkillCurrentDescription(formulaText, semanticText, applicationText);

            var descHeight = EstimateSkillDetailTextHeight(currentDesc, 48f, 96f);
            var headerHeight = 30f;
            var moduleSpacing = 12f;
            var moduleVerticalPadding = 8f;
            var moduleHeight = headerHeight + moduleSpacing + descHeight + moduleVerticalPadding * 2f;

            var module = CreateContainer(parent, "SkillLevelOneInfoModule");
            SetFixedHeightLayout(module, moduleHeight);
            var layout = module.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, Mathf.RoundToInt(moduleVerticalPadding), Mathf.RoundToInt(moduleVerticalPadding));
            layout.spacing = moduleSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            BuildSkillCurrentLevelHeader(module, level, skillIndex, skill.SkillCategory == "Active", ResolveSkillCooldown(skill, previewLevel));
            Text descLabel = null;
            if (!string.IsNullOrWhiteSpace(currentDesc))
            {
                descLabel = AddSkillDetailParagraph(module, currentDesc, TextColor, descHeight);
            }

            if (descLabel != null)
            {
                descHeight = ResolveSkillDetailTextHeight(descLabel, descHeight, 48f);
                SetFixedHeightLayout(descLabel.rectTransform, descHeight);
                SetFixedHeightLayout(module, headerHeight + moduleSpacing + descHeight + moduleVerticalPadding * 2f);
            }
        }

        private static string BuildOrderedSkillCurrentDescription(string formulaText, string semanticText, string applicationText)
        {
            var parts = new List<string>();
            var hasFormula = !string.IsNullOrWhiteSpace(formulaText);
            if (hasFormula)
            {
                parts.Add(formulaText.Trim().TrimEnd('。'));
            }

            if (!string.IsNullOrWhiteSpace(semanticText))
            {
                parts.Add(semanticText.Trim().TrimEnd('。'));
            }

            if (!string.IsNullOrWhiteSpace(applicationText))
            {
                parts.Add(applicationText.Trim().TrimEnd('。'));
            }

            if (parts.Count == 0)
            {
                return string.Empty;
            }

            return string.Join(hasFormula ? "，" : "，", parts) + "。";
        }

        private void BuildSkillEffectDescriptionModule(RectTransform parent, SkillRecord skill, int skillLevel)
        {
            if (parent == null || skill == null)
            {
                return;
            }

            var effectText = BuildSkillEffectDescription(skill, skillLevel);
            if (string.IsNullOrWhiteSpace(effectText))
            {
                return;
            }

            var effectHeight = EstimateSkillDetailTextHeight(effectText, 42f, 104f);
            var module = CreateContainer(parent, "SkillEffectDescriptionModule");
            SetFixedHeightLayout(module, effectHeight + 18f);
            var layout = module.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var effectLabel = AddSkillDetailParagraph(module, effectText, TextColor, effectHeight);
            effectHeight = ResolveSkillDetailTextHeight(effectLabel, effectHeight, 42f);
            SetFixedHeightLayout(effectLabel.rectTransform, effectHeight);
            SetFixedHeightLayout(module, effectHeight + 18f);
        }

        private static float ResolveSkillDetailTextHeight(Text label, float fallbackHeight, float minHeight)
        {
            if (label == null)
            {
                return Mathf.Max(minHeight, fallbackHeight);
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(label.rectTransform);
            var width = label.rectTransform.rect.width;
            if (width <= 1f && label.rectTransform.parent is RectTransform parent)
            {
                width = Mathf.Max(1f, parent.rect.width - 2f);
            }

            var preferred = label.preferredHeight;
            if (width > 1f)
            {
                var settings = label.GetGenerationSettings(new Vector2(width, 0f));
                preferred = label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text ?? string.Empty, settings) / label.pixelsPerUnit;
            }

            return Mathf.Max(minHeight, fallbackHeight, preferred + 6f);
        }

        private static string StripRichText(string text)
        {
            return string.IsNullOrWhiteSpace(text)
                ? string.Empty
                : Regex.Replace(text, "<.*?>", string.Empty);
        }

        private void BuildSkillCurrentLevelHeader(RectTransform parent, int level, int skillIndex, bool isActive, int cooldown)
        {
            var leftText = level <= 0
                ? "角色" + CharacterSkillService.GetSkillUnlockLevel(skillIndex) + "级时解锁"
                : "等级：" + level;
            var rightText = isActive ? (cooldown > 0 ? "冷却 " + cooldown + " 回合" : "无冷却") : string.Empty;
            AddSkillSplitHeaderLine(parent, leftText, level <= 0 ? LockedTextColor() : AccentColor, rightText, new Color(0.4f, 0.85f, 0.47f, 1f), 28f);
        }

        private void AddSkillSplitHeaderLine(RectTransform parent, string leftText, Color leftColor, string rightText, Color rightColor, float height)
        {
            var row = CreateContainer(parent, "SkillHeaderLine");
            SetFixedHeightLayout(row, height);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            var left = AddText(row, leftText ?? string.Empty, 16, FontStyle.Bold, leftColor, TextAnchor.MiddleLeft);
            left.horizontalOverflow = HorizontalWrapMode.Overflow;
            left.verticalOverflow = VerticalWrapMode.Overflow;
            SetLayout(left.rectTransform, -1f, height, 1f, 0f);

            var right = AddText(row, rightText ?? string.Empty, 16, FontStyle.Bold, rightColor, TextAnchor.MiddleRight);
            right.horizontalOverflow = HorizontalWrapMode.Overflow;
            right.verticalOverflow = VerticalWrapMode.Overflow;
            SetLayout(right.rectTransform, 112f, height, 0f, 0f);
        }

        private static Color LockedTextColor()
        {
            return new Color(0.56f, 0.51f, 0.41f, 1f);
        }

        private static string FormatSignedValue(int value, string suffix)
        {
            return (value >= 0 ? "+" : "") + value + suffix;
        }

        private void BuildRoleSelectedPortrait(RectTransform parent, CharacterInstance character)
        {
            var preview = CreatePanel(parent, "RoleSelectedPortrait", EmptyCardColor);
            SetLayout(preview, 380f, -1f, 0f, 1f);

            var glow = CreateContainer(preview, "PortraitGlow");
            glow.anchorMin = new Vector2(0.5f, 0.46f);
            glow.anchorMax = new Vector2(0.5f, 0.46f);
            glow.pivot = new Vector2(0.5f, 0.5f);
            glow.sizeDelta = new Vector2(300f, 220f);
            var glowImage = glow.gameObject.AddComponent<Image>();
            glowImage.sprite = GetPlanePawnShadowSprite();
            var elementColor = ElementIconColor(ResolveCharacterElement(character));
            glowImage.color = new Color(elementColor.r, elementColor.g, elementColor.b, 0.22f);
            glowImage.raycastTarget = false;

            var pawn = CreateContainer(preview, "RolePortraitPawn");
            Stretch(pawn);
            pawn.offsetMin = new Vector2(0f, 24f);
            pawn.offsetMax = new Vector2(0f, -16f);
            var unit = BuildCharacterDisplayUnit(character);
            if (!BuildSpriteBattlePawn(pawn, unit, 430f, 0.02f, false, false))
            {
                BuildProceduralBattlePawn(pawn, unit);
            }
        }

        private void BuildRoleSelectedHeader(RectTransform parent, CharacterInstance character)
        {
            var header = CreateContainer(parent, "RoleSelectedHeader");
            SetLayout(header, -1f, 62f, 1f, 0f);
            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            var title = AddText(header, FullCharacterName(character), 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(title.rectTransform, -1f, 58f, 1f, 0f);
        }

        private void BuildRoleSelectedMeta(RectTransform parent, CharacterInstance character)
        {
            var row = CreatePanel(parent, "RoleSelectedMeta", EmptyCardColor);
            SetLayout(row, -1f, 72f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            AddIconImage(row, ElementIconKey(ResolveCharacterElement(character)), 44f);
            AddIconImage(row, ProfessionIconKey(ResolveCharacterProfession(character)), 44f);
            var text = AddText(
                row,
                character.Quality + "  Lv." + character.Level + "  " + ElementDisplayName(ResolveCharacterElement(character)) + " / " + ProfessionDisplayName(ResolveCharacterProfession(character)),
                27,
                FontStyle.Bold,
                TextColor,
                TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(text.rectTransform, -1f, 56f, 1f, 0f);
        }

        private void BuildRoleSelectedStats(RectTransform parent, CharacterInstance character)
        {
            var finalStats = CalculateDisplayedFinalStats(character);
            var table = CreatePanel(parent, "RoleSelectedStats", EmptyCardColor);
            SetLayout(table, -1f, 168f, 1f, 0f);
            var grid = table.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(12, 12, 12, 12);
            grid.cellSize = new Vector2(286f, 64f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            BuildRoleSummaryCell(table, "生命", finalStats.Hp.ToString(), "stat_hp");
            BuildRoleSummaryCell(table, "攻击", finalStats.Atk.ToString(), "stat_atk");
            BuildRoleSummaryCell(table, "速度", finalStats.Spd.ToString(), "stat_spd");
            BuildRoleSummaryCell(table, "评分", Mathf.RoundToInt(character.RatingScore).ToString(), "fusion");
        }

        private void BuildRoleSummaryCell(RectTransform parent, string label, string value, string iconKey)
        {
            var cell = CreatePanel(parent, "RoleSummaryCell", CardColor);
            var layout = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            AddIconImage(cell, iconKey, 38f);
            var text = AddText(cell, label + "  " + value, 27, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(text.rectTransform, -1f, 48f, 1f, 0f);
        }

        private void BuildRoleSelectedActions(
            RectTransform parent,
            CharacterInstance character,
            bool showActions,
            UnityEngine.Events.UnityAction closeAction)
        {
            var actions = CreateContainer(parent, "RoleSelectedActions");
            SetLayout(actions, -1f, 84f, 1f, 0f);
            var layout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleCenter;

            CreateCompactTextButton(actions, "详情", 104f, 72f, EmptyCardColor, delegate { ShowCharacterDetail(character); });
            if (!showActions)
            {
                if (closeAction != null)
                {
                    CreateCompactTextButton(actions, "关闭", 104f, 72f, CardColor, closeAction);
                }

                return;
            }

            CreateCompactTextButton(actions, GetTrainingButtonLabel(character), 154f, 72f, AccentColor, delegate { TrainRoleCharacter(character); });
            CreateCompactTextButton(actions, "图鉴", 104f, 72f, CardColor, ShowCodexModal);
        }

        private void BuildCharacterPagedModule(RectTransform parent, CharacterInstance character, bool showActions, UnityEngine.Events.UnityAction closeAction)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var content = CreatePanel(parent, "CharacterDetailGridContent", EmptyCardColor);
            SetLayout(content, -1f, -1f, 1f, 1f);
            BuildCharacterSkillSkillPanel(content, character, showActions);

            BuildCharacterDetailBottomBar(parent, character, showActions, closeAction);
        }

        private void BuildCharacterDetailBottomBar(RectTransform parent, CharacterInstance character, bool showActions, UnityEngine.Events.UnityAction closeAction)
        {
            var actions = CreateContainer(parent, "CharacterDetailActions");
            SetLayout(actions, -1f, 84f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.padding = new RectOffset(0, 0, 8, 0);
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            actionLayout.childAlignment = TextAnchor.MiddleCenter;

            var upgradeLabel = showActions ? GetDetailLevelButtonLabel(character) : "关闭";
            var upgradeAction = showActions
                ? new UnityEngine.Events.UnityAction(delegate { TrainRoleCharacter(character); })
                : closeAction;
            if (upgradeAction == null)
            {
                upgradeAction = delegate { };
            }

            if (!showActions)
            {
                var close = CreateCompactTextButton(actions, "关闭", -1f, 50f, EmptyCardColor, upgradeAction);
                ApplyDetailActionButtonFrame(close.GetComponent<RectTransform>());
                SetLayout(close.GetComponent<RectTransform>(), -1f, 76f, 1f, 0f);
                return;
            }

            var learn = CreateCompactTextButton(actions, "铭刻印记", -1f, 50f, CardColor, delegate
            {
                ShowSkillCultivationPanel(character, -1);
            });
            ApplyDetailActionButtonFrame(learn.GetComponent<RectTransform>());
            SetLayout(learn.GetComponent<RectTransform>(), -1f, 76f, 1f, 0f);
            var upgrade = CreateCompactTextButton(actions, upgradeLabel, -1f, 50f, showActions ? AccentColor : EmptyCardColor, upgradeAction);
            ApplyDetailActionButtonFrame(upgrade.GetComponent<RectTransform>());
            SetLayout(upgrade.GetComponent<RectTransform>(), -1f, 76f, 1f, 0f);
        }

        private string GetDetailLevelButtonLabel(CharacterInstance character)
        {
            var label = GetTrainingButtonLabel(character);
            if (label.StartsWith("升级 ", StringComparison.Ordinal))
            {
                return "提升等级";
            }

            return "提升等级";
        }

        private RectTransform CreateDetailScrollContent(RectTransform parent, string name)
        {
            var scrollObject = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
            scrollObject.transform.SetParent(parent, false);
            var scrollRect = scrollObject.GetComponent<RectTransform>();
            Stretch(scrollRect);

            var viewport = CreatePanel(scrollRect, name + "Viewport", Color.white);
            Stretch(viewport);
            var viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            var mask = viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var content = CreateContainer(viewport, name + "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, 0f);
            content.offsetMax = new Vector2(0f, 0f);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollObject.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        private void BuildCharacterSkillSkillPanel(RectTransform parent, CharacterInstance character, bool allowCultivation)
        {
            var grid = parent.gameObject.AddComponent<SkillSkillGridLayout>();
            grid.MinTitleHeight = 24f;
            grid.CellSpacing = 5f;
            grid.CellScale = 0.95f;
            grid.padding = new RectOffset(0, 0, 0, 0);
            var showInscriptionSlots = character == null || string.IsNullOrWhiteSpace(character.EnemyType);
            grid.IncludeInscription = showInscriptionSlots;

            AddCharacterSkillSectionTitle(parent, "技能");
            for (var i = 0; i < 3; i++)
            {
                var skillId = character.SkillIds != null && i < character.SkillIds.Length ? character.SkillIds[i] : string.Empty;
                BuildCharacterSkillIconCell(parent, character, skillId, i);
            }

            if (showInscriptionSlots)
            {
                AddCharacterSkillSectionTitle(parent, "印记");
                BuildCharacterInscriptionTab(parent, character, allowCultivation);
            }
        }

        private void AddCharacterSkillSectionTitle(RectTransform parent, string label)
        {
            var bar = CreatePanel(parent, "CharacterSkillSectionTitle", new Color(0.15f, 0.105f, 0.055f, 0.96f));
            var title = AddCompactText(bar, label, 28, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(title.rectTransform);
            title.raycastTarget = false;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(title);
        }

        private RectTransform CreateDetailGridRow(RectTransform parent, string name)
        {
            var row = CreateContainer(parent, name);
            SetLayout(row, -1f, -1f, 1f, 1f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        private void ApplyDetailGridCellStyle(RectTransform cell)
        {
            var image = cell.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = GetBattleCardShapeSprite();
                image.type = Image.Type.Sliced;
            }

            SetLayout(cell, -1f, -1f, 1f, 1f);
        }

        private void ApplyDetailActionButtonFrame(RectTransform buttonRect)
        {
            var image = buttonRect.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = GetBattleCardShapeSprite();
                image.type = Image.Type.Sliced;
            }

            var outline = buttonRect.gameObject.GetComponent<Outline>();
            if (outline == null)
            {
                outline = buttonRect.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = new Color(0.08f, 0.055f, 0.03f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        private void BuildCharacterSkillIconCell(RectTransform parent, CharacterInstance character, string skillId, int index)
        {
            var card = CreatePanel(parent, "SkillCell", selectedCharacterDetailInfoKind == "CharacterSkill" && selectedCharacterDetailSkillIndex == index ? AccentColor : CardColor);
            ApplyDetailGridCellStyle(card);
            AddCardButton(card, delegate
            {
                SelectCharacterSkillDetail(skillId, index);
            });

            var cap = character == null ? 0 : Math.Max(0, CharacterSkillService.GetSkillLevelCap(character.Level, index));
            var level = character == null || string.IsNullOrWhiteSpace(skillId) ? 0 : Mathf.Clamp(character.GetSkillLevel(skillId), 0, cap);
            var icon = AddDetailGridCellIcon(card, ResolveSkillIconKey(skillId));
            if (icon != null && level <= 0)
            {
                icon.color = new Color(0.36f, 0.36f, 0.36f, 0.62f);
            }

            if (level > 0)
            {
                AddSkillNameLevelStrip(card, skillId, level);
            }
        }

        private void AddSkillNameLevelStrip(RectTransform parent, string skillId, int level)
        {
            if (parent == null || string.IsNullOrWhiteSpace(skillId) || level <= 0)
            {
                return;
            }

            var strip = CreatePanel(parent, "SkillNameLevelStrip", new Color(0.035f, 0.025f, 0.018f, 0.76f));
            strip.anchorMin = new Vector2(0f, 0f);
            strip.anchorMax = new Vector2(1f, 0f);
            strip.pivot = new Vector2(0.5f, 0f);
            strip.offsetMin = new Vector2(5f, 5f);
            strip.offsetMax = new Vector2(-5f, 31f);
            strip.GetComponent<Image>().raycastTarget = false;

            var label = BuildSkillNameLevelLabel(skillId, level);
            var fontSize = ResolveSkillNameLevelFontSize(label);
            var text = AddCompactText(strip, label, fontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = fontSize;
            AddTextOutline(text);
        }

        private void BuildCharacterInscriptionTab(RectTransform parent, CharacterInstance character, bool allowCultivation)
        {
            character.EnsureInscriptionSlots();
            var nextLockedSlotIndex = FindNextLockedInscriptionSlotIndex(character);
            for (var i = 1; i <= 9; i++)
            {
                BuildInscriptionSlot(parent, character, i, allowCultivation, i == nextLockedSlotIndex);
            }
        }

        private static void ApplyInscriptionPreviewGridLayout(RectTransform parent)
        {
            var layout = parent.gameObject.AddComponent<DetailSquareGridLayout>();
            layout.Columns = 3;
            layout.Rows = 3;
            layout.Spacing = 5f;
            layout.padding = new RectOffset(0, 0, 0, 0);
        }

        private static int FindNextLockedInscriptionSlotIndex(CharacterInstance character)
        {
            if (character == null)
            {
                return -1;
            }

            for (var i = 1; i <= 9; i++)
            {
                if (character.Level < CharacterSkillService.GetInscriptionSlotUnlockLevel(i))
                {
                    return i;
                }
            }

            return -1;
        }

        private void BuildInscriptionSlot(RectTransform parent, CharacterInstance character, int slotIndex, bool allowCultivation, bool showLockedHint)
        {
            var state = FindInscriptionSlot(character, slotIndex);
            var slotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slotIndex);
            if (state != null)
            {
                state.SlotType = slotType;
            }

            var unlockLevel = CharacterSkillService.GetInscriptionSlotUnlockLevel(slotIndex);
            var levelReady = character.Level >= unlockLevel;
            var activated = state != null && state.Unlocked && levelReady;
            var selected = selectedCharacterDetailInfoKind == "Inscription" && selectedCharacterDetailSkillIndex == slotIndex;
            var hiddenLockedSlot = !levelReady && !showLockedHint;
            var slot = CreatePanel(parent, "InscriptionSlot", hiddenLockedSlot ? TransparentColor : selected ? AccentColor : ResolveInscriptionSlotBackgroundColor(slotType, levelReady, activated));
            ApplyDetailGridCellStyle(slot);
            if (!hiddenLockedSlot)
            {
                ApplyInscriptionSlotTypeFrame(slot, slotType, selected, levelReady);
            }

            var inscriptionBookId = FindInscriptionId(character, slotIndex);
            if (!hiddenLockedSlot)
            {
                AddCardButton(slot, delegate
                {
                    SelectCharacterSkillDetail(character, slotIndex, activated);
                });
            }

            if (!levelReady)
            {
                if (!showLockedHint)
                {
                    return;
                }

                var unlockText = AddCompactText(slot, unlockLevel + "级\n解锁", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                unlockText.horizontalOverflow = HorizontalWrapMode.Wrap;
                unlockText.verticalOverflow = VerticalWrapMode.Overflow;
                Stretch(unlockText.rectTransform);
                unlockText.rectTransform.offsetMin = new Vector2(6f, 6f);
                unlockText.rectTransform.offsetMax = new Vector2(-6f, -6f);
                AddTextOutline(unlockText);
                return;
            }

            if (!activated)
            {
                var autoText = AddCompactText(slot, "等级\n解锁", 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
                autoText.horizontalOverflow = HorizontalWrapMode.Wrap;
                autoText.verticalOverflow = VerticalWrapMode.Overflow;
                Stretch(autoText.rectTransform);
                autoText.rectTransform.offsetMin = new Vector2(6f, 6f);
                autoText.rectTransform.offsetMax = new Vector2(-6f, -6f);
                AddTextOutline(autoText);
                return;
            }

            if (string.IsNullOrWhiteSpace(inscriptionBookId))
            {
                return;
            }

            AddDetailGridCellIcon(slot, ResolveInscriptionIconKey(inscriptionBookId));
        }

        private static Color ResolveInscriptionSlotBackgroundColor(string slotType, bool levelReady, bool activated)
        {
            var color = ResolveInscriptionSlotTypeColor(slotType);
            var alpha = activated ? 0.30f : levelReady ? 0.22f : 0.10f;
            return new Color(
                0.055f + color.r * alpha,
                0.043f + color.g * alpha,
                0.032f + color.b * alpha,
                1f);
        }

        private void ApplyInscriptionSlotTypeFrame(RectTransform slot, string slotType, bool selected, bool levelReady)
        {
            var frame = CreatePanel(slot, "InscriptionSlotTypeFrame", TransparentColor);
            Stretch(frame);
            frame.offsetMin = new Vector2(3f, 3f);
            frame.offsetMax = new Vector2(-3f, -3f);
            var image = frame.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            var typeColor = ResolveInscriptionSlotTypeColor(slotType);
            image.color = selected ? AccentColor : new Color(typeColor.r, typeColor.g, typeColor.b, levelReady ? 0.92f : 0.42f);
            image.raycastTarget = false;
        }

        private static Color ResolveInscriptionSlotTypeColor(string slotType)
        {
            switch (slotType)
            {
                case "Attack":
                    return new Color(0.88f, 0.28f, 0.18f, 1f);
                case "Defense":
                    return new Color(0.22f, 0.58f, 0.95f, 1f);
                case "Support":
                    return new Color(0.25f, 0.82f, 0.36f, 1f);
                case "Universal":
                    return new Color(0.95f, 0.72f, 0.22f, 1f);
                default:
                    return new Color(0.62f, 0.52f, 0.38f, 1f);
            }
        }

        private Image AddDetailGridCellIcon(RectTransform parent, string iconKey)
        {
            return AddDetailGridCellIcon(parent, iconKey, 8f);
        }

        private Image AddDetailGridCellIcon(RectTransform parent, string iconKey, float inset)
        {
            if (parent == null)
            {
                return null;
            }

            var imageObject = new GameObject(iconKey + "DetailIcon", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            var rect = imageObject.GetComponent<RectTransform>();
            Stretch(rect);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            var image = imageObject.GetComponent<Image>();
            if (icons.TryGetValue(iconKey, out var sprite))
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }
            else
            {
                image.color = AccentColor;
            }

            image.raycastTarget = false;
            return image;
        }

        private static int GetInscriptionUnlockLevel(int slotIndex)
        {
            switch (slotIndex)
            {
                case 1: return 5;
                case 2: return 15;
                case 3: return 25;
                case 4: return 35;
                case 5: return 45;
                case 6: return 55;
                case 7: return 65;
                case 8: return 75;
                default: return 85;
            }
        }

        private static string FindInscriptionId(CharacterInstance character, int slotIndex)
        {
            if (character == null)
            {
                return string.Empty;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot != null && slot.SlotIndex == slotIndex)
                {
                    return slot.InscriptionBookId ?? string.Empty;
                }
            }

            return string.Empty;
        }

        private static InscriptionSlotState FindInscriptionSlot(CharacterInstance character, int slotIndex)
        {
            if (character == null)
            {
                return null;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot != null && slot.SlotIndex == slotIndex)
                {
                    return slot;
                }
            }

            return null;
        }

        private void SelectCharacterSkillDetail(string skillId, int SkillIndex)
        {
            if (selectedCharacterDetailInfoKind == "CharacterSkill" && selectedCharacterDetailSkillIndex == SkillIndex)
            {
                ClearSelectedCharacterDetailInfo();
                RefreshAll();
                return;
            }

            selectedCharacterDetailInfoKind = "CharacterSkill";
            selectedCharacterDetailInfoId = skillId ?? string.Empty;
            selectedCharacterDetailSkillIndex = SkillIndex;
            RefreshAll();
        }

        private void SelectCharacterSkillDetail(CharacterInstance character, int slotIndex, bool unlocked)
        {
            if (selectedCharacterDetailInfoKind == "Inscription" && selectedCharacterDetailSkillIndex == slotIndex)
            {
                ClearSelectedCharacterDetailInfo();
                RefreshAll();
                return;
            }

            selectedCharacterDetailInfoKind = "Inscription";
            selectedCharacterDetailSkillIndex = slotIndex;
            selectedCharacterDetailInfoId = string.Empty;
            if (character != null)
            {
                selectedCharacterDetailInfoId = FindInscriptionId(character, slotIndex);
            }

            if (!unlocked)
            {
                selectedCharacterDetailInfoId = string.Empty;
            }

            RefreshAll();
        }

        private void ClearSelectedCharacterDetailInfo()
        {
            selectedCharacterDetailInfoKind = string.Empty;
            selectedCharacterDetailInfoId = string.Empty;
            selectedCharacterDetailSkillIndex = -1;
        }

        private string ResolveSelectedCharacterDetailTitle(CharacterInstance character)
        {
            if (selectedCharacterDetailInfoKind == "CharacterSkill")
            {
                return FormatSkillTitleWithType(selectedCharacterDetailInfoId);
            }

            if (selectedCharacterDetailInfoKind == "Inscription")
            {
                if (string.IsNullOrWhiteSpace(selectedCharacterDetailInfoId))
                {
                    return "印记槽 " + selectedCharacterDetailSkillIndex;
                }

                return FormatInscriptionBookName(selectedCharacterDetailInfoId);
            }

            return FullCharacterName(character);
        }

        private string ResolveSelectedCharacterDetailDescription(CharacterInstance character)
        {
            if (selectedCharacterDetailInfoKind == "CharacterSkill")
            {
                var cap = Math.Max(0, CharacterSkillService.GetSkillLevelCap(character.Level, selectedCharacterDetailSkillIndex));
                var level = Mathf.Clamp(character.GetSkillLevel(selectedCharacterDetailInfoId), 0, cap);
                if (level <= 0)
                {
                    return "角色" + CharacterSkillService.GetSkillUnlockLevel(selectedCharacterDetailSkillIndex) + "级时解锁\n\n" + GetSkillDetailBody(selectedCharacterDetailInfoId, 0, selectedCharacterDetailSkillIndex);
                }

                return "等级：" + level + "\n\n" + GetSkillDetailBody(selectedCharacterDetailInfoId, level, selectedCharacterDetailSkillIndex);
            }

            if (selectedCharacterDetailInfoKind == "Inscription")
            {
                if (string.IsNullOrWhiteSpace(selectedCharacterDetailInfoId))
                {
                    var slot = FindInscriptionSlot(character, selectedCharacterDetailSkillIndex);
                    var unlockLevel = CharacterSkillService.GetInscriptionSlotUnlockLevel(selectedCharacterDetailSkillIndex);
                    var levelReady = character.Level >= unlockLevel;
                    if (slot != null && slot.Unlocked && levelReady)
                    {
                        return "当前槽位尚未铭刻印记。";
                    }

                    if (!levelReady)
                    {
                        return "角色" + unlockLevel + "级时解锁。";
                    }

                    return "角色达到" + unlockLevel + "级后自动解锁。";
                }

                return FormatInscriptionSlotDetail(character, selectedCharacterDetailSkillIndex);
            }

            return string.Empty;
        }

        private string FormatSkillTitleWithType(string skillId)
        {
            if (runtime.Store.SkillById.TryGetValue(skillId, out var skill))
            {
                return FormatSkillTypeTag(skill) + " " + GetSkillName(skillId);
            }

            return GetSkillName(skillId);
        }

        private static string FormatSkillTypeTag(SkillRecord skill)
        {
            if (skill == null)
            {
                return string.Empty;
            }

            return skill.SkillCategory == "Active" ? "<color=#F0B13A>[主动]</color>" : "<color=#AFA38B>[被动]</color>";
        }

        private void ShowLearnSkillPlaceholder(CharacterInstance character)
        {
            ShowSkillCultivationPanel(character, -1);
        }

        private void ShowSkillCultivationPanel(CharacterInstance character, int slotIndex)
        {
            if (modalLayer == null || character == null)
            {
                return;
            }

            if (selectedSkillCultivationCharacterId != character.InstanceId || selectedSkillCultivationSlotIndex != slotIndex)
            {
                selectedSkillCultivationBookId = string.Empty;
            }

            selectedSkillCultivationCharacterId = character.InstanceId;
            selectedSkillCultivationSlotIndex = slotIndex;
            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);
            var mask = CreatePanel(modalLayer, "InscriptionWriteMask", new Color(0f, 0f, 0f, 0.50f));
            Stretch(mask);
            AddCardButton(mask, HideDetailModal);

            var bagSlotSize = CalculateReferenceInscriptionBookBagSlotSize();
            var writeGridWidth = CalculateInscriptionBookWriteGridWidth(bagSlotSize);
            var panelWidth = writeGridWidth + 48f;
            var panel = CreatePanel(modalLayer, "InscriptionWritePanel", PanelColor);
            panel.anchorMin = new Vector2(0.5f, 0.15f);
            panel.anchorMax = new Vector2(0.5f, 0.85f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.offsetMin = new Vector2(panelWidth * -0.5f, 0f);
            panel.offsetMax = new Vector2(panelWidth * 0.5f, 0f);

            var titleArea = CreatePanel(panel, "InscriptionWriteTitleArea", EmptyCardColor);
            titleArea.anchorMin = new Vector2(0f, 1f);
            titleArea.anchorMax = new Vector2(1f, 1f);
            titleArea.pivot = new Vector2(0.5f, 1f);
            titleArea.offsetMin = new Vector2(14f, -72f);
            titleArea.offsetMax = new Vector2(-14f, -12f);
            BuildInscriptionWriteTitle(titleArea);

            var topArea = CreatePanel(panel, "InscriptionWriteTopArea", EmptyCardColor);
            topArea.anchorMin = new Vector2(0f, 1f);
            topArea.anchorMax = new Vector2(1f, 1f);
            topArea.pivot = new Vector2(0.5f, 1f);
            topArea.offsetMin = new Vector2(14f, -392f);
            topArea.offsetMax = new Vector2(-14f, -84f);
            BuildInscriptionWriteTopArea(topArea, character);

            var tabsArea = CreateContainer(panel, "InscriptionWriteTabsArea");
            tabsArea.anchorMin = new Vector2(0f, 0f);
            tabsArea.anchorMax = new Vector2(1f, 0f);
            tabsArea.pivot = new Vector2(0.5f, 0f);
            tabsArea.offsetMin = new Vector2(14f, 110f);
            tabsArea.offsetMax = new Vector2(-14f, 166f);
            BuildInscriptionBookTabs(tabsArea);

            var bagArea = CreatePanel(panel, "InscriptionWriteBagArea", EmptyCardColor);
            bagArea.anchorMin = new Vector2(0f, 0f);
            bagArea.anchorMax = new Vector2(1f, 1f);
            bagArea.anchorMin = new Vector2(0.5f, 0f);
            bagArea.anchorMax = new Vector2(0.5f, 1f);
            bagArea.pivot = new Vector2(0.5f, 0.5f);
            bagArea.offsetMin = new Vector2(writeGridWidth * -0.5f, 190f);
            bagArea.offsetMax = new Vector2(writeGridWidth * 0.5f, -408f);
            BuildInscriptionBookTabList(bagArea, character, bagSlotSize);

            var footerArea = CreatePanel(panel, "InscriptionWriteFooterArea", EmptyCardColor);
            footerArea.anchorMin = new Vector2(0f, 0f);
            footerArea.anchorMax = new Vector2(1f, 0f);
            footerArea.pivot = new Vector2(0.5f, 0f);
            footerArea.offsetMin = new Vector2(14f, 12f);
            footerArea.offsetMax = new Vector2(-14f, 104f);
            BuildInscriptionWriteFooter(footerArea, character);

            if (pendingInscriptionAnimationResult != null && pendingInscriptionAnimationResult.Success)
            {
                StartCoroutine(PlayInscriptionWriteResultAnimation(panel, pendingInscriptionAnimationResult));
                pendingInscriptionAnimationResult = null;
            }
        }

        private void BuildAutoGrowthSection(RectTransform parent, CharacterInstance character)
        {
            var panel = CreatePanel(parent, "AutoGrowthSection", EmptyCardColor);
            SetLayout(panel, -1f, 96f, 1f, 0f);
            var text = AddText(panel, "技能等级与印记槽随角色等级自动提升", 26, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
        }

        private void BuildSkillGrowthButton(RectTransform parent, CharacterInstance character, int skillIndex)
        {
            var skillId = character.SkillIds != null && skillIndex < character.SkillIds.Length ? character.SkillIds[skillIndex] : string.Empty;
            var level = string.IsNullOrWhiteSpace(skillId) ? 0 : character.GetSkillLevel(skillId);
            var cap = CharacterSkillService.GetSkillLevelCap(character.Level, skillIndex);
            var label = "技" + (skillIndex + 1) + " Lv." + level + "/" + cap + "\n自动";
            var button = CreateCompactTextButton(parent, label, -1f, 58f, EmptyCardColor, delegate { });
            ApplyDetailActionButtonFrame(button.GetComponent<RectTransform>());
        }

        private void BuildInscriptionSlotGrowthButton(RectTransform parent, CharacterInstance character, int slotIndex)
        {
            var slot = FindInscriptionSlot(character, slotIndex);
            var levelReady = character.Level >= CharacterSkillService.GetInscriptionSlotUnlockLevel(slotIndex);
            var unlocked = slot != null && slot.Unlocked;
            var label = "槽" + slotIndex;
            if (unlocked)
            {
                label += "\n已激活";
            }
            else if (!levelReady)
            {
                label += "\n" + CharacterSkillService.GetInscriptionSlotUnlockLevel(slotIndex) + "级";
            }
            else
            {
                label += "\n自动";
            }

            var button = CreateCompactTextButton(parent, label, -1f, 58f, EmptyCardColor, delegate { });
            ApplyDetailActionButtonFrame(button.GetComponent<RectTransform>());
        }

        private void BuildSkillRerollSection(RectTransform parent)
        {
            var panel = CreatePanel(parent, "SkillRerollSection", EmptyCardColor);
            SetLayout(panel, -1f, 112f, 1f, 0f);
            var layout = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 12, 12);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var text = AddText(panel, "洗炼\n重新生成该角色技能", 26, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetLayout(text.rectTransform, -1f, 84f, 1f, 0f);
            var button = CreateCompactTextButton(panel, "洗炼", 112f, 72f, CardColor, delegate
            {
                AddLog("洗炼逻辑后续接入");
            });
            ApplyDetailActionButtonFrame(button.GetComponent<RectTransform>());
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

            var header = AddText(panel, "选择印记书", 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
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

            var books = runtime.State.InscriptionBookBag ?? new List<InscriptionBookStack>();
            if (books.Count == 0)
            {
                var empty = AddText(list, "当前没有可用印记书", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
                SetLayout(empty.rectTransform, -1f, 80f, 1f, 0f);
                return;
            }

            foreach (var book in books)
            {
                BuildInscriptionBookWriteRow(list, book, character);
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
                : FormatInscriptionBookName(selectedSkillCultivationBookId);
            var selectedText = AddText(preview, selectedName, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            selectedText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(selectedText.rectTransform, -1f, 46f, 1f, 0f);

            var landingText = AddText(preview, FormatInscriptionLandingSlots(character, selectedSkillCultivationBookId), 22, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleRight);
            landingText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(landingText.rectTransform, -1f, 46f, 1f, 0f);
        }

        private void BuildInscriptionBookWriteRow(RectTransform parent, InscriptionBookStack book, CharacterInstance character)
        {
            var selected = book != null && book.InscriptionBookId == selectedSkillCultivationBookId;
            var canLand = GetInscriptionLandingSlotIndexes(character, book == null ? string.Empty : book.InscriptionBookId).Count > 0;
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
                selectedSkillCultivationBookId = book == null ? string.Empty : book.InscriptionBookId;
                RefreshSkillCultivationPanel();
            });

            var qualityId = ResolveInscriptionBookQualityId(book);
            var icon = CreatePanel(row, "InscriptionBookIcon", book == null ? CardColor : QualityColor(qualityId));
            SetLayout(icon, 54f, 54f, 0f, 0f);
            AddText(icon, "书", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            var countText = book != null && book.Count > 1 ? " x" + book.Count : string.Empty;
            var suffix = selected ? "  已选" : canLand ? string.Empty : "  无可落槽";
            var text = AddText(row, FormatInscriptionBookName(book) + countText + "  " + FormatInscriptionBookEffect(book) + suffix, 24, FontStyle.Bold, canLand ? TextColor : MutedTextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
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

            var write = CreateCompactTextButton(actions, "铭刻选中印记", -1f, 58f, string.IsNullOrWhiteSpace(selectedSkillCultivationBookId) ? EmptyCardColor : AccentColor, delegate
            {
                if (string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
                {
                    AddLog("请先选择印记书");
                    return;
                }

                var result = runtime.UseInscriptionBook(selectedSkillCultivationBookId, selectedSkillCultivationCharacterId);
                AddLog(result.Success ? "印记已铭刻" : result.Reason);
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

            var title = AddText(titlePlate, "铭刻印记", 38, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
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
            host.anchoredPosition = new Vector2(242f, -16f);
            host.sizeDelta = new Vector2(292f, 292f);
            ApplyInscriptionPreviewGridLayout(host);

            var nextLockedSlotIndex = FindNextLockedInscriptionSlotIndex(character);
            for (var slotIndex = 1; slotIndex <= 9; slotIndex++)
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
            BuildInscriptionBookTabButton(tabs, "Defense", "防御");
            BuildInscriptionBookTabButton(tabs, "Attack", "攻击");
            BuildInscriptionBookTabButton(tabs, "Support", "辅助");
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
            var books = runtime.State.InscriptionBookBag ?? new List<InscriptionBookStack>();
            foreach (var stack in books)
            {
                if (stack == null || !runtime.Store.InscriptionBookById.TryGetValue(stack.InscriptionBookId, out var record) || record.InscriptionType != selectedInscriptionBookTab)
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

        private void BuildInscriptionBookGridItem(RectTransform parent, InscriptionBookStack stack, CharacterInstance character)
        {
            var selected = stack != null && stack.InscriptionBookId == selectedSkillCultivationBookId;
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
            AddDetailGridCellIcon(item, ResolveInscriptionIconKey(stack.InscriptionBookId), 12f);
            if (stack.Count > 1)
            {
                var count = AddCompactText(item, "x" + stack.Count, 18, FontStyle.Bold, TextColor, TextAnchor.LowerRight);
                Stretch(count.rectTransform);
                count.rectTransform.offsetMin = new Vector2(4f, 4f);
                count.rectTransform.offsetMax = new Vector2(-6f, -4f);
                AddTextOutline(count);
            }
        }

        private void BuildInscriptionWriteFooter(RectTransform parent, CharacterInstance character)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var hint = AddText(parent, "将会<color=#F0B13A>随机</color>铭刻进对应种类的印记槽内", 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(hint.rectTransform, -1f, 28f, 1f, 0f);

            var row = CreateContainer(parent, "InscriptionWriteActionRow");
            SetLayout(row, -1f, 46f, 1f, 0f);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 8f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;

            var write = CreateCompactTextButton(row, "铭刻", -1f, 44f, string.IsNullOrWhiteSpace(selectedSkillCultivationBookId) ? EmptyCardColor : AccentColor, delegate
            {
                if (string.IsNullOrWhiteSpace(selectedSkillCultivationBookId))
                {
                    AddLog("请先放入印记书");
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

        private void ShowInscriptionBookPickDetail(CharacterInstance character, InscriptionBookStack stack)
        {
            if (modalLayer == null || character == null || stack == null)
            {
                return;
            }

            var canLand = GetInscriptionLandingSlotIndexes(character, stack.InscriptionBookId).Count > 0;
            modalLayer.gameObject.SetActive(true);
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

            var title = AddText(panel, FormatInscriptionBookName(stack), 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 42f, 1f, 0f);

            var body = AddText(panel, "数量：" + Math.Max(1, stack.Count) + "\n" + FormatInscriptionBookEffect(stack) + "\n" + FormatInscriptionLandingSlots(character, stack.InscriptionBookId), 24, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            SetLayout(body.rectTransform, -1f, -1f, 1f, 1f);

            if (!canLand)
            {
                var unavailable = AddText(panel, "该角色目前没有这种印记槽可用", 24, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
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
                    selectedSkillCultivationBookId = stack.InscriptionBookId;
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
                AddLog("该角色目前没有这种印记槽可用");
                return;
            }

            var bookId = selectedSkillCultivationBookId;
            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);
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

            var title = AddText(panel, "确认铭刻", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            SetLayout(title.rectTransform, -1f, 40f, 1f, 0f);
            var body = AddText(panel, "本次操作将左侧刻印书随机替换角色已有的刻印槽且不可逆，确认么？", 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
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
                var result = runtime.UseInscriptionBook(bookId, character.InstanceId);
                if (!result.Success)
                {
                    AddLog(result.Reason);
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
            SetLayout(source, 76f, 76f, 0f, 0f);
            ApplyDetailGridCellStyle(source);
            AddDetailGridCellIcon(source, ResolveInscriptionIconKey(bookId), 10f);

            var arrow = AddText(row, ">", 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            SetLayout(arrow.rectTransform, 34f, 76f, 0f, 0f);

            foreach (var slotIndexText in GetInscriptionLandingSlotIndexes(character, bookId))
            {
                if (!int.TryParse(slotIndexText, out var slotIndex))
                {
                    continue;
                }

                var slotState = FindInscriptionSlot(character, slotIndex);
                var slot = CreatePanel(row, "ConfirmTargetSlot" + slotIndex, CardColor);
                SetLayout(slot, 58f, 58f, 0f, 0f);
                ApplyDetailGridCellStyle(slot);
                if (slotState != null && !string.IsNullOrWhiteSpace(slotState.InscriptionBookId))
                {
                    AddDetailGridCellIcon(slot, ResolveInscriptionIconKey(slotState.InscriptionBookId), 8f);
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
                AddDetailGridCellIcon(flyer, ResolveInscriptionIconKey(result.AppliedInscriptionBookId), 8f);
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
            var text = AddText(toast, "铭刻成功", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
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

        private void RefreshSkillCultivationPanel()
        {
            var character = runtime.State.Characters.Find(item => item != null && item.InstanceId == selectedSkillCultivationCharacterId);
            if (character == null)
            {
                return;
            }

            ShowSkillCultivationPanel(character, selectedSkillCultivationSlotIndex);
        }

        private void TrainRoleCharacter(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            var result = runtime.TrainCharacter(character.InstanceId);
            if (!result.Success)
            {
                AddLog("升级失败：" + result.Reason);
                RefreshAll();
                return;
            }

            SaveGameSilently();
            AddLog("升级 Lv." + result.NewLevel + " 金" + result.GoldCost, false);
            RefreshAll();
        }

        private void ResetRoleCharacter(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            var result = runtime.ResetCharacter(character.InstanceId);
            if (!result.Success)
            {
                AddLog("重置失败：" + result.Reason);
                RefreshAll();
                return;
            }

            SaveGameSilently();
            AddLog("重置 Lv.1 返金" + result.GoldRefund, false);
            RefreshAll();
        }

        private void BuildRoleCharacterCard(RectTransform parent, CharacterInstance character, bool selected)
        {
            BuildCharacterRosterCard(parent, BuildCharacterDisplayUnit(character), delegate { SelectRoleCharacter(character); }, selected);
        }

        private int CompareRolePanelCharacters(CharacterInstance left, CharacterInstance right)
        {
            if (ReferenceEquals(left, right))
            {
                return 0;
            }

            if (left == null)
            {
                return 1;
            }

            if (right == null)
            {
                return -1;
            }

            var level = right.Level.CompareTo(left.Level);
            if (level != 0)
            {
                return level;
            }

            var quality = QualityRank(right.Quality).CompareTo(QualityRank(left.Quality));
            if (quality != 0)
            {
                return quality;
            }

            var element = GetRolePanelElementOrder(ResolveCharacterElement(left))
                .CompareTo(GetRolePanelElementOrder(ResolveCharacterElement(right)));
            if (element != 0)
            {
                return element;
            }

            var modelId = string.CompareOrdinal(left.ModelId, right.ModelId);
            if (modelId != 0)
            {
                return modelId;
            }

            return string.CompareOrdinal(left.InstanceId, right.InstanceId);
        }

        private static int GetRolePanelElementOrder(string element)
        {
            switch (NormalizeElement(element))
            {
                case "Water":
                    return 0;
                case "Fire":
                    return 1;
                case "Wind":
                    return 2;
                case "Light":
                    return 3;
                case "Dark":
                    return 4;
                default:
                    return 5;
            }
        }

        private void BuildDungeonPanel(RectTransform parent)
        {
            AddSectionHeader(parent, "副本", "tower");
            var list = CreatePanel(parent, "DungeonList", TransparentColor);
            SetLayout(list, -1f, 270f, 1f, 0f);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            foreach (var dungeon in runtime.Store.DungeonDefinitions)
            {
                if (dungeon == null || dungeon.DungeonType == "ElementHub")
                {
                    continue;
                }

                BuildDungeonEntry(list, dungeon);
            }

            if (!runtime.Store.DungeonDefinitionById.TryGetValue(selectedDungeonId, out var selected))
            {
                selectedDungeonId = "dungeon_ancient_rock_throne";
                runtime.Store.DungeonDefinitionById.TryGetValue(selectedDungeonId, out selected);
            }

            if (selected != null)
            {
                BuildDungeonPreparePanel(parent, selected);
            }
        }

        private void BuildDungeonEntry(RectTransform parent, DungeonDefinitionRecord dungeon)
        {
            var unlocked = runtime.State.AccountLevel >= dungeon.UnlockAccountLevel;
            var selected = dungeon.Id == selectedDungeonId;
            var row = CreatePanel(parent, "DungeonEntry", selected ? AccentColor : unlocked ? CardColor : EmptyCardColor);
            SetLayout(row, -1f, 58f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 6, 6);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            AddCardButton(row, delegate
            {
                selectedDungeonId = dungeon.Id;
                selectedDungeonStage = GetDefaultDungeonStage(dungeon.Id);
                RefreshAll();
            });
            AddIconImage(row, DungeonIconKey(dungeon), 42f);
            var name = runtime.Language.Get(dungeon.NameTextId);
            var subtitle = unlocked ? DungeonSubtitle(dungeon) : "军团 " + dungeon.UnlockAccountLevel + " 级解锁";
            var text = AddText(row, name + "  " + subtitle, 24, FontStyle.Bold, unlocked ? TextColor : MutedTextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 46f, 1f, 0f);
        }

        private void BuildDungeonPreparePanel(RectTransform parent, DungeonDefinitionRecord dungeon)
        {
            var panel = CreatePanel(parent, "DungeonPrepare", CardColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var maxStage = Math.Max(1, dungeon.MaxStage);
            selectedDungeonStage = Mathf.Clamp(selectedDungeonStage, 1, maxStage);
            var stageKey = dungeon.Id + ":" + selectedDungeonStage;
            runtime.Store.DungeonStageByKey.TryGetValue(stageKey, out var stage);

            AddText(panel, runtime.Language.Get(dungeon.NameTextId) + " 第" + selectedDungeonStage + "层", 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            BuildDungeonStageSelector(panel, dungeon);
            BuildDungeonTeamSummary(panel, dungeon);

            var detail = stage == null ? "层数数据缺失" : DungeonStageDetail(dungeon, stage);
            AddText(panel, detail, 21, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);

            var actions = CreateContainer(panel, "DungeonActions");
            SetLayout(actions, -1f, 62f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;

            if (dungeon.RewardMode == "Repeat")
            {
                if (dungeonBattlePlaying && lastDungeonRunResult != null && lastDungeonRunResult.DungeonId == dungeon.Id)
                {
                    CreateCompactTextButton(actions, dungeonStopRequested ? "停止中" : "停止", -1f, 56f, EmptyCardColor, RequestStopDungeonRun);
                }
                else
                {
                    CreateCompactTextButton(actions, "单次", -1f, 56f, AccentColor, delegate { StartDungeonRun(dungeon.Id, selectedDungeonStage, 1); });
                    CreateCompactTextButton(actions, "10次", -1f, 56f, CardColor, delegate { StartDungeonRun(dungeon.Id, selectedDungeonStage, 10); });
                    CreateCompactTextButton(actions, "30次", -1f, 56f, CardColor, delegate { StartDungeonRun(dungeon.Id, selectedDungeonStage, 30); });
                }
            }
            else
            {
                if (dungeonBattlePlaying && lastDungeonRunResult != null && lastDungeonRunResult.DungeonId == dungeon.Id)
                {
                    CreateCompactTextButton(actions, dungeonStopRequested ? "停止中" : "停止", -1f, 56f, EmptyCardColor, RequestStopDungeonRun);
                }
                else
                {
                    CreateCompactTextButton(actions, "挑战", -1f, 56f, AccentColor, delegate { StartDungeonRun(dungeon.Id, selectedDungeonStage, 1); });
                }
            }

            if (lastDungeonRunResult != null && lastDungeonRunResult.DungeonId == dungeon.Id)
            {
                BuildDungeonLootPanel(panel, lastDungeonRunResult);
            }
        }

        private void BuildDungeonStageSelector(RectTransform parent, DungeonDefinitionRecord dungeon)
        {
            var row = CreateContainer(parent, "DungeonStageSelector");
            SetLayout(row, -1f, 48f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            CreateCompactTextButton(row, "<", 58f, 44f, CardColor, delegate
            {
                selectedDungeonStage = Math.Max(1, selectedDungeonStage - 1);
                RefreshAll();
            });
            var unlockedMax = GetDefaultDungeonStage(dungeon.Id);
            var label = AddText(row, "已开放 " + unlockedMax + "/" + dungeon.MaxStage, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(label.rectTransform, -1f, 44f, 1f, 0f);
            CreateCompactTextButton(row, ">", 58f, 44f, CardColor, delegate
            {
                selectedDungeonStage = Math.Min(Math.Max(1, dungeon.MaxStage), selectedDungeonStage + 1);
                RefreshAll();
            });
        }

        private void BuildDungeonTeamSummary(RectTransform parent, DungeonDefinitionRecord dungeon)
        {
            var team = runtime.GetTeamPreset(dungeon.TeamPresetId);
            var row = CreatePanel(parent, "DungeonTeam", EmptyCardColor);
            SetLayout(row, -1f, 82f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            AddText(row, "队伍", 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            foreach (var member in team)
            {
                var cell = CreatePanel(row, "DungeonTeamMember", CardColor);
                SetLayout(cell, 58f, 58f, 0f, 0f);
                AddIconImage(cell, RoleIconKey(member.Element, member.Profession), 38f);
            }
            if (team.Count == 0)
            {
                var empty = AddText(row, "未配置，请到队伍页签保存该玩法队伍", 20, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
                SetLayout(empty.rectTransform, -1f, 58f, 1f, 0f);
            }
        }

        private void BuildDungeonLootPanel(RectTransform parent, DungeonRunResult result)
        {
            var panel = CreatePanel(parent, "DungeonLoot", PanelColor);
            SetLayout(panel, -1f, 264f, 1f, 0f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            BuildDungeonLootHeader(panel, result);
            BuildDungeonLootRewardGrid(panel, result);

            if (dungeonBattlePlaying)
            {
                AddText(panel, dungeonStopRequested ? "停止请求已提交，本轮结束后停止" : "连续挑战进行中", 20, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            }

            if (dungeonResultCountdownActive)
            {
                AddText(panel, "未操作将在 " + Mathf.CeilToInt(Mathf.Max(0f, dungeonResultCountdownRemaining)) + " 秒后回到主线", 20, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleLeft);
            }

            var actions = CreateContainer(panel, "DungeonLootActions");
            SetLayout(actions, -1f, 50f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = true;
            if (dungeonBattlePlaying)
            {
                CreateCompactTextButton(actions, dungeonStopRequested ? "停止中" : "停止", -1f, 48f, EmptyCardColor, RequestStopDungeonRun);
            }

            CreateCompactTextButton(actions, "战斗记录", -1f, 48f, CardColor, delegate { ShowDungeonBattleRecord(result); });
        }

        private void BuildDungeonLootHeader(RectTransform parent, DungeonRunResult result)
        {
            var header = CreatePanel(parent, "DungeonLootHeader", EmptyCardColor);
            SetLayout(header, -1f, 70f, 1f, 0f);

            var completed = Mathf.Clamp(result.CompletedRuns, 0, Math.Max(1, result.Records.Count));
            var total = Math.Max(1, result.Records.Count);
            var title = AddText(header, "战利品  " + completed + "/" + total, 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            title.rectTransform.anchorMax = new Vector2(0.58f, 1f);
            title.rectTransform.offsetMin = new Vector2(12f, 0f);
            title.rectTransform.offsetMax = Vector2.zero;

            var statusLine = result.StopReason + "  " + result.WinRuns + "胜/" + result.FailedRuns + "负  体力-" + result.StaminaSpent;
            var statusText = AddText(header, statusLine, 20, FontStyle.Bold, TextColor, TextAnchor.MiddleRight);
            statusText.rectTransform.anchorMin = new Vector2(0.42f, 0.50f);
            statusText.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusText.rectTransform.offsetMin = Vector2.zero;
            statusText.rectTransform.offsetMax = new Vector2(-12f, 0f);

            var bar = CreatePanel(header, "DungeonLootProgressBar", BackgroundColor);
            bar.anchorMin = new Vector2(0f, 0.13f);
            bar.anchorMax = new Vector2(1f, 0.42f);
            bar.offsetMin = new Vector2(12f, 0f);
            bar.offsetMax = new Vector2(-12f, 0f);
            var fill = CreatePanel(bar, "Fill", AccentColor);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(completed / (float)total), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
        }

        private void BuildDungeonLootRewardGrid(RectTransform parent, DungeonRunResult result)
        {
            var grid = CreatePanel(parent, "DungeonLootRewardGrid", new Color(0.10f, 0.075f, 0.045f, 1f));
            SetLayout(grid, -1f, 94f, 1f, 0f);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = new Vector2(8f, 8f);
            layout.cellSize = new Vector2(134f, 36f);

            var rewards = BuildDungeonRewardItems(result.TotalRewards);
            if (rewards.Count == 0)
            {
                BuildDungeonRewardCell(grid, "暂无奖励", "bag", CardColor, "");
                return;
            }

            var count = Math.Min(10, rewards.Count);
            for (var i = 0; i < count; i++)
            {
                var reward = rewards[i];
                BuildDungeonRewardCell(grid, reward.Label, reward.IconKey, reward.Color, reward.CountText);
            }
        }

        private List<DungeonRewardItemView> BuildDungeonRewardItems(RewardResult rewards)
        {
            var items = new List<DungeonRewardItemView>();
            if (rewards == null)
            {
                return items;
            }

            if (rewards.Diamond > 0)
            {
                items.Add(new DungeonRewardItemView("钻石", "diamond", new Color(0.36f, 0.88f, 1f, 1f), rewards.Diamond.ToString()));
            }

            if (rewards.Gold > 0)
            {
                items.Add(new DungeonRewardItemView("金币", "gold", AccentColor, rewards.Gold.ToString()));
            }

            var bookCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var book in rewards.InscriptionBooks)
            {
                if (book == null || string.IsNullOrWhiteSpace(book.InscriptionBookId))
                {
                    continue;
                }

                bookCounts.TryGetValue(book.InscriptionBookId, out var count);
                bookCounts[book.InscriptionBookId] = count + Math.Max(1, book.Count);
            }

            foreach (var pair in bookCounts)
            {
                items.Add(new DungeonRewardItemView(
                    FormatInscriptionBookName(pair.Key),
                    "book",
                    QualityColor(ResolveInscriptionBookQualityId(pair.Key)),
                    pair.Value.ToString()));
            }

            return items;
        }

        private void BuildDungeonRewardCell(RectTransform parent, string label, string iconKey, Color color, string countText)
        {
            var cell = CreatePanel(parent, "DungeonRewardCell", CardColor);
            var layout = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 4, 4);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = true;

            var icon = CreatePanel(cell, "Icon", color);
            SetLayout(icon, 28f, 28f, 0f, 0f);
            var image = icon.GetComponent<Image>();
            if (icons.TryGetValue(iconKey, out var sprite))
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }

            var text = AddText(cell, string.IsNullOrWhiteSpace(countText) ? label : label + " x" + countText, 16, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(text.rectTransform, 92f, 28f, 0f, 0f);
        }

        private int GetDefaultDungeonStage(string dungeonId)
        {
            var next = Math.Max(1, DungeonRunService.GetHighestClearedStage(runtime.State, dungeonId) + 1);
            return runtime.Store.DungeonDefinitionById.TryGetValue(dungeonId, out var dungeon) && dungeon.MaxStage > 0
                ? Math.Min(next, dungeon.MaxStage)
                : next;
        }

        private string DungeonSubtitle(DungeonDefinitionRecord dungeon)
        {
            if (dungeon.DungeonType == "ElementTower")
            {
                return "逐层挑战";
            }

            return dungeon.RewardMode == "Repeat" ? "单次 / 10次 / 30次" : "副本入口";
        }

        private string DungeonIconKey(DungeonDefinitionRecord dungeon)
        {
            if (dungeon.Id.Contains("crimson"))
            {
                return "role_fire_attack";
            }

            if (dungeon.Id.Contains("soul"))
            {
                return "fusion";
            }

            if (dungeon.Id.Contains("water"))
            {
                return "role_water_defense";
            }

            if (dungeon.Id.Contains("wind"))
            {
                return "role_wind_support";
            }

            return "tower";
        }

        private string DungeonStageDetail(DungeonDefinitionRecord dungeon, DungeonStageRecord stage)
        {
            if (dungeon.RewardMode == "Repeat")
            {
                return "首领等级 " + stage.DisplayLevel + "，体力 " + stage.StaminaCost + "，胜利掉落 1 本印记";
            }

            var diamond = stage.StageIndex % 5 == 0 ? 200 : 50;
            return "首领等级 " + stage.DisplayLevel + "，不消耗体力，首次通关 " + diamond + " 钻石 + " + ((stage.StageIndex + 9) * 20) + " 金币";
        }

        private void StartDungeonRun(string dungeonId, int stageIndex, int count)
        {
            if (dungeonBattlePlaying || battlePlaying)
            {
                AddLog("当前战斗进行中，请稍后再试");
                return;
            }

            var result = runtime.CreateDungeonRunPlan(dungeonId, stageIndex, count);
            lastDungeonRunResult = result;
            dungeonStopRequested = false;
            if (!result.Success)
            {
                AddLog("副本失败：" + result.StopReason);
                RefreshAll();
                return;
            }

            AddLog("副本开始：" + result.Records.Count + "轮", false);
            RefreshAll();
            if (dungeonBattleCoroutine != null)
            {
                StopCoroutine(dungeonBattleCoroutine);
            }

            dungeonBattleCoroutine = StartCoroutine(PlayDungeonRunResult(result));
        }

        private void RequestStopDungeonRun()
        {
            if (!dungeonBattlePlaying)
            {
                return;
            }

            dungeonStopRequested = true;
            AddLog("已请求停止副本，当前轮结束后停止", false);
            RefreshAll();
        }

        private string FormatDungeonRewards(RewardResult rewards)
        {
            if (rewards == null)
            {
                return "暂无奖励";
            }

            var parts = new List<string>();
            if (rewards.Diamond > 0)
            {
                parts.Add("钻石 x" + rewards.Diamond);
            }

            if (rewards.Gold > 0)
            {
                parts.Add("金币 x" + rewards.Gold);
            }

            var bookCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var book in rewards.InscriptionBooks)
            {
                if (book == null || string.IsNullOrWhiteSpace(book.InscriptionBookId))
                {
                    continue;
                }

                bookCounts.TryGetValue(book.InscriptionBookId, out var count);
                bookCounts[book.InscriptionBookId] = count + Math.Max(1, book.Count);
            }

            foreach (var item in bookCounts)
            {
                parts.Add(FormatInscriptionBookName(item.Key) + " x" + item.Value);
            }

            return parts.Count == 0 ? "暂无奖励" : string.Join("  ", parts);
        }

        private void ShowDungeonBattleRecord(DungeonRunResult result)
        {
            ShowSimpleModal("战斗记录", BuildDungeonBattleRecordText(result));
        }

        private string BuildDungeonBattleRecordText(DungeonRunResult result)
        {
            if (result == null || result.Records.Count == 0)
            {
                return "暂无记录";
            }

            var builder = new StringBuilder();
            foreach (var record in result.Records)
            {
                builder.Append(record.RunIndex);
                builder.Append("/");
                builder.Append(record.TotalRuns);
                builder.Append("  ");
                builder.Append(record.Win ? "胜利" : "失败");
                builder.Append("  小关 ");
                builder.Append(record.LastSubStage);
                builder.Append("/5  ");
                builder.Append(FormatDungeonRewards(record.Rewards));
                builder.AppendLine();
            }

            return builder.ToString();
        }

        private IEnumerator PlayDungeonRunResult(DungeonRunResult result)
        {
            if (result == null || result.Records == null || result.Records.Count == 0)
            {
                yield break;
            }

            var resumeTower = autoMonsterRunning;
            autoMonsterRunning = false;
            dungeonBattlePlaying = true;
            activePanel = MainPanel.Tower;
            RefreshAll();

            foreach (var record in result.Records)
            {
                if (dungeonStopRequested && result.CompletedRuns > 0)
                {
                    result.StopReason = "玩家停止";
                    break;
                }

                if (record == null || record.Battles == null)
                {
                    continue;
                }

                if (!runtime.BeginDungeonRun(result, out var beginReason))
                {
                    result.StopReason = beginReason;
                    AddLog("副本停止：" + beginReason);
                    break;
                }

                RefreshStatus();
                RefreshAll();

                for (var i = 0; i < record.Battles.Count; i++)
                {
                    var battle = record.Battles[i];
                    var setup = record.Setups != null && i < record.Setups.Count ? record.Setups[i] : null;
                    if (battle == null || setup == null)
                    {
                        continue;
                    }

                    var run = new TowerRunResult
                    {
                        Setup = setup,
                        Battle = battle,
                        Rewards = i == record.Battles.Count - 1 ? record.Rewards : null,
                    };

                    yield return PlayResolvedBattle(run, setup.EncounterType == TowerStageRoute.EncounterBoss, run.Rewards);
                    if (battle.Status != BattleResultStatus.PlayerWin)
                    {
                        break;
                    }
                }

                runtime.SettleDungeonRunRecord(result, record);
                if (record.Win && HasHudRewards(record.Rewards))
                {
                    yield return ShowBattleHudNotice("获得奖励", record.Rewards, 1.25f);
                }

                AddLog("副本进度：" + result.CompletedRuns + "/" + result.Records.Count + "，" + result.WinRuns + "胜 " + result.FailedRuns + "负", false);
                SaveGameSilently();
                RefreshStatus();
                RefreshAll();

                if (dungeonStopRequested)
                {
                    result.StopReason = "玩家停止";
                    break;
                }
            }

            activeBattle = null;
            battlePlaying = false;
            bossBattleActive = false;
            dungeonBattlePlaying = false;
            dungeonStopRequested = false;
            dungeonBattleCoroutine = null;
            StartDungeonResultCountdown();
            SaveGameSilently();
            RefreshAll();

            if (resumeTower)
            {
                StartAutomaticTowerRun();
            }
        }

        private IEnumerator PlayResolvedBattle(TowerRunResult run, bool boss, RewardResult rewards)
        {
            if (run == null || run.Battle == null)
            {
                yield break;
            }

            activeBattle = run;
            ClearPersistentCorpseLootDrops();
            CaptureBattleHpSnapshot(run.Battle);
            ResetBattleRuntimeStats(run.Battle);
            bossBattleActive = boss;
            battlePlaying = true;
            battlePreparing = true;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            battleTimerRemaining = BattleTimeLimitSeconds;
            displayRound = BattlePrepareSeconds;
            RefreshAutoTowerUi();
            EnsureActiveBattleViews(run.Battle);

            var entryNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_ENTER"), null, 1.25f));
            yield return AnimateEnemyBattleEntry();
            yield return entryNotice;
            yield return ShowPreBattleFaceOffChatter();

            battlePreparing = false;
            displayRound = 1;
            if (battleRoundText != null)
            {
                battleRoundText.text = GetBattleRoundLabel();
            }

            yield return AnimateBattle(run.Battle);

            var playerWon = run.Battle.Status == BattleResultStatus.PlayerWin;
            lastBattlePlayerWon = playerWon;
            lastBattleWasBoss = boss;
            RefreshStatus();
            if (!playerWon)
            {
                var defeatNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_LOSE"), null, 1.8f));
                yield return AnimateBattleDefeatFade();
                yield return defeatNotice;
            }
            else
            {
                yield return ShowBattleHudNotice(Tr("TXT_UI_BATTLE_WIN"), rewards, 1.8f);
            }

            ClearPersistentCorpseLootDrops();
            activeBattle = null;
            battleCurrentHpByUnitId.Clear();
            battleActionGaugeByUnitId.Clear();
            battleStatsByUnitId.Clear();
            StopBattleActionGaugeAnimations();
            bossBattleActive = false;
            battlePlaying = false;
            battlePreparing = false;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            battleTimerRemaining = 0f;
            displayRound = 0;
            RefreshAutoTowerUi();
            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(TowerTravelSeconds));
        }

        private void StartDungeonResultCountdown()
        {
            dungeonResultCountdownActive = true;
            dungeonResultCountdownRemaining = 180f;
        }

        private void CancelDungeonResultCountdown()
        {
            if (!dungeonResultCountdownActive)
            {
                return;
            }

            dungeonResultCountdownActive = false;
            dungeonResultCountdownRemaining = 0f;
        }

        private void Update()
        {
            if (!dungeonResultCountdownActive || dungeonBattlePlaying)
            {
                return;
            }

            dungeonResultCountdownRemaining -= Time.deltaTime;
            if (dungeonResultCountdownRemaining > 0f)
            {
                return;
            }

            dungeonResultCountdownActive = false;
            dungeonResultCountdownRemaining = 0f;
            activePanel = MainPanel.Tower;
            lastDungeonRunResult = null;
            StartAutomaticTowerRun();
            RefreshAll();
        }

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

        private void BuildBagPanel(RectTransform parent)
        {
            AddSectionHeader(parent, "背包", "bag");
            BuildInscriptionBookBagPanel(parent);
        }

        private void BuildRecruitPanel(RectTransform parent)
        {
            AddSectionHeader(parent, "招募", "role_fire_attack");
            var wishName = GetRecruitWishCharacterName();
            BuildRecruitHeroPanel(parent, wishName);
            BuildRecruitActionsPanel(parent);
            BuildRecruitResultPanel(parent);
        }

        private void BuildRecruitHeroPanel(RectTransform parent, string wishName)
        {
            var panel = CreatePanel(parent, "RecruitHeroPanel", new Color(0.40f, 0.27f, 0.12f, 1f));
            SetLayout(panel, -1f, RecruitPoolHeroHeight, 1f, 0f);
            var layout = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 12, 12);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            var left = CreatePanel(panel, "RecruitHeroCopy", new Color(0.12f, 0.08f, 0.045f, 0.82f));
            SetLayout(left, -1f, -1f, 1f, 1f);
            var leftLayout = left.gameObject.AddComponent<VerticalLayoutGroup>();
            leftLayout.padding = new RectOffset(16, 16, 12, 10);
            leftLayout.spacing = 6f;
            leftLayout.childControlWidth = true;
            leftLayout.childControlHeight = false;

            var titleRow = CreateContainer(left, "RecruitHeroTitleRow");
            SetLayout(titleRow, -1f, 48f, 1f, 0f);
            var titleRowLayout = titleRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            titleRowLayout.spacing = 8f;
            titleRowLayout.childControlHeight = true;
            titleRowLayout.childControlWidth = true;
            titleRowLayout.childForceExpandWidth = false;
            var title = AddText(titleRow, "常规召唤池", 38, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 46f, 1f, 0f);
            CreateCompactTextButton(titleRow, "!", 46f, 46f, CardColor, ShowRecruitHelpModal);
            var subtitle = AddText(left, "十连必出 1 张蓝卡", 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(subtitle.rectTransform, -1f, 36f, 1f, 0f);
            BuildRecruitWishProgress(left, wishName);

            var right = CreatePanel(panel, "RecruitHeroPreview", new Color(0.18f, 0.10f, 0.055f, 0.95f));
            SetLayout(right, 236f, -1f, 0f, 1f);
            BuildRecruitFeaturedPreview(right);
        }

        private void BuildRecruitFeaturedPreview(RectTransform parent)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            AddText(parent, "本池可获得", 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);

            var row = CreateContainer(parent, "RecruitFeaturedIcons");
            SetLayout(row, -1f, 72f, 1f, 0f);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 6f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            BuildRecruitQualityIcon(row, "R");
            BuildRecruitQualityIcon(row, "SR");
            BuildRecruitQualityIcon(row, "SSR");
            BuildRecruitQualityIcon(row, "UR");

            var hint = AddText(parent, "水 / 火 / 风常规角色\n光暗高品质角色", 21, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(hint.rectTransform, -1f, 62f, 1f, 0f);
        }

        private void BuildRecruitQualityIcon(RectTransform parent, string quality)
        {
            var icon = CreatePanel(parent, "RecruitQuality" + quality, QualityIconColor(quality));
            SetLayout(icon, 48f, 48f, 0f, 0f);
            var image = icon.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            AddText(icon, quality, quality.Length > 2 ? 16 : 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        }

        private void BuildRecruitWishProgress(RectTransform parent, string wishName)
        {
            var current = Mathf.Clamp(runtime.State.RecruitWishProgress, 0, runtime.Recruit.WishTargetDraws);
            var target = Math.Max(1, runtime.Recruit.WishTargetDraws);
            var canClaim = current >= target && !string.IsNullOrWhiteSpace(wishName);
            var row = CreatePanel(parent, "RecruitWishProgress", EmptyCardColor);
            SetLayout(row, -1f, 54f, 1f, 0f);

            var label = AddText(row, "心愿：" + (string.IsNullOrWhiteSpace(wishName) ? "未选择" : wishName), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.50f, 1f);
            label.rectTransform.offsetMin = new Vector2(10f, 0f);
            label.rectTransform.offsetMax = new Vector2(-6f, 0f);

            var bar = CreatePanel(row, "RecruitWishProgressBar", BackgroundColor);
            bar.anchorMin = new Vector2(0.50f, 0.22f);
            bar.anchorMax = new Vector2(canClaim ? 0.84f : 1f, 0.78f);
            bar.offsetMin = new Vector2(8f, 0f);
            bar.offsetMax = new Vector2(-12f, 0f);
            var fill = CreatePanel(bar, "Fill", PurpleColor);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp01(current / (float)target), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var progress = AddText(bar, current + "/" + target, 20, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(progress.rectTransform);

            if (canClaim)
            {
                var claim = CreateCompactTextButton(row, "领取心愿", 126f, 42f, AccentColor, ClaimRecruitWishReward);
                var claimRect = claim.GetComponent<RectTransform>();
                claimRect.anchorMin = new Vector2(1f, 0.5f);
                claimRect.anchorMax = new Vector2(1f, 0.5f);
                claimRect.pivot = new Vector2(1f, 0.5f);
                claimRect.anchoredPosition = new Vector2(-10f, 0f);
            }
        }

        private void BuildRecruitActionsPanel(RectTransform parent)
        {
            var actions = CreatePanel(parent, "RecruitActions", CardColor);
            SetLayout(actions, -1f, RecruitActionHeight, 1f, 0f);
            var layout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 14, 14);
            layout.spacing = 12f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            CreateIconButton(actions, "心愿单", "team", EmptyCardColor, ShowRecruitWishModal);
            CreateIconButton(actions, "单抽\n100钻", "diamond", runtime.State.Diamond >= runtime.Recruit.SingleDrawCost ? AccentColor : EmptyCardColor, delegate { RecruitDraw(false); });
            CreateIconButton(actions, "十连\n900钻", "diamond", runtime.State.Diamond >= runtime.Recruit.TenDrawCost ? AccentColor : EmptyCardColor, delegate { RecruitDraw(true); });
        }

        private void RecruitDraw(bool tenDraw)
        {
            var result = tenDraw ? runtime.RecruitTen() : runtime.RecruitSingle();
            lastRecruitResult = result;
            if (!result.Success)
            {
                AddLog("招募失败：" + result.Reason);
                return;
            }

            var best = GetBestRecruitQuality(result);
            AddLog((tenDraw ? "十连" : "单抽") + " -" + result.DiamondCost + "钻石 最高" + best, false);
            SaveGameSilently();
            RefreshAll();
        }

        private void ClaimRecruitWishReward()
        {
            var result = runtime.ClaimRecruitWishReward();
            lastRecruitResult = result;
            if (!result.Success)
            {
                AddLog("心愿领取失败：" + result.Reason);
                RefreshAll();
                return;
            }

            AddLog("已领取心愿角色", false);
            SaveGameSilently();
            RefreshAll();
        }

        private void BuildRecruitResultPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "RecruitResultPanel", PanelColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(
                (int)RecruitResultPanelPaddingHorizontal,
                (int)RecruitResultPanelPaddingHorizontal,
                10,
                10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var titleRow = CreateContainer(panel, "RecruitResultTitleRow");
            SetLayout(titleRow, -1f, 44f, 1f, 0f);
            var titleLayout = titleRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            titleLayout.spacing = 8f;
            titleLayout.childControlHeight = true;
            titleLayout.childControlWidth = true;
            titleLayout.childForceExpandWidth = false;
            AddIconImage(titleRow, "role_fire_attack", 38f);
            var title = AddText(titleRow, "本次结果", 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 40f, 1f, 0f);

            if (lastRecruitResult == null || lastRecruitResult.Rewards.Count == 0)
            {
                var empty = CreatePanel(panel, "RecruitResultEmpty", EmptyCardColor);
                SetLayout(empty, -1f, -1f, 1f, 1f);
                var emptyLayout = empty.gameObject.AddComponent<VerticalLayoutGroup>();
                emptyLayout.padding = new RectOffset(18, 18, 38, 18);
                emptyLayout.spacing = 10f;
                emptyLayout.childAlignment = TextAnchor.MiddleCenter;
                emptyLayout.childControlWidth = true;
                emptyLayout.childControlHeight = false;
                AddIconImage(empty, "diamond", 52f);
                var titleText = lastRecruitResult != null && !lastRecruitResult.Success ? "招募未完成" : "尚未进行本次招募";
                var hintText = lastRecruitResult != null && !lastRecruitResult.Success
                    ? "原因：" + lastRecruitResult.Reason
                    : "选择单抽或十连后，获得角色会显示在这里";
                AddText(empty, titleText, 28, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
                AddText(empty, hintText, 22, FontStyle.Normal, MutedTextColor, TextAnchor.MiddleCenter);
                return;
            }

            var summary = AddText(panel, BuildRecruitResultSummary(lastRecruitResult), 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(summary.rectTransform, -1f, 34f, 1f, 0f);

            var resultHost = CreatePanel(panel, "RecruitResultListHost", EmptyCardColor);
            SetLayout(resultHost, -1f, -1f, 1f, 1f);
            var hostLayout = resultHost.gameObject.AddComponent<VerticalLayoutGroup>();
            hostLayout.padding = new RectOffset(0, 0, 0, 0);
            hostLayout.spacing = 0f;
            hostLayout.childAlignment = TextAnchor.LowerCenter;
            hostLayout.childControlWidth = true;
            hostLayout.childControlHeight = true;
            hostLayout.childForceExpandWidth = true;
            hostLayout.childForceExpandHeight = false;

            var content = CreateRecruitResultGrid(resultHost, "RecruitResultList");
            foreach (var reward in lastRecruitResult.Rewards)
            {
                BuildRecruitRewardCard(content, reward);
            }
        }

        private string BuildRecruitResultSummary(RecruitResult result)
        {
            if (result == null)
            {
                return string.Empty;
            }

            var newCount = 0;
            var prestige = 0;
            var bonusDiamond = 0;
            var wish = 0;
            foreach (var reward in result.Rewards)
            {
                if (reward == null)
                {
                    continue;
                }

                if (reward.IsNewCharacter)
                {
                    newCount++;
                }

                if (reward.IsWishReward)
                {
                    wish++;
                }

                prestige += reward.FamilyPrestige;
                bonusDiamond += reward.BonusDiamond;
            }

            var text = result.DrawCount > 0
                ? result.DrawCount + " 抽  消耗 " + result.DiamondCost + " 钻石  最高 " + GetBestRecruitQuality(result)
                : "心愿奖励  最高 " + GetBestRecruitQuality(result);
            if (newCount > 0)
            {
                text += "  新角色 " + newCount;
            }

            if (prestige > 0)
            {
                text += "  家族声望 +" + prestige;
            }

            if (bonusDiamond > 0)
            {
                text += "  钻石 +" + bonusDiamond;
            }

            if (wish > 0)
            {
                text += "  心愿 +" + wish;
            }

            return text;
        }

        private void BuildRecruitRewardCard(RectTransform parent, RecruitReward reward)
        {
            if (reward == null || !runtime.Store.CharacterModelById.TryGetValue(reward.ModelId, out var model))
            {
                return;
            }

            var unit = CreateCodexDisplayUnit(model);
            if (unit == null)
            {
                return;
            }

            var cell = CreateContainer(parent, "RecruitRewardCell");
            SetLayout(cell, -1f, -1f, 1f, 1f);

            var card = CreateContainer(cell, "RecruitRewardCard");
            card.anchorMin = Vector2.zero;
            card.anchorMax = Vector2.one;
            card.pivot = new Vector2(0.5f, 0.5f);
            SetOffset(card, 0f, RecruitResultTagHeight + RecruitResultTagGap, 0f, 0f);
            BuildCharacterRosterCardVisual(card, unit, delegate { ShowCodexCharacterDetailModal(model); }, CharacterCardProfile.RecruitResult);

            var rewardText = GetRecruitRewardTag(reward);
            if (!string.IsNullOrWhiteSpace(rewardText))
            {
                BuildRecruitRewardTag(cell, rewardText, reward.IsNewCharacter ? AccentColor : TextColor);
            }
        }

        private static string GetRecruitRewardTag(RecruitReward reward)
        {
            if (reward == null)
            {
                return "";
            }

            if (reward.IsNewCharacter)
            {
                return "NEW!";
            }

            if (reward.BonusDiamond > 0)
            {
                return "钻石+" + reward.BonusDiamond;
            }

            return reward.FamilyPrestige > 0 ? "家族声望+" + reward.FamilyPrestige : "";
        }

        private void BuildRecruitRewardTag(RectTransform parent, string text, Color color)
        {
            var tag = CreatePanel(parent, "RecruitRewardTag", new Color(0.055f, 0.038f, 0.026f, 0.90f));
            tag.anchorMin = new Vector2(0.12f, 0f);
            tag.anchorMax = new Vector2(0.88f, 0f);
            tag.pivot = new Vector2(0.5f, 0f);
            tag.offsetMin = new Vector2(0f, 0f);
            tag.offsetMax = new Vector2(0f, RecruitResultTagHeight);
            ApplyBattleCardShape(tag, new Color(0.055f, 0.038f, 0.026f, 0.90f));
            var label = AddText(tag, text, 20, FontStyle.Bold, color, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = 20;
            AddTextOutline(label);
        }

        private void ShowRecruitHelpModal()
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

            var mask = CreatePanel(modalLayer, "RecruitHelpMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "RecruitHelpPanel", PanelColor);
            panel.anchorMin = new Vector2(0.10f, 0.20f);
            panel.anchorMax = new Vector2(0.90f, 0.80f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 16, 16);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var header = CreateContainer(panel, "RecruitHelpHeader");
            SetLayout(header, -1f, 58f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            var title = AddText(header, "招募说明", 34, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 54f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, HideDetailModal);

            BuildRecruitHelpRow(panel, "单抽", runtime.Recruit.SingleDrawCost + " 钻石");
            BuildRecruitHelpRow(panel, "十连", runtime.Recruit.TenDrawCost + " 钻石，至少获得 1 名 SR 或以上角色");
            BuildRecruitHelpRow(panel, "心愿", "选择水 / 火 / 风 SSR，累计 " + runtime.Recruit.WishTargetDraws + " 抽额外获得当前心愿 SSR");
            BuildRecruitHelpRow(panel, "重复角色", "转化为同家族声望，满级溢出转钻石");
            BuildRecruitHelpRow(panel, "R", "75.5%");
            BuildRecruitHelpRow(panel, "SR", "20.0%");
            BuildRecruitHelpRow(panel, "SSR", "4.0%");
            BuildRecruitHelpRow(panel, "UR", "0.5%");
        }

        private void BuildRecruitHelpRow(RectTransform parent, string label, string value)
        {
            var row = CreatePanel(parent, "RecruitHelpRow", EmptyCardColor);
            SetLayout(row, -1f, 38f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 3, 3);
            layout.spacing = 10f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            var labelText = AddText(row, label, 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(labelText.rectTransform, 150f, 32f, 0f, 0f);
            var valueText = AddText(row, value, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleRight);
            SetLayout(valueText.rectTransform, -1f, 32f, 1f, 0f);
        }

        private void ShowRecruitWishModal()
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

            var mask = CreatePanel(modalLayer, "RecruitWishMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "RecruitWishPanel", PanelColor);
            panel.anchorMin = new Vector2(0.04f, 0.08f);
            panel.anchorMax = new Vector2(0.96f, 0.92f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 12, 14);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(panel, "RecruitWishHeader");
            SetLayout(header, -1f, 64f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, "team", 50f);
            var title = AddText(header, "选择心愿 SSR", 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 60f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, HideDetailModal);

            var content = CreateCharacterRosterGrid(panel, "RecruitWishList");
            foreach (var model in runtime.Recruit.GetWishCandidates())
            {
                BuildRecruitWishCard(content, model);
            }
        }

        private void BuildRecruitWishCard(RectTransform parent, CharacterModelRecord model)
        {
            var unit = CreateCodexDisplayUnit(model);
            if (unit == null)
            {
                return;
            }

            var selected = runtime.State.RecruitWishCharacterModelId == model.Id;
            var card = BuildCharacterRosterCard(
                parent,
                unit,
                delegate
                {
                    if (runtime.SetRecruitWishCharacter(model.Id))
                    {
                        AddLog("心愿单：" + GetModelFullDisplayName(model), false);
                        SaveGameSilently();
                    }

                    HideDetailModal();
                    RefreshAll();
                },
                selected);
            if (!IsCodexModelOwned(model.Id))
            {
                BuildCodexUnownedMask(card);
            }
        }

        private string GetRecruitWishCharacterName()
        {
            var modelId = runtime.State.RecruitWishCharacterModelId;
            return !string.IsNullOrWhiteSpace(modelId) && runtime.Store.CharacterModelById.TryGetValue(modelId, out var model)
                ? GetModelFullDisplayName(model)
                : "";
        }

        private static string GetBestRecruitQuality(RecruitResult result)
        {
            var best = CharacterQuality.N;
            foreach (var reward in result.Rewards)
            {
                if (reward == null || !Enum.TryParse(reward.QualityId, out CharacterQuality quality))
                {
                    continue;
                }

                if (QualityRank(quality) > QualityRank(best))
                {
                    best = quality;
                }
            }

            return best.ToString();
        }

        private static string FormatPermilleRate(int permille)
        {
            return permille % 10 == 0
                ? (permille / 10).ToString() + "%"
                : (permille / 10f).ToString("0.0") + "%";
        }

        private static int QualityRank(CharacterQuality quality)
        {
            switch (quality)
            {
                case CharacterQuality.SP:
                    return 6;
                case CharacterQuality.LE:
                    return 5;
                case CharacterQuality.UR:
                    return 4;
                case CharacterQuality.SSR:
                    return 3;
                case CharacterQuality.SR:
                    return 2;
                case CharacterQuality.R:
                    return 1;
                default:
                    return 0;
            }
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

        private void BuildBattleModule(RectTransform parent, TowerStageRecord stage)
        {
            var module = CreatePanel(parent, "BattleModule", PanelColor);
            SetLayout(module, -1f, 0f, 1f, 1f);
            Stretch(module);
            module.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var layout = module.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 0, 0);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            BuildBattleStage(module, stage);
        }

        private string GetBattleSpeedLabel()
        {
            if (battlePlaybackSpeed >= 5f)
            {
                return "×5";
            }

            return battlePlaybackSpeed >= 2f ? "×2" : "×1";
        }

        private void LoadBattleTagPreferences()
        {
            battleStatsPanelVisible = PlayerPrefs.GetInt(BattleStatsTagPrefsKey, 0) == 1;
            var savedSpeed = PlayerPrefs.HasKey(BattleSpeedTagPrefsKey)
                ? PlayerPrefs.GetFloat(BattleSpeedTagPrefsKey, 1f)
                : (runtime.State == null ? 1f : runtime.State.BattlePlaybackSpeed);
            battlePlaybackSpeed = NormalizeBattlePlaybackSpeed(savedSpeed);
            if (runtime.State != null)
            {
                runtime.State.BattlePlaybackSpeed = battlePlaybackSpeed;
            }
        }

        private static void SaveBattleStatsTagPreference(bool visible)
        {
            PlayerPrefs.SetInt(BattleStatsTagPrefsKey, visible ? 1 : 0);
            PlayerPrefs.Save();
        }

        private static void SaveBattleSpeedTagPreference(float speed)
        {
            PlayerPrefs.SetFloat(BattleSpeedTagPrefsKey, NormalizeBattlePlaybackSpeed(speed));
            PlayerPrefs.Save();
        }

        private void ToggleBattleStatsPanel()
        {
            battleStatsPanelVisible = !battleStatsPanelVisible;
            if (battleStatsPanelVisible)
            {
                HideBattleCharacterDetailPanel();
            }

            SaveBattleStatsTagPreference(battleStatsPanelVisible);
            UpdateBattleStatsTagVisual();
            if (battleStatsPanelHost != null)
            {
                if (battleStatsPanelVisible)
                {
                    if (battleStatsPanel == null)
                    {
                        BuildBattleStatsPanel(battleStatsPanelHost);
                    }
                    else
                    {
                        RenderBattleStatsPanel();
                    }
                }
                else if (battleStatsPanel != null)
                {
                    Destroy(battleStatsPanel.gameObject);
                    battleStatsPanel = null;
                }

                return;
            }

            RefreshAll();
        }

        private void BuildBattleStatsPanel(RectTransform parent)
        {
            battleStatsPanel = CreatePanel(parent, "BattleStatsPanel", new Color(0.090f, 0.064f, 0.038f, 0.98f));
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

        private bool TryBuildBattleCharacterDetailPanel(RectTransform parent)
        {
            if (parent == null || string.IsNullOrWhiteSpace(selectedBattleDetailUnitId))
            {
                return false;
            }

            var character = FindBattleUnit(selectedBattleDetailUnitId, BattleSide.Player)
                ?? FindBattleUnit(selectedBattleDetailUnitId, BattleSide.Enemy);
            if (character == null)
            {
                selectedBattleDetailUnitId = string.Empty;
                return false;
            }

            BuildBattleCharacterDetailPanel(parent, character);
            return true;
        }

        private void BuildBattleCharacterDetailPanel(RectTransform parent, CharacterInstance character)
        {
            battleCharacterDetailPanel = CreatePanel(parent, "BattleCharacterDetailPanel", PanelColor);
            var layoutElement = battleCharacterDetailPanel.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
            battleCharacterDetailPanel.anchorMin = Vector2.zero;
            battleCharacterDetailPanel.anchorMax = Vector2.one;
            battleCharacterDetailPanel.pivot = new Vector2(0.5f, 0.5f);
            battleCharacterDetailPanel.offsetMin = Vector2.zero;
            battleCharacterDetailPanel.offsetMax = Vector2.zero;
            battleCharacterDetailPanel.SetAsLastSibling();

            BuildCharacterSummaryDetailModule(
                battleCharacterDetailPanel,
                character,
                IsCurrentPlayerCharacter(character),
                HideBattleCharacterDetailPanel);
        }

        private void ShowBattleCharacterDetail(BattleDisplayUnit unit)
        {
            if (unit == null)
            {
                return;
            }

            var character = FindBattleUnit(unit.UnitId, unit.Side);
            if (character == null)
            {
                return;
            }

            if (selectedBattleDetailUnitId == unit.UnitId && battleCharacterDetailPanel != null)
            {
                HideBattleCharacterDetailPanel();
                return;
            }

            if (selectedBattleDetailUnitId != unit.UnitId)
            {
                ClearSelectedCharacterDetailInfo();
            }

            selectedBattleDetailUnitId = unit.UnitId;
            if (battleStatsPanelVisible)
            {
                battleStatsPanelVisible = false;
                SaveBattleStatsTagPreference(false);
                UpdateBattleStatsTagVisual();
            }

            if (battleStatsPanel != null)
            {
                Destroy(battleStatsPanel.gameObject);
                battleStatsPanel = null;
            }

            if (battleCharacterDetailPanel != null)
            {
                Destroy(battleCharacterDetailPanel.gameObject);
                battleCharacterDetailPanel = null;
            }

            if (battleStatsPanelHost != null)
            {
                BuildBattleCharacterDetailPanel(battleStatsPanelHost, character);
                return;
            }

            RefreshAll();
        }

        private void LearnCharacterSkills(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null)
                {
                    continue;
                }

                slot.SlotType = CharacterSkillService.GetInscriptionSlotType(character.Profession, slot.SlotIndex);
                if (character.Level < CharacterSkillService.GetInscriptionSlotUnlockLevel(slot.SlotIndex))
                {
                    slot.Unlocked = false;
                    slot.InscriptionBookId = string.Empty;
                }
            }

            SaveGameSilently();
            AddLog("已刷新印记槽状态", false);
            RefreshAll();
        }

        private void ShowRoleTriTagTip(CharacterInstance character, RectTransform source)
        {
            if (modalLayer == null || character == null || source == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);
            var mask = CreatePanel(modalLayer, "TriTagTipMask", new Color(0f, 0f, 0f, 0.06f));
            Stretch(mask);
            AddCardButton(mask, HideDetailModal);

            var tip = CreatePanel(modalLayer, "TriTagTip", new Color(0.105f, 0.075f, 0.045f, 0.97f));
            tip.anchorMin = new Vector2(0.5f, 0.5f);
            tip.anchorMax = new Vector2(0.5f, 0.5f);
            tip.pivot = new Vector2(0.5f, 1f);
            tip.sizeDelta = new Vector2(480f, 340f);
            tip.anchoredPosition = ResolveRoleTriTagTipPosition(source, tip.sizeDelta);
            var layout = tip.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 22, 22);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var level = AddText(tip, "等级：" + character.Level, 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(level.rectTransform, -1f, 48f, 1f, 0f);
            var elementId = ResolveCharacterElement(character);
            var element = AddText(tip, "元素：" + ElementDisplayName(elementId), 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(element.rectTransform, -1f, 48f, 1f, 0f);
            var elementDesc = AddText(tip, ElementAdvantageDescription(elementId), 22, FontStyle.Normal, MutedTextColor, TextAnchor.UpperLeft);
            SetLayout(elementDesc.rectTransform, -1f, 74f, 1f, 0f);
            var professionId = ResolveCharacterProfession(character);
            var profession = AddText(tip, "职业：" + ProfessionDisplayName(professionId), 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(profession.rectTransform, -1f, 48f, 1f, 0f);
            var professionDesc = AddText(tip, ProfessionInnateDescription(professionId), 22, FontStyle.Normal, MutedTextColor, TextAnchor.UpperLeft);
            SetLayout(professionDesc.rectTransform, -1f, 64f, 1f, 0f);
            tip.SetAsLastSibling();
        }

        private Vector2 ResolveRoleTriTagTipPosition(RectTransform source, Vector2 tipSize)
        {
            var root = modalLayer == null ? null : modalLayer;
            if (root == null || source == null)
            {
                return new Vector2(0f, 120f);
            }

            var worldCorners = new Vector3[4];
            source.GetWorldCorners(worldCorners);
            var screenPoint = RectTransformUtility.WorldToScreenPoint(null, worldCorners[0]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var localPoint);
            var rootRect = root.rect;
            var x = Mathf.Clamp(localPoint.x - tipSize.x * 0.34f, rootRect.xMin + tipSize.x * 0.5f + 12f, rootRect.xMax - tipSize.x * 0.5f - 12f);
            var y = Mathf.Clamp(localPoint.y - 12f, rootRect.yMin + tipSize.y + 12f, rootRect.yMax - 12f);
            return new Vector2(x, y);
        }

        private static string ElementAdvantageDescription(string element)
        {
            element = NormalizeElement(element);
            var target = element == "Fire" ? "风"
                : element == "Water" ? "火"
                : element == "Wind" ? "水"
                : element == "Light" ? "暗"
                : "光";
            return "对" + target + "属性目标额外造成20%最终伤害\n受到" + target + "属性目标攻击时伤害-20%";
        }

        private static string ProfessionInnateDescription(string profession)
        {
            if (profession == "Defense")
            {
                return "受到直接伤害时额外获得30%减伤";
            }

            if (profession == "Support")
            {
                return "行动后有15%概率追击";
            }

            return "自带15%暴击几率";
        }

        private void HideBattleCharacterDetailPanel()
        {
            selectedBattleDetailUnitId = string.Empty;
            if (battleCharacterDetailPanel == null)
            {
                return;
            }

            Destroy(battleCharacterDetailPanel.gameObject);
            battleCharacterDetailPanel = null;
        }

        private void RenderBattleStatsPanel()
        {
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
            rootLayout.padding = new RectOffset(14, 14, 10, 12);
            rootLayout.spacing = 5f;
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

            LayoutRebuilder.ForceRebuildLayoutImmediate(battleStatsPanel);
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
            layout.spacing = 3f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            var titleCell = CreatePanel(row, "StatsTitleCell", new Color(0.055f, 0.040f, 0.026f, 1f));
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
            SetLayout(row, -1f, 46f, 1f, 0f);
            AddBattleStatsTableLayout(row);
            BuildBattleStatsTextCell(row, "", BattleStatsNameColumnWidth, TextColor, TextAnchor.MiddleCenter, false, BattleStatsHeaderFontSize);
            BuildBattleStatsTextCell(row, "伤害", -1f, AccentColor, TextAnchor.MiddleCenter, true, BattleStatsHeaderFontSize);
            BuildBattleStatsTextCell(row, "承伤", -1f, AccentColor, TextAnchor.MiddleCenter, true, BattleStatsHeaderFontSize);
            BuildBattleStatsTextCell(row, "治疗", -1f, AccentColor, TextAnchor.MiddleCenter, true, BattleStatsHeaderFontSize);
            BuildBattleStatsTextCell(row, "受疗", -1f, AccentColor, TextAnchor.MiddleCenter, true, BattleStatsHeaderFontSize);
        }

        private void BuildBattleStatsTableRow(RectTransform parent, BattleRuntimeStats stats, int maxValue)
        {
            var row = CreatePanel(parent, "StatsRow_" + stats.UnitId.Replace(':', '_'), new Color(0.105f, 0.074f, 0.044f, 0.92f));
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
            var row = CreatePanel(parent, "StatsEmptyRow_" + index, separator ? new Color(0.075f, 0.052f, 0.032f, 0.76f) : new Color(0.095f, 0.066f, 0.040f, 0.70f));
            SetLayout(row, -1f, BattleStatsRowHeight, 1f, 0f);
            AddBattleStatsTableLayout(row);
            BuildBattleStatsTextCell(row, "", BattleStatsNameColumnWidth, MutedTextColor, TextAnchor.MiddleLeft, false, BattleStatsNameFontSize);
            for (var i = 0; i < 4; i++)
            {
                BuildBattleStatsTextCell(row, "", -1f, MutedTextColor, TextAnchor.MiddleCenter, false, BattleStatsValueFontSize);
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

        private void BuildBattleStatsTextCell(RectTransform parent, string value, float width, Color color, TextAnchor anchor, bool outline, int fontSize)
        {
            var cell = CreatePanel(parent, "StatsTextCell", new Color(0.125f, 0.086f, 0.052f, 0.60f));
            SetLayout(cell, width, -1f, width < 0f ? 1f : 0f, 1f);
            var text = AddCompactText(cell, value, fontSize, FontStyle.Bold, color, anchor);
            if (outline)
            {
                AddTextOutline(text);
            }

            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(6f, 0f);
            text.rectTransform.offsetMax = new Vector2(-6f, 0f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildBattleStatsNameCell(RectTransform parent, BattleRuntimeStats stats, Color color)
        {
            var cell = CreatePanel(parent, "StatsNameCell", new Color(0.125f, 0.086f, 0.052f, 0.60f));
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
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            SetLayout(text.rectTransform, -1f, BattleStatsRowHeight, 1f, 0f);
            AddTextOutline(text);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildBattleStatsMetric(RectTransform parent, string unitId, string label, int value, int maxValue, Color color)
        {
            var cell = CreatePanel(parent, "Metric_" + label, new Color(0.125f, 0.086f, 0.052f, 0.60f));
            SetLayout(cell, -1f, -1f, 1f, 1f);
            var track = CreatePanel(cell, "MetricTrack", new Color(0.040f, 0.028f, 0.018f, 0.96f));
            track.anchorMin = Vector2.zero;
            track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(7f, 8f);
            track.offsetMax = new Vector2(-7f, -8f);
            var fill = CreatePanel(track, "MetricFill", color);
            fill.anchorMin = Vector2.zero;
            var targetRatio = Mathf.Clamp01(value / (float)Math.Max(1, maxValue));
            var metricKey = unitId + "|" + label;
            battleStatsMetricRatios.TryGetValue(metricKey, out var previousRatio);
            fill.anchorMax = new Vector2(previousRatio, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var text = AddCompactText(cell, value > 0 ? value.ToString() : "", BattleStatsValueFontSize, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            AddTextOutline(text);
            Stretch(text.rectTransform);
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

        private static float NormalizeBattlePlaybackSpeed(float value)
        {
            if (value >= 5f)
            {
                return 5f;
            }

            return value >= 2f ? 2f : 1f;
        }

        private void ToggleBattlePlaybackSpeed()
        {
            battlePlaybackSpeed = battlePlaybackSpeed >= 5f
                ? 1f
                : battlePlaybackSpeed >= 2f ? 5f : 2f;
            SaveBattleSpeedTagPreference(battlePlaybackSpeed);
            if (runtime != null && runtime.State != null)
            {
                runtime.State.BattlePlaybackSpeed = NormalizeBattlePlaybackSpeed(battlePlaybackSpeed);
                SaveGameSilently();
            }

            if (battleSpeedText != null)
            {
                battleSpeedText.text = GetBattleSpeedLabel();
            }
        }

        private static int BuildStageProgressPercent(PlayerRuntimeState state, TowerStageRecord stage)
        {
            if (stage == null || stage.ProgressRequired <= 0)
            {
                return 100;
            }

            return Mathf.Clamp(Mathf.FloorToInt(state.StageProgress * 100f / stage.ProgressRequired), 0, 100);
        }

        private Color QualityColor(string qualityId)
        {
            switch (qualityId)
            {
                case "blue":
                    return new Color(0.24f, 0.56f, 0.96f, 1f);
                case "purple":
                    return new Color(0.62f, 0.32f, 0.96f, 1f);
                case "orange":
                    return new Color(0.96f, 0.56f, 0.18f, 1f);
                default:
                    return CardColor;
            }
        }

        private void BuildBattleStage(RectTransform parent, TowerStageRecord stage)
        {
            battleStatsPanel = null;
            battleCharacterDetailPanel = null;
            var stagePanel = CreatePanel(parent, "BattleStage", PanelColor);
            SetLayout(stagePanel, -1f, -1f, 1f, 1f);
            var layout = stagePanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            if (activeBattle != null && activeBattle.Battle != null)
            {
                var battlefield = CreatePanel(stagePanel, "PlaneBattlefield", TransparentColor);
                SetLayout(battlefield, -1f, -1f, 1f, PlaneBattlefieldFlex);
                towerPerspectiveArea = battlefield;
                BuildPlaneBattlefield(battlefield);
            }
            else
            {
                var field = CreatePanel(stagePanel, "PlaneClimbField", TransparentColor);
                SetLayout(field, -1f, -1f, 1f, PlaneBattlefieldFlex);
                towerPerspectiveArea = field;
                BuildPlaneClimbField(field, stage);
            }

            battleAnimationLayer = CreateContainer(stagePanel, "BattleAnimationLayer");
            Stretch(battleAnimationLayer);
            var layerLayout = battleAnimationLayer.gameObject.AddComponent<LayoutElement>();
            layerLayout.ignoreLayout = true;
            battleAnimationLayer.SetAsLastSibling();
            BuildBattleBottomHud(stagePanel, stage);
        }

        private void BuildBattleBottomHud(RectTransform parent, TowerStageRecord stage)
        {
            BuildBattleRouteLabel(parent, stage);
            BuildBattleProgressChain(parent, stage);
            BuildBattleTimerLabel(parent);
            BuildBattleCornerTags(parent);
        }

        private void BuildBattleRouteLabel(RectTransform parent, TowerStageRecord stage)
        {
            var state = runtime.State;
            var currentIndex = ResolveCurrentSubStageIndex(stage);
            var labelRoot = CreatePanel(parent, "BattleRouteLabel", new Color(0.035f, 0.025f, 0.018f, 0.74f));
            labelRoot.GetComponent<Image>().raycastTarget = false;
            labelRoot.anchorMin = new Vector2(0f, BattleHudBottomAnchorY);
            labelRoot.anchorMax = new Vector2(0f, BattleHudBottomAnchorY);
            labelRoot.pivot = new Vector2(0f, 0f);
            labelRoot.anchoredPosition = new Vector2(18f, BattleHudBottomOffsetY);
            labelRoot.sizeDelta = new Vector2(320f, 58f);
            var layoutElement = labelRoot.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var text = AddCompactText(labelRoot, "探险-第" + state.CurrentStage + "层-第" + currentIndex + "小关", 23, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(14f, 0f);
            text.rectTransform.offsetMax = new Vector2(-10f, 0f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddTextOutline(text);
        }

        private void BuildBattleProgressChain(RectTransform parent, TowerStageRecord stage)
        {
            var count = TowerStageRoute.GetSubStageCount(runtime.State.CurrentStage);
            var currentIndex = ResolveCurrentSubStageIndex(stage);
            var chainWidth = Mathf.Max(160f, count * 48f + Mathf.Max(0, count - 1) * 12f);
            var chainRoot = CreatePanel(parent, "BattleProgressChain", new Color(0.035f, 0.025f, 0.018f, 0.64f));
            chainRoot.GetComponent<Image>().raycastTarget = false;
            chainRoot.anchorMin = new Vector2(0.5f, BattleHudBottomAnchorY);
            chainRoot.anchorMax = new Vector2(0.5f, BattleHudBottomAnchorY);
            chainRoot.pivot = new Vector2(0.5f, 0f);
            chainRoot.anchoredPosition = new Vector2(0f, BattleHudBottomOffsetY);
            chainRoot.sizeDelta = new Vector2(chainWidth, 58f);
            var layoutElement = chainRoot.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var layout = chainRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 8, 8);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            for (var i = 1; i <= count; i++)
            {
                BuildBattleProgressNode(chainRoot, i, currentIndex, i == count);
            }
        }

        private void BuildBattleProgressNode(RectTransform parent, int index, int currentIndex, bool boss)
        {
            var completed = index < currentIndex;
            var current = index == currentIndex;
            var fill = current ? AccentColor : completed ? new Color(0.52f, 0.36f, 0.15f, 1f) : new Color(0.12f, 0.09f, 0.07f, 1f);
            var border = current ? new Color(1f, 0.88f, 0.38f, 1f) : new Color(0.31f, 0.23f, 0.14f, 1f);
            var node = CreatePanel(parent, "BattleProgressNode" + index, Color.white);
            SetFixedLayout(node, 42f, 42f);
            var image = node.GetComponent<Image>();
            image.sprite = CreateCircleSprite(fill, border);
            image.type = Image.Type.Simple;
            image.raycastTarget = false;

            var mark = boss ? "◆" : "●";
            var text = AddCompactText(node, mark, boss ? 23 : 18, FontStyle.Bold, current ? TextColor : MutedTextColor, TextAnchor.MiddleCenter);
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            AddTextOutline(text);
        }

        private int ResolveCurrentSubStageIndex(TowerStageRecord stage)
        {
            if (activeBattle != null && activeBattle.Setup != null && activeBattle.Setup.SubStageIndex > 0)
            {
                return activeBattle.Setup.SubStageIndex;
            }

            var stageId = stage == null ? runtime.State.CurrentStage : stage.StageId;
            var count = TowerStageRoute.GetSubStageCount(stageId);
            return Mathf.Clamp(runtime.State.StageProgress + 1, 1, count);
        }

        private void BuildBattleTimerLabel(RectTransform parent)
        {
            var timerRoot = CreatePanel(parent, "BattleTimerLabel", new Color(0.035f, 0.025f, 0.018f, 0.72f));
            timerRoot.GetComponent<Image>().raycastTarget = false;
            timerRoot.anchorMin = new Vector2(1f, BattleHudBottomAnchorY);
            timerRoot.anchorMax = new Vector2(1f, BattleHudBottomAnchorY);
            timerRoot.pivot = new Vector2(1f, 0f);
            timerRoot.anchoredPosition = new Vector2(-162f, BattleHudBottomOffsetY);
            timerRoot.sizeDelta = new Vector2(104f, 58f);
            var layoutElement = timerRoot.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            var icon = AddIconImage(timerRoot, "stat_spd", 28f);
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = new Vector2(0f, 0f);
            icon.rectTransform.anchorMax = new Vector2(0f, 1f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(28f, 28f);

            battleRoundText = AddCompactText(timerRoot, GetBattleRoundLabel(), 23, FontStyle.Bold, TextColor, TextAnchor.MiddleRight);
            battleRoundText.raycastTarget = false;
            battleRoundText.rectTransform.anchorMin = new Vector2(0f, 0f);
            battleRoundText.rectTransform.anchorMax = new Vector2(1f, 1f);
            battleRoundText.rectTransform.offsetMin = new Vector2(40f, 0f);
            battleRoundText.rectTransform.offsetMax = new Vector2(-12f, 0f);
            battleRoundText.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddTextOutline(battleRoundText);
        }

        private void BuildBattleCornerTags(RectTransform parent)
        {
            var tagRoot = CreateContainer(parent, "BattleCornerTags");
            tagRoot.anchorMin = new Vector2(1f, BattleHudBottomAnchorY);
            tagRoot.anchorMax = new Vector2(1f, BattleHudBottomAnchorY);
            tagRoot.pivot = new Vector2(1f, 0f);
            tagRoot.anchoredPosition = new Vector2(-18f, BattleHudBottomOffsetY);
            tagRoot.sizeDelta = new Vector2(132f, 58f);
            var layoutElement = tagRoot.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
            var layout = tagRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var speedButton = CreateBattleTagButton(tagRoot, GetBattleSpeedLabel(), CardColor, ToggleBattlePlaybackSpeed);
            battleSpeedText = speedButton.GetComponentInChildren<Text>();
            var statsButton = CreateBattleTagButton(tagRoot, "统", battleStatsPanelVisible ? AccentColor : CardColor, ToggleBattleStatsPanel);
            battleStatsTagImage = statsButton.GetComponent<Image>();
        }

        private void UpdateBattleStatsTagVisual()
        {
            if (battleStatsTagImage == null)
            {
                return;
            }

            var color = battleStatsPanelVisible ? AccentColor : CardColor;
            battleStatsTagImage.color = color;
            battleStatsTagImage.sprite = CreateCircleSprite(color, new Color(0.08f, 0.05f, 0.03f, 1f));
        }

        private void BuildPlaneClimbField(RectTransform parent, TowerStageRecord stage)
        {
            var field = CreatePanel(parent, "PlaneClimbFrame", new Color(0.09f, 0.065f, 0.04f, 1f));
            Stretch(field);

            BuildPlaneBattleBackdrop(field);
            var hudRoot = BuildPlaneBattleHud(field, false);
            BuildPlaneClimbHud(hudRoot, stage);
            BuildPlaneClimbRoute(field, stage);

            var units = GetDisplayUnits(BattleSide.Player);
            units.Sort(delegate (BattleDisplayUnit left, BattleDisplayUnit right)
            {
                return PlaneBattleUnitAnchor(right).y.CompareTo(PlaneBattleUnitAnchor(left).y);
            });

            foreach (var unit in units)
            {
                if (unit.Empty || unit.CurrentHp <= 0)
                {
                    continue;
                }

                BuildPlaneBattleUnit(field, unit);
            }
        }

        private void BuildPlaneClimbRoute(RectTransform parent, TowerStageRecord stage)
        {
            // The forest top HUD carries climb state text; keep the field itself clear for unit motion.
        }

        private RectTransform BuildPlaneBattleHud(RectTransform parent, bool battleMode)
        {
            var root = CreatePanel(parent, battleMode ? "PlaneBattleEnemyHud" : "PlaneClimbHud", TransparentColor);
            root.anchorMin = PlaneBattleHudAnchorMin;
            root.anchorMax = PlaneBattleHudAnchorMax;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.GetComponent<Image>().raycastTarget = false;

            planeBattleHudRoot = root;
            return root;
        }

        private void BuildPlaneBattleRuntimeHud(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            planeBattleHudText = AddOverlayText(parent, string.Empty, 27, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            planeBattleHudText.rectTransform.anchorMin = new Vector2(0.035f, 0.16f);
            planeBattleHudText.rectTransform.anchorMax = new Vector2(0.965f, 0.86f);
            planeBattleHudText.rectTransform.offsetMin = Vector2.zero;
            planeBattleHudText.rectTransform.offsetMax = Vector2.zero;
            planeBattleHudText.horizontalOverflow = HorizontalWrapMode.Wrap;
            planeBattleHudText.verticalOverflow = VerticalWrapMode.Truncate;
            planeBattleHudText.raycastTarget = false;
            AddTextOutline(planeBattleHudText);
            planeBattleHudDefaultText = string.Empty;
        }

        private void BuildPlaneClimbHud(RectTransform parent, TowerStageRecord stage)
        {
            if (parent == null)
            {
                return;
            }

            planeBattleHudText = AddOverlayText(parent, string.Empty, 27, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            planeBattleHudText.rectTransform.anchorMin = new Vector2(0.035f, 0.12f);
            planeBattleHudText.rectTransform.anchorMax = new Vector2(0.965f, 0.86f);
            planeBattleHudText.rectTransform.offsetMin = Vector2.zero;
            planeBattleHudText.rectTransform.offsetMax = Vector2.zero;
            planeBattleHudText.horizontalOverflow = HorizontalWrapMode.Wrap;
            planeBattleHudText.verticalOverflow = VerticalWrapMode.Truncate;
            planeBattleHudText.raycastTarget = false;
            AddTextOutline(planeBattleHudText);
            planeBattleHudDefaultText = string.Empty;
        }

        private void BuildTowerClimbView(RectTransform parent, TowerStageRecord stage)
        {
            var state = runtime.State;
            var required = Math.Max(1, stage.ProgressRequired);
            var progress = Mathf.Clamp(state.StageProgress, 0, required);
            var canBoss = runtime.CanChallengeBoss();

            var frame = CreatePanel(parent, "TowerClimbView", new Color(0.12f, 0.085f, 0.055f, 1f));
            Stretch(frame);

            var title = AddOverlayText(frame, GetStageDisplayTitle(stage), 38, FontStyle.Bold, AccentColor, TextAnchor.UpperCenter);
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.88f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.98f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            var subtitle = AddOverlayText(frame, canBoss ? Tr("TXT_UI_GATE_READY") : Tr("TXT_UI_CLIMBING"), 28, FontStyle.Bold, canBoss ? new Color(1f, 0.25f, 0.18f, 1f) : MutedTextColor, TextAnchor.UpperCenter);
            subtitle.rectTransform.anchorMin = new Vector2(0.05f, 0.82f);
            subtitle.rectTransform.anchorMax = new Vector2(0.95f, 0.90f);
            subtitle.rectTransform.offsetMin = Vector2.zero;
            subtitle.rectTransform.offsetMax = Vector2.zero;

            var corridor = CreatePanel(frame, "TowerFirstPersonCorridor", new Color(0.08f, 0.055f, 0.035f, 1f));
            corridor.anchorMin = new Vector2(0.08f, 0.10f);
            corridor.anchorMax = new Vector2(0.92f, 0.80f);
            corridor.offsetMin = Vector2.zero;
            corridor.offsetMax = Vector2.zero;

            BuildTowerCorridorFrame(corridor, 0, new Color(0.22f, 0.15f, 0.085f, 1f));
            BuildTowerCorridorFrame(corridor, 1, new Color(0.18f, 0.12f, 0.07f, 1f));
            BuildTowerCorridorFrame(corridor, 2, new Color(0.14f, 0.09f, 0.055f, 1f));
            BuildTowerCorridorFrame(corridor, 3, new Color(0.10f, 0.065f, 0.04f, 1f));

            var gate = CreatePanel(corridor, "BossGate", canBoss ? new Color(0.64f, 0.08f, 0.05f, 1f) : new Color(0.28f, 0.19f, 0.12f, 1f));
            gate.anchorMin = new Vector2(0.39f, 0.44f);
            gate.anchorMax = new Vector2(0.61f, 0.70f);
            gate.offsetMin = Vector2.zero;
            gate.offsetMax = Vector2.zero;
            AddOverlayText(gate, canBoss ? Tr("TXT_UI_BOSS_GATE_READY") : Tr("TXT_UI_BOSS_GATE_LOCKED"), 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);

            BuildTowerCorridorProgress(corridor, progress, required, canBoss);
        }

        private void BuildTowerCorridorFrame(RectTransform parent, int index, Color color)
        {
            var inset = 0.05f + index * 0.105f;
            var frame = CreatePanel(parent, "CorridorFrame" + index, color);
            frame.anchorMin = new Vector2(inset, inset * 0.72f);
            frame.anchorMax = new Vector2(1f - inset, 1f - inset * 0.72f);
            frame.offsetMin = Vector2.zero;
            frame.offsetMax = Vector2.zero;
        }

        private void BuildTowerCorridorProgress(RectTransform parent, int progress, int required, bool canBoss)
        {
            var row = CreatePanel(parent, "CorridorProgress", new Color(0.06f, 0.04f, 0.025f, 0.82f));
            row.anchorMin = new Vector2(0.08f, 0.04f);
            row.anchorMax = new Vector2(0.92f, 0.15f);
            row.offsetMin = Vector2.zero;
            row.offsetMax = Vector2.zero;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;

            for (var i = 1; i <= required; i++)
            {
                var node = CreatePanel(row, "CorridorNode" + i, i <= progress ? AccentColor : EmptyCardColor);
                SetLayout(node, -1f, 44f, 1f, 0f);
            }

            var text = AddOverlayText(parent, canBoss ? Tr("TXT_UI_AT_GATE") : progress + "/" + required, 28, FontStyle.Bold, canBoss ? AccentColor : TextColor, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = new Vector2(0.38f, 0.16f);
            text.rectTransform.anchorMax = new Vector2(0.62f, 0.24f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildPlaneBattlefield(RectTransform parent)
        {
            battleDefeatFadeOverlay = null;
            var field = CreatePanel(parent, "PlaneFieldFrame", new Color(0.09f, 0.065f, 0.04f, 1f));
            Stretch(field);

            BuildPlaneBattleBackdrop(field);
            BuildPlaneEmptyClickCatcher(field);
            var hudRoot = BuildPlaneBattleHud(field, true);
            BuildPlaneBattleRuntimeHud(hudRoot);

            var units = new List<BattleDisplayUnit>();
            units.AddRange(GetDisplayUnits(BattleSide.Enemy));
            units.AddRange(GetDisplayUnits(BattleSide.Player));
            RectTransform prominentEnemyBarRoot;
            var prominentEnemyBars = BuildPlaneProminentEnemyBars(field, units, out prominentEnemyBarRoot);
            units.Sort(delegate (BattleDisplayUnit left, BattleDisplayUnit right)
            {
                return PlaneBattleUnitAnchor(right).y.CompareTo(PlaneBattleUnitAnchor(left).y);
            });

            foreach (var unit in units)
            {
                if (unit.Empty || unit.CurrentHp <= 0 && !HasStayOnFieldAfterDeathSkill(unit.UnitId, unit.Side))
                {
                    continue;
                }

                prominentEnemyBars.TryGetValue(unit.UnitId, out var prominentBar);
                BuildPlaneBattleUnit(field, unit, prominentBar);
            }

            BuildBattleDefeatFadeOverlay(field);
            if (planeBattleHudRoot != null)
            {
                planeBattleHudRoot.SetAsLastSibling();
            }
            else if (prominentEnemyBarRoot != null)
            {
                prominentEnemyBarRoot.SetAsLastSibling();
            }
        }

        private void BuildPlaneEmptyClickCatcher(RectTransform parent)
        {
            var catcher = CreatePanel(parent, "PlaneEmptyClickCatcher", TransparentColor);
            Stretch(catcher);
            AddCardButton(catcher, HideBattleCharacterDetailPanelIfVisible);
        }

        private void HideBattleCharacterDetailPanelIfVisible()
        {
            if (string.IsNullOrWhiteSpace(selectedBattleDetailUnitId) && battleCharacterDetailPanel == null)
            {
                return;
            }

            HideBattleCharacterDetailPanel();
        }

        private void BuildBattleDefeatFadeOverlay(RectTransform parent)
        {
            battleDefeatFadeOverlay = CreatePanel(parent, "BattleDefeatFadeOverlay", new Color(0f, 0f, 0f, 0f));
            battleDefeatFadeOverlay.anchorMin = Vector2.zero;
            battleDefeatFadeOverlay.anchorMax = Vector2.one;
            battleDefeatFadeOverlay.offsetMin = Vector2.zero;
            battleDefeatFadeOverlay.offsetMax = Vector2.zero;
            var image = battleDefeatFadeOverlay.GetComponent<Image>();
            image.raycastTarget = false;
            battleDefeatFadeOverlay.SetAsLastSibling();
        }

        private Dictionary<string, PlaneBattleBarRefs> BuildPlaneProminentEnemyBars(RectTransform parent, List<BattleDisplayUnit> units, out RectTransform root)
        {
            var result = new Dictionary<string, PlaneBattleBarRefs>(StringComparer.Ordinal);
            root = null;
            var prominentUnits = new List<BattleDisplayUnit>();
            foreach (var unit in units)
            {
                if (IsProminentEnemyUnit(unit) && unit.CurrentHp > 0)
                {
                    prominentUnits.Add(unit);
                }
            }

            if (prominentUnits.Count == 0)
            {
                return result;
            }

            prominentUnits.Sort(delegate (BattleDisplayUnit left, BattleDisplayUnit right)
            {
                var typeCompare = ProminentEnemyTypeRank(right).CompareTo(ProminentEnemyTypeRank(left));
                return typeCompare != 0 ? typeCompare : left.Column.CompareTo(right.Column);
            });

            root = CreateContainer(parent, "ProminentEnemyBars");
            root.anchorMin = new Vector2(0.52f, ProminentEnemyBarAnchorMinY);
            root.anchorMax = new Vector2(0.96f, ProminentEnemyBarAnchorMaxY);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            foreach (var unit in prominentUnits)
            {
                result[unit.UnitId] = BuildPlaneProminentEnemyBar(root, unit);
            }

            return result;
        }

        private PlaneBattleBarRefs BuildPlaneProminentEnemyBar(RectTransform parent, BattleDisplayUnit unit)
        {
            var segment = CreatePanel(parent, "ProminentEnemyBar_" + unit.UnitId, TransparentColor);
            SetLayout(segment, -1f, -1f, 1f, 1f);

            var hpBack = CreatePanel(segment, "ProminentHpBack", new Color(0.035f, 0.025f, 0.018f, 0.94f));
            hpBack.anchorMin = new Vector2(0.18f, 0.50f);
            hpBack.anchorMax = new Vector2(0.96f, 0.72f);
            hpBack.offsetMin = Vector2.zero;
            hpBack.offsetMax = Vector2.zero;
            var hpOutline = hpBack.gameObject.AddComponent<Outline>();
            hpOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            hpOutline.effectDistance = new Vector2(2f, -2f);

            var fillColor = new Color(0.58f, 0.16f, 0.13f, 1f);
            var delayFill = CreatePanel(hpBack, "ProminentHpDelay", fillColor);
            Stretch(delayFill);
            delayFill.anchorMax = new Vector2(Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp)), 1f);

            var fill = CreatePanel(hpBack, "ProminentHpFill", fillColor);
            Stretch(fill);
            fill.anchorMax = new Vector2(Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp)), 1f);

            var gaugeBack = CreatePanel(segment, "ProminentGaugeBack", new Color(0.02f, 0.018f, 0.014f, 0.88f));
            gaugeBack.anchorMin = new Vector2(0.18f, 0.40f);
            gaugeBack.anchorMax = new Vector2(0.96f, 0.47f);
            gaugeBack.offsetMin = Vector2.zero;
            gaugeBack.offsetMax = Vector2.zero;

            var gaugeFill = CreatePanel(gaugeBack, "ProminentGaugeFill", new Color(1f, 0.78f, 0.18f, 1f));
            Stretch(gaugeFill);
            gaugeFill.anchorMax = new Vector2(Mathf.Clamp01(unit.ActionGaugeRatio), 1f);

            var badgeHost = CreateContainer(segment, "ProminentBadgeHost");
            badgeHost.anchorMin = new Vector2(0.18f, 0.55f);
            badgeHost.anchorMax = new Vector2(0.18f, 0.55f);
            badgeHost.pivot = new Vector2(0.5f, 0.5f);
            badgeHost.sizeDelta = new Vector2(76f, 76f);
            badgeHost.anchoredPosition = Vector2.zero;
            BuildPlaneLevelBadge(badgeHost, unit, 0.5f, 0.5f, 72f, 26);
            badgeHost.SetAsLastSibling();

            return new PlaneBattleBarRefs
            {
                Fill = fill,
                DelayFill = delayFill,
                ActionGaugeFill = gaugeFill,
                HpText = null,
                StatusBar = BuildPlaneStatusBarBelow(segment),
            };
        }

        private void BuildPlaneBattleBackdrop(RectTransform parent)
        {
            var backgroundSprite = GetPlaneBattleBackgroundSprite();
            if (backgroundSprite != null)
            {
                var background = CreatePanel(parent, "PlaneForestBackground", Color.white);
                background.anchorMin = new Vector2(0f, 0f);
                background.anchorMax = new Vector2(1f, 1f);
                background.offsetMin = new Vector2(-PlaneBattleBackgroundScrollPadding, -PlaneBattleBackgroundBottomOverscan);
                background.offsetMax = new Vector2(PlaneBattleBackgroundScrollPadding, PlaneBattleBackgroundTopOverscan);
                var backgroundImage = background.GetComponent<Image>();
                backgroundImage.sprite = backgroundSprite;
                backgroundImage.type = Image.Type.Simple;
                backgroundImage.preserveAspect = true;
                planeBattleBackgroundLayers.Add(background);
                return;
            }

            var floor = CreatePanel(parent, "PlaneFloor", new Color(0.18f, 0.125f, 0.075f, 1f));
            floor.anchorMin = new Vector2(0.04f, 0.06f);
            floor.anchorMax = new Vector2(0.96f, 0.94f);
            floor.offsetMin = Vector2.zero;
            floor.offsetMax = Vector2.zero;
        }

        private Sprite GetPlaneBattleBackgroundSprite()
        {
            if (planeBattleBackgroundSprite != null)
            {
                return planeBattleBackgroundSprite;
            }

            var texture = Resources.Load<Texture2D>("UI/BattleBackgrounds/battle_bg_forest");
            if (texture == null)
            {
                return null;
            }

            planeBattleBackgroundSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            return planeBattleBackgroundSprite;
        }

        private void BuildPlaneBattleUnit(RectTransform parent, BattleDisplayUnit unit, PlaneBattleBarRefs externalBars = null)
        {
            var root = CreatePanel(parent, unit.UnitId, TransparentColor);
            UseCenterScalePivot(root);
            var anchor = PlaneBattleUnitAnchor(unit);
            root.anchorMin = anchor;
            root.anchorMax = anchor;
            root.sizeDelta = new Vector2(PlaneBattleUnitWidth, PlaneBattleUnitHeight);
            root.anchoredPosition = new Vector2(0f, PlaneBattleUnitVerticalOffset);

            AddCardButton(root, delegate
            {
                ShowBattleCharacterDetail(unit);
            });

            var pawn = CreateContainer(root, "Pawn");
            pawn.anchorMin = new Vector2(0.08f, 0.02f);
            pawn.anchorMax = new Vector2(0.92f, 0.88f);
            pawn.offsetMin = Vector2.zero;
            pawn.offsetMax = Vector2.zero;
            pawn.localScale = PlaneBattlePawnFacingScale(unit) * ResolvePlaneBattlePawnScale(unit);
            if (IsProminentEnemyUnit(unit))
            {
                pawn.anchoredPosition = new Vector2(0f, ProminentEnemyPawnVisualCenterLift);
            }

            if (!BuildSpriteBattlePawn(pawn, unit))
            {
                BuildPlanePawnShadow(pawn, unit);
                BuildProceduralBattlePawn(pawn, unit);
            }

            BuildBattlePawnBounds(pawn);

            var showOverheadBars = !IsProminentEnemyUnit(unit);
            var overhead = showOverheadBars ? BuildPlaneOverheadUi(root) : null;

            var statusBar = externalBars != null ? externalBars.StatusBar : showOverheadBars ? BuildPlaneStatusBar(overhead) : null;
            RectTransform fill;
            RectTransform delayFill;
            RectTransform actionGaugeFill;
            Text hpText;
            if (externalBars != null)
            {
                fill = externalBars.Fill;
                delayFill = externalBars.DelayFill;
                actionGaugeFill = externalBars.ActionGaugeFill;
                hpText = externalBars.HpText;
            }
            else if (showOverheadBars)
            {
                BuildBattleOverheadBounds(overhead);
                BuildPlaneHpBars(overhead, unit, out fill, out delayFill, out hpText, out actionGaugeFill);
                BuildPlaneLevelBadge(overhead, unit, 0.36f, 0.23f);
            }
            else
            {
                fill = null;
                delayFill = null;
                actionGaugeFill = null;
                hpText = null;
            }

            battleUnitViews[unit.UnitId] = new BattleUnitView
            {
                Root = root,
                AnimationRoot = pawn,
                Body = pawn,
                RootImage = null,
                BaseColor = unit.Side == BattleSide.Player ? CardColor : new Color(0.28f, 0.12f, 0.12f, 1f),
                Side = unit.Side,
                Row = unit.Row,
                IsBattlePawn = true,
                RestingAnimationPosition = pawn.anchoredPosition,
                RestingAnimationScale = pawn.localScale,
                MotionFollowerRoot = externalBars == null ? root : null,
                StatusBar = statusBar,
                Fill = fill,
                DelayFill = delayFill,
                ActionGaugeFill = actionGaugeFill,
                HpText = hpText,
                MaxHp = unit.MaxHp,
                CurrentHp = unit.CurrentHp,
            };
        }

        private static Vector3 PlaneBattlePawnFacingScale(BattleDisplayUnit unit)
        {
            return unit != null && unit.Side == BattleSide.Enemy
                ? new Vector3(-1f, 1f, 1f)
                : Vector3.one;
        }

        private static float ResolvePlaneBattlePawnScale(BattleDisplayUnit unit)
        {
            return IsProminentEnemyUnit(unit) ? ProminentEnemyPawnScale : 1f;
        }

        private void BuildBattlePawnBounds(RectTransform pawn)
        {
            if (!ShowBattlePawnBounds || pawn == null)
            {
                return;
            }

            var border = CreatePanel(pawn, "PawnDebugBounds", TransparentColor);
            Stretch(border);
            var image = border.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.color = new Color(0.2f, 0.95f, 1f, 0.88f);
            image.raycastTarget = false;
            border.SetAsLastSibling();
        }

        private void BuildBattleHpBarBounds(RectTransform hpBack)
        {
            BuildDebugBounds(hpBack, "HpBarDebugBounds", new Color(1f, 0f, 0f, 1f), -5f);
        }

        private void BuildBattleOverheadBounds(RectTransform overhead)
        {
            if (!ShowBattleHpBarBounds)
            {
                return;
            }

            BuildDebugBounds(overhead, "OverheadDebugBounds", new Color(0.3f, 1f, 0.1f, 1f), 0f);
        }

        private void BuildDebugBounds(RectTransform parent, string name, Color color, float outset)
        {
            if (parent == null)
            {
                return;
            }

            var border = CreateContainer(parent, name);
            Stretch(border);
            SetOffset(border, outset, outset, -outset, -outset);
            var image = border.gameObject.AddComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;

            var outline = border.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(2f, -2f);
            border.SetAsLastSibling();
        }

        private static Vector2 PlaneBattleUnitAnchor(BattleDisplayUnit unit)
        {
            var laneIndex = Mathf.Clamp(unit.Column, 1, 3) - 1;
            var front = unit.Row == "Front";
            var sideMin = unit.Side == BattleSide.Player ? PlaneBattlePlayerSideMinX : PlaneBattleEnemySideMinX;
            var sideMax = unit.Side == BattleSide.Player ? PlaneBattlePlayerSideMaxX : PlaneBattleEnemySideMaxX;
            var sideCenter = (sideMin + sideMax) * 0.5f;
            var rowOffset = (sideMax - sideMin) * 0.24f;
            if (unit.Side == BattleSide.Player)
            {
                return new Vector2(sideCenter + (front ? rowOffset : -rowOffset), PlaneBattleLaneY(laneIndex));
            }

            return new Vector2(sideCenter + (front ? -rowOffset : rowOffset), PlaneBattleLaneY(laneIndex));
        }

        private static float PlaneBattleLaneY(int laneIndex)
        {
            return laneIndex == 0 ? PlaneBattleTopLaneAnchorY : laneIndex == 1 ? PlaneBattleMiddleLaneAnchorY : PlaneBattleBottomLaneAnchorY;
        }

        private static bool IsProminentEnemyUnit(BattleDisplayUnit unit)
        {
            return unit != null
                && unit.Side == BattleSide.Enemy
                && (unit.EnemyType == "首领" || unit.EnemyType == "精英");
        }

        private static int ProminentEnemyTypeRank(BattleDisplayUnit unit)
        {
            return unit != null && unit.EnemyType == "首领" ? 2 : unit != null && unit.EnemyType == "精英" ? 1 : 0;
        }

        private void BuildProceduralBattlePawn(RectTransform parent, BattleDisplayUnit unit)
        {
            var element = ElementIconColor(unit.Element);
            var dark = new Color(element.r * 0.45f, element.g * 0.45f, element.b * 0.45f, 1f);
            var trim = unit.Side == BattleSide.Player ? new Color(0.95f, 0.76f, 0.36f, 1f) : new Color(0.95f, 0.26f, 0.18f, 1f);

            BuildPawnPart(parent, "BackLeg", new Vector2(0.44f, 0.02f), new Vector2(0.58f, 0.34f), dark, -8f);
            BuildPawnPart(parent, "FrontLeg", new Vector2(0.58f, 0.02f), new Vector2(0.72f, 0.36f), element, 8f);
            BuildPawnPart(parent, "Body", new Vector2(0.34f, 0.32f), new Vector2(0.74f, 0.70f), element, -4f);
            BuildPawnPart(parent, "Chest", new Vector2(0.42f, 0.46f), new Vector2(0.80f, 0.64f), trim, -4f);
            BuildPawnPart(parent, "BackArm", new Vector2(0.22f, 0.36f), new Vector2(0.46f, 0.52f), dark, 18f);
            BuildPawnPart(parent, "FrontArm", new Vector2(0.66f, 0.36f), new Vector2(0.92f, 0.52f), element, -22f);
            BuildPawnPart(parent, "Head", new Vector2(0.42f, 0.66f), new Vector2(0.68f, 0.88f), new Color(0.96f, 0.74f, 0.56f, 1f), 0f);
            BuildPawnPart(parent, "Hair", new Vector2(0.40f, 0.78f), new Vector2(0.70f, 0.96f), dark, -5f);

            if (unit.Profession == "Defense")
            {
                BuildPawnPart(parent, "Shield", new Vector2(0.08f, 0.32f), new Vector2(0.36f, 0.62f), trim, 8f);
            }
            else if (unit.Profession == "Support")
            {
                BuildPawnPart(parent, "Charm", new Vector2(0.76f, 0.52f), new Vector2(0.96f, 0.74f), new Color(0.55f, 0.95f, 1f, 1f), -18f);
            }
            else
            {
                BuildPawnPart(parent, "Blade", new Vector2(0.78f, 0.42f), new Vector2(1.02f, 0.86f), new Color(0.88f, 0.90f, 0.92f, 1f), -26f);
            }
        }

        private void BuildPlanePawnShadow(RectTransform parent, BattleDisplayUnit unit)
        {
            BuildPlanePawnEllipseShadow(parent, unit, 0.05f, 1f);
        }

        private void BuildPlanePawnEllipseShadow(RectTransform parent, BattleDisplayUnit unit, float bottomAnchorY, float widthScale)
        {
            var prominent = IsProminentEnemyUnit(unit);
            var typeScale = prominent ? 1.36f : 1.18f;
            var height = 34f * typeScale;
            var shadow = CreateContainer(parent, "PawnGroundShadow");
            shadow.anchorMin = new Vector2(0.5f, bottomAnchorY);
            shadow.anchorMax = new Vector2(0.5f, bottomAnchorY);
            shadow.pivot = new Vector2(0.5f, 0.5f);
            shadow.sizeDelta = new Vector2(176f * typeScale * widthScale, height);
            shadow.anchoredPosition = new Vector2(0f, -height * 0.10f);

            var image = shadow.gameObject.AddComponent<Image>();
            image.sprite = GetPlanePawnShadowSprite();
            image.color = new Color(0f, 0f, 0f, prominent ? 0.76f : 0.68f);
            image.raycastTarget = false;
        }

        private Texture2D CreateReadableTextureCopy(Texture2D source)
        {
            var temporary = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Default);
            var previous = RenderTexture.active;
            Graphics.Blit(source, temporary);
            RenderTexture.active = temporary;

            var readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            readable.Apply(false, false);

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);
            return readable;
        }

        private float ResolveSpriteVisibleFootOffset(BattleDisplayUnit unit, float spriteSize)
        {
            var sprite = LoadBattlePawnSprite(unit);
            if (sprite == null || sprite.texture == null)
            {
                return 0f;
            }

            var rect = sprite.rect;
            var texture = sprite.texture;
            Texture2D readableTexture = null;
            var startX = Mathf.Max(0, Mathf.FloorToInt(rect.xMin));
            var startY = Mathf.Max(0, Mathf.FloorToInt(rect.yMin));
            var width = Mathf.Max(1, Mathf.FloorToInt(rect.width));
            var height = Mathf.Max(1, Mathf.FloorToInt(rect.height));
            try
            {
                if (!texture.isReadable)
                {
                    readableTexture = CreateReadableTextureCopy(texture);
                    texture = readableTexture;
                }

                for (var y = 0; y < height; y++)
                {
                    var py = Mathf.Clamp(startY + y, 0, texture.height - 1);
                    for (var x = 0; x < width; x++)
                    {
                        var px = Mathf.Clamp(startX + x, 0, texture.width - 1);
                        if (texture.GetPixel(px, py).a > 0.08f)
                        {
                            var fitScale = spriteSize / Mathf.Max(rect.width, rect.height);
                            var renderedHeight = rect.height * fitScale;
                            var bottomPadding = Mathf.Max(0f, (spriteSize - renderedHeight) * 0.5f);
                            return bottomPadding + y * fitScale;
                        }
                    }
                }
            }
            catch (UnityException)
            {
                return 0f;
            }
            finally
            {
                if (readableTexture != null)
                {
                    Destroy(readableTexture);
                }
            }

            return 0f;
        }

        private Sprite GetPlanePawnShadowSprite()
        {
            if (planePawnShadowSprite == null)
            {
                planePawnShadowSprite = CreateSoftCircleSprite();
            }

            return planePawnShadowSprite;
        }

        private bool BuildSpriteBattlePawn(RectTransform parent, BattleDisplayUnit unit)
        {
            return BuildSpriteBattlePawn(parent, unit, PlaneBattleSpriteSize, 0.05f, true, true);
        }

        private bool BuildSpriteBattlePawn(RectTransform parent, BattleDisplayUnit unit, float spriteSize, float bottomAnchorY)
        {
            return BuildSpriteBattlePawn(parent, unit, spriteSize, bottomAnchorY, false, false);
        }

        private bool BuildSpriteBattlePawn(RectTransform parent, BattleDisplayUnit unit, float spriteSize, float bottomAnchorY, bool alignVisibleFootToAnchor, bool showGroundShadow)
        {
            var sprite = LoadBattlePawnSprite(unit);
            if (sprite == null)
            {
                return false;
            }

            var visibleFootOffset = alignVisibleFootToAnchor ? ResolveSpriteVisibleFootOffset(unit, spriteSize) : 0f;
            if (showGroundShadow)
            {
                BuildPlanePawnEllipseShadow(parent, unit, bottomAnchorY, 1f);
            }

            var imageRoot = CreateContainer(parent, "SpritePawn");
            imageRoot.anchorMin = new Vector2(0.5f, bottomAnchorY);
            imageRoot.anchorMax = new Vector2(0.5f, bottomAnchorY);
            imageRoot.pivot = new Vector2(0.5f, 0f);
            imageRoot.sizeDelta = new Vector2(spriteSize, spriteSize);
            imageRoot.anchoredPosition = alignVisibleFootToAnchor
                ? new Vector2(0f, -visibleFootOffset)
                : Vector2.zero;

            var image = imageRoot.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return true;
        }

        private Sprite LoadBattlePawnSprite(BattleDisplayUnit unit)
        {
            var character = unit == null ? null : FindBattleUnit(unit.UnitId, unit.Side);
            var modelId = character == null ? unit == null ? "" : unit.ModelId : character.ModelId;
            if (string.IsNullOrWhiteSpace(modelId))
            {
                return null;
            }

            if (battlePawnSprites.TryGetValue(modelId, out var cached))
            {
                return cached;
            }

            var texture = Resources.Load<Texture2D>("UI/BattleSprites/" + modelId);
            if (texture == null)
            {
                return null;
            }

            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0f), 100f);
            battlePawnSprites[modelId] = sprite;
            return sprite;
        }

        private RectTransform BuildPawnPart(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color, float angle)
        {
            var part = CreatePanel(parent, name, color);
            part.anchorMin = anchorMin;
            part.anchorMax = anchorMax;
            part.offsetMin = Vector2.zero;
            part.offsetMax = Vector2.zero;
            part.localEulerAngles = new Vector3(0f, 0f, angle);
            return part;
        }

        private RectTransform BuildPlaneOverheadUi(RectTransform parent)
        {
            var overhead = CreateContainer(parent, "PlaneOverheadUi");
            overhead.anchorMin = new Vector2(0.5f, 1f);
            overhead.anchorMax = new Vector2(0.5f, 1f);
            overhead.pivot = new Vector2(0.5f, 0.5f);
            overhead.sizeDelta = new Vector2(150f, 58f);
            overhead.anchoredPosition = Vector2.zero;
            return overhead;
        }

        private void BuildPlaneLevelBadge(RectTransform parent, BattleDisplayUnit unit, float centerY = 0.35f, float centerX = 0.13f, float size = 44f, int fontSize = 18)
        {
            var badge = BuildRoleLevelBadge(parent, unit, new Vector2(centerX, centerY), size, fontSize);
            if (badge == null)
            {
                return;
            }
        }

        private RectTransform BuildRoleLevelBadge(RectTransform parent, BattleDisplayUnit unit, Vector2 anchor, float size, int fontSize)
        {
            if (parent == null || unit == null)
            {
                return null;
            }

            var badge = CreateContainer(parent, "RoleLevelBadge");
            badge.pivot = new Vector2(0.5f, 0.5f);
            badge.anchorMin = anchor;
            badge.anchorMax = anchor;
            badge.sizeDelta = new Vector2(size, size);
            badge.anchoredPosition = Vector2.zero;

            var image = badge.gameObject.AddComponent<Image>();
            image.sprite = GetRoleLevelBadgeSprite(unit.Element, unit.Profession);
            image.color = Color.white;
            image.raycastTarget = false;

            var levelFontSize = Math.Max(fontSize, Mathf.RoundToInt(size * 0.52f));
            var text = AddCompactText(badge, Math.Max(1, unit.Level).ToString(), levelFontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = new Vector2(0.06f, 0.12f);
            text.rectTransform.anchorMax = new Vector2(0.94f, 0.88f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(text);

            return badge;
        }

        private Sprite GetRoleLevelBadgeSprite(string element, string profession)
        {
            var normalizedElement = NormalizeElement(element);
            var key = (string.IsNullOrWhiteSpace(normalizedElement) ? "Water" : normalizedElement) + "_" + (string.IsNullOrWhiteSpace(profession) ? "Attack" : profession);
            if (!roleLevelBadgeSprites.TryGetValue(key, out var sprite))
            {
                sprite = CreateRoleLevelBadgeSprite(normalizedElement, profession);
                roleLevelBadgeSprites[key] = sprite;
            }

            return sprite;
        }

        private static Sprite CreateRoleLevelBadgeSprite(string element, string profession)
        {
            const int size = 96;
            var texture = new Texture2D(size, size);
            var fill = ElementIconColor(element);
            var border = new Color(0.025f, 0.018f, 0.012f, 1f);
            var innerBorder = new Color(1f, 0.86f, 0.34f, 1f);
            var highlight = new Color(1f, 0.96f, 0.68f, 1f);

            bool IsFilled(int x, int y)
            {
                var nx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                var ny = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                if (profession == "Defense")
                {
                    if (ny < -0.88f || ny > 0.82f)
                    {
                        return false;
                    }

                    var width = ny < -0.22f
                        ? Mathf.Lerp(0.18f, 0.74f, Mathf.Clamp01((ny + 0.88f) / 0.66f))
                        : 0.74f;
                    return Math.Abs(nx) <= width;
                }

                if (profession == "Support")
                {
                    var vertical = Math.Abs(nx) <= 0.42f && Math.Abs(ny) <= 0.88f;
                    var horizontal = Math.Abs(nx) <= 0.84f && Math.Abs(ny) <= 0.42f;
                    return vertical || horizontal;
                }

                return Math.Abs(nx) * 0.86f + Math.Abs(ny) <= 0.98f;
            }

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var inside = IsFilled(x, y);
                    if (!inside)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    var edge = !IsFilled(Mathf.Clamp(x - 3, 0, size - 1), y)
                        || !IsFilled(Mathf.Clamp(x + 3, 0, size - 1), y)
                        || !IsFilled(x, Mathf.Clamp(y - 3, 0, size - 1))
                        || !IsFilled(x, Mathf.Clamp(y + 3, 0, size - 1));
                    var innerEdge = !edge && (!IsFilled(Mathf.Clamp(x - 7, 0, size - 1), y)
                        || !IsFilled(Mathf.Clamp(x + 7, 0, size - 1), y)
                        || !IsFilled(x, Mathf.Clamp(y - 7, 0, size - 1))
                        || !IsFilled(x, Mathf.Clamp(y + 7, 0, size - 1)));
                    var shine = y > size * 0.54f && x < size * 0.54f;
                    texture.SetPixel(x, y, edge ? border : innerEdge ? innerBorder : shine ? Color.Lerp(fill, highlight, 0.18f) : fill);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Color ResolvePlaneLevelBadgeFrameColor(BattleDisplayUnit unit)
        {
            if (unit != null && unit.EnemyType == "首领")
            {
                return new Color(0.66f, 0.12f, 0.08f, 1f);
            }

            if (unit != null && unit.EnemyType == "精英")
            {
                return new Color(0.42f, 0.20f, 0.72f, 1f);
            }

            return new Color(0.39f, 0.27f, 0.12f, 1f);
        }

        private static Color ResolvePlaneLevelBadgeOutlineColor(BattleDisplayUnit unit)
        {
            if (unit != null && unit.EnemyType == "首领")
            {
                return new Color(1f, 0.86f, 0.30f, 1f);
            }

            if (unit != null && unit.EnemyType == "精英")
            {
                return new Color(0.82f, 0.70f, 1f, 1f);
            }

            return new Color(0.96f, 0.75f, 0.34f, 1f);
        }

        private RectTransform BuildPlaneStatusBar(RectTransform parent)
        {
            var bar = CreateContainer(parent, "PlaneStatusBar");
            bar.anchorMin = new Vector2(0.28f, 0.62f);
            bar.anchorMax = new Vector2(0.96f, 0.98f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return bar;
        }

        private RectTransform BuildPlaneStatusBarBelow(RectTransform parent)
        {
            var bar = CreateContainer(parent, "PlaneStatusBar");
            bar.anchorMin = new Vector2(0.26f, 0.02f);
            bar.anchorMax = new Vector2(0.96f, 0.19f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return bar;
        }

        private void BuildPlaneHpBars(
            RectTransform parent,
            BattleDisplayUnit unit,
            out RectTransform fill,
            out RectTransform delayFill,
            out Text hpText,
            out RectTransform actionGaugeFill)
        {
            var hpBack = CreatePanel(parent, "PlaneHpBack", new Color(0.035f, 0.025f, 0.018f, 0.92f));
            hpBack.anchorMin = new Vector2(0.23f, 0.35f);
            hpBack.anchorMax = new Vector2(0.96f, 0.53f);
            hpBack.offsetMin = Vector2.zero;
            hpBack.offsetMax = Vector2.zero;
            var hpOutline = hpBack.gameObject.AddComponent<Outline>();
            hpOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            hpOutline.effectDistance = new Vector2(2f, -2f);
            hpBack.anchoredPosition = Vector2.zero;

            delayFill = CreatePanel(hpBack, "PlaneHpDelay", new Color(0.9f, 0.62f, 0.20f, 1f));
            Stretch(delayFill);
            delayFill.anchorMax = new Vector2(Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp)), 1f);

            fill = CreatePanel(hpBack, "PlaneHpFill", new Color(0.24f, 0.88f, 0.30f, 1f));
            Stretch(fill);
            fill.anchorMax = new Vector2(Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp)), 1f);

            hpText = AddText(hpBack, unit.CurrentHp + "/" + unit.MaxHp, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(hpText.rectTransform);

            var gaugeBack = CreatePanel(parent, "PlaneGaugeBack", new Color(0.02f, 0.018f, 0.014f, 0.9f));
            gaugeBack.anchorMin = new Vector2(0.23f, 0.21f);
            gaugeBack.anchorMax = new Vector2(0.96f, 0.31f);
            gaugeBack.offsetMin = Vector2.zero;
            gaugeBack.offsetMax = Vector2.zero;
            gaugeBack.anchoredPosition = Vector2.zero;

            actionGaugeFill = CreatePanel(gaugeBack, "PlaneGaugeFill", new Color(1f, 0.78f, 0.18f, 1f));
            Stretch(actionGaugeFill);
            actionGaugeFill.anchorMax = new Vector2(Mathf.Clamp01(unit.ActionGaugeRatio), 1f);
        }

        private void BuildBattleSide(RectTransform parent, BattleSide side)
        {
            var gridRoot = CreateContainer(parent, side == BattleSide.Enemy ? "EnemyBattleGrid" : "PlayerBattleGrid");
            Stretch(gridRoot);
            AddBattleStyleUnitGrid(gridRoot, BattleStyleUnitGridMode.Board);

            var units = GetDisplayUnits(side);
            var rows = side == BattleSide.Enemy ? EnemyBattleRows : PlayerBattleRows;
            foreach (var row in rows)
            {
                for (var column = 1; column <= 3; column++)
                {
                    BuildBattleUnitCard(gridRoot, FindDisplayUnit(units, side, row, column) ?? new BattleDisplayUnit
                    {
                        UnitId = side + "_empty_" + row + "_" + column,
                        Side = side,
                        Row = row,
                        Column = column,
                        MaxHp = 1,
                        CurrentHp = 0,
                        Empty = true,
                    });
                }
            }
        }

        private static BattleDisplayUnit FindDisplayUnit(List<BattleDisplayUnit> units, BattleSide side, string row, int column)
        {
            foreach (var unit in units)
            {
                if (unit.Side == side && unit.Row == row && unit.Column == column)
                {
                    return unit;
                }
            }

            return null;
        }

        private List<BattleDisplayUnit> GetDisplayUnits(BattleSide side)
        {
            var units = new List<BattleDisplayUnit>();
            if (activeBattle != null && activeBattle.Battle != null)
            {
                foreach (var snapshot in activeBattle.Battle.InitialUnits)
                {
                    if (snapshot.Side != side)
                    {
                        continue;
                    }

                    var enemyType = string.IsNullOrWhiteSpace(snapshot.EnemyType) ? FindBattleUnitEnemyType(snapshot.UnitId, side) : snapshot.EnemyType;
                    units.Add(new BattleDisplayUnit
                    {
                        UnitId = snapshot.UnitId,
                        Side = snapshot.Side,
                        Row = snapshot.Row,
                        Column = snapshot.Column,
                        Name = ShortBattleUnitName(snapshot.UnitId, side),
                        Level = FindBattleUnitLevel(snapshot.UnitId, side),
                        Quality = ResolveDisplayQuality(side, enemyType, FindBattleUnitQuality(snapshot.UnitId, side)),
                        EnemyType = enemyType,
                        MaxHp = snapshot.MaxHp,
                        CurrentHp = battleCurrentHpByUnitId.TryGetValue(snapshot.UnitId, out var currentHp) ? currentHp : snapshot.CurrentHp,
                        ActionGaugeRatio = battleActionGaugeByUnitId.TryGetValue(snapshot.UnitId, out var gaugeRatio) ? gaugeRatio : snapshot.ActionGaugeRatio,
                        Atk = snapshot.Atk,
                        Spd = snapshot.Spd,
                        Element = ResolveBattleUnitElement(snapshot.UnitId, side),
                        Profession = ResolveBattleUnitProfession(snapshot.UnitId, side),
                        PortraitId = ResolveBattleUnitPortraitId(snapshot.UnitId, side),
                    });
                }
            }
            else if (side == BattleSide.Player)
            {
                foreach (var character in runtime.State.Characters)
                {
                    if (character.TeamSlot <= 0)
                    {
                        continue;
                    }

                    var finalStats = CalculateDisplayedFinalStats(character);
                    var currentHp = ResolveCarryoverDisplayHp(character.InstanceId, finalStats.Hp);
                    units.Add(new BattleDisplayUnit
                    {
                        UnitId = character.InstanceId,
                        Side = BattleSide.Player,
                        Row = character.Row,
                        Column = character.Column,
                        Name = ShortCharacterName(character),
                        Level = character.Level,
                        Quality = character.Quality.ToString(),
                        EnemyType = "",
                        MaxHp = Math.Max(1, finalStats.Hp),
                        CurrentHp = currentHp,
                        ActionGaugeRatio = 0f,
                        Atk = finalStats.Atk,
                        Spd = finalStats.Spd,
                        Element = ResolveCharacterElement(character),
                        Profession = ResolveCharacterProfession(character),
                        PortraitId = ResolveCharacterPortraitId(character),
                    });
                }
            }

            return units;
        }

        private int ResolveCarryoverDisplayHp(string characterInstanceId, int characterMaxHp)
        {
            var maxHp = Math.Max(1, characterMaxHp);
            if (runtime == null
                || runtime.State == null
                || runtime.State.BattleCarryovers == null
                || string.IsNullOrWhiteSpace(characterInstanceId))
            {
                return maxHp;
            }

            foreach (var carryover in runtime.State.BattleCarryovers)
            {
                if (carryover == null || carryover.CharacterInstanceId != characterInstanceId)
                {
                    continue;
                }

                return Mathf.Clamp(carryover.CurrentHp, 0, maxHp);
            }

            return maxHp;
        }

        private void BuildBattleUnitCard(RectTransform parent, BattleDisplayUnit unit)
        {
            if (unit.Empty)
            {
                var placeholder = CreateContainer(parent, unit.UnitId);
                SetLayout(placeholder, -1f, -1f, 1f, 1f);
                return;
            }

            if (unit.CurrentHp <= 0 && !HasStayOnFieldAfterDeathSkill(unit.UnitId, unit.Side))
            {
                var placeholder = CreateContainer(parent, unit.UnitId + "_dead");
                SetLayout(placeholder, -1f, -1f, 1f, 1f);
                return;
            }

            var cardColor = unit.Side == BattleSide.Player ? CardColor : new Color(0.28f, 0.12f, 0.12f, 1f);
            BuildBattleUnitCardFrame(parent, unit, cardColor, delegate
            {
                var character = FindBattleUnit(unit.UnitId, unit.Side);
                if (character != null)
                {
                    ShowCharacterDetail(character);
                }
            }, false, true, true);
        }

        private RectTransform BuildBattleUnitCardFrame(
            RectTransform parent,
            BattleDisplayUnit unit,
            Color cardColor,
            UnityEngine.Events.UnityAction onClick,
            bool stretch,
            bool registerBattleView,
            bool showStatusBar)
        {
            var card = CreatePanel(parent, unit.UnitId, TransparentColor);
            UseCenterScalePivot(card);
            if (stretch)
            {
                Stretch(card);
            }
            else
            {
                SetLayout(card, -1f, -1f, 1f, 1f);
            }

            if (onClick != null)
            {
                AddCardButton(card, onClick);
            }

            var visualRoot = CreateContainer(card, "CardVisual");
            Stretch(visualRoot);
            UseCenterScalePivot(visualRoot);

            BuildBattleUnitQualityBorder(visualRoot, unit);
            var body = BuildBattleUnitCardBody(visualRoot, cardColor);
            BuildBattleUnitPortrait(body, unit);
            var statusBar = showStatusBar ? BuildBattleStatusBar(body) : null;
            BuildBattleUnitTopStatusRow(body, unit, out var fill, out var delayFill, out var hpText, out var actionGaugeFill);
            if (registerBattleView)
            {
                battleUnitViews[unit.UnitId] = new BattleUnitView
                {
                    Root = card,
                    AnimationRoot = visualRoot,
                    Body = body,
                    RootImage = body.GetComponent<Image>(),
                    BaseColor = cardColor,
                    Side = unit.Side,
                    Row = unit.Row,
                    IsBattlePawn = false,
                    RestingAnimationPosition = visualRoot.anchoredPosition,
                    RestingAnimationScale = Vector3.one,
                    StatusBar = statusBar,
                    Fill = fill,
                    DelayFill = delayFill,
                    ActionGaugeFill = actionGaugeFill,
                    HpText = hpText,
                    MaxHp = unit.MaxHp,
                    CurrentHp = unit.CurrentHp,
                };
            }

            return card;
        }

        private RectTransform BuildBattleUnitCardBody(RectTransform parent, Color cardColor)
        {
            var body = CreatePanel(parent, "CardBody", cardColor);
            UseCenterScalePivot(body);
            ApplyBattleCardShape(body, cardColor);
            Stretch(body);
            return body;
        }

        private void ApplyBattleCardShape(RectTransform card, Color color)
        {
            var image = card.GetComponent<Image>();
            if (image == null)
            {
                return;
            }

            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        private void BuildBattleUnitPortrait(RectTransform portraitModule, BattleDisplayUnit unit)
        {
            var portrait = LoadCardPortrait(unit.PortraitId);
            if (portrait == null)
            {
                return;
            }

            var portraitMask = CreatePanel(portraitModule, "CardPortraitMask", Color.white);
            Stretch(portraitMask);
            var maskImage = portraitMask.GetComponent<Image>();
            maskImage.sprite = GetBattleCardShapeSprite();
            maskImage.type = Image.Type.Sliced;
            var mask = portraitMask.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var imageObject = new GameObject("CardPortrait", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(portraitMask, false);
            var rect = imageObject.GetComponent<RectTransform>();
            Stretch(rect);
            var image = imageObject.GetComponent<Image>();
            image.sprite = portrait;
            image.preserveAspect = false;
            image.color = Color.white;
            var fitter = imageObject.AddComponent<CardPortraitCoverFitter>();
            fitter.Image = image;
            fitter.FitInside = false;
            fitter.TopAligned = true;

            var shade = CreatePanel(portraitMask, "PortraitShade", new Color(0f, 0f, 0f, 0.20f));
            Stretch(shade);
        }

        private Sprite LoadCardPortrait(string portraitId)
        {
            if (string.IsNullOrWhiteSpace(portraitId))
            {
                return null;
            }

            if (cardPortraits.TryGetValue(portraitId, out var cached))
            {
                return cached;
            }

            var texture = Resources.Load<Texture2D>("CardPortrait/" + portraitId);
            if (texture == null)
            {
                return null;
            }

            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            cardPortraits[portraitId] = sprite;
            return sprite;
        }

        private Sprite GetBattleCardShapeSprite()
        {
            if (battleCardShapeSprite == null)
            {
                battleCardShapeSprite = CreateRoundedRectSprite(64, 10);
            }

            return battleCardShapeSprite;
        }

        private Sprite GetBattleCardBorderSprite()
        {
            if (battleCardBorderSprite == null)
            {
                battleCardBorderSprite = CreateRoundedRectBorderSprite(64, 10, 4);
            }

            return battleCardBorderSprite;
        }

        private Sprite GetBattleCardInnerBorderSprite()
        {
            if (battleCardInnerBorderSprite == null)
            {
                battleCardInnerBorderSprite = CreateRoundedRectBorderSprite(64, 10, 3);
            }

            return battleCardInnerBorderSprite;
        }

        private Sprite GetHitExplosionCircleSprite()
        {
            if (hitExplosionCircleSprite == null)
            {
                hitExplosionCircleSprite = CreateCircleBorderSprite(64, 5);
            }

            return hitExplosionCircleSprite;
        }

        private Sprite GetHealCrossSprite()
        {
            if (healCrossSprite == null)
            {
                healCrossSprite = CreateCrossSprite(32, 8);
            }

            return healCrossSprite;
        }

        private Sprite GetBuffDiamondSprite()
        {
            if (buffDiamondSprite == null)
            {
                buffDiamondSprite = CreateDiamondSprite(32);
            }

            return buffDiamondSprite;
        }

        private Sprite GetDebuffMarkSprite()
        {
            if (debuffMarkSprite == null)
            {
                debuffMarkSprite = CreateXSprite(32, 6);
            }

            return debuffMarkSprite;
        }

        private Sprite GetReviveHeartSprite()
        {
            if (reviveHeartSprite == null)
            {
                reviveHeartSprite = CreateHeartSprite(32);
            }

            return reviveHeartSprite;
        }

        private static Sprite CreateRoundedRectSprite(int size, int radius)
        {
            var texture = new Texture2D(size, size);
            var innerMax = size - 1 - radius;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var cx = x < radius ? radius : x > innerMax ? innerMax : x;
                    var cy = y < radius ? radius : y > innerMax ? innerMax : y;
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    texture.SetPixel(x, y, distance <= radius ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateRoundedRectBorderSprite(int size, int radius, int thickness)
        {
            var texture = new Texture2D(size, size);
            var innerSize = size - thickness * 2;
            var innerRadius = Math.Max(0, radius - thickness);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var outer = IsInsideRoundedRect(x, y, size, radius);
                    var inner = x >= thickness
                        && y >= thickness
                        && x < size - thickness
                        && y < size - thickness
                        && IsInsideRoundedRect(x - thickness, y - thickness, innerSize, innerRadius);
                    texture.SetPixel(x, y, outer && !inner ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateCircleBorderSprite(int size, int thickness)
        {
            var texture = new Texture2D(size, size);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var outerRadius = size * 0.5f - 1f;
            var innerRadius = Mathf.Max(0f, outerRadius - thickness);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    texture.SetPixel(x, y, distance <= outerRadius && distance >= innerRadius ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateCrossSprite(int size, int thickness)
        {
            var texture = new Texture2D(size, size);
            var center = size / 2;
            var halfThickness = Mathf.Max(1, thickness / 2);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var horizontal = Math.Abs(y - center) <= halfThickness && x >= 4 && x < size - 4;
                    var vertical = Math.Abs(x - center) <= halfThickness && y >= 4 && y < size - 4;
                    texture.SetPixel(x, y, horizontal || vertical ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateDiamondSprite(int size)
        {
            var texture = new Texture2D(size, size);
            var center = (size - 1) * 0.5f;
            var radius = size * 0.42f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Math.Abs(x - center) + Math.Abs(y - center);
                    texture.SetPixel(x, y, distance <= radius ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateXSprite(int size, int thickness)
        {
            var texture = new Texture2D(size, size);
            var halfThickness = Mathf.Max(1, thickness / 2);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var main = Math.Abs(x - y) <= halfThickness;
                    var cross = Math.Abs(x + y - (size - 1)) <= halfThickness;
                    var inside = x >= 5 && y >= 5 && x < size - 5 && y < size - 5;
                    texture.SetPixel(x, y, inside && (main || cross) ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateHeartSprite(int size)
        {
            var texture = new Texture2D(size, size);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.56f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var nx = (x - center.x) / (size * 0.45f);
                    var ny = (center.y - y) / (size * 0.45f);
                    var a = nx * nx + ny * ny - 0.3f;
                    var heart = a * a * a - nx * nx * ny * ny * ny <= 0f;
                    texture.SetPixel(x, y, heart ? Color.white : Color.clear);
                }
            }

            texture.filterMode = FilterMode.Point;
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static bool IsInsideRoundedRect(int x, int y, int size, int radius)
        {
            var innerMax = size - 1 - radius;
            var cx = x < radius ? radius : x > innerMax ? innerMax : x;
            var cy = y < radius ? radius : y > innerMax ? innerMax : y;
            return Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) <= radius;
        }

        private void BuildBattleUnitQualityBorder(RectTransform card, BattleDisplayUnit unit)
        {
            var outer = CreatePanel(card, "CardOuterShadowBorder", new Color(0.018f, 0.012f, 0.008f, 1f));
            Stretch(outer);
            SetOffset(outer, -BattleCardQualityBorderOutset - 2f, -BattleCardQualityBorderOutset - 2f, BattleCardQualityBorderOutset + 2f, BattleCardQualityBorderOutset + 2f);
            var outerImage = outer.GetComponent<Image>();
            outerImage.sprite = GetBattleCardBorderSprite();
            outerImage.type = Image.Type.Sliced;
            outerImage.raycastTarget = false;

            var color = QualityIconColor(unit.Quality);
            var glowColor = color;
            glowColor.a = 0.14f;
            var glow = CreatePanel(card, "QualityOuterGlow", glowColor);
            Stretch(glow);
            SetOffset(glow, -BattleCardQualityBorderOutset - 3f, -BattleCardQualityBorderOutset - 3f, BattleCardQualityBorderOutset + 3f, BattleCardQualityBorderOutset + 3f);
            var glowImage = glow.GetComponent<Image>();
            glowImage.sprite = GetBattleCardBorderSprite();
            glowImage.type = Image.Type.Sliced;
            glowImage.raycastTarget = false;

            color.a = 0.70f;
            var border = CreatePanel(card, "QualityRoundedBorder", color);
            Stretch(border);
            SetOffset(border, -BattleCardQualityBorderOutset, -BattleCardQualityBorderOutset, BattleCardQualityBorderOutset, BattleCardQualityBorderOutset);
            var image = border.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;

            var darkRim = CreatePanel(card, "CardDarkInnerRim", new Color(0.02f, 0.014f, 0.01f, 0.55f));
            Stretch(darkRim);
            SetOffset(darkRim, -BattleCardQualityBorderOutset * 0.5f, -BattleCardQualityBorderOutset * 0.5f, BattleCardQualityBorderOutset * 0.5f, BattleCardQualityBorderOutset * 0.5f);
            var darkRimImage = darkRim.GetComponent<Image>();
            darkRimImage.sprite = GetBattleCardInnerBorderSprite();
            darkRimImage.type = Image.Type.Sliced;
            darkRimImage.raycastTarget = false;

            var inner = CreatePanel(card, "CardInnerShadowBorder", new Color(1f, 0.88f, 0.58f, 0.12f));
            Stretch(inner);
            SetOffset(inner, -1f, -1f, 1f, 1f);
            var innerImage = inner.GetComponent<Image>();
            innerImage.sprite = GetBattleCardInnerBorderSprite();
            innerImage.type = Image.Type.Sliced;
            innerImage.raycastTarget = false;
        }

        private void BuildBattleUnitTopStatusRow(RectTransform parent, BattleDisplayUnit unit, out RectTransform fill, out RectTransform delayFill, out Text hpText, out RectTransform actionGaugeFill)
        {
            var row = CreatePanel(parent, "TopStatusHpRow", new Color(0.04f, 0.03f, 0.02f, 0.72f));
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(0f, -BattleCardHpBarHeight);
            row.offsetMax = Vector2.zero;
            ApplyBattleCardShape(row, new Color(0.04f, 0.03f, 0.02f, 0.72f));

            var initialRatio = Mathf.Clamp01(unit.CurrentHp / (float)Math.Max(1, unit.MaxHp));
            var delayObject = new GameObject("DelayFill", typeof(RectTransform), typeof(Image));
            delayObject.transform.SetParent(row, false);
            delayFill = delayObject.GetComponent<RectTransform>();
            delayFill.anchorMin = new Vector2(0f, 0f);
            delayFill.anchorMax = new Vector2(initialRatio, 1f);
            delayFill.offsetMin = Vector2.zero;
            delayFill.offsetMax = Vector2.zero;
            var delayImage = delayObject.GetComponent<Image>();
            delayImage.sprite = GetBattleCardShapeSprite();
            delayImage.type = Image.Type.Sliced;
            delayImage.color = new Color(0.96f, 0.58f, 0.34f, 0.58f);

            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(row, false);
            fill = fillObject.GetComponent<RectTransform>();
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(initialRatio, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImage = fillObject.GetComponent<Image>();
            fillImage.sprite = GetBattleCardShapeSprite();
            fillImage.type = Image.Type.Sliced;
            fillImage.color = new Color(0.74f, 0.18f, 0.16f, 0.68f);

            BuildBattleCardTopText(row, unit);
            var gaugeRow = CreatePanel(parent, "ActionGaugeRow", new Color(0.035f, 0.028f, 0.018f, 0.78f));
            gaugeRow.anchorMin = new Vector2(0f, 1f);
            gaugeRow.anchorMax = new Vector2(1f, 1f);
            gaugeRow.pivot = new Vector2(0.5f, 1f);
            gaugeRow.offsetMin = new Vector2(0f, -BattleCardHpBarHeight - BattleCardActionGaugeHeight);
            gaugeRow.offsetMax = new Vector2(0f, -BattleCardHpBarHeight);

            var actionGaugeObject = new GameObject("ActionGaugeFill", typeof(RectTransform), typeof(Image));
            actionGaugeObject.transform.SetParent(gaugeRow, false);
            actionGaugeFill = actionGaugeObject.GetComponent<RectTransform>();
            actionGaugeFill.anchorMin = new Vector2(0f, 0f);
            actionGaugeFill.anchorMax = new Vector2(Mathf.Clamp01(unit.ActionGaugeRatio), 1f);
            actionGaugeFill.offsetMin = Vector2.zero;
            actionGaugeFill.offsetMax = Vector2.zero;
            var actionGaugeImage = actionGaugeObject.GetComponent<Image>();
            actionGaugeImage.color = new Color(1f, 0.82f, 0.16f, 0.92f);
            hpText = null;
        }

        private void BuildBattleCardTopText(RectTransform parent, BattleDisplayUnit unit)
        {
            var level = AddCompactText(parent, "Lv." + unit.Level, 18, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            level.rectTransform.anchorMin = new Vector2(0f, 0f);
            level.rectTransform.anchorMax = new Vector2(0f, 1f);
            level.rectTransform.offsetMin = new Vector2(8f, 0f);
            level.rectTransform.offsetMax = new Vector2(76f, 0f);
            AddTextOutline(level);

            var name = AddCompactText(parent, unit.Name, 18, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            name.rectTransform.anchorMin = new Vector2(0f, 0f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.offsetMin = new Vector2(72f, 0f);
            name.rectTransform.offsetMax = new Vector2(-62f, 0f);
            AddTextOutline(name);

            var icon = AddIconImage(parent, RoleIconKey(unit.Element, unit.Profession), 40f);
            if (icon == null)
            {
                return;
            }

            icon.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            icon.rectTransform.pivot = new Vector2(1f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(-4f, 0f);
        }

        private void BuildBattleUnitTitleRow(RectTransform parent, BattleDisplayUnit unit, int rowIndex)
        {
            var row = CreateContainer(parent, "TitleRow");
            SetBattleCardRow(row, rowIndex);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;

            var levelText = AddText(row, "Lv." + unit.Level, 32, FontStyle.Bold, AccentColor, TextAnchor.MiddleRight);
            SetLayout(levelText.rectTransform, 90f, BattleCardBadgeHeight, 0f, 0f);
            var nameText = AddText(row, unit.Name, 32, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(nameText.rectTransform, -1f, BattleCardBadgeHeight, 1f, 0f);
        }

        private void BuildBattleUnitTagBadges(RectTransform parent, BattleDisplayUnit unit, int rowIndex)
        {
            var row = CreateContainer(parent, "TagBadges");
            SetBattleCardRow(row, rowIndex);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;

            if (unit.Side == BattleSide.Enemy)
            {
                BuildBattleUnitTextBadge(row, string.IsNullOrWhiteSpace(unit.EnemyType) ? "小怪" : unit.EnemyType);
            }
            else
            {
                BuildBattleUnitIconBadge(row, QualityIconKey(unit.Quality), BattleCardQualityBadgeWidth, BattleCardBadgeHeight, BattleCardQualityIconWidth, BattleCardQualityIconHeight);
            }
            BuildBattleUnitRoleTagBadge(row, unit.Element, unit.Profession);
        }

        private void BuildBattleUnitStatBadges(RectTransform parent, BattleDisplayUnit unit, int rowIndex)
        {
            var row = CreateContainer(parent, "StatBadges");
            SetBattleCardRow(row, rowIndex);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;

            BuildBattleUnitStatBadge(row, "stat_atk", unit.Atk.ToString());
            BuildBattleUnitStatBadge(row, "stat_spd", unit.Spd.ToString());
        }

        private void BuildBattleUnitIconBadge(RectTransform parent, string iconKey)
        {
            BuildBattleUnitIconBadge(parent, iconKey, 34f, BattleCardBadgeHeight, BattleCardIconSize);
        }

        private void BuildBattleUnitTextBadge(RectTransform parent, string value)
        {
            BuildBattleUnitTextBadge(parent, value, AccentColor);
        }

        private void BuildBattleUnitTextBadge(RectTransform parent, string value, Color textColor)
        {
            var badge = CreatePanel(parent, "TextBadge", new Color(0.11f, 0.09f, 0.07f, 1f));
            SetFixedLayout(badge, BattleCardQualityBadgeWidth, BattleCardBadgeHeight);
            AddText(badge, value, 28, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
        }

        private void BuildBattleUnitRoleTagBadge(RectTransform parent, string element, string profession)
        {
            BuildBattleUnitRoleTagBadge(parent, element, profession, BattleCardElementBadgeWidth, BattleCardBadgeHeight, 52f);
        }

        private void BuildBattleUnitRoleTagBadge(RectTransform parent, string element, string profession, float width, float height, float iconSize)
        {
            var badge = CreatePanel(parent, "RoleTagBadge", new Color(0.11f, 0.09f, 0.07f, 1f));
            SetFixedLayout(badge, width, height);
            AddIconImage(badge, RoleIconKey(element, profession), iconSize);
        }

        private void BuildBattleUnitIconBadge(RectTransform parent, string iconKey, float width, float height, float iconSize)
        {
            BuildBattleUnitIconBadge(parent, iconKey, width, height, iconSize, iconSize);
        }

        private void BuildBattleUnitIconBadge(RectTransform parent, string iconKey, float width, float height, float iconWidth, float iconHeight)
        {
            var badge = CreatePanel(parent, "IconBadge", new Color(0.11f, 0.09f, 0.07f, 1f));
            SetFixedLayout(badge, width, height);
            var layout = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(2, 2, 2, 2);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            AddIconImage(badge, iconKey, iconWidth, iconHeight);
        }

        private void BuildBattleUnitStatBadge(RectTransform parent, string iconKey, string value)
        {
            var badge = CreatePanel(parent, "StatBadge", new Color(0.11f, 0.09f, 0.07f, 1f));
            SetFixedLayout(badge, BattleCardStatBadgeWidth, BattleCardBadgeHeight);
            var layout = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(3, 3, 2, 2);
            layout.spacing = 3f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;

            AddIconImage(badge, iconKey, BattleCardIconSize);
            var valueText = AddText(badge, value, 30, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(valueText.rectTransform, -1f, BattleCardBadgeHeight, 1f, 0f);
        }

        private static void SetBattleCardRow(RectTransform row, int rowIndex)
        {
            const float rowRatio = 0.25f;
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMin = new Vector2(0f, 1f - (rowIndex + 1) * rowRatio);
            row.anchorMax = new Vector2(1f, 1f - rowIndex * rowRatio);
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(6f, 1f);
            row.offsetMax = new Vector2(-6f, -1f);
        }

        private static void SetBattleCardContent(RectTransform content)
        {
            Stretch(content);
            SetOffset(content, 6f, 6f, -6f, -6f);
        }

        private void BuildTeamPanel(RectTransform parent)
        {
            BuildTeamPresetPanel(parent);

            var formationSection = CreateTeamSection(parent, "FormationSection", TeamFormationSectionHeight, 0f);
            AddPlainSectionHeader(formationSection, "阵型");
            var board = CreatePanel(formationSection, "FormationBattlefield", new Color(0.075f, 0.052f, 0.034f, 0.96f));
            SetLayout(board, -1f, -1f, 1f, 1f);
            BuildTeamBattlefieldBoard(board);

            var standbySection = CreateTeamSection(parent, "StandbySection", TeamStandbySectionHeight, 0f);
            AddPlainSectionHeader(standbySection, "待选角色");
            var standbyCharacters = new List<CharacterInstance>();
            foreach (var character in runtime.State.Characters)
            {
                if (character.TeamSlot > 0)
                {
                    continue;
                }

                standbyCharacters.Add(character);
            }

            if (standbyCharacters.Count == 0)
            {
                BuildEmptyCard(standbySection, "暂无待选角色", "", "team", 220f);
                return;
            }

            var standbyBoard = CreateTeamStandbyScroll(standbySection, "StandbyCharacterRow", standbyCharacters.Count);
            foreach (var character in standbyCharacters)
            {
                BuildCharacterCard(standbyBoard, character);
            }
        }

        private void BuildTeamPresetPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "TeamPresetPanel", PanelColor);
            SetLayout(panel, -1f, 164f, 1f, 0f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            AddText(panel, "玩法队伍", 26, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);

            var tabs = CreateContainer(panel, "TeamPresetTabs");
            SetLayout(tabs, -1f, 48f, 1f, 0f);
            var tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 6f;
            tabLayout.childControlHeight = true;
            tabLayout.childControlWidth = true;
            tabLayout.childForceExpandWidth = true;

            foreach (var option in GetTeamPresetOptions())
            {
                var presetId = option.Item1;
                var selected = selectedTeamPresetId == presetId;
                CreateCompactTextButton(tabs, option.Item2, -1f, 46f, selected ? AccentColor : CardColor, delegate
                {
                    selectedTeamPresetId = presetId;
                    RefreshAll();
                });
            }

            var actions = CreateContainer(panel, "TeamPresetActions");
            SetLayout(actions, -1f, 52f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlHeight = true;
            actionLayout.childControlWidth = true;
            actionLayout.childForceExpandWidth = true;

            if (selectedTeamPresetId == "team_main")
            {
                AddText(actions, "主线使用当前阵型；副本和属性塔可保存独立队伍。", 21, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
                return;
            }

            var presetTeam = runtime.GetTeamPreset(selectedTeamPresetId);
            AddText(actions, "当前预设 " + presetTeam.Count + "/5", 21, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            CreateCompactTextButton(actions, "保存当前阵型", -1f, 50f, AccentColor, SaveSelectedTeamPreset);
            CreateCompactTextButton(actions, "解除队伍", -1f, 50f, CardColor, ClearSelectedTeamPreset);
        }

        private List<Tuple<string, string>> GetTeamPresetOptions()
        {
            return new List<Tuple<string, string>>
            {
                new Tuple<string, string>("team_main", "主线"),
                new Tuple<string, string>("team_dungeon_rock", "古岩"),
                new Tuple<string, string>("team_dungeon_crimson", "赤焰"),
                new Tuple<string, string>("team_dungeon_soul", "冥魂"),
                new Tuple<string, string>("team_tower_water", "水塔"),
                new Tuple<string, string>("team_tower_fire", "火塔"),
                new Tuple<string, string>("team_tower_wind", "风塔"),
            };
        }

        private void SaveSelectedTeamPreset()
        {
            var slots = new List<TeamPresetSlotState>();
            foreach (var character in runtime.State.Characters)
            {
                if (character == null || character.TeamSlot <= 0)
                {
                    continue;
                }

                slots.Add(new TeamPresetSlotState
                {
                    CharacterInstanceId = character.InstanceId,
                    TeamSlot = character.TeamSlot,
                    Row = character.Row,
                    Column = character.Column,
                });
            }

            var result = runtime.SaveTeamPreset(selectedTeamPresetId, slots);
            AddLog(result.Success ? "已保存玩法队伍" : "保存失败：" + result.Reason);
            if (result.Success)
            {
                SaveGameSilently();
            }

            RefreshAll();
        }

        private void ClearSelectedTeamPreset()
        {
            var result = runtime.ClearTeamPreset(selectedTeamPresetId);
            AddLog(result.Success ? "已解除玩法队伍" : "解除失败：" + result.Reason);
            if (result.Success)
            {
                SaveGameSilently();
            }

            RefreshAll();
        }

        private RectTransform CreateTeamSection(RectTransform parent, string name, float preferredHeight, float flexibleHeight)
        {
            var section = CreatePanel(parent, name, TransparentColor);
            SetLayout(section, -1f, preferredHeight, 1f, flexibleHeight);
            var layout = section.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return section;
        }

        private void BuildCharacterSlot(RectTransform parent, string row, int column, CharacterInstance character)
        {
            var slot = CreatePanel(parent, "FormationSlot", TransparentColor);
            var anchor = TeamBattlefieldSlotAnchor(row, column);
            slot.anchorMin = anchor;
            slot.anchorMax = anchor;
            slot.pivot = new Vector2(0.5f, 0.5f);
            slot.sizeDelta = new Vector2(TeamBattlefieldPawnWidth, TeamBattlefieldPawnHeight);
            slot.anchoredPosition = new Vector2(0f, TeamBattlefieldPawnVerticalOffset);
            AddTeamSlotDropTarget(slot, row, column);

            BuildTeamFormationSlotPad(slot, row, column, character == null);
            if (character == null)
            {
                BuildTeamEmptyFormationHint(slot, row, column);
                return;
            }

            var unit = BuildCharacterDisplayUnit(character);
            BuildTeamFormationPawn(slot, unit, character, row, column);
        }

        private void BuildCharacterCard(RectTransform parent, CharacterInstance character)
        {
            var unit = BuildCharacterDisplayUnit(character);
            var card = BuildCharacterDisplayCard(parent, unit, delegate { ShowCharacterDetail(character); }, false, CharacterCardProfile.TeamStandby);
            SetFixedLayout(card, TeamStandbyCardWidth, TeamStandbyCardHeight);
            AddTeamDragSource(card, character.InstanceId);
        }

        private void BuildTeamBattlefieldBoard(RectTransform board)
        {
            BuildTeamBattlefieldBackdrop(board);
            foreach (var row in PlayerBattleRows)
            {
                for (var column = 1; column <= 3; column++)
                {
                    BuildCharacterSlot(board, row, column, FindDeployedCharacter(row, column));
                }
            }
        }

        private void BuildTeamBattlefieldBackdrop(RectTransform parent)
        {
            BuildTeamBattlefieldBand(parent, "BackRowBand", TeamBattlefieldBackRowAnchorX, new Color(0.18f, 0.13f, 0.08f, 0.54f));
            BuildTeamBattlefieldBand(parent, "FrontRowBand", TeamBattlefieldFrontRowAnchorX, new Color(0.24f, 0.17f, 0.09f, 0.64f));
            for (var column = 1; column <= 3; column++)
            {
                var lane = CreatePanel(parent, "BattlefieldLane", new Color(1f, 0.84f, 0.42f, 0.08f));
                lane.anchorMin = new Vector2(0.07f, TeamBattlefieldLaneAnchorY(column) - 0.01f);
                lane.anchorMax = new Vector2(0.93f, TeamBattlefieldLaneAnchorY(column) + 0.01f);
                lane.offsetMin = Vector2.zero;
                lane.offsetMax = Vector2.zero;
                lane.GetComponent<Image>().raycastTarget = false;
            }

            var label = AddText(parent, "后排          前排", 24, FontStyle.Bold, MutedTextColor, TextAnchor.UpperCenter);
            label.raycastTarget = false;
            label.rectTransform.anchorMin = new Vector2(0.08f, 0.93f);
            label.rectTransform.anchorMax = new Vector2(0.92f, 0.99f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildTeamBattlefieldBand(RectTransform parent, string name, float anchorX, Color color)
        {
            var band = CreatePanel(parent, name, color);
            band.anchorMin = new Vector2(anchorX - 0.18f, 0.06f);
            band.anchorMax = new Vector2(anchorX + 0.18f, 0.91f);
            band.offsetMin = Vector2.zero;
            band.offsetMax = Vector2.zero;
            band.GetComponent<Image>().raycastTarget = false;
        }

        private static Vector2 TeamBattlefieldSlotAnchor(string row, int column)
        {
            return new Vector2(row == "Front" ? TeamBattlefieldFrontRowAnchorX : TeamBattlefieldBackRowAnchorX, TeamBattlefieldLaneAnchorY(column));
        }

        private static float TeamBattlefieldLaneAnchorY(int column)
        {
            return column == 1 ? 0.76f : column == 2 ? 0.50f : 0.24f;
        }

        private void BuildTeamFormationSlotPad(RectTransform parent, string row, int column, bool empty)
        {
            var pad = CreatePanel(parent, "FormationSlotPad", empty ? new Color(0.15f, 0.11f, 0.07f, 0.72f) : new Color(0.22f, 0.15f, 0.08f, 0.72f));
            pad.anchorMin = new Vector2(0.12f, 0.03f);
            pad.anchorMax = new Vector2(0.88f, 0.24f);
            pad.offsetMin = Vector2.zero;
            pad.offsetMax = Vector2.zero;
            AddTeamSlotDropTarget(pad, row, column);
            var image = pad.GetComponent<Image>();
            image.sprite = CreateCircleSprite(image.color, new Color(0.36f, 0.24f, 0.11f, empty ? 0.62f : 0.86f));
            image.raycastTarget = true;
        }

        private void BuildTeamEmptyFormationHint(RectTransform parent, string row, int column)
        {
            var hint = CreatePanel(parent, "FormationEmptyHint", new Color(0f, 0f, 0f, 0.16f));
            hint.anchorMin = new Vector2(0.18f, 0.22f);
            hint.anchorMax = new Vector2(0.82f, 0.58f);
            hint.offsetMin = Vector2.zero;
            hint.offsetMax = Vector2.zero;
            AddTeamSlotDropTarget(hint, row, column);
            var text = AddText(hint, "拖入", 22, FontStyle.Bold, MutedTextColor, TextAnchor.MiddleCenter);
            text.raycastTarget = false;
        }

        private void BuildTeamFormationPawn(RectTransform parent, BattleDisplayUnit unit, CharacterInstance character, string row, int column)
        {
            var pawnRoot = CreateContainer(parent, "TeamFormationPawn");
            Stretch(pawnRoot);
            AddCardButton(pawnRoot, delegate
            {
                if (IsSelectingTeamReplacement())
                {
                    ReplaceDeployedCharacter(character);
                    return;
                }

                ShowCharacterDetail(character);
            });
            AddTeamDragSource(pawnRoot, character.InstanceId);
            AddTeamSlotDropTarget(pawnRoot, row, column);

            var pawn = CreateContainer(pawnRoot, "Pawn");
            pawn.anchorMin = new Vector2(0.05f, 0.02f);
            pawn.anchorMax = new Vector2(0.95f, 0.90f);
            pawn.offsetMin = Vector2.zero;
            pawn.offsetMax = Vector2.zero;
            if (!BuildSpriteBattlePawn(pawn, unit, TeamBattlefieldSpriteSize, 0.05f, true, true))
            {
                BuildPlanePawnShadow(pawn, unit);
                BuildProceduralBattlePawn(pawn, unit);
            }

            BuildPlaneLevelBadge(pawnRoot, unit, 0.16f, 0.15f, 42f, 16);
            var name = AddCompactText(pawnRoot, unit.Name, 22, FontStyle.Bold, QualityIconColor(unit.Quality), TextAnchor.MiddleCenter);
            name.raycastTarget = false;
            name.rectTransform.anchorMin = new Vector2(0.05f, 0.82f);
            name.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            name.rectTransform.offsetMin = Vector2.zero;
            name.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(name);

            if (IsSelectingTeamReplacement())
            {
                var overlay = CreatePanel(parent, "ReplacementOverlay", new Color(0.98f, 0.76f, 0.18f, 0.34f));
                Stretch(overlay);
                AddOverlayText(overlay, "替换", 28, FontStyle.Bold, BackgroundColor, TextAnchor.MiddleCenter);
                AddCardButton(overlay, delegate { ReplaceDeployedCharacter(character); });
                AddTeamSlotDropTarget(overlay, row, column);
            }
        }

        private RectTransform CreateTeamStandbyScroll(RectTransform parent, string name, int itemCount)
        {
            var scroll = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scroll.transform.SetParent(parent, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            SetLayout(scrollRect, -1f, -1f, 1f, 1f);
            AddImage(scroll, TransparentColor);

            var viewport = CreatePanel(scrollRect, "Viewport", EmptyCardColor);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateContainer(viewport, "Content");
            content.anchorMin = new Vector2(0f, 0.5f);
            content.anchorMax = new Vector2(0f, 0.5f);
            content.pivot = new Vector2(0f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(
                TeamStandbyCardWidth * itemCount + TeamStandbyCardGap * Math.Max(0, itemCount - 1) + 20f,
                TeamStandbyCardHeight + 28f);

            var layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 14, 14);
            layout.spacing = TeamStandbyCardGap;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            var scrollComponent = scroll.GetComponent<ScrollRect>();
            scrollComponent.viewport = viewport;
            scrollComponent.content = content;
            scrollComponent.horizontal = true;
            scrollComponent.vertical = false;
            scrollComponent.movementType = ScrollRect.MovementType.Clamped;
            scrollComponent.scrollSensitivity = 34f;
            scrollComponent.inertia = true;
            scrollComponent.decelerationRate = 0.18f;
            return content;
        }

        private RectTransform CreateTeamCharacterScroll(RectTransform parent, string name, int itemCount)
        {
            var scroll = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scroll.transform.SetParent(parent, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            SetLayout(scrollRect, -1f, -1f, 1f, 1f);
            AddImage(scroll, TransparentColor);

            var viewport = CreatePanel(scrollRect, "Viewport", TransparentColor);
            Stretch(viewport);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateContainer(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            var rowCount = CalculateBattleStyleUnitGridRows(itemCount);
            content.sizeDelta = new Vector2(0f, CalculateBattleStyleUnitListHeight(rowCount));
            AddBattleStyleUnitGrid(content, BattleStyleUnitGridMode.List);

            var scrollComponent = scroll.GetComponent<ScrollRect>();
            scrollComponent.viewport = viewport;
            scrollComponent.content = content;
            scrollComponent.horizontal = false;
            scrollComponent.vertical = true;
            scrollComponent.movementType = ScrollRect.MovementType.Clamped;

            return content;
        }

        private BattleDisplayUnit BuildCharacterDisplayUnit(CharacterInstance character)
        {
            var finalStats = CalculateDisplayedFinalStats(character);
            var side = string.IsNullOrWhiteSpace(character.EnemyType) ? BattleSide.Player : BattleSide.Enemy;
            var quality = ResolveDisplayQuality(side, character.EnemyType, character.Quality.ToString());
            return new BattleDisplayUnit
            {
                UnitId = character.InstanceId,
                Side = side,
                Row = character.Row,
                Column = character.Column,
                Name = ShortCharacterName(character),
                Level = character.Level,
                Quality = quality,
                EnemyType = character.EnemyType,
                MaxHp = Math.Max(1, finalStats.Hp),
                CurrentHp = Math.Max(1, finalStats.Hp),
                Atk = finalStats.Atk,
                Spd = finalStats.Spd,
                Element = ResolveCharacterElement(character),
                Profession = ResolveCharacterProfession(character),
                ModelId = character.ModelId,
                PortraitId = ResolveCharacterPortraitId(character),
            };
        }

        private void BuildInscriptionBookBagPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "InscriptionBookBagPanel", TransparentColor);
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            var bag = runtime.State.InscriptionBookBag ?? new List<InscriptionBookStack>();
            var grid = CreatePanel(panel, "InscriptionBookBagGrid", new Color(0.045f, 0.033f, 0.022f, 0.88f));
            SetLayout(grid, -1f, -1f, 1f, 1f);
            var gridElement = grid.GetComponent<LayoutElement>();
            gridElement.minHeight = 760f;
            var gridImage = grid.GetComponent<Image>();
            gridImage.sprite = GetBattleCardShapeSprite();
            gridImage.type = Image.Type.Sliced;
            var gridLayout = grid.gameObject.AddComponent<BagSquareGridLayout>();
            gridLayout.Columns = InscriptionBookBagColumns;
            gridLayout.Spacing = InscriptionBookBagSpacing;
            gridLayout.padding = new RectOffset((int)InscriptionBookBagHorizontalPadding, (int)InscriptionBookBagHorizontalPadding, 18, 18);

            var visibleSlotCount = Math.Max(30, Mathf.CeilToInt(Math.Max(1, bag.Count) / (float)InscriptionBookBagColumns) * InscriptionBookBagColumns);
            foreach (var book in bag)
            {
                BuildInscriptionBookBagSlot(grid, book);
            }

            for (var index = bag.Count; index < visibleSlotCount; index++)
            {
                BuildInscriptionBookBagSlot(grid, null);
            }
        }

        private void BuildInscriptionBookBagSlot(RectTransform parent, InscriptionBookStack book)
        {
            var qualityId = ResolveInscriptionBookQualityId(book);
            var hasBook = book != null;
            var slot = CreatePanel(parent, "InscriptionBookBagSlot", hasBook ? new Color(0.155f, 0.112f, 0.072f, 1f) : new Color(0.095f, 0.068f, 0.045f, 0.9f));
            var slotImage = slot.GetComponent<Image>();
            slotImage.sprite = GetBattleCardShapeSprite();
            slotImage.type = Image.Type.Sliced;
            if (hasBook)
            {
                AddCardButton(slot, delegate { ShowInscriptionBookDetail(book); });
            }

            var iconKey = ResolveInscriptionBookIconKey(book);
            var icon = CreatePanel(slot, "InscriptionBookIcon", hasBook ? QualityColor(qualityId) : new Color(0f, 0f, 0f, 0f));
            icon.anchorMin = new Vector2(0.06f, 0.06f);
            icon.anchorMax = new Vector2(0.94f, 0.94f);
            icon.offsetMin = Vector2.zero;
            icon.offsetMax = Vector2.zero;
            var iconImage = icon.GetComponent<Image>();
            iconImage.sprite = GetBattleCardShapeSprite();
            iconImage.type = Image.Type.Sliced;
            iconImage.raycastTarget = false;
            if (hasBook && icons.TryGetValue(iconKey, out var sprite))
            {
                iconImage.sprite = sprite;
                iconImage.color = Color.white;
                iconImage.preserveAspect = true;
                iconImage.type = Image.Type.Simple;
            }

            if (hasBook && book.Count > 1)
            {
                var badge = CreatePanel(slot, "StackBadge", new Color(0.035f, 0.025f, 0.018f, 0.92f));
                badge.anchorMin = new Vector2(0.56f, 0.02f);
                badge.anchorMax = new Vector2(0.96f, 0.28f);
                badge.offsetMin = Vector2.zero;
                badge.offsetMax = Vector2.zero;
                var badgeImage = badge.GetComponent<Image>();
                badgeImage.sprite = GetBattleCardShapeSprite();
                badgeImage.type = Image.Type.Sliced;
                var count = AddText(badge, book.Count.ToString(), 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
                Stretch(count.rectTransform);
            }
        }

        private string ResolveInscriptionBookIconKey(InscriptionBookStack book)
        {
            if (book != null
                && runtime.Store.InscriptionBookById.TryGetValue(book.InscriptionBookId, out var record)
                && !string.IsNullOrWhiteSpace(record.IconId)
                && icons.ContainsKey(record.IconId))
            {
                return record.IconId;
            }

            return "book";
        }

        private void ShowInscriptionBookDetail(InscriptionBookStack book)
        {
            ShowDetailModal("book", FormatInscriptionBookName(book), new List<string>
            {
                "数量：" + (book == null ? 0 : Math.Max(1, book.Count)),
                FormatInscriptionBookEffect(book),
            });
        }

        private string FormatInscriptionBookName(InscriptionBookStack book)
        {
            if (book != null && runtime.Store.InscriptionBookById.TryGetValue(book.InscriptionBookId, out var record))
            {
                return runtime.Language.Get(record.NameTextId);
            }

            return book == null ? "印记书" : ShortId(book.InscriptionBookId);
        }

        private string FormatInscriptionBookEffect(InscriptionBookStack book)
        {
            if (book == null)
            {
                return string.Empty;
            }

            if (!runtime.Store.InscriptionBookById.TryGetValue(book.InscriptionBookId, out var record) || record == null)
            {
                return string.Empty;
            }

            return FormatInscriptionType(record.InscriptionType) + "  " + FormatInscriptionStatName(record.MainStat) + " "
                + FormatInscriptionStatValue(record.MainStat, record.MainMin) + "-"
                + FormatInscriptionStatValue(record.MainStat, record.MainMax);
        }

        private string FormatInscriptionLandingSlots(CharacterInstance character, string inscriptionBookId)
        {
            var slots = GetInscriptionLandingSlotIndexes(character, inscriptionBookId);
            if (string.IsNullOrWhiteSpace(inscriptionBookId))
            {
                return "先选一本印记书";
            }

            if (slots.Count == 0)
            {
                return "没有可落入的已激活槽";
            }

            return "随机落入：" + string.Join("/", slots);
        }

        private bool CanSelectedBookLandInSlot(string inscriptionBookId, string slotType)
        {
            if (string.IsNullOrWhiteSpace(inscriptionBookId)
                || !runtime.Store.InscriptionBookById.TryGetValue(inscriptionBookId, out var book)
                || book == null)
            {
                return false;
            }

            return slotType == "Universal" || slotType == book.InscriptionType;
        }

        private List<string> GetInscriptionLandingSlotIndexes(CharacterInstance character, string inscriptionBookId)
        {
            var result = new List<string>();
            if (character == null
                || string.IsNullOrWhiteSpace(inscriptionBookId)
                || !runtime.Store.InscriptionBookById.TryGetValue(inscriptionBookId, out var book)
                || book == null)
            {
                return result;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null || !slot.Unlocked)
                {
                    continue;
                }

                var slotType = string.IsNullOrWhiteSpace(slot.SlotType)
                    ? CharacterSkillService.GetInscriptionSlotType(character.Profession, slot.SlotIndex)
                    : slot.SlotType;
                if (slotType == "Universal" || slotType == book.InscriptionType)
                {
                    result.Add(slot.SlotIndex.ToString());
                }
            }

            return result;
        }

        private string FormatInscriptionBookName(string inscriptionBookId)
        {
            if (!string.IsNullOrWhiteSpace(inscriptionBookId)
                && runtime.Store.InscriptionBookById.TryGetValue(inscriptionBookId, out var record))
            {
                return runtime.Language.Get(record.NameTextId);
            }

            return string.IsNullOrWhiteSpace(inscriptionBookId) ? "印记" : ShortId(inscriptionBookId);
        }

        private string FormatInscriptionSlotDetail(CharacterInstance character, int slotIndex)
        {
            if (character == null)
            {
                return string.Empty;
            }

            character.EnsureInscriptionSlots();
            foreach (var slot in character.InscriptionSlots)
            {
                if (slot == null || slot.SlotIndex != slotIndex)
                {
                    continue;
                }

                var lines = new List<string>();
                lines.Add("槽位：" + FormatInscriptionType(slot.SlotType));
                lines.Add(FormatInscriptionStat(slot.MainStat, slot.MainValue));
                if (!string.IsNullOrWhiteSpace(slot.SubStat1))
                {
                    lines.Add(FormatInscriptionStat(slot.SubStat1, slot.SubValue1));
                }

                if (!string.IsNullOrWhiteSpace(slot.SubStat2))
                {
                    lines.Add(FormatInscriptionStat(slot.SubStat2, slot.SubValue2));
                }

                lines.Add("铭刻后无法取下，只能被新印记覆盖。");
                return string.Join("\n", lines);
            }

            return string.Empty;
        }

        private static string FormatInscriptionType(string type)
        {
            switch (type)
            {
                case "Attack": return "攻击";
                case "Defense": return "防御";
                case "Support": return "辅助";
                case "Universal": return "通用";
                default: return "通用";
            }
        }

        private string FormatInscriptionStat(string stat, float value)
        {
            return FormatInscriptionStatName(stat) + " +" + FormatInscriptionStatValue(stat, value);
        }

        private string FormatInscriptionStatName(string stat)
        {
            switch (stat)
            {
                case "HpPercent": return "生命";
                case "AtkPercent": return "攻击";
                case "SpdFlat": return "速度";
                case "CritRate": return "暴击";
                case "CritDamage": return "爆伤";
                case "Accuracy": return "命中";
                case "Resistance": return "抵抗";
                default: return ShortId(stat);
            }
        }

        private string FormatInscriptionStatValue(string stat, float value)
        {
            return stat == "SpdFlat" ? Mathf.RoundToInt(value).ToString() : FormatPercent(value);
        }

        private string ResolveInscriptionBookQualityId(InscriptionBookStack book)
        {
            if (book != null && runtime.Store.InscriptionBookById.TryGetValue(book.InscriptionBookId, out var record))
            {
                return record.QualityId;
            }

            return RuntimeGameRules.InscriptionBookDefaultQualityId;
        }

        private string ResolveInscriptionBookQualityId(string inscriptionBookId)
        {
            if (!string.IsNullOrWhiteSpace(inscriptionBookId)
                && runtime.Store.InscriptionBookById.TryGetValue(inscriptionBookId, out var record))
            {
                return record.QualityId;
            }

            return RuntimeGameRules.InscriptionBookDefaultQualityId;
        }

        private static GridLayoutGroup AddBattleStyleUnitGrid(RectTransform parent, BattleStyleUnitGridMode mode)
        {
            var grid = parent.gameObject.AddComponent<GridLayoutGroup>();
            ApplyBattleStyleUnitGridLayout(grid, mode);
            if (mode == BattleStyleUnitGridMode.Board)
            {
                AddBattleStyleUnitGridFitter(parent);
            }

            return grid;
        }

        private static void ApplyBattleStyleUnitGridLayout(GridLayoutGroup grid, BattleStyleUnitGridMode mode)
        {
            if (grid == null)
            {
                return;
            }

            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = BattleStyleUnitGridColumns;
            grid.cellSize = new Vector2(BattleCardGridWidth, BattleCardGridHeight);
            if (mode == BattleStyleUnitGridMode.Board)
            {
                grid.spacing = new Vector2(30f, BattleCardGridMinGap);
                grid.padding = new RectOffset(30, 30, (int)BattleCardGridMinGap, (int)BattleCardGridMinGap);
                grid.childAlignment = TextAnchor.MiddleCenter;
                return;
            }

            grid.spacing = new Vector2(BattleStyleUnitListGap, BattleStyleUnitListGap);
            grid.padding = new RectOffset(
                (int)BattleStyleUnitListGap,
                (int)BattleStyleUnitListGap,
                (int)BattleStyleUnitListGap,
                (int)BattleStyleUnitListGap);
            grid.childAlignment = TextAnchor.UpperCenter;
        }

        private static void AddBattleStyleUnitGridFitter(RectTransform parent)
        {
            var fitter = parent.gameObject.AddComponent<BattleUnitGridFitter>();
            fitter.Columns = BattleStyleUnitGridColumns;
            fitter.Rows = BattleStyleUnitGridRows;
            fitter.MinGap = BattleCardGridMinGap;
            fitter.UseAspectRatio = false;
            fitter.CardWidthScale = BattleCardBattleWidthScale;
            fitter.CardHeightScale = BattleCardBattleHeightScale;
            fitter.TopPaddingWeight = 0.28f;
            fitter.RowGapWeight = 1f;
            fitter.BottomPaddingWeight = 0.22f;
            fitter.LogCellSize = true;
            fitter.DebugLabel = parent.name;
        }

        private static int CalculateBattleStyleUnitGridRows(int itemCount)
        {
            return Math.Max(1, (itemCount + BattleStyleUnitGridColumns - 1) / BattleStyleUnitGridColumns);
        }

        private static float CalculateBattleStyleUnitListHeight(int rowCount)
        {
            var rows = Math.Max(1, rowCount);
            return BattleStyleUnitListGap * 2f
                + rows * BattleCardGridHeight
                + Math.Max(0, rows - 1) * BattleStyleUnitListGap;
        }

        private Button CreateCompactIconButton(RectTransform parent, string label, string iconKey, float width, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, width, 64f, 0f, 0f);
            AddImage(buttonObject, color);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);

            var layout = buttonRect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            AddIconImage(buttonRect, iconKey, 34f);
            var text = AddCompactText(buttonRect, label, 24, FontStyle.Bold, color == AccentColor ? BackgroundColor : TextColor, TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            SetLayout(text.rectTransform, -1f, 46f, 1f, 0f);
            return button;
        }

        private void BuildFusionPanel(RectTransform parent)
        {
            AddSectionHeader(parent, "合成台", "fusion");
            PruneFusionSelection();
            var firstMaterial = FindFusionMaterial(firstFusionMaterialId);
            var secondMaterial = FindFusionMaterial(secondFusionMaterialId);
            var materials = GetSelectedFusionMaterials();
            var workbench = CreatePanel(parent, "FusionWorkbench", CardColor);
            SetLayout(workbench, -1f, 250f, 1f, 0f);
            var layout = workbench.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            BuildWorkbenchSlot(workbench, "材料A", "fusion", firstMaterial != null ? ShortCharacterName(firstMaterial) : "未放入");
            BuildWorkbenchSlot(workbench, "+", "fusion", "");
            BuildWorkbenchSlot(workbench, "材料B", "fusion", secondMaterial != null ? ShortCharacterName(secondMaterial) : "未放入");

            var result = CreatePanel(parent, "FusionResult", materials.Count >= 2 ? AccentColor : EmptyCardColor);
            SetLayout(result, -1f, 180f, 1f, 0f);
            var resultLayout = result.gameObject.AddComponent<VerticalLayoutGroup>();
            resultLayout.padding = new RectOffset(16, 16, 18, 18);
            resultLayout.spacing = 8f;
            AddText(result, BuildFusionModeTitle(materials), 30, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            AddText(result, BuildFusionModeHint(materials), 24, FontStyle.Normal, materials.Count >= 2 ? BackgroundColor : MutedTextColor, TextAnchor.MiddleCenter);
            if (materials.Count >= 2)
            {
                CreateIconButton(result, "执行", "fusion", CardColor, FuseSelectedCharacters);
            }
            BuildFusionMaterialPicker(parent);
        }

        private void BuildSettingsPanel(RectTransform parent)
        {
            AddSectionHeader(parent, "设置", "settings");

            var account = CreatePanel(parent, "AccountSettings", CardColor);
            SetLayout(account, -1f, 120f, 1f, 0f);
            var accountLayout = account.gameObject.AddComponent<VerticalLayoutGroup>();
            accountLayout.padding = new RectOffset(14, 14, 10, 10);
            accountLayout.spacing = 8f;
            AddText(account, "军团等级：" + runtime.State.AccountLevel, 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);

            var accountActions = CreateContainer(account, "AccountActions");
            SetLayout(accountActions, -1f, 64f, 1f, 0f);
            var accountActionLayout = accountActions.gameObject.AddComponent<HorizontalLayoutGroup>();
            accountActionLayout.spacing = 8f;
            accountActionLayout.childControlHeight = true;
            accountActionLayout.childControlWidth = true;
            accountActionLayout.childForceExpandWidth = true;
            CreateCompactTextButton(accountActions, "保存", -1f, 52f, CardColor, SaveGame);
            CreateCompactTextButton(accountActions, "读取", -1f, 52f, CardColor, LoadGame);
            CreateCompactTextButton(accountActions, "重置账号", -1f, 52f, CardColor, ResetAccount);
            CreateCompactTextButton(accountActions, "图鉴", -1f, 52f, AccentColor, ShowCodexModal);
        }

        private void ShowCodexModal()
        {
            if (modalLayer != null)
            {
                ClearChildren(modalLayer);
                modalLayer.gameObject.SetActive(false);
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
                    if (model.IsMonster || !FamilyPrestigeService.IsPrestigeQuality(model.QualityId))
                    {
                        continue;
                    }
                }
                else
                {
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
            var qualityOrder = GetCodexQualitySortOrder(right == null ? "" : right.QualityId)
                .CompareTo(GetCodexQualitySortOrder(left == null ? "" : left.QualityId));
            if (qualityOrder != 0)
            {
                return qualityOrder;
            }

            var elementOrder = GetCodexElementSortOrder(left == null ? "" : left.Element)
                .CompareTo(GetCodexElementSortOrder(right == null ? "" : right.Element));
            if (elementOrder != 0)
            {
                return elementOrder;
            }

            var professionOrder = GetCodexProfessionSortOrder(left == null ? "" : left.Profession)
                .CompareTo(GetCodexProfessionSortOrder(right == null ? "" : right.Profession));
            if (professionOrder != 0)
            {
                return professionOrder;
            }

            return string.Compare(left == null ? "" : left.Id, right == null ? "" : right.Id, StringComparison.Ordinal);
        }

        private static int GetCodexQualitySortOrder(string qualityId)
        {
            if (string.Equals(qualityId, "SP", StringComparison.OrdinalIgnoreCase))
            {
                return 6;
            }

            if (string.Equals(qualityId, "LE", StringComparison.OrdinalIgnoreCase))
            {
                return 5;
            }

            if (string.Equals(qualityId, "UR", StringComparison.OrdinalIgnoreCase))
            {
                return 4;
            }

            if (string.Equals(qualityId, "SSR", StringComparison.OrdinalIgnoreCase))
            {
                return 3;
            }

            if (string.Equals(qualityId, "SR", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }

            if (string.Equals(qualityId, "R", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            return 0;
        }

        private static string[] GetCodexQualitySections(bool monsters)
        {
            return new[] { "SP", "LE", "UR", "SSR", "SR", "R" };
        }

        private static int GetCodexElementSortOrder(string element)
        {
            for (var i = 0; i < CodexElements.Length; i++)
            {
                if (string.Equals(CodexElements[i], element, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return CodexElements.Length;
        }

        private static int GetCodexProfessionSortOrder(string profession)
        {
            for (var i = 0; i < CodexProfessions.Length; i++)
            {
                if (string.Equals(CodexProfessions[i], profession, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return CodexProfessions.Length;
        }

        private static int CompareCodexModelsByFamilyElement(CharacterModelRecord left, CharacterModelRecord right)
        {
            var elementOrder = GetCodexElementSortOrder(left == null ? "" : left.Element)
                .CompareTo(GetCodexElementSortOrder(right == null ? "" : right.Element));
            if (elementOrder != 0)
            {
                return elementOrder;
            }

            var qualityOrder = GetCodexQualitySortOrder(right == null ? "" : right.QualityId)
                .CompareTo(GetCodexQualitySortOrder(left == null ? "" : left.QualityId));
            if (qualityOrder != 0)
            {
                return qualityOrder;
            }

            return string.Compare(left == null ? "" : left.Id, right == null ? "" : right.Id, StringComparison.Ordinal);
        }

        private void ShowCodexFilterModal()
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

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
                    AddLog(result.Success ? "家族声望 Lv." + result.NewLevel : result.Reason, false);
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
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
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

            var level = AddOverlayText(levelPlate, "声望Lv." + levelText, 21, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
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
                : group.Prestige + "/" + cost;
            var progress = AddOverlayText(bar, progressText, 21, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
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
                    AddLog("家族声望奖励 钻石+" + amount, false);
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

            var card = BuildCharacterDisplayCard(parent, unit, delegate { ShowCodexCharacterDetailModal(model); }, false, CharacterCardProfile.Codex);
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
                var amount = runtime.ClaimCodexCharacterDiamondReward(model.Id);
                if (amount > 0)
                {
                    AddLog("图鉴奖励 钻石+" + amount, false);
                    SaveGameSilently();
                }

                ShowCodexModal();
            });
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

            var mask = CreatePanel(parent, "CodexUnownedMask", new Color(0f, 0f, 0f, 0.46f));
            Stretch(mask);
            SetOffset(mask, 0f, 0f, 0f, 0f);
            mask.GetComponent<Image>().raycastTarget = false;

            var veilColor = new Color(0.02f, 0.02f, 0.02f, 0.12f);
            var veil = CreatePanel(parent, "CodexUnownedVeil", veilColor);
            Stretch(veil);
            SetOffset(veil, 7f, 7f, -7f, -7f);
            ApplyBattleCardShape(veil, veilColor);
            veil.GetComponent<Image>().raycastTarget = false;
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
                Spd = finalStats.Spd,
                Element = model.Element,
                Profession = model.Profession,
                ModelId = model.Id,
                PortraitId = model.SpriteId,
            };
        }

        private RectTransform BuildBattleStatusBar(RectTransform card)
        {
            var bar = CreateContainer(card, "BattleStatusBar");
            var laneWidth = BattleCardBodyWidth / 6f;
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(1f, 0.5f);
            bar.offsetMin = new Vector2(-laneWidth, 0f);
            bar.offsetMax = Vector2.zero;

            var layout = bar.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 2f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.LowerCenter;

            for (var i = 0; i < 6; i++)
            {
                BuildBattleStatusEmptyCell(bar);
            }

            return bar;
        }

        private void BuildBattleStatusEmptyCell(RectTransform parent)
        {
            BuildBattleStatusEmptyCell(parent, BattleCardBodyWidth / 6f);
        }

        private void BuildBattleStatusEmptyCell(RectTransform parent, float size)
        {
            var cell = CreateContainer(parent, "StatusIconEmpty");
            SetFixedLayout(cell, size, size);
        }

        private RectTransform CreateCharacterRosterGrid(RectTransform parent, string name)
        {
            return CreateCharacterCardGrid(parent, name, CharacterCardProfile.Roster);
        }

        private RectTransform CreateCharacterCardGrid(RectTransform parent, string name, CharacterCardProfile profile)
        {
            var content = CreateScrollGrid(parent, name, -1f, CharacterRosterGridColumns);
            ApplyCharacterCardGridLayout(content.GetComponent<GridLayoutGroup>(), profile);
            return content;
        }

        private RectTransform CreateRecruitResultGrid(RectTransform parent, string name)
        {
            var content = CreateContainer(parent, name);
            SetLayout(content, -1f, CalculateRecruitResultGridHeight(), 1f, 0f);
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            ApplyCharacterCardGridLayout(grid, CharacterCardProfile.RecruitResult);
            return content;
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
            return content;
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

        private RectTransform BuildCharacterRosterCard(RectTransform parent, BattleDisplayUnit unit, UnityEngine.Events.UnityAction onClick, bool selected)
        {
            return BuildCharacterDisplayCard(parent, unit, onClick, selected, CharacterCardProfile.Roster);
        }

        private RectTransform BuildCharacterDisplayCard(
            RectTransform parent,
            BattleDisplayUnit unit,
            UnityEngine.Events.UnityAction onClick,
            bool selected,
            CharacterCardProfile profile)
        {
            var slot = CreatePanel(parent, "CharacterRosterSlot", TransparentColor);
            SetLayout(slot, -1f, -1f, 1f, 1f);
            var inner = CreateContainer(slot, "CharacterRosterCard");
            Stretch(inner);
            inner.offsetMin = Vector2.zero;
            inner.offsetMax = Vector2.zero;
            FillSingleChild(inner);
            BuildCharacterRosterCardVisual(inner, unit, onClick, profile);
            if (selected)
            {
                BuildCharacterRosterSelectionFrame(slot);
            }

            return slot;
        }

        private void BuildCharacterRosterSelectionFrame(RectTransform parent)
        {
            BuildCharacterRosterSelectionGlow(parent, "SelectionGlowOuter", 18f, new Color(1f, 0.86f, 0.32f, 0.22f));
            BuildCharacterRosterSelectionGlow(parent, "SelectionGlowMiddle", 12f, new Color(1f, 0.78f, 0.18f, 0.42f));
            BuildCharacterRosterSelectionGlow(parent, "SelectionGlowCore", 6f, new Color(1f, 0.95f, 0.58f, 0.92f));
        }

        private void BuildCharacterRosterSelectionGlow(RectTransform parent, string name, float outset, Color color)
        {
            var glow = CreatePanel(parent, name, color);
            Stretch(glow);
            SetOffset(glow, -outset, -outset, outset, outset);
            var image = glow.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }

        private void BuildCharacterRosterCardVisual(RectTransform parent, BattleDisplayUnit unit, UnityEngine.Events.UnityAction onClick)
        {
            BuildCharacterRosterCardVisual(parent, unit, onClick, CharacterCardProfile.Roster);
        }

        private void BuildCharacterRosterCardVisual(
            RectTransform parent,
            BattleDisplayUnit unit,
            UnityEngine.Events.UnityAction onClick,
            CharacterCardProfile profile)
        {
            var spec = GetCharacterCardSpec(profile);
            var card = CreatePanel(parent, unit.UnitId, TransparentColor);
            SetLayout(card, -1f, -1f, 1f, 1f);
            Stretch(card);
            UseCenterScalePivot(card);
            if (onClick != null)
            {
                AddCardButton(card, onClick);
            }

            var visualRoot = CreateContainer(card, "CodexCardVisual");
            Stretch(visualRoot);
            BuildBattleUnitQualityBorder(visualRoot, unit);

            var bodyColor = CodexCardBodyColor(unit);
            var body = CreatePanel(visualRoot, "CodexCardBody", bodyColor);
            Stretch(body);
            ApplyBattleCardShape(body, bodyColor);

            BuildCharacterRosterCardBackground(body, unit);
            BuildCharacterRosterCardTopRow(body, unit, spec);
            BuildCharacterRosterCardFigure(body, unit, spec);
        }

        private void BuildCharacterRosterCardBackground(RectTransform parent, BattleDisplayUnit unit)
        {
            var elementColor = ElementIconColor(unit.Element);
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterElementBackdrop",
                new Vector2(0.5f, 0.55f),
                new Vector2(210f, 238f),
                new Color(elementColor.r, elementColor.g, elementColor.b, 0.18f));
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterUpperGlow",
                new Vector2(0.5f, 0.82f),
                new Vector2(164f, 72f),
                new Color(1f, 0.92f, 0.70f, 0.10f));
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterLowerShadow",
                new Vector2(0.5f, 0.08f),
                new Vector2(190f, 88f),
                new Color(0f, 0f, 0f, 0.28f));
        }

        private void BuildCharacterRosterCardTopRow(RectTransform parent, BattleDisplayUnit unit, CharacterCardSpec spec)
        {
            var top = CreateContainer(parent, "CodexTopRow");
            top.anchorMin = new Vector2(0.05f, 1f);
            top.anchorMax = new Vector2(0.99f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.offsetMin = new Vector2(0f, -spec.TopHeight - 2f);
            top.offsetMax = Vector2.zero;

            var namePlate = CreatePanel(top, "CodexNamePlate", new Color(0.055f, 0.038f, 0.026f, 0.82f));
            namePlate.anchorMin = new Vector2(0f, 0.18f);
            namePlate.anchorMax = new Vector2(0.80f, 0.88f);
            namePlate.offsetMin = Vector2.zero;
            namePlate.offsetMax = Vector2.zero;
            ApplyBattleCardShape(namePlate, new Color(0.055f, 0.038f, 0.026f, 0.82f));

            var name = AddCompactText(namePlate, unit.Name, spec.NameFontSize, FontStyle.Bold, QualityIconColor(unit.Quality), TextAnchor.MiddleCenter);
            Stretch(name.rectTransform);
            SetOffset(name.rectTransform, 5f, 0f, -5f, 1f);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = spec.NameMinFontSize;
            name.resizeTextMaxSize = spec.NameFontSize;
            AddTextOutline(name);

            var icon = CreateContainer(top, "CodexRoleIcon");
            icon.anchorMin = new Vector2(1f, 0.5f);
            icon.anchorMax = new Vector2(1f, 0.5f);
            icon.pivot = new Vector2(1f, 0.5f);
            icon.sizeDelta = new Vector2(42f, 42f);
            icon.anchoredPosition = Vector2.zero;
            BuildRoleLevelBadge(icon, unit, new Vector2(0.5f, 0.5f), 42f, 14);
        }

        private void BuildCharacterRosterCardFigure(RectTransform parent, BattleDisplayUnit unit, CharacterCardSpec spec)
        {
            var figureArea = CreateContainer(parent, "CodexFigureArea");
            figureArea.anchorMin = new Vector2(0.01f, 0.00f);
            figureArea.anchorMax = new Vector2(0.99f, 0.82f);
            figureArea.offsetMin = Vector2.zero;
            figureArea.offsetMax = Vector2.zero;

            BuildCharacterRosterStage(figureArea, unit);

            var glow = CreateContainer(figureArea, "CodexFigureGlow");
            glow.anchorMin = new Vector2(0.5f, 0.46f);
            glow.anchorMax = new Vector2(0.5f, 0.46f);
            glow.pivot = new Vector2(0.5f, 0.5f);
            glow.sizeDelta = new Vector2(176f, 138f);
            glow.anchoredPosition = Vector2.zero;
            var glowImage = glow.gameObject.AddComponent<Image>();
            glowImage.sprite = GetPlanePawnShadowSprite();
            var elementColor = ElementIconColor(unit.Element);
            glowImage.color = new Color(elementColor.r, elementColor.g, elementColor.b, 0.18f);
            glowImage.raycastTarget = false;

            var shade = CreatePanel(figureArea, "CodexFigureShade", new Color(1f, 1f, 1f, 0.05f));
            shade.anchorMin = new Vector2(0.01f, 0.01f);
            shade.anchorMax = new Vector2(0.99f, 0.94f);
            shade.offsetMin = Vector2.zero;
            shade.offsetMax = Vector2.zero;

            var pawn = CreateContainer(figureArea, "CodexPawn");
            pawn.anchorMin = new Vector2(0f, 0f);
            pawn.anchorMax = new Vector2(1f, 1f);
            pawn.offsetMin = Vector2.zero;
            pawn.offsetMax = Vector2.zero;
            if (!BuildSpriteBattlePawn(pawn, unit, spec.SpriteSize, spec.PawnBottomAnchorY, false, false))
            {
                BuildProceduralBattlePawn(pawn, unit);
            }
        }

        private void BuildCharacterRosterStage(RectTransform parent, BattleDisplayUnit unit)
        {
            var elementColor = ElementIconColor(unit.Element);
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterBackSpot",
                new Vector2(0.5f, 0.53f),
                new Vector2(166f, 178f),
                new Color(elementColor.r, elementColor.g, elementColor.b, 0.26f));
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterCenterLight",
                new Vector2(0.5f, 0.45f),
                new Vector2(132f, 118f),
                new Color(1f, 0.92f, 0.68f, 0.16f));
            var platform = CreatePanel(
                parent,
                "RosterStagePlatform",
                new Color(
                    0.16f + elementColor.r * 0.22f,
                    0.12f + elementColor.g * 0.18f,
                    0.075f + elementColor.b * 0.18f,
                    0.82f));
            platform.anchorMin = new Vector2(0.10f, 0.02f);
            platform.anchorMax = new Vector2(0.90f, 0.19f);
            platform.offsetMin = Vector2.zero;
            platform.offsetMax = Vector2.zero;
            BuildCharacterRosterSoftEllipse(
                parent,
                "RosterFloorLight",
                new Vector2(0.5f, 0.11f),
                new Vector2(164f, 52f),
                new Color(elementColor.r, elementColor.g, elementColor.b, 0.40f));
        }

        private void BuildCharacterRosterSoftEllipse(RectTransform parent, string name, Vector2 anchor, Vector2 size, Color color)
        {
            var ellipse = CreateContainer(parent, name);
            ellipse.anchorMin = anchor;
            ellipse.anchorMax = anchor;
            ellipse.pivot = new Vector2(0.5f, 0.5f);
            ellipse.sizeDelta = size;
            ellipse.anchoredPosition = Vector2.zero;
            var image = ellipse.gameObject.AddComponent<Image>();
            image.sprite = GetPlanePawnShadowSprite();
            image.color = color;
            image.raycastTarget = false;
        }

        private static Color CodexCardBodyColor(BattleDisplayUnit unit)
        {
            var element = ElementIconColor(unit.Element);
            return new Color(
                0.20f + element.r * 0.16f,
                0.16f + element.g * 0.14f,
                0.10f + element.b * 0.14f,
                1f);
        }

        private static CharacterCardSpec GetCharacterCardSpec(CharacterCardProfile profile)
        {
            switch (profile)
            {
                case CharacterCardProfile.Codex:
                    return new CharacterCardSpec(
                        CalculateCodexRosterCardWidth(),
                        CalculateCodexRosterCardHeight(),
                        CodexRosterCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize + 8f,
                        -0.08f,
                        20,
                        15,
                        new RectOffset(0, 0, 20, 20));
                case CharacterCardProfile.Preview:
                    return new CharacterCardSpec(
                        CharacterRosterCardWidth,
                        CharacterRosterCardHeight,
                        CharacterRosterCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize,
                        -0.08f,
                        20,
                        15,
                        new RectOffset(
                            (int)CharacterRosterGridPaddingHorizontal,
                            (int)CharacterRosterGridPaddingHorizontal,
                            (int)CharacterRosterGridPaddingVertical,
                            (int)CharacterRosterGridPaddingVertical));
                case CharacterCardProfile.RecruitResult:
                    return new CharacterCardSpec(
                        CalculateRecruitResultCardWidth(),
                        CalculateRecruitResultCellHeight(),
                        RecruitResultCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize,
                        -0.08f,
                        20,
                        15,
                        new RectOffset(
                            (int)RecruitResultGridPaddingHorizontal,
                            (int)RecruitResultGridPaddingHorizontal,
                            (int)RecruitResultGridPaddingVertical,
                            (int)RecruitResultGridPaddingVertical));
                case CharacterCardProfile.TeamStandby:
                    return new CharacterCardSpec(
                        TeamStandbyCardWidth,
                        TeamStandbyCardHeight,
                        TeamStandbyCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize,
                        -0.08f,
                        20,
                        15,
                        new RectOffset(10, 10, 14, 14));
                default:
                    return new CharacterCardSpec(
                        CharacterRosterCardWidth,
                        CharacterRosterCardHeight,
                        CharacterRosterCardGap,
                        CharacterRosterCardTopHeight,
                        CharacterRosterSpriteSize,
                        -0.08f,
                        20,
                        15,
                        new RectOffset(
                            (int)CharacterRosterGridPaddingHorizontal,
                            (int)CharacterRosterGridPaddingHorizontal,
                            (int)CharacterRosterGridPaddingVertical,
                            (int)CharacterRosterGridPaddingVertical));
            }
        }

        private static void ApplyCharacterCardGridLayout(GridLayoutGroup grid, CharacterCardProfile profile)
        {
            if (grid == null)
            {
                return;
            }

            var spec = GetCharacterCardSpec(profile);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = CharacterRosterGridColumns;
            grid.cellSize = new Vector2(spec.Width, spec.Height);
            grid.spacing = new Vector2(spec.Gap, spec.Gap);
            grid.padding = spec.GridPadding;
            grid.childAlignment = profile == CharacterCardProfile.RecruitResult ? TextAnchor.LowerCenter : TextAnchor.UpperCenter;
        }

        private static void ApplyCharacterRosterGridLayout(GridLayoutGroup grid)
        {
            ApplyCharacterCardGridLayout(grid, CharacterCardProfile.Roster);
        }

        private static void ApplyCodexRosterGridLayout(GridLayoutGroup grid)
        {
            ApplyCharacterCardGridLayout(grid, CharacterCardProfile.Codex);
        }

        private static float CalculateCodexRosterCardWidth()
        {
            var contentWidth = CharacterDetailReferenceWidth
                - ShellHorizontalInset * 2f
                - CodexPanelPaddingHorizontal * 2f
                - CodexSectionListPaddingHorizontal * 2f
                - CodexSectionGridPaddingHorizontal * 2f;
            var spacingWidth = CodexRosterCardGap * (CharacterRosterGridColumns - 1);
            return Mathf.Floor((contentWidth - spacingWidth) / CharacterRosterGridColumns);
        }

        private static float CalculateCodexRosterCardHeight()
        {
            return Mathf.Ceil(CalculateCodexRosterCardWidth() * CodexRosterCardAspect);
        }

        private static float CalculateRecruitResultCardWidth()
        {
            var contentWidth = CharacterDetailReferenceWidth
                - ShellHorizontalInset * 2f
                - RecruitResultPanelPaddingHorizontal * 2f
                - RecruitResultGridPaddingHorizontal * 2f;
            var spacingWidth = RecruitResultCardGap * (CharacterRosterGridColumns - 1);
            return Mathf.Floor((contentWidth - spacingWidth) / CharacterRosterGridColumns);
        }

        private static float CalculateRecruitResultCardHeight()
        {
            return Mathf.Ceil(CalculateRecruitResultCardWidth() * CodexRosterCardAspect);
        }

        private static float CalculateRecruitResultCellHeight()
        {
            return CalculateRecruitResultCardHeight() + RecruitResultTagGap + RecruitResultTagHeight;
        }

        private static float CalculateRecruitResultGridHeight()
        {
            return RecruitResultGridPaddingVertical * 2f
                + CalculateRecruitResultCellHeight() * 2f
                + RecruitResultCardGap;
        }

        private CharacterStats CreateCodexBaseStats(CharacterModelRecord model, CharacterAptitudes aptitudes)
        {
            if (model != null
                && runtime != null
                && runtime.Store != null
                && runtime.Store.CharacterInitRangeById.TryGetValue(model.InitRangeId, out var initRange))
            {
                return CharacterAttributeCalculator.CalculateBaseStatsFromInitRange(initRange);
            }

            return new CharacterStats(
                Math.Max(1, RoundStat(aptitudes.Hp)),
                Math.Max(1, RoundStat(aptitudes.Atk)),
                Math.Max(1, RoundStat(aptitudes.Spd)),
                ResolvePercentStat(RoundStat(aptitudes.CritRate), RuntimeGameRules.DefaultCritRatePercent),
                ResolvePercentStat(RoundStat(aptitudes.CritDamage), RuntimeGameRules.DefaultCritDamagePercent),
                ResolvePercentStat(RoundStat(aptitudes.Accuracy), RuntimeGameRules.DefaultAccuracyPercent),
                ResolvePercentStat(RoundStat(aptitudes.Resistance), RuntimeGameRules.DefaultResistancePercent));
        }

        private static bool TryGetCodexDisplayStats(CharacterModelRecord model, out CharacterStats stats)
        {
            if (model != null && model.CodexMaxHp > 0 && model.CodexMaxAtk > 0 && model.CodexMaxSpd > 0)
            {
                stats = new CharacterStats(
                    model.CodexMaxHp,
                    model.CodexMaxAtk,
                    model.CodexMaxSpd,
                    RuntimeGameRules.DefaultCritRatePercent,
                    RuntimeGameRules.DefaultCritDamagePercent,
                    RuntimeGameRules.DefaultAccuracyPercent,
                    RuntimeGameRules.DefaultResistancePercent);
                return true;
            }

            stats = CharacterStats.Zero;
            return false;
        }

        private static CharacterStats CalculateStatsAtLevel(CharacterStats baseStats, CharacterAptitudes aptitudes, int level)
        {
            return CharacterAttributeCalculator.CalculateStatsAtLevel(baseStats, aptitudes, level);
        }

        private void ShowCodexCharacterDetailModal(CharacterModelRecord model)
        {
            if (model == null || modalLayer == null)
            {
                return;
            }

            var character = CreateCodexDetailCharacter(model);
            if (character == null)
            {
                return;
            }

            ShowCharacterDetailModal(character, false, ShowCodexModal);
        }

        private CharacterInstance CreateCodexDetailCharacter(CharacterModelRecord model)
        {
            if (model == null
                || runtime == null
                || runtime.Store == null
                || !runtime.Store.CharacterAptitudeRangeById.TryGetValue(model.AptitudeRangeId, out var aptitudeRange))
            {
                return null;
            }

            var maxAptitudes = new CharacterAptitudes(
                aptitudeRange.HpAptMax,
                aptitudeRange.AtkAptMax,
                aptitudeRange.SpdAptMax,
                aptitudeRange.CritRateAptMax,
                aptitudeRange.CritDamageAptMax,
                aptitudeRange.AccuracyAptMax,
                aptitudeRange.ResistanceAptMax);
            var baseStats = CreateCodexBaseStats(model, maxAptitudes);
            var calculator = new CharacterAttributeCalculator(runtime.Store);

            var character = new CharacterInstance
            {
                InstanceId = "codex:" + model.Id,
                ModelId = model.Id,
                Profession = model.Profession,
                Element = model.Element,
                EnemyType = "",
                Level = model.CodexLevel > 0 ? model.CodexLevel : 99,
                Exp = 0,
                BaseStats = baseStats,
                Aptitudes = maxAptitudes,
                MaxAptitudes = maxAptitudes,
                StatMultiplier = 1f,
                HpStatMultiplier = 1f,
                AtkStatMultiplier = 1f,
                SpdStatMultiplier = 1f,
                SkillIds = GetTemplateSkillIds(model).ToArray(),
                RatingScore = 0f,
                Quality = Enum.TryParse(model.QualityId, out CharacterQuality fixedQuality) ? fixedQuality : CharacterQuality.N,
                TeamSlot = -1,
                Row = model.DefaultRow,
                Column = 0,
            };

            var codexSkillLevel = model.CodexSkillLevel > 0 ? model.CodexSkillLevel : 2;
            character.EnsureSkillLevels(codexSkillLevel);
            foreach (var skillId in character.SkillIds)
            {
                character.SetSkillLevel(skillId, codexSkillLevel);
            }

            calculator.RefreshRating(character);
            return character;
        }

        private void ShowCharacterDetail(CharacterInstance character)
        {
            if (character == null)
            {
                return;
            }

            ShowCharacterDetailModal(character);
        }

        private void ShowCharacterDetailModal(
            CharacterInstance character,
            bool showBottomActions = true,
            UnityEngine.Events.UnityAction closeAction = null)
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

            var mask = CreatePanel(modalLayer, "ModalMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            var resolvedCloseAction = closeAction ?? new UnityEngine.Events.UnityAction(HideDetailModal);
            maskButton.onClick.AddListener(resolvedCloseAction);

            var isPlayerCharacter = showBottomActions && IsCurrentPlayerCharacter(character);
            var panel = CreatePanel(modalLayer, "CharacterDetailPanel", PanelColor);
            panel.anchorMin = new Vector2(0.10f, 0.5f);
            panel.anchorMax = new Vector2(0.90f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = isPlayerCharacter ? new Vector2(0f, CharacterDetailActionHeight * 0.5f) : Vector2.zero;
            panel.sizeDelta = new Vector2(0f, CalculateCharacterDetailPanelHeight(character));

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = CharacterDetailSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            BuildCharacterDetailHeader(panel, character, isPlayerCharacter, resolvedCloseAction);
            BuildCharacterLargePortrait(panel, character);
            BuildCharacterInfoStats(panel, character);
            BuildCharacterSkillInfo(panel, character);
            if (isPlayerCharacter)
            {
                BuildCharacterFloatingActions(modalLayer, character, activePanel == MainPanel.Team, panel.sizeDelta.y);
            }
        }

        private void BuildCharacterFloatingActions(RectTransform parent, CharacterInstance character, bool showTeamAction, float detailPanelHeight)
        {
            var action = BuildCharacterBottomActions(parent, character, showTeamAction);
            action.anchorMin = new Vector2(0.10f, 0.5f);
            action.anchorMax = new Vector2(0.90f, 0.5f);
            action.pivot = new Vector2(0.5f, 1f);
            action.anchoredPosition = new Vector2(0f, -detailPanelHeight * 0.5f);
            action.sizeDelta = new Vector2(0f, CharacterDetailActionHeight);
            action.SetAsLastSibling();
        }

        private RectTransform BuildCharacterBottomActions(RectTransform parent, CharacterInstance character, bool showTeamAction)
        {
            var action = CreateContainer(parent, "DetailActions");
            SetFixedHeightLayout(action, CharacterDetailActionHeight);
            var layout = action.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 10, 10);
            layout.spacing = 12f;
            layout.childControlHeight = true;
            layout.childControlWidth = false;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleCenter;

            CreateDetailActionButton(action, GetTrainingButtonLabel(character), "gold", AccentColor, delegate
            {
                TrainCharacterFromDetail(character);
            });

            if (!showTeamAction)
            {
                return action;
            }

            if (character.TeamSlot > 0)
            {
                CreateDetailActionButton(action, "下阵", "team", EmptyCardColor, delegate { UndeployCharacterFromDetail(character); });
                return action;
            }

            CreateDetailActionButton(action, "上阵", "team", AccentColor, delegate { DeployCharacterFromDetail(character); });
            return action;
        }

        private Button CreateDetailActionButton(RectTransform parent, string label, string iconKey, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "DetailButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetFixedLayout(buttonRect, DetailActionButtonWidth, DetailActionButtonHeight);
            AddImage(buttonObject, color);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 6, 6);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;

            AddIconImage(buttonRect, iconKey, 34f);
            var text = AddText(buttonRect, label, 28, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(text.rectTransform, -1f, 48f, 1f, 0f);
            return button;
        }

        private void BuildCharacterDetailHeader(
            RectTransform parent,
            CharacterInstance character,
            bool isPlayerCharacter,
            UnityEngine.Events.UnityAction closeAction)
        {
            var header = CreatePanel(parent, "CharacterDetailHeader", new Color(0.12f, 0.085f, 0.055f, 1f));
            SetFixedHeightLayout(header, CharacterDetailHeaderHeight);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 12f;
            headerLayout.padding = new RectOffset(10, 8, 8, 8);
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;

            BuildHeaderBadge(header, "Lv." + character.Level, 96f);
            AddIconImage(header, isPlayerCharacter ? "team" : "battle", 48f);
            var title = AddText(header, FullCharacterName(character), 36, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(title.rectTransform, -1f, 58f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, closeAction ?? new UnityEngine.Events.UnityAction(HideDetailModal));
        }

        private void BuildHeaderBadge(RectTransform parent, string value, float width)
        {
            var badge = CreatePanel(parent, "HeaderBadge", EmptyCardColor);
            SetLayout(badge, width, 58f, 0f, 0f);
            AddOverlayText(badge, value, 30, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
        }

        private void BuildCharacterLargePortrait(RectTransform parent, CharacterInstance character)
        {
            var frame = CreatePanel(parent, "LargePortraitFrame", EmptyCardColor);

            var portrait = LoadCardPortrait(ResolveCharacterPortraitId(character));
            SetFixedHeightLayout(frame, CalculateCharacterDetailPortraitHeight(portrait));
            if (portrait == null)
            {
                var pawn = CreateContainer(frame, "LargePortraitPawn");
                pawn.anchorMin = new Vector2(0.5f, 0.5f);
                pawn.anchorMax = new Vector2(0.5f, 0.5f);
                pawn.pivot = new Vector2(0.5f, 0.5f);
                pawn.sizeDelta = new Vector2(560f, 560f);
                pawn.anchoredPosition = Vector2.zero;
                var unit = BuildCharacterDisplayUnit(character);
                if (!BuildSpriteBattlePawn(pawn, unit, 560f, 0f, false, false))
                {
                    AddIconImage(frame, "team", 120f);
                }

                return;
            }

            var maskPanel = CreatePanel(frame, "LargePortraitMask", Color.white);
            Stretch(maskPanel);
            maskPanel.offsetMin = new Vector2(4f, 4f);
            maskPanel.offsetMax = new Vector2(-4f, -4f);
            var maskImage = maskPanel.GetComponent<Image>();
            maskImage.sprite = GetBattleCardShapeSprite();
            maskImage.type = Image.Type.Sliced;
            var mask = maskPanel.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var imageObject = new GameObject("LargePortrait", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(maskPanel, false);
            var rect = imageObject.GetComponent<RectTransform>();
            var imageWidth = CalculateCharacterDetailPortraitWidth();
            var imageHeight = imageWidth * CharacterDetailPortraitSourceHeight / CharacterDetailPortraitSourceWidth;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(Mathf.Ceil(imageWidth), Mathf.Ceil(imageHeight));
            rect.anchoredPosition = Vector2.zero;
            var imageLayout = imageObject.AddComponent<LayoutElement>();
            imageLayout.ignoreLayout = true;
            var image = imageObject.GetComponent<Image>();
            image.sprite = portrait;
            image.preserveAspect = false;
            image.color = Color.white;
        }

        private static float CalculateCharacterDetailPortraitHeight(Sprite portrait)
        {
            var width = CalculateCharacterDetailPortraitWidth();
            return Mathf.Ceil(width * CharacterDetailPortraitSourceHeight / CharacterDetailPortraitSourceWidth) + CharacterDetailMaskInset;
        }

        private static float CalculateCharacterDetailPortraitWidth()
        {
            return CharacterDetailReferenceWidth * CharacterDetailPanelWidthRatio
                - CharacterDetailPanelPaddingHorizontal
                - CharacterDetailMaskInset;
        }

        private static float CalculateCharacterDetailContentWidth()
        {
            return CharacterDetailReferenceWidth * CharacterDetailPanelWidthRatio
                - CharacterDetailPanelPaddingHorizontal;
        }

        private static float CalculateCharacterDetailSkillIconSize()
        {
            return Mathf.Floor(CalculateCharacterDetailContentWidth() / 8f);
        }

        private static float CalculateCharacterDetailSkillHeight()
        {
            return CalculateCharacterDetailSkillIconSize() * 2f
                + CharacterDetailSkillIconGap
                + CharacterDetailSkillPaddingVertical;
        }

        private float CalculateCharacterDetailPanelHeight(CharacterInstance character)
        {
            var portrait = LoadCardPortrait(ResolveCharacterPortraitId(character));
            return CharacterDetailPanelPaddingVertical
                + CharacterDetailHeaderHeight
                + CalculateCharacterDetailPortraitHeight(portrait)
                + CharacterDetailInfoHeight
                + CalculateCharacterDetailSkillHeight()
                + CharacterDetailSpacing * 3f;
        }

        private void BuildCharacterInfoStats(RectTransform parent, CharacterInstance character)
        {
            var finalStats = CalculateDisplayedFinalStats(character);
            var minAptitudes = ResolveMinAptitudes(character);
            var maxAptitudes = ResolveMaxAptitudes(character);
            var isMonster = IsMonsterCharacter(character);
            var section = CreatePanel(parent, "InfoStats", CardColor);
            SetFixedHeightLayout(section, CharacterDetailInfoHeight);
            var layout = section.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 6, 6);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            BuildCharacterInfoSummary(section, character, isMonster);
            BuildCharacterStatsTable(section, character, finalStats, minAptitudes, maxAptitudes, true);
        }

        private void BuildCharacterSkillInfo(RectTransform parent, CharacterInstance character)
        {
            var section = CreatePanel(parent, "SkillInfo", CardColor);
            var skillHeight = CalculateCharacterDetailSkillHeight();
            SetFixedHeightLayout(section, skillHeight);
            var layout = section.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.spacing = 0f;

            var skillIds = GetSkillIds(character);
            var innateSkillIds = GetInnateSkillIds(character);
            var defaultDescription = skillIds.Count > 0 ? GetSkillDescription(skillIds[0], innateSkillIds.Contains(skillIds[0]), character.GetSkillLevel(skillIds[0])) : "暂无技能";

            var content = CreateContainer(section, "SkillContent");
            SetLayout(content, -1f, skillHeight - CharacterDetailSkillPaddingVertical, 1f, 0f);
            var contentLayout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            contentLayout.spacing = 12f;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = false;

            var grid = CreateContainer(content, "SkillGrid");
            var skillIconSize = CalculateCharacterDetailSkillIconSize();
            var skillGridWidth = skillIconSize * 2f + CharacterDetailSkillIconGap;
            SetLayout(grid, skillGridWidth, -1f, 0f, 1f);
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 2;
            gridLayout.spacing = new Vector2(CharacterDetailSkillIconGap, CharacterDetailSkillIconGap);
            gridLayout.cellSize = new Vector2(skillIconSize, skillIconSize);

            var descriptionPanel = CreatePanel(content, "SkillDescription", EmptyCardColor);
            SetLayout(descriptionPanel, -1f, -1f, 1f, 1f);
            var description = AddText(descriptionPanel, defaultDescription, 26, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            description.supportRichText = true;
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            description.verticalOverflow = VerticalWrapMode.Truncate;
            Stretch(description.rectTransform);
            description.rectTransform.offsetMin = new Vector2(10f, 10f);
            description.rectTransform.offsetMax = new Vector2(-10f, -10f);

            if (skillIds.Count == 0)
            {
                description.text = "暂无技能";
            }

            for (var index = 0; index < 4; index++)
            {
                if (index < skillIds.Count)
                {
                    BuildSkillIconCard(grid, skillIds[index], description, innateSkillIds.Contains(skillIds[index]), character.GetSkillLevel(skillIds[index]));
                }
                else
                {
                    BuildEmptySkillSlot(grid, index + 1);
                }
            }
        }

        private void BuildCodexTemplateSkillInfo(RectTransform parent, CharacterModelRecord model)
        {
            var section = CreatePanel(parent, "TemplateSkillInfo", CardColor);
            SetLayout(section, -1f, 430f, 1f, 0f);
            var layout = section.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 12);
            layout.spacing = 10f;
            AddText(section, "模板技能", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);

            var description = AddText(section, "点击技能查看说明", 30, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            SetLayout(description.rectTransform, -1f, 168f, 1f, 0f);

            var skillIds = GetTemplateSkillIds(model);
            var guaranteedSkillIds = GetGuaranteedTemplateSkillIds(model);
            var grid = CreateContainer(section, "TemplateSkillGrid");
            SetLayout(grid, -1f, 170f, 1f, 0f);
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 4;
            gridLayout.spacing = new Vector2(8f, 8f);
            gridLayout.cellSize = new Vector2(126f, 126f);

            if (skillIds.Count == 0)
            {
                BuildEmptyCard(grid, "无", "", "skill", 126f);
                return;
            }

            foreach (var skillId in skillIds)
            {
                BuildSkillIconCard(grid, skillId, description, guaranteedSkillIds.Contains(skillId), 2, true);
            }
        }

        private void BuildCharacterInfoSummary(RectTransform parent, CharacterInstance character, bool isMonster)
        {
            var table = CreatePanel(parent, "InfoSummary", EmptyCardColor);
            SetLayout(table, 260f, -1f, 0f, 1f);
            var layout = table.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(3, 3, 3, 3);
            layout.spacing = 3f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            BuildInfoTableRow(table, "职业", ProfessionDisplayName(ResolveCharacterProfession(character)));
            BuildInfoTableRow(table, "元素", ElementDisplayName(ResolveCharacterElement(character)));
            if (isMonster)
            {
                BuildInfoTableRow(table, "类型", MonsterTypeText(character));
            }
            else
            {
                BuildInfoTableRow(table, "品质", character.Quality.ToString());
                if (FamilyPrestigeService.IsPrestigeQuality(character.Quality))
                {
                    var familyId = FamilyPrestigeService.GetFamilyId(character.ModelId);
                    var prestigeLevel = FamilyPrestigeService.GetLevel(runtime.State, familyId);
                    BuildInfoTableRow(table, "家族声望", prestigeLevel >= FamilyPrestigeService.MaxLevel ? "Max" : "Lv." + prestigeLevel);
                }
            }

            BuildInfoTableRow(table, "评分", Mathf.RoundToInt(CalculateDisplayedRatingScore(character)).ToString());
        }

        private void BuildInfoTableRow(RectTransform parent, string label, string value)
        {
            var row = CreateContainer(parent, "InfoTableRow");
            SetLayout(row, -1f, 33f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 2f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            BuildInfoTableCell(row, label, 92f, AccentColor, TextAnchor.MiddleLeft);
            BuildInfoTableCell(row, value, -1f, TextColor, TextAnchor.MiddleCenter);
        }

        private void BuildInfoTableCell(RectTransform parent, string value, float width, Color color, TextAnchor anchor)
        {
            var cell = CreatePanel(parent, "InfoTableCell", new Color(0.10f, 0.085f, 0.06f, 1f));
            SetLayout(cell, width, 33f, width < 0f ? 1f : 0f, 0f);
            var valueText = AddOverlayText(cell, value, 26, FontStyle.Bold, color, anchor);
            valueText.supportRichText = true;
            valueText.rectTransform.offsetMin = new Vector2(6f, 0f);
            valueText.rectTransform.offsetMax = new Vector2(-6f, 0f);
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildCharacterStatsTable(
            RectTransform parent,
            CharacterInstance character,
            CharacterStats finalStats,
            CharacterAptitudes minAptitudes,
            CharacterAptitudes maxAptitudes,
            bool hideAptitudes)
        {
            var levelStats = CalculateDisplayedLevelOnlyStats(character);
            var table = CreatePanel(parent, "StatsTable", EmptyCardColor);
            SetLayout(table, -1f, -1f, 1f, 1f);
            var layout = table.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 2f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            BuildCharacterStatsHeader(table, hideAptitudes);
            BuildCharacterStatTableRow(table, "生命", FormatFinalStatWithBonus(finalStats.Hp, levelStats.Hp), maxAptitudes.Hp, minAptitudes.Hp, maxAptitudes.Hp, hideAptitudes);
            BuildCharacterStatTableRow(table, "攻击", FormatFinalStatWithBonus(finalStats.Atk, levelStats.Atk), maxAptitudes.Atk, minAptitudes.Atk, maxAptitudes.Atk, hideAptitudes);
            BuildCharacterStatTableRow(table, "速度", FormatFinalStatWithBonus(finalStats.Spd, levelStats.Spd), maxAptitudes.Spd, minAptitudes.Spd, maxAptitudes.Spd, hideAptitudes);
        }

        private static string FormatFinalStatWithBonus(int finalValue, int levelValue)
        {
            var bonus = finalValue - levelValue;
            return bonus > 0
                ? finalValue + " <color=#66E36A>+" + bonus + "</color>"
                : finalValue.ToString();
        }

        private void BuildCharacterStatsHeader(RectTransform parent, bool hideAptitudes)
        {
            var row = CreateContainer(parent, "StatsHeader");
            SetLayout(row, -1f, 33f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 2f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            BuildTableCell(row, "属性", 112f, new Color(0.17f, 0.13f, 0.08f, 1f), AccentColor, TextAnchor.MiddleCenter);
            BuildTableCell(row, "数值", hideAptitudes ? -1f : 150f, new Color(0.17f, 0.13f, 0.08f, 1f), AccentColor, TextAnchor.MiddleCenter);
            if (!hideAptitudes)
            {
                BuildTableCell(row, "资质", -1f, AccentColor, BackgroundColor, TextAnchor.MiddleCenter);
            }
        }

        private void BuildCharacterStatTableRow(
            RectTransform parent,
            string label,
            string result,
            float aptitude,
            float minAptitude,
            float maxAptitude,
            bool hideAptitude)
        {
            var row = CreateContainer(parent, "StatsRow");
            SetLayout(row, -1f, 33f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 2f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            BuildTableCell(row, label, 112f, EmptyCardColor, TextColor, TextAnchor.MiddleLeft);
            BuildTableCell(row, result, hideAptitude ? -1f : 150f, EmptyCardColor, TextColor, TextAnchor.MiddleCenter);
            if (!hideAptitude)
            {
                BuildAptitudeTableCell(row, aptitude, minAptitude, maxAptitude, false);
            }
        }

        private void BuildAptitudeTableCell(RectTransform parent, float aptitude, float minAptitude, float maxAptitude, bool hidden)
        {
            var cell = CreatePanel(parent, "AptitudeTableCell", BackgroundColor);
            SetLayout(cell, -1f, 33f, 1f, 0f);

            var track = CreatePanel(cell, "AptitudeTrack", new Color(0.045f, 0.033f, 0.022f, 1f));
            Stretch(track);
            track.offsetMin = new Vector2(4f, 8f);
            track.offsetMax = new Vector2(-4f, -8f);

            if (!hidden)
            {
                var fillObject = new GameObject("AptitudeFill", typeof(RectTransform), typeof(Image));
                fillObject.transform.SetParent(track, false);
                var fill = fillObject.GetComponent<RectTransform>();
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = new Vector2(CalculateAptitudeProgress(aptitude, minAptitude, maxAptitude), 1f);
                fill.offsetMin = Vector2.zero;
                fill.offsetMax = Vector2.zero;
                fillObject.GetComponent<Image>().color = new Color(0.95f, 0.62f, 0.16f, 1f);

                var shine = CreatePanel(fill, "AptitudeShine", new Color(1f, 0.95f, 0.58f, 0.32f));
                shine.anchorMin = new Vector2(0f, 0.52f);
                shine.anchorMax = Vector2.one;
                shine.offsetMin = Vector2.zero;
                shine.offsetMax = Vector2.zero;

                var bevel = CreatePanel(fill, "AptitudeBevel", new Color(0.45f, 0.23f, 0.055f, 0.36f));
                bevel.anchorMin = Vector2.zero;
                bevel.anchorMax = new Vector2(1f, 0.20f);
                bevel.offsetMin = Vector2.zero;
                bevel.offsetMax = Vector2.zero;
            }

            var text = AddOverlayText(
                cell,
                hidden ? "???" : FormatAptitude(aptitude) + "/" + FormatAptitude(maxAptitude),
                26,
                FontStyle.Bold,
                TextColor,
                TextAnchor.MiddleCenter);
            AddTextOutline(text);
        }

        private void BuildTableCell(RectTransform parent, string value, float width, Color background, Color textColor, TextAnchor anchor)
        {
            var cell = CreatePanel(parent, "TableCell", background);
            SetLayout(cell, width, 33f, width < 0f ? 1f : 0f, 0f);
            var text = AddOverlayText(cell, value, 26, FontStyle.Bold, textColor, anchor);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildMiniInfoCell(RectTransform parent, string label, string value)
        {
            var cell = CreatePanel(parent, "InfoCell", EmptyCardColor);
            var layout = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            var labelText = AddText(cell, label, 22, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(labelText.rectTransform, 72f, 28f, 0f, 0f);
            var valueText = AddText(cell, value, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(valueText.rectTransform, -1f, 28f, 1f, 0f);
        }

        private string GetTrainingButtonLabel(CharacterInstance character)
        {
            var cap = runtime.Training.GetCharacterLevelCap(runtime.State);
            if (character.Level >= cap)
            {
                return "上限 " + cap;
            }

            var cost = runtime.Training.GetUpgradeGoldCost(character.Level);
            return "升级 " + cost;
        }

        private string GetResetTrainingButtonLabel(CharacterInstance character)
        {
            var refund = runtime.Training.GetResetGoldRefund(character.Level);
            return character.Level <= 1 ? "重置" : "重置 +" + refund;
        }

        private void TrainCharacterFromDetail(CharacterInstance character)
        {
            var result = runtime.TrainCharacter(character.InstanceId);
            if (!result.Success)
            {
                AddLog("升级失败：" + result.Reason);
                ShowCharacterDetailModal(character);
                return;
            }

            SaveGameSilently();
            AddLog("升级 Lv." + result.NewLevel + " 金" + result.GoldCost, false);
            RefreshAll();
            ShowCharacterDetailModal(character);
        }

        private void ResetCharacterFromDetail(CharacterInstance character)
        {
            var result = runtime.ResetCharacter(character.InstanceId);
            if (!result.Success)
            {
                AddLog("重置失败：" + result.Reason);
                ShowCharacterDetailModal(character);
                return;
            }

            SaveGameSilently();
            AddLog("重置 Lv.1 返金" + result.GoldRefund, false);
            RefreshAll();
            ShowCharacterDetailModal(character);
        }

        private void DeployCharacterFromDetail(CharacterInstance character)
        {
            var empty = FindFirstEmptyFormationPosition();
            if (empty != null)
            {
                var result = runtime.DeployCharacter(character.InstanceId, FindAvailableTeamSlot(empty.Item1, empty.Item2), empty.Item1, empty.Item2);
                HandleTeamOperationResult(result);
                HideDetailModal();
                return;
            }

            pendingDeployCharacterId = character.InstanceId;
            activePanel = MainPanel.Team;
            HideDetailModal();
            RefreshAll();
        }

        private void UndeployCharacterFromDetail(CharacterInstance character)
        {
            var result = runtime.UndeployCharacter(character.InstanceId);
            HandleTeamOperationResult(result);
            HideDetailModal();
        }

        private void ReplaceDeployedCharacter(CharacterInstance target)
        {
            if (!IsSelectingTeamReplacement() || target == null)
            {
                return;
            }

            var result = runtime.DeployCharacter(pendingDeployCharacterId, target.TeamSlot, target.Row, target.Column);
            pendingDeployCharacterId = null;
            HandleTeamOperationResult(result);
        }

        private bool IsSelectingTeamReplacement()
        {
            return !string.IsNullOrWhiteSpace(pendingDeployCharacterId);
        }

        private void HandleTeamOperationResult(TeamOperationResult result)
        {
            if (result == null || !result.Success)
            {
                AddLog("队伍调整失败：" + (result == null ? "未知错误" : result.Reason));
                return;
            }

            pendingDeployCharacterId = null;
            SaveGameSilently();
            RefreshAll();
        }

        private void BuildStatCell(RectTransform parent, string label, string finalValue, string baseValue, float aptitudeValue, float minAptitudeValue, float maxAptitudeValue)
        {
            var cell = CreatePanel(parent, "StatCell", EmptyCardColor);
            var layout = cell.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 6, 6);
            layout.spacing = 3f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            AddText(cell, label, 26, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            BuildStatLine(cell, "最终", finalValue, TextColor);
            BuildStatLine(cell, "初值", baseValue, MutedTextColor);
            BuildAptitudeBar(cell, aptitudeValue, minAptitudeValue, maxAptitudeValue);
        }

        private void BuildStatLine(RectTransform parent, string label, string value, Color valueColor)
        {
            var row = CreateContainer(parent, "StatLine");
            SetLayout(row, -1f, 32f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            var labelText = AddText(row, label, 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(labelText.rectTransform, 62f, 32f, 0f, 0f);
            var valueText = AddText(row, value, 24, FontStyle.Bold, valueColor, TextAnchor.MiddleLeft);
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetLayout(valueText.rectTransform, -1f, 32f, 1f, 0f);
        }

        private void BuildAptitudeBar(RectTransform parent, float aptitudeValue, float minAptitudeValue, float maxAptitudeValue)
        {
            var row = CreateContainer(parent, "AptitudeLine");
            SetLayout(row, -1f, 40f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;

            var labelText = AddText(row, "资质", 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(labelText.rectTransform, 62f, 36f, 0f, 0f);

            var bar = CreatePanel(row, "AptitudeBar", BackgroundColor);
            SetLayout(bar, -1f, 36f, 1f, 0f);
            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(bar, false);
            var fill = fillObject.GetComponent<RectTransform>();
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(CalculateAptitudeProgress(aptitudeValue, minAptitudeValue, maxAptitudeValue), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            fillObject.GetComponent<Image>().color = AccentColor;

            var text = AddOverlayText(
                bar,
                FormatAptitude(aptitudeValue) + "/" + FormatAptitude(maxAptitudeValue),
                22,
                FontStyle.Bold,
                TextColor,
                TextAnchor.MiddleCenter);
            AddTextOutline(text);
        }

        private static float CalculateAptitudeProgress(float aptitudeValue, float minAptitudeValue, float maxAptitudeValue)
        {
            if (maxAptitudeValue <= minAptitudeValue)
            {
                return aptitudeValue >= maxAptitudeValue && maxAptitudeValue > 0f ? 1f : 0f;
            }

            return Mathf.Clamp01((aptitudeValue - minAptitudeValue) / (maxAptitudeValue - minAptitudeValue));
        }

        private static string FormatAptitude(float aptitude)
        {
            return RoundStat(aptitude).ToString();
        }

        private void BuildSkillIconCard(RectTransform parent, string skillId, Text description)
        {
            BuildSkillIconCard(parent, skillId, description, false, 1);
        }

        private void BuildSkillIconCard(RectTransform parent, string skillId, Text description, bool guaranteed)
        {
            BuildSkillIconCard(parent, skillId, description, guaranteed, 1);
        }

        private void BuildSkillIconCard(RectTransform parent, string skillId, Text description, bool guaranteed, int skillLevel)
        {
            BuildSkillIconCard(parent, skillId, description, guaranteed, skillLevel, false);
        }

        private void BuildSkillIconCard(RectTransform parent, string skillId, Text description, bool guaranteed, int skillLevel, bool includeUpgradeEffects)
        {
            var card = CreatePanel(parent, "SkillIconCard", ResolveSkillTierColor(skillId, guaranteed));
            var cardImage = card.GetComponent<Image>();
            cardImage.sprite = GetBattleCardShapeSprite();
            cardImage.type = Image.Type.Sliced;
            AddCardButton(card, delegate
            {
                description.text = GetSkillDescription(skillId, guaranteed, skillLevel, includeUpgradeEffects);
            });

            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 10, 8);
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            AddIconImage(card, ResolveSkillIconKey(skillId, guaranteed), 68f);
            AddText(card, skillLevel <= 0 ? "未解锁" : BuildSkillNameLevelLabel(skillId, skillLevel), 18, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
        }

        private void BuildEmptySkillSlot(RectTransform parent, int index)
        {
            var card = CreatePanel(parent, "EmptySkillSlot", new Color(0.10f, 0.085f, 0.06f, 1f));
            var cardImage = card.GetComponent<Image>();
            cardImage.sprite = GetBattleCardShapeSprite();
            cardImage.type = Image.Type.Sliced;
        }

        private void ShowDetailModal(string iconKey, string title, List<string> lines)
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

            var mask = CreatePanel(modalLayer, "ModalMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "DetailPanel", PanelColor);
            panel.anchorMin = new Vector2(0.08f, 0.22f);
            panel.anchorMax = new Vector2(0.92f, 0.78f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(panel, "Header");
            SetLayout(header, -1f, 72f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 12f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, iconKey, 58f);
            var titleText = AddText(header, title, 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(titleText.rectTransform, -1f, 68f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, HideDetailModal);

            foreach (var line in lines)
            {
                AddText(panel, line, 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            }
        }

        private void ShowSimpleModal(string title, string body)
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

            var mask = CreatePanel(modalLayer, "SimpleModalMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "SimpleModalPanel", PanelColor);
            panel.anchorMin = new Vector2(0.07f, 0.18f);
            panel.anchorMax = new Vector2(0.93f, 0.82f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 20, 20);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var header = CreateContainer(panel, "Header");
            SetLayout(header, -1f, 64f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            var titleText = AddText(header, title, 34, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(titleText.rectTransform, -1f, 60f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, HideDetailModal);

            var bodyText = AddText(panel, body, 25, FontStyle.Bold, TextColor, TextAnchor.UpperLeft);
            SetLayout(bodyText.rectTransform, -1f, -1f, 1f, 1f);
        }

        private void HideDetailModal()
        {
            if (modalLayer == null)
            {
                return;
            }

            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(false);
        }

        private void TryShowEntryStory(TowerStageRecord stage)
        {
            if (stage == null || battlePlaying || suppressEntryStory || activePanel != MainPanel.Tower)
            {
                return;
            }

            if (lastEntryStoryStage == stage.StageId)
            {
                return;
            }

            lastEntryStoryStage = stage.StageId;
            ShowNarrativeBanner(GetStageDisplayTitle(stage) + "\n" + GetTowerStoryText("ENTRY", stage.StageId), 4.2f);
        }

        private void ShowTowerStoryArchive()
        {
            if (modalLayer == null || runtime == null || runtime.State == null)
            {
                return;
            }

            var stage = runtime.Store.TowerStageById[runtime.State.CurrentStage];
            ClearChildren(modalLayer);
            modalLayer.gameObject.SetActive(true);

            var mask = CreatePanel(modalLayer, "StoryArchiveMask", new Color(0f, 0f, 0f, 0.58f));
            Stretch(mask);
            var maskButton = mask.gameObject.AddComponent<Button>();
            maskButton.targetGraphic = mask.GetComponent<Image>();
            maskButton.onClick.AddListener(HideDetailModal);

            var panel = CreatePanel(modalLayer, "StoryArchivePanel", PanelColor);
            panel.anchorMin = new Vector2(0.07f, 0.15f);
            panel.anchorMax = new Vector2(0.93f, 0.85f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            var header = CreateContainer(panel, "StoryArchiveHeader");
            SetLayout(header, -1f, 74f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 12f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, "tower", 58f);
            var title = AddText(header, Tr("TXT_UI_TOWER_ARCHIVE"), 40, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(title.rectTransform, -1f, 68f, 1f, 0f);
            CreateTextButton(header, "×", 58f, 58f, AccentColor, HideDetailModal);

            AddStoryArchiveBlock(panel, Tr("TXT_UI_ENTRY_RECORD"), GetStageDisplayTitle(stage), GetTowerStoryText("ENTRY", stage.StageId));
            AddStoryArchiveBlock(panel, Tr("TXT_UI_BOSS_ECHO"), Tr("TXT_UI_BEFORE_BOSS"), GetTowerStoryText("BOSS", stage.StageId));
            AddStoryArchiveBlock(panel, Tr("TXT_UI_BOSS_LINE_LABEL"), Tr("TXT_UI_BOSS_BATTLE_START"), GetTowerStoryText("BOSS_LINE", stage.StageId));
        }

        private void AddStoryArchiveBlock(RectTransform parent, string label, string title, string body)
        {
            var block = CreatePanel(parent, "StoryArchiveBlock", EmptyCardColor);
            SetLayout(block, -1f, 164f, 1f, 0f);
            var layout = block.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 12);
            layout.spacing = 4f;
            AddText(block, label + " · " + title, 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            var text = AddText(block, body, 28, FontStyle.Normal, TextColor, TextAnchor.UpperLeft);
            SetLayout(text.rectTransform, -1f, 92f, 1f, 0f);
        }

        private void ShowNarrativeBanner(string message, float seconds)
        {
            if (planeBattleHudText != null)
            {
                if (narrativeBannerCoroutine != null)
                {
                    StopCoroutine(narrativeBannerCoroutine);
                }

                if (activeChatterBubbleCoroutine != null)
                {
                    StopCoroutine(activeChatterBubbleCoroutine);
                    RestorePlaneBattleHudText();
                }

                narrativeBannerCoroutine = StartCoroutine(ShowPlaneHudNarrativeLine(message, seconds));
                return;
            }

            if (narrativeLayer == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (narrativeBannerCoroutine != null)
            {
                StopCoroutine(narrativeBannerCoroutine);
            }

            narrativeBannerCoroutine = StartCoroutine(ShowNarrativeBannerRoutine(message, seconds));
        }

        private IEnumerator ShowNarrativeBannerRoutine(string message, float seconds)
        {
            ClearChildren(narrativeLayer);

            var banner = CreatePanel(narrativeLayer, "NarrativeBanner", new Color(0.09f, 0.06f, 0.035f, 0.95f));
            banner.anchorMin = new Vector2(0.07f, 1f);
            banner.anchorMax = new Vector2(0.93f, 1f);
            banner.pivot = new Vector2(0.5f, 1f);
            banner.anchoredPosition = new Vector2(0f, -136f);
            banner.sizeDelta = new Vector2(0f, 164f);

            var layout = banner.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 16, 16);
            layout.spacing = 6f;
            var text = AddText(banner, message, 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 132f, 1f, 0f);

            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(Mathf.Max(1f, seconds)));
            ClearChildren(narrativeLayer);
            narrativeBannerCoroutine = null;
        }

        private IEnumerator ShowPlaneHudNarrativeLine(string message, float seconds)
        {
            yield return ShowPlaneHudLine("", message, Mathf.Max(1f, seconds));
            narrativeBannerCoroutine = null;
        }

        private string GetStageDisplayTitle(TowerStageRecord stage)
        {
            if (stage == null)
            {
                throw new InvalidOperationException("Missing tower stage.");
            }

            var stageName = runtime.Language.Get(stage.NameTextId);
            return stageName;
        }

        private string GetTowerStoryText(string kind, int stageId)
        {
            var text = runtime.Language.Get("TXT_TOWER_STORY_STAGE_" + stageId + "_" + kind);
            return text;
        }

        private string Tr(string textId)
        {
            if (runtime == null || runtime.Language == null)
            {
                throw new InvalidOperationException("Language service is not initialized.");
            }

            return runtime.Language.Get(textId);
        }

        private void BuildWorkbenchSlot(RectTransform parent, string title, string iconKey, string value)
        {
            var slot = CreatePanel(parent, "WorkbenchSlot", EmptyCardColor);
            var layout = slot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 18, 18);
            layout.spacing = 10f;
            AddIconImage(slot, iconKey, 58f);
            AddText(slot, title, 24, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            AddText(slot, value, 22, FontStyle.Normal, TextColor, TextAnchor.MiddleCenter);
        }

        private void BuildEmptyCard(RectTransform parent, string title, string hint, string iconKey, float height)
        {
            var card = CreatePanel(parent, "EmptyCard", EmptyCardColor);
            SetLayout(card, -1f, height, 1f, 0f);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 18, 18);
            layout.spacing = 8f;
            AddIconImage(card, iconKey, 52f);
            AddText(card, title, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            AddText(card, hint, 20, FontStyle.Normal, MutedTextColor, TextAnchor.MiddleCenter);
        }

        private void BuildCompactBagEmptyCard(RectTransform parent, string title, string hint)
        {
            var card = CreatePanel(parent, "CompactBagEmptyCard", EmptyCardColor);
            SetLayout(card, -1f, 96f, 1f, 0f);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 6, 6);
            layout.spacing = 1f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            AddIconImage(card, "bag", 30f);
            var titleText = AddCompactText(card, title, 15, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            SetLayout(titleText.rectTransform, -1f, 20f, 1f, 0f);
            var hintText = AddCompactText(card, hint, 12, FontStyle.Normal, MutedTextColor, TextAnchor.MiddleCenter);
            SetLayout(hintText.rectTransform, -1f, 16f, 1f, 0f);
        }

        private void AddSectionHeader(RectTransform parent, string title, string iconKey)
        {
            var row = CreateContainer(parent, "SectionHeader");
            SetLayout(row, -1f, 62f, 1f, 0f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlHeight = true;
            AddIconImage(row, iconKey, 46f);
            var text = AddText(row, title, 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            SetLayout(text.rectTransform, -1f, 54f, 1f, 0f);
        }

        private void AddPlainSectionHeader(RectTransform parent, string title)
        {
            var row = CreateContainer(parent, "PlainSectionHeader");
            SetLayout(row, -1f, TeamSectionHeaderHeight, 1f, 0f);
            var text = AddText(row, title, 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
        }

        private RectTransform CreateScrollGrid(RectTransform parent, string name, float height, int columns)
        {
            var scroll = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scroll.transform.SetParent(parent, false);
            var scrollRect = scroll.GetComponent<RectTransform>();
            SetLayout(scrollRect, -1f, height, 1f, height < 0f ? 1f : 0f);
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

            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.spacing = columns >= 6 ? new Vector2(8f, 8f) : new Vector2(12f, 12f);
            grid.padding = columns >= 6 ? new RectOffset(8, 8, 8, 8) : new RectOffset(12, 12, 12, 12);
            grid.cellSize = columns >= 6
                ? new Vector2(158f, 158f)
                : new Vector2(columns == 2 ? 470f : 310f, 180f);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollComponent = scroll.GetComponent<ScrollRect>();
            scrollComponent.viewport = viewport;
            scrollComponent.content = content;
            scrollComponent.horizontal = false;
            scrollComponent.vertical = true;
            scrollComponent.movementType = ScrollRect.MovementType.Clamped;
            scrollComponent.scrollSensitivity = name == "CodexList" ? 42f : 36f;
            scrollComponent.inertia = true;
            scrollComponent.decelerationRate = name == "CodexList" ? 0.18f : 0.12f;
            return content;
        }

        private void AddTwoColumnGrid(RectTransform parent, int rows)
        {
            var grid = parent.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.spacing = new Vector2(12f, 12f);
            grid.cellSize = new Vector2(490f, rows <= 2 ? 130f : 115f);
        }

        private static void FillSingleChild(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 0f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
        }

        private Button CreateIconButton(RectTransform parent, string label, string iconKey, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, -1f, 88f, 1f, 0f);
            AddImage(buttonObject, color);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 3f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            AddIconImage(buttonRect, iconKey, 38f);
            AddText(buttonRect, label, 30, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            return button;
        }

        private Button AddCardButton(RectTransform target, UnityEngine.Events.UnityAction onClick)
        {
            var button = target.gameObject.GetComponent<Button>();
            if (button == null)
            {
                button = target.gameObject.AddComponent<Button>();
            }

            button.targetGraphic = target.gameObject.GetComponent<Image>();
            AddButtonClick(button, onClick);
            return button;
        }

        private Button CreateNavButton(RectTransform parent, string label, string iconKey, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "NavButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, -1f, -1f, 1f, 1f);
            AddImage(buttonObject, color);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(2, 2, 4, 4);
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var icon = AddIconImage(buttonRect, iconKey, 96f, 96f);
            if (icon != null)
            {
                icon.preserveAspect = true;
            }
            return button;
        }

        private Button CreateSquareIconButton(RectTransform parent, string iconKey, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(iconKey + "IconButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, 60f, 60f, 0f, 0f);
            AddImage(buttonObject, color);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            AddIconImage(buttonRect, iconKey, 42f);
            return button;
        }

        private Button CreateTextButton(RectTransform parent, string label, float width, float height, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, width, height, 0f, 0f);
            AddImage(buttonObject, color);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);
            var text = AddStyledText(buttonRect, label, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Button);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return button;
        }

        private Button CreateCompactTextButton(RectTransform parent, string label, float width, float height, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, width, height, 0f, 0f);
            AddImage(buttonObject, color);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);
            var text = AddStyledText(buttonRect, label, 18, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Button);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return button;
        }

        private Button CreateBattleTagButton(RectTransform parent, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "BattleTag", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetFixedLayout(buttonRect, 58f, 58f);
            var image = AddImage(buttonObject, color);
            image.sprite = CreateCircleSprite(color, new Color(0.08f, 0.05f, 0.03f, 1f));
            image.type = Image.Type.Simple;

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            AddButtonClick(button, onClick);

            var text = AddCompactText(buttonRect, label, 19, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            ApplyUiTextStyle(text, UiTextStyle.Button, UiTextSurface.Button);
            return button;
        }

        private void AddButtonClick(Button button, UnityEngine.Events.UnityAction onClick)
        {
            if (button == null)
            {
                return;
            }

            button.onClick.AddListener(delegate
            {
                CancelDungeonResultCountdown();
                if (onClick != null)
                {
                    onClick.Invoke();
                }
            });
        }

        private Image AddIconImage(RectTransform parent, string iconKey, float size)
        {
            return AddIconImage(parent, iconKey, size, size);
        }

        private Image AddIconImage(RectTransform parent, string iconKey, float width, float height)
        {
            if (parent == null)
            {
                return null;
            }

            var imageObject = new GameObject(iconKey + "Icon", typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            var rect = imageObject.GetComponent<RectTransform>();
            SetFixedLayout(rect, width, height);
            var image = imageObject.GetComponent<Image>();
            if (icons.TryGetValue(iconKey, out var sprite))
            {
                if (image != null)
                {
                    image.sprite = sprite;
                    image.preserveAspect = true;
                    image.color = Color.white;
                }
            }
            else
            {
                if (image != null)
                {
                    image.color = AccentColor;
                }
            }

            return image;
        }

        private Text AddText(RectTransform parent, string value, int size, FontStyle style, Color color, TextAnchor anchor)
        {
            var textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = ResolveUiFont();
            text.fontSize = string.IsNullOrEmpty(value) ? size : Math.Max(size, MinReadableFontSize);
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(text.rectTransform, -1f, text.fontSize + 10f, 1f, 0f);
            ApplyUiTextStyle(text, ResolveDefaultUiTextStyle(style), UiTextSurface.Dark);
            return text;
        }

        private Text AddStyledText(RectTransform parent, string value, int size, FontStyle fontStyle, Color color, TextAnchor anchor, UiTextStyle style, UiTextSurface surface)
        {
            var text = AddText(parent, value, size, fontStyle, color, anchor);
            ApplyUiTextStyle(text, style, surface);
            return text;
        }

        private Text AddCompactText(RectTransform parent, string value, int size, FontStyle style, Color color, TextAnchor anchor)
        {
            var textObject = new GameObject("CompactText", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = ResolveUiFont();
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            SetLayout(text.rectTransform, -1f, size + 8f, 1f, 0f);
            ApplyUiTextStyle(text, ResolveDefaultUiTextStyle(style), UiTextSurface.Dark);
            return text;
        }

        private Text AddStyledCompactText(RectTransform parent, string value, int size, FontStyle fontStyle, Color color, TextAnchor anchor, UiTextStyle style)
        {
            return AddStyledCompactText(parent, value, size, fontStyle, color, anchor, style, UiTextSurface.Dark);
        }

        private Text AddStyledCompactText(RectTransform parent, string value, int size, FontStyle fontStyle, Color color, TextAnchor anchor, UiTextStyle style, UiTextSurface surface)
        {
            var text = AddCompactText(parent, value, size, fontStyle, color, anchor);
            ApplyUiTextStyle(text, style, surface);
            return text;
        }

        private Text AddOverlayText(RectTransform parent, string value, int size, FontStyle style, Color color, TextAnchor anchor)
        {
            var textObject = new GameObject("OverlayText", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var rect = textObject.GetComponent<RectTransform>();
            Stretch(rect);
            var layout = textObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            var text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = ResolveUiFont();
            text.fontSize = string.IsNullOrEmpty(value) ? size : Math.Max(size, MinReadableFontSize);
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            ApplyUiTextStyle(text, ResolveDefaultUiTextStyle(style), UiTextSurface.Dark);
            return text;
        }

        private static void AddTextOutline(Text text)
        {
            ApplyUiTextStyle(text, UiTextStyle.StatLabel, UiTextSurface.Dark);
        }

        private static Font ResolveUiFont()
        {
            if (cachedUiFont != null)
            {
                return cachedUiFont;
            }

            cachedUiFont = Resources.Load<Font>("UI/Fonts/FusionPixel12zhHans");
            return cachedUiFont != null
                ? cachedUiFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static UiTextStyle ResolveDefaultUiTextStyle(FontStyle fontStyle)
        {
            return fontStyle == FontStyle.Bold || fontStyle == FontStyle.BoldAndItalic
                ? UiTextStyle.StatLabel
                : UiTextStyle.Body;
        }

        private static void ApplyUiTextStyle(Text text, UiTextStyle style)
        {
            ApplyUiTextStyle(text, style, UiTextSurface.Dark);
        }

        private static void ApplyUiTextStyle(Text text, UiTextStyle style, UiTextSurface surface)
        {
            if (text == null)
            {
                return;
            }

            if (style == UiTextStyle.MainTitle
                || style == UiTextStyle.EmphasisValue
                || style == UiTextStyle.StatLabel
                || style == UiTextStyle.StatValue
                || style == UiTextStyle.StatBonus
                || style == UiTextStyle.Button)
            {
                text.fontStyle = FontStyle.Bold;
            }

            var effect = text.gameObject.GetComponent<PixelTextEffect>();
            if (effect == null)
            {
                effect = text.gameObject.AddComponent<PixelTextEffect>();
            }

            effect.OutlineColor = ResolveUiTextOutlineColor(style, surface);
            effect.OutlineDistance = ResolveUiTextOutlineDistance(style);
            effect.ShadowColor = ResolveUiTextShadowColor(surface);
            effect.ShadowDistance = ResolveUiTextShadowDistance(style);
            effect.UseShadow = true;
            effect.Refresh();
        }

        private static Color ResolveUiTextOutlineColor(UiTextStyle style, UiTextSurface surface)
        {
            if (surface == UiTextSurface.Light)
            {
                return style == UiTextStyle.Body
                    ? new Color(1f, 0.94f, 0.78f, 0.70f)
                    : new Color(1f, 0.96f, 0.82f, 0.88f);
            }

            if (surface == UiTextSurface.Button)
            {
                return new Color(0.05f, 0.035f, 0.018f, 0.92f);
            }

            if (style == UiTextStyle.Body)
            {
                return new Color(0.04f, 0.03f, 0.02f, 0.92f);
            }

            return new Color(0.025f, 0.018f, 0.012f, 1f);
        }

        private static Vector2 ResolveUiTextOutlineDistance(UiTextStyle style)
        {
            if (style == UiTextStyle.Body)
            {
                return new Vector2(1.5f, 1.5f);
            }

            if (style == UiTextStyle.Hint)
            {
                return new Vector2(2f, 2f);
            }

            return new Vector2(2.5f, 2.5f);
        }

        private static Color ResolveUiTextShadowColor(UiTextSurface surface)
        {
            if (surface == UiTextSurface.Light)
            {
                return new Color(0.35f, 0.22f, 0.10f, 0.24f);
            }

            return new Color(0f, 0f, 0f, 0.50f);
        }

        private static Vector2 ResolveUiTextShadowDistance(UiTextStyle style)
        {
            if (style == UiTextStyle.Body)
            {
                return new Vector2(1.5f, -1.5f);
            }

            return new Vector2(2f, -2f);
        }

        private RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            var panelObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(parent, false);
            AddImage(panelObject, color);
            return panelObject.GetComponent<RectTransform>();
        }

        private RectTransform CreateContainer(Transform parent, string name)
        {
            var container = new GameObject(name, typeof(RectTransform));
            container.transform.SetParent(parent, false);
            return container.GetComponent<RectTransform>();
        }

        private void AddMainSectionFrame(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            var frame = CreatePanel(parent, "MainSectionFrame", TransparentColor);
            Stretch(frame);
            var layout = frame.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var image = frame.GetComponent<Image>();
            image.sprite = GetBattleCardBorderSprite();
            image.type = Image.Type.Sliced;
            image.color = MainSectionBorderColor;
            image.raycastTarget = false;

            var inner = CreatePanel(parent, "MainSectionInnerFrame", TransparentColor);
            Stretch(inner);
            SetOffset(inner, 4f, 4f, -4f, -4f);
            var innerLayout = inner.gameObject.AddComponent<LayoutElement>();
            innerLayout.ignoreLayout = true;
            var innerImage = inner.GetComponent<Image>();
            innerImage.sprite = GetBattleCardInnerBorderSprite();
            innerImage.type = Image.Type.Sliced;
            innerImage.color = MainSectionInnerBorderColor;
            innerImage.raycastTarget = false;

            frame.SetAsLastSibling();
            inner.SetAsLastSibling();
        }

        private static Image AddImage(GameObject target, Color color)
        {
            var image = target.GetComponent<Image>();
            if (image == null)
            {
                image = target.AddComponent<Image>();
            }

            image.color = color;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void UseCenterScalePivot(RectTransform rect)
        {
            if (rect == null)
            {
                return;
            }

            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        private static void SetOffset(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static void SetLayout(RectTransform rect, float preferredWidth, float preferredHeight, float flexibleWidth, float flexibleHeight)
        {
            var element = rect.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = rect.gameObject.AddComponent<LayoutElement>();
            }

            if (preferredWidth >= 0f)
            {
                element.preferredWidth = preferredWidth;
            }

            if (preferredHeight >= 0f)
            {
                element.preferredHeight = preferredHeight;
            }

            element.flexibleWidth = flexibleWidth;
            element.flexibleHeight = flexibleHeight;
        }

        private static void SetFixedHeightLayout(RectTransform rect, float height)
        {
            SetLayout(rect, -1f, height, 1f, 0f);
            var element = rect.GetComponent<LayoutElement>();
            if (element != null)
            {
                element.minHeight = height;
            }
        }

        private static void SetFixedLayout(RectTransform rect, float width, float height)
        {
            SetLayout(rect, width, height, 0f, 0f);
            SetRectSize(rect, width, height);
        }

        private static void SetRectSize(RectTransform rect, float width, float height)
        {
            var size = rect.sizeDelta;
            if (width >= 0f)
            {
                size.x = width;
            }

            if (height >= 0f)
            {
                size.y = height;
            }

            rect.sizeDelta = size;
        }

        private static void ClearChildren(Transform parent)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private static void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private string GetBattleRoundLabel()
        {
            if (!battlePlaying)
            {
                return "待机";
            }

            return FormatBattleTimer();
        }

        private string FormatBattleTimer()
        {
            var totalSeconds = Mathf.Max(0, Mathf.CeilToInt(battleTimerRemaining));
            return (totalSeconds / 60) + ":" + (totalSeconds % 60).ToString("00");
        }

        private bool TickBattleTimer(float deltaSeconds)
        {
            if (!battlePlaying || battlePreparing || battleTimeLimitReached)
            {
                return battleTimeLimitReached;
            }

            battleTimerRemaining = Mathf.Max(0f, battleTimerRemaining - Mathf.Max(0f, deltaSeconds));
            if (battleRoundText != null)
            {
                battleRoundText.text = FormatBattleTimer();
            }

            if (battleTimerRemaining > 0f)
            {
                return false;
            }

            battleTimeLimitReached = true;
            AddLog("战斗超时，挑战失败", false);
            return true;
        }

        private float GetBattlePlaybackDelta(float deltaSeconds)
        {
            return Mathf.Max(0f, deltaSeconds) * BattleBaseAnimationSpeed * GetTowerPlaybackSpeed();
        }

        private float GetBattleTimerDelta(float deltaSeconds)
        {
            return Mathf.Max(0f, deltaSeconds) * GetTowerPlaybackSpeed();
        }

        private float GetTowerPlaybackSpeed()
        {
            return Mathf.Clamp(battlePlaybackSpeed, 1f, 5f);
        }

        private float GetTowerPlaybackDelta(float deltaSeconds)
        {
            return Mathf.Max(0f, deltaSeconds) * GetTowerPlaybackSpeed();
        }

        private float GetScaledTowerWaitSeconds(float seconds)
        {
            return Mathf.Max(0.01f, Mathf.Max(0f, seconds) / GetTowerPlaybackSpeed());
        }

        private void StartAutomaticTowerRun()
        {
            if (runtime == null || runtime.State == null || dungeonBattlePlaying)
            {
                return;
            }

            autoMonsterRunning = true;
            EnsureBattleDriver();
        }

        public void EnsureTowerAutomationRunning()
        {
            if (dungeonBattlePlaying)
            {
                return;
            }

            StartAutomaticTowerRun();
        }

        private void ResetCurrentStageRunForOnlineEntry()
        {
            if (runtime == null || runtime.State == null || battlePlaying || activeBattle != null)
            {
                return;
            }

            runtime.State.StageProgress = 0;
            runtime.State.BattleCarryovers.Clear();
        }

        private IEnumerator BattleDriver()
        {
            while (autoMonsterRunning)
            {
                if (autoMonsterRunning)
                {
                    if (runtime.CanChallengeBoss())
                    {
                        pendingMonsterTravel = false;
                        AddLog("进度已满，自动挑战首领", false);
                        yield return PlayBattle(true);
                        if (!lastBattlePlayerWon)
                        {
                            AddLog("首领战失败，退回本层第1小关", false);
                        }

                        continue;
                    }

                    yield return PlayBattle(false);
                    if (!lastBattlePlayerWon)
                    {
                        AddLog("小关失败，退回本层第1小关", false);
                    }
                }
            }

            battleCoroutine = null;
            RefreshAutoTowerUi();
        }

        private void EnsureBattleDriver()
        {
            if (battleCoroutine == null)
            {
                battleCoroutine = StartCoroutine(BattleDriver());
            }
        }

        private IEnumerator PlayBattle(bool boss)
        {
            lastBattlePlayerWon = false;
            lastBattleWasBoss = boss;
            if (battlePlaying)
            {
                yield break;
            }

            TowerRunResult run;
            try
            {
                run = boss ? runtime.CreateBossBattle() : runtime.CreateMonsterBattle();
                if (run.BossLocked)
                {
                    AddLog("BOSS 未解锁", false);
                    yield break;
                }
            }
            catch (Exception ex)
            {
                AddLog((boss ? "BOSS" : "Monster") + " error: " + ex.Message, false);
                yield break;
            }

            activeBattle = run;
            ClearPersistentCorpseLootDrops();
            CaptureBattleHpSnapshot(run.Battle);
            ResetBattleRuntimeStats(run.Battle);
            bossBattleActive = boss;
            battlePlaying = true;
            battlePreparing = true;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            battleTimerRemaining = BattleTimeLimitSeconds;
            displayRound = BattlePrepareSeconds;
            RefreshAutoTowerUi();
            EnsureActiveBattleViews(run.Battle);

            var entryNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_ENTER"), null, 1.25f));
            yield return AnimateEnemyBattleEntry();
            yield return entryNotice;
            yield return ShowPreBattleFaceOffChatter();

            battlePreparing = false;
            displayRound = 1;
            if (battleRoundText != null)
            {
                battleRoundText.text = GetBattleRoundLabel();
            }

            yield return AnimateBattle(run.Battle);

            var interruptedMonster = battleInterrupted && !bossBattleActive;
            var timedOut = battleTimeLimitReached;
            var battleForSettlement = timedOut
                ? CreateTimedOutBattleResult(run.Battle)
                : interruptedMonster ? CreateInterruptedBattleResult(run.Battle) : run.Battle;
            lastBattlePlayerWon = battleForSettlement.Status == BattleResultStatus.PlayerWin;
            lastBattleWasBoss = bossBattleActive;
            RewardResult rewards = bossBattleActive
                ? runtime.SettleBossBattle(battleForSettlement)
                : runtime.SettleMonsterBattle(battleForSettlement);
            run.Rewards = rewards;
            SaveGameSilently();
            RefreshStatus();
            if (battleForSettlement.Status == BattleResultStatus.EnemyWin)
            {
                var defeatNotice = StartCoroutine(ShowBattleHudNotice(Tr("TXT_UI_BATTLE_LOSE"), null, 1.8f));
                yield return AnimateBattleDefeatFade();
                yield return defeatNotice;
            }
            else
            {
                yield return ShowBattleHudNotice(Tr("TXT_UI_BATTLE_WIN"), rewards, 1.8f);
                if (bossBattleActive && rewards != null && rewards.AccountLevelUp)
                {
                    yield return AnimateLegionLevelReward(rewards);
                }
            }

            ClearPersistentCorpseLootDrops();

            var showSettlement = !interruptedMonster;
            var wasBossBattle = bossBattleActive;
            if (!interruptedMonster)
            {
                AddBattleLog(wasBossBattle ? "BOSS战" : "小怪战", run, false);
            }

            activeBattle = null;
            battleCurrentHpByUnitId.Clear();
            battleActionGaugeByUnitId.Clear();
            battleStatsByUnitId.Clear();
            StopBattleActionGaugeAnimations();
            var showBossResult = showSettlement && wasBossBattle;
            bossBattleActive = false;
            battlePlaying = false;
            battlePreparing = false;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            battleTimerRemaining = 0f;
            displayRound = 0;
            var canShowTowerTravel = activePanel == MainPanel.Tower
                && (modalLayer == null || !modalLayer.gameObject.activeSelf);
            RefreshAutoTowerUi();

            if (canShowTowerTravel)
            {
                yield return AnimateTowerForwardStepWithChatter(TowerTravelSeconds);
            }
            else
            {
                yield return new WaitForSeconds(GetScaledTowerWaitSeconds(TowerTravelSeconds));
            }

            if (showBossResult)
            {
                RefreshAutoTowerUi();
            }
        }

        private IEnumerator ShowBattleHudNotice(string message, RewardResult rewards, float seconds)
        {
            var noticeParent = planeBattleHudRoot != null ? planeBattleHudRoot : statusRoot;
            if (noticeParent == null)
            {
                yield return ShowTowerPerspectiveText(message, seconds);
                yield break;
            }

            ClearTopBattleNotice();

            var notice = CreatePanel(noticeParent, "TopBattleNotice", new Color(0.035f, 0.025f, 0.018f, 0.86f));
            topBattleNotice = notice;
            ApplyBattleCardShape(notice, new Color(0.035f, 0.025f, 0.018f, 0.86f));
            var noticeImage = notice.GetComponent<Image>();
            noticeImage.raycastTarget = false;
            notice.anchorMin = planeBattleHudRoot != null ? new Vector2(0f, 0.04f) : new Vector2(0.18f, 0.12f);
            notice.anchorMax = planeBattleHudRoot != null ? new Vector2(1f, 0.96f) : new Vector2(0.82f, 0.88f);
            notice.offsetMin = planeBattleHudRoot != null ? new Vector2(8f, 0f) : Vector2.zero;
            notice.offsetMax = planeBattleHudRoot != null ? new Vector2(-8f, 0f) : Vector2.zero;
            notice.SetAsLastSibling();
            var layoutElement = notice.gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
            var canvasGroup = notice.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            if (planeBattleHudRoot != null)
            {
                var hasRewards = HasHudRewards(rewards);
                var text = AddCompactText(notice, message, 27, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
                text.raycastTarget = false;
                text.rectTransform.anchorMin = new Vector2(0.04f, 0.10f);
                text.rectTransform.anchorMax = hasRewards ? new Vector2(0.66f, 0.90f) : new Vector2(0.96f, 0.90f);
                text.rectTransform.offsetMin = Vector2.zero;
                text.rectTransform.offsetMax = Vector2.zero;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Truncate;
                AddTextOutline(text);

                if (hasRewards)
                {
                    var rewardRoot = CreateContainer(notice, "TopBattleNoticeRewards");
                    rewardRoot.anchorMin = new Vector2(0.66f, 0.10f);
                    rewardRoot.anchorMax = new Vector2(0.96f, 0.90f);
                    rewardRoot.offsetMin = Vector2.zero;
                    rewardRoot.offsetMax = Vector2.zero;
                    var rewardLayout = rewardRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
                    rewardLayout.padding = new RectOffset(0, 0, 0, 0);
                    rewardLayout.spacing = 10f;
                    rewardLayout.childAlignment = TextAnchor.MiddleRight;
                    rewardLayout.childControlHeight = true;
                    rewardLayout.childControlWidth = false;
                    rewardLayout.childForceExpandHeight = true;
                    rewardLayout.childForceExpandWidth = false;
                    BuildHudRewardIcons(rewardRoot, rewards);
                }
            }
            else
            {
                var layout = notice.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(18, 18, 8, 8);
                layout.spacing = 12f;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlHeight = true;
                layout.childControlWidth = false;
                layout.childForceExpandHeight = true;
                layout.childForceExpandWidth = false;

                var text = AddCompactText(notice, message, 25, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
                SetLayout(text.rectTransform, 360f, -1f, 0f, 1f);
                text.raycastTarget = false;
                AddTextOutline(text);

                BuildHudRewardIcons(notice, rewards);
            }

            yield return AnimatePlaneBattleNotice(notice, canvasGroup, Mathf.Max(0.8f, seconds));

            if (notice != null)
            {
                Destroy(notice.gameObject);
            }

            if (topBattleNotice == notice)
            {
                topBattleNotice = null;
            }
        }

        private IEnumerator AnimatePlaneBattleNotice(RectTransform notice, CanvasGroup canvasGroup, float seconds)
        {
            if (notice == null || canvasGroup == null)
            {
                yield break;
            }

            var start = new Vector2(0f, -32f);
            var middle = Vector2.zero;
            var end = new Vector2(0f, 22f);
            var enterSeconds = PlaneBattleNoticeEnterSeconds;
            var exitSeconds = PlaneBattleNoticeExitSeconds;

            notice.anchoredPosition = start;
            canvasGroup.alpha = 0f;
            for (var elapsed = 0f; elapsed < enterSeconds; elapsed += GetTowerPlaybackDelta(Time.deltaTime))
            {
                if (notice == null)
                {
                    yield break;
                }

                var t = Mathf.Clamp01(elapsed / enterSeconds);
                var k = EaseOutCubic(t);
                notice.anchoredPosition = Vector2.Lerp(start, middle, k);
                canvasGroup.alpha = Mathf.Lerp(0f, 1f, k);
                yield return null;
            }

            if (notice == null)
            {
                yield break;
            }

            notice.anchoredPosition = middle;
            canvasGroup.alpha = 1f;
            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(Mathf.Max(0.05f, seconds)));

            for (var elapsed = 0f; elapsed < exitSeconds; elapsed += GetTowerPlaybackDelta(Time.deltaTime))
            {
                if (notice == null)
                {
                    yield break;
                }

                var t = Mathf.Clamp01(elapsed / exitSeconds);
                var k = EaseInCubic(t);
                notice.anchoredPosition = Vector2.Lerp(middle, end, k);
                canvasGroup.alpha = 1f - k;
                yield return null;
            }
        }

        private void BuildHudRewardIcons(RectTransform parent, RewardResult rewards)
        {
            if (parent == null || rewards == null)
            {
                return;
            }

            if (rewards.Gold > 0)
            {
                BuildHudRewardIcon(parent, "gold", AccentColor, rewards.Gold.ToString());
            }

            if (rewards.Diamond > 0)
            {
                BuildHudRewardIcon(parent, "diamond", new Color(0.36f, 0.88f, 1f, 1f), rewards.Diamond.ToString());
            }

            foreach (var character in rewards.Characters)
            {
                BuildHudRewardIcon(parent, "team", ElementIconColor(character.Element), "1");
            }

            foreach (var prestige in rewards.FamilyPrestiges)
            {
                if (prestige != null && prestige.Amount > 0)
                {
                    BuildHudRewardIcon(parent, "fusion", PurpleColor, prestige.Amount.ToString());
                }
            }

            if (rewards.AccountLevelRewardItems > 0)
            {
                BuildHudRewardIcon(parent, "legion", AccentColor, rewards.AccountLevelRewardItems.ToString());
            }

            foreach (var book in rewards.InscriptionBooks)
            {
                if (book != null)
                {
                    BuildHudRewardIcon(parent, "book", QualityColor(ResolveInscriptionBookQualityId(book.InscriptionBookId)), Math.Max(1, book.Count).ToString());
                }
            }
        }

        private static bool HasHudRewards(RewardResult rewards)
        {
            if (rewards == null)
            {
                return false;
            }

            return rewards.Gold > 0
                || rewards.Diamond > 0
                || rewards.Characters.Count > 0
                || rewards.FamilyPrestiges.Count > 0
                || rewards.AccountLevelRewardItems > 0
                || rewards.InscriptionBooks.Count > 0;
        }

        private void BuildHudRewardIcon(RectTransform parent, string iconKey, Color color, string count)
        {
            var item = CreateContainer(parent, "HudRewardIcon");
            SetFixedLayout(item, 74f, 48f);
            var icon = CreatePanel(item, "Icon", color);
            icon.GetComponent<Image>().raycastTarget = false;
            icon.anchorMin = new Vector2(0f, 0.08f);
            icon.anchorMax = new Vector2(0.58f, 0.92f);
            icon.offsetMin = Vector2.zero;
            icon.offsetMax = Vector2.zero;
            var image = icon.GetComponent<Image>();
            if (icons.TryGetValue(iconKey, out var sprite))
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }

            var amount = AddCompactText(item, count, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            amount.raycastTarget = false;
            amount.rectTransform.anchorMin = new Vector2(0.55f, 0f);
            amount.rectTransform.anchorMax = new Vector2(1f, 1f);
            amount.rectTransform.offsetMin = Vector2.zero;
            amount.rectTransform.offsetMax = Vector2.zero;
            AddTextOutline(amount);
        }

        private IEnumerator ShowPreBattleFaceOffChatter()
        {
            PickFaceOffChatterUnits(out var player, out var enemy);
            var routines = new List<Coroutine>();
            if (player != null && player.Root != null)
            {
                routines.Add(StartCoroutine(ShowTemporaryChatterBubble(player.Root, PickBattleChatterLine(true), 2f)));
            }

            if (enemy != null && enemy.Root != null)
            {
                routines.Add(StartCoroutine(ShowTemporaryChatterBubble(enemy.Root, PickBattleChatterLine(false), 2f)));
            }

            if (routines.Count == 0)
            {
                yield return new WaitForSeconds(GetScaledTowerWaitSeconds(2f));
                yield break;
            }

            foreach (var routine in routines)
            {
                yield return routine;
            }
        }

        private void EnsureActiveBattleViews(BattleResult battle)
        {
            if (activePanel != MainPanel.Tower || activeBattle == null || battle == null)
            {
                return;
            }

            if (HasRequiredBattleViews(battle))
            {
                return;
            }

            suppressEntryStory = true;
            RefreshAll();
            suppressEntryStory = false;
        }

        private bool HasRequiredBattleViews(BattleResult battle)
        {
            if (battle == null || battle.InitialUnits == null)
            {
                return true;
            }

            var required = 0;
            foreach (var unit in battle.InitialUnits)
            {
                if (unit == null || string.IsNullOrWhiteSpace(unit.UnitId) || unit.CurrentHp <= 0)
                {
                    continue;
                }

                if (unit.Side != BattleSide.Enemy && unit.Side != BattleSide.Player)
                {
                    continue;
                }

                required++;
                if (!battleUnitViews.TryGetValue(unit.UnitId, out var view) || view == null || view.Root == null)
                {
                    return false;
                }
            }

            return required == 0 || battleUnitViews.Count >= required;
        }

        private IEnumerator AnimateEnemyBattleEntry()
        {
            EnsureActiveBattleViews(activeBattle == null ? null : activeBattle.Battle);
            var enemies = new List<BattleUnitView>();
            foreach (var pair in battleUnitViews)
            {
                var view = pair.Value;
                if (view == null
                    || view.Side != BattleSide.Enemy
                    || view.Root == null
                    || view.CurrentHp <= 0)
                {
                    continue;
                }

                enemies.Add(view);
            }

            if (enemies.Count == 0)
            {
                yield break;
            }

            enemies.Sort(delegate (BattleUnitView left, BattleUnitView right)
            {
                var rowCompare = string.Compare(left.Row, right.Row, StringComparison.Ordinal);
                return rowCompare != 0 ? rowCompare : left.Root.GetSiblingIndex().CompareTo(right.Root.GetSiblingIndex());
            });

            var startPositions = new Dictionary<BattleUnitView, Vector2>();
            foreach (var enemy in enemies)
            {
                var start = enemy.Root.anchoredPosition;
                startPositions[enemy] = start;
                enemy.Root.anchoredPosition = start + new Vector2(EnemyBattleEntryOffsetX, 0f);
            }

            var totalSeconds = EnemyBattleEntrySeconds + EnemyBattleEntryStaggerSeconds * Math.Max(0, enemies.Count - 1);
            var elapsed = 0f;
            while (elapsed < totalSeconds)
            {
                elapsed += GetBattlePlaybackDelta(Time.deltaTime);
                for (var i = 0; i < enemies.Count; i++)
                {
                    var enemy = enemies[i];
                    if (enemy == null || enemy.Root == null || !startPositions.TryGetValue(enemy, out var end))
                    {
                        continue;
                    }

                    var localElapsed = elapsed - i * EnemyBattleEntryStaggerSeconds;
                    var t = Mathf.Clamp01(localElapsed / EnemyBattleEntrySeconds);
                    var k = EaseOutCubic(t);
                    enemy.Root.anchoredPosition = Vector2.LerpUnclamped(end + new Vector2(EnemyBattleEntryOffsetX, 0f), end, k);
                }

                yield return null;
            }

            foreach (var pair in startPositions)
            {
                if (pair.Key != null && pair.Key.Root != null)
                {
                    pair.Key.Root.anchoredPosition = pair.Value;
                }
            }
        }

        private IEnumerator AnimateTowerForwardStepWithChatter(float duration)
        {
            var player = PickRandomBattleUnitView(BattleSide.Player);
            Coroutine chatter = null;
            if (player != null && player.Root != null)
            {
                chatter = StartCoroutine(ShowTemporaryChatterBubble(player.Root, PickBattleChatterLine(true), duration));
            }

            yield return AnimateTowerForwardStep(duration);
            if (chatter != null)
            {
                yield return chatter;
            }
        }

        private void PickFaceOffChatterUnits(out BattleUnitView player, out BattleUnitView enemy)
        {
            var playerRow = UnityEngine.Random.Range(0, 2) == 0 ? RuntimeGameRules.RowFront : RuntimeGameRules.RowBack;
            var enemyRow = OppositeBattleRow(playerRow);
            player = PickRandomBattleUnitView(BattleSide.Player, playerRow);
            enemy = PickRandomBattleUnitView(BattleSide.Enemy, enemyRow);
            if (player != null && enemy != null)
            {
                return;
            }

            var swappedPlayer = PickRandomBattleUnitView(BattleSide.Player, enemyRow);
            var swappedEnemy = PickRandomBattleUnitView(BattleSide.Enemy, playerRow);
            if (swappedPlayer != null && swappedEnemy != null)
            {
                player = swappedPlayer;
                enemy = swappedEnemy;
                return;
            }

            player = player ?? swappedPlayer ?? PickRandomBattleUnitView(BattleSide.Player);
            if (player != null)
            {
                enemy = PickRandomBattleUnitView(BattleSide.Enemy, OppositeBattleRow(player.Row));
                return;
            }

            enemy = enemy ?? swappedEnemy ?? PickRandomBattleUnitView(BattleSide.Enemy);
        }

        private BattleUnitView PickRandomBattleUnitView(BattleSide side)
        {
            return PickRandomBattleUnitView(side, string.Empty);
        }

        private BattleUnitView PickRandomBattleUnitView(BattleSide side, string requiredRow)
        {
            var candidates = new List<BattleUnitView>();
            foreach (var pair in battleUnitViews)
            {
                var view = pair.Value;
                if (view != null
                    && view.Side == side
                    && view.Root != null
                    && view.CurrentHp > 0
                    && (string.IsNullOrWhiteSpace(requiredRow) || view.Row == requiredRow))
                {
                    candidates.Add(view);
                }
            }

            return candidates.Count == 0 ? null : candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

        private static string OppositeBattleRow(string row)
        {
            return row == RuntimeGameRules.RowFront ? RuntimeGameRules.RowBack : RuntimeGameRules.RowFront;
        }

        private string PickBattleChatterLine(bool playerSide)
        {
            var playerLines = new[] { "TXT_UI_BATTLE_CHAT_PLAYER_1", "TXT_UI_BATTLE_CHAT_PLAYER_2", "TXT_UI_BATTLE_CHAT_PLAYER_3" };
            var enemyLines = new[] { "TXT_UI_BATTLE_CHAT_ENEMY_1", "TXT_UI_BATTLE_CHAT_ENEMY_2", "TXT_UI_BATTLE_CHAT_ENEMY_3" };
            var lines = playerSide ? playerLines : enemyLines;
            return Tr(lines[UnityEngine.Random.Range(0, lines.Length)]);
        }

        private IEnumerator ShowTemporaryChatterBubble(RectTransform target, string text, float seconds)
        {
            if (target == null || string.IsNullOrWhiteSpace(text))
            {
                yield break;
            }

            var bubble = BuildCompactChatterBubble(target, text);
            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(Mathf.Max(0.8f, seconds)));
            if (bubble != null)
            {
                Destroy(bubble.gameObject);
            }
        }

        private IEnumerator ShowTowerPerspectiveText(string message, float duration)
        {
            if (planeBattleHudText != null)
            {
                if (activeChatterBubbleCoroutine != null)
                {
                    StopCoroutine(activeChatterBubbleCoroutine);
                    RestorePlaneBattleHudText();
                }

                yield return ShowPlaneHudLine("", message, duration);
                yield break;
            }

            var overlayParent = towerPerspectiveArea;
            RectTransform overlay = null;
            if (overlayParent != null)
            {
                overlay = CreatePanel(overlayParent, "TowerEventText", new Color(0f, 0f, 0f, 0.22f));
                Stretch(overlay);

                var panel = CreatePanel(overlay, "TowerEventPanel", new Color(0.09f, 0.06f, 0.035f, 0.96f));
                panel.anchorMin = new Vector2(0.08f, 0.30f);
                panel.anchorMax = new Vector2(0.92f, 0.56f);
                panel.offsetMin = Vector2.zero;
                panel.offsetMax = Vector2.zero;

                var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(24, 24, 18, 18);
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;

                var eventText = AddText(panel, message, 32, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
                SetLayout(eventText.rectTransform, -1f, 142f, 1f, 0f);
                AddTextOutline(eventText);
            }

            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(duration));
            if (overlay != null)
            {
                Destroy(overlay.gameObject);
            }
        }

        private IEnumerator AnimateTowerForwardStep(float duration)
        {
            if (runtime == null || runtime.State == null)
            {
                yield break;
            }

            RestorePlayerBattleCardTransforms();
            var march = StartCoroutine(AnimatePlayerMarchInPlace(duration));
            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(duration));

            if (march != null)
            {
                StopCoroutine(march);
            }

            RestorePlayerBattleCardTransforms();
        }

        private IEnumerator AnimateBattleDefeatFade()
        {
            if (battleDefeatFadeOverlay == null)
            {
                yield break;
            }

            var image = battleDefeatFadeOverlay.GetComponent<Image>();
            if (image == null)
            {
                yield break;
            }

            battleDefeatFadeOverlay.SetAsLastSibling();
            if (planeBattleHudRoot != null)
            {
                planeBattleHudRoot.SetAsLastSibling();
            }

            var maxAlpha = 1f;
            yield return FadeBattleDefeatOverlay(image, 0f, maxAlpha, 1.5f);
            yield return FadeBattleDefeatOverlay(image, maxAlpha, 0f, 1.5f);
            if (image != null)
            {
                image.color = new Color(0f, 0f, 0f, 0f);
            }
        }

        private IEnumerator FadeBattleDefeatOverlay(Image image, float fromAlpha, float toAlpha, float duration)
        {
            if (image == null)
            {
                yield break;
            }

            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (image == null)
                {
                    yield break;
                }

                elapsed += GetTowerPlaybackDelta(Time.deltaTime);
                var t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
                var eased = t * t * (3f - 2f * t);
                image.color = new Color(0f, 0f, 0f, Mathf.Lerp(fromAlpha, toAlpha, eased));
                yield return null;
            }

            if (image != null)
            {
                image.color = new Color(0f, 0f, 0f, toAlpha);
            }
        }

        private IEnumerator AnimateTowerStairAscendStep(float duration)
        {
            RestorePlayerBattleCardTransforms();
            var march = StartCoroutine(AnimatePlayerMarchInPlace(duration));
            yield return new WaitForSeconds(GetScaledTowerWaitSeconds(duration));

            if (march != null)
            {
                StopCoroutine(march);
            }

            RestorePlayerBattleCardTransforms();
        }

        private IEnumerator AnimatePlayerMarchInPlace(float duration)
        {
            var starts = new Dictionary<RectTransform, Vector2>();
            var startScales = new Dictionary<RectTransform, Vector3>();
            var backgroundStarts = new Dictionary<RectTransform, Vector2>();
            foreach (var pair in battleUnitViews)
            {
                var view = pair.Value;
                var animationRoot = view != null ? view.AnimationRoot : null;
                if (view == null || view.Side != BattleSide.Player || animationRoot == null)
                {
                    continue;
                }

                starts[animationRoot] = animationRoot.anchoredPosition;
                startScales[animationRoot] = animationRoot.localScale;
            }

            foreach (var layer in planeBattleBackgroundLayers)
            {
                if (layer != null)
                {
                    backgroundStarts[layer] = layer.anchoredPosition;
                }
            }

            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += GetTowerPlaybackDelta(Time.deltaTime);
                var index = 0;
                foreach (var pair in starts)
                {
                    var target = pair.Key;
                    if (target == null)
                    {
                        continue;
                    }

                    var phase = index * 0.17f;
                    var cycle = Mathf.Repeat(elapsed * 1.85f + phase, 1f);
                    var stepWave = Mathf.Sin(cycle * Mathf.PI * 2f);
                    var footLift = Mathf.Abs(stepWave);
                    var strideX = Mathf.Sin((cycle + 0.12f) * Mathf.PI * 2f) * 2.0f;
                    var bobY = footLift * 4.5f;
                    var shoulderSway = Mathf.Sin((cycle + 0.25f) * Mathf.PI * 2f) * 0.8f;
                    target.anchoredPosition = pair.Value + new Vector2(strideX, bobY + shoulderSway);
                    if (startScales.TryGetValue(target, out var startScale))
                    {
                        target.localScale = startScale * (1f + footLift * 0.012f);
                    }

                    index++;
                }

                var backgroundProgress = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
                var easedProgress = Mathf.SmoothStep(0f, 1f, backgroundProgress);
                var backgroundOffset = Mathf.Lerp(0f, -PlaneBattleBackgroundMarchOffset, easedProgress);
                foreach (var pair in backgroundStarts)
                {
                    var target = pair.Key;
                    if (target != null)
                    {
                        target.anchoredPosition = pair.Value + new Vector2(backgroundOffset, 0f);
                    }
                }

                yield return null;
            }

            foreach (var pair in starts)
            {
                var target = pair.Key;
                if (target != null)
                {
                    target.anchoredPosition = pair.Value;
                    if (startScales.TryGetValue(target, out var startScale))
                    {
                        target.localScale = startScale;
                    }
                }
            }

            foreach (var pair in backgroundStarts)
            {
                var target = pair.Key;
                if (target != null)
                {
                    target.anchoredPosition = pair.Value;
                }
            }
        }

        private void RestorePlayerBattleCardTransforms()
        {
            foreach (var pair in battleUnitViews)
            {
                var view = pair.Value;
                if (view != null && view.Side == BattleSide.Player && view.Root != null)
                {
                    view.Root.localScale = Vector3.one;
                }

                if (view != null && view.Side == BattleSide.Player && view.AnimationRoot != null)
                {
                    view.AnimationRoot.anchoredPosition = view.RestingAnimationPosition;
                    view.AnimationRoot.localScale = view.RestingAnimationScale;
                    view.AnimationRoot.localEulerAngles = Vector3.zero;
                }
            }
        }

        private void UpdateIdleChatterLoop()
        {
            var shouldRun = activePanel == MainPanel.Tower && activeBattle == null && !battlePlaying && !autoMonsterRunning && runtime != null && runtime.State != null;
            if (!shouldRun)
            {
                StopIdleChatterLoop();
                return;
            }

            if (idleChatterCoroutine == null)
            {
                idleChatterCoroutine = StartCoroutine(IdleChatterLoop());
            }
        }

        private void StopIdleChatterLoop()
        {
            if (idleChatterCoroutine != null)
            {
                StopCoroutine(idleChatterCoroutine);
                idleChatterCoroutine = null;
            }

            if (activeChatterBubbleCoroutine != null)
            {
                StopCoroutine(activeChatterBubbleCoroutine);
                activeChatterBubbleCoroutine = null;
                ClearTopBattleNotice();
            }
        }

        private IEnumerator IdleChatterLoop()
        {
            yield return new WaitForSeconds(2.5f);
            while (activePanel == MainPanel.Tower && activeBattle == null && !battlePlaying && !autoMonsterRunning)
            {
                if (modalLayer == null || !modalLayer.gameObject.activeSelf)
                {
                    TryShowIdleChatter();
                }

                yield return new WaitForSeconds(UnityEngine.Random.Range(6f, 10f));
            }

            idleChatterCoroutine = null;
        }

        private void TryShowIdleChatter()
        {
            var candidates = new List<CharacterInstance>();
            foreach (var character in runtime.State.Characters)
            {
                if (character.TeamSlot > 0 && battleUnitViews.ContainsKey(character.InstanceId))
                {
                    candidates.Add(character);
                }
            }

            if (candidates.Count == 0)
            {
                return;
            }

            var speaker = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            var text = PickIdleChatterText(speaker);
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            if (activeChatterBubbleCoroutine != null)
            {
                StopCoroutine(activeChatterBubbleCoroutine);
                RestorePlaneBattleHudText();
            }

            if (planeBattleHudText != null)
            {
                activeChatterBubbleCoroutine = StartCoroutine(ShowPlaneHudLine(ShortCharacterName(speaker), text, 3f));
            }
            else if (battleUnitViews.TryGetValue(speaker.InstanceId, out var view) && view.Root != null)
            {
                activeChatterBubbleCoroutine = StartCoroutine(ShowChatterBubble(view.Root, text));
            }
        }

        private string PickIdleChatterText(CharacterInstance character)
        {
            if (character == null)
            {
                return string.Empty;
            }

            var index = UnityEngine.Random.Range(1, 3);
            var modelId = string.IsNullOrWhiteSpace(character.ModelId) ? "" : character.ModelId.ToUpperInvariant();
            return Tr("TXT_CHAT_" + modelId + "_" + index);
        }

        private IEnumerator ShowChatterBubble(RectTransform target, string text)
        {
            if (target == null || string.IsNullOrWhiteSpace(text))
            {
                yield break;
            }

            var bubble = BuildCompactChatterBubble(target, text);
            yield return new WaitForSeconds(3f);
            if (bubble != null)
            {
                Destroy(bubble.gameObject);
            }

            activeChatterBubbleCoroutine = null;
        }

        private RectTransform BuildCompactChatterBubble(RectTransform target, string text)
        {
            var bubbleColor = new Color(0.025f, 0.020f, 0.016f, 0.92f);
            var bubble = CreatePanel(target, "ChatterBubble", bubbleColor);
            var image = bubble.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            bubble.anchorMin = new Vector2(0.5f, 1f);
            bubble.anchorMax = new Vector2(0.5f, 1f);
            bubble.pivot = new Vector2(0.5f, 0f);
            var width = Mathf.Clamp(48f + text.Length * 22f, 126f, 220f);
            bubble.sizeDelta = new Vector2(width, 44f);
            bubble.anchoredPosition = new Vector2(0f, 14f);
            bubble.localScale = Vector3.one;
            bubble.SetAsLastSibling();
            var outline = bubble.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.82f);
            outline.effectDistance = new Vector2(2f, -2f);

            var tail = CreatePanel(bubble, "ChatterBubbleTail", bubbleColor);
            var tailImage = tail.GetComponent<Image>();
            tailImage.sprite = GetBattleCardShapeSprite();
            tailImage.type = Image.Type.Sliced;
            tailImage.raycastTarget = false;
            tail.anchorMin = new Vector2(0.5f, 0f);
            tail.anchorMax = new Vector2(0.5f, 0f);
            tail.pivot = new Vector2(0.5f, 0.5f);
            tail.sizeDelta = new Vector2(15f, 15f);
            tail.anchoredPosition = new Vector2(0f, -3f);
            tail.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.SetAsFirstSibling();

            var label = AddCompactText(bubble, text, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
            label.raycastTarget = false;
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(12f, 4f);
            label.rectTransform.offsetMax = new Vector2(-12f, -5f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            AddTextOutline(label);
            return bubble;
        }

        private IEnumerator ShowPlaneHudLine(string speakerName, string text, float seconds)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                yield break;
            }

            var message = string.IsNullOrWhiteSpace(speakerName) ? text : speakerName + "：" + text;
            yield return ShowBattleHudNotice(message, null, seconds);

            activeChatterBubbleCoroutine = null;
        }

        private void RestorePlaneBattleHudText()
        {
            if (planeBattleHudText != null)
            {
                planeBattleHudText.text = planeBattleHudDefaultText;
            }
        }

        private void ClearTopBattleNotice()
        {
            if (topBattleNotice != null)
            {
                Destroy(topBattleNotice.gameObject);
                topBattleNotice = null;
            }
        }

        private IEnumerator ShowEventDialogue(params string[] textIds)
        {
            if (textIds == null || textIds.Length == 0)
            {
                yield break;
            }

            foreach (var textId in textIds)
            {
                var line = Tr(textId);
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                TryShowIdleChatterLine(line);
                yield return new WaitForSeconds(GetScaledTowerWaitSeconds(3f));
            }
        }

        private void TryShowIdleChatterLine(string line)
        {
            if (planeBattleHudText != null)
            {
                if (activeChatterBubbleCoroutine != null)
                {
                    StopCoroutine(activeChatterBubbleCoroutine);
                    RestorePlaneBattleHudText();
                }

                activeChatterBubbleCoroutine = StartCoroutine(ShowPlaneHudLine("", line, 3f));
                return;
            }

            foreach (var character in runtime.State.Characters)
            {
                if (!battleUnitViews.TryGetValue(character.InstanceId, out var view) || view.Root == null)
                {
                    continue;
                }

                if (activeChatterBubbleCoroutine != null)
                {
                    StopCoroutine(activeChatterBubbleCoroutine);
                    RestorePlaneBattleHudText();
                }

                activeChatterBubbleCoroutine = StartCoroutine(ShowChatterBubble(view.Root, line));
                return;
            }
        }

        private IEnumerator AnimateLegionLevelReward(RewardResult rewards)
        {
            if (rewardFlightLayer == null || rewards == null || rewards.AccountLevelRewardItems <= 0 || statusText == null)
            {
                yield break;
            }

            ClearChildren(rewardFlightLayer);
            rewardFlightLayer.gameObject.SetActive(true);

            var rewardSources = new List<RewardFlightSource>();
            AddInlineRewardSource(rewardSources, "legion", AccentColor, GetRewardTarget(RewardFlightTarget.AccountLevel), 0, rewardFlightLayer);
            yield return AnimateSettlementRewards(rewardSources, rewardFlightLayer);
            yield return PulseLegionLevelText();

            ClearChildren(rewardFlightLayer);
            rewardFlightLayer.gameObject.SetActive(false);
        }

        private void AddInlineRewardSource(
            List<RewardFlightSource> rewardSources,
            string iconKey,
            Color color,
            RectTransform target,
            int index,
            RectTransform parentLayer = null)
        {
            if (target == null)
            {
                return;
            }

            parentLayer = parentLayer != null ? parentLayer : modalLayer;
            if (parentLayer == null)
            {
                return;
            }

            var source = CreateContainer(parentLayer, "InlineRewardSource");
            source.anchorMin = new Vector2(0.5f, 0.5f);
            source.anchorMax = new Vector2(0.5f, 0.5f);
            source.pivot = new Vector2(0.5f, 0.5f);
            source.sizeDelta = new Vector2(72f, 72f);
            source.anchoredPosition = new Vector2((index - 1) * 58f, -40f);

            rewardSources.Add(new RewardFlightSource
            {
                Source = source,
                IconKey = iconKey,
                Color = color,
                Target = target,
            });
        }

        private IEnumerator AnimateSettlementRewards(List<RewardFlightSource> rewardSources, RectTransform parentLayer = null)
        {
            parentLayer = parentLayer != null ? parentLayer : modalLayer;
            if (rewardSources == null || rewardSources.Count == 0 || parentLayer == null)
            {
                yield break;
            }

            var running = new List<Coroutine>();
            foreach (var source in rewardSources)
            {
                if (source == null || !TryRectCenterInLayer(source.Source, parentLayer, out var start) || !TryRectCenterInLayer(source.Target, parentLayer, out var end))
                {
                    continue;
                }

                running.Add(StartCoroutine(FlyRewardIcon(source, start, end, parentLayer)));
                yield return new WaitForSeconds(0.05f);
            }

            foreach (var coroutine in running)
            {
                if (coroutine != null)
                {
                    yield return coroutine;
                }
            }
        }

        private IEnumerator FlyRewardIcon(RewardFlightSource source, Vector2 start, Vector2 end, RectTransform parentLayer)
        {
            if (parentLayer == null)
            {
                yield break;
            }

            var flyer = CreateContainer(parentLayer, "RewardFlyer");
            flyer.anchorMin = new Vector2(0.5f, 0.5f);
            flyer.anchorMax = new Vector2(0.5f, 0.5f);
            flyer.pivot = new Vector2(0.5f, 0.5f);
            flyer.sizeDelta = new Vector2(92f, 92f);
            flyer.anchoredPosition = start;
            AddIconImage(flyer, source.IconKey, 76f);

            var pixels = new List<EffectParticle>();
            for (var i = 0; i < 10; i++)
            {
                var offset = new Vector2((i % 5 - 2) * 12f, (i / 5 == 0 ? -1f : 1f) * 18f);
                pixels.Add(CreateEffectParticle(flyer, "RewardPixel" + i, Vector2.zero, offset, 9f, source.Color, i * 0.015f, 1f, 0.35f));
            }

            var duration = 0.72f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (flyer == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var eased = EaseOut(t);
                var arc = Mathf.Sin(t * Mathf.PI) * 120f;
                flyer.anchoredPosition = Vector2.Lerp(start, end, eased) + new Vector2(0f, arc);
                flyer.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.42f, EaseIn(t));
                foreach (var pixel in pixels)
                {
                    if (pixel.Rect == null || pixel.Image == null)
                    {
                        continue;
                    }

                    var localT = Mathf.Clamp01((t - pixel.Delay) / 0.8f);
                    pixel.Rect.anchoredPosition = Vector2.Lerp(pixel.Start, pixel.End, EaseOut(localT));
                    var c = pixel.Color;
                    pixel.Image.color = new Color(c.r, c.g, c.b, 1f - localT);
                }

                yield return null;
            }

            if (flyer != null)
            {
                Destroy(flyer.gameObject);
            }
        }

        private bool TryRectCenterInLayer(RectTransform rect, RectTransform parentLayer, out Vector2 local)
        {
            local = Vector2.zero;
            if (rect == null || parentLayer == null)
            {
                return false;
            }

            try
            {
                var world = rect.TransformPoint(rect.rect.center);
                var screen = RectTransformUtility.WorldToScreenPoint(null, world);
                return RectTransformUtility.ScreenPointToLocalPointInRectangle(parentLayer, screen, null, out local);
            }
            catch (MissingReferenceException)
            {
                local = Vector2.zero;
                return false;
            }
        }

        private RectTransform GetRewardTarget(RewardFlightTarget target)
        {
            if (target == RewardFlightTarget.Gold && resourceText != null)
            {
                return resourceText.rectTransform;
            }

            if (target == RewardFlightTarget.AccountLevel && statusText != null)
            {
                return statusText.rectTransform;
            }

            return navRoot;
        }

        private IEnumerator PulseLegionLevelText()
        {
            if (statusText == null)
            {
                yield break;
            }

            var target = statusText.rectTransform;
            var startScale = target.localScale;
            var startColor = statusText.color;
            var duration = 0.46f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var pulse = Mathf.Sin(t * Mathf.PI);
                target.localScale = startScale * (1f + pulse * 0.22f);
                statusText.color = Color.Lerp(startColor, AccentColor, pulse);
                yield return null;
            }

            target.localScale = startScale;
            statusText.color = startColor;
        }

        private void AddPointerDownListener(RectTransform target, UnityEngine.Events.UnityAction action)
        {
            if (target == null || action == null)
            {
                return;
            }

            var trigger = target.gameObject.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            entry.callback.AddListener(delegate(BaseEventData _) { action.Invoke(); });
            trigger.triggers.Add(entry);
        }

        private void AddTeamDragSource(RectTransform target, string characterInstanceId)
        {
            if (target == null || string.IsNullOrWhiteSpace(characterInstanceId))
            {
                return;
            }

            var trigger = target.gameObject.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = target.gameObject.AddComponent<EventTrigger>();
            }

            var begin = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
            begin.callback.AddListener(delegate(BaseEventData _) { draggingTeamCharacterId = characterInstanceId; });
            trigger.triggers.Add(begin);

            var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener(delegate(BaseEventData _) { draggingTeamCharacterId = characterInstanceId; });
            trigger.triggers.Add(drag);

            var end = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
            end.callback.AddListener(delegate(BaseEventData _) { draggingTeamCharacterId = null; });
            trigger.triggers.Add(end);
        }

        private void AddTeamSlotDropTarget(RectTransform target, string row, int column)
        {
            if (target == null)
            {
                return;
            }

            var trigger = target.gameObject.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = target.gameObject.AddComponent<EventTrigger>();
            }

            var drop = new EventTrigger.Entry { eventID = EventTriggerType.Drop };
            drop.callback.AddListener(delegate(BaseEventData _) { DropTeamCharacter(row, column); });
            trigger.triggers.Add(drop);
        }

        private void DropTeamCharacter(string row, int column)
        {
            if (string.IsNullOrWhiteSpace(draggingTeamCharacterId))
            {
                return;
            }

            var dragging = FindCharacterByInstanceId(draggingTeamCharacterId);
            if (dragging == null)
            {
                draggingTeamCharacterId = null;
                return;
            }

            var target = FindDeployedCharacter(row, column);
            TeamOperationResult result;
            if (target == null)
            {
                result = dragging.TeamSlot > 0
                    ? runtime.MoveCharacter(dragging.InstanceId, row, column)
                    : runtime.DeployCharacter(dragging.InstanceId, FindAvailableTeamSlot(row, column), row, column);
            }
            else if (target.InstanceId == dragging.InstanceId)
            {
                draggingTeamCharacterId = null;
                return;
            }
            else
            {
                result = dragging.TeamSlot > 0
                    ? runtime.SwapTeamSlot(dragging.InstanceId, target.InstanceId)
                    : runtime.DeployCharacter(dragging.InstanceId, target.TeamSlot, row, column);
            }

            draggingTeamCharacterId = null;
            HandleTeamOperationResult(result);
        }

        private IEnumerator AnimateBattle(BattleResult battle)
        {
            EnsureActiveBattleViews(battle);
            if (battle == null || battle.Logs.Count == 0)
            {
                var wait = 0f;
                while (wait < 0.6f)
                {
                    var delta = GetBattlePlaybackDelta(Time.deltaTime);
                    wait += delta;
                    if (TickBattleTimer(GetBattleTimerDelta(Time.deltaTime)))
                    {
                        yield break;
                    }

                    yield return null;
                }

                yield break;
            }

            var endingActionLog = ShouldPlayBattleEndingSlowDeath(battle) ? FindBattleEndingActionLog(battle) : null;
            var actionRound = 0;
            foreach (var log in battle.Logs)
            {
                if (battleInterrupted || battleTimeLimitReached)
                {
                    yield break;
                }

                var isEndingAction = ReferenceEquals(log, endingActionLog);
                if (log.ActionType == "State")
                {
                    ApplyTargetChanges(log, isEndingAction);
                    if (isEndingAction)
                    {
                        yield return WaitBattleEndingSlowDeaths();
                    }

                    continue;
                }

                actionRound++;
                displayRound = actionRound;
                if (battleRoundText != null)
                {
                    battleRoundText.text = FormatBattleTimer();
                }

                activeUnitAnimation = StartCoroutine(AnimateAction(log, isEndingAction));
                yield return activeUnitAnimation;
                activeUnitAnimation = null;
                StopActorAnimation();
            }
        }

        private BattleActionLog FindBattleEndingActionLog(BattleResult battle)
        {
            if (battle == null || battle.Logs == null || battle.Logs.Count == 0)
            {
                return null;
            }

            if (battle.Status != BattleResultStatus.PlayerWin && battle.Status != BattleResultStatus.EnemyWin)
            {
                return null;
            }

            var defeatedSide = battle.Status == BattleResultStatus.PlayerWin ? BattleSide.Enemy : BattleSide.Player;
            var unitSideById = new Dictionary<string, BattleSide>(StringComparer.Ordinal);
            var currentHpByUnitId = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var unit in battle.InitialUnits)
            {
                if (unit == null || string.IsNullOrWhiteSpace(unit.UnitId))
                {
                    continue;
                }

                unitSideById[unit.UnitId] = unit.Side;
                currentHpByUnitId[unit.UnitId] = unit.CurrentHp;
            }

            foreach (var log in battle.Logs)
            {
                if (log == null || log.TargetChanges == null)
                {
                    continue;
                }

                var hasDecisiveDeath = false;
                foreach (var change in log.TargetChanges)
                {
                    if (change == null || string.IsNullOrWhiteSpace(change.TargetId))
                    {
                        continue;
                    }

                    currentHpByUnitId[change.TargetId] = change.AfterHp;
                    if (change.BeforeHp > 0
                        && change.AfterHp <= 0
                        && unitSideById.TryGetValue(change.TargetId, out var targetSide)
                        && targetSide == defeatedSide)
                    {
                        hasDecisiveDeath = true;
                    }
                }

                if (hasDecisiveDeath && IsBattleSideDefeated(defeatedSide, unitSideById, currentHpByUnitId))
                {
                    return log;
                }
            }

            return null;
        }

        private bool ShouldPlayBattleEndingSlowDeath(BattleResult battle)
        {
            if (activeBattle != null && activeBattle.Setup != null)
            {
                var setup = activeBattle.Setup;
                if (setup.EncounterType == TowerStageRoute.EncounterBoss)
                {
                    return true;
                }

                if (setup.Stage != null && setup.SubStageIndex >= TowerStageRoute.GetSubStageCount(setup.Stage.StageId))
                {
                    return true;
                }
            }

            return battle != null && battle.EncounterType == TowerStageRoute.EncounterBoss;
        }

        private static bool IsBattleSideDefeated(
            BattleSide side,
            Dictionary<string, BattleSide> unitSideById,
            Dictionary<string, int> currentHpByUnitId)
        {
            var found = false;
            foreach (var pair in unitSideById)
            {
                if (pair.Value != side)
                {
                    continue;
                }

                found = true;
                currentHpByUnitId.TryGetValue(pair.Key, out var hp);
                if (hp > 0)
                {
                    return false;
                }
            }

            return found;
        }

        private BattleResult CreateInterruptedBattleResult(BattleResult source)
        {
            var result = new BattleResult
            {
                Status = BattleResultStatus.EnemyWin,
                Rounds = Math.Max(1, displayRound)
            };

            if (source == null)
            {
                return result;
            }

            result.InitialUnits.AddRange(source.InitialUnits);
            return result;
        }

        private BattleResult CreateTimedOutBattleResult(BattleResult source)
        {
            var result = new BattleResult
            {
                Status = BattleResultStatus.EnemyWin,
                Rounds = Math.Max(1, displayRound),
            };

            if (source == null)
            {
                return result;
            }

            result.EncounterType = source.EncounterType;
            result.InitialUnits.AddRange(source.InitialUnits);
            return result;
        }

        private void StopActorAnimation()
        {
            if (activeUnitAnimation != null)
            {
                StopCoroutine(activeUnitAnimation);
                activeUnitAnimation = null;
            }

            RestoreActiveActorAnimation();

            foreach (var pair in battleUnitViews)
            {
                var view = pair.Value;
                if (view.Root != null)
                {
                    view.Root.localScale = Vector3.one;
                }

                if (view.AnimationRoot != null)
                {
                    view.AnimationRoot.anchoredPosition = view.RestingAnimationPosition;
                    view.AnimationRoot.localScale = view.RestingAnimationScale;
                    view.AnimationRoot.localEulerAngles = Vector3.zero;
                }
            }
        }

        private IEnumerator WaitBattleTimerSeconds(float seconds)
        {
            var elapsed = 0f;
            while (elapsed < seconds)
            {
                var delta = GetBattlePlaybackDelta(Time.deltaTime);
                elapsed += delta;
                if (TickBattleTimer(GetBattleTimerDelta(Time.deltaTime)))
                {
                    yield break;
                }

                yield return null;
            }
        }

        private IEnumerator AnimateAction(BattleActionLog log, bool isEndingAction = false)
        {
            if (log == null)
            {
                yield return WaitBattleTimerSeconds(BattleAttackActionSeconds);
                yield break;
            }

            BattleUnitView actorView = null;
            if (!string.IsNullOrWhiteSpace(log.ActorId))
            {
                battleUnitViews.TryGetValue(log.ActorId, out actorView);
            }
            var targetView = FindPrimaryTargetView(log);
            var actorAnimationRoot = GetBattleCardFeedbackRoot(actorView);
            var useBattleCastPosition = ShouldUseBattleCastPosition(log);
            var isCastInPlace = useBattleCastPosition || log.ActionType == "Heal" || log.ActionType == "Buff" || log.ActionType == "Debuff" || log.ActionType == "Effect" || log.ActionType == "State";
            var actionSeconds = isCastInPlace ? BattleCastActionSeconds : BattleAttackActionSeconds;
            if (useBattleCastPosition)
            {
                actionSeconds += BattleCastPositionMoveSeconds + BattleCastPositionSettleSeconds;
            }
            AnimateBattleActionGauge(log.ActorId, actorView, 1f, BattleActionGaugeReadyTweenSeconds);
            if (actorView == null || actorView.Root == null || actorAnimationRoot == null)
            {
                yield return WaitBattleTimerSeconds(actionSeconds * 0.50f);
                if (battleTimeLimitReached)
                {
                    yield break;
                }

                ApplyTargetChanges(log, isEndingAction);
                if (isEndingAction)
                {
                    yield return WaitBattleEndingSlowDeaths();
                }

                yield return WaitBattleTimerSeconds(actionSeconds * 0.50f);
                yield break;
            }

            RestoreActiveActorAnimation();
            StopShakeCard(actorAnimationRoot);
            UseCenterScalePivot(actorAnimationRoot);
            PromoteActorToBattleAnimationLayer(actorAnimationRoot, actorView.Root);
            activeAnimatedRoot = actorAnimationRoot;
            activeAnimatedStartPosition = actorAnimationRoot.anchoredPosition;
            activeAnimatedStartScale = actorAnimationRoot.localScale;
            activeAnimatedStartRotation = actorAnimationRoot.localEulerAngles;
            var motionFollowerStarts = CaptureActorMotionFollowerStarts(actorView, actorAnimationRoot);
            ShowActorSkillName(actorAnimationRoot, log.ActorId, actorView.Side, log.SkillId);
            var assistAnimations = isCastInPlace ? new List<AssistAttackAnimation>() : PrepareAssistAttackAnimations(log, targetView);
            const float tableLiftDirection = -1f;
            var lungeOffset = isCastInPlace ? Vector2.zero : CalculateLungeOffset(actorView, targetView);
            var castMoveRatio = useBattleCastPosition
                ? BattleCastPositionMoveSeconds / Math.Max(0.01f, actionSeconds)
                : 0f;
            var castSettleRatio = useBattleCastPosition
                ? BattleCastPositionSettleSeconds / Math.Max(0.01f, actionSeconds)
                : 0f;
            var castActionStart = castMoveRatio + castSettleRatio;
            var castActionScale = useBattleCastPosition
                ? BattleCastActionSeconds / Math.Max(0.01f, actionSeconds)
                : 1f;
            var takeoffEnd = castActionStart + 0.26f * castActionScale;
            var takeoffPauseEnd = castActionStart + (isCastInPlace ? 0.28f : 0.31f) * castActionScale;
            var windupEnd = isCastInPlace ? takeoffPauseEnd : castActionStart + 0.49f * castActionScale;
            var impactTime = castActionStart + (isCastInPlace ? 0.26f : 0.62f) * castActionScale;
            var recoilEnd = castActionStart + (isCastInPlace ? 0.78f : 0.74f) * castActionScale;
            var landingStart = castActionStart + 0.86f * castActionScale;
            var actionStartPosition = useBattleCastPosition ? CalculateCastPosition(actorView, activeAnimatedStartPosition) : activeAnimatedStartPosition;
            var takeoffPosition = actionStartPosition + new Vector2(0f, tableLiftDirection * CastInPlaceLiftHeight);
            var hitPosition = activeAnimatedStartPosition + lungeOffset;
            var takeoffScale = activeAnimatedStartScale * 1.08f;
            var windupScale = activeAnimatedStartScale * 1.04f;
            var attackDirection = lungeOffset.sqrMagnitude > 1f ? lungeOffset.normalized : new Vector2(0f, 1f);
            var windupPullDirection = isCastInPlace
                ? Vector2.zero
                : -attackDirection;
            var windupPosition = takeoffPosition + windupPullDirection * BattleAttackWindupPullDistance;
            var attackFlightLift = tableLiftDirection * 54f;
            var hoverPosition = isCastInPlace ? takeoffPosition : hitPosition;
            var impactPosition = isCastInPlace ? hoverPosition : hitPosition + new Vector2(0f, attackFlightLift);
            var elapsed = 0f;
            var applied = false;

            while (elapsed < actionSeconds)
            {
                if (battleInterrupted || actorView.Root == null || actorAnimationRoot == null)
                {
                    RestoreActorMotionFollowers(motionFollowerStarts);
                    RestoreActiveActorAnimation();
                    RestoreAssistAttackAnimations(assistAnimations);
                    yield break;
                }

                var delta = GetBattlePlaybackDelta(Time.deltaTime);
                if (TickBattleTimer(GetBattleTimerDelta(Time.deltaTime)))
                {
                    RestoreActorMotionFollowers(motionFollowerStarts);
                    RestoreActiveActorAnimation();
                    RestoreAssistAttackAnimations(assistAnimations);
                    yield break;
                }

                elapsed += delta;
                var t = Mathf.Clamp01(elapsed / actionSeconds);
                if (!applied && t >= impactTime)
                {
                    SetActorImpactFrame(
                        actorAnimationRoot,
                        isCastInPlace,
                        hoverPosition,
                        impactPosition,
                        activeAnimatedStartScale,
                        activeAnimatedStartRotation);
                    ApplyActorMotionFollowerOffset(motionFollowerStarts, actorAnimationRoot.anchoredPosition - activeAnimatedStartPosition);
                    applied = true;
                    ApplyTargetChanges(log, isEndingAction);
                    SetAssistAttackImpactFrames(assistAnimations);
                    yield return null;
                    continue;
                }

                if (t < takeoffEnd)
                {
                    if (useBattleCastPosition && t < castMoveRatio)
                    {
                        var moveK = t / Math.Max(0.01f, castMoveRatio);
                        actorAnimationRoot.anchoredPosition = Vector2.Lerp(activeAnimatedStartPosition, actionStartPosition, EaseOut(moveK));
                        actorAnimationRoot.localScale = activeAnimatedStartScale;
                    }
                    else if (useBattleCastPosition && t < castActionStart)
                    {
                        actorAnimationRoot.anchoredPosition = actionStartPosition;
                        actorAnimationRoot.localScale = activeAnimatedStartScale;
                    }
                    else
                    {
                        var k = useBattleCastPosition
                            ? (t - castActionStart) / Math.Max(0.01f, takeoffEnd - castActionStart)
                            : t / takeoffEnd;
                        actorAnimationRoot.anchoredPosition = Vector2.Lerp(actionStartPosition, takeoffPosition, EaseOut(k));
                        actorAnimationRoot.localScale = Vector3.Lerp(activeAnimatedStartScale, takeoffScale, k);
                    }

                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (isCastInPlace && t < landingStart)
                {
                    actorAnimationRoot.anchoredPosition = takeoffPosition;
                    actorAnimationRoot.localScale = takeoffScale;
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < takeoffPauseEnd)
                {
                    actorAnimationRoot.anchoredPosition = takeoffPosition;
                    actorAnimationRoot.localScale = takeoffScale;
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < windupEnd)
                {
                    var k = (t - takeoffPauseEnd) / (windupEnd - takeoffPauseEnd);
                    actorAnimationRoot.anchoredPosition = Vector2.Lerp(takeoffPosition, windupPosition, Mathf.SmoothStep(0f, 1f, k));
                    actorAnimationRoot.localScale = Vector3.Lerp(takeoffScale, windupScale, k);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < impactTime)
                {
                    var k = (t - windupEnd) / (impactTime - windupEnd);
                    var attackK = EaseInCubic(k);
                    var lift = isCastInPlace ? Mathf.Sin(k * Mathf.PI) * 10f : -attackFlightLift * attackK;
                    actorAnimationRoot.anchoredPosition = isCastInPlace
                        ? Vector2.Lerp(windupPosition, takeoffPosition, EaseOutCubic(k)) + new Vector2(0f, tableLiftDirection * lift)
                        : Vector2.Lerp(windupPosition, hitPosition, attackK) + new Vector2(0f, tableLiftDirection * lift);
                    actorAnimationRoot.localScale = isCastInPlace
                        ? Vector3.Lerp(windupScale, activeAnimatedStartScale * 1.12f, EaseOut(k))
                        : Vector3.Lerp(windupScale, activeAnimatedStartScale * 1.26f, attackK);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < recoilEnd)
                {
                    var k = (t - impactTime) / (recoilEnd - impactTime);
                    var lift = isCastInPlace ? Mathf.Sin(k * Mathf.PI) * 10f : 0f;
                    actorAnimationRoot.anchoredPosition = isCastInPlace
                        ? takeoffPosition
                        : Vector2.Lerp(impactPosition, takeoffPosition, EaseOutCubic(k));
                    actorAnimationRoot.localScale = activeAnimatedStartScale * ((isCastInPlace ? 1.12f : 1.26f) - (isCastInPlace ? 0.02f : 0.18f) * k);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else if (t < landingStart)
                {
                    actorAnimationRoot.anchoredPosition = takeoffPosition;
                    actorAnimationRoot.localScale = activeAnimatedStartScale * (isCastInPlace ? 1.10f : 1.08f);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }
                else
                {
                    var k = (t - landingStart) / (1f - landingStart);
                    actorAnimationRoot.anchoredPosition = isCastInPlace
                        ? Vector2.Lerp(takeoffPosition, useBattleCastPosition ? activeAnimatedStartPosition : actionStartPosition, EaseOut(k))
                        : Vector2.Lerp(takeoffPosition, activeAnimatedStartPosition, EaseOut(k));
                    actorAnimationRoot.localScale = activeAnimatedStartScale * (1.08f - 0.08f * k);
                    actorAnimationRoot.localEulerAngles = activeAnimatedStartRotation;
                    UpdateAssistAttackAnimations(assistAnimations, t, takeoffEnd, windupEnd, impactTime, recoilEnd, landingStart);
                }

                ApplyActorMotionFollowerOffset(motionFollowerStarts, actorAnimationRoot.anchoredPosition - activeAnimatedStartPosition);
                yield return null;
            }

            if (!applied)
            {
                ApplyTargetChanges(log, isEndingAction);
            }

            RestoreActorMotionFollowers(motionFollowerStarts);
            RestoreActiveActorAnimation();
            RestoreAssistAttackAnimations(assistAnimations);
            if (isEndingAction)
            {
                yield return WaitBattleEndingSlowDeaths();
            }
        }

        private IEnumerator WaitBattleEndingSlowDeaths()
        {
            if (!battleEndingSlowDeathStarted)
            {
                yield break;
            }

            var elapsed = 0f;
            while (battleEndingSlowDeathCount > 0 && elapsed < BattleEndingDeathMaxWaitSeconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private List<AssistAttackAnimation> PrepareAssistAttackAnimations(BattleActionLog log, BattleUnitView targetView)
        {
            var result = new List<AssistAttackAnimation>();
            if (log == null || log.AssistActorIds == null || log.AssistActorIds.Count == 0)
            {
                return result;
            }

            foreach (var assistActorId in log.AssistActorIds)
            {
                if (string.IsNullOrWhiteSpace(assistActorId) || assistActorId == log.ActorId)
                {
                    continue;
                }

                if (!battleUnitViews.TryGetValue(assistActorId, out var assistView) || assistView == null || assistView.AnimationRoot == null)
                {
                    continue;
                }

                var root = assistView.AnimationRoot;
                StopShakeCard(root);
                UseCenterScalePivot(root);
                var start = root.anchoredPosition;
                var lunge = CalculateAssistLungeOffset(assistView, targetView);
                result.Add(new AssistAttackAnimation
                {
                    Root = root,
                    StartPosition = start,
                    ImpactPosition = start + lunge,
                    StartScale = root.localScale,
                    StartRotation = root.localEulerAngles,
                });
            }

            return result;
        }

        private static Vector2 CalculateAssistLungeOffset(BattleUnitView assistView, BattleUnitView targetView)
        {
            if (assistView == null || assistView.Root == null || targetView == null || targetView.Root == null)
            {
                throw new InvalidOperationException("Missing assist lunge view.");
            }

            var parent = assistView.Root.parent as RectTransform;
            if (parent == null)
            {
                throw new InvalidOperationException("Missing assist lunge parent.");
            }

            var assistWorld = assistView.Root.TransformPoint(assistView.Root.rect.center);
            var assistLocal = (Vector2)parent.InverseTransformPoint(assistWorld);
            var targetWorld = targetView.Root.TransformPoint(targetView.Root.rect.center);
            var targetLocal = (Vector2)parent.InverseTransformPoint(targetWorld);
            var delta = targetLocal - assistLocal;
            if (delta.sqrMagnitude < 1f)
            {
                throw new InvalidOperationException("Invalid assist lunge target offset.");
            }

            return delta.normalized * Mathf.Min(78f, Mathf.Max(46f, delta.magnitude * 0.34f));
        }

        private static void UpdateAssistAttackAnimations(
            List<AssistAttackAnimation> animations,
            float t,
            float takeoffEnd,
            float windupEnd,
            float impactTime,
            float recoilEnd,
            float landingStart)
        {
            if (animations == null || animations.Count == 0)
            {
                return;
            }

            foreach (var animation in animations)
            {
                if (animation.Root == null)
                {
                    continue;
                }

                if (t < windupEnd)
                {
                    animation.Root.anchoredPosition = animation.StartPosition;
                    animation.Root.localScale = animation.StartScale;
                }
                else if (t < impactTime)
                {
                    var k = EaseInCubic((t - windupEnd) / Math.Max(0.01f, impactTime - windupEnd));
                    animation.Root.anchoredPosition = Vector2.Lerp(animation.StartPosition, animation.ImpactPosition, k);
                    animation.Root.localScale = Vector3.Lerp(animation.StartScale, animation.StartScale * 1.16f, k);
                }
                else if (t < recoilEnd)
                {
                    var k = EaseOutCubic((t - impactTime) / Math.Max(0.01f, recoilEnd - impactTime));
                    animation.Root.anchoredPosition = Vector2.Lerp(animation.ImpactPosition, animation.StartPosition, k);
                    animation.Root.localScale = Vector3.Lerp(animation.StartScale * 1.16f, animation.StartScale, k);
                }
                else
                {
                    animation.Root.anchoredPosition = animation.StartPosition;
                    animation.Root.localScale = animation.StartScale;
                }

                animation.Root.localEulerAngles = animation.StartRotation;
            }
        }

        private static void SetAssistAttackImpactFrames(List<AssistAttackAnimation> animations)
        {
            if (animations == null)
            {
                return;
            }

            foreach (var animation in animations)
            {
                if (animation.Root == null)
                {
                    continue;
                }

                animation.Root.anchoredPosition = animation.ImpactPosition;
                animation.Root.localScale = animation.StartScale * 1.16f;
                animation.Root.localEulerAngles = animation.StartRotation;
            }
        }

        private static void RestoreAssistAttackAnimations(List<AssistAttackAnimation> animations)
        {
            if (animations == null)
            {
                return;
            }

            foreach (var animation in animations)
            {
                if (animation.Root == null)
                {
                    continue;
                }

                animation.Root.anchoredPosition = animation.StartPosition;
                animation.Root.localScale = animation.StartScale;
                animation.Root.localEulerAngles = animation.StartRotation;
            }
        }

        private void ApplyTargetChanges(BattleActionLog log, bool isEndingAction = false)
        {
            if (isEndingAction)
            {
                battleEndingSlowDeathStarted = false;
                battleEndingSlowDeathCount = 0;
            }

            var floatingSlotByTargetId = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var change in log.TargetChanges)
            {
                var floatingSlot = 0;
                if (!string.IsNullOrWhiteSpace(change.TargetId))
                {
                    floatingSlotByTargetId.TryGetValue(change.TargetId, out floatingSlot);
                    floatingSlotByTargetId[change.TargetId] = floatingSlot + 1;
                }

                ApplyHpChange(change, log.ActionType, log.ActorId, floatingSlot, isEndingAction);
                AccumulateBattleRuntimeStats(log, change);
            }

            UpdateBattleActionGauges(log);
            RenderBattleStatsPanel();
        }

        private void UpdateBattleActionGauges(BattleActionLog log)
        {
            if (log == null || log.GaugeStates == null)
            {
                return;
            }

            foreach (var gauge in log.GaugeStates)
            {
                if (string.IsNullOrWhiteSpace(gauge.UnitId))
                {
                    continue;
                }

                var ratio = Mathf.Clamp01(gauge.Ratio);
                battleActionGaugeByUnitId[gauge.UnitId] = ratio;
                if (battleUnitViews.TryGetValue(gauge.UnitId, out var view))
                {
                    AnimateBattleActionGauge(gauge.UnitId, view, ratio, BattleActionGaugeTweenSeconds);
                }
            }
        }

        private void AnimateBattleActionGauge(string unitId, BattleUnitView view, float ratio, float duration)
        {
            if (string.IsNullOrWhiteSpace(unitId) || view == null || view.ActionGaugeFill == null)
            {
                return;
            }

            if (battleActionGaugeCoroutines.TryGetValue(unitId, out var running) && running != null)
            {
                StopCoroutine(running);
            }

            battleActionGaugeCoroutines[unitId] = StartCoroutine(AnimateBattleActionGaugeFill(unitId, view, Mathf.Clamp01(ratio), duration));
        }

        private IEnumerator AnimateBattleActionGaugeFill(string unitId, BattleUnitView view, float targetRatio, float duration)
        {
            if (view == null || view.ActionGaugeFill == null)
            {
                yield break;
            }

            var fill = view.ActionGaugeFill;
            var startRatio = Mathf.Clamp01(fill.anchorMax.x);
            if (duration <= 0.01f || Mathf.Abs(startRatio - targetRatio) < 0.001f)
            {
                SetBattleActionGauge(view, targetRatio);
                battleActionGaugeCoroutines.Remove(unitId);
                yield break;
            }

            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (view.Root == null || fill == null)
                {
                    battleActionGaugeCoroutines.Remove(unitId);
                    yield break;
                }

                elapsed += GetBattlePlaybackDelta(Time.deltaTime);
                var k = Mathf.Clamp01(elapsed / duration);
                SetBattleActionGauge(view, Mathf.Lerp(startRatio, targetRatio, Mathf.SmoothStep(0f, 1f, k)));
                yield return null;
            }

            SetBattleActionGauge(view, targetRatio);
            battleActionGaugeCoroutines.Remove(unitId);
        }

        private void StopBattleActionGaugeAnimations()
        {
            foreach (var pair in battleActionGaugeCoroutines)
            {
                if (pair.Value != null)
                {
                    StopCoroutine(pair.Value);
                }
            }

            battleActionGaugeCoroutines.Clear();
        }

        private static void SetBattleActionGauge(BattleUnitView view, float ratio)
        {
            if (view == null || view.ActionGaugeFill == null)
            {
                return;
            }

            view.ActionGaugeFill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        }

        private void ShowActorSkillName(RectTransform actorRoot, string actorId, BattleSide actorSide, string skillId)
        {
            if (actorRoot == null
                || string.IsNullOrWhiteSpace(skillId)
                || IsBattleUnitFirstSkill(actorId, actorSide, skillId)
                || !runtime.Store.SkillById.ContainsKey(skillId))
            {
                return;
            }

            floatingNumberCoroutines.Add(StartCoroutine(FloatingNumber(actorRoot, GetSkillName(skillId), Color.white, PlaneBattleSkillTextFontSize, 0)));
        }

        private bool IsBattleUnitFirstSkill(string unitId, BattleSide side, string skillId)
        {
            var character = FindBattleUnit(unitId, side);
            return character != null
                && character.SkillIds != null
                && character.SkillIds.Length > 0
                && string.Equals(character.SkillIds[0], skillId, StringComparison.Ordinal);
        }

        private BattleUnitView FindPrimaryTargetView(BattleActionLog log)
        {
            foreach (var change in log.TargetChanges)
            {
                if (battleUnitViews.TryGetValue(change.TargetId, out var view) && view.Root != null)
                {
                    return view;
                }
            }

            foreach (var targetId in log.TargetIds)
            {
                if (battleUnitViews.TryGetValue(targetId, out var view) && view.Root != null)
                {
                    return view;
                }
            }

            return null;
        }

        private bool ShouldUseBattleCastPosition(BattleActionLog log)
        {
            if (log == null)
            {
                return false;
            }

            if (!IsOffensiveBattleAction(log))
            {
                return false;
            }

            if (CountBattleActionTargets(log) > 1)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(log.SkillId) || runtime == null || runtime.Store == null)
            {
                return false;
            }

            return runtime.Store.SkillById.TryGetValue(log.SkillId, out var skill)
                && string.Equals(skill.TargetType, "AllEnemy", StringComparison.Ordinal);
        }

        private static bool IsOffensiveBattleAction(BattleActionLog log)
        {
            return log != null
                && (string.Equals(log.ActionType, "Damage", StringComparison.Ordinal)
                    || string.Equals(log.ActionType, "BasicAttack", StringComparison.Ordinal));
        }

        private static int CountBattleActionTargets(BattleActionLog log)
        {
            if (log == null)
            {
                return 0;
            }

            var targetIds = new HashSet<string>(StringComparer.Ordinal);
            if (log.TargetIds != null)
            {
                foreach (var targetId in log.TargetIds)
                {
                    if (!string.IsNullOrWhiteSpace(targetId))
                    {
                        targetIds.Add(targetId);
                    }
                }
            }

            if (targetIds.Count > 0)
            {
                return targetIds.Count;
            }

            if (log.TargetChanges != null)
            {
                foreach (var change in log.TargetChanges)
                {
                    if (change != null && !string.IsNullOrWhiteSpace(change.TargetId))
                    {
                        targetIds.Add(change.TargetId);
                    }
                }
            }

            return targetIds.Count;
        }

        private static Vector2 CalculateLungeOffset(BattleUnitView actorView, BattleUnitView targetView)
        {
            if (actorView == null || actorView.Root == null || targetView == null || targetView.Root == null)
            {
                return new Vector2(0f, 28f);
            }

            var parent = actorView.Root.parent as RectTransform;
            if (parent == null)
            {
                return new Vector2(0f, 28f);
            }

            var actorWorld = actorView.Root.TransformPoint(actorView.Root.rect.center);
            var actorLocal = (Vector2)parent.InverseTransformPoint(actorWorld);
            var targetWorld = targetView.Root.TransformPoint(targetView.Root.rect.center);
            var targetLocal = (Vector2)parent.InverseTransformPoint(targetWorld);
            var delta = targetLocal - actorLocal;
            if (delta.sqrMagnitude < 1f)
            {
                return new Vector2(0f, 28f);
            }

            var distance = delta.magnitude;
            return delta.normalized * Mathf.Min(214f, Mathf.Max(72f, distance * 0.66f));
        }

        private Vector2 CalculateCastPosition(BattleUnitView actorView, Vector2 actorStartPosition)
        {
            if (actorView == null || actorView.Root == null || battleAnimationLayer == null)
            {
                return actorStartPosition;
            }

            var field = actorView.Root.parent as RectTransform;
            if (field == null)
            {
                return actorStartPosition;
            }

            var castAnchor = new Vector2(
                actorView.Side == BattleSide.Player ? PlaneBattlePlayerCastAnchorX : PlaneBattleEnemyCastAnchorX,
                PlaneBattleMiddleLaneAnchorY);
            var castWorld = field.TransformPoint(new Vector3(
                field.rect.xMin + field.rect.width * castAnchor.x,
                field.rect.yMin + field.rect.height * castAnchor.y,
                0f));
            return (Vector2)battleAnimationLayer.InverseTransformPoint(castWorld) + new Vector2(0f, PlaneBattleUnitVerticalOffset);
        }

        private static void SetActorImpactFrame(
            RectTransform actorRoot,
            bool isCastInPlace,
            Vector2 hoverPosition,
            Vector2 hitPosition,
            Vector3 startScale,
            Vector3 startRotation)
        {
            if (actorRoot == null)
            {
                return;
            }

            actorRoot.anchoredPosition = isCastInPlace ? hoverPosition : hitPosition;
            actorRoot.localScale = startScale * (isCastInPlace ? 1.10f : 1.26f);
            actorRoot.localEulerAngles = startRotation;
        }

        private static Dictionary<RectTransform, Vector2> CaptureActorMotionFollowerStarts(BattleUnitView view, RectTransform actorRoot)
        {
            var result = new Dictionary<RectTransform, Vector2>();
            if (view == null || !view.IsBattlePawn || view.MotionFollowerRoot == null || view.MotionFollowerRoot == actorRoot)
            {
                return result;
            }

            result[view.MotionFollowerRoot] = view.MotionFollowerRoot.anchoredPosition;
            return result;
        }

        private static void SetActorActionPosition(
            RectTransform actorRoot,
            Vector2 position,
            Vector2 actorStartPosition,
            Dictionary<RectTransform, Vector2> motionFollowerStarts)
        {
            if (actorRoot == null)
            {
                return;
            }

            actorRoot.anchoredPosition = position;
            ApplyActorMotionFollowerOffset(motionFollowerStarts, position - actorStartPosition);
        }

        private static void ApplyActorMotionFollowerOffset(Dictionary<RectTransform, Vector2> motionFollowerStarts, Vector2 offset)
        {
            if (motionFollowerStarts == null)
            {
                return;
            }

            foreach (var pair in motionFollowerStarts)
            {
                if (pair.Key != null)
                {
                    pair.Key.anchoredPosition = pair.Value + offset;
                }
            }
        }

        private static void RestoreActorMotionFollowers(Dictionary<RectTransform, Vector2> motionFollowerStarts)
        {
            if (motionFollowerStarts == null)
            {
                return;
            }

            foreach (var pair in motionFollowerStarts)
            {
                if (pair.Key != null)
                {
                    pair.Key.anchoredPosition = pair.Value;
                }
            }
        }

        private static float EaseIn(float value)
        {
            return value * value;
        }

        private static float EaseInCubic(float value)
        {
            return value * value * value;
        }

        private static float EaseOut(float value)
        {
            return 1f - (1f - value) * (1f - value);
        }

        private static float EaseOutCubic(float value)
        {
            var t = 1f - value;
            return 1f - t * t * t;
        }

        private static float EaseOutBack(float value)
        {
            const float overshoot = 1.72f;
            var t = value - 1f;
            return 1f + t * t * ((overshoot + 1f) * t + overshoot);
        }

        private void ApplyHpChange(BattleTargetChangeLog change, string actionType, string actorId, int floatingSlot, bool isEndingAction = false)
        {
            battleCurrentHpByUnitId[change.TargetId] = change.AfterHp;
            if (!battleUnitViews.TryGetValue(change.TargetId, out var view))
            {
                return;
            }

            if (view.Root == null || view.Fill == null)
            {
                return;
            }

            view.CurrentHp = change.AfterHp;
            if (change.AfterHp > 0)
            {
                SetBattleCardVisible(view, true);
            }

            var ratio = Mathf.Clamp01(change.AfterHp / (float)Math.Max(1, change.MaxHp));
            UpdateBattleHpBar(view, ratio, change.AfterHp > change.BeforeHp);
            if (view.HpText != null)
            {
                view.HpText.text = change.AfterHp + "/" + change.MaxHp;
            }
            UpdateBattleStatusIcons(view, change);
            var hasValue = change.Value > 0;
            var isHeal = actionType == "Heal" && (hasValue || change.DisplayKind == "Heal") || change.AfterHp > change.BeforeHp;
            var feedbackKind = ResolveCombatFeedbackKind(change, isHeal);
            var color = ResolveFloatingTextColor(change, isHeal);
            var label = BuildTargetFloatingLabel(change, isHeal);
            var isEndingFatalDeath = isEndingAction
                && change.BeforeHp > 0
                && change.AfterHp <= 0
                && ShouldHideDeadBattleCard(change.TargetId, view.Side, actorId);
            if (string.IsNullOrWhiteSpace(label))
            {
                if (feedbackKind != "None" && feedbackKind != "Hit")
                {
                    StartBattleFeedbackCoroutine(CombatFeedbackEffect(GetBattleCardFeedbackRoot(view), feedbackKind, isEndingFatalDeath));
                }

                if (change.DisplayEvent == "GhostStart")
                {
                    StartBattleFeedbackCoroutine(GhostDeathCard(view));
                }

                return;
            }

            if (feedbackKind != "None")
            {
                StartBattleFeedbackCoroutine(CombatFeedbackEffect(GetBattleCardFeedbackRoot(view), feedbackKind, isEndingFatalDeath));
            }

            var isCritical = IsCriticalDamage(change, isHeal, hasValue);
            var isGaugeChange = change.DisplayEvent == "Gauge";
            if (change.DisplayText == "闪避")
            {
                StartBattleFeedbackCoroutine(DodgeCardReaction(view));
            }
            else if (!isHeal && hasValue && !isGaugeChange && (change.AfterHp > 0 || isEndingFatalDeath))
            {
                StartNormalHitCardReaction(view, isEndingFatalDeath);
            }

            floatingNumberCoroutines.Add(StartCoroutine(isCritical || !isHeal && hasValue && !isGaugeChange
                ? DamageFloatingNumber(view.Root, label, color, floatingSlot)
                : FloatingNumber(view.Root, label, color, PlaneBattleFloatingTextFontSize, floatingSlot)));
            if (change.DisplayEvent == "GhostStart")
            {
                StartBattleFeedbackCoroutine(GhostDeathCard(view));
            }
            else if (change.DisplayEvent == "GhostRevive")
            {
                StartBattleFeedbackCoroutine(ReviveCard(view));
            }

            if (change.AfterHp <= 0 && ShouldHideDeadBattleCard(change.TargetId, view.Side, actorId))
            {
                var showCorpseLoot = view.Side == BattleSide.Enemy && change.BeforeHp > 0;
                if (isEndingAction && change.BeforeHp > 0)
                {
                    battleEndingSlowDeathStarted = true;
                    StartBattleFeedbackCoroutine(BattleEndingSlowDeathCard(view, showCorpseLoot));
                }
                else
                {
                    StartBattleFeedbackCoroutine(ShatterDeadBattleCard(view, 0.58f, showCorpseLoot));
                }
            }
        }

        private bool ShouldHideDeadBattleCard(string targetId, BattleSide targetSide, string actorId)
        {
            if (!HasStayOnFieldAfterDeathSkill(targetId, targetSide))
            {
                return true;
            }

            return ActorBlocksStayOnFieldAfterDeath(actorId);
        }

        private bool ActorBlocksStayOnFieldAfterDeath(string actorId)
        {
            if (string.IsNullOrWhiteSpace(actorId))
            {
                return false;
            }

            if (battleUnitViews.TryGetValue(actorId, out var actorView))
            {
                var actor = FindBattleUnit(actorId, actorView.Side);
                return HasSkillType(actor, "PassiveExorcism");
            }

            return HasSkillType(FindBattleUnit(actorId, BattleSide.Player), "PassiveExorcism")
                || HasSkillType(FindBattleUnit(actorId, BattleSide.Enemy), "PassiveExorcism");
        }

        private IEnumerator HideDeadBattleCard(BattleUnitView view)
        {
            yield return new WaitForSeconds(0.52f);
            if (view == null || view.Root == null || view.CurrentHp > 0)
            {
                yield break;
            }

            SetBattleCardVisible(view, false);
        }

        private IEnumerator ShatterDeadBattleCard(BattleUnitView view, float delay, bool showCorpseLoot = false)
        {
            if (view == null || view.Root == null)
            {
                yield break;
            }

            yield return new WaitForSeconds(Mathf.Max(0f, delay));
            yield return ShatterCardVisual(view, true);
            if (showCorpseLoot)
            {
                ShowCorpseLootDrop(view);
            }

            if (view != null && view.CurrentHp <= 0)
            {
                SetBattleCardVisible(view, false);
            }
        }

        private IEnumerator BattleEndingSlowDeathCard(BattleUnitView view, bool showCorpseLoot)
        {
            battleEndingSlowDeathCount++;
            yield return SlowEndingDeathCard(view, showCorpseLoot);
            battleEndingSlowDeathCount = Math.Max(0, battleEndingSlowDeathCount - 1);
        }

        private void ShowCorpseLootDrop(BattleUnitView view)
        {
            var root = view == null ? null : view.Root;
            var parentLayer = battleAnimationLayer != null ? battleAnimationLayer : (root == null ? null : root.parent as RectTransform);
            if (root == null || parentLayer == null)
            {
                return;
            }

            var corners = new Vector3[4];
            root.GetWorldCorners(corners);
            var worldCenter = (corners[0] + corners[2]) * 0.5f;
            var localCenter = (Vector2)parentLayer.InverseTransformPoint(worldCenter);
            var parent = CreateContainer(parentLayer, "CorpseLootDrop");
            parent.anchorMin = new Vector2(0.5f, 0.5f);
            parent.anchorMax = new Vector2(0.5f, 0.5f);
            parent.pivot = new Vector2(0.5f, 0.5f);
            parent.sizeDelta = new Vector2(160f, 160f);
            parent.anchoredPosition = localCenter + new Vector2(0f, -20f);
            parent.SetAsLastSibling();
            persistentCorpseLootDrops.Add(parent);

            var loot = PickCorpseLootVisuals();
            for (var i = 0; i < loot.Count; i++)
            {
                var item = loot[i];
                var x = (i - (loot.Count - 1) * 0.5f) * 42f;
                if (item.ShowBeam)
                {
                    CreateLootLightPillar(parent, new Vector2(x, 8f), item.Color);
                }

                var icon = CreatePanel(parent, "CorpseLootIcon", item.Color);
                icon.anchorMin = new Vector2(0.5f, 0.5f);
                icon.anchorMax = new Vector2(0.5f, 0.5f);
                icon.pivot = new Vector2(0.5f, 0.5f);
                icon.sizeDelta = new Vector2(34f, 34f);
                icon.anchoredPosition = new Vector2(x, -8f);
                var image = icon.GetComponent<Image>();
                if (icons.TryGetValue(item.IconKey, out var sprite))
                {
                    image.sprite = sprite;
                    image.color = Color.white;
                    image.preserveAspect = true;
                }
            }
        }

        private List<LootVisualItem> PickCorpseLootVisuals()
        {
            var result = new List<LootVisualItem>
            {
                new LootVisualItem { IconKey = "gold", Color = Color.white, ShowBeam = false },
            };

            if (UnityEngine.Random.Range(0, 100) < 18)
            {
                result.Add(new LootVisualItem { IconKey = "diamond", Color = new Color(0.36f, 0.88f, 1f, 1f), ShowBeam = true });
            }

            if (UnityEngine.Random.Range(0, 100) < 35)
            {
                var qualities = new[] { "green", "blue", "purple", "orange" };
                var quality = qualities[UnityEngine.Random.Range(0, qualities.Length)];
                result.Add(new LootVisualItem
                {
                    IconKey = "weapon",
                    Color = QualityColor(quality),
                    ShowBeam = quality != "white",
                });
            }

            return result;
        }

        private void CreateLootLightPillar(RectTransform parent, Vector2 position, Color color)
        {
            var pillar = CreatePanel(parent, "LootLightPillar", color);
            pillar.anchorMin = new Vector2(0.5f, 0.5f);
            pillar.anchorMax = new Vector2(0.5f, 0.5f);
            pillar.pivot = new Vector2(0.5f, 0f);
            pillar.sizeDelta = new Vector2(20f, 96f);
            pillar.anchoredPosition = position + new Vector2(0f, -10f);
            var image = pillar.GetComponent<Image>();
            image.color = new Color(color.r, color.g, color.b, 0.42f);

            var core = CreatePanel(parent, "LootLightCore", color);
            core.anchorMin = new Vector2(0.5f, 0.5f);
            core.anchorMax = new Vector2(0.5f, 0.5f);
            core.pivot = new Vector2(0.5f, 0f);
            core.sizeDelta = new Vector2(7f, 104f);
            core.anchoredPosition = position + new Vector2(0f, -12f);
            core.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.62f);
        }

        private IEnumerator SlowEndingDeathCard(BattleUnitView view, bool showCorpseLoot = false)
        {
            if (view == null || view.Root == null)
            {
                yield break;
            }

            yield return new WaitForSeconds(0.48f);
            if (view == null || view.Root == null || view.CurrentHp > 0)
            {
                yield break;
            }

            var visual = GetBattleCardFeedbackRoot(view);
            if (visual != null)
            {
                StopShakeCard(visual);
                var startScale = visual.localScale;
                var startRotation = visual.localEulerAngles;
                var leanRotation = startRotation + new Vector3(0f, 0f, view.Side == BattleSide.Player ? 5f : -5f);
                var elapsed = 0f;
                const float anticipation = 0.72f;
                while (elapsed < anticipation)
                {
                    if (visual == null || view.Root == null || view.CurrentHp > 0)
                    {
                        yield break;
                    }

                    elapsed += Time.deltaTime;
                    var t = Mathf.Clamp01(elapsed / anticipation);
                    visual.localScale = Vector3.Lerp(startScale, startScale * 1.08f, EaseOutBack(t));
                    visual.localEulerAngles = Vector3.Lerp(startRotation, leanRotation, EaseOut(t));
                    yield return null;
                }
            }

            yield return ShatterCardVisual(view, true, 2.05f);
            if (showCorpseLoot)
            {
                ShowCorpseLootDrop(view);
            }

            if (view != null && view.CurrentHp <= 0)
            {
                SetBattleCardVisible(view, false);
            }
        }

        private IEnumerator GhostDeathCard(BattleUnitView view)
        {
            if (view == null || view.Root == null)
            {
                yield break;
            }

            yield return ShatterCardVisual(view, false);
            SetVisualAlpha(view.AnimationRoot, 0.18f);
        }

        private IEnumerator ShatterCardVisual(BattleUnitView view, bool fadeOut, float duration = 0.68f)
        {
            var visual = GetBattleCardFeedbackRoot(view);
            if (visual == null)
            {
                yield break;
            }

            StopShakeCard(visual);
            var shardLayer = CreateContainer(visual.parent, fadeOut ? "DeathShatter" : "GhostShatter");
            Stretch(shardLayer);
            UseCenterScalePivot(shardLayer);
            shardLayer.anchoredPosition = Vector2.zero;
            var shards = CreateCardShatterParticles(shardLayer, fadeOut);
            SetVisualAlpha(visual, 0f);
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (shardLayer == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                foreach (var shard in shards)
                {
                    if (shard.Rect == null || shard.Image == null)
                    {
                        continue;
                    }

                    var eased = EaseOutCubic(t);
                    shard.Rect.anchoredPosition = Vector2.Lerp(shard.Start, shard.End, eased);
                    shard.Rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, shard.Rotation, eased));
                    shard.Rect.localScale = Vector3.one * Mathf.Lerp(shard.StartScale, shard.EndScale, t);
                    var color = shard.Color;
                    shard.Image.color = new Color(color.r, color.g, color.b, 1f - EaseIn(t));
                }

                yield return null;
            }

            if (shardLayer != null)
            {
                Destroy(shardLayer.gameObject);
            }

            if (!fadeOut)
            {
                SetVisualAlpha(visual, 0.18f);
            }
        }

        private List<EffectParticle> CreateCardShatterParticles(RectTransform parent, bool fadeOut)
        {
            var result = new List<EffectParticle>();
            var colors = new[]
            {
                new Color(0.34f, 0.27f, 0.17f, 1f),
                new Color(0.18f, 0.13f, 0.08f, 1f),
                new Color(0.70f, 0.18f, 0.12f, 1f),
                new Color(0.95f, 0.72f, 0.30f, 1f),
            };
            var ends = new[]
            {
                new Vector2(-96f, 72f), new Vector2(-66f, 104f), new Vector2(-24f, 118f),
                new Vector2(28f, 114f), new Vector2(72f, 88f), new Vector2(106f, 48f),
                new Vector2(116f, -8f), new Vector2(86f, -62f), new Vector2(44f, -102f),
                new Vector2(-10f, -116f), new Vector2(-58f, -92f), new Vector2(-102f, -48f),
                new Vector2(-122f, 4f), new Vector2(122f, 34f), new Vector2(4f, 132f),
                new Vector2(18f, -132f), new Vector2(-38f, 38f), new Vector2(40f, -36f),
            };

            for (var i = 0; i < ends.Length; i++)
            {
                var size = i % 4 == 0 ? 30f : i % 4 == 1 ? 24f : i % 4 == 2 ? 18f : 14f;
                var start = new Vector2((i % 5 - 2) * 10f, (i / 5 - 1) * 12f);
                var particle = CreateEffectParticle(parent, "CardShard" + i, start, ends[i], size, colors[i % colors.Length], 0f, 1f, fadeOut ? 0.42f : 0.34f);
                particle.Rect.sizeDelta = new Vector2(size, size * (i % 2 == 0 ? 0.58f : 0.86f));
                particle.Rotation = i % 2 == 0 ? 180f + i * 11f : -160f - i * 9f;
                result.Add(particle);
            }

            return result;
        }

        private IEnumerator DodgeCardReaction(BattleUnitView view)
        {
            var target = GetBattleCardFeedbackRoot(view);
            if (target == null)
            {
                yield break;
            }

            var start = target.anchoredPosition;
            var back = start + GetDodgeRetreatOffset(view);
            var duration = 0.42f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                if (t < 0.34f)
                {
                    var k = t / 0.34f;
                    target.anchoredPosition = Vector2.Lerp(start, back, EaseOut(k));
                }
                else if (t < 0.56f)
                {
                    target.anchoredPosition = back;
                }
                else
                {
                    var k = (t - 0.56f) / 0.44f;
                    target.anchoredPosition = Vector2.Lerp(back, start, EaseOutCubic(k));
                }

                yield return null;
            }

            if (target != null)
            {
                target.anchoredPosition = start;
            }
        }

        private static Vector2 GetDodgeRetreatOffset(BattleUnitView view)
        {
            if (view == null)
            {
                return new Vector2(0f, -24f);
            }

            return view.Side == BattleSide.Player ? new Vector2(-34f, 0f) : new Vector2(34f, 0f);
        }

        private IEnumerator ReviveCard(BattleUnitView view)
        {
            if (view == null || view.Root == null)
            {
                yield break;
            }

            SetBattleCardVisible(view, true);
            SetVisualAlpha(view.AnimationRoot, 1f);
            yield return CombatFeedbackEffect(GetBattleCardFeedbackRoot(view), "Revive");
        }

        private static void SetVisualAlpha(RectTransform target, float alpha)
        {
            if (target == null)
            {
                return;
            }

            var group = target.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = target.gameObject.AddComponent<CanvasGroup>();
            }

            group.alpha = alpha;
        }

        private static void SetBattleCardVisible(BattleUnitView view, bool visible)
        {
            if (view == null || view.Root == null)
            {
                return;
            }

            var group = view.Root.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = view.Root.gameObject.AddComponent<CanvasGroup>();
            }

            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }

        private void UpdateBattleHpBar(BattleUnitView view, float ratio, bool isHeal)
        {
            if (view.HpDelayCoroutine != null)
            {
                StopCoroutine(view.HpDelayCoroutine);
                view.HpDelayCoroutine = null;
            }

            view.Fill.anchorMax = new Vector2(ratio, 1f);
            if (view.DelayFill == null)
            {
                return;
            }

            if (isHeal)
            {
                view.DelayFill.anchorMax = new Vector2(ratio, 1f);
                return;
            }

            var currentDelayRatio = view.DelayFill.anchorMax.x;
            if (currentDelayRatio <= ratio)
            {
                view.DelayFill.anchorMax = new Vector2(ratio, 1f);
                return;
            }

            view.HpDelayCoroutine = StartCoroutine(AnimateDelayedHpFill(view, currentDelayRatio, ratio));
        }

        private IEnumerator AnimateDelayedHpFill(BattleUnitView view, float fromRatio, float toRatio)
        {
            yield return new WaitForSeconds(0.18f);
            const float duration = 0.42f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (view == null || view.DelayFill == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                view.DelayFill.anchorMax = new Vector2(Mathf.Lerp(fromRatio, toRatio, EaseOut(t)), 1f);
                yield return null;
            }

            if (view != null && view.DelayFill != null)
            {
                view.DelayFill.anchorMax = new Vector2(toRatio, 1f);
                view.HpDelayCoroutine = null;
            }
        }

        private static string ResolveCombatFeedbackKind(BattleTargetChangeLog change, bool isHeal)
        {
            if (isHeal)
            {
                return "Heal";
            }

            if (change.DisplayKind == "Buff")
            {
                return "Buff";
            }

            if (change.DisplayKind == "Debuff")
            {
                return "Debuff";
            }

            if (change.DisplayText == "闪避" || change.DisplayEvent == "GhostTick" || change.DisplayEvent == "GhostStart")
            {
                return "None";
            }

            return "Hit";
        }

        private string BuildTargetFloatingLabel(BattleTargetChangeLog change, bool isHeal)
        {
            if (change.DisplayEvent == "GhostStart" || change.DisplayEvent == "GhostTick")
            {
                return string.Empty;
            }

            if (change.Value > 0)
            {
                if (change.DisplayEvent == "Gauge")
                {
                    return "行动+" + change.Value;
                }

                return (isHeal ? "+" : "-") + change.Value;
            }

            if (change.DisplayEvent == "Gauge" && change.Value < 0)
            {
                return "行动" + change.Value;
            }

            if (!string.IsNullOrWhiteSpace(change.DisplayTextId))
            {
                return runtime.Language.Get(change.DisplayTextId);
            }

            return change.DisplayText ?? string.Empty;
        }

        private static bool IsCriticalDamage(BattleTargetChangeLog change, bool isHeal, bool hasValue)
        {
            return !isHeal
                && hasValue
                && string.Equals(change.DisplayText, "暴击", StringComparison.Ordinal);
        }

        private void UpdateBattleStatusIcons(BattleUnitView view, BattleTargetChangeLog change)
        {
            if (view == null || view.StatusBar == null || string.IsNullOrWhiteSpace(change.DisplayEffectId))
            {
                return;
            }

            if (change.DisplayKind != "Buff" && change.DisplayKind != "Debuff")
            {
                return;
            }

            if (change.DisplayEvent == "GhostRevive")
            {
                view.StatusIcons.RemoveAll(icon => icon.EffectId == "ghost_revive");
                RenderBattleStatusIcons(view);
                return;
            }

            if (change.DisplayEvent == "Remove")
            {
                view.StatusIcons.RemoveAll(icon => icon.EffectId == change.DisplayEffectId);
                RenderBattleStatusIcons(view);
                return;
            }

            if (!string.IsNullOrWhiteSpace(change.DisplayEvent)
                && change.DisplayEvent != "Add"
                && change.DisplayEvent != "GhostStart"
                && change.DisplayEvent != "GhostTick")
            {
                return;
            }

            var label = ResolveBattleStatusIconLabel(change);
            var existing = view.StatusIcons.Find(icon => icon.EffectId == change.DisplayEffectId);
            if (existing != null)
            {
                existing.Label = label;
                existing.Kind = change.DisplayKind;
                existing.Undispellable = IsUndispellableStatus(change.DisplayEffectId);
            }
            else
            {
                if (view.StatusIcons.Count >= 6)
                {
                    view.StatusIcons.RemoveAt(0);
                }

                view.StatusIcons.Add(new BattleStatusIcon
                {
                    EffectId = change.DisplayEffectId,
                    Label = label,
                    Kind = change.DisplayKind,
                    Undispellable = IsUndispellableStatus(change.DisplayEffectId),
                });
            }

            RenderBattleStatusIcons(view);
        }

        private string ResolveBattleStatusIconLabel(BattleTargetChangeLog change)
        {
            if (change.DisplayEffectId == "ghost_revive")
            {
                return Math.Max(0, change.DisplayDuration).ToString();
            }

            if (runtime.Store.SkillEffectById.TryGetValue(change.DisplayEffectId, out var stackEffect)
                && (stackEffect.EffectType == "PoisonPercent" || stackEffect.EffectType == "BleedPercent")
                && change.DisplayStacks > 0)
            {
                return Math.Min(9, change.DisplayStacks).ToString();
            }

            if (runtime.Store.SkillEffectById.TryGetValue(change.DisplayEffectId, out var mechanicEffect)
                && mechanicEffect.IsMechanic
                && change.DisplayDuration > 0)
            {
                return Math.Max(0, change.DisplayDuration).ToString();
            }

            var text = string.Empty;
            if (!string.IsNullOrWhiteSpace(change.DisplayTextId))
            {
                text = runtime.Language.Get(change.DisplayTextId);
            }
            else if (!string.IsNullOrWhiteSpace(change.DisplayText))
            {
                text = change.DisplayText;
            }
            else if (runtime.Store.SkillEffectById.TryGetValue(change.DisplayEffectId, out var effect))
            {
                text = runtime.Language.Get(effect.NameTextId);
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                text = change.DisplayKind == "Buff" ? "增" : "减";
            }

            return text.Substring(0, 1);
        }

        private void RenderBattleStatusIcons(BattleUnitView view)
        {
            ClearChildren(view.StatusBar);
            var iconSize = view.IsBattlePawn ? 22f : BattleCardBodyWidth / 6f;
            var textSize = view.IsBattlePawn ? 13 : 18;
            for (var i = 0; i < 6; i++)
            {
                if (i >= view.StatusIcons.Count)
                {
                    BuildBattleStatusEmptyCell(view.StatusBar, iconSize);
                    continue;
                }

                var icon = view.StatusIcons[i];
                var cell = CreatePanel(view.StatusBar, "StatusIcon", ResolveBattleStatusIconColor(icon.Kind));
                SetFixedLayout(cell, iconSize, iconSize);
                cell.GetComponent<Image>().raycastTarget = false;
                if (icon.Undispellable)
                {
                    var outline = cell.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color(1f, 1f, 1f, 0.95f);
                    outline.effectDistance = new Vector2(2f, -2f);
                }

                var text = AddCompactText(cell, icon.Label, textSize, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
                Stretch(text.rectTransform);
                AddTextOutline(text);
            }
        }

        private static Color ResolveBattleStatusIconColor(string kind)
        {
            return kind == "Buff"
                ? new Color(0.12f, 0.35f, 0.92f, 0.95f)
                : new Color(0.55f, 0.24f, 0.86f, 0.95f);
        }

        private bool IsUndispellableStatus(string effectId)
        {
            if (effectId == "ghost_revive")
            {
                return true;
            }

            return runtime != null
                && runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect)
                && effect.DispelType == "Undispellable";
        }

        private static Color ResolveFloatingTextColor(BattleTargetChangeLog change, bool isHeal)
        {
            if (isHeal)
            {
                return new Color(0.35f, 1f, 0.42f, 1f);
            }

            if (change.DisplayEvent == "Gauge")
            {
                return new Color(1f, 0.82f, 0.16f, 1f);
            }

            if (change.DisplayKind == "Buff")
            {
                return new Color(0.25f, 0.55f, 1f, 1f);
            }

            if (change.DisplayKind == "Debuff")
            {
                return new Color(0.72f, 0.38f, 1f, 1f);
            }

            return new Color(1f, 0.35f, 0.25f, 1f);
        }

        private void StartNormalHitCardReaction(BattleUnitView view, bool slow = false)
        {
            var target = GetBattleCardFeedbackRoot(view);
            if (target == null)
            {
                return;
            }

            StartShakeCard(target, slow);
        }

        private static RectTransform GetBattleCardFeedbackRoot(BattleUnitView view)
        {
            if (view == null)
            {
                return null;
            }

            return view.AnimationRoot != null ? view.AnimationRoot : view.Body != null ? view.Body : view.Root;
        }

        private Coroutine StartBattleFeedbackCoroutine(IEnumerator routine)
        {
            var coroutine = StartCoroutine(routine);
            battleFeedbackCoroutines.Add(coroutine);
            return coroutine;
        }

        private void PromoteActorToBattleAnimationLayer(RectTransform actorRoot, RectTransform cardReference)
        {
            activeAnimatedOriginalParent = null;
            if (actorRoot == null || battleAnimationLayer == null || actorRoot.parent == battleAnimationLayer)
            {
                return;
            }

            activeAnimatedOriginalParent = actorRoot.parent as RectTransform;
            if (activeAnimatedOriginalParent == null)
            {
                return;
            }

            activeAnimatedOriginalSiblingIndex = actorRoot.GetSiblingIndex();
            activeAnimatedOriginalAnchorMin = actorRoot.anchorMin;
            activeAnimatedOriginalAnchorMax = actorRoot.anchorMax;
            activeAnimatedOriginalAnchoredPosition = actorRoot.anchoredPosition;
            activeAnimatedOriginalSizeDelta = actorRoot.sizeDelta;
            activeAnimatedOriginalOffsetMin = actorRoot.offsetMin;
            activeAnimatedOriginalOffsetMax = actorRoot.offsetMax;
            activeAnimatedOriginalPivot = actorRoot.pivot;
            activeAnimatedOriginalScale = actorRoot.localScale;
            activeAnimatedOriginalRotation = actorRoot.localEulerAngles;

            var reference = cardReference != null ? cardReference : actorRoot;
            var corners = new Vector3[4];
            reference.GetWorldCorners(corners);
            var localMin = (Vector2)battleAnimationLayer.InverseTransformPoint(corners[0]);
            var localMax = (Vector2)battleAnimationLayer.InverseTransformPoint(corners[2]);
            var localCenter = (localMin + localMax) * 0.5f;
            var localSize = localMax - localMin;

            actorRoot.SetParent(battleAnimationLayer, false);
            actorRoot.SetAsLastSibling();
            actorRoot.anchorMin = new Vector2(0.5f, 0.5f);
            actorRoot.anchorMax = new Vector2(0.5f, 0.5f);
            actorRoot.pivot = new Vector2(0.5f, 0.5f);
            actorRoot.sizeDelta = localSize;
            actorRoot.anchoredPosition = localCenter;
            actorRoot.localScale = activeAnimatedOriginalScale;
            actorRoot.localEulerAngles = activeAnimatedOriginalRotation;
        }

        private void StartShakeCard(RectTransform target, bool slow = false)
        {
            if (target == null || target == activeAnimatedRoot)
            {
                return;
            }

            if (activeShakeCoroutines.TryGetValue(target, out var running))
            {
                if (running != null)
                {
                    StopCoroutine(running);
                }

                if (shakeStartPositions.TryGetValue(target, out var start))
                {
                    target.anchoredPosition = start;
                }
            }
            else
            {
                shakeStartPositions[target] = target.anchoredPosition;
            }

            activeShakeCoroutines[target] = StartCoroutine(ShakeCard(target, shakeStartPositions[target], slow));
        }

        private void StopShakeCard(RectTransform target)
        {
            if (target == null)
            {
                return;
            }

            if (activeShakeCoroutines.TryGetValue(target, out var running) && running != null)
            {
                StopCoroutine(running);
            }

            if (shakeStartPositions.TryGetValue(target, out var start))
            {
                target.anchoredPosition = start;
            }

            activeShakeCoroutines.Remove(target);
            shakeStartPositions.Remove(target);
        }

        private IEnumerator ShakeCard(RectTransform target, Vector2 start, bool slow = false)
        {
            if (target == null || target == activeAnimatedRoot)
            {
                yield break;
            }

            var duration = slow ? 0.95f : 0.34f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (target == null)
                {
                    yield break;
                }

                if (target == activeAnimatedRoot)
                {
                    target.anchoredPosition = start;
                    activeShakeCoroutines.Remove(target);
                    shakeStartPositions.Remove(target);
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var strength = Mathf.Lerp(slow ? 18f : 12f, 0f, EaseOut(t));
                var phase = Mathf.FloorToInt(t * (slow ? 6f : 10f));
                var x = phase % 2 == 0 ? strength : -strength;
                var y = phase % 3 == 0 ? strength * 0.55f : -strength * 0.35f;
                target.anchoredPosition = start + new Vector2(x, y);
                yield return null;
            }

            if (target != null)
            {
                target.anchoredPosition = start;
                activeShakeCoroutines.Remove(target);
                shakeStartPositions.Remove(target);
            }
        }

        private IEnumerator CombatFeedbackEffect(RectTransform parent, string feedbackKind, bool slow = false)
        {
            if (parent == null)
            {
                yield break;
            }

            var heal = feedbackKind == "Heal";
            var buff = feedbackKind == "Buff";
            var debuff = feedbackKind == "Debuff";
            var revive = feedbackKind == "Revive";
            var hit = feedbackKind == "Hit";
            var effect = CreateContainer(parent, feedbackKind + "Effect");
            effect.anchorMin = new Vector2(0.5f, 0.5f);
            effect.anchorMax = new Vector2(0.5f, 0.5f);
            effect.pivot = new Vector2(0.5f, 0.5f);
            effect.sizeDelta = new Vector2(PlaneBattleFeedbackLayerSize, PlaneBattleFeedbackLayerSize);
            UseCenterScalePivot(effect);
            effect.anchoredPosition = Vector2.zero;
            var feedbackScale = heal ? PlaneBattleFeedbackScale * 2f : revive ? PlaneBattleFeedbackScale * 1.10f : PlaneBattleFeedbackScale;
            effect.localScale = Vector3.one * feedbackScale;
            var layout = effect.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            var particles = heal
                ? CreateHealEffectParticles(effect)
                : revive
                    ? CreateReviveEffectParticles(effect)
                : buff
                    ? CreateBuffEffectParticles(effect)
                    : debuff
                        ? CreateDebuffEffectParticles(effect)
                : CreateHitEffectParticles(effect);
            if (hit)
            {
                AddHitExplosionCircle(effect, "HitExplosionRingA", 34f, new Color(1f, 0.12f, 0.10f, 0.95f));
                AddHitExplosionCircle(effect, "HitExplosionRingB", 20f, new Color(0.82f, 0.02f, 0.04f, 0.85f));
            }

            var duration = slow && hit ? 1.42f : heal ? 0.95f : revive ? 0.95f : hit ? 0.58f : 0.82f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (effect == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                if (hit)
                {
                    UpdateHitExplosionCircles(effect, t);
                }

                foreach (var particle in particles)
                {
                    if (particle.Rect == null || particle.Image == null)
                    {
                        continue;
                    }

                    var localT = Mathf.Clamp01((t - particle.Delay) / Math.Max(0.01f, 1f - particle.Delay));
                    var eased = hit ? EaseOut(localT) : EaseOutCubic(localT);
                    particle.Rect.anchoredPosition = Vector2.Lerp(particle.Start, particle.End, eased);
                    particle.Rect.localScale = Vector3.one * Mathf.Lerp(particle.StartScale, particle.EndScale, localT);
                    var alpha = Mathf.Sin(localT * Mathf.PI);
                    if (hit)
                    {
                        alpha = 1f - localT;
                    }

                    var color = particle.Color;
                    particle.Image.color = new Color(color.r, color.g, color.b, alpha);
                }

                yield return null;
            }

            if (effect != null)
            {
                Destroy(effect.gameObject);
            }
        }

        private IEnumerator CombatSpriteSequenceEffect(RectTransform parent, string prefix, float duration)
        {
            if (parent == null || !battleEffectFrames.TryGetValue(prefix, out var frames) || frames.Count == 0)
            {
                yield return new WaitForSeconds(duration);
                yield break;
            }

            var effectObject = new GameObject(prefix + "Effect", typeof(RectTransform), typeof(Image));
            effectObject.transform.SetParent(parent, false);
            effectObject.transform.SetAsLastSibling();
            var rect = effectObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(PlaneBattleFeedbackLayerSize, PlaneBattleFeedbackLayerSize);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one * PlaneBattleFeedbackScale;
            var layout = effectObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            var image = effectObject.GetComponent<Image>();
            image.sprite = frames[0];
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = false;

            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (image == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var normalized = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                var frameIndex = Mathf.Min(frames.Count - 1, Mathf.FloorToInt(normalized * frames.Count));
                image.sprite = frames[frameIndex];

                var alpha = normalized < 0.86f ? 1f : 1f - Mathf.Clamp01((normalized - 0.86f) / 0.14f);
                image.color = new Color(1f, 1f, 1f, alpha);
                yield return null;
            }

            if (effectObject != null)
            {
                Destroy(effectObject);
            }
        }

        private void AddHitExplosionCircle(RectTransform parent, string name, float size, Color color)
        {
            var ring = CreatePanel(parent, name, color);
            ring.anchorMin = new Vector2(0.5f, 0.5f);
            ring.anchorMax = new Vector2(0.5f, 0.5f);
            ring.pivot = new Vector2(0.5f, 0.5f);
            ring.sizeDelta = new Vector2(size, size);
            ring.anchoredPosition = Vector2.zero;
            ring.localScale = Vector3.one * 0.12f;
            var image = ring.GetComponent<Image>();
            image.sprite = GetHitExplosionCircleSprite();
            image.raycastTarget = false;
            var layout = ring.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
        }

        private void UpdateHitExplosionCircles(RectTransform effect, float t)
        {
            UpdateHitExplosionCircle(effect.Find("HitExplosionRingA") as RectTransform, t, 2.4f, 0.00f);
            UpdateHitExplosionCircle(effect.Find("HitExplosionRingB") as RectTransform, t, 1.9f, 0.05f);
        }

        private static void UpdateHitExplosionCircle(RectTransform ring, float t, float maxScale, float delay)
        {
            if (ring == null)
            {
                return;
            }

            var localT = Mathf.Clamp01((t - delay) / 0.42f);
            var eased = EaseOutCubic(localT);
            ring.localScale = Vector3.one * Mathf.LerpUnclamped(0.12f, maxScale, eased);
            var image = ring.GetComponent<Image>();
            if (image != null)
            {
                var color = image.color;
                image.color = new Color(color.r, color.g, color.b, 1f - EaseIn(localT));
            }
        }

        private List<EffectParticle> CreateHitEffectParticles(RectTransform parent)
        {
            var result = new List<EffectParticle>();
            var center = Vector2.zero;
            var colors = new[]
            {
                new Color(1f, 0.20f, 0.12f, 1f),
                new Color(0.88f, 0.04f, 0.06f, 1f),
                new Color(0.62f, 0.00f, 0.03f, 1f),
            };
            var ends = new[]
            {
                new Vector2(-76f, 26f), new Vector2(-54f, 58f), new Vector2(-24f, 74f),
                new Vector2(28f, 72f), new Vector2(64f, 48f), new Vector2(82f, 12f),
                new Vector2(70f, -38f), new Vector2(26f, -66f), new Vector2(-22f, -62f),
                new Vector2(-68f, -28f), new Vector2(-90f, 0f), new Vector2(90f, 34f),
                new Vector2(-34f, 8f), new Vector2(36f, -10f), new Vector2(8f, 86f),
                new Vector2(-8f, -82f),
            };

            for (var i = 0; i < ends.Length; i++)
            {
                var size = i % 3 == 0 ? 16f : i % 3 == 1 ? 12f : 10f;
                result.Add(CreateEffectParticle(parent, "HitPixel" + i, center, ends[i], size, colors[i % colors.Length], i * 0.01f, 1.1f, 0.2f));
            }

            result.Add(CreateEffectParticle(parent, "HitCenterA", new Vector2(-8f, 0f), new Vector2(0f, 0f), 20f, new Color(1f, 0.10f, 0.10f, 1f), 0f, 0.8f, 1.35f));
            result.Add(CreateEffectParticle(parent, "HitCenterB", new Vector2(8f, 0f), new Vector2(0f, 0f), 14f, new Color(0.74f, 0.00f, 0.04f, 1f), 0.02f, 0.8f, 1.2f));
            return result;
        }

        private List<EffectParticle> CreateHealEffectParticles(RectTransform parent)
        {
            var result = new List<EffectParticle>();
            var colors = new[]
            {
                new Color(0.32f, 1f, 0.45f, 1f),
                new Color(0.66f, 1f, 0.58f, 1f),
                new Color(0.86f, 1f, 0.52f, 1f),
            };
            var starts = new[]
            {
                new Vector2(-68f, -26f), new Vector2(-44f, -44f), new Vector2(-16f, -52f),
                new Vector2(18f, -50f), new Vector2(50f, -34f), new Vector2(72f, -12f),
                new Vector2(-54f, 12f), new Vector2(56f, 16f), new Vector2(-28f, 34f), new Vector2(30f, 38f),
                new Vector2(-8f, -70f), new Vector2(8f, -72f), new Vector2(-74f, -2f), new Vector2(78f, 4f),
            };

            for (var i = 0; i < starts.Length; i++)
            {
                var end = starts[i] * 0.18f + new Vector2(0f, 76f + i % 4 * 12f);
                var size = i % 4 == 0 ? 24f : i % 4 == 1 ? 18f : i % 4 == 2 ? 14f : 11f;
                var particle = CreateEffectParticle(parent, "HealCross" + i, starts[i], end, size, colors[i % colors.Length], i * 0.018f, 0.65f, 1.25f);
                particle.Image.sprite = GetHealCrossSprite();
                result.Add(particle);
            }

            var core = CreateEffectParticle(parent, "HealCrossCore", Vector2.zero, new Vector2(0f, 88f), 28f, new Color(0.58f, 1f, 0.62f, 1f), 0f, 0.8f, 1.35f);
            core.Image.sprite = GetHealCrossSprite();
            result.Add(core);
            return result;
        }

        private List<EffectParticle> CreateBuffEffectParticles(RectTransform parent)
        {
            var result = new List<EffectParticle>();
            var colors = new[]
            {
                new Color(0.24f, 0.56f, 1f, 1f),
                new Color(0.48f, 0.82f, 1f, 1f),
                new Color(0.78f, 0.94f, 1f, 1f),
            };
            var starts = new[]
            {
                new Vector2(-58f, 22f), new Vector2(-32f, -28f), new Vector2(0f, -46f),
                new Vector2(34f, -24f), new Vector2(58f, 18f), new Vector2(32f, 46f),
                new Vector2(-30f, 48f), new Vector2(-76f, -2f), new Vector2(76f, 0f),
                new Vector2(-12f, 12f), new Vector2(16f, 16f), new Vector2(0f, 0f),
            };

            for (var i = 0; i < starts.Length; i++)
            {
                var end = starts[i] * 0.42f + new Vector2(0f, 44f + i % 3 * 10f);
                var size = i % 3 == 0 ? 18f : i % 3 == 1 ? 13f : 10f;
                var particle = CreateEffectParticle(parent, "BuffDiamond" + i, starts[i], end, size, colors[i % colors.Length], i * 0.02f, 0.55f, 1.25f);
                particle.Image.sprite = GetBuffDiamondSprite();
                result.Add(particle);
            }

            return result;
        }

        private List<EffectParticle> CreateReviveEffectParticles(RectTransform parent)
        {
            var result = new List<EffectParticle>();
            var colors = new[]
            {
                new Color(1f, 0.08f, 0.10f, 1f),
                new Color(1f, 0.22f, 0.28f, 1f),
                new Color(0.78f, 0.00f, 0.08f, 1f),
            };
            var starts = new[]
            {
                new Vector2(-64f, -34f), new Vector2(-40f, -58f), new Vector2(-12f, -70f),
                new Vector2(18f, -66f), new Vector2(48f, -48f), new Vector2(70f, -20f),
                new Vector2(-70f, 0f), new Vector2(68f, 8f), new Vector2(-44f, 28f),
                new Vector2(42f, 34f), new Vector2(-18f, 12f), new Vector2(18f, 8f),
                new Vector2(0f, -28f), new Vector2(-8f, 42f), new Vector2(10f, 48f),
            };

            for (var i = 0; i < starts.Length; i++)
            {
                var end = starts[i] * 0.22f + new Vector2(0f, 78f + i % 4 * 11f);
                var size = i % 4 == 0 ? 24f : i % 4 == 1 ? 18f : i % 4 == 2 ? 13f : 10f;
                var particle = CreateEffectParticle(parent, "ReviveHeart" + i, starts[i], end, size, colors[i % colors.Length], i * 0.016f, 0.55f, 1.28f);
                particle.Image.sprite = GetReviveHeartSprite();
                result.Add(particle);
            }

            return result;
        }

        private List<EffectParticle> CreateDebuffEffectParticles(RectTransform parent)
        {
            var result = new List<EffectParticle>();
            var colors = new[]
            {
                new Color(0.70f, 0.28f, 1f, 1f),
                new Color(0.88f, 0.42f, 1f, 1f),
                new Color(0.54f, 0.18f, 0.92f, 1f),
            };
            var starts = new[]
            {
                new Vector2(-62f, 38f), new Vector2(-32f, 54f), new Vector2(0f, 62f),
                new Vector2(34f, 54f), new Vector2(64f, 36f), new Vector2(-46f, 8f),
                new Vector2(48f, 10f), new Vector2(-18f, 26f), new Vector2(20f, 28f),
                new Vector2(-72f, 0f), new Vector2(74f, 2f), new Vector2(0f, 18f),
            };

            for (var i = 0; i < starts.Length; i++)
            {
                var end = starts[i] * 0.78f + new Vector2(0f, -74f - i % 3 * 10f);
                var size = i % 3 == 0 ? 20f : i % 3 == 1 ? 15f : 11f;
                var particle = CreateEffectParticle(parent, "DebuffMark" + i, starts[i], end, size, colors[i % colors.Length], i * 0.018f, 0.85f, 0.75f);
                particle.Image.sprite = GetDebuffMarkSprite();
                result.Add(particle);
            }

            return result;
        }

        private EffectParticle CreateEffectParticle(
            RectTransform parent,
            string name,
            Vector2 start,
            Vector2 end,
            float size,
            Color color,
            float delay,
            float startScale,
            float endScale)
        {
            var particle = CreatePanel(parent, name, color);
            particle.anchorMin = new Vector2(0.5f, 0.5f);
            particle.anchorMax = new Vector2(0.5f, 0.5f);
            particle.pivot = new Vector2(0.5f, 0.5f);
            particle.sizeDelta = new Vector2(size, size);
            particle.anchoredPosition = start;
            var layout = particle.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            return new EffectParticle
            {
                Rect = particle,
                Image = particle.GetComponent<Image>(),
                Start = start,
                End = end,
                Color = color,
                Delay = delay,
                StartScale = startScale,
                EndScale = endScale,
            };
        }

        private IEnumerator FloatingNumber(RectTransform parent, string value, Color color, int fontSize = 52, int floatingSlot = 0)
        {
            if (parent == null)
            {
                yield break;
            }

            var delay = GetFloatingSlotDelay(floatingSlot);
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var text = AddText(parent, value, fontSize, FontStyle.Bold, color, TextAnchor.MiddleCenter);
            AddTextOutline(text);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = text.rectTransform;
            rect.localScale = ReadableFloatingTextScale(parent);
            var layout = rect.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.ignoreLayout = true;
            }

            rect.anchorMin = new Vector2(0.05f, 0.45f);
            rect.anchorMax = new Vector2(0.95f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var slotOffset = GetFloatingSlotOffset(floatingSlot);
            var duration = 1.2f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (rect == null || text == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                rect.anchoredPosition = slotOffset * 0.72f + new Vector2(0f, elapsed / duration * 38f);
                text.color = new Color(color.r, color.g, color.b, 1f - elapsed / duration);
                yield return null;
            }

            if (text != null)
            {
                Destroy(text.gameObject);
            }
        }

        private static Vector3 ReadableFloatingTextScale(RectTransform parent)
        {
            if (parent == null || parent.lossyScale.x >= 0f)
            {
                return Vector3.one;
            }

            return new Vector3(-1f, 1f, 1f);
        }

        private IEnumerator DamageFloatingNumber(RectTransform parent, string value, Color color, int floatingSlot = 0)
        {
            if (parent == null)
            {
                yield break;
            }

            var delay = GetFloatingSlotDelay(floatingSlot);
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var text = AddText(parent, value, PlaneBattleDamageTextFontSize, FontStyle.Bold, color, TextAnchor.MiddleCenter);
            AddTextOutline(text);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.transform.SetAsLastSibling();
            var rect = text.rectTransform;
            var layout = rect.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.ignoreLayout = true;
            }

            rect.anchorMin = new Vector2(0.05f, 0.42f);
            rect.anchorMax = new Vector2(0.95f, 0.98f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var slotOffset = GetFloatingSlotOffset(floatingSlot);
            var sideOffset = GetFloatingNumberSideOffset(value) + slotOffset.x;
            var start = new Vector2(sideOffset * 0.18f, -10f);
            var pop = new Vector2(sideOffset * 0.78f, 22f + slotOffset.y * 0.72f);
            var drift = new Vector2(sideOffset * 0.46f, 64f + slotOffset.y * 0.72f);
            var duration = 1.05f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (rect == null || text == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                if (t < 0.18f)
                {
                    var k = EaseOutBack(t / 0.18f);
                    rect.anchoredPosition = Vector2.LerpUnclamped(start, pop, k);
                    rect.localScale = Vector3.one * Mathf.LerpUnclamped(0.48f, 1.26f, k);
                    text.color = new Color(color.r, color.g, color.b, 1f);
                }
                else if (t < 0.38f)
                {
                    var k = EaseOut((t - 0.18f) / 0.20f);
                    rect.anchoredPosition = Vector2.Lerp(pop, pop + new Vector2(0f, 7f), k);
                    rect.localScale = Vector3.one * Mathf.Lerp(1.26f, 0.98f, k);
                    text.color = new Color(color.r, color.g, color.b, 1f);
                }
                else
                {
                    var k = Mathf.Clamp01((t - 0.38f) / 0.62f);
                    rect.anchoredPosition = Vector2.Lerp(pop + new Vector2(0f, 7f), drift, EaseOut(k));
                    rect.localScale = Vector3.one * Mathf.Lerp(0.98f, 0.76f, k);
                    var alpha = 1f - EaseIn(k);
                    text.color = new Color(color.r, color.g, color.b, alpha);
                }

                yield return null;
            }

            if (text != null)
            {
                Destroy(text.gameObject);
            }
        }

        private IEnumerator CriticalDamageFloatingNumber(RectTransform parent, string value, int floatingSlot = 0)
        {
            if (parent == null)
            {
                yield break;
            }

            var delay = GetFloatingSlotDelay(floatingSlot);
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            var group = CreateContainer(parent, "CriticalDamageNumber");
            var groupLayout = group.gameObject.AddComponent<LayoutElement>();
            groupLayout.ignoreLayout = true;
            group.anchorMin = new Vector2(0.5f, 0.62f);
            group.anchorMax = new Vector2(0.5f, 0.62f);
            group.pivot = new Vector2(0.5f, 0.5f);
            group.sizeDelta = new Vector2(260f, 82f);

            var iconObject = new GameObject("CriticalIcon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(group, false);
            var iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(42f, 42f);
            iconRect.anchoredPosition = new Vector2(42f, 0f);
            var iconImage = iconObject.GetComponent<Image>();
            iconImage.sprite = icons.TryGetValue("crit", out var critSprite) ? critSprite : icons["stat_atk"];
            iconImage.color = new Color(1f, 0.86f, 0.20f, 1f);

            var text = AddText(group, value, PlaneBattleCriticalTextFontSize, FontStyle.Bold, new Color(1f, 0.94f, 0.08f, 1f), TextAnchor.MiddleCenter);
            AddTextOutline(text);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.transform.SetAsLastSibling();
            var textRect = text.rectTransform;
            var textLayout = textRect.GetComponent<LayoutElement>();
            if (textLayout != null)
            {
                textLayout.ignoreLayout = true;
            }

            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = new Vector2(220f, 78f);
            textRect.anchoredPosition = new Vector2(-30f, 0f);

            group.transform.SetAsLastSibling();
            var slotOffset = GetFloatingSlotOffset(floatingSlot);
            var sideOffset = GetFloatingNumberSideOffset(value) * 0.92f + slotOffset.x;
            var start = new Vector2(sideOffset * 0.16f, -18f);
            var pop = new Vector2(sideOffset * 0.80f, 34f + slotOffset.y * 0.72f);
            var slam = pop + new Vector2(sideOffset * 0.12f, 14f);
            var drift = new Vector2(sideOffset * 0.30f, 82f + slotOffset.y * 0.72f);
            var duration = 1.22f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                if (group == null || text == null || iconRect == null || iconImage == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                if (t < 0.16f)
                {
                    var k = EaseOutBack(t / 0.16f);
                    group.anchoredPosition = Vector2.LerpUnclamped(start, pop, k);
                    group.localScale = Vector3.one * Mathf.LerpUnclamped(0.36f, 1.55f, k);
                    iconRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(-22f, 10f, k));
                    SetCriticalFloatingAlpha(text, iconImage, 1f);
                }
                else if (t < 0.34f)
                {
                    var k = EaseOut((t - 0.16f) / 0.18f);
                    group.anchoredPosition = Vector2.Lerp(pop, slam, k);
                    group.localScale = Vector3.one * Mathf.Lerp(1.55f, 1.08f, k);
                    iconRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(10f, -8f, k));
                    SetCriticalFloatingAlpha(text, iconImage, 1f);
                }
                else
                {
                    var k = Mathf.Clamp01((t - 0.34f) / 0.66f);
                    group.anchoredPosition = Vector2.Lerp(slam, drift, EaseOut(k));
                    group.localScale = Vector3.one * Mathf.Lerp(1.08f, 0.78f, k);
                    iconRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-8f, 18f, k));
                    SetCriticalFloatingAlpha(text, iconImage, 1f - EaseIn(k));
                }

                yield return null;
            }

            if (group != null)
            {
                Destroy(group.gameObject);
            }
        }

        private static void SetCriticalFloatingAlpha(Text text, Image icon, float alpha)
        {
            if (text != null)
            {
                var textColor = text.color;
                text.color = new Color(textColor.r, textColor.g, textColor.b, alpha);
            }

            if (icon != null)
            {
                var iconColor = icon.color;
                icon.color = new Color(iconColor.r, iconColor.g, iconColor.b, alpha);
            }
        }

        private static float GetFloatingNumberSideOffset(string value)
        {
            var hash = string.IsNullOrEmpty(value) ? 0 : value.GetHashCode();
            return hash % 2 == 0 ? -24f : 24f;
        }

        private static Vector2 GetFloatingSlotOffset(int floatingSlot)
        {
            if (floatingSlot <= 0)
            {
                return Vector2.zero;
            }

            var lane = (floatingSlot - 1) % 4;
            var row = (floatingSlot - 1) / 4;
            var x = lane == 0 ? -128f : lane == 1 ? 128f : lane == 2 ? -72f : 72f;
            var y = 46f + row * 54f;
            return new Vector2(x, y);
        }

        private static float GetFloatingSlotDelay(int floatingSlot)
        {
            return Mathf.Min(0.18f, Math.Max(0, floatingSlot) * 0.055f);
        }

        private void StopFloatingNumbers()
        {
            StopActorAnimation();
            StopFloatingFeedback();
        }

        private void StopFloatingFeedback()
        {
            StopShakeFeedback();
            StopBattleHpDelayFeedback();
            ClearPersistentCorpseLootDrops();
            foreach (var coroutine in floatingNumberCoroutines)
            {
                if (coroutine != null)
                {
                    StopCoroutine(coroutine);
                }
            }

            floatingNumberCoroutines.Clear();
            foreach (var coroutine in battleFeedbackCoroutines)
            {
                if (coroutine != null)
                {
                    StopCoroutine(coroutine);
                }
            }

            battleFeedbackCoroutines.Clear();
            battleEndingSlowDeathStarted = false;
            battleEndingSlowDeathCount = 0;
        }

        private void ClearPersistentCorpseLootDrops()
        {
            foreach (var drop in persistentCorpseLootDrops)
            {
                if (drop != null)
                {
                    Destroy(drop.gameObject);
                }
            }

            persistentCorpseLootDrops.Clear();
        }

        private void StopBattleHpDelayFeedback()
        {
            foreach (var pair in battleUnitViews)
            {
                var view = pair.Value;
                if (view == null || view.HpDelayCoroutine == null)
                {
                    continue;
                }

                StopCoroutine(view.HpDelayCoroutine);
                view.HpDelayCoroutine = null;
            }
        }

        private void StopShakeFeedback()
        {
            foreach (var pair in activeShakeCoroutines)
            {
                if (pair.Value != null)
                {
                    StopCoroutine(pair.Value);
                }
            }

            foreach (var pair in shakeStartPositions)
            {
                if (pair.Key != null)
                {
                    pair.Key.anchoredPosition = pair.Value;
                }
            }

            activeShakeCoroutines.Clear();
            shakeStartPositions.Clear();
        }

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

        private void RunMonsterBattle()
        {
            try
            {
                var run = runtime.RunMonsterBattle();
                AddBattleLog("小怪战", run);
            }
            catch (Exception ex)
            {
                AddLog("小怪异常：" + ex.Message);
            }
        }

        private void RunBossBattle()
        {
            try
            {
                var run = runtime.RunBossBattle();
                if (run.BossLocked)
                {
                    AddLog("BOSS 未解锁");
                    return;
                }

                AddBattleLog("BOSS战", run);
            }
            catch (Exception ex)
            {
                AddLog("BOSS异常：" + ex.Message);
            }
        }

        private void SaveGame()
        {
            var save = runtime.SaveGame();
            AddLog(save.Success ? "Save success" : "Save failed: " + save.Reason);
        }

        private void LoadGame()
        {
            StopBattlePlayback();
            var load = runtime.LoadGame();
            AddLog(load.Success ? "Load success" : "Load failed: " + load.Reason);
            if (load.Success)
            {
                EnsureTowerAutomationRunning();
            }
        }

        private void ResetAccount()
        {
            StopBattlePlayback();
            var delete = runtime.DeleteSave();
            runtime.StartNewGame();
            var save = runtime.SaveGame();
            if (!delete.Success)
            {
                AddLog("重置完成，旧存档删除失败：" + delete.Reason);
            }
            else
            {
                AddLog(save.Success ? "Account reset" : "Account reset, save failed: " + save.Reason);
            }

            EnsureTowerAutomationRunning();
        }

        private void RunRegression()
        {
            var suite = new GameRuntimeRegressionSuite(runtime.Store);
            var result = suite.Run();
            AddLog(result.Success ? "测试通过 " + result.Passed.Count : "测试失败 " + result.Failed.Count);
            foreach (var failed in result.Failed)
            {
                AddLog("[FAIL] " + failed);
            }
        }

        private void StopBattlePlayback()
        {
            autoMonsterRunning = false;
            bossBattleActive = false;
            battlePlaying = false;
            battlePreparing = false;
            battleInterrupted = false;
            battleTimeLimitReached = false;
            pendingMonsterTravel = false;
            activeBattle = null;
            displayRound = 0;
            battleTimerRemaining = 0f;
            battleCurrentHpByUnitId.Clear();
            battleActionGaugeByUnitId.Clear();
            StopBattleActionGaugeAnimations();
            StopIdleChatterLoop();
            StopFloatingNumbers();
            if (battleCoroutine != null)
            {
                StopCoroutine(battleCoroutine);
                battleCoroutine = null;
            }
        }

        private void SaveGameSilently()
        {
            var save = runtime.SaveGame();
            if (!save.Success)
            {
                AddLog("自动保存失败：" + save.Reason, false);
            }
        }

        private void AddBattleLog(string title, TowerRunResult run)
        {
            AddBattleLog(title, run, true);
        }

        private void AddBattleLog(string title, TowerRunResult run, bool refresh)
        {
            if (run.Battle == null)
            {
                AddLog(title + "鏃犵粨鏋?", refresh);
                return;
            }

            var text = new StringBuilder();
            text.Append(title).Append(" ").Append(run.Battle.Status).Append(" R").Append(run.Battle.Rounds);
            if (run.Rewards != null)
            {
                text.Append(" 金").Append(run.Rewards.Gold)
                    .Append(" 钻").Append(run.Rewards.Diamond)
                    .Append(" 人").Append(run.Rewards.Characters.Count);
                if (run.Rewards.AccountLevelUp)
                {
                    text.Append(" 军团等级").Append(runtime.State.AccountLevel);
                }
            }

            AddLog(text.ToString(), refresh);
        }

        private void AddLog(string text)
        {
            AddLog(text, true);
        }

        private void AddLog(string text, bool refresh)
        {
            logs.Insert(0, text);
            while (logs.Count > 80)
            {
                logs.RemoveAt(logs.Count - 1);
            }

            if (refresh)
            {
                RefreshAll();
            }
        }

        private CharacterInstance FindDeployedCharacter(string row, int column)
        {
            return runtime.State.Characters.Find(character =>
                character.TeamSlot > 0 &&
                character.Row == row &&
                character.Column == column);
        }

        private CharacterInstance FindCharacterByInstanceId(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                return null;
            }

            return runtime.State.Characters.Find(character => character.InstanceId == instanceId);
        }

        private Tuple<string, int> FindFirstEmptyFormationPosition()
        {
            foreach (var row in FormationRows)
            {
                for (var column = 1; column <= 3; column++)
                {
                    if (FindDeployedCharacter(row, column) == null)
                    {
                        return Tuple.Create(row, column);
                    }
                }
            }

            return null;
        }

        private int FindAvailableTeamSlot(string row, int column)
        {
            var preferred = TeamSlotForPosition(row, column);
            if (preferred > 0 && !runtime.State.Characters.Exists(character => character.TeamSlot == preferred))
            {
                return preferred;
            }

            for (var slot = 1; slot <= 5; slot++)
            {
                if (!runtime.State.Characters.Exists(character => character.TeamSlot == slot))
                {
                    return slot;
                }
            }

            return preferred > 0 ? preferred : 1;
        }

        private static int TeamSlotForPosition(string row, int column)
        {
            if (column < 1 || column > 3)
            {
                return 0;
            }

            return row == "Back" ? 3 + column : column;
        }

        private List<CharacterInstance> GetFusionMaterials()
        {
            var result = new List<CharacterInstance>();
            foreach (var character in runtime.State.Characters)
            {
                if (character.TeamSlot <= 0)
                {
                    result.Add(character);
                }
            }

            return result;
        }

        private List<CharacterInstance> GetSelectedFusionMaterials()
        {
            var result = new List<CharacterInstance>();
            var first = FindFusionMaterial(firstFusionMaterialId);
            var second = FindFusionMaterial(secondFusionMaterialId);
            if (first != null && second != null && second.InstanceId != first.InstanceId)
            {
                result.Add(first);
                result.Add(second);
            }

            return result;
        }

        private CharacterInstance FindFusionMaterial(string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
            {
                return null;
            }

            foreach (var character in GetFusionMaterials())
            {
                if (character.InstanceId == instanceId)
                {
                    return character;
                }
            }

            return null;
        }

        private void PruneFusionSelection()
        {
            if (FindFusionMaterial(firstFusionMaterialId) == null)
            {
                firstFusionMaterialId = string.Empty;
            }

            if (FindFusionMaterial(secondFusionMaterialId) == null || secondFusionMaterialId == firstFusionMaterialId)
            {
                secondFusionMaterialId = string.Empty;
            }
        }

        private void BuildFusionMaterialPicker(RectTransform parent)
        {
            AddSectionHeader(parent, "待命材料", "team");
            var materials = GetFusionMaterials();
            if (materials.Count == 0)
            {
                BuildEmptyCard(parent, "暂无待命小人", "上阵小人不能参与合成", "team", 180f);
                return;
            }

            var content = CreateScrollGrid(parent, "FusionMaterialList", 540f, 2);
            foreach (var character in materials)
            {
                BuildFusionMaterialCard(content, character);
            }
        }

        private void BuildFusionMaterialCard(RectTransform parent, CharacterInstance character)
        {
            var selectedAsFirst = character.InstanceId == firstFusionMaterialId;
            var selectedAsSecond = character.InstanceId == secondFusionMaterialId;
            var card = CreatePanel(parent, "FusionMaterialCard", selectedAsFirst || selectedAsSecond ? AccentColor : CardColor);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var header = CreateContainer(card, "FusionMaterialHeader");
            SetLayout(header, -1f, 70f, 1f, 0f);
            var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 8f;
            headerLayout.childControlHeight = true;
            headerLayout.childControlWidth = true;
            headerLayout.childForceExpandWidth = false;
            AddIconImage(header, ProfessionIconKey(ResolveCharacterProfession(character)), 52f);
            var name = AddCompactText(header, ShortCharacterName(character), 22, FontStyle.Bold, selectedAsFirst || selectedAsSecond ? BackgroundColor : TextColor, TextAnchor.MiddleLeft);
            SetLayout(name.rectTransform, -1f, 56f, 1f, 0f);
            AddCompactText(header, selectedAsFirst ? "A" : selectedAsSecond ? "B" : "待命", 20, FontStyle.Bold, selectedAsFirst || selectedAsSecond ? BackgroundColor : MutedTextColor, TextAnchor.MiddleCenter);

            var info = ElementDisplayName(ResolveCharacterElement(character)) + " / " + ProfessionDisplayName(ResolveCharacterProfession(character)) + " / Lv." + character.Level;
            AddCompactText(card, info, 18, FontStyle.Normal, selectedAsFirst || selectedAsSecond ? BackgroundColor : MutedTextColor, TextAnchor.MiddleLeft);

            var actions = CreateContainer(card, "FusionMaterialActions");
            SetLayout(actions, -1f, 56f, 1f, 0f);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 8f;
            actionLayout.childControlHeight = true;
            actionLayout.childControlWidth = true;
            actionLayout.childForceExpandWidth = false;
            CreateCompactIconButton(actions, "放入A", "fusion", 100f, selectedAsFirst ? EmptyCardColor : AccentColor, delegate { SelectFusionMaterial(character.InstanceId, true); });
            CreateCompactIconButton(actions, "放入B", "fusion", 100f, selectedAsSecond ? EmptyCardColor : AccentColor, delegate { SelectFusionMaterial(character.InstanceId, false); });
            CreateCompactIconButton(actions, "详情", "team", 100f, CardColor, delegate { ShowCharacterDetail(character); });
        }

        private void SelectFusionMaterial(string instanceId, bool asFirst)
        {
            if (asFirst)
            {
                firstFusionMaterialId = instanceId;
                if (secondFusionMaterialId == instanceId)
                {
                    secondFusionMaterialId = string.Empty;
                }
            }
            else
            {
                secondFusionMaterialId = instanceId;
                if (firstFusionMaterialId == instanceId)
                {
                    firstFusionMaterialId = string.Empty;
                }
            }

            RefreshAll();
        }

        private string BuildFusionModeTitle(List<CharacterInstance> materials)
        {
            if (materials == null || materials.Count < 2)
            {
                return "请选择材料";
            }

            return IsSameHeroForUi(materials[0], materials[1]) ? "洗炼" : "融合";
        }

        private string BuildFusionModeHint(List<CharacterInstance> materials)
        {
            if (materials == null || materials.Count < 2)
            {
                return "需要手动放入 2 名待命小人";
            }

            return IsSameHeroForUi(materials[0], materials[1])
                ? "两个相同英雄合成时会重置该英雄"
                : "两个不同英雄合成时会产生无法预料的效果";
        }

        private void FuseSelectedCharacters()
        {
            PruneFusionSelection();
            var materials = GetSelectedFusionMaterials();
            if (materials.Count < 2)
            {
                logs.Add("请先放入 2 名合成材料");
                RefreshAll();
                return;
            }

            var result = runtime.FuseCharacters(materials[0].InstanceId, materials[1].InstanceId);
            if (result.Success)
            {
                logs.Add((result.Mode == "Refine" ? "洗炼完成：" : "融合完成：") + ShortCharacterName(result.NewCharacter));
                firstFusionMaterialId = string.Empty;
                secondFusionMaterialId = string.Empty;
                SaveGameSilently();
            }
            else
            {
                logs.Add("合成失败：" + result.Reason);
            }

            RefreshAll();
        }

        private bool IsSameHeroForUi(CharacterInstance first, CharacterInstance second)
        {
            return first != null && second != null && first.ModelId == second.ModelId;
        }

        private string ResolveHeroNameForUi(CharacterInstance character)
        {
            if (character == null || !runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model))
            {
                return "";
            }

            return runtime.Language.Get(model.NameTextId);
        }

        private string FirstCharacterName()
        {
            return runtime.State.Characters.Count == 0 ? "空" : ShortCharacterName(runtime.State.Characters[0]);
        }
        private string ShortCharacterName(CharacterInstance character)
        {
            if (character == null)
            {
                return "空";
            }

            if (runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model))
            {
                return GetModelCardDisplayName(model);
            }

            return ShortId(character.ModelId);
        }

        private string FullCharacterName(CharacterInstance character)
        {
            if (character == null)
            {
                return "空";
            }

            if (runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model))
            {
                return GetModelFullDisplayName(model);
            }

            return ShortId(character.ModelId);
        }

        private string GetModelCardDisplayName(CharacterModelRecord model)
        {
            if (model == null)
            {
                return "";
            }

            var prefix = runtime.Language.Get(model.PrefixTextId);
            if (!string.IsNullOrWhiteSpace(prefix))
            {
                return prefix;
            }

            return runtime.Language.Get(model.NameTextId);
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

        private static string StripElementPrefix(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "";
            }

            var value = name.Trim();
            var prefixes = new[] { "水", "火", "风", "光", "暗" };
            foreach (var prefix in prefixes)
            {
                if (value.StartsWith(prefix, StringComparison.Ordinal) && value.Length > prefix.Length)
                {
                    return value.Substring(prefix.Length);
                }
            }

            return value;
        }

        private string GetModelFullDisplayName(CharacterModelRecord model)
        {
            if (model == null)
            {
                return "";
            }

            var prefix = runtime.Language.Get(model.PrefixTextId);
            var name = runtime.Language.Get(model.NameTextId);
            if (string.IsNullOrWhiteSpace(prefix))
            {
                return name;
            }

            if (string.IsNullOrWhiteSpace(name) || prefix == name)
            {
                return prefix;
            }

            return prefix + "·" + name;
        }

        private string ShortBattleUnitName(string unitId, BattleSide side)
        {
            var character = FindBattleUnit(unitId, side);
            if (character != null)
            {
                return ShortCharacterName(character);
            }

            return ShortId(unitId);
        }

        private int FindBattleUnitLevel(string unitId, BattleSide side)
        {
            var character = FindBattleUnit(unitId, side);
            return character == null ? 1 : character.Level;
        }

        private string FindBattleUnitQuality(string unitId, BattleSide side)
        {
            var character = FindBattleUnit(unitId, side);
            if (character == null)
            {
                return "-";
            }

            return ResolveDisplayQuality(side, character.EnemyType, character.Quality.ToString());
        }

        private static string ResolveDisplayQuality(BattleSide side, string enemyType, string quality)
        {
            if (side != BattleSide.Enemy)
            {
                return quality;
            }

            if (enemyType == "首领")
            {
                return "SSR";
            }

            if (enemyType == "精英")
            {
                return "SR";
            }

            if (enemyType == "小怪")
            {
                return "R";
            }

            throw new InvalidOperationException("Missing enemy display quality: " + enemyType);
        }

        private string FindBattleUnitEnemyType(string unitId, BattleSide side)
        {
            var character = FindBattleUnit(unitId, side);
            return character == null ? "" : character.EnemyType;
        }

        private string ResolveBattleUnitPortraitId(string unitId, BattleSide side)
        {
            var character = FindBattleUnit(unitId, side);
            return ResolveCharacterPortraitId(character);
        }

        private string ResolveCharacterPortraitId(CharacterInstance character)
        {
            if (character == null)
            {
                return "";
            }

            return runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model) ? model.SpriteId : "";
        }

        private CharacterInstance FindBattleUnit(string unitId, BattleSide side)
        {
            var characterInstanceId = StripBattleUnitIdPrefix(unitId);
            if (!string.IsNullOrWhiteSpace(characterInstanceId) && side == BattleSide.Player)
            {
                foreach (var character in runtime.State.Characters)
                {
                    if (character.InstanceId == characterInstanceId)
                    {
                        return character;
                    }
                }
            }

            if (activeBattle == null || activeBattle.Setup == null)
            {
                return null;
            }

            var list = side == BattleSide.Player ? activeBattle.Setup.Players : activeBattle.Setup.Enemies;
            foreach (var character in list)
            {
                if (character.InstanceId == characterInstanceId)
                {
                    return character;
                }
            }

            return null;
        }

        private static string StripBattleUnitIdPrefix(string unitId)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                return string.Empty;
            }

            var separator = unitId.IndexOf(':');
            return separator >= 0 && separator < unitId.Length - 1 ? unitId.Substring(separator + 1) : unitId;
        }

        private bool HasStayOnFieldAfterDeathSkill(string unitId, BattleSide side)
        {
            var character = FindBattleUnit(unitId, side);
            return HasSkillType(character, "PassiveGhost");
        }

        private bool HasSkillType(CharacterInstance character, string skillType)
        {
            if (character == null || character.SkillIds == null)
            {
                return false;
            }

            foreach (var skillId in character.SkillIds)
            {
                if (string.IsNullOrWhiteSpace(skillId))
                {
                    continue;
                }

                if (runtime.Store.SkillById.TryGetValue(skillId, out var skill)
                    && skill.Enabled
                    && character.GetSkillLevel(skillId) > 0
                    && skill.SkillType == skillType)
                {
                    return true;
                }
            }

            return false;
        }

        private CharacterStats CalculateDisplayedFinalStats(CharacterInstance character)
        {
            if (character != null
                && !string.IsNullOrWhiteSpace(character.InstanceId)
                && character.InstanceId.StartsWith("codex:", StringComparison.Ordinal)
                && runtime != null
                && runtime.Store != null
                && runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var codexModel)
                && TryGetCodexDisplayStats(codexModel, out var codexStats))
            {
                return codexStats;
            }

            var calculator = new CharacterAttributeCalculator(runtime.Store);
            return calculator.CalculateFinalStats(character, CharacterStats.Zero, runtime.State);
        }

        private float CalculateDisplayedRatingScore(CharacterInstance character)
        {
            if (character == null)
            {
                return 0f;
            }

            var finalStats = CalculateDisplayedFinalStats(character);
            return CharacterAttributeCalculator.CalculateRatingScore(finalStats, character.Level, character);
        }

        private static CharacterStats CalculateDisplayedLevelOnlyStats(CharacterInstance character)
        {
            return character == null
                ? CharacterStats.Zero
                : CharacterAttributeCalculator.CalculateStatsAtLevel(character);
        }

        private static int ResolvePercentStat(int value, int defaultValue)
        {
            return value > 0 ? value : defaultValue;
        }

        private CharacterAptitudes ResolveMaxAptitudes(CharacterInstance character)
        {
            if (character.MaxAptitudes.Hp > 0f
                && character.MaxAptitudes.Atk > 0f
                && character.MaxAptitudes.Spd > 0f)
            {
                return character.MaxAptitudes;
            }

            if (runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model)
                && runtime.Store.CharacterAptitudeRangeById.TryGetValue(model.AptitudeRangeId, out var range))
            {
                return new CharacterAptitudes(
                    range.HpAptMax,
                    range.AtkAptMax,
                    range.SpdAptMax,
                    range.CritRateAptMax,
                    range.CritDamageAptMax,
                    range.AccuracyAptMax,
                    range.ResistanceAptMax);
            }

            return character.Aptitudes;
        }

        private CharacterAptitudes ResolveMinAptitudes(CharacterInstance character)
        {
            if (runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model)
                && runtime.Store.CharacterAptitudeRangeById.TryGetValue(model.AptitudeRangeId, out var range))
            {
                var maxAptitudes = ResolveMaxAptitudes(character);
                return new CharacterAptitudes(
                    ResolveMinAptitude(range.HpAptMin, maxAptitudes.Hp),
                    ResolveMinAptitude(range.AtkAptMin, maxAptitudes.Atk),
                    ResolveMinAptitude(range.SpdAptMin, maxAptitudes.Spd),
                    ResolveMinAptitude(range.CritRateAptMin, maxAptitudes.CritRate),
                    ResolveMinAptitude(range.CritDamageAptMin, maxAptitudes.CritDamage),
                    ResolveMinAptitude(range.AccuracyAptMin, maxAptitudes.Accuracy),
                    ResolveMinAptitude(range.ResistanceAptMin, maxAptitudes.Resistance));
            }

            throw new InvalidOperationException("Missing character aptitude range: " + character.ModelId);
        }

        private static float ResolveMinAptitude(float configuredMin, float maxAptitude)
        {
            if (configuredMin > 0f)
            {
                return configuredMin;
            }

            return maxAptitude > 0f ? maxAptitude * 0.6f : 0f;
        }

        private string ResolveBattleUnitElement(string unitId, BattleSide side)
        {
            var character = FindBattleUnit(unitId, side);
            if (character == null)
            {
                throw new InvalidOperationException("Missing battle unit: " + unitId);
            }

            return ResolveCharacterElement(character);
        }

        private string ResolveBattleUnitProfession(string unitId, BattleSide side)
        {
            var character = FindBattleUnit(unitId, side);
            if (character == null)
            {
                throw new InvalidOperationException("Missing battle unit: " + unitId);
            }

            return ResolveCharacterProfession(character);
        }

        private string ResolveCharacterElement(CharacterInstance character)
        {
            if (!string.IsNullOrWhiteSpace(character.Element))
            {
                return NormalizeElement(character.Element);
            }

            if (!runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model))
            {
                throw new InvalidOperationException("Missing character model: " + character.ModelId);
            }

            return NormalizeElement(model.Element);
        }

        private string ResolveCharacterProfession(CharacterInstance character)
        {
            if (!string.IsNullOrWhiteSpace(character.Profession))
            {
                return ValidateProfession(character.Profession);
            }

            if (!runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model))
            {
                throw new InvalidOperationException("Missing character model: " + character.ModelId);
            }

            return ValidateProfession(model.Profession);
        }

        private static string ValidateProfession(string profession)
        {
            foreach (var known in RuntimeGameRules.Professions)
            {
                if (profession == known)
                {
                    return profession;
                }
            }

            throw new InvalidOperationException("Invalid profession: " + profession);
        }

        private static string ElementIconKey(string element)
        {
            element = NormalizeElement(element);
            if (element == "Fire")
            {
                return "element_fire";
            }

            if (element == "Wind")
            {
                return "element_wind";
            }

            if (element == "Light")
            {
                return "element_light";
            }

            if (element == "Dark")
            {
                return "element_dark";
            }

            return "element_water";
        }

        private static string QualityIconKey(string quality)
        {
            if (quality == "SP")
            {
                return "quality_sp";
            }

            if (quality == "LE")
            {
                return "quality_le";
            }

            if (quality == "R")
            {
                return "quality_r";
            }

            if (quality == "SR")
            {
                return "quality_sr";
            }

            if (quality == "SSR")
            {
                return "quality_ssr";
            }

            if (quality == "UR")
            {
                return "quality_ur";
            }

            return "quality_n";
        }

        private static string ProfessionIconKey(string profession)
        {
            if (profession == "Defense")
            {
                return "profession_defense";
            }

            if (profession == "Support")
            {
                return "profession_support";
            }

            return "profession_attack";
        }

        private static string RoleIconKey(string element, string profession)
        {
            return "role_" + RoleElementKey(element) + "_" + RoleProfessionKey(profession);
        }

        private static string RoleElementKey(string element)
        {
            element = NormalizeElement(element);
            if (element == "Fire")
            {
                return "fire";
            }

            if (element == "Wind")
            {
                return "wind";
            }

            if (element == "Light")
            {
                return "light";
            }

            if (element == "Dark")
            {
                return "dark";
            }

            return "water";
        }

        private static string RoleProfessionKey(string profession)
        {
            if (profession == "Defense")
            {
                return "defense";
            }

            if (profession == "Support")
            {
                return "support";
            }

            return "attack";
        }

        private static string ElementDisplayName(string element)
        {
            element = NormalizeElement(element);
            if (element == "Water")
            {
                return "水";
            }

            if (element == "Fire")
            {
                return "火";
            }

            if (element == "Wind")
            {
                return "风";
            }

            if (element == "Light")
            {
                return "光";
            }

            if (element == "Dark")
            {
                return "暗";
            }

            return "水";
        }

        private static string ProfessionDisplayName(string profession)
        {
            if (profession == "Defense")
            {
                return "防御";
            }

            if (profession == "Attack")
            {
                return "攻击";
            }

            if (profession == "Support")
            {
                return "辅助";
            }

            return "攻击";
        }

        private static string RowDisplayName(string row)
        {
            return row == "Back" ? "后排" : "前排";
        }

        private static string CharacterPositionText(CharacterInstance character)
        {
            if (character == null || character.TeamSlot <= 0 || character.Column <= 0)
            {
                return "待命";
            }

            return RowDisplayName(character.Row) + character.Column;
        }

        private static string ProfessionTagText(string profession)
        {
            if (profession == "Defense")
            {
                return "坦";
            }

            if (profession == "Support")
            {
                return "辅";
            }

            return "攻";
        }

        private bool IsCurrentPlayerCharacter(CharacterInstance character)
        {
            if (character == null || runtime == null || runtime.State == null)
            {
                return false;
            }

            foreach (var owned in runtime.State.Characters)
            {
                if (owned.InstanceId == character.InstanceId)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsMonsterCharacter(CharacterInstance character)
        {
            if (character == null)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(character.EnemyType))
            {
                return true;
            }

            return runtime != null
                && runtime.Store != null
                && runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model)
                && model.IsMonster;
        }

        private string MonsterTypeText(CharacterInstance character)
        {
            if (character != null && !string.IsNullOrWhiteSpace(character.EnemyType))
            {
                return character.EnemyType;
            }

            return IsMonsterCharacter(character) ? "怪物" : "小人";
        }

        private List<string> GetSkillIds(CharacterInstance character)
        {
            var result = new List<string>();
            if (character == null || character.SkillIds == null)
            {
                return result;
            }

            foreach (var skillId in character.SkillIds)
            {
                if (!string.IsNullOrWhiteSpace(skillId))
                {
                    result.Add(skillId);
                }
            }

            return result;
        }

        private List<string> GetTemplateSkillIds(CharacterModelRecord model)
        {
            var result = new List<string>();
            if (model == null)
            {
                return result;
            }

            AddTemplateSkillIds(result, model.TemplateSkillIds);
            return result;
        }

        private HashSet<string> GetGuaranteedTemplateSkillIds(CharacterModelRecord model)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            if (model == null)
            {
                return result;
            }

            foreach (var skillId in runtime.Store.SplitIds(model.GuaranteedSkillIds))
            {
                result.Add(skillId);
            }

            return result;
        }

        private HashSet<string> GetInnateSkillIds(CharacterInstance character)
        {
            if (character == null
                || runtime == null
                || runtime.Store == null
                || !runtime.Store.CharacterModelById.TryGetValue(character.ModelId, out var model))
            {
                return new HashSet<string>(StringComparer.Ordinal);
            }

            return GetGuaranteedTemplateSkillIds(model);
        }

        private void AddTemplateSkillIds(List<string> result, string skillList)
        {
            foreach (var skillId in runtime.Store.SplitIds(skillList))
            {
                if (!result.Contains(skillId))
                {
                    result.Add(skillId);
                }
            }
        }

        private void RestoreActiveActorAnimation()
        {
            if (activeAnimatedRoot != null)
            {
                if (activeAnimatedOriginalParent != null)
                {
                    activeAnimatedRoot.SetParent(activeAnimatedOriginalParent, false);
                    activeAnimatedRoot.SetSiblingIndex(Mathf.Clamp(activeAnimatedOriginalSiblingIndex, 0, activeAnimatedOriginalParent.childCount - 1));
                    activeAnimatedRoot.anchorMin = activeAnimatedOriginalAnchorMin;
                    activeAnimatedRoot.anchorMax = activeAnimatedOriginalAnchorMax;
                    activeAnimatedRoot.sizeDelta = activeAnimatedOriginalSizeDelta;
                    activeAnimatedRoot.offsetMin = activeAnimatedOriginalOffsetMin;
                    activeAnimatedRoot.offsetMax = activeAnimatedOriginalOffsetMax;
                    activeAnimatedRoot.pivot = activeAnimatedOriginalPivot;
                    activeAnimatedRoot.anchoredPosition = activeAnimatedOriginalAnchoredPosition;
                    activeAnimatedRoot.localScale = activeAnimatedOriginalScale;
                    activeAnimatedRoot.localEulerAngles = activeAnimatedOriginalRotation;
                }
                else
                {
                    activeAnimatedRoot.anchoredPosition = activeAnimatedStartPosition;
                    activeAnimatedRoot.localScale = activeAnimatedStartScale;
                    activeAnimatedRoot.localEulerAngles = activeAnimatedStartRotation;
                }
            }

            activeAnimatedRoot = null;
            activeAnimatedOriginalParent = null;
        }

        private string GetSkillName(string skillId)
        {
            if (runtime.Store.SkillById.TryGetValue(skillId, out var skill))
            {
                var name = runtime.Language.Get(skill.NameTextId);
                return string.IsNullOrWhiteSpace(name) ? ShortId(skillId) : name;
            }

            return ShortId(skillId);
        }

        private string BuildSkillNameLevelLabel(string skillId, int level)
        {
            return GetSkillName(skillId) + ToRomanSkillLevel(level);
        }

        private static string ToRomanSkillLevel(int level)
        {
            switch (Mathf.Clamp(level, 1, 4))
            {
                case 4:
                    return "IV";
                case 3:
                    return "III";
                case 2:
                    return "II";
                default:
                    return "I";
            }
        }

        private static int ResolveSkillNameLevelFontSize(string label)
        {
            var length = string.IsNullOrWhiteSpace(label) ? 0 : label.Length;
            if (length >= 8)
            {
                return 14;
            }

            if (length >= 6)
            {
                return 16;
            }

            return 18;
        }

        private string ResolveSkillIconKey(string skillId)
        {
            return ResolveSkillIconKey(skillId, false);
        }

        private string ResolveInscriptionIconKey(string inscriptionBookId)
        {
            if (runtime != null
                && runtime.Store != null
                && runtime.Store.InscriptionBookById.TryGetValue(inscriptionBookId, out var book)
                && !string.IsNullOrWhiteSpace(book.IconId)
                && icons.ContainsKey(book.IconId))
            {
                return book.IconId;
            }

            return "skill";
        }

        private string ResolveSkillIconKey(string skillId, bool innate)
        {
            if (runtime != null
                && runtime.Store != null
                && runtime.Store.SkillById.TryGetValue(skillId, out var skill))
            {
                var runtimeIconKey = ResolveRuntimeSkillIconKey(skill, innate);
                if (!icons.ContainsKey(runtimeIconKey))
                {
                    icons[runtimeIconKey] = CreateSkillIconSprite(skill, innate);
                }

                if (icons.ContainsKey(runtimeIconKey))
                {
                    return runtimeIconKey;
                }

                if (!string.IsNullOrWhiteSpace(skill.IconId) && icons.ContainsKey(skill.IconId))
                {
                    return skill.IconId;
                }
            }

            return "skill";
        }
        private Color ResolveSkillTierColor(string skillId)
        {
            return ResolveSkillTierColor(skillId, false);
        }

        private Color ResolveSkillTierColor(string skillId, bool innate)
        {
            if (runtime != null && runtime.Store != null && runtime.Store.SkillById.TryGetValue(skillId, out var skill))
            {
                if (IsExclusiveSkill(skill))
                {
                    return new Color(0.42f, 0.14f, 0.62f, 0.96f);
                }

                if (skill.SkillTier == "Advanced")
                {
                    return new Color(0.62f, 0.12f, 0.12f, 0.96f);
                }

                if (skill.SkillTier == "Basic")
                {
                    return new Color(0.10f, 0.28f, 0.64f, 0.96f);
                }
            }

            return EmptyCardColor;
        }

        private string GetSkillDescription(string skillId)
        {
            return GetSkillDescription(skillId, false, 1);
        }

        private string GetSkillDescription(string skillId, bool innate)
        {
            return GetSkillDescription(skillId, innate, 1);
        }

        private string GetSkillDescription(string skillId, bool innate, int skillLevel)
        {
            return GetSkillDescription(skillId, innate, skillLevel, false);
        }

        private string GetSkillDescription(string skillId, bool innate, int skillLevel, bool includeUpgradeEffects)
        {
            if (runtime.Store.SkillById.TryGetValue(skillId, out var skill))
            {
                var name = GetSkillName(skillId);
                var builder = new StringBuilder();
                var isActive = skill.SkillCategory == "Active";
                var isLocked = skillLevel <= 0;
                var previewLevel = isLocked ? 1 : Mathf.Clamp(skillLevel, 1, GetSkillDisplayMaxLevel(skill, SkillSlotIndexFromId(skillId)));
                var desc = ColorizeSkillEffectNames(CleanStructuredSkillDescription(runtime.Language.Get(skill.DescTextId), skill, previewLevel), skill);
                builder.Append(isActive ? "<color=#F0B13A>[主动]</color> " : "<color=#AFA38B>[被动]</color> ");
                builder.Append(name);
                if (isLocked)
                {
                    builder.Append(" <color=#AFA38B>未解锁</color>");
                }
                else
                {
                    builder.Append(" Lv.");
                    builder.Append(previewLevel);
                }

                if (isActive)
                {
                    var cooldown = ResolveSkillCooldown(skill, previewLevel);
                    builder.AppendLine();
                    builder.Append("<color=#66D978>");
                    builder.Append(cooldown > 0 ? "冷却 " + cooldown + " 回合" : "无冷却");
                    builder.Append("</color>");
                }

                if (!string.IsNullOrWhiteSpace(desc))
                {
                    builder.AppendLine();
                    builder.Append(desc);
                }

                var extra = BuildSkillFormulaDescription(skill, previewLevel);
                if (!string.IsNullOrWhiteSpace(extra))
                {
                    if (string.IsNullOrWhiteSpace(desc))
                    {
                        builder.AppendLine();
                        builder.Append(extra.TrimStart());
                    }
                    else
                    {
                        builder.Append(extra);
                    }
                }

                var applicationText = BuildSkillEffectApplicationSummary(skill, previewLevel);
                if (!string.IsNullOrWhiteSpace(applicationText))
                {
                    if (string.IsNullOrWhiteSpace(desc) && string.IsNullOrWhiteSpace(extra))
                    {
                        builder.AppendLine();
                    }

                    builder.Append(applicationText);
                }

                var effectText = BuildSkillEffectDescription(skill, previewLevel);
                if (!string.IsNullOrWhiteSpace(effectText))
                {
                    builder.AppendLine();
                    builder.Append(effectText);
                }

                if (includeUpgradeEffects)
                {
                    var upgradeText = BuildSkillUpgradeDescription(skill);
                    if (!string.IsNullOrWhiteSpace(upgradeText))
                    {
                        builder.AppendLine();
                        builder.Append(upgradeText);
                    }
                }

                return builder.ToString();
            }

            return ShortId(skillId);
        }

        private string GetSkillDetailBody(string skillId, int skillLevel)
        {
            return GetSkillDetailBody(skillId, skillLevel, SkillSlotIndexFromId(skillId));
        }

        private string GetSkillDetailBody(string skillId, int skillLevel, int skillIndex)
        {
            if (runtime.Store.SkillById.TryGetValue(skillId, out var skill))
            {
                var previewLevel = Mathf.Clamp(skillLevel <= 0 ? 1 : skillLevel, 1, GetSkillDisplayMaxLevel(skill, skillIndex));
                var desc = ColorizeSkillEffectNames(BuildCurrentStructuredSkillDescription(skill, previewLevel), skill);
                var builder = new StringBuilder();
                var isActive = skill.SkillCategory == "Active";

                if (isActive)
                {
                    var cooldown = ResolveSkillCooldown(skill, previewLevel);
                    builder.Append("<color=#66D978>");
                    builder.Append(cooldown > 0 ? "冷却 " + cooldown + " 回合" : "无冷却");
                    builder.Append("</color>");
                }

                if (!string.IsNullOrWhiteSpace(desc))
                {
                    if (builder.Length > 0)
                    {
                        builder.AppendLine();
                    }

                    builder.Append(desc);
                }

                if (!ShouldUseStructuredLevelSkillDescription(skill))
                {
                    var extra = BuildSkillFormulaDescription(skill, previewLevel);
                    if (!string.IsNullOrWhiteSpace(extra))
                    {
                        if (string.IsNullOrWhiteSpace(desc))
                        {
                            if (builder.Length > 0)
                            {
                                builder.AppendLine();
                            }

                            builder.Append(extra.TrimStart());
                        }
                        else
                        {
                            builder.Append(extra);
                        }
                    }
                }

                var levelText = BuildSkillLevelChangeDescription(skill, skillLevel, skillIndex);
                if (!string.IsNullOrWhiteSpace(levelText))
                {
                    if (builder.Length > 0)
                    {
                        builder.AppendLine();
                    }

                    builder.Append(levelText);
                }

                var applicationText = BuildSkillEffectApplicationSummary(skill, previewLevel);
                if (!string.IsNullOrWhiteSpace(applicationText))
                {
                    if (builder.Length > 0)
                    {
                        builder.AppendLine();
                    }

                    builder.Append(applicationText);
                }

                var effectText = BuildSkillEffectDescription(skill, previewLevel);
                if (!string.IsNullOrWhiteSpace(effectText))
                {
                    if (builder.Length > 0)
                    {
                        builder.AppendLine();
                    }

                    builder.Append(effectText);
                }

                return builder.ToString();
            }

            return ShortId(skillId);
        }

        private bool ShouldUseStructuredLevelSkillDescription(SkillRecord skill)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.Id))
            {
                return false;
            }

            return skill.Id.StartsWith("skill_sw_", StringComparison.Ordinal);
        }

        private string BuildCurrentStructuredSkillDescription(SkillRecord skill, int previewLevel)
        {
            if (skill == null)
            {
                return string.Empty;
            }

            return CleanStructuredSkillDescription(runtime.Language.Get(skill.DescTextId), skill, previewLevel);
        }

        private string ColorizeSkillEffectNames(string desc, SkillRecord skill)
        {
            if (string.IsNullOrWhiteSpace(desc) || skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return desc;
            }

            var result = desc;
            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (!runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                var name = runtime.Language.Get(effect.NameTextId);
                if (string.IsNullOrWhiteSpace(name) || !result.Contains(name))
                {
                    continue;
                }

                result = result.Replace(name, ColorizeEffectName(name, effect));
            }

            return result;
        }

        private static string RemoveInlineReleaseChance(string desc)
        {
            if (string.IsNullOrWhiteSpace(desc))
            {
                return string.Empty;
            }

            const string marker = "触发概率";
            var result = desc;
            var index = result.IndexOf(marker, StringComparison.Ordinal);
            while (index >= 0)
            {
                var end = result.IndexOf("。", index, StringComparison.Ordinal);
                if (end < 0)
                {
                    result = result.Substring(0, index).TrimEnd();
                    break;
                }

                result = (result.Substring(0, index) + result.Substring(end + 1)).Trim();
                index = result.IndexOf(marker, StringComparison.Ordinal);
            }

            return result;
        }

        private string CleanStructuredSkillDescription(string desc, SkillRecord skill, int skillLevel)
        {
            var result = RemoveInlineReleaseChance(desc);
            if (string.IsNullOrWhiteSpace(result))
            {
                return string.Empty;
            }

            // 替换占位符为实际数值
            result = ReplaceSkillDescriptionPlaceholders(result, skill, skillLevel);

            var clauses = result.Trim().TrimEnd('。').Split(new[] { '，', '；' }, StringSplitOptions.RemoveEmptyEntries);
            var kept = new List<string>();
            foreach (var rawClause in clauses)
            {
                var clause = rawClause.Trim();
                if (string.IsNullOrWhiteSpace(clause)
                    || ContainsLockedSkillEffectName(clause, skill, skillLevel)
                    || IsDuplicateStructuredSkillClause(clause, skill)
                    || IsEffectApplicationClause(clause, skill))
                {
                    continue;
                }

                kept.Add(clause);
            }

            return kept.Count == 0 ? string.Empty : string.Join("，", kept) + "。";
        }

        private bool ContainsLockedSkillEffectName(string clause, SkillRecord skill, int skillLevel)
        {
            if (string.IsNullOrWhiteSpace(clause) || skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return false;
            }

            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (IsSkillEffectUnlockedAtLevel(skill, effectId, skillLevel))
                {
                    continue;
                }

                if (!runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                var name = runtime.Language.Get(effect.NameTextId);
                if (!string.IsNullOrWhiteSpace(name) && clause.Contains(name))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsEffectApplicationClause(string clause, SkillRecord skill)
        {
            if (string.IsNullOrWhiteSpace(clause) || skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return false;
            }

            var normalized = clause.Trim();
            var hasEffectName = false;
            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (!runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                var name = runtime.Language.Get(effect.NameTextId);
                if (!string.IsNullOrWhiteSpace(name) && normalized.Contains(name))
                {
                    hasEffectName = true;
                    break;
                }
            }

            if (!hasEffectName)
            {
                return false;
            }

            if (normalized.Contains("攻击") || normalized.Contains("造成"))
            {
                return false;
            }

            return normalized.Contains("附加")
                || normalized.Contains("施加")
                || normalized.Contains("获得")
                || normalized.Contains("降低")
                || normalized.Contains("减少")
                || normalized.Contains("清除")
                || normalized.Contains("移除")
                || normalized.Contains("驱散")
                || normalized.Contains("恢复")
                || normalized.Contains("推进")
                || normalized.Contains("击退")
                || normalized.Contains("吸收")
                || normalized.Contains("阻止");
        }

        private bool IsDuplicateStructuredSkillClause(string clause, SkillRecord skill)
        {
            if (string.IsNullOrWhiteSpace(clause))
            {
                return true;
            }

            if (clause.Contains("效果随技能等级提高") || clause.Contains("无法冷却") || clause.Contains("无冷却"))
            {
                return true;
            }

            if (skill != null && SkillHasMechanic(skill, "LifestealDamage")
                && (clause.Contains("恢复造成伤害") || clause.Contains("恢复生命")))
            {
                return true;
            }

            if (skill != null && SkillHasMechanic(skill, "SelfMaxHpDamage")
                && (clause.Contains("自身最大生命") || clause.Contains("自身体力") || clause.Contains("体力上限")))
            {
                return true;
            }

            if (skill != null && SkillHasMechanic(skill, "TargetMaxHpDamage")
                && clause.Contains("目标最大生命"))
            {
                return true;
            }

            if (skill != null && SkillHasMechanic(skill, "HealLowestHpAllyAfterDamage")
                && clause.Contains("生命最低友方"))
            {
                return true;
            }

            if (SkillHasCleanseEffect(skill)
                && (clause.Contains("清除")
                    || clause.Contains("净化")
                    || clause.Contains("移除")
                    || clause.Contains("驱散"))
                && clause.Contains("减益"))
            {
                return true;
            }

            if (SkillHasDispelBuffEffect(skill)
                && (clause.Contains("驱散")
                    || clause.Contains("移除")
                    || clause.Contains("清除"))
                && (clause.Contains("增益") || clause.Contains("强化")))
            {
                return true;
            }

            if (SkillHasActionGaugeEffect(skill)
                && (clause.Contains("行动条")
                    || clause.Contains("行动提前")
                    || clause.Contains("行动延后")
                    || clause.Contains("推进")
                    || clause.Contains("击退")
                    || clause.Contains("吸收")))
            {
                return true;
            }

            if (skill != null && SkillHasMechanic(skill, "DebuffBonusDamage")
                && (clause.Contains("目标每有1个减益")
                    || clause.Contains("目标带减益")
                    || clause == "伤害提高"
                    || clause == "伤害大幅提高"))
            {
                return true;
            }

            if (skill != null && SkillHasMechanic(skill, "ControlImmuneBonusDamage")
                && clause.Contains("目标免疫")
                && clause.Contains("伤害提高"))
            {
                return true;
            }

            if (skill != null && SkillHasMechanic(skill, "TargetStunBonusDamage")
                && (clause.Contains("目标无法行动") || clause.Contains("无法行动目标"))
                && clause.Contains("伤害提高"))
            {
                return true;
            }

            if (skill != null && skill.SkillType == "PassiveSwWindVagabondWave"
                && clause.Contains("自己回合攻击已易伤目标后追加攻击"))
            {
                return true;
            }

            if (skill != null && skill.SkillType == "PassiveSwWindVagabondGale"
                && clause.Contains("自己回合攻击未易伤目标后追加攻击"))
            {
                return true;
            }

            if (skill != null && skill.SkillType == "Damage")
            {
                var normalized = clause.Trim();
                if (normalized == "攻击目标"
                    || normalized.EndsWith("攻击目标", StringComparison.Ordinal)
                    || normalized.Contains("提高伤害攻击目标"))
                {
                    return true;
                }
            }

            if (skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return false;
            }

            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (!runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                var name = runtime.Language.Get(effect.NameTextId);
                if (string.IsNullOrWhiteSpace(name) || !clause.Contains(name))
                {
                    continue;
                }

                if (clause.Contains("附加") || clause.Contains("施加") || clause.Contains("概率") || clause.Contains("降低") || clause.Contains("减少"))
                {
                    return true;
                }
            }

            return false;
        }

        private bool SkillHasCleanseEffect(SkillRecord skill)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return false;
            }

            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (!runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                if (effect.EffectType == "Cleanse")
                {
                    return true;
                }
            }

            return false;
        }

        private bool SkillHasDispelBuffEffect(SkillRecord skill)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return false;
            }

            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (!runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                if (effect.EffectType == "DispelBuff")
                {
                    return true;
                }
            }

            return false;
        }

        private bool SkillHasActionGaugeEffect(SkillRecord skill)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return false;
            }

            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (!runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                if (effect.EffectType == "ActionGaugePercent")
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 替换技能描述中的占位符为实际数值
        /// </summary>
        private string ReplaceSkillDescriptionPlaceholders(string desc, SkillRecord skill, int skillLevel)
        {
            if (string.IsNullOrWhiteSpace(desc) || skill == null)
            {
                return desc ?? string.Empty;
            }

            var result = desc;

            // {Power} - 威力百分比（取 PowerLevel4 满级值）
            if (result.Contains("{Power}"))
            {
                var powerPercent = Mathf.Round(ResolveSkillPower(skill, skillLevel) * 100f);
                result = result.Replace("{Power}", powerPercent.ToString("0"));
            }

            // {Cooldown} - 冷却回合（取 CooldownLevel4 满级值）
            if (result.Contains("{Cooldown}"))
            {
                var cooldown = skill.CooldownLevel4;
                result = result.Replace("{Cooldown}", cooldown.ToString("0"));
            }

            // {Duration} - 持续回合
            if (result.Contains("{Duration}"))
            {
                var duration = skill.Duration;
                result = result.Replace("{Duration}", duration.ToString("0"));
            }

            result = Regex.Replace(result, "\\{(desc_param_\\d+)\\}", match =>
            {
                return GetLeveledSkillMechanicParamText(skill, match.Groups[1].Value, skillLevel, match.Value);
            });

            return result;
        }

        private static string GetSkillMechanicParamText(SkillRecord skill, string key, string defaultValue = "")
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.MechanicParams))
            {
                return defaultValue;
            }

            foreach (var item in skill.MechanicParams.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = item.Split(new[] { '=' }, 2);
                if (parts.Length == 2 && string.Equals(parts[0].Trim(), key, StringComparison.Ordinal))
                {
                    return parts[1].Trim();
                }
            }

            return defaultValue;
        }

        private static string GetLeveledSkillMechanicParamText(SkillRecord skill, string key, int level, string defaultValue = "")
        {
            var result = GetSkillMechanicParamText(skill, key, defaultValue);
            var activeLevel = Mathf.Max(1, level);
            for (var i = 1; i <= activeLevel; i++)
            {
                result = GetSkillMechanicParamText(skill, key + "_level" + i, result);
            }

            return result;
        }

        private string BuildSkillFormulaDescription(SkillRecord skill, int skillLevel)
        {
            return BuildSkillFormulaDescription(skill, skillLevel, false);
        }

        private string BuildSkillFormulaDescription(SkillRecord skill, int skillLevel, bool force)
        {
            if (skill == null)
            {
                return string.Empty;
            }

            var desc = runtime == null || runtime.Language == null ? string.Empty : runtime.Language.Get(skill.DescTextId);
            if (!force && DescriptionAlreadyContainsPowerFormula(desc))
            {
                return string.Empty;
            }

            var power = ResolveSkillPower(skill, skillLevel);

            if (skill.SkillType == "Damage")
            {
                var extras = new List<string>();
                if (SkillHasMechanic(skill, "SelfMaxHpDamage")
                    && TryResolveLeveledSkillMechanicParam(skill, "self_max_hp", skillLevel, out var selfMaxHpRatio)
                    && (!TryGetSkillMechanicParamFloat(skill, "self_max_hp_unlock_level", out var selfMaxHpUnlockLevel) || skillLevel >= selfMaxHpUnlockLevel))
                {
                    extras.Add("追加自身最大生命" + FormatPercent(selfMaxHpRatio) + "伤害");
                }

                if (SkillHasMechanic(skill, "TargetMaxHpDamage")
                    && TryGetSkillMechanicParamFloat(skill, "target_max_hp", out var targetMaxHpRatio))
                {
                    extras.Add("追加目标最大生命" + FormatPercent(targetMaxHpRatio) + "伤害");
                }

                if (SkillHasMechanic(skill, "DebuffBonusDamage")
                    && TryGetSkillMechanicParamFloat(skill, "debuff_bonus", out var debuffBonusRatio))
                {
                    extras.Add("目标每有1个减益，追加攻击力" + FormatPercent(power * debuffBonusRatio) + "伤害");
                }

                if (SkillHasMechanic(skill, "TargetStunBonusDamage")
                    && TryGetSkillMechanicParamFloat(skill, "target_stun_bonus", out var targetStunBonusRatio))
                {
                    extras.Add("目标无法行动时追加攻击力" + FormatPercent(power * targetStunBonusRatio) + "伤害");
                }

                if (SkillHasMechanic(skill, "ControlImmuneBonusDamage")
                    && TryGetSkillMechanicParamFloat(skill, "control_immune_bonus", out var controlImmuneBonusRatio))
                {
                    extras.Add("目标免疫控制时追加攻击力" + FormatPercent(power * controlImmuneBonusRatio) + "伤害");
                }

                if (SkillHasMechanic(skill, "SpeedScalingDamage")
                    && TryGetSkillMechanicParamFloat(skill, "speed_damage", out var speedDamageRatio))
                {
                    extras.Add("自身每超过100点速度1点，追加攻击力" + FormatPercent(power * speedDamageRatio) + "伤害");
                }

                if (SkillHasMechanic(skill, "LifestealDamage")
                    && (!TryGetSkillMechanicParamFloat(skill, "lifesteal_unlock_level", out var lifestealUnlockLevel) || skillLevel >= lifestealUnlockLevel)
                    && TryResolveLeveledSkillMechanicParam(skill, "lifesteal", skillLevel, out var lifestealRatio))
                {
                    extras.Add("恢复造成伤害" + FormatPercent(lifestealRatio) + "的生命");
                }

                if (SkillHasMechanic(skill, "HealLowestHpAllyAfterDamage")
                    && TryResolveLeveledSkillMechanicParam(skill, "ally_heal", skillLevel, out var allyHealRatio))
                {
                    extras.Add("使生命最低友方恢复其最大生命" + FormatPercent(allyHealRatio));
                }

                var hitCount = Mathf.Max(1, Mathf.RoundToInt(GetSkillMechanicParamFloat(skill, "hits", 1f)));
                var baseText = hitCount > 1
                    ? "每击造成攻击力" + FormatPercent(power / hitCount) + "伤害，共" + hitCount + "击"
                    : "造成攻击力" + FormatPercent(power) + "伤害";
                if (SkillHasMechanic(skill, "CriticalRateExtraHit"))
                {
                    baseText += "，有等同自身暴击率的概率追加1击";
                }

                if (SkillHasMechanic(skill, "IgnoreDamageReduction"))
                {
                    baseText += "，无视减伤";
                }

                if (SkillHasMechanic(skill, "ChanceIgnoreDefense")
                    && TryGetSkillMechanicParamFloat(skill, "ignore_defense_chance", out var ignoreDefenseChance))
                {
                    baseText += "，每击有" + FormatPercent(ignoreDefenseChance) + "概率无视防御";
                }

                if (SkillHasMechanic(skill, "SkillCritRateBonus")
                    && TryGetSkillMechanicParamFloat(skill, "crit_rate_bonus", out var skillCritRateBonus))
                {
                    baseText += "，本次攻击暴击率+" + FormatPercent(skillCritRateBonus);
                }

                if (SkillHasMechanic(skill, "KillExtraTurn"))
                {
                    baseText += "，击杀目标时立即获得额外回合";
                }

                return baseText + (extras.Count > 0 ? "，并" + string.Join("，", extras) : string.Empty) + "。";
            }

            if (skill.SkillType == "PassiveSwWindVagabondWave")
            {
                var assistPower = GetSkillMechanicParamFloat(skill, "assist_power", Mathf.Max(0.01f, skill.Power));
                var hitCount = skillLevel >= GetSkillMechanicParamFloat(skill, "assist_hits_unlock_level", 99f)
                    ? Mathf.Max(1, Mathf.RoundToInt(GetSkillMechanicParamFloat(skill, "assist_hits", 2f)))
                    : 1;
                var baseText = "自己回合攻击已易伤目标后追加攻击，造成攻击力" + FormatPercent(assistPower) + "伤害";
                if (hitCount > 1)
                {
                    baseText = "自己回合攻击已易伤目标后追加攻击" + hitCount + "次，每击造成攻击力" + FormatPercent(assistPower) + "伤害";
                }

                if (TryResolveLeveledSkillMechanicParam(skill, "self_max_hp", skillLevel, out var selfMaxHpRatio)
                    && (!TryGetSkillMechanicParamFloat(skill, "self_max_hp_unlock_level", out var selfMaxHpUnlockLevel) || skillLevel >= selfMaxHpUnlockLevel))
                {
                    baseText += "，并追加自身最大生命" + FormatPercent(selfMaxHpRatio) + "伤害";
                }

                return baseText + "。";
            }

            if (skill.SkillType == "PassiveSwWindVagabondGale")
            {
                var assistPower = GetSkillMechanicParamFloat(skill, "assist_power", Mathf.Max(0.01f, skill.Power));
                var baseText = "自己回合攻击未易伤目标后追加攻击，造成攻击力" + FormatPercent(assistPower) + "伤害";
                if (TryResolveLeveledSkillMechanicParam(skill, "self_max_hp", skillLevel, out var selfMaxHpRatio)
                    && (!TryGetSkillMechanicParamFloat(skill, "self_max_hp_unlock_level", out var selfMaxHpUnlockLevel) || skillLevel >= selfMaxHpUnlockLevel))
                {
                    baseText += "，并追加自身最大生命" + FormatPercent(selfMaxHpRatio) + "伤害";
                }

                if (skillLevel >= GetSkillMechanicParamFloat(skill, "gauge_zero_unlock_level", 99f))
                {
                    baseText += "，清空目标行动条";
                }

                if (skillLevel >= GetSkillMechanicParamFloat(skill, "taunt_unlock_level", 99f))
                {
                    baseText += "，施加无法抵抗的挑衅";
                }

                return baseText + "。";
            }

            if (skill.SkillType == "Heal")
            {
                var source = skill.PowerSource == "TargetHp" ? "目标生命" : "攻击力";
                return "治疗量为" + source + FormatPercent(power) + "。";
            }

            if ((skill.SkillType == "Buff" || skill.SkillType == "Debuff") && power > 0f)
            {
                return "效果强度为" + FormatPercent(power) + "。";
            }

            return string.Empty;
        }

        private string BuildSkillEffectApplicationSummary(SkillRecord skill, int skillLevel)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return string.Empty;
            }

            var lines = new List<string>();
            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (!IsSkillEffectUnlockedAtLevel(skill, effectId, skillLevel))
                {
                    continue;
                }

                if (!runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                var name = runtime.Language.Get(effect.NameTextId);
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = ShortId(effect.Id);
                }

                var sentence = BuildSkillEffectApplicationSentence(skill, skillLevel, rawEffectId, effect, ColorizeEffectName(name, effect));
                if (!string.IsNullOrWhiteSpace(sentence))
                {
                    lines.Add(sentence);
                }
            }

            return lines.Count == 0 ? string.Empty : string.Join("", lines);
        }

        private static bool IsSkillEffectUnlockedAtLevel(SkillRecord skill, string effectId, int skillLevel)
        {
            if (skill == null || string.IsNullOrWhiteSpace(effectId))
            {
                return false;
            }

            var unlockLevel = GetSkillMechanicParamFloat(skill, "effect_unlock_" + effectId, 1f);
            return Mathf.Max(1, skillLevel) >= unlockLevel;
        }

        private string BuildSkillEffectApplicationSentence(SkillRecord skill, int skillLevel, string rawEffectId, SkillEffectRecord effect, string coloredName)
        {
            var builder = new StringBuilder();
            var effectId = NormalizeSkillEffectId(rawEffectId);
            var condition = FormatSkillEffectApplicationCondition(skill, effectId);
            var hasCondition = !string.IsNullOrWhiteSpace(condition);
            if (hasCondition)
            {
                builder.Append("当命中");
                builder.Append(condition);
                builder.Append("时，");
            }

            var chance = ResolveSkillEffectApplicationChance(skill, effectId, rawEffectId, skillLevel);

            if (effect != null && effect.EffectType == "Cleanse")
            {
                if (chance < 100)
                {
                    builder.Append("有");
                    builder.Append(chance);
                    builder.Append("%概率");
                }

                var isCleanseSelfTarget = rawEffectId.StartsWith("self:", StringComparison.Ordinal);
                builder.Append("清除");
                if (isCleanseSelfTarget)
                {
                    builder.Append("自身");
                }
                else if (skill != null && skill.TargetType == "AllAlly")
                {
                    builder.Append("全体友方");
                }

                builder.Append(Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(effect.Value))));
                builder.Append("个减益。");
                return builder.ToString();
            }

            if (effect != null && effect.EffectType == "DispelBuff")
            {
                if (chance < 100)
                {
                    builder.Append("有");
                    builder.Append(chance);
                    builder.Append("%概率");
                }

                var isDispelSelfTarget = rawEffectId.StartsWith("self:", StringComparison.Ordinal);
                builder.Append("驱散");
                if (isDispelSelfTarget)
                {
                    builder.Append("自身");
                }
                else if (skill != null && skill.TargetType == "AllEnemy")
                {
                    builder.Append("全体敌人");
                }
                else
                {
                    builder.Append("目标");
                }

                builder.Append(Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(effect.Value))));
                builder.Append("个增益。");
                return builder.ToString();
            }

            if (effect != null && effect.EffectType == "ActionGaugePercent")
            {
                if (chance < 100)
                {
                    builder.Append("有");
                    builder.Append(chance);
                    builder.Append("%概率");
                }

                var isActionGaugeSelfTarget = rawEffectId.StartsWith("self:", StringComparison.Ordinal);
                if (effect.Value < 0f)
                {
                    builder.Append(isActionGaugeSelfTarget ? "减少自身" : "减少目标");
                    builder.Append(FormatPercent(Mathf.Abs(effect.Value)));
                    builder.Append("行动条。");
                }
                else
                {
                    builder.Append(isActionGaugeSelfTarget ? "增加自身" : "增加目标");
                    builder.Append(FormatPercent(Mathf.Abs(effect.Value)));
                    builder.Append("行动条。");
                }

                return builder.ToString();
            }

            if (chance < 100)
            {
                builder.Append("有");
                builder.Append(chance);
                builder.Append("%概率");
            }

            var isSelfTarget = rawEffectId.StartsWith("self:", StringComparison.Ordinal);
            if (isSelfTarget)
            {
                builder.Append("自身获得");
            }
            else
            {
                builder.Append("对");
                builder.Append(FormatSkillEffectApplicationTarget(skill, hasCondition));
                builder.Append("施加");
            }

            if (effect != null && effect.Duration > 0)
            {
                builder.Append(effect.Duration);
                builder.Append("回合的");
            }

            builder.Append(coloredName);
            builder.Append("。");
            return builder.ToString();
        }

        private int ResolveSkillEffectApplicationChance(SkillRecord skill, string effectId, string rawEffectId, int skillLevel)
        {
            var schedule = GetSkillMechanicParamText(skill, "effect_chance_level_" + effectId);
            if (!string.IsNullOrWhiteSpace(schedule) && TryGetSkillEffectChanceAtLevel(schedule, Math.Max(1, skillLevel), out var leveledChance))
            {
                return leveledChance;
            }

            var chance = ExtractSkillEffectChance(rawEffectId);
            if (chance >= 0)
            {
                return chance;
            }

            var inferredChance = InferSkillEffectChanceFromDescription(skill, effectId);
            if (inferredChance >= 0)
            {
                return inferredChance;
            }

            return skill != null && skill.ReleaseChance > 0 ? skill.ReleaseChance : 100;
        }

        private int InferSkillEffectChanceFromDescription(SkillRecord skill, string effectId)
        {
            if (skill == null || string.IsNullOrWhiteSpace(effectId))
            {
                return -1;
            }

            var desc = runtime != null && runtime.Language != null ? runtime.Language.Get(skill.DescTextId) : string.Empty;
            if (string.IsNullOrWhiteSpace(desc))
            {
                return -1;
            }

            var keywords = GetSkillEffectChanceKeywords(effectId);
            if (keywords.Length == 0)
            {
                return -1;
            }

            var clauses = Regex.Split(desc, "[。；;，,]");
            foreach (var rawClause in clauses)
            {
                var clause = rawClause.Trim();
                if (string.IsNullOrWhiteSpace(clause))
                {
                    continue;
                }

                var matched = false;
                foreach (var keyword in keywords)
                {
                    if (clause.Contains(keyword))
                    {
                        matched = true;
                        break;
                    }
                }

                if (!matched)
                {
                    continue;
                }

                var match = Regex.Match(clause, @"([0-9]+(?:\.[0-9]+)?)\s*%?\s*概率");
                if (match.Success && float.TryParse(match.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value))
                {
                    return Mathf.Clamp(Mathf.RoundToInt(value), 0, 100);
                }

                if (clause.Contains("有概率"))
                {
                    return 30;
                }

                if (clause.Contains("随机附加"))
                {
                    return 50;
                }

                if (clause.Contains("命中要害"))
                {
                    return 30;
                }
            }

            return -1;
        }

        private static string[] GetSkillEffectChanceKeywords(string effectId)
        {
            switch (effectId)
            {
                case "effect_stun_1":
                    return new[] { "眩晕", "冻结", "睡眠" };
                case "effect_skill_block_1":
                    return new[] { "禁技", "挑衅", "沉默" };
                case "effect_heal_block_1":
                    return new[] { "禁疗", "无法恢复" };
                case "effect_buff_block_2":
                    return new[] { "阻止强化", "阻止目标获得新的增益" };
                case "effect_atk_down_30":
                    return new[] { "降低攻击", "攻击减少", "偏斜", "弱攻" };
                case "effect_spd_down_30":
                    return new[] { "降低速度", "速度减少", "减速" };
                case "effect_vulnerable_30":
                    return new[] { "破防", "降低防御", "烙印", "易伤" };
                case "effect_poison_10":
                    return new[] { "中毒" };
                case "effect_gauge_down_10":
                case "effect_gauge_down_15":
                case "effect_gauge_down_20":
                case "effect_gauge_down_25":
                case "effect_gauge_down_30":
                case "effect_gauge_down_50":
                case "effect_gauge_down_75":
                    return new[] { "击退", "延后", "吸收" };
                case "effect_gauge_up_10":
                case "effect_gauge_up_15":
                case "effect_gauge_up_20":
                case "effect_gauge_up_25":
                case "effect_gauge_up_30":
                case "effect_gauge_up_35":
                case "effect_gauge_up_50":
                case "effect_gauge_up_100":
                    return new[] { "推进", "提前", "行动条增加", "行动充满", "额外回合" };
                default:
                    return Array.Empty<string>();
            }
        }

        private static string FormatSkillEffectApplicationTarget(SkillRecord skill, bool hasCondition)
        {
            if (skill == null)
            {
                return "目标";
            }

            if (hasCondition && (skill.TargetType == "SingleEnemy" || skill.TargetType == "RandomEnemy" || skill.TargetType == "SingleAlly"))
            {
                return "其";
            }

            return SkillTargetDisplayName(skill.TargetType);
        }

        private static string FormatSkillEffectApplicationCondition(SkillRecord skill, string effectId)
        {
            var condition = GetSkillMechanicParamText(skill, "effect_condition_" + effectId);
            if (string.IsNullOrWhiteSpace(condition))
            {
                return string.Empty;
            }

            if (condition == "ElementAdvantage")
            {
                return "克制的目标";
            }

            if (condition == "ElementDisadvantage")
            {
                return "被克制的目标";
            }

            if (condition == "ElementNeutral")
            {
                return "无克制关系的目标";
            }

            if (condition == "TargetHasDebuff")
            {
                return "带减益的目标";
            }

            if (condition == "TargetNoBuff")
            {
                return "无增益的目标";
            }

            if (condition == "TargetHasSpeedDown")
            {
                return "带速度减少的目标";
            }

            if (condition == "TargetHalfHpOrBelow")
            {
                return "生命不高于一半的目标";
            }

            if (condition == "TargetFullHp")
            {
                return "满血目标";
            }

            if (condition == "TargetNoStun")
            {
                return "未眩晕的目标";
            }

            return string.Empty;
        }

        private static string SkillTargetDisplayName(string targetType)
        {
            if (targetType == "AllEnemy")
            {
                return "全体敌人";
            }

            if (targetType == "SingleEnemy")
            {
                return "单个敌人";
            }

            if (targetType == "AllAlly")
            {
                return "全体友方";
            }

            if (targetType == "SingleAlly")
            {
                return "单个友方";
            }

            if (targetType == "LowestHpAlly" || targetType == "LowestHpAlly2" || targetType == "LowestHpAlly3")
            {
                return "生命最低的友方";
            }

            if (targetType == "Self")
            {
                return "自身";
            }

            if (targetType == "SameRowEnemy")
            {
                return "同排敌人";
            }

            if (targetType == "FrontRowEnemy")
            {
                return "前排敌人";
            }

            if (targetType == "RandomEnemy")
            {
                return "随机敌人";
            }

            return "目标";
        }

        private static bool DescriptionAlreadyContainsPowerFormula(string desc)
        {
            if (string.IsNullOrWhiteSpace(desc))
            {
                return false;
            }

            return desc.Contains("{Power}", StringComparison.Ordinal)
                || desc.Contains("造成攻击力", StringComparison.Ordinal)
                || desc.Contains("造成{desc_param_", StringComparison.Ordinal)
                || desc.Contains("治疗量为", StringComparison.Ordinal);
        }

        private string BuildSkillUpgradeDescription(SkillRecord skill)
        {
            if (skill == null)
            {
                return string.Empty;
            }

            var level1 = BuildSkillUpgradeLevelLine(skill, 1);
            var maxLevel = SkillMaxLevel(skill);
            var maxLine = BuildSkillUpgradeLevelLine(skill, maxLevel);
            if (level1 == maxLine)
            {
                return "<color=#F0B13A>升级效果：</color>等级提升不改变数值或冷却。";
            }

            var builder = new StringBuilder();
            builder.Append("<color=#F0B13A>升级效果：</color>");
            for (var level = 1; level <= maxLevel; level++)
            {
                builder.Append("\nLv.");
                builder.Append(level);
                builder.Append(" ");
                builder.Append(BuildSkillUpgradeLevelLine(skill, level));
            }

            return builder.ToString();
        }

        private string BuildSkillLevelChangeDescription(SkillRecord skill, int currentLevel, int skillIndex)
        {
            if (!ShouldUseStructuredLevelSkillDescription(skill))
            {
                return string.Empty;
            }

            var maxLevel = GetSkillDisplayMaxLevel(skill, skillIndex);
            if (maxLevel <= 1)
            {
                return string.Empty;
            }

            var activeLevel = Mathf.Clamp(currentLevel, 0, maxLevel);
            var builder = new StringBuilder();
            for (var level = 2; level <= maxLevel; level++)
            {
                if (builder.Length > 0)
                {
                    builder.AppendLine();
                }

                var line = level + "级 " + BuildSkillLevelChangeLine(skill, level);
                if (level > activeLevel)
                {
                    builder.Append("<color=#8F8268>");
                    builder.Append(line);
                    builder.Append("</color>");
                }
                else
                {
                    builder.Append(line);
                }
            }

            return builder.ToString();
        }

        private void BuildSkillLevelChangeBlocks(RectTransform parent, SkillRecord skill, int currentLevel, int skillIndex)
        {
            if (parent == null || skill == null || !ShouldUseStructuredLevelSkillDescription(skill))
            {
                return;
            }

            var maxLevel = GetSkillDisplayMaxLevel(skill, skillIndex);
            if (maxLevel <= 1)
            {
                return;
            }

            var activeLevel = Mathf.Clamp(currentLevel, 0, maxLevel);
            for (var level = 2; level <= maxLevel; level++)
            {
                BuildSkillLevelChangeBlock(parent, skill, skillIndex, level, level <= activeLevel, maxLevel);
            }
        }

        private void BuildSkillLevelChangeBlock(RectTransform parent, SkillRecord skill, int skillIndex, int level, bool active, int maxLevel)
        {
            var color = active ? TextColor : LockedTextColor();
            var changeLine = BuildSkillLevelChangeLine(skill, level);
            var descHeight = EstimateSkillDetailTextHeight(changeLine, 34f, maxLevel >= 4 ? 86f : 92f);
            var blockHeight = 26f + descHeight + 22f;
            var block = CreateContainer(parent, "SkillLevel" + level + "Block");
            SetFixedHeightLayout(block, blockHeight);
            var layout = block.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var unlockText = active ? string.Empty : CharacterSkillService.GetSkillLevelRequiredCharacterLevel(skillIndex, level) + "级解锁";
            AddSkillSplitHeaderLine(block, level + "级", active ? TextColor : LockedTextColor(), unlockText, LockedTextColor(), 26f);

            var desc = AddText(block, ColorizeSkillAttributeKeywords(ColorizeSkillEffectNames(changeLine, skill)), 16, FontStyle.Normal, color, TextAnchor.UpperLeft);
            desc.supportRichText = true;
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.verticalOverflow = VerticalWrapMode.Overflow;
            desc.lineSpacing = 1.28f;
            SetFixedHeightLayout(desc.rectTransform, descHeight);
            desc.rectTransform.anchorMin = new Vector2(0f, desc.rectTransform.anchorMin.y);
            desc.rectTransform.anchorMax = new Vector2(1f, desc.rectTransform.anchorMax.y);
            desc.rectTransform.offsetMin = new Vector2(0f, desc.rectTransform.offsetMin.y);
            desc.rectTransform.offsetMax = new Vector2(0f, desc.rectTransform.offsetMax.y);

            descHeight = ResolveSkillDetailTextHeight(desc, descHeight, 34f);
            SetFixedHeightLayout(desc.rectTransform, descHeight);
            SetFixedHeightLayout(block, 26f + descHeight + 22f);
        }

        private string BuildSkillLevelChangeLine(SkillRecord skill, int level)
        {
            var customLine = BuildCustomSkillLevelChangeLine(skill, level);
            if (!string.IsNullOrWhiteSpace(customLine))
            {
                return customLine;
            }

            var unlockParts = BuildSkillLogicUnlockParts(skill, level);
            var previousLevel = Mathf.Max(1, level - 1);
            var previousCooldown = ResolveSkillCooldown(skill, previousLevel);
            var cooldown = ResolveSkillCooldown(skill, level);
            if (skill.SkillCategory == "Active" && previousCooldown > cooldown)
            {
                return "冷却减少" + (previousCooldown - cooldown) + "回合";
            }

            if (unlockParts.Count > 0)
            {
                return unlockParts[0];
            }

            var previousPower = ResolveSkillPower(skill, previousLevel);
            var power = ResolveSkillPower(skill, level);
            var powerDelta = power - previousPower;
            if (Mathf.Abs(powerDelta) >= 0.005f)
            {
                if (skill.SkillType == "PassiveSwVerdehile")
                {
                    return "全队行动条增加：" + FormatPercent(previousPower) + "→" + FormatPercent(power);
                }

                if (skill.SkillType == "Heal")
                {
                    var source = skill.PowerSource == "TargetHp" ? "目标生命" : "攻击力";
                    return "治疗量：" + source + FormatPercent(previousPower) + "→" + source + FormatPercent(power);
                }

                if (skill.SkillType == "Buff" || skill.SkillType == "Debuff")
                {
                    return "效果强度：" + FormatPercent(previousPower) + "→" + FormatPercent(power);
                }

                if (skill.SkillType == "Damage" || skill.SkillType == "PassiveAssistAttack")
                {
                    return "伤害：攻击力" + FormatPercent(previousPower) + "→攻击力" + FormatPercent(power);
                }

                if (skill.SkillCategory == "Passive")
                {
                    return "效果数值：" + FormatPercent(previousPower) + "→" + FormatPercent(power);
                }
            }

            return "无变化";
        }

        private string BuildCustomSkillLevelChangeLine(SkillRecord skill, int level)
        {
            if (skill == null)
            {
                return string.Empty;
            }

            return string.Empty;
        }

        private List<string> BuildSkillLogicUnlockParts(SkillRecord skill, int level)
        {
            var parts = new List<string>();
            if (skill == null)
            {
                return parts;
            }

            AddLeveledMechanicChangePart(parts, skill, level, "SelfMaxHpDamage", "self_max_hp", "self_max_hp_unlock_level", "追加自身最大生命", "伤害", 0.03f);
            AddLeveledMechanicChangePart(parts, skill, level, "TargetMaxHpDamage", "target_max_hp", "target_max_hp_unlock_level", "追加目标最大生命", "伤害", 0.03f);
            AddLeveledMechanicChangePart(parts, skill, level, "DebuffBonusDamage", "debuff_bonus", "debuff_bonus_unlock_level", "目标每有1个减益，追加本次伤害", string.Empty, 0.15f);
            AddLeveledMechanicChangePart(parts, skill, level, "TargetStunBonusDamage", "target_stun_bonus", "target_stun_bonus_unlock_level", "目标无法行动时追加本次伤害", string.Empty, 0.50f);
            AddLeveledMechanicChangePart(parts, skill, level, "ControlImmuneBonusDamage", "control_immune_bonus", "control_immune_bonus_unlock_level", "目标免疫控制时追加本次伤害", string.Empty, 0.50f);
            AddLeveledMechanicChangePart(parts, skill, level, "SpeedScalingDamage", "speed_damage", "speed_damage_unlock_level", "自身每超过100点速度1点，追加本次伤害", string.Empty, 0.003f);

            foreach (var chancePart in BuildSkillEffectChanceChangeParts(skill, level))
            {
                parts.Add(chancePart);
            }

            if (SkillHasMechanic(skill, "LifestealDamage"))
            {
                var previous = ResolveLeveledSkillMechanicParam(skill, "lifesteal", 0.30f, level - 1);
                var current = ResolveLeveledSkillMechanicParam(skill, "lifesteal", 0.30f, level);
                var unlockLevel = GetSkillMechanicParamFloat(skill, "lifesteal_unlock_level", 1f);
                if (Mathf.Abs(unlockLevel - level) < 0.001f)
                {
                    parts.Add("新增：恢复造成伤害" + FormatPercent(current) + "的生命");
                }
                else if (level > unlockLevel && Mathf.Abs(current - previous) >= 0.005f)
                {
                    parts.Add("恢复造成伤害的生命比例：" + FormatPercent(previous) + "→" + FormatPercent(current));
                }
            }

            if (SkillHasMechanic(skill, "HealLowestHpAllyAfterDamage"))
            {
                var previous = ResolveLeveledSkillMechanicParam(skill, "ally_heal", 0.14f, level - 1);
                var current = ResolveLeveledSkillMechanicParam(skill, "ally_heal", 0.14f, level);
                if (Mathf.Abs(current - previous) >= 0.005f)
                {
                    parts.Add("生命最低友方治疗：最大生命" + FormatPercent(previous) + "→最大生命" + FormatPercent(current));
                }
            }

            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (GetSkillMechanicParamFloat(skill, "effect_unlock_" + effectId, -1f) != level)
                {
                    continue;
                }

                if (runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) && effect.Enabled)
                {
                    var name = runtime.Language.Get(effect.NameTextId);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        name = ShortId(effect.Id);
                    }

                    var sentence = BuildSkillEffectApplicationSentence(skill, level, rawEffectId, effect, ColorizeEffectName(name, effect));
                    parts.Add("新增：" + StripRichText(sentence.Trim().TrimEnd('。')));
                }
                else
                {
                    parts.Add("新增：" + effectId);
                }
            }

            if (skill.SkillType == "PassiveSwWindVagabondWave")
            {
                if (GetSkillMechanicParamFloat(skill, "assist_hits_unlock_level", -1f) == level)
                {
                    parts.Add("追加攻击提升为" + GetSkillMechanicParamText(skill, "assist_hits", "2") + "次");
                }

                if (GetSkillMechanicParamFloat(skill, "atk_down_unlock_level", -1f) == level)
                {
                    parts.Add("追加攻击可施加弱攻");
                }
            }

            if (skill.SkillType == "PassiveSwWindVagabondGale")
            {
                if (GetSkillMechanicParamFloat(skill, "gauge_zero_unlock_level", -1f) == level)
                {
                    parts.Add("追加攻击会清空目标行动条");
                }

                if (GetSkillMechanicParamFloat(skill, "taunt_unlock_level", -1f) == level)
                {
                    parts.Add("追加无法抵抗的挑衅");
                }
            }

            if (skill.SkillType == "PassiveLivingArmorLava")
            {
                var previous = ResolveLeveledSkillMechanicParam(skill, "max_hp_to_hp", 0.10f, level - 1);
                var current = ResolveLeveledSkillMechanicParam(skill, "max_hp_to_hp", 0.10f, level);
                if (Mathf.Abs(current - previous) >= 0.005f)
                {
                    parts.Add("生命上限提高：自身最大生命" + FormatPercent(previous) + "→自身最大生命" + FormatPercent(current));
                }
            }

            return parts;
        }

        private void AddLeveledMechanicChangePart(List<string> parts, SkillRecord skill, int level, string mechanic, string paramKey, string unlockKey, string labelPrefix, string labelSuffix, float defaultValue)
        {
            if (parts == null || !SkillHasMechanic(skill, mechanic))
            {
                return;
            }

            var unlockLevel = GetSkillMechanicParamFloat(skill, unlockKey, 1f);
            var current = ResolveLeveledSkillMechanicParam(skill, paramKey, defaultValue, level);
            if (Mathf.Abs(unlockLevel - level) < 0.001f)
            {
                parts.Add("新增：" + labelPrefix + FormatPercent(current) + labelSuffix);
                return;
            }

            if (level <= unlockLevel)
            {
                return;
            }

            var previous = ResolveLeveledSkillMechanicParam(skill, paramKey, defaultValue, level - 1);
            if (Mathf.Abs(current - previous) >= 0.005f)
            {
                parts.Add(labelPrefix + labelSuffix + "：" + FormatPercent(previous) + "→" + FormatPercent(current));
            }
        }

        private List<string> BuildSkillEffectChanceChangeParts(SkillRecord skill, int level)
        {
            var parts = new List<string>();
            if (skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return parts;
            }

            var described = new HashSet<string>();
            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (!described.Add(effectId))
                {
                    continue;
                }

                var schedule = GetSkillMechanicParamText(skill, "effect_chance_level_" + effectId);
                if (string.IsNullOrWhiteSpace(schedule) || !TryGetSkillEffectChanceAtLevel(schedule, level - 1, out var previousChance) || !TryGetSkillEffectChanceAtLevel(schedule, level, out var currentChance))
                {
                    continue;
                }

                if (previousChance == currentChance)
                {
                    continue;
                }

                var name = effectId;
                if (runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect))
                {
                    name = runtime.Language.Get(effect.NameTextId);
                }

                parts.Add(name + "概率：" + previousChance + "%→" + currentChance + "%");
            }

            return parts;
        }

        private static bool TryGetSkillEffectChanceAtLevel(string schedule, int level, out int chance)
        {
            chance = -1;
            var found = false;
            foreach (var rawItem in schedule.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = rawItem.Split(new[] { ':' }, 2);
                if (parts.Length != 2
                    || !int.TryParse(parts[0].Trim(), out var requiredLevel)
                    || !int.TryParse(parts[1].Trim(), out var value))
                {
                    continue;
                }

                if (level >= requiredLevel)
                {
                    chance = Mathf.Clamp(value, 0, 100);
                    found = true;
                }
            }

            return found;
        }

        private static float GetSkillMechanicParamFloat(SkillRecord skill, string key, float defaultValue)
        {
            var value = GetSkillMechanicParamText(skill, key, string.Empty);
            return float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var result)
                ? result
                : defaultValue;
        }

        private static int GetSkillDisplayMaxLevel(SkillRecord skill, int skillIndex)
        {
            return 4;
        }

        private static int SkillSlotIndexFromId(string skillId)
        {
            if (string.IsNullOrWhiteSpace(skillId))
            {
                return 0;
            }

            var match = Regex.Match(skillId, @"_(\d+)$");
            if (!match.Success || !int.TryParse(match.Groups[1].Value, out var slot))
            {
                return 0;
            }

            return Mathf.Clamp(slot - 1, 0, 2);
        }

        private string BuildSkillUpgradeLevelLine(SkillRecord skill, int level)
        {
            var parts = new List<string>();
            var power = ResolveSkillPower(skill, level);
            if (skill.SkillType == "Damage")
            {
                parts.Add("伤害" + FormatPercent(power));
            }
            else if (skill.SkillType == "Heal")
            {
                var source = skill.PowerSource == "TargetHp" ? "目标生命" : "攻击力";
                parts.Add("治疗" + source + FormatPercent(power));
            }
            else if ((skill.SkillType == "Buff" || skill.SkillType == "Debuff") && power > 0f)
            {
                parts.Add("强度" + FormatPercent(power));
            }
            else if (skill.SkillCategory == "Passive" && power > 0f)
            {
                parts.Add("数值" + FormatPercent(power));
            }

            if (skill.SkillCategory == "Active")
            {
                var cooldown = ResolveSkillCooldown(skill, level);
                parts.Add(cooldown > 0 ? "冷却" + cooldown + "回合" : "无冷却");
            }

            return parts.Count > 0 ? string.Join("，", parts) : "无数值变化";
        }

        private static float ResolveSkillPower(SkillRecord skill, int level)
        {
            if (level <= 1)
            {
                return skill.PowerLevel1;
            }

            if (level == 2)
            {
                return skill.PowerLevel2;
            }

            if (level == 3)
            {
                return skill.PowerLevel3 > 0f ? skill.PowerLevel3 : skill.PowerLevel2;
            }

            return skill.PowerLevel4 > 0f ? skill.PowerLevel4 : skill.PowerLevel3 > 0f ? skill.PowerLevel3 : skill.PowerLevel2;
        }

        private static bool SkillHasMechanic(SkillRecord skill, string mechanic)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.Mechanics) || string.IsNullOrWhiteSpace(mechanic))
            {
                return false;
            }

            foreach (var item in skill.Mechanics.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(item.Trim(), mechanic, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static float ResolveLeveledSkillMechanicParam(SkillRecord skill, string key, float defaultValue, int level)
        {
            var result = GetSkillMechanicParamFloat(skill, key, defaultValue);
            var activeLevel = Mathf.Max(1, level);
            for (var i = 1; i <= activeLevel; i++)
            {
                result = GetSkillMechanicParamFloat(skill, key + "_level" + i, result);
            }

            return result;
        }

        private static bool TryResolveLeveledSkillMechanicParam(SkillRecord skill, string key, int level, out float result)
        {
            var found = TryGetSkillMechanicParamFloat(skill, key, out result);
            var activeLevel = Mathf.Max(1, level);
            for (var i = 1; i <= activeLevel; i++)
            {
                if (TryGetSkillMechanicParamFloat(skill, key + "_level" + i, out var leveledValue))
                {
                    result = leveledValue;
                    found = true;
                }
            }

            return found;
        }

        private static bool TryGetSkillMechanicParamFloat(SkillRecord skill, string key, out float result)
        {
            result = 0f;
            var value = GetSkillMechanicParamText(skill, key, string.Empty);
            return !string.IsNullOrWhiteSpace(value)
                && float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out result);
        }

        private static int ResolveSkillCooldown(SkillRecord skill, int level)
        {
            if (skill.SkillCategory != "Active")
            {
                return skill.Cooldown;
            }

            if (level <= 1)
            {
                return skill.CooldownLevel1;
            }

            if (level == 2)
            {
                return skill.CooldownLevel2;
            }

            if (level == 3)
            {
                return skill.CooldownLevel3 > 0 ? skill.CooldownLevel3 : skill.CooldownLevel2;
            }

            return skill.CooldownLevel4 > 0 ? skill.CooldownLevel4 : skill.CooldownLevel3 > 0 ? skill.CooldownLevel3 : skill.CooldownLevel2;
        }

        private static int SkillMaxLevel(SkillRecord skill)
        {
            if (skill != null && (skill.PowerLevel4 > 0f || skill.CooldownLevel4 > 0))
            {
                return RuntimeGameRules.MaxSkillLevel;
            }

            return 2;
        }

        private static float LerpSkillValue(float from, float to, float ratio)
        {
            return from + (to - from) * Mathf.Clamp01(ratio);
        }

        private string BuildSkillEffectDescription(SkillRecord skill, int skillLevel)
        {
            if (skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return string.Empty;
            }

            var parts = new List<string>();
            var describedEffectIds = new HashSet<string>();
            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                var effectId = NormalizeSkillEffectId(rawEffectId);
                if (!IsSkillEffectUnlockedAtLevel(skill, effectId, skillLevel))
                {
                    continue;
                }

                if (!describedEffectIds.Add(effectId))
                {
                    continue;
                }

                if (!runtime.Store.SkillEffectById.TryGetValue(effectId, out var effect) || !effect.Enabled)
                {
                    continue;
                }

                if (IsInstantSkillEffectForDescription(effect))
                {
                    continue;
                }

                var name = runtime.Language.Get(effect.NameTextId);
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = ShortId(effect.Id);
                }

                var detail = FormatEffectDetail(effect);
                if (string.IsNullOrWhiteSpace(detail))
                {
                    continue;
                }

                parts.Add(ColorizeEffectName(name, effect) + "：" + detail);
            }

            return parts.Count == 0 ? string.Empty : string.Join("\n", parts);
        }

        private static int ExtractSkillEffectChance(string rawEffectId)
        {
            if (string.IsNullOrWhiteSpace(rawEffectId))
            {
                return -1;
            }

            var chanceSplit = rawEffectId.IndexOf('@');
            if (chanceSplit < 0 || chanceSplit >= rawEffectId.Length - 1)
            {
                return -1;
            }

            return int.TryParse(rawEffectId.Substring(chanceSplit + 1), out var chance) ? Mathf.Clamp(chance, 0, 100) : -1;
        }

        private static string NormalizeSkillEffectId(string rawEffectId)
        {
            var value = rawEffectId ?? string.Empty;
            if (value.StartsWith("self:", StringComparison.Ordinal))
            {
                value = value.Substring("self:".Length);
            }

            var chanceSplit = value.IndexOf('@');
            return chanceSplit >= 0 ? value.Substring(0, chanceSplit) : value;
        }

        private static string ColorizeEffectName(string name, SkillEffectRecord effect)
        {
            return "<color=" + EffectNameColor(effect) + ">" + name + "</color>";
        }

        private static string ColorizeSkillAttributeKeywords(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return text;
            }

            return Regex.Replace(text, "攻击力|最大生命|目标生命|自身生命|生命|速度", match =>
            {
                switch (match.Value)
                {
                    case "攻击力":
                        return "<color=#FF5A4A>攻击力</color>";
                    case "最大生命":
                        return "最大<color=#55D86A>生命</color>";
                    case "目标生命":
                        return "目标<color=#55D86A>生命</color>";
                    case "自身生命":
                        return "自身<color=#55D86A>生命</color>";
                    case "生命":
                        return "<color=#55D86A>生命</color>";
                    case "速度":
                        return "<color=#F0B13A>速度</color>";
                    default:
                        return match.Value;
                }
            });
        }

        private static string EffectNameColor(SkillEffectRecord effect)
        {
            return effect != null && effect.EffectKind == "Debuff" ? "#B26DFF" : "#58A6FF";
        }

        private static string FormatEffectKind(SkillEffectRecord effect)
        {
            return effect.EffectKind == "Debuff" ? "减益" : effect.EffectKind == "Buff" ? "增益" : "效果";
        }

        private static bool IsInstantSkillEffectForDescription(SkillEffectRecord effect)
        {
            if (effect == null)
            {
                return false;
            }

            return effect.EffectType == "ActionGaugePercent"
                || effect.EffectType == "Cleanse"
                || effect.EffectType == "DispelBuff"
                || effect.EffectType == "ReduceCooldown"
                || effect.EffectType == "TeamUp";
        }

        private static string FormatEffectDetail(SkillEffectRecord effect)
        {
            if (effect == null)
            {
                return string.Empty;
            }

            var value = FormatAbsPercent(effect.Value);
            if (effect.EffectType == "FinalDamageTakenPercent")
            {
                return effect.Value < 0f ? "受到最终伤害降低" + value : "受到最终伤害提升" + value;
            }

            if (effect.EffectType == "AtkPercent")
            {
                return "攻击" + FormatSignedPercentSymbol(effect.Value) + value;
            }

            if (effect.EffectType == "SpdPercent")
            {
                return "速度" + FormatSignedPercentSymbol(effect.Value) + value;
            }

            if (effect.EffectType == "CritRate")
            {
                return "暴击几率" + FormatSignedPercentSymbol(effect.Value) + value;
            }

            if (effect.EffectType == "RegenPercent")
            {
                return "每次行动恢复最大生命" + value;
            }

            if (effect.EffectType == "Invincible")
            {
                return "不受任何伤害，且不会被施加新的减益";
            }

            if (effect.EffectType == "PoisonPercent" || effect.EffectType == "BleedPercent")
            {
                return "每层中毒每次行动损失最大生命" + value + "，最多9层";
            }

            if (IsInstantSkillEffectForDescription(effect))
            {
                return string.Empty;
            }

            if (effect.EffectType == "Stun")
            {
                return "无法行动";
            }

            if (effect.EffectType == "SkillBlock")
            {
                return "无法释放主动技能";
            }

            if (effect.EffectType == "HealBlock")
            {
                return "受到治疗降低";
            }

            return FormatEffectKind(effect) + FormatEffectValue(effect);
        }

        private static string FormatSignedPercentSymbol(float value)
        {
            return value < 0f ? "-" : "+";
        }

        private static string FormatEffectValue(SkillEffectRecord effect)
        {
            if (effect == null || Math.Abs(effect.Value) < 0.0001f)
            {
                return string.Empty;
            }

            var prefix = effect.Value > 0f ? "+" : "";
            return prefix + FormatPercent(effect.Value);
        }

        private static string FormatAbsPercent(float value)
        {
            return FormatPercent(Math.Abs(value));
        }

        private static string FormatPercent(float value)
        {
            return Mathf.RoundToInt(value * 100f) + "%";
        }

        private static string NormalizeElement(string element)
        {
            foreach (var known in RuntimeGameRules.Elements)
            {
                if (element == known)
                {
                    return element;
                }
            }

            throw new InvalidOperationException("Invalid element: " + element);
        }

        private static Color ParseHtmlColor(string value)
        {
            if (!ColorUtility.TryParseHtmlString(value, out var color))
            {
                throw new InvalidOperationException("Invalid html color: " + value);
            }

            return color;
        }

        private static int RoundStat(float value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        private static bool EqualsIgnoreCase(string left, string right)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }

        private static bool ContainsIgnoreCase(string value, string pattern)
        {
            return !string.IsNullOrWhiteSpace(value)
                && !string.IsNullOrWhiteSpace(pattern)
                && value.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ShortId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return "-";
            }

            return id.Length <= 12 ? id : id.Substring(0, 12);
        }

        private sealed class BattleDisplayUnit
        {
            public string UnitId;
            public BattleSide Side;
            public string Row;
            public int Column;
            public string Name;
            public int Level;
            public string Quality;
            public string EnemyType;
            public int MaxHp;
            public int CurrentHp;
            public float ActionGaugeRatio;
            public int Atk;
            public int Spd;
            public string Element;
            public string Profession;
            public string ModelId;
            public string PortraitId;
            public bool Empty;
        }

        private sealed class BattleUnitView
        {
            public RectTransform Root;
            public RectTransform AnimationRoot;
            public RectTransform Body;
            public Image RootImage;
            public Color BaseColor;
            public BattleSide Side;
            public string Row;
            public bool IsBattlePawn;
            public Vector2 RestingAnimationPosition;
            public Vector3 RestingAnimationScale;
            public RectTransform MotionFollowerRoot;
            public RectTransform StatusBar;
            public readonly List<BattleStatusIcon> StatusIcons = new List<BattleStatusIcon>();
            public RectTransform Fill;
            public RectTransform DelayFill;
            public RectTransform ActionGaugeFill;
            public Coroutine HpDelayCoroutine;
            public Text HpText;
            public int MaxHp;
            public int CurrentHp;
        }

        private sealed class PlaneBattleBarRefs
        {
            public RectTransform Fill;
            public RectTransform DelayFill;
            public RectTransform ActionGaugeFill;
            public Text HpText;
            public RectTransform StatusBar;
        }

        private sealed class AssistAttackAnimation
        {
            public RectTransform Root;
            public Vector2 StartPosition;
            public Vector2 ImpactPosition;
            public Vector3 StartScale;
            public Vector3 StartRotation;
        }

        private sealed class BattleStatusIcon
        {
            public string EffectId;
            public string Label;
            public string Kind;
            public bool Undispellable;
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

        private sealed class EffectParticle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Start;
            public Vector2 End;
            public Color Color;
            public float Delay;
            public float StartScale;
            public float EndScale;
            public float Rotation;
        }

        private enum RewardFlightTarget
        {
            Gold,
            AccountLevel
        }

        private sealed class RewardFlightSource
        {
            public RectTransform Source;
            public RectTransform Target;
            public string IconKey;
            public Color Color;
        }

        private sealed class LootVisualItem
        {
            public string IconKey;
            public Color Color;
            public bool ShowBeam;
        }
    }
}


