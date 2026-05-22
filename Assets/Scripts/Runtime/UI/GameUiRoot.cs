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
using SuperTower.Runtime.Events;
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
    public sealed partial class GameUiRoot : MonoBehaviour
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

        private enum TowerBottomDefaultContent
        {
            Empty,
            WorldMap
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

        private enum PixelButtonStyle
        {
            Primary,
            Secondary,
            Disabled,
            Danger
        }

        private enum PixelButtonSurface
        {
            Standard,
            Flat,
            Navigation,
            Icon
        }

        private enum CharacterCardProfile
        {
            Roster,
            Codex,
            Preview,
            RecruitResult,
            RecruitReveal
        }

        private const bool EnableMainWorldMap = true;

        private enum TutorialActionKind
        {
            WaitForBattle,
            OpenRolePanel,
            OpenTeamPanel,
            SelectCharacter,
            UpgradeCharacter,
            EquipInscription,
            OpenInscriptionSlotPicker,
            SelectInscriptionCandidate,
            ConfirmInscriptionEquip,
            MoveCharacterToFrontMiddle,
            ReturnTower,
            OpenBattleStats,
            UseBattleSpeed,
            AdvanceNextStage,
            ContinueBattle
        }

        private struct TutorialAction
        {
            public TutorialAction(
                TutorialActionKind kind,
                Vector2 anchorMin,
                Vector2 anchorMax,
                string textId,
                bool hideUntilProgressChanges,
                bool targetsGameArea)
            {
                Kind = kind;
                AnchorMin = anchorMin;
                AnchorMax = anchorMax;
                TextId = textId;
                HideUntilProgressChanges = hideUntilProgressChanges;
                TargetsGameArea = targetsGameArea;
            }

            public TutorialActionKind Kind { get; }
            public Vector2 AnchorMin { get; }
            public Vector2 AnchorMax { get; }
            public string TextId { get; }
            public bool HideUntilProgressChanges { get; }
            public bool TargetsGameArea { get; }
        }

        private enum AdventureView
        {
            Map,
            TowerChapterList,
            TowerPrepare,
            DungeonPrepare,
            Territory
        }

        private enum BagView
        {
            Equipment,
            Currency,
            Other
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

        private static readonly Color BackgroundColor = new Color(0.075f, 0.055f, 0.04f, 1f);
        private static readonly Color PanelColor = new Color(0.19f, 0.14f, 0.09f, 0.96f);
        private static readonly Color CardColor = new Color(0.34f, 0.27f, 0.17f, 1f);
        private static readonly Color EmptyCardColor = new Color(0.20f, 0.18f, 0.14f, 1f);
        private static readonly Color RoleNotebookBoardBaseColor = new Color(0.255f, 0.175f, 0.092f, 0.96f);
        private static readonly Color RoleNotebookPaperBaseColor = new Color(0.50f, 0.36f, 0.19f, 0.96f);
        private static readonly Color TransparentColor = new Color(0f, 0f, 0f, 0f);
        private static readonly Color HudTrayColor = new Color(0.15f, 0.11f, 0.07f, 0.74f);
        private static readonly Color NavTrayColor = new Color(0.12f, 0.09f, 0.06f, 0.70f);
        private static readonly Color AccentColor = new Color(0.91f, 0.67f, 0.25f, 1f);
        private static readonly Color MainSectionBorderColor = new Color(0.56f, 0.42f, 0.18f, 1f);
        private static readonly Color MainSectionInnerBorderColor = new Color(0.08f, 0.055f, 0.035f, 1f);
        private static readonly Color PurpleColor = new Color(0.55f, 0.38f, 0.83f, 1f);
        private static readonly Color TextColor = new Color(0.98f, 0.91f, 0.76f, 1f);
        private static readonly Color MutedTextColor = new Color(0.74f, 0.66f, 0.51f, 1f);
        private static Font cachedUiFont;
        private const int MinReadableFontSize = 30;
        private const int BattlePrepareSeconds = 2;
        private const float BattleTimeLimitSeconds = 180f;
        private const float BattleAttackActionSeconds = 1.93f;
        private const float BattleCastActionSeconds = 1.36f;
        private const float BattleCastPositionMoveSeconds = 0.24f;
        private const float BattleCastPositionSettleSeconds = 0.18f;
        private const float BattleAttackWindupPullDistance = 7f;
        private const float BattleEndingDeathMaxWaitSeconds = 4.2f;
        private const float BattleBaseAnimationSpeed = 1.3f;
        private const int FamilyBattleChatterLineCount = 6;
        private const float TowerTravelSeconds = 3f;
        private const float BottomNavHeight = 112f;
        private const float TopStatusHeight = 96f;
        private const float TopStatusLeftWidth = 260f;
        private const float TopStatusRightWidth = 0f;
        private const float TopStatusContentHeight = TopStatusHeight - 12f;
        private const float TopStatusUnlockButtonWidth = 146f;
        private const float TopStatusSettingsButtonSize = 72f;
        private const float TopStatusButtonSpacing = 8f;
        private const float TopStatusResourceSpacing = 14f;
        private const float TopStatusStaminaWidth = 202f;
        private const float TopStatusDiamondWidth = 142f;
        private const float TopStatusGoldWidth = 142f;
        private const float TopStatusResourceIconSize = 32f;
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
        private const float TeamPresetTabsHeight = 54f;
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
        private const float PlaneBattleFeedbackLayerSize = 180f;
        private const float PlaneBattleFeedbackScale = 1f;
        private const float BattleVfxProjectilePixelsPerSecond = 760f;
        private const float BattleVfxProjectileMinSeconds = 0.30f;
        private const float BattleVfxProjectileMaxSeconds = 0.88f;
        private const float BattleVfxDropSeconds = 0.38f;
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
        private const float BattleHudNextStageButtonWidth = 84f;
        private const float BattleHudTagButtonSize = 58f;
        private const float BattleHudTagSpacing = 12f;
        private const float BattleHudRightInset = 18f;
        private const float BattleHudCornerReservedWidth = BattleHudTagButtonSize * 2f + BattleHudTagSpacing * 2f + BattleHudNextStageButtonWidth;
        private const float BattleHudRouteLabelWidth = 246f;
        private const float NextTowerStageHintDelaySeconds = 10f;
        private const float NextTowerStageHintArrowSize = 42f;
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
        private const float CharacterRosterGridOuterPaddingHorizontal = 4f;
        private const float CharacterRosterCellInnerPadding = 10f;
        private const float CharacterRosterGridSafetyInset = 22f;
        private const float CodexRosterGridSafetyInset = 6f;
        private const float CodexPanelPaddingHorizontal = 14f;
        private const float CodexSectionListPaddingHorizontal = 12f;
        private const float CodexSectionGridPaddingHorizontal = 0f;
        private const int InscriptionBookBagColumns = 6;
        private const float InscriptionBookBagSpacing = 14f;
        private const float InscriptionBookBagPanelHorizontalPadding = 12f;
        private const float InscriptionBookBagHorizontalPadding = 18f;
        private const int InscriptionBookWriteColumns = 5;
        private const float CharacterRosterSpriteSize = 210f;
        private const float CharacterRosterPawnBottomAnchorY = -0.08f;
        private const float CharacterRosterFloorAnchorY = 0.11f;
        private const float CharacterRosterPawnToFloorAnchorDeltaY = CharacterRosterFloorAnchorY - CharacterRosterPawnBottomAnchorY;
        private const float TutorialNpcSpriteSize = 256f;
        private const float TutorialHandAnimationFrameSeconds = 0.12f;
        private const float TutorialHandSize = 76f;
        private const float TutorialTapRippleStartSize = 58f;
        private const float TutorialTapRippleEndSize = 168f;
        private const float TutorialTapPulseStartSize = 36f;
        private const float TutorialTapPulseEndSize = 82f;
        private const float TutorialTipTextLineSpacing = 1.36f;
        private const float TutorialBubbleFloatFrameSeconds = 0.12f;
        private const float TutorialBubbleFloatAmplitude = 4f;
        private const float TutorialBubbleWidth = 640f;
        private const float TutorialBubbleMinHeight = 144f;
        private const float TutorialBubbleHorizontalPadding = 48f;
        private const float TutorialBubbleTopPadding = 34f;
        private const float TutorialBubbleBottomPadding = 40f;
        private const float TutorialBubbleTextLineHeight = 36f;
        private const float TutorialReferenceScreenWidth = 1080f;
        private const float TutorialReferenceScreenHeight = 1920f;
        private const int TutorialCompletionStep = 54;
        private const float RoleDetailPanelHeight = 645f;
        private const float CharacterSummaryLeftWeight = 50f;
        private const float CharacterSummaryRightWeight = 50f;
        private const float PlaneBattleSpriteSize = 198f;
        private static readonly string[] FormationRows = { "Front", "Back" };
        private static readonly string[] EnemyBattleRows = { "Back", "Front" };
        private static readonly string[] PlayerBattleRows = { "Front", "Back" };
        private static readonly string[] CodexElements = { "Water", "Fire", "Wind", "Light", "Dark" };
        private static readonly string[] CodexProfessions = { "All", "Defense", "Attack", "Support" };
        private static readonly Vector2 TutorialRoleNavAnchorMin = new Vector2(0.00f, 0.00f);
        private static readonly Vector2 TutorialRoleNavAnchorMax = new Vector2(0.16f, 0.10f);
        private static readonly Vector2 TutorialTowerNavAnchorMin = new Vector2(0.00f, 0.00f);
        private static readonly Vector2 TutorialTowerNavAnchorMax = new Vector2(0.16f, 0.10f);
        private static readonly Vector2 TutorialTeamNavAnchorMin = new Vector2(0.16f, 0.00f);
        private static readonly Vector2 TutorialTeamNavAnchorMax = new Vector2(0.33f, 0.10f);
        private static readonly Vector2 TutorialTeamFrontMiddleAnchorMin = new Vector2(0.56f, 0.53f);
        private static readonly Vector2 TutorialTeamFrontMiddleAnchorMax = new Vector2(0.76f, 0.69f);
        private static readonly Vector2 TutorialWindVagabondCardAnchorMin = new Vector2(0.03f, 0.40f);
        private static readonly Vector2 TutorialWindVagabondCardAnchorMax = new Vector2(0.20f, 0.49f);
        private static readonly Vector2 TutorialRoleUpgradeButtonAnchorMin = new Vector2(0.62f, 0.47f);
        private static readonly Vector2 TutorialRoleUpgradeButtonAnchorMax = new Vector2(0.88f, 0.55f);
        private static readonly Vector2 TutorialBattleStatsAnchorMin = new Vector2(0.78f, 0.50f);
        private static readonly Vector2 TutorialBattleStatsAnchorMax = new Vector2(0.88f, 0.60f);
        private static readonly Vector2 TutorialBattleSpeedAnchorMin = new Vector2(0.67f, 0.50f);
        private static readonly Vector2 TutorialBattleSpeedAnchorMax = new Vector2(0.77f, 0.60f);
        private static readonly Vector2 TutorialNextStageButtonAnchorMin = new Vector2(0.86f, 0.35f);
        private static readonly Vector2 TutorialNextStageButtonAnchorMax = new Vector2(0.96f, 0.50f);
        private static readonly Vector2 TutorialInscriptionSlotAnchorMin = new Vector2(0.54f, 0.59f);
        private static readonly Vector2 TutorialInscriptionSlotAnchorMax = new Vector2(0.64f, 0.67f);
        private static readonly Vector2 TutorialInscriptionCandidateAnchorMin = new Vector2(0.12f, 0.42f);
        private static readonly Vector2 TutorialInscriptionCandidateAnchorMax = new Vector2(0.28f, 0.52f);
        private static readonly Vector2 TutorialInscriptionEquipButtonAnchorMin = new Vector2(0.14f, 0.12f);
        private static readonly Vector2 TutorialInscriptionEquipButtonAnchorMax = new Vector2(0.48f, 0.20f);
        private static readonly Vector2 TutorialFreeTapAnchorMin = new Vector2(0.76f, 0.12f);
        private static readonly Vector2 TutorialFreeTapAnchorMax = new Vector2(0.96f, 0.24f);

        private GameRuntimeFacade runtime;
        private RectTransform contentRoot;
        private RectTransform navRoot;
        private RectTransform territoryGoldClaimRoot;
        private RectTransform statusRoot;
        private RectTransform modalLayer;
        private RectTransform rewardFlightLayer;
        private RectTransform narrativeLayer;
        private RectTransform tutorialLayer;
        private RectTransform loginLayer;
        private RectTransform towerPerspectiveArea;
        private Text statusText;
        private Text resourceText;
        private Text diamondText;
        private Text staminaText;
        private Coroutine diamondCountAnimationCoroutine;
        private Text territoryGoldClaimText;
        private RectTransform territoryGoldProgressFill;
        private Text battleRoundText;
        private Text battleSpeedText;
        private Image battleStatsTagImage;
        private RectTransform nextTowerStageButtonRect;
        private RectTransform topBattleNotice;
        private RectTransform battleAnimationLayer;
        private RectTransform battleDefeatFadeOverlay;
        private RectTransform battleStatsPanel;
        private RectTransform battleStatsPanelHost;
        private Coroutine battleStatsRenderCoroutine;
        private RectTransform battleCharacterDetailPanel;
        private Coroutine towerAdvanceCoroutine;
        private readonly List<string> logs = new List<string>();
        private readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> cardPortraits = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> battlePawnSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<Sprite>> battleEffectFrames = new Dictionary<string, List<Sprite>>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> roleLevelBadgeSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Dictionary<string, Sprite> uiSkinSprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private Sprite battleCardShapeSprite;
        private Sprite battleCardBorderSprite;
        private Sprite battleCardInnerBorderSprite;
        private Sprite pixelButtonBodySprite;
        private Sprite pixelButtonBorderSprite;
        private Sprite pixelButtonInnerBorderSprite;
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
        private float nextTowerStageHintVisibleSeconds;
        private Coroutine nextTowerStageHintCoroutine;
        private RectTransform nextTowerStageHintArrow;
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
        private bool loginScreenVisible = true;
#if UNITY_EDITOR
        private bool editorUiAuditMode;
#endif
        private bool battlePlaying;
        private bool bossBattleActive;
        private bool battlePreparing;
        private bool battleInterrupted;
        private bool battleTimeLimitReached;
        private bool towerStageTimerActive;
        private int towerStageTimerStageId;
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
        private Coroutine worldMapMoveCoroutine;
        private Coroutine worldMapTowerCoroutine;
        private float battlePlaybackSpeed = 1f;
        private string selectedBattleDetailUnitId;
        private TowerBottomDefaultContent towerBottomDefaultContent = TowerBottomDefaultContent.WorldMap;
        private bool pendingMonsterTravel;
        private int lastEntryStoryStage;
        private bool suppressEntryStory;
        private int hiddenTutorialStep;
        private int hiddenTutorialStage;
        private int hiddenTutorialProgress;
        private Coroutine tutorialHandAnimationCoroutine;
        private RectTransform tutorialHandTransform;
        private Coroutine tutorialBubbleFloatCoroutine;
        private RectTransform tutorialBubbleTransform;
        private Coroutine deferredTutorialOverlayRefreshCoroutine;
        private RectTransform tutorialTeamDragSourceRect;
        private RectTransform tutorialTeamFrontMiddleTargetRect;
        private RectTransform tutorialTeamDragGhost;
        private bool tutorialTeamDragStarted;
        private bool tutorialTeamDragStartedFromSource;
        private bool tutorialTeamDragMoved;
        private string pendingRoleLevelFeedbackCharacterId;
        private int pendingRoleLevelFeedbackLevel;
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
        private float codexListScrollPosition = 1f;
        private Coroutine restoreCodexScrollCoroutine;
        private ScrollRect roleRosterScrollRect;
        private float roleRosterScrollPosition = 1f;
        private string selectedRoleCharacterId;
        private readonly Dictionary<string, RectTransform> roleRosterCardByModelId = new Dictionary<string, RectTransform>();
        private readonly List<Vector2Int> worldMapPartyTiles = new List<Vector2Int>();
        private readonly List<RectTransform> worldMapPartyPieceRects = new List<RectTransform>();
        private readonly Dictionary<string, RectTransform> tutorialInscriptionSlotRectByKey = new Dictionary<string, RectTransform>();
        private RectTransform tutorialInscriptionCandidateRect;
        private RectTransform tutorialInscriptionEquipButtonRect;
        private string selectedCharacterDetailInfoKind = string.Empty;
        private string selectedCharacterDetailInfoId = string.Empty;
        private int selectedCharacterDetailSkillIndex = -1;
        private string selectedSkillCultivationCharacterId = string.Empty;
        private int selectedSkillCultivationSlotIndex = -1;
        private string selectedSkillCultivationBookId = string.Empty;
        private string selectedInscriptionBookTab = "Weapon";
        private BagView selectedBagView = BagView.Equipment;
        private InventoryOperationResult pendingInscriptionAnimationResult;
        private bool suppressInscriptionOverwriteWarningThisLogin;
        private string draggingTeamCharacterId;
        private RectTransform teamDragGhost;
        private string pendingDeployCharacterId;
        private string firstFusionMaterialId;
        private string secondFusionMaterialId;
        private RecruitResult lastRecruitResult;
        private string selectedDungeonId = "dungeon_ancient_rock_throne";
        private AdventureView selectedAdventureView = AdventureView.Map;
        private int selectedDungeonStage = 1;
        private DungeonRunResult lastDungeonRunResult;
        private TowerStageRunResult lastTowerStageRunResult;
        private EventRunResult lastEventRunResult;
        private string selectedEventId = string.Empty;
        private readonly List<string> selectedEventTeamCharacterIds = new List<string>();
        private bool eventListTabSelected = true;
        private string selectedTeamPresetId = "team_main";
        private string selectedTeamStandbyCharacterId = string.Empty;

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

            LoadIcons();
            BuildShell();
            RefreshAll();
            ShowLoginScreen();
        }

#if UNITY_EDITOR
        public void EditorShowUiAuditScreen(string screenId)
        {
            if (runtime == null || runtime.State == null)
            {
                return;
            }

            editorUiAuditMode = screenId != "login";
            Debug.Log("SuperTower UI audit screen: " + screenId);
            HideDetailModal();
            loginScreenVisible = false;
            if (loginLayer != null)
            {
                ClearChildren(loginLayer);
                loginLayer.gameObject.SetActive(false);
                ConfigureOverlayLayer(loginLayer, false, false);
            }

            switch (screenId)
            {
                case "login":
                    activePanel = MainPanel.Tower;
                    RefreshAll();
                    ShowLoginScreen();
                    break;
                case "battle":
                    activePanel = MainPanel.Tower;
                    RefreshAll();
                    EnsureTowerAutomationRunning();
                    break;
                case "role":
                    activePanel = MainPanel.Role;
                    RefreshAll();
                    break;
                case "recruit":
                    activePanel = MainPanel.Recruit;
                    RefreshAll();
                    break;
                case "recruit_reveal":
                    activePanel = MainPanel.Recruit;
                    RefreshAll();
                    ShowRecruitResultReveal(runtime.RecruitTen());
                    break;
                case "dungeon":
                    activePanel = MainPanel.Dungeon;
                    selectedAdventureView = AdventureView.Map;
                    RefreshAll();
                    break;
                case "codex":
                    activePanel = MainPanel.Codex;
                    selectedCodexFamilyMode = false;
                    selectedCodexMonsters = false;
                    ResetCodexScrollPosition();
                    RefreshAll();
                    break;
                case "settings":
                    activePanel = MainPanel.Settings;
                    RefreshAll();
                    HideDetailModal();
                    break;
                default:
                    activePanel = MainPanel.Tower;
                    RefreshAll();
                    break;
            }

            if (screenId != "login" && loginLayer != null)
            {
                loginScreenVisible = false;
                ClearChildren(loginLayer);
                loginLayer.gameObject.SetActive(false);
                ConfigureOverlayLayer(loginLayer, false, false);
            }
        }
#endif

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
                icons["settings"] = GameUiSpriteFactory.CreateGearSprite();
            }

            icons["gold"] = GameUiSpriteFactory.CreateCircleSprite(new Color(0.95f, 0.70f, 0.18f, 1f), new Color(0.36f, 0.20f, 0.05f, 1f));
            icons["diamond"] = GameUiSpriteFactory.CreateCircleSprite(new Color(0.36f, 0.88f, 1f, 1f), new Color(0.05f, 0.22f, 0.36f, 1f));
            icons["stat_atk"] = GameUiSpriteFactory.CreateStatIconSprite(true);
            icons["stat_spd"] = GameUiSpriteFactory.CreateStatIconSprite(false);
            icons["stat_hp"] = GameUiSpriteFactory.CreateHealthIconSprite();
            icons["crit"] = GameUiSpriteFactory.CreateCriticalIconSprite();
            icons["quality_n"] = GameUiSpriteFactory.CreateQualityIconSprite("N");
            icons["quality_r"] = GameUiSpriteFactory.CreateQualityIconSprite("R");
            icons["quality_sr"] = GameUiSpriteFactory.CreateQualityIconSprite("SR");
            icons["quality_ssr"] = GameUiSpriteFactory.CreateQualityIconSprite("SSR");
            icons["quality_ur"] = GameUiSpriteFactory.CreateQualityIconSprite("UR");
            icons["quality_le"] = GameUiSpriteFactory.CreateQualityIconSprite("LE");
            icons["quality_sp"] = GameUiSpriteFactory.CreateQualityIconSprite("SP");
            icons["element_water"] = GameUiSpriteFactory.CreateElementIconSprite("Water");
            icons["element_fire"] = GameUiSpriteFactory.CreateElementIconSprite("Fire");
            icons["element_wind"] = GameUiSpriteFactory.CreateElementIconSprite("Wind");
            icons["element_light"] = GameUiSpriteFactory.CreateElementIconSprite("Light");
            icons["element_dark"] = GameUiSpriteFactory.CreateElementIconSprite("Dark");
            AddCurrencyIcons();
            icons["profession_defense"] = GameUiSpriteFactory.CreateProfessionIconSprite("Defense");
            icons["profession_attack"] = GameUiSpriteFactory.CreateProfessionIconSprite("Attack");
            icons["profession_support"] = GameUiSpriteFactory.CreateProfessionIconSprite("Support");
            icons["profession_allround"] = GameUiSpriteFactory.CreateProfessionIconSprite("AllRound");
            AddRoleIcons();
            AddRoleLevelBadgeSprites();
            AddSkillIcons();
            AddInscriptionIcons();
            icons["tower_flag"] = GameUiSpriteFactory.CreateTowerFlagSprite();
            icons["tower_gate"] = GameUiSpriteFactory.CreateTowerGateSprite();
            icons["legion"] = GameUiSpriteFactory.CreateTowerFlagSprite();
            AddPartIcons();
            LoadBattleEffectFrames();
        }

        private void AddCurrencyIcons()
        {
            icons["currency_water_dew"] = GameUiSpriteFactory.CreateElementIconSprite("Water");
            icons["currency_fire_seed"] = GameUiSpriteFactory.CreateElementIconSprite("Fire");
            icons["currency_wind_leaf"] = GameUiSpriteFactory.CreateElementIconSprite("Wind");
            icons["currency_light_sunlight"] = GameUiSpriteFactory.CreateElementIconSprite("Light");
            icons["currency_dark_energy"] = GameUiSpriteFactory.CreateElementIconSprite("Dark");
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

        private Sprite LoadUiSkinSprite(string resourceName, Vector4 border)
        {
            if (string.IsNullOrWhiteSpace(resourceName))
            {
                return null;
            }

            if (uiSkinSprites.TryGetValue(resourceName, out var cached))
            {
                return cached;
            }

            var texture = Resources.Load<Texture2D>("UI/PixelTown/" + resourceName)
                ?? Resources.Load<Texture2D>("UI/Pixel/" + resourceName);
            if (texture == null)
            {
                return null;
            }

            var sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                border);
            uiSkinSprites[resourceName] = sprite;
            return sprite;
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

                icons["role_" + element + "_allround"] = GameUiSpriteFactory.CreateRoleLevelBadgeSprite(
                    element == "fire" ? "Fire" : element == "wind" ? "Wind" : element == "light" ? "Light" : element == "dark" ? "Dark" : "Water",
                    "AllRound");
            }
        }

        private void AddRoleLevelBadgeSprites()
        {
            var elements = new[] { "Water", "Fire", "Wind", "Light", "Dark" };
            var professions = new[] { "Attack", "Defense", "Support", "AllRound" };
            foreach (var element in elements)
            {
                foreach (var profession in professions)
                {
                    roleLevelBadgeSprites[element + "_" + profession] = GameUiSpriteFactory.CreateRoleLevelBadgeSprite(element, profession);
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

                icons[GameUiSpriteFactory.ResolveRuntimeSkillIconKey(skill, false)] = GameUiSpriteFactory.CreateSkillIconSprite(skill, false);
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
            var main = book.QualityId == "UR"
                ? new Color(1f, 0.72f, 0.24f, 1f)
                : book.QualityId == "SSR"
                    ? new Color(0.78f, 0.48f, 1f, 1f)
                    : book.QualityId == "SR"
                        ? new Color(0.35f, 0.72f, 1f, 1f)
                        : new Color(0.45f, 0.86f, 0.52f, 1f);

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

            var pips = book.QualityId == "UR" ? 4 : book.QualityId == "SSR" ? 3 : book.QualityId == "SR" ? 2 : 1;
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
            return GameUiDisplayRules.ElementIconColor(element);
        }

        private static Color QualityIconColor(string quality)
        {
            return GameUiDisplayRules.QualityIconColor(quality);
        }

        private static Color ProfessionIconColor(string profession)
        {
            return GameUiDisplayRules.ProfessionIconColor(profession);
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
            icons["part_" + partId] = GameUiSpriteFactory.CreatePartSprite(shape);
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

            statusRoot = CreatePanel(safe, "TopStatus", HudTrayColor);
            SetLayout(statusRoot, -1f, TopStatusHeight, 1f, 0f);
            BuildStatusBar(statusRoot);

            contentRoot = CreatePanel(safe, "Content", PanelColor);
            SetLayout(contentRoot, -1f, -1f, 1f, 1f);
            var contentLayout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.spacing = 4f;
            contentLayout.childControlHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            navRoot = CreatePanel(root, "BottomNav", NavTrayColor);
            navRoot.anchorMin = new Vector2(0f, 0f);
            navRoot.anchorMax = new Vector2(1f, 0f);
            navRoot.pivot = new Vector2(0.5f, 0f);
            navRoot.offsetMin = new Vector2(ShellHorizontalInset, ShellVerticalInset);
            navRoot.offsetMax = new Vector2(-ShellHorizontalInset, ShellVerticalInset + BottomNavHeight);
            var navLayout = navRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            navLayout.padding = new RectOffset(12, 12, 10, 12);
            navLayout.spacing = 8f;
            navLayout.childControlHeight = true;
            navLayout.childControlWidth = true;
            navLayout.childForceExpandHeight = true;
            navLayout.childForceExpandWidth = true;
            BuildBottomNav();

            territoryGoldClaimRoot = CreateContainer(root, "TerritoryGoldClaimFloatingButton");
            territoryGoldClaimRoot.anchorMin = new Vector2(1f, 0f);
            territoryGoldClaimRoot.anchorMax = new Vector2(1f, 0f);
            territoryGoldClaimRoot.pivot = new Vector2(1f, 0f);
            territoryGoldClaimRoot.anchoredPosition = new Vector2(-ShellHorizontalInset - 12f, ShellVerticalInset + BottomNavHeight + 14f);
            territoryGoldClaimRoot.sizeDelta = new Vector2(188f, 58f);
            BuildTerritoryGoldClaimFloatingButton(territoryGoldClaimRoot);
            UpdateTerritoryGoldClaimVisibility();

            rewardFlightLayer = CreateContainer(root, "RewardFlightLayer");
            Stretch(rewardFlightLayer);
            rewardFlightLayer.gameObject.SetActive(false);

            modalLayer = CreateContainer(root, "ModalLayer");
            Stretch(modalLayer);
            modalLayer.gameObject.SetActive(false);

            narrativeLayer = CreateContainer(root, "NarrativeLayer");
            Stretch(narrativeLayer);

            tutorialLayer = CreateContainer(root, "TutorialLayer");
            Stretch(tutorialLayer);

            loginLayer = CreateContainer(root, "LoginLayer");
            Stretch(loginLayer);

            ConfigureOverlayLayers();
        }

        private void BuildStatusBar(RectTransform parent)
        {
            var layout = parent.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.spacing = 0f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;

            var left = CreateContainer(parent, "StatusLeft");
            SetLayout(left, TopStatusLeftWidth, TopStatusContentHeight, 0f, 0f);
            var leftLayout = left.gameObject.AddComponent<HorizontalLayoutGroup>();
            leftLayout.childAlignment = TextAnchor.MiddleLeft;
            leftLayout.childControlHeight = true;
            leftLayout.childControlWidth = true;
            statusText = AddText(left, "", 30, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
            ApplyUiTextStyle(statusText, UiTextStyle.EmphasisValue, UiTextSurface.Dark);
            statusText.horizontalOverflow = HorizontalWrapMode.Overflow;
            statusText.verticalOverflow = VerticalWrapMode.Truncate;
            statusText.resizeTextForBestFit = true;
            statusText.resizeTextMinSize = 20;
            statusText.resizeTextMaxSize = 30;
            SetLayout(statusText.rectTransform, -1f, 48f, 1f, 0f);

            var center = CreateContainer(parent, "StatusCenter");
            SetLayout(center, -1f, TopStatusContentHeight, 1f, 0f);
            var centerLayout = center.gameObject.AddComponent<HorizontalLayoutGroup>();
            centerLayout.spacing = TopStatusResourceSpacing;
            centerLayout.childAlignment = TextAnchor.MiddleLeft;
            centerLayout.childControlWidth = true;
            centerLayout.childControlHeight = true;
            centerLayout.childForceExpandWidth = false;
            staminaText = BuildStatusResource(center, "stat_spd", TopStatusStaminaWidth, 148f);
            diamondText = BuildStatusResource(center, "diamond", TopStatusDiamondWidth, 88f);
            resourceText = BuildStatusResource(center, "gold", TopStatusGoldWidth, 88f);

            BuildTopStatusOverlayButtons(parent);
        }

        private void BuildTopStatusOverlayButtons(RectTransform parent)
        {
            var settingsButton = CreateSquareIconButton(parent, "settings", activePanel == MainPanel.Settings ? AccentColor : EmptyCardColor, delegate
            {
                ToggleDrawerPanel(MainPanel.Settings);
            });
            var settingsRect = settingsButton.GetComponent<RectTransform>();
            settingsRect.anchorMin = new Vector2(1f, 0.5f);
            settingsRect.anchorMax = new Vector2(1f, 0.5f);
            settingsRect.pivot = new Vector2(1f, 0.5f);
            settingsRect.sizeDelta = new Vector2(TopStatusSettingsButtonSize, TopStatusSettingsButtonSize);
            settingsRect.anchoredPosition = new Vector2(-10f, 0f);
            settingsRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            BuildUnlockAllButton(parent);
        }

        private void BuildTerritoryGoldClaimFloatingButton(RectTransform parent)
        {
            ClearChildren(parent);
            var module = CreatePanel(parent, "TerritoryGoldClaimStatus", AccentColor);
            Stretch(module);
            var moduleImage = module.GetComponent<Image>();
            moduleImage.sprite = GetBattleCardShapeSprite();
            moduleImage.type = Image.Type.Sliced;
            AddCardButton(module, ClaimTerritoryGold);

            territoryGoldClaimText = AddText(module, "鏀惰幏", 28, FontStyle.Bold, new Color(0.12f, 0.075f, 0.030f, 1f), TextAnchor.MiddleCenter);
            ApplyUiTextStyle(territoryGoldClaimText, UiTextStyle.EmphasisValue, UiTextSurface.Light);
            territoryGoldClaimText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Stretch(territoryGoldClaimText.rectTransform);
            SetOffset(territoryGoldClaimText.rectTransform, 8f, 4f, -8f, -8f);
            territoryGoldClaimText.raycastTarget = false;

            var track = CreatePanel(module, "TerritoryGoldStorageTrack", new Color(0.055f, 0.040f, 0.026f, 1f));
            track.anchorMin = new Vector2(0f, 0f);
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.offsetMin = new Vector2(14f, 7f);
            track.offsetMax = new Vector2(-14f, 13f);
            var trackImage = track.GetComponent<Image>();
            if (trackImage != null)
            {
                trackImage.raycastTarget = false;
            }

            territoryGoldProgressFill = CreatePanel(track, "TerritoryGoldStorageFill", new Color(0.92f, 0.68f, 0.24f, 1f));
            territoryGoldProgressFill.anchorMin = Vector2.zero;
            territoryGoldProgressFill.anchorMax = new Vector2(0f, 1f);
            territoryGoldProgressFill.offsetMin = Vector2.zero;
            territoryGoldProgressFill.offsetMax = Vector2.zero;
            var fillImage = territoryGoldProgressFill.GetComponent<Image>();
            if (fillImage != null)
            {
                fillImage.raycastTarget = false;
            }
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

            AddIconImage(group, iconKey, TopStatusResourceIconSize);
            var text = AddText(group, "", 30, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft);
            ApplyUiTextStyle(text, UiTextStyle.StatValue, UiTextSurface.Dark);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = 30;
            SetLayout(text.rectTransform, textWidth, 48f, 0f, 0f);
            return text;
        }

        private void BuildBottomNav()
        {
            ClearChildren(navRoot);

            AddNavButton(MainPanel.Role, "角色", "nav_role");
            AddNavButton(MainPanel.Team, "队伍", "nav_team");
            AddNavButton(MainPanel.Dungeon, Tr("TXT_UI_EVENT"), "nav_explore");
            AddNavButton(MainPanel.Quest, "任务", "nav_quest");
            AddNavButton(MainPanel.Bag, "背包", "nav_bag");
            AddNavButton(MainPanel.Recruit, "招募", "nav_recruit");
        }

        private void AddNavButton(MainPanel panel, string label, string iconKey)
        {
            var isActive = activePanel == panel;
            var button = CreateNavButton(navRoot, label, iconKey, isActive, delegate
            {
                ToggleDrawerPanel(panel);
            });
            var rect = button.GetComponent<RectTransform>();
            rect.name = GetBottomNavButtonRectName(panel);
            SetLayout(rect, -1f, -1f, 1f, 1f);
        }

        private static string GetBottomNavButtonRectName(MainPanel panel)
        {
            return "BottomNav" + panel + "Button";
        }

        private void ToggleDrawerPanel(MainPanel panel)
        {
            if (!IsMainPanelUnlockedByTutorial(panel) || IsTutorialBlockingPanel(panel))
            {
                return;
            }

            CancelDungeonResultCountdown();
            if (panel == MainPanel.Codex && activePanel != MainPanel.Codex)
            {
                ResetCodexScrollPosition();
            }

            activePanel = activePanel == panel ? MainPanel.Tower : panel;
            RequestRefreshAll();
        }

        private bool IsTutorialBlockingPanel(MainPanel panel)
        {
            if (IsTutorialFullyUnlocked()
                || runtime == null
                || runtime.State == null
                || runtime.State.TutorialStep <= 0
                || runtime.State.TutorialStep >= TutorialCompletionStep)
            {
                return false;
            }

            if (IsTutorialStepTemporarilyHidden(runtime.State.TutorialStep))
            {
                return false;
            }

            var requiredPanel = TutorialRequiredPanel(runtime.State.TutorialStep);
            if (requiredPanel.HasValue)
            {
                return panel != requiredPanel.Value;
            }

            return true;
        }

        private bool IsMainPanelUnlockedByTutorial(MainPanel panel)
        {
            if (panel == MainPanel.Tower || panel == MainPanel.Settings)
            {
                return true;
            }

            if (IsTutorialFullyUnlocked() || runtime == null || runtime.State == null)
            {
                return true;
            }

            var step = ResolveTutorialStep();
            if (step <= 0 || step >= TutorialCompletionStep)
            {
                return true;
            }

            switch (panel)
            {
                case MainPanel.Role:
                    return step >= 4;
                case MainPanel.Team:
                    return step >= 26;
                case MainPanel.Dungeon:
                case MainPanel.Quest:
                case MainPanel.Bag:
                case MainPanel.Recruit:
                case MainPanel.Codex:
                    return false;
                default:
                    return false;
            }
        }

        private void RequestRefreshAll()
        {
            if (deferredRefreshCoroutine != null)
            {
                StopCoroutine(deferredRefreshCoroutine);
            }

            deferredRefreshCoroutine = StartCoroutine(RefreshAllNextFrame());
        }

        private void ResetCodexScrollPosition()
        {
            codexListScrollPosition = 1f;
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

#if UNITY_EDITOR
            if (!editorUiAuditMode)
#endif
            {
                ReconnectTutorialAfterInterruption();
            }
            RefreshStatus();
            BuildBottomNav();
            StopFloatingFeedback();
            StopBattleActionGaugeAnimations();
            battleRoundText = null;
            battleSpeedText = null;
            battleStatsTagImage = null;
            nextTowerStageButtonRect = null;
            nextTowerStageHintArrow = null;
            towerPerspectiveArea = null;
            battleAnimationLayer = null;
            battleStatsPanelHost = null;
            planeBattleBackgroundLayers.Clear();
            planeBattleHudRoot = null;
            planeBattleHudText = null;
            planeBattleHudDefaultText = string.Empty;
            topBattleNotice = null;
            battleUnitViews.Clear();
            roleRosterCardByModelId.Clear();
            tutorialInscriptionSlotRectByKey.Clear();
            tutorialInscriptionCandidateRect = null;
            tutorialInscriptionEquipButtonRect = null;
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
                BuildEventPanel(contentRoot);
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
            BuildTutorialOverlay();
            UpdateLoginScreenVisibility();
        }

        private void RefreshStatus()
        {
            var state = runtime.State;
            runtime.RefreshResources();
            statusText.text = string.Format(Tr("TXT_UI_REPUTATION_VALUE"), state.LegionReputation + state.SeasonReputation);
            staminaText.text = state.Stamina + "/" + runtime.GetTowerStaminaMax();
            resourceText.text = GameUiDisplayRules.FormatLargeNumber(state.Gold);
            if (diamondCountAnimationCoroutine == null)
            {
                diamondText.text = GameUiDisplayRules.FormatLargeNumber(state.Diamond);
            }

            if (territoryGoldClaimText != null)
            {
                var pendingGold = runtime.GetPendingTerritoryGold();
                territoryGoldClaimText.text = pendingGold > 0 ? "鏀惰幏 " + GameUiDisplayRules.FormatLargeNumber(pendingGold) : "鏀惰幏";
            }

            if (territoryGoldProgressFill != null)
            {
                territoryGoldProgressFill.anchorMax = new Vector2(runtime.GetTerritoryGoldStorageProgress(), 1f);
            }

            UpdateTerritoryGoldClaimVisibility();
        }

        private void UpdateTerritoryGoldClaimVisibility()
        {
            if (territoryGoldClaimRoot == null)
            {
                return;
            }

            territoryGoldClaimRoot.gameObject.SetActive(false);
        }

        private void ClaimTerritoryGold()
        {
            var gold = runtime.ClaimTerritoryGold();
            AddLog(gold > 0 ? "收获过去时空金币 +" + gold : "暂无可收获金币", false);
            if (gold > 0)
            {
                SaveGameSilently();
            }

            RefreshStatus();
        }

        private void AnimateDiamondHudNumber(int from, int to)
        {
            if (diamondText == null)
            {
                return;
            }

            if (diamondCountAnimationCoroutine != null)
            {
                StopCoroutine(diamondCountAnimationCoroutine);
                diamondCountAnimationCoroutine = null;
            }

            diamondCountAnimationCoroutine = StartCoroutine(AnimateDiamondHudNumberRoutine(from, to));
        }

        private IEnumerator AnimateDiamondHudNumberRoutine(int from, int to)
        {
            if (diamondText == null)
            {
                diamondCountAnimationCoroutine = null;
                yield break;
            }

            var startScale = diamondText.rectTransform.localScale;
            var duration = 0.62f;
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                var value = Mathf.RoundToInt(Mathf.Lerp(from, to, EaseOut(t)));
                diamondText.text = GameUiDisplayRules.FormatLargeNumber(value);
                var pulse = Mathf.Sin(t * Mathf.PI) * 0.14f;
                diamondText.rectTransform.localScale = startScale * (1f + pulse);
                yield return null;
            }

            diamondText.text = GameUiDisplayRules.FormatLargeNumber(to);
            diamondText.rectTransform.localScale = startScale;
            diamondCountAnimationCoroutine = null;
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
            var stage = runtime.GetCurrentAutoTowerStage();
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
            else if (ShouldShowTowerBottomWorldMap())
            {
                var stage = runtime.GetCurrentAutoTowerStage();
                BuildWorldMapModule(battleStatsPanelHost, stage);
            }

            AddMainSectionFrame(module);
        }

        private bool ShouldShowTowerBottomWorldMap()
        {
            return EnableMainWorldMap
                && towerBottomDefaultContent == TowerBottomDefaultContent.WorldMap;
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

                icons[book.IconId] = GameUiSpriteFactory.CreateInscriptionIconSprite(book);
            }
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
            AddSectionHeader(parent, Tr("TXT_UI_BAG_TITLE"), "bag");
            BuildBagPanelContent(parent);
        }

        private void BuildBagPanelContent(RectTransform parent)
        {
            if (selectedBagView == BagView.Currency)
            {
                BuildCurrencyBagPanel(parent);
            }
            else if (selectedBagView == BagView.Other)
            {
                BuildCompactBagEmptyCard(parent, Tr("TXT_UI_BAG_OTHER_EMPTY"), Tr("TXT_UI_BAG_OTHER_EMPTY_HINT"));
            }
            else
            {
                BuildInscriptionBookBagPanel(parent);
            }

            BuildBagTabs(parent);
        }

        private void BuildCurrencyBagPanel(RectTransform parent)
        {
            var panel = CreatePanel(parent, "CurrencyBagPanel", TransparentColor);
            panel.GetComponent<Image>().raycastTarget = false;
            SetLayout(panel, -1f, -1f, 1f, 1f);
            var grid = CreatePanel(panel, "CurrencyBagGrid", new Color(0.045f, 0.033f, 0.022f, 0.88f));
            grid.anchorMin = new Vector2(0.02f, 0.10f);
            grid.anchorMax = new Vector2(0.98f, 0.98f);
            grid.offsetMin = Vector2.zero;
            grid.offsetMax = Vector2.zero;
            var gridImage = grid.GetComponent<Image>();
            gridImage.sprite = GetBattleCardShapeSprite();
            gridImage.type = Image.Type.Sliced;
            gridImage.raycastTarget = false;
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            gridLayout.cellSize = new Vector2(230f, 148f);
            gridLayout.spacing = new Vector2(14f, 14f);
            gridLayout.padding = new RectOffset(18, 18, 18, 18);

            BuildCurrencyBagSlot(grid, Tr("TXT_UI_CURRENCY_DIAMOND"), "diamond", runtime.State.Diamond, AccentColor);
            BuildCurrencyBagSlot(grid, Tr("TXT_UI_CURRENCY_GOLD"), "gold", runtime.State.Gold, new Color(0.94f, 0.62f, 0.16f, 1f));
            foreach (var item in runtime.Store.StackableItemDefinitions)
            {
                if (item != null && item.ItemType == "Currency")
                {
                    BuildCurrencyBagSlot(grid, FormatStackableItemName(item.Id), item.IconId, GetStackableItemCount(item.Id), ElementIconColor(item.Element));
                }
            }
        }

        private void BuildCurrencyBagSlot(RectTransform parent, string label, string iconKey, int count, Color color)
        {
            var slot = CreatePanel(parent, "CurrencyBagSlot", new Color(0.155f, 0.112f, 0.072f, 1f));
            var image = slot.GetComponent<Image>();
            image.sprite = GetBattleCardShapeSprite();
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;
            AddCardButton(slot, delegate { AddLog(label + "：" + GameUiDisplayRules.FormatLargeNumber(count), false); });

            var iconFrame = CreatePanel(slot, "CurrencyIconFrame", color);
            iconFrame.anchorMin = new Vector2(0.08f, 0.34f);
            iconFrame.anchorMax = new Vector2(0.38f, 0.82f);
            iconFrame.offsetMin = Vector2.zero;
            iconFrame.offsetMax = Vector2.zero;
            iconFrame.GetComponent<Image>().raycastTarget = false;
            AddIconImage(iconFrame, iconKey, 56f);

            var nameText = AddStyledText(slot, label, 24, FontStyle.Bold, TextColor, TextAnchor.MiddleLeft, UiTextStyle.Body, UiTextSurface.Dark);
            nameText.rectTransform.anchorMin = new Vector2(0.42f, 0.58f);
            nameText.rectTransform.anchorMax = new Vector2(0.96f, 0.86f);
            nameText.rectTransform.offsetMin = Vector2.zero;
            nameText.rectTransform.offsetMax = Vector2.zero;
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap;

            var countText = AddStyledText(slot, GameUiDisplayRules.FormatLargeNumber(count), 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft, UiTextStyle.EmphasisValue, UiTextSurface.Dark);
            countText.rectTransform.anchorMin = new Vector2(0.42f, 0.22f);
            countText.rectTransform.anchorMax = new Vector2(0.96f, 0.54f);
            countText.rectTransform.offsetMin = Vector2.zero;
            countText.rectTransform.offsetMax = Vector2.zero;
            countText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildBagTabs(RectTransform parent)
        {
            var tabs = CreatePanel(parent, "BagTabs", new Color(0.08f, 0.055f, 0.032f, 0.90f));
            SetLayout(tabs, -1f, 50f, 1f, 0f);
            tabs.anchorMin = new Vector2(0.02f, 0.00f);
            tabs.anchorMax = new Vector2(0.98f, 0.00f);
            tabs.pivot = new Vector2(0.5f, 0f);
            tabs.offsetMin = new Vector2(0f, 8f);
            tabs.offsetMax = new Vector2(0f, 58f);
            var tabsImage = tabs.GetComponent<Image>();
            tabsImage.sprite = GetPixelButtonBodySprite();
            tabsImage.type = Image.Type.Sliced;
            tabsImage.raycastTarget = false;

            var layout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 5, 5);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;

            AddBagTabButton(tabs, BagView.Equipment, Tr("TXT_UI_BAG_TAB_EQUIPMENT"));
            AddBagTabButton(tabs, BagView.Currency, Tr("TXT_UI_BAG_TAB_CURRENCY"));
            AddBagTabButton(tabs, BagView.Other, Tr("TXT_UI_BAG_TAB_OTHER"));
        }

        private void AddBagTabButton(RectTransform parent, BagView view, string label)
        {
            var active = selectedBagView == view;
            var button = CreateCompactTextButton(parent, label, -1f, 40f, active ? AccentColor : CardColor, delegate
            {
                selectedBagView = view;
                RefreshAll();
            });
            SetLayout(button.GetComponent<RectTransform>(), -1f, 40f, 1f, 0f);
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
            return battlePlaybackSpeed >= 2f ? Tr("TXT_BATTLE_SPEED_2") : Tr("TXT_BATTLE_SPEED_1");
        }

        private bool IsBattleStatsUnlocked()
        {
            return IsTutorialActionUnlocked(TutorialActionKind.OpenBattleStats);
        }

        private bool IsBattleSpeedUnlocked()
        {
            return IsTutorialActionUnlocked(TutorialActionKind.UseBattleSpeed);
        }

        private bool IsTutorialActionUnlocked(TutorialActionKind actionKind)
        {
            if (runtime == null || runtime.State == null)
            {
                return false;
            }

            if (runtime.State.TutorialFullyUnlocked)
            {
                return true;
            }

            var firstActionStep = FirstTutorialActionStep(actionKind);
            var currentTutorialStep = Math.Max(runtime.State.TutorialStep, ResolveTutorialStep());
            if (currentTutorialStep < firstActionStep)
            {
                return false;
            }

            return currentTutorialStep > firstActionStep
                || !ShouldWaitForTutorialGate(firstActionStep);
        }

        private int FirstTutorialActionStep(TutorialActionKind actionKind)
        {
            for (var step = 1; step < TutorialCompletionStep; step++)
            {
                if (GetTutorialAction(step).Kind == actionKind)
                {
                    return step;
                }
            }

            return TutorialCompletionStep;
        }

        private void ApplyBattleTagUnlockState()
        {
            if (!IsBattleStatsUnlocked() && battleStatsPanelVisible)
            {
                battleStatsPanelVisible = false;
                SaveBattleStatsTagPreference(false);
                DestroyBattleStatsPanel();
            }

            if (!IsBattleSpeedUnlocked() && battlePlaybackSpeed > 1f)
            {
                battlePlaybackSpeed = 1f;
                SaveBattleSpeedTagPreference(battlePlaybackSpeed);
                if (runtime != null && runtime.State != null)
                {
                    runtime.State.BattlePlaybackSpeed = 1f;
                }
            }
        }

        private void ResetBattleTagStateForNewAccount()
        {
            battleStatsPanelVisible = false;
            battlePlaybackSpeed = 1f;
            selectedBattleDetailUnitId = string.Empty;
            SaveBattleStatsTagPreference(false);
            SaveBattleSpeedTagPreference(1f);
            DestroyBattleStatsPanel();
            if (runtime != null && runtime.State != null)
            {
                runtime.State.BattlePlaybackSpeed = 1f;
            }
        }

        private void DestroyBattleStatsPanel()
        {
            if (battleStatsRenderCoroutine != null)
            {
                StopCoroutine(battleStatsRenderCoroutine);
                battleStatsRenderCoroutine = null;
            }

            if (battleStatsPanel != null)
            {
                Destroy(battleStatsPanel.gameObject);
                battleStatsPanel = null;
            }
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

            ApplyBattleTagUnlockState();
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
            if (!IsBattleStatsUnlocked())
            {
                battleStatsPanelVisible = false;
                SaveBattleStatsTagPreference(false);
                return;
            }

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
                else
                {
                    DestroyBattleStatsPanel();
                }

                return;
            }

            RefreshAll();
        }

        private static float NormalizeBattlePlaybackSpeed(float value)
        {
            return value >= 2f ? 2f : 1f;
        }

        private void ToggleBattlePlaybackSpeed()
        {
            if (!IsBattleSpeedUnlocked())
            {
                battlePlaybackSpeed = 1f;
                SaveBattleSpeedTagPreference(battlePlaybackSpeed);
                if (runtime != null && runtime.State != null)
                {
                    runtime.State.BattlePlaybackSpeed = 1f;
                }

                if (battleSpeedText != null)
                {
                    battleSpeedText.text = GetBattleSpeedLabel();
                }

                return;
            }

            battlePlaybackSpeed = battlePlaybackSpeed >= 2f ? 1f : 2f;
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
            if (stage == null)
            {
                return 100;
            }

            var required = Math.Max(1, TowerStageRoute.GetSubStageCount(stage.StageId));
            return Mathf.Clamp(Mathf.FloorToInt(state.StageProgress * 100f / required), 0, 100);
        }

        private Color QualityColor(string qualityId)
        {
            switch (qualityId)
            {
                case "R":
                    return new Color(0.45f, 0.86f, 0.52f, 1f);
                case "SR":
                    return new Color(0.24f, 0.56f, 0.96f, 1f);
                case "SSR":
                    return new Color(0.62f, 0.32f, 0.96f, 1f);
                case "UR":
                    return new Color(0.96f, 0.56f, 0.18f, 1f);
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
                Def = 0,
                Spd = finalStats.Spd,
                Element = ResolveCharacterElement(character),
                Profession = ResolveCharacterProfession(character),
                ModelId = character.ModelId,
                PortraitId = ResolveCharacterPortraitId(character),
            };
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

            OpenModalLayer();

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
            var image = AddImage(buttonObject, color);
            ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(color), PixelButtonSurface.Navigation);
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
            ApplyButtonTextFit(text, 28, 14);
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
            CreateTextButton(header, "关", 58f, 58f, AccentColor, closeAction ?? new UnityEngine.Events.UnityAction(HideDetailModal));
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
                if (!BuildSpriteBattlePawn(pawn, unit, 560f, 0f, false))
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
            var defaultDescription = skillIds.Count > 0 ? GetSkillDescription(skillIds[0], innateSkillIds.Contains(skillIds[0]), CharacterSkillService.GetEffectiveSkillLevel(character, skillIds[0])) : "暂无技能";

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
                    BuildSkillIconCard(grid, skillIds[index], description, innateSkillIds.Contains(skillIds[index]), CharacterSkillService.GetEffectiveSkillLevel(character, skillIds[index]));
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
            BuildInfoTableRow(table, "属性", ElementDisplayName(ResolveCharacterElement(character)));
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
                    var seasonPrestige = FamilyPrestigeService.GetSeasonPrestige(runtime.State, familyId);
                    BuildInfoTableRow(table, "瀹舵棌涔嬪姏", prestigeLevel >= FamilyPrestigeService.MaxLevel ? "Max" : "Lv." + prestigeLevel);
                    BuildInfoTableRow(table, "璧涘瀹舵棌涔嬪姏", seasonPrestige.ToString());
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
                ? GameUiDisplayRules.FormatLargeNumber(finalValue) + " <color=#66E36A>+" + GameUiDisplayRules.FormatLargeNumber(bonus) + "</color>"
                : GameUiDisplayRules.FormatLargeNumber(finalValue);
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
                return string.Format(Tr("TXT_UI_CHARACTER_LEVEL_CAP"), cap);
            }

            var cost = runtime.Training.GetUpgradeGoldCost(character.Level);
            var materialId = runtime.Training.GetElementMaterialItemId(character.Element);
            var materialCost = runtime.Training.GetUpgradeMaterialCost(character.Level);
            return string.Format(Tr("TXT_UI_CHARACTER_UPGRADE_COST"), cost, FormatStackableItemName(materialId), materialCost);
        }

        private string GetResetTrainingButtonLabel(CharacterInstance character)
        {
            var refund = runtime.Training.GetResetGoldRefund(character.Level);
            return character.Level <= 1 ? "重置" : "重置+" + refund;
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
            AddLog("升级 Lv." + result.NewLevel + " 金币 " + result.GoldCost, false);
            MarkRoleLevelFeedback(character.InstanceId, result.NewLevel);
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
            AddLog("重置到 Lv.1 返还金币 " + result.GoldRefund, false);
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
            BuildStatLine(cell, "初始", baseValue, MutedTextColor);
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

            var stage = runtime.GetCurrentAutoTowerStage();
            OpenModalLayer();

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
            CreateTextButton(header, "关", 58f, 58f, AccentColor, HideDetailModal);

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
            AddText(block, label + " 路 " + title, 28, FontStyle.Bold, AccentColor, TextAnchor.MiddleLeft);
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
            ConfigureOverlayLayer(narrativeLayer, false, false);
            RefreshOverlayLayerOrder();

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

        private string Tr(string textId, params object[] args)
        {
            if (runtime == null || runtime.Language == null)
            {
                throw new InvalidOperationException("Language service is not initialized.");
            }

            return runtime.Language.Get(textId, args);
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
            var image = AddImage(buttonObject, color);
            ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(color), PixelButtonSurface.Icon);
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

        private Button CreateNavButton(RectTransform parent, string label, string iconKey, bool isActive, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "NavButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, -1f, -1f, 1f, 1f);
            var image = AddImage(buttonObject, isActive ? AccentColor : CardColor);
            ApplyPixelButtonSkin(buttonRect, image, isActive ? PixelButtonStyle.Primary : PixelButtonStyle.Secondary, PixelButtonSurface.Navigation);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 8, 8);
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;

            var icon = AddIconImage(buttonRect, iconKey, 72f, 72f);
            if (icon != null)
            {
                icon.preserveAspect = true;
            }

            if (isActive)
            {
                AddNavSelectionLight(buttonRect);
            }

            return button;
        }

        private void AddNavSelectionLight(RectTransform buttonRect)
        {
            var light = CreatePanel(buttonRect, "NavSelectionLight", TransparentColor);
            light.anchorMin = new Vector2(0.18f, 0f);
            light.anchorMax = new Vector2(0.82f, 0f);
            light.pivot = new Vector2(0.5f, 0f);
            light.anchoredPosition = new Vector2(0f, 8f);
            light.sizeDelta = new Vector2(0f, 8f);
            var layout = light.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            var image = light.GetComponent<Image>();
            image.sprite = LoadUiSkinSprite("ui_selection_bottom_light", new Vector4(16f, 6f, 16f, 6f))
                ?? GetPixelButtonBodySprite(PixelButtonStyle.Primary);
            image.type = Image.Type.Sliced;
            image.color = new Color(1f, 0.91f, 0.54f, 0.86f);
            image.raycastTarget = false;
            light.SetAsFirstSibling();
        }

        private Button CreateSquareIconButton(RectTransform parent, string iconKey, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(iconKey + "IconButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, 60f, 60f, 0f, 0f);
            var image = AddImage(buttonObject, color);
            ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(color), PixelButtonSurface.Icon);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);

            var layout = buttonObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            AddIconImage(buttonRect, iconKey, 36f);
            return button;
        }

        private Button CreateTextButton(RectTransform parent, string label, float width, float height, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, width, height, 0f, 0f);
            var image = AddImage(buttonObject, color);
            ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(color), PixelButtonSurface.Standard);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);
            var text = AddStyledText(buttonRect, label, 22, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Button);
            ApplyButtonTextFit(text, 22, 14);
            return button;
        }

        private Button CreateCompactTextButton(RectTransform parent, string label, float width, float height, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            SetLayout(buttonRect, width, height, 0f, 0f);
            var image = AddImage(buttonObject, color);
            ApplyPixelButtonSkin(buttonRect, image, ResolvePixelButtonStyle(color), PixelButtonSurface.Standard);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            AddButtonClick(button, onClick);
            var text = AddStyledText(buttonRect, label, 18, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter, UiTextStyle.Button, UiTextSurface.Button);
            ApplyButtonTextFit(text, 18, 12);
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

        private void ApplyPixelButtonSkin(RectTransform buttonRect, Image image, PixelButtonStyle style)
        {
            ApplyPixelButtonSkin(buttonRect, image, style, PixelButtonSurface.Standard);
        }

        private void ApplyPixelButtonSkin(RectTransform buttonRect, Image image, PixelButtonStyle style, PixelButtonSurface surface)
        {
            if (buttonRect == null || image == null)
            {
                return;
            }

            var palette = ResolvePixelButtonPalette(style);
            var usesGeneratedSkin = LoadUiSkinSprite(ResolvePixelButtonSkinName(style), new Vector4(34f, 34f, 28f, 28f)) != null;
            image.sprite = GetPixelButtonBodySprite(style);
            image.type = Image.Type.Sliced;
            image.color = usesGeneratedSkin ? Color.white : palette.Body;
            if (buttonRect.Find("PixelButtonTopSheen") != null)
            {
                return;
            }

            if (usesGeneratedSkin)
            {
                return;
            }

            var top = CreateButtonSkinLayer(buttonRect, "PixelButtonTopSheen", palette.TopSheen);
            top.anchorMin = new Vector2(0f, 0.58f);
            top.anchorMax = new Vector2(1f, 1f);
            top.offsetMin = new Vector2(surface == PixelButtonSurface.Icon ? 5f : 7f, 0f);
            top.offsetMax = new Vector2(surface == PixelButtonSurface.Icon ? -5f : -7f, surface == PixelButtonSurface.Navigation ? -10f : -6f);

            var bottom = CreateButtonSkinLayer(buttonRect, "PixelButtonBottomShade", palette.BottomShade);
            bottom.anchorMin = Vector2.zero;
            bottom.anchorMax = new Vector2(1f, 0.42f);
            bottom.offsetMin = new Vector2(surface == PixelButtonSurface.Icon ? 5f : 7f, surface == PixelButtonSurface.Navigation ? 8f : 6f);
            bottom.offsetMax = new Vector2(surface == PixelButtonSurface.Icon ? -5f : -7f, 0f);

            var shadow = buttonRect.gameObject.GetComponent<Outline>();
            if (shadow == null)
            {
                shadow = buttonRect.gameObject.AddComponent<Outline>();
            }

            shadow.effectColor = palette.DropShadow;
            shadow.effectDistance = surface == PixelButtonSurface.Standard
                ? new Vector2(1.1f, -1.4f)
                : new Vector2(0.8f, -1.2f);

            bottom.SetAsFirstSibling();
            top.SetAsFirstSibling();
        }

        private static void ApplyButtonTextFit(Text text, int maxSize, int minSize)
        {
            if (text == null)
            {
                return;
            }

            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = maxSize;
            text.resizeTextMinSize = minSize;
        }

        private RectTransform CreateButtonSkinLayer(RectTransform parent, string name, Color color)
        {
            var layer = CreatePanel(parent, name, color);
            var layout = layer.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var image = layer.GetComponent<Image>();
            image.raycastTarget = false;
            image.sprite = GetPixelButtonBodySprite();
            image.type = Image.Type.Sliced;
            return layer;
        }

        private static string ResolvePixelButtonSkinName(PixelButtonStyle style)
        {
            switch (style)
            {
                case PixelButtonStyle.Primary:
                    return "ui_button_primary";
                case PixelButtonStyle.Disabled:
                    return "ui_button_disabled";
                case PixelButtonStyle.Danger:
                    return "ui_button_danger";
                default:
                    return "ui_button_secondary";
            }
        }

        private PixelButtonStyle ResolvePixelButtonStyle(Color color)
        {
            if (ColorsApproximatelyEqual(color, AccentColor))
            {
                return PixelButtonStyle.Primary;
            }

            if (ColorsApproximatelyEqual(color, EmptyCardColor) || color.a < 0.55f)
            {
                return PixelButtonStyle.Disabled;
            }

            if (color.r > 0.45f && color.g < 0.22f && color.b < 0.18f)
            {
                return PixelButtonStyle.Danger;
            }

            return PixelButtonStyle.Secondary;
        }

        private static bool ColorsApproximatelyEqual(Color left, Color right)
        {
            return Mathf.Abs(left.r - right.r) < 0.035f
                && Mathf.Abs(left.g - right.g) < 0.035f
                && Mathf.Abs(left.b - right.b) < 0.035f
                && Mathf.Abs(left.a - right.a) < 0.08f;
        }

        private static PixelButtonPalette ResolvePixelButtonPalette(PixelButtonStyle style)
        {
            switch (style)
            {
                case PixelButtonStyle.Primary:
                    return new PixelButtonPalette
                    {
                        Body = new Color(0.68f, 0.34f, 0.12f, 1f),
                        TopSheen = new Color(1f, 0.78f, 0.30f, 0.34f),
                        BottomShade = new Color(0.20f, 0.10f, 0.045f, 0.42f),
                        Border = new Color(1f, 0.77f, 0.30f, 0.98f),
                        InnerRim = new Color(0.16f, 0.075f, 0.03f, 0.72f),
                        DropShadow = new Color(0.055f, 0.032f, 0.018f, 0.95f),
                    };
                case PixelButtonStyle.Disabled:
                    return new PixelButtonPalette
                    {
                        Body = new Color(0.20f, 0.145f, 0.09f, 0.86f),
                        TopSheen = new Color(0.64f, 0.48f, 0.30f, 0.14f),
                        BottomShade = new Color(0.045f, 0.032f, 0.022f, 0.50f),
                        Border = new Color(0.45f, 0.34f, 0.20f, 0.82f),
                        InnerRim = new Color(0.06f, 0.045f, 0.03f, 0.70f),
                        DropShadow = new Color(0.02f, 0.014f, 0.01f, 0.78f),
                    };
                case PixelButtonStyle.Danger:
                    return new PixelButtonPalette
                    {
                        Body = new Color(0.58f, 0.16f, 0.09f, 1f),
                        TopSheen = new Color(1f, 0.54f, 0.30f, 0.26f),
                        BottomShade = new Color(0.12f, 0.028f, 0.018f, 0.48f),
                        Border = new Color(0.95f, 0.54f, 0.24f, 0.95f),
                        InnerRim = new Color(0.12f, 0.028f, 0.018f, 0.72f),
                        DropShadow = new Color(0.045f, 0.014f, 0.008f, 0.92f),
                    };
                default:
                    return new PixelButtonPalette
                    {
                        Body = new Color(0.31f, 0.19f, 0.095f, 0.98f),
                        TopSheen = new Color(0.95f, 0.66f, 0.30f, 0.18f),
                        BottomShade = new Color(0.07f, 0.045f, 0.026f, 0.48f),
                        Border = new Color(0.77f, 0.52f, 0.25f, 0.92f),
                        InnerRim = new Color(0.08f, 0.052f, 0.03f, 0.72f),
                        DropShadow = new Color(0.025f, 0.016f, 0.010f, 0.90f),
                    };
            }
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
                PlayButtonPressFeedback(button);
                if (onClick != null)
                {
                    onClick.Invoke();
                }
            });
        }

        private void PlayButtonPressFeedback(Button button)
        {
            if (button == null)
            {
                return;
            }

            var rect = button.GetComponent<RectTransform>();
            if (rect == null)
            {
                return;
            }

            StartCoroutine(ButtonPressFeedback(rect));
        }

        private void MarkRoleLevelFeedback(string characterId, int level)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                return;
            }

            pendingRoleLevelFeedbackCharacterId = characterId;
            pendingRoleLevelFeedbackLevel = level;
        }

        private IEnumerator ButtonPressFeedback(RectTransform rect)
        {
            if (rect == null)
            {
                yield break;
            }

            var startScale = rect.localScale;
            rect.localScale = startScale * 0.94f;
            yield return null;
            if (rect != null)
            {
                rect.localScale = startScale * 1.03f;
            }

            yield return null;
            if (rect != null)
            {
                rect.localScale = startScale;
            }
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

            if (image != null)
            {
                image.raycastTarget = false;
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
            text.raycastTarget = false;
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
            text.raycastTarget = false;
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
            text.raycastTarget = false;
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

        private bool IsTutorialOverlayActive()
        {
            return tutorialLayer != null
                && tutorialLayer.gameObject.activeInHierarchy
                && tutorialLayer.childCount > 0;
        }

        private bool TickBattleTimer(float deltaSeconds)
        {
            if (!battlePlaying || battlePreparing || battleTimeLimitReached)
            {
                return battleTimeLimitReached;
            }

            if (IsTutorialOverlayActive())
            {
                return false;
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

        private void EnsureTowerStageTimer()
        {
            if (runtime == null || runtime.State == null)
            {
                return;
            }

            var stageId = runtime.State.CurrentStage;
            if (towerStageTimerActive && towerStageTimerStageId == stageId && battleTimerRemaining > 0f)
            {
                return;
            }

            towerStageTimerActive = true;
            towerStageTimerStageId = stageId;
            battleTimeLimitReached = false;
            battleTimerRemaining = BattleTimeLimitSeconds;
        }

        private void ClearTowerStageTimer()
        {
            towerStageTimerActive = false;
            towerStageTimerStageId = 0;
            battleTimeLimitReached = false;
            battleTimerRemaining = 0f;
        }

        private float GetBattlePlaybackDelta(float deltaSeconds)
        {
            if (IsTutorialOverlayActive())
            {
                return 0f;
            }

            return Mathf.Max(0f, deltaSeconds) * BattleBaseAnimationSpeed * GetBattlePlaybackSpeed();
        }

        private float GetBattleTimerDelta(float deltaSeconds)
        {
            if (IsTutorialOverlayActive())
            {
                return 0f;
            }

            return Mathf.Max(0f, deltaSeconds) * GetBattlePlaybackSpeed();
        }

        private float GetBattlePlaybackSpeed()
        {
            return battlePlaybackSpeed >= 2f ? 1.5f : 1f;
        }

        private float GetNonBattlePlaybackSpeed()
        {
            return battlePlaybackSpeed >= 2f ? 1.5f : 1f;
        }

        private float GetTowerPlaybackDelta(float deltaSeconds)
        {
            return Mathf.Max(0f, deltaSeconds) * GetNonBattlePlaybackSpeed();
        }

        private float GetScaledTowerWaitSeconds(float seconds)
        {
            return Mathf.Max(0.01f, Mathf.Max(0f, seconds) / GetNonBattlePlaybackSpeed());
        }

        private void StartAutomaticTowerRun()
        {
            if (runtime == null || runtime.State == null || dungeonBattlePlaying || loginScreenVisible)
            {
                return;
            }

            autoMonsterRunning = true;
            EnsureBattleDriver();
        }

        public void EnsureTowerAutomationRunning()
        {
            if (runtime == null
                || runtime.State == null
                || dungeonBattlePlaying
                || loginScreenVisible
                || battlePlaying
                || activeBattle != null)
            {
                return;
            }

            if (!autoMonsterRunning)
            {
                StartAutomaticTowerRun();
                return;
            }

            EnsureBattleDriver();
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
                    while (autoMonsterRunning && IsTutorialOverlayActive())
                    {
                        yield return null;
                    }

                    if (!autoMonsterRunning)
                    {
                        break;
                    }

                    if (ShouldAutoChallengeBoss())
                    {
                        pendingMonsterTravel = false;
                        AddLog("进度已满，自动挑战首领", false);
                        yield return PlayBattle(true);
                        if (!lastBattlePlayerWon)
                        {
                            AddLog("小关胜利，准备下一小关", false);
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

        private bool ShouldAutoChallengeBoss()
        {
            if (runtime == null || runtime.State == null)
            {
                return false;
            }

            if (runtime.CanChallengeBoss())
            {
                return true;
            }

            if (runtime.State.TowerNextStageReady)
            {
                return false;
            }

            var subStageCount = TowerStageRoute.GetSubStageCount(runtime.State.CurrentStage);
            return runtime.State.StageProgress >= Math.Max(0, subStageCount - 1);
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
            towerBottomDefaultContent = EnableMainWorldMap
                ? TowerBottomDefaultContent.WorldMap
                : TowerBottomDefaultContent.Empty;
            ClearPersistentCorpseLootDrops();
            CaptureBattleHpSnapshot(run.Battle);
            ResetBattleRuntimeStats(run.Battle);
            bossBattleActive = boss;
            battlePlaying = true;
            battlePreparing = true;
            battleInterrupted = false;
            EnsureTowerStageTimer();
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
            }

            if (rewards != null && rewards.PermanentReputation + rewards.SeasonReputation > 0)
            {
                yield return AnimateReputationRewardIntoHud();
                RefreshStatus();
                BuildTutorialOverlay();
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
            if (timedOut || !lastBattlePlayerWon || wasBossBattle)
            {
                ClearTowerStageTimer();
            }
            else
            {
                battleTimeLimitReached = false;
            }

            displayRound = 0;
            var canShowTowerTravel = lastBattlePlayerWon
                && !wasBossBattle
                && activePanel == MainPanel.Tower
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

        private void Update()
        {
            UpdateNextTowerStageHintTimer();
            UpdateDungeonResultCountdown();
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
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Truncate;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 20;
                text.resizeTextMaxSize = 27;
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
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Truncate;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 18;
                text.resizeTextMaxSize = 25;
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
                BuildHudRewardIcon(parent, "gold", AccentColor, GameUiDisplayRules.FormatLargeNumber(rewards.Gold));
            }

            if (rewards.Diamond > 0)
            {
                BuildHudRewardIcon(parent, "diamond", new Color(0.36f, 0.88f, 1f, 1f), GameUiDisplayRules.FormatLargeNumber(rewards.Diamond));
            }

            var reputation = rewards.PermanentReputation + rewards.SeasonReputation;
            if (reputation > 0)
            {
                BuildHudRewardIcon(parent, "fusion", PurpleColor, GameUiDisplayRules.FormatLargeNumber(reputation));
            }

            foreach (var character in rewards.Characters)
            {
                BuildHudRewardIcon(parent, "team", ElementIconColor(character.Element), "1");
            }

            foreach (var prestige in rewards.FamilyPrestiges)
            {
                if (prestige != null && (prestige.Amount > 0 || prestige.SeasonAmount > 0))
                {
                    BuildHudRewardIcon(parent, "fusion", PurpleColor, prestige.Amount + "/" + prestige.SeasonAmount);
                }
            }

            foreach (var reward in rewards.Inscriptions)
            {
                if (reward != null && reward.Inscription != null)
                {
                    BuildHudRewardIcon(parent, ResolveInscriptionBookIconKey(reward.Inscription), QualityColor(reward.Inscription.QualityId), "1");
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
                || rewards.PermanentReputation > 0
                || rewards.SeasonReputation > 0
                || rewards.Characters.Count > 0
                || rewards.FamilyPrestiges.Count > 0
                || rewards.Inscriptions.Count > 0;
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
                routines.Add(StartCoroutine(ShowTemporaryChatterBubble(player.Root, PickBattleChatterLine(player), 2f)));
            }

            if (enemy != null && enemy.Root != null)
            {
                routines.Add(StartCoroutine(ShowTemporaryChatterBubble(enemy.Root, PickBattleChatterLine(enemy), 2f)));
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
                chatter = StartCoroutine(ShowTemporaryChatterBubble(player.Root, PickBattleChatterLine(player), duration));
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

        private string PickBattleChatterLine(BattleUnitView speaker)
        {
            var character = speaker == null ? null : FindBattleUnit(speaker.UnitId, speaker.Side);
            var familyKey = BattleChatterFamilyKey(character == null ? string.Empty : character.ModelId);
            if (string.IsNullOrWhiteSpace(familyKey))
            {
                return string.Empty;
            }

            var index = UnityEngine.Random.Range(1, FamilyBattleChatterLineCount + 1);
            return Tr("TXT_FAMILY_BATTLE_CHAT_" + familyKey.ToUpperInvariant() + "_" + index);
        }

        private static string BattleChatterFamilyKey(string modelId)
        {
            var value = string.IsNullOrWhiteSpace(modelId) ? string.Empty : modelId.Trim();
            const string prefix = "char_sw_";
            if (value.StartsWith(prefix, StringComparison.Ordinal))
            {
                value = value.Substring(prefix.Length);
            }

            foreach (var elementPrefix in new[] { "water_", "fire_", "wind_", "light_", "dark_" })
            {
                if (value.StartsWith(elementPrefix, StringComparison.Ordinal))
                {
                    value = value.Substring(elementPrefix.Length);
                    break;
                }
            }

            if (value == "boomerang_sabrina" || value == "boomerang_shaina")
            {
                return "boomerang";
            }

            if (value == "chakram_talia")
            {
                return "chakram";
            }

            if (value == "martialcat_naomi")
            {
                return "martialcat";
            }

            if (value == "mysticwitch_megan")
            {
                return "mysticwitch";
            }

            return value;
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
            var shouldRun = activePanel == MainPanel.Tower && activeBattle == null && !battlePlaying && !autoMonsterRunning && !loginScreenVisible && runtime != null && runtime.State != null;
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
            while (activePanel == MainPanel.Tower && activeBattle == null && !battlePlaying && !autoMonsterRunning && !loginScreenVisible)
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

        private IEnumerator AnimateReputationRewardIntoHud()
        {
            if (rewardFlightLayer == null || statusText == null)
            {
                yield break;
            }

            ClearChildren(rewardFlightLayer);
            SetRewardFlightLayerVisible(true);
            var source = CreateContainer(rewardFlightLayer, "ReputationRewardSource");
            source.anchorMin = new Vector2(0.5f, 0.5f);
            source.anchorMax = new Vector2(0.5f, 0.5f);
            source.pivot = new Vector2(0.5f, 0.5f);
            source.sizeDelta = new Vector2(72f, 72f);
            source.anchoredPosition = new Vector2(0f, -40f);

            var flight = new RewardFlightSource
            {
                Source = source,
                Target = statusText.rectTransform,
                IconKey = "fusion",
                Color = PurpleColor,
            };

            yield return AnimateSettlementRewards(new List<RewardFlightSource> { flight }, rewardFlightLayer);
            yield return PulseLegionReputationText();
            ClearChildren(rewardFlightLayer);
            SetRewardFlightLayerVisible(false);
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

            if (target == RewardFlightTarget.Diamond && diamondText != null)
            {
                return diamondText.rectTransform;
            }

            if (target == RewardFlightTarget.LegionReputation && statusText != null)
            {
                return statusText.rectTransform;
            }

            return navRoot;
        }

        private IEnumerator PulseLegionReputationText()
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
                activePanel = MainPanel.Tower;
                RefreshAll();
                ShowLoginScreen();
            }
        }

        private void ResetAccount()
        {
            StopBattlePlayback();
            StopAutomaticTowerRun();
            var delete = runtime.DeleteSave();
            runtime.StartNewGame();
            ResetBattleTagStateForNewAccount();
            var save = runtime.SaveGame();
            if (!delete.Success)
            {
                AddLog("重置完成，旧存档删除失败：" + delete.Reason);
            }
            else
            {
                AddLog(save.Success ? "Account reset" : "Account reset, save failed: " + save.Reason);
            }

            activePanel = MainPanel.Tower;
            RefreshAll();
            ShowLoginScreen();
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
            ClearTowerStageTimer();
            pendingMonsterTravel = false;
            activeBattle = null;
            if (towerAdvanceCoroutine != null)
            {
                StopCoroutine(towerAdvanceCoroutine);
                towerAdvanceCoroutine = null;
            }
            if (worldMapMoveCoroutine != null)
            {
                StopCoroutine(worldMapMoveCoroutine);
                worldMapMoveCoroutine = null;
            }
            if (worldMapTowerCoroutine != null)
            {
                StopCoroutine(worldMapTowerCoroutine);
                worldMapTowerCoroutine = null;
            }
            displayRound = 0;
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

        private void StopAutomaticTowerRun()
        {
            autoMonsterRunning = false;
            StopIdleChatterLoop();
            if (worldMapMoveCoroutine != null)
            {
                StopCoroutine(worldMapMoveCoroutine);
                worldMapMoveCoroutine = null;
            }
            if (worldMapTowerCoroutine != null)
            {
                StopCoroutine(worldMapTowerCoroutine);
                worldMapTowerCoroutine = null;
            }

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
                AddLog(title + "閺冪姷绮ㄩ弸?", refresh);
                return;
            }

            var text = new StringBuilder();
            text.Append(title).Append(" ").Append(run.Battle.Status).Append(" R").Append(run.Battle.Rounds);
            if (run.Rewards != null)
            {
                text.Append(" 金").Append(run.Rewards.Gold)
                    .Append(" 钻").Append(run.Rewards.Diamond)
                    .Append(" 人").Append(run.Rewards.Characters.Count);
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

            return prefix + "路" + name;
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
                    && CharacterSkillService.GetEffectiveSkillLevel(character, skillId) > 0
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
                    0f,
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
                    0f,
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
            if (RuntimeGameRules.IsKnownProfession(profession))
            {
                return profession;
            }

            throw new InvalidOperationException("Invalid profession: " + profession);
        }

        private static string ElementIconKey(string element)
        {
            return GameUiDisplayRules.ElementIconKey(element);
        }

        private static string QualityIconKey(string quality)
        {
            return GameUiDisplayRules.QualityIconKey(quality);
        }

        private static string ProfessionIconKey(string profession)
        {
            return GameUiDisplayRules.ProfessionIconKey(profession);
        }

        private static string RoleIconKey(string element, string profession)
        {
            return GameUiDisplayRules.RoleIconKey(element, profession);
        }

        private static string RoleElementKey(string element)
        {
            return GameUiDisplayRules.RoleElementKey(element);
        }

        private static string RoleProfessionKey(string profession)
        {
            return GameUiDisplayRules.RoleProfessionKey(profession);
        }

        private static string ElementDisplayName(string element)
        {
            return GameUiDisplayRules.ElementDisplayName(element);
        }

        private static string ProfessionDisplayName(string profession)
        {
            return GameUiDisplayRules.ProfessionDisplayName(profession);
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
            return GameUiDisplayRules.ProfessionTagText(profession);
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

            return IsMonsterCharacter(character) ? "鎬墿" : "灏忎汉";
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
            return GameUiTextRules.ToRomanSkillLevel(level);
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

        private string ResolveInscriptionIconKey(string inscriptionId)
        {
            if (runtime != null
                && runtime.State != null
                && runtime.State.Inscriptions != null)
            {
                foreach (var inscription in runtime.State.Inscriptions)
                {
                    if (inscription != null && inscription.InstanceId == inscriptionId)
                    {
                        return ResolveInscriptionTemplateIconKey(inscription.TemplateId);
                    }
                }
            }

            return ResolveInscriptionTemplateIconKey(inscriptionId);
        }

        private string ResolveInscriptionTemplateIconKey(string templateId)
        {
            if (runtime != null
                && runtime.Store != null
                && runtime.Store.InscriptionBookById.TryGetValue(templateId, out var book)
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
                    builder.Append(" <color=#AFA38B>鏈В閿?/color>");
                }
                else
                {
                    builder.Append(" Lv.");
                    builder.Append(previewLevel);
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
                if (!string.IsNullOrWhiteSpace(desc))
                {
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

            // 替换占位符为当前等级的实际数值。
            result = ReplaceSkillDescriptionPlaceholders(result, skill, skillLevel);

            var clauses = result.Trim().TrimEnd('。').Split(new[] { '，', '；' }, StringSplitOptions.RemoveEmptyEntries);
            var kept = new List<string>();
            foreach (var rawClause in clauses)
            {
                var clause = rawClause.Trim();
                if (string.IsNullOrWhiteSpace(clause)
                    || ContainsLockedSkillEffectName(clause, skill, skillLevel)
                    || IsDuplicateSkillBlockClause(clause, skill)
                    || IsDuplicateStructuredSkillClause(clause, skill)
                    || IsEffectApplicationClause(clause, skill))
                {
                    continue;
                }

                kept.Add(clause);
            }

            return kept.Count == 0 ? string.Empty : string.Join("，", kept) + "。";
        }

        private bool IsDuplicateSkillBlockClause(string clause, SkillRecord skill)
        {
            if (string.IsNullOrWhiteSpace(clause) || skill == null || string.IsNullOrWhiteSpace(skill.EffectIds))
            {
                return false;
            }

            var hasSkillBlock = false;
            foreach (var rawEffectId in runtime.Store.SplitIds(skill.EffectIds))
            {
                if (NormalizeSkillEffectId(rawEffectId) == "effect_skill_block_1")
                {
                    hasSkillBlock = true;
                    break;
                }
            }

            if (!hasSkillBlock)
            {
                return false;
            }

            var normalized = GameUiTextRules.StripRichText(clause).Replace(" ", string.Empty);
            return normalized.Contains("附加禁技")
                || normalized.Contains("施加禁技")
                || normalized.Contains("造成禁技")
                || normalized == "守护";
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

            if (normalized.Contains("追加攻击") || normalized.Contains("协力攻击"))
            {
                return false;
            }

            return normalized.Contains("命中")
                || normalized.Contains("施加")
                || normalized.Contains("眩晕")
                || normalized.Contains("睡眠")
                || normalized.Contains("减少")
                || normalized.Contains("清除")
                || normalized.Contains("弱攻")
                || normalized.Contains("易伤")
                || normalized.Contains("禁疗")
                || normalized.Contains("阻止强化")
                || normalized.Contains("击退")
                || normalized.Contains("行动条")
                || normalized.Contains("驱散");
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
                    || clause.Contains("弱攻")
                    || clause.Contains("易伤"))
                && clause.Contains("减益"))
            {
                return true;
            }

            if (SkillHasDispelBuffEffect(skill)
                && (clause.Contains("易伤")
                    || clause.Contains("弱攻")
                    || clause.Contains("清除"))
                && (clause.Contains("澧炵泭") || clause.Contains("寮哄寲")))
            {
                return true;
            }

            if (SkillHasActionGaugeEffect(skill)
                && (clause.Contains("行动条")
                    || clause.Contains("琛屽姩鎻愬墠")
                    || clause.Contains("行动延后")
                    || clause.Contains("阻止强化")
                    || clause.Contains("击退")
                    || clause.Contains("驱散")))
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
        /// 替换技能描述中的占位符为实际数值。
        /// </summary>
        private string ReplaceSkillDescriptionPlaceholders(string desc, SkillRecord skill, int skillLevel)
        {
            if (string.IsNullOrWhiteSpace(desc) || skill == null)
            {
                return desc ?? string.Empty;
            }

            var result = desc;

            // {Power} - 威力百分比，取当前技能等级的有效数值。
            if (result.Contains("{Power}"))
            {
                var powerPercent = Mathf.Round(ResolveSkillPower(skill, skillLevel) * 100f);
                result = result.Replace("{Power}", powerPercent.ToString("0"));
            }

            // {Cooldown} - 冷却回合，取当前技能等级的有效数值。
            if (result.Contains("{Cooldown}"))
            {
                var cooldown = ResolveSkillCooldown(skill, skillLevel);
                result = result.Replace("{Cooldown}", cooldown.ToString("0"));
            }

            // {Duration} - 持续回合。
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
                var maxHpDamageRatio = ResolveAvailableMaxHpDamageRatio(skill, skillLevel);

                if (SkillHasMechanic(skill, "DebuffBonusDamage")
                    && TryGetSkillMechanicParamFloat(skill, "debuff_bonus", out var debuffBonusRatio))
                {
                    extras.Add(BuildSkillPowerSentence("目标每有1个减益，追加", power * debuffBonusRatio, 0f, "伤害"));
                }

                if (SkillHasMechanic(skill, "TargetStunBonusDamage")
                    && TryGetSkillMechanicParamFloat(skill, "target_stun_bonus", out var targetStunBonusRatio))
                {
                    extras.Add(BuildSkillPowerSentence("目标无法行动时追加", power * targetStunBonusRatio, 0f, "伤害"));
                }

                if (SkillHasMechanic(skill, "ControlImmuneBonusDamage")
                    && TryGetSkillMechanicParamFloat(skill, "control_immune_bonus", out var controlImmuneBonusRatio))
                {
                    extras.Add(BuildSkillPowerSentence("目标免疫控制时追加", power * controlImmuneBonusRatio, 0f, "伤害"));
                }

                if (SkillHasMechanic(skill, "SpeedScalingDamage")
                    && TryGetSkillMechanicParamFloat(skill, "speed_damage", out var speedDamageRatio))
                {
                    extras.Add(BuildSkillPowerSentence("自身每超过100点速度1点，追加", speedDamageRatio, 0f, "伤害"));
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
                var baseText = BuildSkillDamagePowerSentence(power, maxHpDamageRatio, hitCount);
                if (SkillHasMechanic(skill, "CriticalRateExtraHit"))
                {
                    baseText += "，有等同自身暴击率的概率追加1击";
                }

                if (SkillHasMechanic(skill, "IgnoreDamageReduction"))
                {
                    baseText += "，无视减伤";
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
                var selfMaxHpRatio = ResolveAvailableSelfMaxHpDamageRatio(skill, skillLevel);
                var baseText = "自身回合攻击已易伤目标后追加攻击，" + BuildSkillPowerSentence("造成", assistPower, selfMaxHpRatio, "伤害");
                if (hitCount > 1)
                {
                    baseText = "自身回合攻击已易伤目标后追加攻击" + hitCount + "次，造成" + hitCount + "段总计（" + FormatSkillPowerFormulaForParentheses(assistPower * hitCount, selfMaxHpRatio * hitCount) + "）的伤害";
                }

                return baseText + "。";
            }

            if (skill.SkillType == "PassiveSwWindVagabondGale")
            {
                var assistPower = GetSkillMechanicParamFloat(skill, "assist_power", Mathf.Max(0.01f, skill.Power));
                var baseText = "自身回合攻击未易伤目标后追加攻击，" + BuildSkillPowerSentence("造成", assistPower, ResolveAvailableSelfMaxHpDamageRatio(skill, skillLevel), "伤害");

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
                return BuildSkillPowerSentence("治疗量为", skill.PowerSource == "TargetHp" ? 0f : power, skill.PowerSource == "TargetHp" ? power : 0f, string.Empty) + "。";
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
            var currentDescription = GameUiTextRules.StripRichText(CleanStructuredSkillDescription(runtime.Language.Get(skill.DescTextId), skill, skillLevel));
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

                if (effect.EffectType == "TeamUp" && currentDescription.Contains("协同攻击", StringComparison.Ordinal))
                {
                    continue;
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
                builder.Append("抵抗");
            }

            var chance = ResolveSkillEffectApplicationChance(skill, effectId, rawEffectId, skillLevel);

            if (effect != null && effect.EffectType == "TeamUp")
            {
                if (chance < 100)
                {
                    builder.Append("有");
                    builder.Append(chance);
                    builder.Append("%概率");
                }

                builder.Append("触发");
                builder.Append(Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(effect.Value))));
                builder.Append("名友方协同攻击。");
                return builder.ToString();
            }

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
                if (isActionGaugeSelfTarget && effect.Value >= 0.995f)
                {
                    builder.Append("再次行动。");
                    return builder.ToString();
                }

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

            var duration = skill == null ? 0 : skill.Duration;
            if (effect != null && !IsInstantSkillEffectForDescription(effect) && duration > 0)
            {
                builder.Append(duration);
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

            var clauses = Regex.Split(desc, "[銆傦紱;锛?]");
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
                    return new[] { "眩晕", "冻结", "睡眠" };
                case "effect_heal_block_1":
                    return new[] { "禁疗", "无法恢复" };
                case "effect_buff_block_2":
                    return new[] { "阻止强化", "阻止目标获得新的增益" };
                case "effect_atk_down_30":
                    return new[] { "降低攻击", "攻击减少", "偏斜", "弱攻" };
                case "effect_spd_down_30":
                    return new[] { "降低速度", "速度减少", "减速" };
                case "effect_def_down_35":
                    return new[] { "易伤", "受到伤害增加" };
                case "effect_vulnerable_20":
                    return new[] { "烙印", "易伤" };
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
                return "全体";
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
                || desc.Contains("%ATK", StringComparison.Ordinal)
                || desc.Contains("%MaxHP", StringComparison.Ordinal)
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

                var line = level + "级：" + BuildSkillLevelChangeLine(skill, level);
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
            var headerHeight = 42f;
            var blockHeight = headerHeight + descHeight + 22f;
            var block = CreateContainer(parent, "SkillLevel" + level + "Block");
            SetFixedHeightLayout(block, blockHeight);
            var layout = block.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var unlockText = active ? string.Empty : CharacterSkillService.GetSkillLevelUnlockText(skillIndex, level);
            AddSkillSplitHeaderLine(block, level + "级", active ? TextColor : LockedTextColor(), unlockText, LockedTextColor(), headerHeight);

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
            SetFixedHeightLayout(block, headerHeight + descHeight + 22f);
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
                    return "治疗量：" + FormatSkillPowerFormula(skill.PowerSource == "TargetHp" ? 0f : previousPower, skill.PowerSource == "TargetHp" ? previousPower : 0f)
                        + "→" + FormatSkillPowerFormula(skill.PowerSource == "TargetHp" ? 0f : power, skill.PowerSource == "TargetHp" ? power : 0f);
                }

                if (skill.SkillType == "Buff" || skill.SkillType == "Debuff")
                {
                    return "效果强度：" + FormatPercent(previousPower) + "→" + FormatPercent(power);
                }

                if (skill.SkillType == "Damage" || skill.SkillType == "PassiveAssistAttack")
                {
                    return "伤害：" + FormatSkillPowerFormula(previousPower, 0f) + "→" + FormatSkillPowerFormula(power, 0f);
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

            AddLeveledMaxHpDamageChangePart(parts, skill, level, "SelfMaxHpDamage", "self_max_hp", "self_max_hp_unlock_level", 0.03f);
            AddLeveledMaxHpDamageChangePart(parts, skill, level, "TargetMaxHpDamage", "target_max_hp", "target_max_hp_unlock_level", 0.03f);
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
                    parts.Add("生命最低友方治疗：" + FormatSkillPowerFormula(0f, previous) + "→" + FormatSkillPowerFormula(0f, current));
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
                    parts.Add("生命上限提高：" + FormatSkillPowerFormula(0f, previous) + "→" + FormatSkillPowerFormula(0f, current));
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

        private void AddLeveledMaxHpDamageChangePart(List<string> parts, SkillRecord skill, int level, string mechanic, string paramKey, string unlockKey, float defaultValue)
        {
            if (parts == null || !SkillHasMechanic(skill, mechanic))
            {
                return;
            }

            var unlockLevel = GetSkillMechanicParamFloat(skill, unlockKey, 1f);
            var current = ResolveLeveledSkillMechanicParam(skill, paramKey, defaultValue, level);
            if (Mathf.Abs(unlockLevel - level) < 0.001f)
            {
                parts.Add("新增：" + BuildSkillPowerSentence("追加", 0f, current, "伤害"));
                return;
            }

            if (level <= unlockLevel)
            {
                return;
            }

            var previous = ResolveLeveledSkillMechanicParam(skill, paramKey, defaultValue, level - 1);
            if (Mathf.Abs(current - previous) >= 0.005f)
            {
                parts.Add("追加MaxHP伤害：" + FormatSkillPowerFormula(0f, previous) + "→" + FormatSkillPowerFormula(0f, current));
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
            return 3;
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
                parts.Add("伤害" + FormatSkillPowerFormula(power, 0f));
            }
            else if (skill.SkillType == "Heal")
            {
                parts.Add("治疗" + FormatSkillPowerFormula(skill.PowerSource == "TargetHp" ? 0f : power, skill.PowerSource == "TargetHp" ? power : 0f));
            }
            else if ((skill.SkillType == "Buff" || skill.SkillType == "Debuff") && power > 0f)
            {
                parts.Add("伤害" + FormatPercent(power));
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

            return skill.PowerLevel3 > 0f ? skill.PowerLevel3 : skill.PowerLevel2;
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

            return skill.CooldownLevel3 > 0 ? skill.CooldownLevel3 : skill.CooldownLevel2;
        }

        private static int SkillMaxLevel(SkillRecord skill)
        {
            return 3;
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
            return GameUiTextRules.ColorizeEffectName(name, effect);
        }

        private static string ColorizeSkillAttributeKeywords(string text)
        {
            return GameUiTextRules.ColorizeSkillAttributeKeywords(text);
        }

        private static string EffectNameColor(SkillEffectRecord effect)
        {
            return GameUiTextRules.EffectNameColor(effect);
        }

        private static string FormatEffectKind(SkillEffectRecord effect)
        {
            return GameUiTextRules.FormatEffectKind(effect);
        }

        private static bool IsInstantSkillEffectForDescription(SkillEffectRecord effect)
        {
            return GameUiTextRules.IsInstantSkillEffectForDescription(effect);
        }

        private static string FormatEffectDetail(SkillEffectRecord effect)
        {
            return GameUiTextRules.FormatEffectDetail(effect);
        }

        private static string FormatSignedPercentSymbol(float value)
        {
            return GameUiTextRules.FormatSignedPercentSymbol(value);
        }

        private static string FormatEffectValue(SkillEffectRecord effect)
        {
            return GameUiTextRules.FormatEffectValue(effect);
        }

        private static string FormatAbsPercent(float value)
        {
            return GameUiTextRules.FormatAbsPercent(value);
        }

        private static string FormatPercent(float value)
        {
            return GameUiTextRules.FormatPercent(value);
        }

        private static string FormatSkillPowerFormula(float attackRatio, float maxHpRatio)
        {
            var parts = new List<string>();
            if (Mathf.Abs(attackRatio) >= 0.0001f)
            {
                parts.Add(FormatPercent(attackRatio) + "ATK");
            }

            if (Mathf.Abs(maxHpRatio) >= 0.0001f)
            {
                parts.Add(FormatPercent(maxHpRatio) + "MaxHP");
            }

            return parts.Count > 0 ? string.Join("+", parts) : "0%ATK";
        }

        private static bool HasMultipleSkillPowerDimensions(float attackRatio, float maxHpRatio)
        {
            return Mathf.Abs(attackRatio) >= 0.0001f && Mathf.Abs(maxHpRatio) >= 0.0001f;
        }

        private static string FormatSkillPowerFormulaForSentence(float attackRatio, float maxHpRatio)
        {
            if (HasMultipleSkillPowerDimensions(attackRatio, maxHpRatio))
            {
                return "（" + FormatSkillPowerFormulaForParentheses(attackRatio, maxHpRatio) + "）";
            }

            return FormatSkillPowerFormula(attackRatio, maxHpRatio);
        }

        private static string BuildSkillPowerSentence(string prefix, float attackRatio, float maxHpRatio, string suffix)
        {
            var formula = FormatSkillPowerFormulaForSentence(attackRatio, maxHpRatio);
            if (HasMultipleSkillPowerDimensions(attackRatio, maxHpRatio))
            {
                return prefix + formula + suffix;
            }

            return string.IsNullOrEmpty(suffix)
                ? prefix + " " + formula
                : prefix + " " + formula + " " + suffix;
        }

        private static string FormatSkillPowerFormulaForParentheses(float attackRatio, float maxHpRatio)
        {
            return FormatSkillPowerFormula(attackRatio, maxHpRatio).Replace("+", " + ");
        }

        private static string BuildSkillDamagePowerSentence(float attackRatio, float maxHpRatio, int hitCount)
        {
            hitCount = Mathf.Max(1, hitCount);
            if (hitCount > 1)
            {
                return "造成" + hitCount + "段总计（" + FormatSkillPowerFormulaForParentheses(attackRatio, maxHpRatio * hitCount) + "）的伤害";
            }

            return BuildSkillPowerSentence("造成", attackRatio, maxHpRatio, "伤害");
        }

        private static float ResolveAvailableMaxHpDamageRatio(SkillRecord skill, int skillLevel)
        {
            var ratio = ResolveAvailableSelfMaxHpDamageRatio(skill, skillLevel);
            if (skill == null || !SkillHasMechanic(skill, "TargetMaxHpDamage"))
            {
                return ratio;
            }

            if (TryGetSkillMechanicParamFloat(skill, "target_max_hp", out var targetRatio))
            {
                ratio += targetRatio;
            }

            return ratio;
        }

        private static float ResolveAvailableSelfMaxHpDamageRatio(SkillRecord skill, int skillLevel)
        {
            if (skill == null || !SkillHasMechanic(skill, "SelfMaxHpDamage"))
            {
                return 0f;
            }

            if (TryGetSkillMechanicParamFloat(skill, "self_max_hp_unlock_level", out var unlockLevel) && skillLevel < unlockLevel)
            {
                return 0f;
            }

            return TryResolveLeveledSkillMechanicParam(skill, "self_max_hp", skillLevel, out var ratio) ? ratio : 0f;
        }

        private static string NormalizeElement(string element)
        {
            return GameUiDisplayRules.NormalizeElement(element);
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

        private string FormatStackableItemName(string itemId)
        {
            if (runtime != null
                && runtime.Store != null
                && !string.IsNullOrWhiteSpace(itemId)
                && runtime.Store.StackableItemDefinitionById.TryGetValue(itemId, out var item)
                && item != null)
            {
                var name = runtime.Language.Get(item.NameTextId);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    return name;
                }
            }

            return string.IsNullOrWhiteSpace(itemId) ? "-" : itemId;
        }

        private string ResolveStackableItemIconKey(string itemId)
        {
            if (runtime != null
                && runtime.Store != null
                && !string.IsNullOrWhiteSpace(itemId)
                && runtime.Store.StackableItemDefinitionById.TryGetValue(itemId, out var item)
                && item != null)
            {
                if (!string.IsNullOrWhiteSpace(item.IconId) && icons.ContainsKey(item.IconId))
                {
                    return item.IconId;
                }

                var elementIconKey = ElementIconKey(item.Element);
                if (!string.IsNullOrWhiteSpace(elementIconKey) && icons.ContainsKey(elementIconKey))
                {
                    return elementIconKey;
                }
            }

            return "bag";
        }

        private int GetStackableItemCount(string itemId)
        {
            if (runtime == null || runtime.State == null || runtime.State.StackableItems == null || string.IsNullOrWhiteSpace(itemId))
            {
                return 0;
            }

            foreach (var item in runtime.State.StackableItems)
            {
                if (item != null && item.ItemId == itemId)
                {
                    return Math.Max(0, item.Count);
                }
            }

            return 0;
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
            public int Def;
            public int Spd;
            public string Element;
            public string Profession;
            public string ModelId;
            public string PortraitId;
            public string RosterReferenceText;
            public bool Empty;
        }

        private sealed class BattleUnitView
        {
            public string UnitId;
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

        private sealed class SkillBattleVfx
        {
            public string MotionTag;
            public string ThemeTag;
            public string ImpactTag;
            public string Element;
        }

        private sealed class BattleActionApplyState
        {
            public BattleActionApplyState(BattleActionLog log, bool isEndingAction, bool suppressDefaultHitFeedback)
            {
                Log = log;
                IsEndingAction = isEndingAction;
                SuppressDefaultHitFeedback = suppressDefaultHitFeedback;
            }

            public BattleActionLog Log { get; }
            public bool IsEndingAction { get; }
            public bool SuppressDefaultHitFeedback { get; }
            public bool Started { get; set; }
            public bool AnyApplied { get; set; }
            public HashSet<string> AppliedTargetIds { get; } = new HashSet<string>(StringComparer.Ordinal);

            public bool IsComplete
            {
                get
                {
                    if (Log == null || Log.TargetChanges == null)
                    {
                        return true;
                    }

                    foreach (var change in Log.TargetChanges)
                    {
                        if (change != null
                            && !string.IsNullOrWhiteSpace(change.TargetId)
                            && !AppliedTargetIds.Contains(change.TargetId))
                        {
                            return false;
                        }
                    }

                    return true;
                }
            }

            public void MarkAllTargetsApplied()
            {
                if (Log == null || Log.TargetChanges == null)
                {
                    return;
                }

                foreach (var change in Log.TargetChanges)
                {
                    if (change != null && !string.IsNullOrWhiteSpace(change.TargetId))
                    {
                        AppliedTargetIds.Add(change.TargetId);
                    }
                }
            }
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
            Diamond,
            LegionReputation
        }

        private struct PixelButtonPalette
        {
            public Color Body;
            public Color TopSheen;
            public Color BottomShade;
            public Color Border;
            public Color InnerRim;
            public Color DropShadow;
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
