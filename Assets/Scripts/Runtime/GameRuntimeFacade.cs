using System;
using System.Collections.Generic;
using SuperTower.Runtime.Chapters;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Events;
using SuperTower.Runtime.Inventory;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Recruit;
using SuperTower.Runtime.Rewards;
using SuperTower.Runtime.Save;
using SuperTower.Runtime.Teams;
using SuperTower.Runtime.Tower;

namespace SuperTower.Runtime
{
    public sealed class GameRuntimeFacade
    {
        public GameDataStore Store { get; private set; }
        public LanguageService Language { get; private set; }
        public PlayerRuntimeState State { get; private set; }

        public InventoryService Inventory { get; private set; }
        public CharacterTrainingService Training { get; private set; }
        public RecruitService Recruit { get; private set; }
        public TeamService Team { get; private set; }
        public AutoTowerService AutoTowers { get; private set; }
        public TowerProgressService TowerProgress { get; private set; }
        public SaveService Save { get; private set; }
        public EventService Events { get; private set; }
        public ChapterService Chapters { get; private set; }

        private readonly PlayerStateFactory playerStateFactory;
        private readonly RewardSettlementService rewardSettlement;

        public GameRuntimeFacade(GameDataStore store, int seed = 0, SaveService saveService = null)
        {
            Store = store ?? throw new ArgumentNullException(nameof(store));
            Language = new LanguageService(Store);
            Inventory = new InventoryService(Store, seed);
            Team = new TeamService(Store);
            AutoTowers = new AutoTowerService(Store);
            Training = new CharacterTrainingService(Store);
            Recruit = new RecruitService(Store, seed);
            Save = saveService ?? new SaveService();
            Chapters = new ChapterService(Store);

            playerStateFactory = new PlayerStateFactory(Store, seed);
            rewardSettlement = new RewardSettlementService(Store, seed, AutoTowers);
            Events = new EventService(Store, seed);
            var battleFactory = new TowerBattleFactory(Store, seed);
            TowerProgress = new TowerProgressService(battleFactory, rewardSettlement, AutoTowers);
        }

        public PlayerRuntimeState StartNewGame()
        {
            State = playerStateFactory.CreateInitialState();
            State.BattlePlaybackSpeed = 1.5f;
            AutoTowers.EnsureCurrentTower(State);
            Chapters.EnsureChapterState(State, CurrentUnixSeconds());
            return State;
        }

        public SaveResult SaveGame()
        {
            return State == null ? new SaveResult { Success = false, Reason = "TXT_SAVE_ERROR_EMPTY_STATE" } : Save.Save(State);
        }

        public SaveResult LoadGame()
        {
            var result = Save.Load(out var loadedState);
            if (result.Success)
            {
                State = loadedState;
                State.BattlePlaybackSpeed = 1.5f;
                RefreshAllCharacterRatings();
                AutoTowers.EnsureCurrentTower(State);
                Chapters.EnsureChapterState(State, CurrentUnixSeconds());
                TowerProgressService.ResetStageRun(State);
                AutoTowers.SaveMirrorProgress(State);
                RefreshResources();
            }

            return result;
        }

        public SaveResult DeleteSave()
        {
            return Save.Delete();
        }

        private void RefreshAllCharacterRatings()
        {
            if (State == null || State.Characters == null)
            {
                return;
            }

            var calculator = new CharacterAttributeCalculator(Store);
            foreach (var character in State.Characters)
            {
                if (character != null)
                {
                    RefreshCharacterTemplateData(character);
                    calculator.RefreshRating(character);
                }
            }
        }

        private void RefreshCharacterTemplateData(CharacterInstance character)
        {
            if (character == null || !Store.CharacterModelById.TryGetValue(character.ModelId, out var model))
            {
                return;
            }

            if (Store.CharacterInitRangeById.TryGetValue(model.InitRangeId, out var initRange))
            {
                character.BaseStats = CharacterAttributeCalculator.CalculateBaseStatsFromInitRange(initRange);
            }

            if (Store.CharacterAptitudeRangeById.TryGetValue(model.AptitudeRangeId, out var aptitudeRange))
            {
                var aptitudes = new CharacterAptitudes(
                    aptitudeRange.HpAptMax,
                    aptitudeRange.AtkAptMax,
                    0f,
                    aptitudeRange.SpdAptMax,
                    aptitudeRange.CritRateAptMax,
                    aptitudeRange.CritDamageAptMax,
                    aptitudeRange.AccuracyAptMax,
                    aptitudeRange.ResistanceAptMax);
                character.Aptitudes = aptitudes;
                character.MaxAptitudes = aptitudes;
            }

            var templateSkillIds = Store.SplitIds(model.TemplateSkillIds);
            if (templateSkillIds.Length > 0)
            {
                character.SkillIds = templateSkillIds;
                character.EnsureSkillLevels(0);
                CharacterSkillService.SyncPlayerGrowthToCharacterLevel(character);
            }

            character.Profession = model.Profession;
            character.Element = model.Element;
            character.Quality = Enum.TryParse(model.QualityId, out CharacterQuality quality) ? quality : character.Quality;
        }

        public TowerRunResult RunMonsterBattle()
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            return TowerProgress.RunMonsterBattle(State);
        }

        public TowerRunResult CreateMonsterBattle()
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            return TowerProgress.CreateMonsterBattle(State);
        }

        public RewardResult SettleMonsterBattle(Battle.BattleResult battle)
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            return TowerProgress.SettleMonsterBattle(State, battle);
        }

        public TowerRunResult RunBossBattle()
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            return TowerProgress.RunBossBattle(State);
        }

        public TowerRunResult CreateBossBattle()
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            return TowerProgress.CreateBossBattle(State);
        }

        public RewardResult SettleBossBattle(Battle.BattleResult battle)
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            return TowerProgress.SettleBossBattle(State, battle);
        }

        public TowerStageRunResult CreateTowerStageRunPlan()
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            return TowerProgress.CreateStageRunPlan(State);
        }

        public TowerStageRecord GetCurrentAutoTowerStage()
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            var tower = AutoTowers.GetCurrentTower(State);
            var stageSetId = GameDataStore.ResolveStageSetId(tower);
            var key = GameDataStore.BuildTowerStageKey(stageSetId, State.CurrentStage);
            if (!Store.TowerStageBySetAndId.TryGetValue(key, out var stage))
            {
                throw new InvalidOperationException("缺少当前自动塔层配置：" + key);
            }

            return stage;
        }

        public void BeginTowerStageRun()
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            TowerProgressService.ResetStageRun(State);
        }

        public bool CanChallengeBoss()
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            return rewardSettlement.CanChallengeBoss(State);
        }

        public bool CanAdvanceTowerStage()
        {
            EnsureState();
            AutoTowers.EnsureCurrentTower(State);
            return State.TowerNextStageReady && State.CurrentStage < AutoTowers.GetCurrentTower(State).MaxStage;
        }

        public bool AdvanceTowerStage()
        {
            EnsureState();
            if (!CanAdvanceTowerStage())
            {
                return false;
            }

            State.CurrentStage++;
            State.StageProgress = 0;
            State.TowerNextStageReady = false;
            State.BattleCarryovers.Clear();
            AutoTowers.SaveMirrorProgress(State);
            return true;
        }

        public bool SwitchAutoTower(string towerId, out string reason)
        {
            EnsureState();
            return AutoTowers.SwitchTower(State, towerId, out reason);
        }

        public CharacterTrainingResult TrainCharacter(string characterInstanceId)
        {
            EnsureState();
            return Training.TrainOneLevel(State, characterInstanceId);
        }

        public CharacterTrainingResult ResetCharacter(string characterInstanceId)
        {
            EnsureState();
            return Training.ResetLevel(State, characterInstanceId);
        }

        public FamilyPrestigeUpgradeResult UpgradeFamilyPrestige(string familyId)
        {
            EnsureState();
            var result = FamilyPrestigeService.Upgrade(State, familyId);
            if (result.Success)
            {
                RefreshAllCharacterRatings();
            }

            return result;
        }

        public int ClaimCodexCharacterDiamondReward(string modelId)
        {
            EnsureState();
            if (string.IsNullOrWhiteSpace(modelId) || !HasCharacterModel(modelId) || HasClaimedCodexCharacterReward(modelId))
            {
                return 0;
            }

            if (!Store.CharacterModelById.TryGetValue(modelId, out var model))
            {
                return 0;
            }

            var amount = GetCodexCharacterDiamondReward(model.QualityId);
            if (amount <= 0)
            {
                return 0;
            }

            State.ClaimedCodexCharacterRewards.Add(modelId);
            State.Diamond += amount;
            return amount;
        }

        public int ClaimFamilyPrestigeDiamondReward(string familyId)
        {
            EnsureState();
            var level = FamilyPrestigeService.GetLevel(State, familyId);
            var claim = FindFamilyPrestigeRewardClaim(familyId);
            var claimedLevel = claim == null ? 0 : Math.Max(0, claim.ClaimedLevel);
            if (level <= claimedLevel)
            {
                return 0;
            }

            var amount = (level - claimedLevel) * 10;
            if (claim == null)
            {
                claim = new FamilyPrestigeRewardClaimState { FamilyId = familyId, ClaimedLevel = 0 };
                State.ClaimedFamilyPrestigeRewards.Add(claim);
            }

            claim.ClaimedLevel = level;
            State.Diamond += amount;
            return amount;
        }

        public bool CanClaimCodexCharacterDiamondReward(string modelId)
        {
            EnsureState();
            return !string.IsNullOrWhiteSpace(modelId)
                && HasCharacterModel(modelId)
                && !HasClaimedCodexCharacterReward(modelId)
                && Store.CharacterModelById.TryGetValue(modelId, out var model)
                && GetCodexCharacterDiamondReward(model.QualityId) > 0;
        }

        public bool CanClaimFamilyPrestigeDiamondReward(string familyId)
        {
            EnsureState();
            var level = FamilyPrestigeService.GetLevel(State, familyId);
            var claim = FindFamilyPrestigeRewardClaim(familyId);
            return level > (claim == null ? 0 : Math.Max(0, claim.ClaimedLevel));
        }

        private bool HasCharacterModel(string modelId)
        {
            if (State == null || State.Characters == null)
            {
                return false;
            }

            foreach (var character in State.Characters)
            {
                if (character != null && character.ModelId == modelId)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasClaimedCodexCharacterReward(string modelId)
        {
            State.ClaimedCodexCharacterRewards = State.ClaimedCodexCharacterRewards ?? new List<string>();
            return State.ClaimedCodexCharacterRewards.Contains(modelId);
        }

        private FamilyPrestigeRewardClaimState FindFamilyPrestigeRewardClaim(string familyId)
        {
            State.ClaimedFamilyPrestigeRewards = State.ClaimedFamilyPrestigeRewards ?? new List<FamilyPrestigeRewardClaimState>();
            foreach (var claim in State.ClaimedFamilyPrestigeRewards)
            {
                if (claim != null && claim.FamilyId == familyId)
                {
                    return claim;
                }
            }

            return null;
        }

        private static int GetCodexCharacterDiamondReward(string qualityId)
        {
            switch (qualityId)
            {
                case "SP": return 1000;
                case "LE": return 600;
                case "UR": return 300;
                case "SSR": return 100;
                case "SR": return 30;
                case "R": return 10;
                default: return 0;
            }
        }

        public InventoryOperationResult UseInscription(string inscriptionInstanceId, string characterInstanceId)
        {
            EnsureState();
            return Inventory.UseInscription(State, inscriptionInstanceId, characterInstanceId);
        }

        public InventoryOperationResult UseInscriptionInSlot(string inscriptionInstanceId, string characterInstanceId, int slotIndex)
        {
            EnsureState();
            return Inventory.UseInscriptionInSlot(State, inscriptionInstanceId, characterInstanceId, slotIndex);
        }

        public InventoryOperationResult UpgradeInscription(string inscriptionInstanceId)
        {
            EnsureState();
            return Inventory.UpgradeInscription(State, inscriptionInstanceId);
        }

        public InventoryOperationResult UpgradeEquippedInscription(string characterInstanceId, int slotIndex)
        {
            EnsureState();
            return Inventory.UpgradeInscription(State, string.Empty, characterInstanceId, slotIndex);
        }

        public void RefreshResources()
        {
            Chapters.EnsureChapterState(State, CurrentUnixSeconds());
            RefreshEvents();
        }

        public ChapterOverview GetCurrentChapterOverview()
        {
            EnsureState();
            return Chapters.GetOverview(State, CurrentUnixSeconds());
        }

        public bool IsChapterUnlocked(ChapterDefinitionRecord chapter)
        {
            EnsureState();
            return Chapters.IsChapterUnlocked(State, chapter);
        }

        public ChapterActionResult SwitchChapter(string chapterId)
        {
            EnsureState();
            return Chapters.SwitchChapter(State, chapterId, CurrentUnixSeconds());
        }

        public ChapterActionResult VisitChapterNode(string nodeId)
        {
            EnsureState();
            return Chapters.VisitNode(State, nodeId, CurrentUnixSeconds());
        }

        public ChapterActionResult AcceptChapterTask(string taskId)
        {
            EnsureState();
            return Chapters.AcceptTask(State, taskId, CurrentUnixSeconds());
        }

        public ChapterActionResult CompleteChapterWildNode(string wildNodeId)
        {
            EnsureState();
            return Chapters.CompleteWildNode(State, wildNodeId, CurrentUnixSeconds());
        }

        public TowerRunResult CreateChapterWildBattle(string wildNodeId)
        {
            return CreateChapterWildBattle(wildNodeId, 0);
        }

        public TowerRunResult CreateChapterWildBattle(string wildNodeId, int completedSubStages)
        {
            EnsureState();
            if (!Store.ChapterWildNodeById.TryGetValue(wildNodeId, out var wildNode))
            {
                throw new InvalidOperationException("Missing chapter wild node: " + wildNodeId);
            }

            return TowerProgress.CreateChapterWildBattle(State, wildNode, completedSubStages);
        }

        public ChapterActionResult SettleChapterWildBattle(string wildNodeId, Battle.BattleResult battle)
        {
            EnsureState();
            if (battle == null || battle.Status != Battle.BattleResultStatus.PlayerWin)
            {
                return ChapterActionResult.Fail("TXT_UI_CHAPTER_ACTION_UNAVAILABLE");
            }

            return Chapters.CompleteWildNode(State, wildNodeId, CurrentUnixSeconds());
        }

        public ChapterActionResult CompleteChapterDungeon(string dungeonId)
        {
            EnsureState();
            return Chapters.CompleteDungeon(State, dungeonId, CurrentUnixSeconds());
        }

        public void RefreshEvents()
        {
            EnsureState();
            var now = CurrentUnixSeconds();
            Events.EnsureEventList(State, now);
            Events.RefreshGarrisons(State, now);
        }

        public List<EventInstance> GetEvents()
        {
            EnsureState();
            return Events.GetEvents(State, CurrentUnixSeconds());
        }

        public EventInstance GetEvent(string eventId)
        {
            EnsureState();
            return Events.GetEvent(State, eventId, CurrentUnixSeconds());
        }

        public EventRunResult CreateEventRunPlan(string eventId, List<string> teamCharacterIds)
        {
            EnsureState();
            return Events.CreateRunPlan(State, eventId, teamCharacterIds, CurrentUnixSeconds());
        }

        public RewardResult SettleEventVictory(EventRunResult result)
        {
            EnsureState();
            return Events.SettleVictory(State, result, CurrentUnixSeconds());
        }

        public EventGarrisonResult CreateEventGarrison(EventRunResult result, string replaceGarrisonId)
        {
            EnsureState();
            return Events.CreateGarrison(State, result, replaceGarrisonId, CurrentUnixSeconds());
        }

        public EventClaimResult ClaimEventGarrison(string garrisonId)
        {
            EnsureState();
            return Events.ClaimGarrison(State, garrisonId, CurrentUnixSeconds());
        }

        public EventClaimResult RecallEventGarrison(string garrisonId)
        {
            EnsureState();
            return Events.RecallGarrison(State, garrisonId, CurrentUnixSeconds());
        }

        public bool IsEventGarrisoned(string characterInstanceId)
        {
            EnsureState();
            return Events.IsEventGarrisoned(State, characterInstanceId);
        }

        public InventoryOperationResult SellInscription(string inscriptionInstanceId)
        {
            EnsureState();
            return Inventory.SellInscription(State, inscriptionInstanceId);
        }

        public RecruitResult RecruitSingle()
        {
            EnsureState();
            return Recruit.DrawSingle(State);
        }

        public RecruitResult RecruitTen()
        {
            EnsureState();
            return Recruit.DrawTen(State);
        }

        public bool SetRecruitWishCharacter(string modelId)
        {
            EnsureState();
            return Recruit.SetWishCharacter(State, modelId);
        }

        public RecruitResult ClaimRecruitWishReward()
        {
            EnsureState();
            return Recruit.ClaimWishReward(State);
        }

        public TeamOperationResult DeployCharacter(string characterInstanceId, int teamSlot, string row, int column)
        {
            EnsureState();
            return Team.Deploy(State, characterInstanceId, teamSlot, row, column);
        }

        public TeamOperationResult UndeployCharacter(string characterInstanceId)
        {
            EnsureState();
            return Team.Undeploy(State, characterInstanceId);
        }

        public TeamOperationResult MoveCharacter(string characterInstanceId, string row, int column)
        {
            EnsureState();
            return Team.MovePosition(State, characterInstanceId, row, column);
        }

        public TeamOperationResult SwapTeamSlot(string firstCharacterId, string secondCharacterId)
        {
            EnsureState();
            return Team.SwapTeamSlot(State, firstCharacterId, secondCharacterId);
        }

        public List<CharacterInstance> GetTeamPreset(string presetId)
        {
            EnsureState();
            return Team.GetPresetTeam(State, presetId);
        }

        public TeamOperationResult SaveTeamPreset(string presetId, List<TeamPresetSlotState> slots)
        {
            EnsureState();
            return Team.SavePreset(State, presetId, slots);
        }

        public TeamOperationResult ClearTeamPreset(string presetId)
        {
            EnsureState();
            return Team.ClearPreset(State, presetId);
        }

        private void EnsureState()
        {
            if (State == null)
            {
                throw new InvalidOperationException("请先开始新游戏或读取存档");
            }
        }

        private static long CurrentUnixSeconds()
        {
            return (long)Math.Floor((DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds);
        }

    }
}

