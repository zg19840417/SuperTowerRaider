using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using SuperTower.Runtime.Battle;
using SuperTower.Runtime.Characters;
using SuperTower.Runtime.Data;
using SuperTower.Runtime.Player;
using SuperTower.Runtime.Save;
using SuperTower.Runtime.Tower;
using SuperTower.Runtime.UI;

namespace SuperTower.Runtime.Smoke
{
    public sealed class GameRuntimeRegressionSuite
    {
        private readonly GameDataStore store;

        public GameRuntimeRegressionSuite(GameDataStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public RuntimeRegressionResult Run()
        {
            var result = new RuntimeRegressionResult();
            RunCase(result, "New game initializes", TestNewGame);
            RunCase(result, "Replica characters use fixed skills", TestBirthSkillPoolRules);
            RunCase(result, "Deploy failure keeps state", TestDeployFailureKeepsState);
            RunCase(result, "Persistent instance indexes", TestPersistentInstanceIndexes);
            RunCase(result, "Load game resets current tower substage", TestLoadGameResetsCurrentTowerSubStage);
            RunCase(result, "Battle playback speed is fixed", TestBattlePlaybackSpeedIsFixed);
            RunCase(result, "Tower battle flow stays continuous with chapter map", TestTowerBattleFlowStaysContinuousWithChapterMap);
            RunCase(result, "Chapter progress persists", TestChapterProgressPersists);
            RunCase(result, "Monster battle chain runs", TestMonsterBattle);
            RunCase(result, "Early monster count ramp", TestEarlyMonsterCountRamp);
            RunCase(result, "New account first three tower stages", TestNewAccountFirstThreeTowerStages);
            RunCase(result, "Manual tower battle flow advances to boss", TestManualTowerBattleFlowAdvancesToBoss);
            RunCase(result, "Chapter wild battle flow advances to boss", TestChapterWildBattleFlowAdvancesToBoss);
            RunCase(result, "Chapter wild final settlement advances quest", TestChapterWildFinalSettlementAdvancesQuest);
            RunCase(result, "Chapter one main quest chain", TestChapterOneMainQuestChain);
            RunCase(result, "Chapter wild level and count ramp", TestChapterWildLevelAndCountRamp);
            RunCase(result, "Repeat cleared tower stage reaches boss", TestRepeatClearedTowerStageReachesBoss);
            RunCase(result, "Stage five third progress resolves boss", TestStageFiveThirdProgressResolvesBoss);
            RunCase(result, "Defense monsters stay front row", TestDefenseMonstersStayFrontRow);
            RunCase(result, "Enemy unit scaling", TestEnemyUnitScaling);
            RunCase(result, "Encounter generation and rewards", TestEncounterGenerationAndRewards);
            RunCase(result, "World map towers use independent stage sets", TestWorldMapTowersUseIndependentStageSets);
            RunCase(result, "Boss encounter shape", RequireBossEncounterShape);
            RunCase(result, "Tutorial reward characters and battle tags", TestTutorialMilestones);
            RunCase(result, "Starter equipment drops satisfy tutorial", TestStarterEquipmentDropsSatisfyTutorial);
            RunCase(result, "Breakthrough requires full equipment tier", TestBreakthroughRequiresFullEquipmentTier);
            RunCase(result, "Forced tutorial stages are always winnable", TestForcedTutorialStagesAreWinnable);
            RunCase(result, "Training and gold economy", TestLegionReputationAndTraining);
            RunCase(result, "Character level growth increases HP and ATK", TestCharacterLevelGrowthIncreasesHpAndAtk);
            RunCase(result, "Element damage multiplier", TestElementDamageMultiplier);
            RunCase(result, "Defense profession has no block mitigation", TestDefenseProfessionHasNoBlockMitigation);
            RunCase(result, "Profession mechanics do not change final stats", TestProfessionMechanicsDoNotChangeFinalStats);
            RunCase(result, "Skill levels do not change rating", TestSkillLevelsDoNotChangeRatingScore);
            RunCase(result, "Prominent enemies use all-round profession", TestProminentEnemiesUseAllRoundProfession);
            RunCase(result, "Support profession does not second action", TestSupportProfessionDoesNotSecondAction);
            RunCase(result, "Default target priority", TestDefaultTargetPriority);
            RunCase(result, "Battle unit ids include side", TestBattleUnitIdsIncludeSide);
            RunCase(result, "Speed controls action frequency", TestSpeedControlsActionFrequency);
            RunCase(result, "Skill cooldown persists across battles", TestSkillCooldownPersistsAcrossBattles);
            RunCase(result, "Area damage rolls per target", TestAreaDamageRollsPerTarget);
            RunCase(result, "Same effect buffs merge", TestSameEffectBuffsMerge);
            RunCase(result, "Vulnerable effect descriptions are canonical", TestVulnerableEffectDescriptionsAreCanonical);
            RunCase(result, "Inugami claw attacks use melee VFX", TestInugamiClawAttacksUseMeleeVfx);
            RunCase(result, "Damage reductions multiply", TestDamageReductionsMultiply);
            RunCase(result, "Invincible blocks damage and debuffs", TestInvincibleBlocksDamageAndDebuffs);
            RunCase(result, "Poison stacks merge and decay", TestPoisonStacksMergeAndDecay);
            return result;
        }

        private static void RunCase(RuntimeRegressionResult result, string name, Action action)
        {
            try
            {
                action();
                result.Pass(name);
            }
            catch (Exception ex)
            {
                result.Fail(name + ": " + ex.Message);
            }
        }

        private void TestNewGame()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            Require(runtime.State.Characters.Count == 2, "初始小人数量应为 2");
            Require(runtime.State.Gold == 2000, "初始金币应为 2000");
            Require(runtime.State.CurrentStage == 1, "鍒濆濉斿眰搴斾负 1");
            Require(runtime.State.LegionReputation == 1, "初始永久声望应为 1");
            foreach (var character in runtime.State.Characters)
            {
                RequireInitialStatPoints(character);
                RequireAptitudeBudget(character);
            }

            Require(state.Characters.Exists(character => character.ModelId == "char_sw_wind_vagabond"), "初始角色应包含风流浪者");
            Require(state.Characters.Exists(character => character.ModelId == "char_sw_fire_hellhound"), "初始角色应包含火地狱犬");
            foreach (var character in state.Characters)
            {
                Require(character.SkillLevels != null && character.SkillLevels.Count == character.SkillIds.Length, "初始小人每个技能都应有等级记录");
                Require(character.GetSkillLevel(character.SkillIds[0]) == 1, "1级初始小人1技能应为1级");
                Require(character.GetSkillLevel(character.SkillIds[1]) == 1, "1级初始小人2技能应为1级");
                Require(character.GetSkillLevel(character.SkillIds[2]) == 0, "1级初始小人3技能应未解锁");
            }

            Require(runtime.Team.ValidateTeam(runtime.State).Success, "鍒濆闃熶紞搴斿悎娉?");
        }

        private void TestBirthSkillPoolRules()
        {
            var raoqElements = new[] { "water", "fire", "wind", "light", "dark" };
            foreach (var element in raoqElements)
            {
                var modelId = "char_sw_" + element + "_inugami";
                Require(store.CharacterModelById.ContainsKey(modelId), "复刻角色家族应生成五属性模板：" + modelId);
            }

            Require(
                FamilyPrestigeService.GetFamilyId("char_sw_water_inugami")
                == FamilyPrestigeService.GetFamilyId("char_sw_fire_inugami"),
                "同角色不同元素应共用家族声望");

            foreach (var model in store.CharacterModels)
            {
                Require(
                    model.Id.StartsWith("char_sw_", StringComparison.Ordinal)
                    || model.Id.StartsWith("monster_sw_scenario_", StringComparison.Ordinal),
                    "角色模板必须来自魔灵复刻：" + model.Id);
                var skills = store.SplitIds(model.TemplateSkillIds);
                var guaranteed = store.SplitIds(model.GuaranteedSkillIds);
                Require(skills.Length == 3, "复刻模板应固定 3 个技能：" + model.Id);
                Require(guaranteed.Length == 3, "复刻模板 3 个技能应全部必带：" + model.Id);
                foreach (var skillId in skills)
                {
                    Require(skillId.StartsWith("skill_sw_", StringComparison.Ordinal), "模板技能必须来自魔灵复刻：" + skillId);
                }
            }
        }

        private void TestDeployFailureKeepsState()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            var first = state.Characters[0];
            var second = state.Characters[1];
            var blocker = CreateManualCharacter(state, "regression_blocker", 3, "Back", 1);
            state.Characters.Add(blocker);

            var firstSlot = first.TeamSlot;
            var firstRow = first.Row;
            var firstColumn = first.Column;
            var secondSlot = second.TeamSlot;
            var secondRow = second.Row;
            var secondColumn = second.Column;

            var deploy = runtime.DeployCharacter(second.InstanceId, first.TeamSlot, blocker.Row, blocker.Column);
            Require(!deploy.Success, "鍐茬獊绔欎綅涓婇樀搴斿け璐?");
            Require(first.TeamSlot == firstSlot && first.Row == firstRow && first.Column == firstColumn, "鍘熸Ы浣嶅皬浜轰笉搴斿彉鍖?");
            Require(second.TeamSlot == secondSlot && second.Row == secondRow && second.Column == secondColumn, "鍙戣捣涓婇樀灏忎汉涓嶅簲鍙樺寲");
            Require(runtime.Team.ValidateTeam(state).Success, "澶辫触鍚庨槦浼嶄粛搴斿悎娉?");
        }



        private void TestPersistentInstanceIndexes()
        {
            var directory = Path.Combine(Path.GetTempPath(), "supertower_regression_" + Guid.NewGuid().ToString("N"));
            var saveService = new SaveService(directory, "save.json");
            try
            {
                var runtime = CreateRuntime(saveService);
                var state = runtime.StartNewGame();
                state.LegionReputation = 3;
                var firstCharacterId = state.CreateCharacterInstanceId();
                var save = runtime.SaveGame();
                Require(save.Success, "淇濆瓨搴旀垚鍔?");

                var loadedRuntime = CreateRuntime(saveService);
                var load = loadedRuntime.LoadGame();
                Require(load.Success, "璇诲彇搴旀垚鍔?");
                Require(loadedRuntime.State.LegionReputation == 3, "读档后声望应保留");
                var nextCharacterId = loadedRuntime.State.CreateCharacterInstanceId();
                Require(nextCharacterId != firstCharacterId, "璇绘。鍚庡皬浜ID 涓嶅簲閲嶅");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private void TestBattlePlaybackSpeedIsFixed()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            Require(Math.Abs(state.BattlePlaybackSpeed - 1.5f) < 0.001f, "新账号战斗播放速度应固定为1.5倍");
            Require(!GameUiRoot.BattleSpeedControlEnabled, "战斗界面不应创建倍速按钮");

            var directory = Path.Combine(Path.GetTempPath(), "supertower_regression_" + Guid.NewGuid().ToString("N"));
            var saveService = new SaveService(directory, "save.json");
            try
            {
                var savedRuntime = CreateRuntime(saveService);
                var savedState = savedRuntime.StartNewGame();
                savedState.BattlePlaybackSpeed = 2f;
                var save = savedRuntime.SaveGame();
                Require(save.Success, "保存旧倍速存档应成功");

                var loadedRuntime = CreateRuntime(saveService);
                var load = loadedRuntime.LoadGame();
                Require(load.Success, "读取旧倍速存档应成功");
                Require(Math.Abs(loadedRuntime.State.BattlePlaybackSpeed - 1.5f) < 0.001f, "旧存档倍速读入后应归一为1.5倍");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private void TestTowerBattleFlowStaysContinuousWithChapterMap()
        {
            Require(!GameUiRoot.ShouldShowChapterStatusInBattleField(true, false), "章节地图不应接管主塔战斗上半区空档");
            Require(!GameUiRoot.ShouldPauseTowerAutoRunForChapterMap(true), "章节地图存在时不应暂停主塔自动战斗链");
            Require(GameUiRoot.ShouldAnimateTowerTravelAfterBattle(false, true, false, true), "小关胜利且继续自动战斗时应播放关间队伍移动");
            Require(!GameUiRoot.ShouldAnimateTowerTravelAfterBattle(true, true, false, true), "教程覆盖层存在时不应播放关间队伍移动");
            Require(!GameUiRoot.ShouldAnimateTowerTravelAfterBattle(false, true, false, false), "首领结算或战斗链停止时不应播放关间队伍移动");
        }

        private void TestLoadGameResetsCurrentTowerSubStage()
        {
            var directory = Path.Combine(Path.GetTempPath(), "supertower_regression_" + Guid.NewGuid().ToString("N"));
            var saveService = new SaveService(directory, "save.json");
            try
            {
                var runtime = CreateRuntime(saveService);
                var state = runtime.StartNewGame();
                state.CurrentStage = 5;
                state.StageProgress = 2;
                state.TowerNextStageReady = false;
                state.BattleCarryovers.Add(new CharacterBattleCarryoverState
                {
                    CharacterInstanceId = state.Characters[0].InstanceId,
                    CurrentHp = 1,
                });
                runtime.AutoTowers.SaveMirrorProgress(state);

                var save = runtime.SaveGame();
                Require(save.Success, "保存本层中途进度应成功");

                var loadedRuntime = CreateRuntime(saveService);
                var load = loadedRuntime.LoadGame();
                Require(load.Success, "读取本层中途进度应成功");
                Require(loadedRuntime.State.CurrentStage == 5, "重新进入游戏后当前层应保留");
                Require(loadedRuntime.State.StageProgress == 0, "重新进入游戏后应从本层第1小关开始");
                Require(!loadedRuntime.State.TowerNextStageReady, "未击败首领时重进游戏不应显示下一层按钮");
                Require(loadedRuntime.State.BattleCarryovers.Count == 0, "重新进入游戏后不应继承上次本层关间血量");

                var progress = loadedRuntime.AutoTowers.GetCurrentProgress(loadedRuntime.State);
                Require(progress.StageProgress == 0, "当前塔镜像进度也应重置到第1小关");
                Require(progress.BattleCarryovers.Count == 0, "当前塔镜像不应保留关间继承状态");

                var next = loadedRuntime.CreateMonsterBattle();
                Require(next.Setup != null && next.Setup.SubStageIndex == 1, "重新进入游戏后创建战斗应为本层第1小关");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private void TestChapterProgressPersists()
        {
            var directory = Path.Combine(Path.GetTempPath(), "supertower_regression_" + Guid.NewGuid().ToString("N"));
            var saveService = new SaveService(directory, "save.json");
            try
            {
                var runtime = CreateRuntime(saveService);
                runtime.StartNewGame();
                runtime.VisitChapterNode("node_forest_village");
                var wildResult = runtime.CompleteChapterWildNode("wild_forest_hellhound_weapon");
                Require(wildResult != null && wildResult.Success, "章节野外首领目标应能完成");

                var save = runtime.SaveGame();
                Require(save.Success, "章节进度保存应成功");

                var loadedRuntime = CreateRuntime(saveService);
                var load = loadedRuntime.LoadGame();
                Require(load.Success, "章节进度读取应成功");
                Require(loadedRuntime.State.CurrentChapterId == "chapter_forest_01", "读档后当前章节应保留");
                RequireSingleActiveChapterTask(loadedRuntime, "task_forest_warbear");
                RequireCompletedChapterTask(loadedRuntime, "task_forest_report");
                RequireCompletedChapterTask(loadedRuntime, "task_forest_hellhound");

                var wildProgress = loadedRuntime.State.ChapterWildNodeProgress.Find(item => item.WildNodeId == "wild_forest_hellhound_weapon");
                Require(wildProgress != null && wildProgress.ClearedBossCount == 1, "读档后章节野外首领完成次数应保留");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private void TestMonsterBattle()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            var run = runtime.RunMonsterBattle();
            Require(run.Battle != null, "灏忔€垬搴旇繑鍥炴垬鏂楃粨鏋?");
            Require(
                run.Battle.Status == BattleResultStatus.PlayerWin
                || run.Battle.Status == BattleResultStatus.EnemyWin
                || run.Battle.Status == BattleResultStatus.RoundLimitReached,
                "灏忔€垬鐘舵€佸簲鍚堟硶");
        }

        private void TestEnemyUnitScaling()
        {
            var factory = new CharacterInstanceFactory(store, 1001);
            var model = store.CharacterModels[0];
            var minEnemy = factory.CreateEnemyBattleCharacter(model.Id, 1, "Front", 1);
            var levelNineEnemy = factory.CreateEnemyBattleCharacter(model.Id, 9, "Front", 1);
            var levelTenEnemy = factory.CreateEnemyBattleCharacter(model.Id, 10, "Front", 1);
            var levelNineteenEnemy = factory.CreateEnemyBattleCharacter(model.Id, 19, "Front", 1);
            var levelThirtyEnemy = factory.CreateEnemyBattleCharacter(model.Id, 30, "Front", 1);
            var maxEnemy = factory.CreateEnemyBattleCharacter(model.Id, 99, "Front", 1);

            Require(Math.Abs(minEnemy.StatMultiplier - 1f) <= 0.001f, "1级怪物修正系数应为 100%");
            Require(Math.Abs(maxEnemy.StatMultiplier - 1f) <= 0.001f, "99级怪物不再使用等级线性修正");
            Require(maxEnemy.Level == 99, "敌方等级应允许到 99 级");
            Require(maxEnemy.GetSkillLevel(maxEnemy.SkillIds[0]) == 3, "99级敌方1技能应达到3级上限");
            Require(maxEnemy.GetSkillLevel(maxEnemy.SkillIds[1]) == 3, "99级敌方2技能应达到3级上限");
            Require(maxEnemy.GetSkillLevel(maxEnemy.SkillIds[2]) == 2, "99级敌方3技能应通过角色等级达到2级");
            Require(CharacterSkillService.GetSkillLevelUnlockText(2, 3) == "暂未开放", "3技能3级应显示暂未开放");
        }

        private void TestEarlyMonsterCountRamp()
        {
            var player = CreateBattleTestCharacter("early_count_player", "Defense", "Water", 1000, 100, 100);
            var players = new System.Collections.Generic.List<CharacterInstance> { player };
            var factory = new TowerBattleFactory(store, 1001);
            var expectedCounts = new[] { 1, 2, 3, 3, 3, 3, 3, 5 };
            for (var stage = 1; stage <= expectedCounts.Length; stage++)
            {
                var setup = factory.CreateMonsterBattle(stage, players);
                Require(GetEnemyUnitBudget(setup.Enemies) == expectedCounts[stage - 1], "第 " + stage + " 层小怪单位预算应匹配起始塔参考表");
            }

            Require(TowerStageRoute.GetEnemyLevelForUnit(4, 0) == 3, "第4层1号位敌人应为3级");
            Require(TowerStageRoute.GetEnemyLevelForUnit(4, 1) == 2, "第4层2号位敌人应为2级");
            Require(TowerStageRoute.GetEnemyLevelForUnit(8, 4) == 4, "第8层应铺满5只4级敌人");
            Require(TowerStageRoute.GetEnemyLevelForUnit(199, 0) == 99, "第199层前两只敌人应为99级");
            Require(TowerStageRoute.GetEnemyLevelForUnit(199, 2) == 99, "第199层后三只敌人应为99级");
            Require(TowerStageRoute.GetEnemyLevelForUnit(200, 0) == 99, "第200层敌人等级按角色上限限制到99级");
        }

        private void TestNewAccountFirstThreeTowerStages()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            Require(state.CurrentStage == 1 && state.StageProgress == 0 && !state.TowerNextStageReady, "新账号应从第1层第1小关开始");

            ClearCurrentTowerStageByBattles(runtime, 1);
            Require(state.CurrentStage == 1, "第1层首领胜利后应停在第1层等待下一层");
            Require(state.StageProgress == 0, "第1层首领胜利后本层进度应重置");
            Require(state.TowerNextStageReady, "第1层首领胜利后下一层按钮应可用");
            Require(!state.Characters.Exists(character => character.ModelId == "char_sw_water_howl"), "第1层不应奖励水霍尔");
            Require(HasInscription(state, "book_defense_t1_weapon_green", "Weapon"), "第1层首通应提供防御武器");
            Require(HasInscription(state, "book_defense_t1_top_green", "Top"), "第1层首通应提供防御上衣");
            Require(HasInscription(state, "book_defense_t1_bottom_green", "Bottom"), "stage 1 should drop defense bottom");
            Require(runtime.AdvanceTowerStage(), "第1层应能手动进入第2层");
            Require(state.CurrentStage == 2 && state.StageProgress == 0 && !state.TowerNextStageReady, "进入第2层后应从第1小关重新开始");

            ClearCurrentTowerStageByBattles(runtime, 2);
            Require(state.CurrentStage == 2, "第2层首领胜利后应停在第2层等待下一层");
            Require(state.TowerNextStageReady, "第2层首领胜利后下一层按钮应可用");
            Require(state.Characters.Exists(character => character.ModelId == "char_sw_water_howl"), "第2层首领应奖励水霍尔");
            Require(HasInscription(state, "book_support_t1_weapon_green", "Weapon"), "第2层首通应提供辅助武器");
            Require(HasInscription(state, "book_support_t1_top_green", "Top"), "第2层首通应提供辅助上衣");
            Require(HasInscription(state, "book_support_t1_bottom_green", "Bottom"), "stage 2 should drop support bottom");
            Require(runtime.AdvanceTowerStage(), "第2层应能手动进入第3层");
            Require(state.CurrentStage == 3 && state.StageProgress == 0 && !state.TowerNextStageReady, "进入第3层后应从第1小关重新开始");

            ClearCurrentTowerStageByBattles(runtime, 3);
            Require(state.CurrentStage == 3, "第3层首领胜利后应停在第3层等待下一层");
            Require(state.TowerNextStageReady, "第3层首领胜利后下一层按钮应可用");
            Require(HasInscription(state, "book_attack_t1_weapon_green", "Weapon"), "第3层首通应提供攻击武器");
            Require(HasInscription(state, "book_attack_t1_top_green", "Top"), "第3层首通应提供攻击上衣");
            Require(HasInscription(state, "book_attack_t1_bottom_green", "Bottom"), "stage 3 should drop attack bottom");
        }

        private static void ClearCurrentTowerStageByBattles(GameRuntimeFacade runtime, int expectedStage)
        {
            Require(runtime.State.CurrentStage == expectedStage, "当前应处于第 " + expectedStage + " 层");
            var monsterRounds = Math.Max(0, TowerStageRoute.GetSubStageCount(expectedStage) - 1);
            for (var i = 0; i < monsterRounds; i++)
            {
                Require(!runtime.CanChallengeBoss(), "第 " + expectedStage + " 层第 " + (i + 1) + " 小关前不应直接挑战首领");
                var run = runtime.RunMonsterBattle();
                Require(run.Battle != null, "第 " + expectedStage + " 层小怪战应生成战斗结果");
                Require(run.Battle.Status == BattleResultStatus.PlayerWin, "第 " + expectedStage + " 层小怪战应能胜利推进");
                Require(runtime.State.StageProgress == i + 1, "第 " + expectedStage + " 层小关胜利后进度应推进");
            }

            Require(runtime.CanChallengeBoss(), "第 " + expectedStage + " 层小关完成后应可挑战首领");
            var boss = runtime.RunBossBattle();
            Require(!boss.BossLocked, "第 " + expectedStage + " 层首领不应被锁定");
            Require(boss.Battle != null, "第 " + expectedStage + " 层首领战应生成战斗结果");
            Require(boss.Battle.Status == BattleResultStatus.PlayerWin, "第 " + expectedStage + " 层首领战应胜利");
            Require(runtime.CanAdvanceTowerStage(), "第 " + expectedStage + " 层首领胜利后应可进入下一层");
        }

        private void TestManualTowerBattleFlowAdvancesToBoss()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();

            var first = runtime.CreateMonsterBattle();
            Require(first.Setup != null && first.Setup.SubStageIndex == 1, "第1层首次创建应为第1小关");
            Require(first.Setup.EncounterType == TowerStageRoute.EncounterMonster, "第1层第1小关应为小怪战");
            Require(first.Battle != null && first.Battle.Status == BattleResultStatus.PlayerWin, "第1层第1小关应能胜利");

            runtime.SettleMonsterBattle(first.Battle);
            Require(state.StageProgress == 1, "第1层第1小关结算后应推进到已完成1个小关");
            Require(runtime.CanChallengeBoss(), "第1层第1小关胜利后应允许挑战首领");

            var guardedMonsterRoute = runtime.CreateMonsterBattle();
            Require(guardedMonsterRoute.Setup != null && guardedMonsterRoute.Setup.SubStageIndex == 2, "第1层已完成第1小关后，即使误走小怪创建路径也应落到第2小关");
            Require(guardedMonsterRoute.Setup.EncounterType == TowerStageRoute.EncounterBoss, "第1层已完成第1小关后，小怪创建路径不应再次生成小怪战");

            var second = runtime.CreateBossBattle();
            Require(!second.BossLocked, "第1层第2小关首领不应被锁定");
            Require(second.Setup != null && second.Setup.SubStageIndex == 2, "第1层下一场应创建第2小关");
            Require(second.Setup.EncounterType == TowerStageRoute.EncounterBoss, "第1层第2小关应为首领战");
        }

        private void TestChapterWildBattleFlowAdvancesToBoss()
        {
            var runtime = CreateRuntime();
            runtime.StartNewGame();
            var wildNodeId = "wild_forest_hellhound_weapon";

            var first = runtime.CreateChapterWildBattle(wildNodeId, 0);
            Require(first.Setup != null && first.Setup.SubStageIndex == 1, "章节野外第1场应创建第1小关");
            Require(first.Setup.EncounterType == TowerStageRoute.EncounterMonster, "章节野外第1小关应为小怪战");
            Require(first.Setup.Enemies != null && first.Setup.Enemies.Count == 2, "恶犬荒野普通战应生成2个敌方单位");
            RequireChapterWildFamilyPoolShape(first.Setup.Enemies, "hellhound");
            foreach (var enemy in first.Setup.Enemies)
            {
                Require(Math.Abs(enemy.HpStatMultiplier - 0.38f) <= 0.001f, "恶犬荒野普通怪生命应吃章节野外首点入场削弱系数");
                Require(Math.Abs(enemy.AtkStatMultiplier - 0.30f) <= 0.001f, "恶犬荒野普通怪攻击应吃章节野外首点入场削弱系数");
            }
            Require(first.Battle != null && first.Battle.Logs.Count > 0, "章节野外第1小关应生成可播放的战斗日志");

            var second = runtime.CreateChapterWildBattle(wildNodeId, 1);
            Require(second.Setup != null && second.Setup.SubStageIndex == 2, "章节野外第2场应创建第2小关");
            Require(second.Setup.EncounterType == TowerStageRoute.EncounterBoss, "恶犬荒野第2小关应进入首领关");
            Require(second.Setup.Enemies != null && second.Setup.Enemies.Count > 0 && second.Setup.Enemies[0].EnemyType == "首领", "章节野外最终小关应生成首领单位");
            Require(second.Setup.Enemies[0].ModelId.Contains("_hellhound") && (second.Setup.Enemies[0].Element == "Light" || second.Setup.Enemies[0].Element == "Dark"), "章节野外首领应使用本家族光暗属性角色");
            Require(Math.Abs(second.Setup.Enemies[0].HpStatMultiplier - 0.532f) <= 0.001f, "恶犬荒野首领生命应吃首领身份倍率和章节野外首点入场削弱系数");
            Require(Math.Abs(second.Setup.Enemies[0].AtkStatMultiplier - 0.33f) <= 0.001f, "恶犬荒野首领攻击应吃首领身份倍率和章节野外首点入场削弱系数");
            Require(second.Battle != null && second.Battle.Logs.Count > 0, "章节野外第2小关应生成可播放的战斗日志");

            var late = runtime.CreateChapterWildBattle("wild_forest_pixie_accessory", 0);
            Require(late.Setup.Enemies != null && late.Setup.Enemies.Count == 5, "第6个章节野外点普通战应生成5个敌方单位");
            foreach (var enemy in late.Setup.Enemies)
            {
                Require(Math.Abs(enemy.HpStatMultiplier - ResolveExpectedChapterWildFullEquipmentEquivalent(late.Setup.EncounterLevel, true)) <= 0.001f, "第6个章节野外点生命系数应锚定第一章橙装满装期望");
                Require(Math.Abs(enemy.AtkStatMultiplier - ResolveExpectedChapterWildFullEquipmentEquivalent(late.Setup.EncounterLevel, false)) <= 0.001f, "第6个章节野外点攻击系数应锚定第一章橙装满装期望");
            }
        }

        private void TestChapterWildFinalSettlementAdvancesQuest()
        {
            var runtime = CreateRuntime();
            runtime.StartNewGame();
            runtime.VisitChapterNode("node_forest_village");
            RequireSingleActiveChapterTask(runtime, "task_forest_hellhound");

            var wildNodeId = "wild_forest_hellhound_weapon";
            var first = runtime.CreateChapterWildBattle(wildNodeId, 0);
            Require(first.Battle != null && first.Battle.Status == BattleResultStatus.PlayerWin, "恶犬荒野第1小关应能胜利");

            var boss = runtime.CreateChapterWildBattle(wildNodeId, 1);
            Require(boss.Battle != null && boss.Battle.Status == BattleResultStatus.PlayerWin, "恶犬荒野首领应能胜利");
            var result = runtime.SettleChapterWildBattle(wildNodeId, boss.Battle);
            Require(result != null && result.Success, "恶犬荒野首领胜利结算应成功");
            RequireSingleActiveChapterTask(runtime, "task_forest_warbear");
            RequireCompletedChapterTask(runtime, "task_forest_hellhound");
        }

        private void TestChapterOneMainQuestChain()
        {
            var runtime = CreateRuntime();
            runtime.StartNewGame();

            RequireSingleActiveChapterTask(runtime, "task_forest_report");
            runtime.VisitChapterNode("node_forest_village");
            RequireSingleActiveChapterTask(runtime, "task_forest_hellhound");

            var wildTasks = new[]
            {
                ("wild_forest_hellhound_weapon", "task_forest_warbear"),
                ("wild_forest_warbear_chest", "task_forest_howl"),
                ("wild_forest_howl_pants", "task_forest_imp"),
                ("wild_forest_imp_shoes", "task_forest_vagabond"),
                ("wild_forest_vagabond_hands", "task_forest_pixie"),
                ("wild_forest_pixie_accessory", "task_forest_tower_trace"),
            };

            foreach (var step in wildTasks)
            {
                var result = runtime.CompleteChapterWildNode(step.Item1);
                Require(result != null && result.Success, "第一章主线野外目标应可完成：" + step.Item1);
                RequireSingleActiveChapterTask(runtime, step.Item2);
            }

            runtime.VisitChapterNode("node_forest_mine");
            RequireNoActiveChapterTask(runtime);
            RequireCompletedChapterTask(runtime, "task_forest_tower_trace");
        }

        private void RequireSingleActiveChapterTask(GameRuntimeFacade runtime, string taskId)
        {
            var overview = runtime.GetCurrentChapterOverview();
            var activeCount = 0;
            var found = false;
            foreach (var task in overview.Tasks)
            {
                if (task == null || task.Status != SuperTower.Runtime.Chapters.ChapterService.StatusActive)
                {
                    continue;
                }

                activeCount++;
                found = task.Record != null && task.Record.TaskId == taskId;
            }

            Require(activeCount == 1 && found, "当前应只有一个进行中的章节主线任务：" + taskId);
        }

        private void RequireNoActiveChapterTask(GameRuntimeFacade runtime)
        {
            var overview = runtime.GetCurrentChapterOverview();
            foreach (var task in overview.Tasks)
            {
                Require(task == null || task.Status != SuperTower.Runtime.Chapters.ChapterService.StatusActive, "第一章主线结束后不应继续存在进行中任务");
            }
        }

        private void RequireCompletedChapterTask(GameRuntimeFacade runtime, string taskId)
        {
            var overview = runtime.GetCurrentChapterOverview();
            foreach (var task in overview.Tasks)
            {
                if (task?.Record != null && task.Record.TaskId == taskId)
                {
                    Require(task.Status == SuperTower.Runtime.Chapters.ChapterService.StatusCompleted, "章节任务应已完成：" + taskId);
                    return;
                }
            }

            Require(false, "章节任务应存在：" + taskId);
        }

        private float ResolveExpectedChapterWildFullEquipmentEquivalent(int level, bool hp)
        {
            var qualityIds = new[] { "GREEN", "BLUE", "PURPLE", "ORANGE" };
            var total = 0f;
            var count = 0;
            foreach (var model in store.CharacterModels)
            {
                if (model == null || model.IsMonster || !model.PlayerObtainable || string.IsNullOrWhiteSpace(model.Profession))
                {
                    continue;
                }

                if (!store.CharacterInitRangeById.TryGetValue(model.InitRangeId, out var initRange))
                {
                    continue;
                }

                var naked = CharacterAttributeCalculator.CalculateStatsAtLevel(
                    new CharacterStats(initRange.HpMax, initRange.AtkMax, 0, initRange.SpdMax, initRange.CritRateMax, initRange.CritDamageMax, initRange.AccuracyMax, initRange.ResistanceMax),
                    new CharacterAptitudes(initRange.HpMax, initRange.AtkMax, 0, initRange.SpdMax, initRange.CritRateMax, initRange.CritDamageMax, initRange.AccuracyMax, initRange.ResistanceMax),
                    level);
                var baseStat = hp ? Math.Max(1, naked.Hp) : Math.Max(1, naked.Atk);
                var equipmentStat = 0f;
                for (var slot = 1; slot <= 6; slot++)
                {
                    var best = FindBestExpectedEquipmentBook(model.Profession, ResolveExpectedCurrentEquipmentTier(level), level, slot, qualityIds);
                    if (best != null)
                    {
                        equipmentStat += hp ? Math.Max(0f, best.MainMin) : Math.Max(0f, best.MainMax);
                    }
                }

                total += 1f + equipmentStat / baseStat + ResolveExpectedRelevantEquipmentAffixPercent(qualityIds);
                count++;
            }

            return count <= 0 ? 1f : RoundExpectedMultiplier(total / count);
        }

        private InscriptionBookRecord FindBestExpectedEquipmentBook(string profession, int currentTier, int level, int slot, string[] qualityIds)
        {
            InscriptionBookRecord best = null;
            foreach (var book in store.InscriptionBooks)
            {
                if (book == null
                    || !book.Enabled
                    || book.SlotNumber != slot
                    || !string.Equals(book.FamilyId, profession, StringComparison.Ordinal)
                    || ResolveExpectedEquipmentRequirementTier(book) != currentTier
                    || ResolveExpectedEquipmentTier(book) > level
                    || !ContainsExpectedQuality(qualityIds, book.QualityId))
                {
                    continue;
                }

                if (best == null || ExpectedEquipmentQualityRank(book.QualityId) > ExpectedEquipmentQualityRank(best.QualityId))
                {
                    best = book;
                }
            }

            return best;
        }

        private float ResolveExpectedRelevantEquipmentAffixPercent(string[] qualityIds)
        {
            var bestQuality = "GREEN";
            foreach (var qualityId in qualityIds)
            {
                if (ExpectedEquipmentQualityRank(qualityId) > ExpectedEquipmentQualityRank(bestQuality))
                {
                    bestQuality = qualityId;
                }
            }

            var affixCount = ExpectedEquipmentAffixCount(bestQuality);
            if (affixCount <= 0)
            {
                return 0f;
            }

            var maxPercent = ResolveExpectedConfigPermille("InscriptionAffixPercentMaxPermille", 180) / 1000f;
            var s = ResolveExpectedConfigPermille("InscriptionTierRateSPermille", 10);
            var a = ResolveExpectedConfigPermille("InscriptionTierRateAPermille", 30);
            var b = ResolveExpectedConfigPermille("InscriptionTierRateBPermille", 50);
            var c = ResolveExpectedConfigPermille("InscriptionTierRateCPermille", 80);
            var total = s + a + b + c;
            if (total <= 0)
            {
                return 0f;
            }

            var expectedPercent = maxPercent * (s * 0.9f + a * 0.7f + b * 0.5f + c * 0.3f) / total;
            return 6f * affixCount * expectedPercent / 7f;
        }

        private int ResolveExpectedConfigPermille(string id, int fallback)
        {
            return store.TryGetConfigInt(id, out var value) && value >= 0 ? value : fallback;
        }

        private static int ResolveExpectedCurrentEquipmentTier(int level)
        {
            return level < 10 ? 1 : Math.Min(90, (level / 10) * 10);
        }

        private static int ResolveExpectedEquipmentTier(InscriptionBookRecord record)
        {
            return record != null && int.TryParse(record.Tier, out var tier) ? Math.Max(1, tier) : 1;
        }

        private static int ResolveExpectedEquipmentRequirementTier(InscriptionBookRecord record)
        {
            return Math.Max(1, ResolveExpectedEquipmentTier(record) - ExpectedEquipmentQualityOffset(record?.QualityId));
        }

        private static int ExpectedEquipmentQualityOffset(string qualityId)
        {
            switch (qualityId)
            {
                case "BLUE": return 3;
                case "PURPLE": return 5;
                case "ORANGE": return 7;
                default: return 0;
            }
        }

        private static int ExpectedEquipmentQualityRank(string qualityId)
        {
            switch (qualityId)
            {
                case "ORANGE": return 4;
                case "PURPLE": return 3;
                case "BLUE": return 2;
                default: return 1;
            }
        }

        private static int ExpectedEquipmentAffixCount(string qualityId)
        {
            switch (qualityId)
            {
                case "ORANGE": return 3;
                case "PURPLE": return 2;
                case "BLUE": return 1;
                default: return 0;
            }
        }

        private static bool ContainsExpectedQuality(string[] qualityIds, string qualityId)
        {
            foreach (var item in qualityIds)
            {
                if (string.Equals(item.Trim(), qualityId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static float RoundExpectedMultiplier(float value)
        {
            return (float)Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        private void RequireChapterWildFamilyPoolShape(List<CharacterInstance> enemies, string familyKey)
        {
            var familyCount = 0;
            var monsterCount = 0;
            var familyElements = new HashSet<string>(StringComparer.Ordinal);
            foreach (var enemy in enemies)
            {
                Require(store.CharacterModelById.TryGetValue(enemy.ModelId, out var model), "章节野外敌人模板应存在：" + enemy.ModelId);
                if (model.IsMonster)
                {
                    monsterCount++;
                    continue;
                }

                Require(enemy.ModelId.Contains("_" + familyKey), "章节野外家族角色必须来自当前地块家族：" + enemy.ModelId);
                Require(enemy.Element != "Light" && enemy.Element != "Dark", "章节野外普通家族怪不能出现光暗：" + enemy.ModelId);
                Require(!familyElements.Contains(enemy.Element), "章节野外普通家族怪水火风元素不能重复：" + enemy.ModelId);
                familyElements.Add(enemy.Element);
                familyCount++;
            }

            Require(familyCount >= 1 && familyCount <= 3, "章节野外普通战应出现1-3只本家族角色");
            Require(monsterCount >= 1, "章节野外普通战至少应出现1只专属怪补位");
        }

        private void TestChapterWildLevelAndCountRamp()
        {
            var expectedOffsets = new[]
            {
                new[] { 0, 1 },
                new[] { 2, 3 },
                new[] { 3, 4 },
                new[] { 5, 6 },
                new[] { 7, 8 },
                new[] { 8, 9 },
            };
            var expectedEnemyCounts = new[] { 2, 3, 4, 5, 5, 5 };

            foreach (var chapter in store.ChapterDefinitions)
            {
                if (chapter == null)
                {
                    continue;
                }

                Require(store.ChapterWildNodesByChapterId.TryGetValue(chapter.ChapterId, out var wildNodes), "章节应有野外点：" + chapter.ChapterId);
                wildNodes.Sort((left, right) => left.TargetEquipmentSlot.CompareTo(right.TargetEquipmentSlot));
                Require(wildNodes.Count == 6, "章节应配置6个野外刷怪点：" + chapter.ChapterId);

                for (var i = 0; i < expectedOffsets.Length; i++)
                {
                    var wildNode = wildNodes[i];
                    var expectedMin = Math.Min(chapter.LevelMax, chapter.LevelMin + expectedOffsets[i][0]);
                    var expectedMax = Math.Min(chapter.LevelMax, chapter.LevelMin + expectedOffsets[i][1]);
                    Require(wildNode.RecommendedLevelMin == expectedMin, "章节野外推荐等级下限应逐点递进：" + wildNode.WildNodeId);
                    Require(wildNode.RecommendedLevelMax == expectedMax, "章节野外推荐等级上限应逐点递进：" + wildNode.WildNodeId);
                    Require(store.ChapterWildEnemyPoolsByPoolId.TryGetValue(wildNode.EnemyPoolId, out var pool), "章节野外敌人池应存在：" + wildNode.EnemyPoolId);
                    foreach (var enemy in pool)
                    {
                        Require(enemy.MinLevel == expectedMin, "章节野外敌人池等级下限应跟随推荐等级：" + wildNode.WildNodeId);
                        Require(enemy.MaxLevel == expectedMax, "章节野外敌人池等级上限应跟随推荐等级：" + wildNode.WildNodeId);
                        if (enemy.PoolRole == "FamilyNormal" || enemy.PoolRole == "MonsterFill")
                        {
                            Require(enemy.MaxCount == expectedEnemyCounts[i], "章节野外普通战人数应逐点递进：" + wildNode.WildNodeId);
                        }
                    }
                }
            }
        }

        private void TestRepeatClearedTowerStageReachesBoss()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();

            ClearCurrentTowerStageByBattles(runtime, 1);
            Require(state.CurrentStage == 1, "首领胜利后应停留在当前层");
            Require(state.TowerNextStageReady, "首领胜利后下一层按钮应可用");
            Require(state.StageProgress == 0, "首领胜利后重复刷应从本层第1小关开始");

            var repeatMonster = runtime.RunMonsterBattle();
            Require(repeatMonster.Setup != null && repeatMonster.Setup.SubStageIndex == 1, "重复刷当前层应先进入第1小关");
            Require(repeatMonster.Battle != null && repeatMonster.Battle.Status == BattleResultStatus.PlayerWin, "重复刷第1小关应可胜利");
            Require(state.TowerNextStageReady, "重复刷小怪不应取消下一层按钮状态");
            Require(runtime.CanChallengeBoss(), "重复刷小怪进度满足后应允许首领战");

            var repeatBoss = runtime.CreateBossBattle();
            Require(!repeatBoss.BossLocked, "重复刷当前层不应锁住首领战");
            Require(repeatBoss.Setup != null && repeatBoss.Setup.EncounterType == TowerStageRoute.EncounterBoss, "重复刷当前层应进入首领战");
            Require(repeatBoss.Setup.SubStageIndex == 2, "第1层重复刷首领应是第2小关");
        }

        private void TestDefenseMonstersStayFrontRow()
        {
            var player = CreateBattleTestCharacter("monster_row_player", "Defense", "Water", 1000, 100, 100);
            var players = new System.Collections.Generic.List<CharacterInstance> { player };
            for (var seed = 1; seed <= 40; seed++)
            {
                var factory = new TowerBattleFactory(store, seed);
                for (var stage = 1; stage <= 12; stage++)
                {
                    var setup = factory.CreateMonsterBattle(stage, players);
                    foreach (var enemy in setup.Enemies)
                    {
                        if (enemy.Profession != "Defense")
                        {
                            continue;
                        }

                        Require(enemy.Row == "Front", "防御职业小怪只能出现在前排");
                    }
                }
            }
        }

        private void TestStageFiveThirdProgressResolvesBoss()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            state.CurrentStage = 5;
            Require(TowerStageRoute.GetSubStageCount(5) == 3, "Stage 5 should have 3 substages");
            Require(TowerStageRoute.GetEncounterType(5, 0) == TowerStageRoute.EncounterMonster, "Stage 5-1 should be a monster encounter");
            Require(TowerStageRoute.GetEncounterType(5, 1) == TowerStageRoute.EncounterMonster, "Stage 5-2 should be a monster encounter");
            Require(TowerStageRoute.GetEncounterType(5, 2) == TowerStageRoute.EncounterBoss, "Stage 5-3 should be a boss encounter");
            Require(TowerStageRoute.GetSubStageCount(10) == 4, "Stage 10 should have 4 substages");
            Require(TowerStageRoute.GetEncounterType(10, 1) == TowerStageRoute.EncounterElite, "Only 4-substage routes should place an elite at the second substage");
            state.StageProgress = Math.Max(0, TowerStageRoute.GetSubStageCount(5) - 1);
            state.TowerNextStageReady = false;

            Require(state.StageProgress == 2, "第5层第三进度前应表示已完成2个小关");
            Require(runtime.CanChallengeBoss(), "第5层第三进度应允许挑战首领");

            var boss = runtime.CreateBossBattle();
            Require(!boss.BossLocked, "第5层第三进度不应锁住首领战");
            Require(boss.Setup != null && boss.Setup.SubStageIndex == 3, "第5层第三进度应创建第3小关首领战");
            Require(boss.Battle != null && boss.Battle.Status == BattleResultStatus.PlayerWin, "第5层首领战应能被当前教程队伍击败");

            var reward = runtime.SettleBossBattle(boss.Battle);
            Require(reward != null, "第5层首领战结算应返回奖励");
            Require(state.CurrentStage == 5, "第5层首领战胜利后应停留本层等待下一层按钮");
            Require(state.StageProgress == 0, "第5层首领战胜利后本层进度应清零");
            Require(state.TowerNextStageReady, "第5层首领战胜利后应显示下一层按钮");
            Require(runtime.CanAdvanceTowerStage(), "第5层首领战胜利后应允许点击下一层");
        }

        private void TestEncounterGenerationAndRewards()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            var win = new BattleResult { Status = BattleResultStatus.PlayerWin, EncounterType = "Monster" };
            var startGold = state.Gold;
            var startStackableTotal = CountStackableItems(state);
            var monsterReward = runtime.SettleMonsterBattle(win);
            Require(monsterReward.Gold == 20, "1层起始塔小怪金币应为基础金币 10 的 2 倍");
            Require(state.Gold == startGold + monsterReward.Gold, "小怪金币应写入账号");
            Require(CountStackableItems(state) == startStackableTotal + 5, "1层起始塔小怪应掉落 5 个随机元素材料");
            state.StageProgress = 0;
            var repeatGoldBefore = state.Gold;
            var repeatMonsterReward = runtime.SettleMonsterBattle(win);
            Require(repeatMonsterReward.Gold == 20, "1层起始塔重复小怪金币应保持基础金币 2 倍");
            Require(state.Gold == repeatGoldBefore + repeatMonsterReward.Gold, "重复小怪金币应写入账号");
            Require(runtime.CanChallengeBoss(), "打完首领前最后一个小关后应进入可挑战首领状态");
            Require(!runtime.CanAdvanceTowerStage(), "首领胜利前不应进入下一层状态");

            state.StageProgress = Math.Max(0, TowerStageRoute.GetSubStageCount(state.CurrentStage) - 1);
            var goldBeforeBoss = state.Gold;
            var diamondBeforeBoss = state.Diamond;
            var bossReward = runtime.SettleBossBattle(new BattleResult { Status = BattleResultStatus.PlayerWin, EncounterType = "Boss" });
            Require(bossReward.Gold == 20, "1层起始塔 BOSS 金币应为基础金币 10 的 2 倍");
            Require(bossReward.Diamond == 50, "所有塔每层首通钻石应为 50");
            Require(!bossReward.StageAdvanced, "BOSS 结算本身不直接改层，由 UI 决定自动或手动进层");
            Require(bossReward.NextStageReady, "第1层 BOSS 胜利后应标记可以手动进入下一层");
            Require(state.CurrentStage == 1, "第1层 BOSS 胜利后仍应停留在当前层等待教学按钮");
            Require(state.TowerNextStageReady, "第1层 BOSS 胜利后下一层按钮应可用");
            Require(state.Gold == goldBeforeBoss + bossReward.Gold, "BOSS 金币应写入账号");
            Require(state.Diamond == diamondBeforeBoss + 50, "BOSS 首通钻石应写入账号");
            Require(bossReward.Characters.Count == 0, "第 1 层 BOSS 不应固定掉落角色");
            Require(runtime.CanAdvanceTowerStage(), "第1层首领胜利后应等待玩家点击下一层");
            runtime.AdvanceTowerStage();

            state.StageProgress = Math.Max(0, TowerStageRoute.GetSubStageCount(2) - 1);
            state.TowerNextStageReady = false;
            runtime.SettleBossBattle(new BattleResult { Status = BattleResultStatus.PlayerWin, EncounterType = TowerStageRoute.EncounterBoss });
            Require(state.CurrentStage == 2, "第2层首领胜利后仍应停留本层等待点击下一层");
            Require(state.TowerNextStageReady, "第2层首领胜利后应显示下一层按钮");
            Require(runtime.AdvanceTowerStage(), "第2层首领胜利后应允许玩家点击下一层");
            Require(state.CurrentStage == 3, "点击下一层后应到第3层");

            state.CurrentStage = 4;
            state.StageProgress = Math.Max(0, TowerStageRoute.GetSubStageCount(4) - 1);
            state.TowerNextStageReady = false;
            runtime.SettleBossBattle(new BattleResult { Status = BattleResultStatus.EnemyWin, EncounterType = TowerStageRoute.EncounterBoss });
            Require(state.StageProgress == 0, "首领挑战失败后应回到本层第1小关");
            state.StageProgress = Math.Max(0, TowerStageRoute.GetSubStageCount(4) - 1);
            runtime.SettleBossBattle(new BattleResult { Status = BattleResultStatus.PlayerWin, EncounterType = TowerStageRoute.EncounterBoss });
            Require(state.TowerNextStageReady, "击败首领后应显示下一层按钮");
            Require(state.CurrentStage == 4, "击败首领后未点击下一层前应停留本层");

            RequireFindEliteEncounter();
        }

        private void TestTutorialMilestones()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();

            ClearTowerStage(runtime, 1);
            Require(state.TowerNextStageReady, "stage 1 boss clear should enable next-stage button");
            Require(!state.Characters.Exists(character => character.ModelId == "char_sw_water_howl"), "stage 1 should not reward water howl");
            Require(HasInscription(state, "book_defense_t1_weapon_green", "Weapon"), "stage 1 should drop defense weapon");
            Require(HasInscription(state, "book_defense_t1_top_green", "Top"), "stage 1 should drop defense top");
            Require(HasInscription(state, "book_defense_t1_bottom_green", "Bottom"), "stage 1 should drop defense bottom");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 2);
            Require(state.Characters.Exists(character => character.ModelId == "char_sw_water_howl"), "stage 2 should reward water howl");
            Require(HasInscription(state, "book_support_t1_weapon_green", "Weapon"), "stage 2 should drop support weapon");
            Require(HasInscription(state, "book_support_t1_top_green", "Top"), "stage 2 should drop support top");
            Require(HasInscription(state, "book_support_t1_bottom_green", "Bottom"), "stage 2 should drop support bottom");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 3);
            Require(HasInscription(state, "book_attack_t1_weapon_green", "Weapon"), "stage 3 should drop attack weapon");
            Require(HasInscription(state, "book_attack_t1_top_green", "Top"), "stage 3 should drop attack top");
            Require(HasInscription(state, "book_attack_t1_bottom_green", "Bottom"), "stage 3 should drop attack bottom");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 4);
            var fireWarbear = state.Characters.Find(character => character.ModelId == "char_sw_fire_warbear");
            Require(fireWarbear != null, "stage 4 should reward fire warbear");
            Require(fireWarbear.Row == "Back" && fireWarbear.Column == 3, "fire warbear should start from back slot for tutorial drag");
            Require(HasInscription(state, "book_defense_t1_weapon_green", "Weapon"), "stage 4 should drop second defense weapon");
            Require(HasInscription(state, "book_defense_t1_top_green", "Top"), "stage 4 should drop second defense top");
            Require(HasInscription(state, "book_defense_t1_bottom_green", "Bottom"), "stage 4 should drop second defense bottom");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 5);
            Require(HasInscription(state, "book_defense_t1_shoes_green", "Shoes"), "stage 5 should drop defense shoes");
            Require(HasInscription(state, "book_defense_t1_hands_green", "Hands"), "stage 5 should drop defense hands");
            Require(HasInscription(state, "book_defense_t1_accessory_green", "Accessory"), "stage 5 should drop defense accessory");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 6);
            Require(state.Characters.Exists(character => character.ModelId == "char_sw_wind_imp"), "stage 6 should reward wind imp");
            Require(HasInscription(state, "book_attack_t1_weapon_green", "Weapon"), "stage 6 should drop second attack weapon");
            Require(HasInscription(state, "book_attack_t1_top_green", "Top"), "stage 6 should drop second attack top");
            Require(HasInscription(state, "book_attack_t1_bottom_green", "Bottom"), "stage 6 should drop second attack bottom");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 7);
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 8);
            Require(HasInscription(state, "book_support_t1_shoes_green", "Shoes"), "stage 8 should continue support equipment fill");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 9);
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 10);
            Require(!state.Characters.Exists(character => character.ModelId == "char_sw_water_imp"), "stage 10 should no longer reward old water imp tutorial character");
        }
        private static void ClearTowerStage(GameRuntimeFacade runtime, int stage)
        {
            runtime.State.CurrentStage = stage;
            runtime.State.StageProgress = Math.Max(0, TowerStageRoute.GetSubStageCount(stage) - 1);
            runtime.State.TowerNextStageReady = false;
            var reward = runtime.SettleBossBattle(new BattleResult { Status = BattleResultStatus.PlayerWin, EncounterType = TowerStageRoute.EncounterBoss });
            Require(reward != null, "首领结算应返回奖励");
            Require(runtime.State.TowerNextStageReady, "第 " + stage + " 层首领结算后应进入可下一层状态");
        }

        private void TestStarterEquipmentDropsSatisfyTutorial()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            var expectedByStage = new Dictionary<int, string[]>
            {
                { 1, new[] { "book_defense_t1_weapon_green", "book_defense_t1_top_green", "book_defense_t1_bottom_green" } },
                { 2, new[] { "book_support_t1_weapon_green", "book_support_t1_top_green", "book_support_t1_bottom_green" } },
                { 3, new[] { "book_attack_t1_weapon_green", "book_attack_t1_top_green", "book_attack_t1_bottom_green" } },
                { 4, new[] { "book_defense_t1_weapon_green", "book_defense_t1_top_green", "book_defense_t1_bottom_green" } },
                { 5, new[] { "book_defense_t1_shoes_green", "book_defense_t1_hands_green", "book_defense_t1_accessory_green" } },
                { 6, new[] { "book_attack_t1_weapon_green", "book_attack_t1_top_green", "book_attack_t1_bottom_green" } },
            };

            var previousCount = state.Inscriptions.Count;
            for (var stage = 1; stage <= 6; stage++)
            {
                ClearTowerStage(runtime, stage);
                var expected = expectedByStage[stage];
                Require(state.Inscriptions.Count == previousCount + expected.Length, "前期教程层首通应掉落该层配置的全部固定装备");
                for (var i = 0; i < expected.Length; i++)
                {
                    Require(state.Inscriptions[previousCount + i].TemplateId == expected[i], "starter tutorial drop mismatch: " + expected[i]);
                }

                previousCount = state.Inscriptions.Count;
                if (stage < 6)
                {
                    runtime.AdvanceTowerStage();
                }
            }
        }

        private void TestForcedTutorialStagesAreWinnable()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();

            for (var stage = 1; stage <= 6; stage++)
            {
                ApplyForcedTutorialPreparation(runtime, stage);
                var plan = runtime.TowerProgress.CreateStageRunPlan(state);
                Require(plan.Success, "第 " + stage + " 层强制新手引导战斗流程应可通关：" + plan.StopReason);
                foreach (var record in plan.Records)
                {
                    Require(record.Battle != null, "第 " + stage + " 层应生成战斗记录");
                    Require(record.Battle.Status == BattleResultStatus.PlayerWin, "第 " + stage + " 层第 " + record.SubStageIndex + " 小关不应战败");
                }

                ClearTowerStage(runtime, stage);
                if (stage < 6)
                {
                    Require(runtime.AdvanceTowerStage(), "第 " + stage + " 层强制教程胜利后应能进入下一层");
                }
            }
        }

        private void TestBreakthroughRequiresFullEquipmentTier()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            var character = state.Characters.Find(item => item.ModelId == "char_sw_wind_vagabond");
            Require(character != null, "starter wind vagabond should exist");
            PrepareTutorialCharacter(runtime, "char_sw_wind_vagabond", 9, new[] { "book_defense_t1_weapon_green", "book_defense_t1_top_green", "book_defense_t1_bottom_green" });

            state.StackableItems.RemoveAll(item => item != null && item.ItemId == runtime.Training.GetElementMaterialItemId(character.Element));
            AddStackableItem(state, runtime.Training.GetElementMaterialItemId(character.Element), 1);
            var blocked = runtime.TrainCharacter(character.InstanceId);
            Require(!blocked.Success && blocked.Reason == "TXT_TRAINING_ERROR_BREAKTHROUGH_EQUIPMENT_REQUIRED", "9 to 10 breakthrough should require all six tier-1 equipment pieces");

            EquipTutorialTemplates(runtime, character, new[] { "book_defense_t1_shoes_green", "book_defense_t1_hands_green", "book_defense_t1_accessory_green" });
            AddStackableItem(state, runtime.Training.GetElementMaterialItemId(character.Element), 1);
            var breakthrough = runtime.TrainCharacter(character.InstanceId);
            Require(breakthrough.Success, "full tier-1 equipment should allow 9 to 10 breakthrough");
            Require(breakthrough.BreakthroughEquipmentTier == 1, "breakthrough result should report absorbed tier-1 equipment");
            Require(character.Level == 10, "breakthrough should raise character to level 10");
            Require(!runtime.Inventory.HasFullEquipmentTier(character, 1), "breakthrough should absorb and clear old tier equipment");
        }

        private static void ApplyForcedTutorialPreparation(GameRuntimeFacade runtime, int stage)
        {
            var state = runtime.State;
            state.CurrentStage = stage;
            state.StageProgress = 0;
            state.TowerNextStageReady = false;
            state.BattleCarryovers.Clear();

            if (stage >= 2)
            {
                PrepareTutorialCharacter(runtime, "char_sw_wind_vagabond", 5, new[] { "book_defense_t1_weapon_green", "book_defense_t1_top_green", "book_defense_t1_bottom_green" });
            }

            if (stage >= 3)
            {
                EnsureTutorialCharacter(runtime, "char_sw_water_howl");
                PrepareTutorialCharacter(runtime, "char_sw_water_howl", 5, new[] { "book_support_t1_weapon_green", "book_support_t1_top_green", "book_support_t1_bottom_green" });
            }

            if (stage >= 4)
            {
                PrepareTutorialCharacter(runtime, "char_sw_fire_hellhound", 5, new[] { "book_attack_t1_weapon_green", "book_attack_t1_top_green", "book_attack_t1_bottom_green" });
            }

            if (stage >= 5)
            {
                EnsureTutorialCharacter(runtime, "char_sw_fire_warbear");
                PrepareTutorialCharacter(runtime, "char_sw_fire_warbear", 5, new[] { "book_defense_t1_weapon_green", "book_defense_t1_top_green", "book_defense_t1_bottom_green" });
            }

            if (stage >= 6)
            {
                PrepareTutorialCharacter(runtime, "char_sw_wind_vagabond", 10, new[] { "book_defense_t1_weapon_green", "book_defense_t1_top_green", "book_defense_t1_bottom_green", "book_defense_t1_shoes_green", "book_defense_t1_hands_green", "book_defense_t1_accessory_green" });
            }
        }

        private static CharacterInstance EnsureTutorialCharacter(GameRuntimeFacade runtime, string modelId)
        {
            var state = runtime.State;
            var character = state.Characters.Find(item => item.ModelId == modelId);
            if (character != null)
            {
                return character;
            }

            var factory = new CharacterInstanceFactory(runtime.Store, 1001 + state.Characters.Count);
            character = factory.CreateFromModel(modelId, 1);
            character.TeamSlot = state.Characters.Count + 1;
            character.Row = "Back";
            character.Column = Math.Min(3, state.Characters.Count + 1);
            state.Characters.Add(character);
            state.NextCharacterInstanceIndex = Math.Max(state.NextCharacterInstanceIndex, state.Characters.Count);
            return character;
        }

        private static void PrepareTutorialCharacter(GameRuntimeFacade runtime, string modelId, int targetLevel, string[] equipmentTemplateIds)
        {
            var character = EnsureTutorialCharacter(runtime, modelId);
            var preBreakthroughTarget = targetLevel % 10 == 0 ? Math.Max(character.Level, targetLevel - 1) : targetLevel;
            while (character.Level < preBreakthroughTarget)
            {
                var materialCost = runtime.Training.GetUpgradeMaterialCost(character.Level);
                if (materialCost > 0)
                {
                    AddStackableItem(runtime.State, runtime.Training.GetElementMaterialItemId(character.Element), materialCost);
                }
                else
                {
                    runtime.State.Gold += runtime.Training.GetUpgradeGoldCost(character.Level);
                }

                var train = runtime.TrainCharacter(character.InstanceId);
                Require(train.Success, "tutorial character should level to target: " + modelId + " Lv." + preBreakthroughTarget);
            }

            if (equipmentTemplateIds != null)
            {
                EquipTutorialTemplates(runtime, character, equipmentTemplateIds);
            }

            while (character.Level < targetLevel)
            {
                var materialCost = runtime.Training.GetUpgradeMaterialCost(character.Level);
                if (materialCost > 0)
                {
                    AddStackableItem(runtime.State, runtime.Training.GetElementMaterialItemId(character.Element), materialCost);
                }
                else
                {
                    runtime.State.Gold += runtime.Training.GetUpgradeGoldCost(character.Level);
                }

                var train = runtime.TrainCharacter(character.InstanceId);
                Require(train.Success, "tutorial character should level to target: " + modelId + " Lv." + targetLevel);
            }
        }

        private static void EquipTutorialTemplates(GameRuntimeFacade runtime, CharacterInstance character, string[] equipmentTemplateIds)
        {
            if (runtime == null || character == null || equipmentTemplateIds == null)
            {
                return;
            }

            foreach (var templateId in equipmentTemplateIds)
            {
                if (HasEquippedInscription(character, templateId))
                {
                    continue;
                }

                Require(runtime.Store.InscriptionBookById.TryGetValue(templateId, out var template), "缺少教程装备模板：" + templateId);
                var inscription = runtime.Inventory.CreateInscriptionInstance(runtime.State, template);
                runtime.State.Inscriptions.Add(inscription);
                var equip = runtime.UseInscriptionInSlot(inscription.InstanceId, character.InstanceId, template.SlotNumber);
                Require(equip.Success, "教程装备应能穿戴：" + templateId);
            }
        }

        private static bool HasEquippedInscription(CharacterInstance character, string templateId)
        {
            if (character == null || character.InscriptionSlots == null)
            {
                return false;
            }

            foreach (var slot in character.InscriptionSlots)
            {
                if (slot != null && slot.TemplateId == templateId)
                {
                    return true;
                }
            }

            return false;
        }

        private static void AddStackableItem(PlayerRuntimeState state, string itemId, int count)
        {
            if (state == null || string.IsNullOrWhiteSpace(itemId) || count <= 0)
            {
                return;
            }

            state.StackableItems = state.StackableItems ?? new List<StackableItemState>();
            var item = state.StackableItems.Find(entry => entry != null && entry.ItemId == itemId);
            if (item == null)
            {
                state.StackableItems.Add(new StackableItemState { ItemId = itemId, Count = count });
                return;
            }

            item.Count += count;
        }

        private void RequireFindEliteEncounter()
        {
            var player = CreateBattleTestCharacter("encounter_player", "Defense", "Water", 1000, 100, 100);
            for (var seed = 1; seed <= 200; seed++)
            {
                var factory = new TowerBattleFactory(store, seed);
                var setup = factory.CreateMonsterBattle(10, 1, new System.Collections.Generic.List<CharacterInstance> { player });
                var elite = setup.Enemies.Find(enemy => enemy.EnemyType == "精英");
                if (elite == null)
                {
                    continue;
                }

                Require(setup.EncounterType == TowerStageRoute.EncounterElite, "精英单位应出现在精英战");
                Require(GetEnemyUnitBudget(setup.Enemies) == 5, "含精英的精英战仍应保持 5 单位预算");
                Require(elite.Element == "Light" || elite.Element == "Dark", "精英怪应来自光/暗元素");
                RequireTryGetDefaultTowerSubStage(10, 2, out var stageTenEliteSubStage);
                Require(Math.Abs(elite.HpStatMultiplier - stageTenEliteSubStage.EnemyHpMultiplier * 2f) <= 0.001f, "精英生命修正应为 2倍身份倍率乘第 10 层第 2 小关系数");
                Require(Math.Abs(elite.AtkStatMultiplier - stageTenEliteSubStage.EnemyAtkMultiplier * 1.5f) <= 0.001f, "精英攻击修正应为 1.5倍身份倍率乘第 10 层第 2 小关系数");
                Require(Math.Abs(elite.DefStatMultiplier - 1f) <= 0.001f, "精英历史防御倍率兼容字段应保持默认值");
                Require(Math.Abs(elite.SpdStatMultiplier - 1f) <= 0.001f, "精英速度不应额外修正");
                foreach (var enemy in setup.Enemies)
                {
                    if (enemy.EnemyType == "精英")
                    {
                        continue;
                    }

                    Require(enemy.Element != "Light" && enemy.Element != "Dark", "普通小怪不能来自光/暗元素");
                }

                return;
            }

            throw new InvalidOperationException("未能在固定种子范围内生成精英单位");
        }

        private static bool HasInscription(PlayerRuntimeState state, string templateId)
        {
            if (state == null || state.Inscriptions == null)
            {
                return false;
            }

            foreach (var inscription in state.Inscriptions)
            {
                if (inscription != null && inscription.TemplateId == templateId)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasInscription(PlayerRuntimeState state, string templateId, string inscriptionType)
        {
            if (state == null || state.Inscriptions == null)
            {
                return false;
            }

            foreach (var inscription in state.Inscriptions)
            {
                if (inscription != null
                    && inscription.TemplateId == templateId
                    && inscription.InscriptionType == inscriptionType)
                {
                    return true;
                }
            }

            return false;
        }

        private void RequireBossEncounterShape()
        {
            var player = CreateBattleTestCharacter("boss_shape_player", "Defense", "Water", 1000, 100, 100);
            var factory = new TowerBattleFactory(store, 1001);
            var setup = factory.CreateBossBattle(1, new System.Collections.Generic.List<CharacterInstance> { player });
            Require(setup.Enemies.Count == 3, "BOSS 战应生成 1 个首领 + 2 个小怪");
            Require(setup.Enemies[0].EnemyType == "首领", "BOSS 战敌人类型应为首领");
            Require(setup.Enemies[0].ModelId.StartsWith("char_sw_", StringComparison.Ordinal), "BOSS 应来自复刻角色池");
            Require(setup.Enemies[0].Element == "Light" || setup.Enemies[0].Element == "Dark", "BOSS 只能是光或暗元素");
            Require(Math.Abs(setup.Enemies[0].HpStatMultiplier - 0.78f) <= 0.001f, "第 1 层首领生命应为 2.5倍身份倍率、40% 早期修正和第 1 层小关系数");
            Require(Math.Abs(setup.Enemies[0].AtkStatMultiplier - 0.49f) <= 0.001f, "第 1 层首领攻击应为 1.75倍身份倍率、40% 早期修正和第 1 层小关系数");
            Require(Math.Abs(setup.Enemies[0].DefStatMultiplier - 1f) <= 0.001f, "第 1 层首领历史防御倍率兼容字段应保持默认值");
            Require(Math.Abs(setup.Enemies[0].SpdStatMultiplier - 1f) <= 0.001f, "BOSS 速度不应额外修正");
            for (var i = 1; i < setup.Enemies.Count; i++)
            {
                Require(setup.Enemies[i].EnemyType == "小怪", "BOSS 战随从应为小怪");
                Require(setup.Enemies[i].Element != "Light" && setup.Enemies[i].Element != "Dark", "BOSS 战随从不能来自光/暗元素");
                Require(Math.Abs(setup.Enemies[i].HpStatMultiplier - 0.312f) <= 0.001f, "第 1 层 BOSS 战随从应吃 40% 早期修正和第 1 层小关系数");
                Require(Math.Abs(setup.Enemies[i].AtkStatMultiplier - 0.28f) <= 0.001f, "第 1 层 BOSS 战随从应吃 40% 早期修正和第 1 层小关系数");
                Require(Math.Abs(setup.Enemies[i].DefStatMultiplier - 1f) <= 0.001f, "第 1 层 BOSS 战随从历史防御倍率兼容字段应保持默认值");
            }

            var stageSix = factory.CreateBossBattle(6, new System.Collections.Generic.List<CharacterInstance> { player });
            RequireTryGetDefaultTowerSubStage(6, 2, out var stageSixBossSubStage);
            Require(stageSix.Enemies.Count == 3, "第 6 层 BOSS 战也应生成 1 个首领 + 2 个小怪");
            Require(Math.Abs(stageSix.Enemies[0].HpStatMultiplier - stageSixBossSubStage.EnemyHpMultiplier * 2.5f) <= 0.001f, "第 6 层首领生命应使用完整 2.5倍身份倍率乘第 6 层小关系数");
            Require(Math.Abs(stageSix.Enemies[0].AtkStatMultiplier - stageSixBossSubStage.EnemyAtkMultiplier * 1.75f) <= 0.001f, "第 6 层首领攻击应使用 1.75倍身份倍率乘第 6 层小关系数");
            Require(Math.Abs(stageSix.Enemies[0].DefStatMultiplier - 1f) <= 0.001f, "第 6 层首领历史防御倍率兼容字段应保持默认值");
            Require(Math.Abs(stageSix.Enemies[1].HpStatMultiplier - stageSixBossSubStage.EnemyHpMultiplier) <= 0.001f, "第 6 层 BOSS 战随从应为 1倍身份倍率乘第 6 层小关系数");
            Require(Math.Abs(stageSix.Enemies[2].AtkStatMultiplier - stageSixBossSubStage.EnemyAtkMultiplier) <= 0.001f, "第 6 层 BOSS 战随从应为 1倍身份倍率乘第 6 层小关系数");
            Require(Math.Abs(stageSix.Enemies[1].DefStatMultiplier - 1f) <= 0.001f, "第 6 层 BOSS 战随从历史防御倍率兼容字段应保持默认值");
        }

        private void RequireTryGetDefaultTowerSubStage(int stageId, int subStageIndex, out TowerSubStageRecord record)
        {
            var key = stageId + ":" + subStageIndex;
            Require(store.TowerSubStageByKey.TryGetValue(key, out record), "缺少起始塔小关配置：" + key);
        }

        private static int GetEnemyUnitBudget(System.Collections.Generic.List<CharacterInstance> enemies)
        {
            var result = 0;
            foreach (var enemy in enemies)
            {
                result += enemy.EnemyType == "精英" ? 2 : 1;
            }

            return result;
        }

        private static int CountEliteEnemies(System.Collections.Generic.List<CharacterInstance> enemies)
        {
            var result = 0;
            foreach (var enemy in enemies)
            {
                if (enemy.EnemyType == "精英")
                {
                    result++;
                }
            }

            return result;
        }

        private void TestLegionReputationAndTraining()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            var character = state.Characters[0];
            character.Exp = 0;
            var startLevel = character.Level;

            runtime.SettleMonsterBattle(new BattleResult { Status = BattleResultStatus.PlayerWin });
            Require(character.Level == startLevel, "灏忔€儨鍒╀笉搴旂洿鎺ユ彁鍗囧皬浜虹瓑绾?");
            Require(character.Exp == 0, "灏忔€儨鍒╀笉搴斿鍔犲皬浜虹粡楠?");

            state.StageProgress = Math.Max(0, TowerStageRoute.GetSubStageCount(state.CurrentStage) - 1);
            var legionReputation = state.LegionReputation;
            runtime.SettleBossBattle(new BattleResult { Status = BattleResultStatus.PlayerWin });
            Require(state.LegionReputation > legionReputation, "主线 BOSS 首通应提升永久声望");

            character.Level = 1;
            state.Gold = 100000;
            var train = runtime.TrainCharacter(character.InstanceId);
            Require(train.Success, "閲戝竵瓒冲涓旀湭杈句笂闄愭椂搴旇兘鍩瑰吇鍗囩骇");
            Require(character.Level == 2, "鍩瑰吇鍚庡皬浜虹瓑绾у簲 +1");
            var goldAfterTrain = state.Gold;
            var reset = runtime.ResetCharacter(character.InstanceId);
            Require(reset.Success, "已升级小人应能重置");
            Require(character.Level == 1, "重置后小人等级应变为1");
            Require(state.Gold == goldAfterTrain + train.GoldCost, "重置应返还已消耗金币");
        }

        private void TestElementDamageMultiplier()
        {
            var player = CreateBattleTestCharacter("element_player", "Support", "Water", 100, 300, 50);
            var enemy = CreateBattleTestCharacter("element_enemy", "Support", "Fire", 1000, 10, 1);
            var battle = new BattleSimulator(store).Simulate(
                new[] { player },
                new[] { enemy },
                new BattleOptions { RoundLimit = 1, RandomSeed = 1001 });

            Require(battle.Logs.Count > 0, "鍏冪礌鎴樻枟搴斾骇鐢熻鍔ㄦ棩蹇?");
            Require(battle.Logs[0].TargetChanges.Count > 0, "鍏冪礌鎴樻枟搴斾骇鐢熶激瀹虫棩蹇?");
            Require(battle.Logs[0].TargetChanges[0].Value >= 96 && battle.Logs[0].TargetChanges[0].Value <= 144, "水打火应在 120% 伤害基础上 0.8~1.2 浮动");
        }

        private void TestDefenseProfessionHasNoBlockMitigation()
        {
            var player = CreateBattleTestCharacter("profession_player", "Support", "Water", 100, 300, 50);
            var enemy = CreateBattleTestCharacter("profession_enemy", "Defense", "Water", 1000, 10, 1);
            var battle = new BattleSimulator(store).Simulate(
                new[] { player },
                new[] { enemy },
                new BattleOptions { RoundLimit = 1, RandomSeed = 1001 });

            Require(battle.Logs.Count > 0, "鑱屼笟鎴樻枟搴斾骇鐢熻鍔ㄦ棩蹇?");
            Require(battle.Logs[0].TargetChanges.Count > 0, "鑱屼笟鎴樻枟搴斾骇鐢熶激瀹虫棩蹇?");
            var change = battle.Logs[0].TargetChanges[0];
            Require(change.DisplayText != "格挡", "Defense 职业不应再触发格挡浮字");
            Require(change.Value >= 80 && change.Value <= 120, "Defense 职业不应再提供直接减伤");
        }

        private void TestSupportProfessionDoesNotSecondAction()
        {
            var player = CreateBattleTestCharacter("support_no_second_action_player", "Support", "Water", 1000, 10, 100);
            var enemy = CreateBattleTestCharacter("support_no_second_action_enemy", "Support", "Water", 1000, 10, 1);
            var battle = new BattleSimulator(store).Simulate(
                new[] { player },
                new[] { enemy },
                new BattleOptions { RoundLimit = 1, RandomSeed = 1001 });

            Require(
                CountActorActions(battle, "player:support_no_second_action_player") == 1,
                "辅助职业不应有职业自带追击或二次行动");
        }

        private static int CountStackableItems(PlayerRuntimeState state)
        {
            var total = 0;
            if (state == null || state.StackableItems == null)
            {
                return total;
            }

            foreach (var item in state.StackableItems)
            {
                if (item != null)
                {
                    total += item.Count;
                }
            }

            return total;
        }

        private void TestProfessionMechanicsDoNotChangeFinalStats()
        {
            var calculator = new CharacterAttributeCalculator(store);
            var attack = CreateBattleTestCharacter("profession_attack_bonus", RuntimeGameRules.ProfessionAttack, "Fire", 100, 10, 100);
            var support = CreateBattleTestCharacter("profession_support_bonus", RuntimeGameRules.ProfessionSupport, "Wind", 100, 10, 100);
            var defense = CreateBattleTestCharacter("profession_defense_bonus", RuntimeGameRules.ProfessionDefense, "Water", 100, 10, 100);
            var allRound = CreateBattleTestCharacter("profession_allround_bonus", RuntimeGameRules.ProfessionAllRound, "Light", 100, 10, 100);

            var attackStats = calculator.CalculateFinalStats(attack, CharacterStats.Zero);
            var supportStats = calculator.CalculateFinalStats(support, CharacterStats.Zero);
            var defenseStats = calculator.CalculateFinalStats(defense, CharacterStats.Zero);
            var allRoundStats = calculator.CalculateFinalStats(allRound, CharacterStats.Zero);

            Require(attackStats.CritRate == RuntimeGameRules.DefaultCritRatePercent, "攻击职业不应再获得暴击几率加成");
            Require(supportStats.Accuracy == RuntimeGameRules.DefaultAccuracyPercent, "辅助职业不应再获得效果命中加成");
            Require(defenseStats.CritRate == RuntimeGameRules.DefaultCritRatePercent, "防御职业不应获得暴击几率加成");
            Require(defenseStats.Accuracy == RuntimeGameRules.DefaultAccuracyPercent, "防御职业不应获得效果命中加成");
            Require(allRoundStats.CritRate == RuntimeGameRules.DefaultCritRatePercent, "全能职业不应再获得攻击职业七围加成");
            Require(allRoundStats.Accuracy == RuntimeGameRules.DefaultAccuracyPercent, "全能职业不应再获得辅助职业七围加成");
        }

        private void TestCharacterLevelGrowthIncreasesHpAndAtk()
        {
            var factory = new CharacterInstanceFactory(store, 1001);
            var levelOne = factory.CreateFromModel("char_sw_wind_vagabond", 1);
            var levelTwo = factory.CreateFromModel("char_sw_wind_vagabond", 2);
            var levelNine = factory.CreateFromModel("char_sw_wind_vagabond", 9);
            var levelTen = factory.CreateFromModel("char_sw_wind_vagabond", 10);

            var statsOne = CharacterAttributeCalculator.CalculateStatsAtLevel(levelOne);
            var statsTwo = CharacterAttributeCalculator.CalculateStatsAtLevel(levelTwo);
            var statsNine = CharacterAttributeCalculator.CalculateStatsAtLevel(levelNine);
            var statsTen = CharacterAttributeCalculator.CalculateStatsAtLevel(levelTen);

            Require(statsOne.Hp == 315 && statsOne.Atk == 95, "风流浪者 1 级基础生命/攻击应匹配表内初值");
            Require(statsTwo.Hp == 324 && statsTwo.Atk == 98, "风流浪者 2 级应按 3% 成长");
            Require(statsTen.Hp == 473 && statsTen.Atk == 143, "风流浪者 10 级应按 3% 成长并额外提升 15%");
            Require(statsTwo.Hp > statsOne.Hp, "风流浪者 1 级升 2 级生命应提升");
            Require(statsTwo.Atk > statsOne.Atk, "风流浪者 1 级升 2 级攻击应提升");
            Require(statsTen.Hp > statsNine.Hp, "10 的倍数等级生命应有额外成长");
            Require(statsTen.Atk > statsNine.Atk, "10 的倍数等级攻击应有额外成长");
        }

        private void TestSkillLevelsDoNotChangeRatingScore()
        {
            var character = CreateBattleTestCharacter("rating_skill_level", RuntimeGameRules.ProfessionAttack, "Fire", 300, 100, 100);
            character.SkillIds = new[] { "skill_a", "skill_b", "skill_c" };
            character.EnsureSkillLevels(1);
            SetSkillLevels(character, 1);
            var baseScore = CharacterAttributeCalculator.CalculateRatingScore(character.BaseStats, character.Level, character);

            SetSkillLevels(character, 3);
            var maxSkillScore = CharacterAttributeCalculator.CalculateRatingScore(character.BaseStats, character.Level, character);

            Require(Math.Abs(baseScore - maxSkillScore) < 0.001f, "技能等级不应改变角色详情评分");
        }

        private void TestProminentEnemiesUseAllRoundProfession()
        {
            var player = CreateBattleTestCharacter("prominent_profession_player", "Defense", "Water", 1000, 100, 100);
            var factory = new TowerBattleFactory(store, 1001);
            var eliteSetup = factory.CreateMonsterBattle(10, 1, new List<CharacterInstance> { player });
            var bossSetup = factory.CreateBossBattle(10, 3, new List<CharacterInstance> { player });

            Require(eliteSetup.Enemies.Exists(enemy => enemy.EnemyType == "精英" && enemy.Profession == RuntimeGameRules.ProfessionAllRound), "精英单位应被设为全能职业");
            Require(bossSetup.Enemies.Exists(enemy => enemy.EnemyType == "首领" && enemy.Profession == RuntimeGameRules.ProfessionAllRound), "首领单位应被设为全能职业");
        }

        private void TestWorldMapTowersUseIndependentStageSets()
        {
            foreach (var tower in store.AutoTowerDefinitions)
            {
                Require(!string.IsNullOrWhiteSpace(tower.StageSetId), "自动塔应配置 StageSetId: " + tower.Id);
                var stageKey = GameDataStore.BuildTowerStageKey(tower.StageSetId, 1);
                Require(store.TowerStageBySetAndId.ContainsKey(stageKey), "自动塔缺少第 1 层关卡组: " + tower.Id);
                var subStageKey = GameDataStore.BuildTowerSubStageKey(tower.StageSetId, 1, 1);
                Require(store.TowerSubStageBySetAndKey.ContainsKey(subStageKey), "自动塔缺少第 1 层第 1 小关: " + tower.Id);
            }

            var player = CreateBattleTestCharacter("tower_stage_set_player", "Defense", "Water", 1000, 100, 100);
            var factory = new TowerBattleFactory(store, 1001);
            var origin = factory.CreateBossBattle("stage_set_origin", 1, 1, new List<CharacterInstance> { player });
            var waterTrial = factory.CreateBossBattle("stage_set_trial_water_giant", 1, 1, new List<CharacterInstance> { player });
            Require(origin.Stage.StageSetId == "stage_set_origin", "起始塔应使用起始关卡组");
            Require(waterTrial.Stage.StageSetId == "stage_set_trial_water_giant", "水巨人考验塔应使用专属关卡组");
            Require(origin.Enemies[0].ModelId != waterTrial.Enemies[0].ModelId, "考验塔首领不应复用起始塔第 1 层首领");
        }

        private void TestDefaultTargetPriority()
        {
            var player = CreateBattleTestCharacter("target_player", "Support", "Water", 100, 100, 100);
            var frontBlocker = CreateBattleTestCharacter("target_front_blocker", "Support", "Water", 1000, 10, 1, "Front", 1);
            var blockedBackTank = CreateBattleTestCharacter("target_blocked_back_tank", "Defense", "Fire", 10, 10, 1, "Back", 1);
            var reachableBackTank = CreateBattleTestCharacter("target_reachable_back_tank", "Defense", "Fire", 1000, 10, 1, "Back", 2);
            var battle = new BattleSimulator(store).Simulate(
                new[] { player },
                new[] { frontBlocker, blockedBackTank, reachableBackTank },
                new BattleOptions { RoundLimit = 1, RandomSeed = 1001 });

            Require(battle.Logs.Count > 0, "鐩爣閫夋嫨鎴樻枟搴斾骇鐢熻鍔ㄦ棩蹇?");
            Require(battle.Logs[0].TargetIds.Count > 0, "鐩爣閫夋嫨鎴樻枟搴斾骇鐢熺洰鏍?");
            Require(
                battle.Logs[0].TargetIds[0] == "enemy:" + reachableBackTank.InstanceId,
                "榛樿鐩爣搴旇烦杩囪鍚屽垪鍓嶆帓淇濇姢鐨勫悗鎺掞紝骞朵紭鍏堥€夋嫨鍙攣瀹氬潶鍏?鍏嬪埗鐩爣");
        }

        private void TestBattleUnitIdsIncludeSide()
        {
            var player = CreateBattleTestCharacter("shared_unit_id", "Attack", "Wind", 100, 100, 100);
            var enemy = CreateBattleTestCharacter("shared_unit_id", "Attack", "Water", 100, 10, 10);
            var battle = new BattleSimulator(store).Simulate(
                new[] { player },
                new[] { enemy },
                new BattleOptions { RoundLimit = 1, RandomSeed = 1001 });

            Require(battle.InitialUnits.Count == 2, "战斗应记录双方初始单位");
            Require(battle.InitialUnits[0].UnitId == "player:shared_unit_id", "玩家战斗单位 ID 应带 player 前缀");
            Require(battle.InitialUnits[1].UnitId == "enemy:shared_unit_id", "敌方战斗单位 ID 应带 enemy 前缀");
            Require(battle.Logs.Count > 0 && battle.Logs[0].TargetIds.Count > 0, "战斗应产生带目标的行动日志");
            if (battle.Logs[0].ActorId.StartsWith("player:", StringComparison.Ordinal))
            {
                Require(battle.Logs[0].TargetIds[0].StartsWith("enemy:", StringComparison.Ordinal), "玩家行动目标应为敌方单位 ID");
            }
            else
            {
                Require(battle.Logs[0].TargetIds[0].StartsWith("player:", StringComparison.Ordinal), "敌方行动目标应为玩家单位 ID");
            }
        }

        private void TestSpeedControlsActionFrequency()
        {
            var fast = CreateBattleTestCharacter("timeline_fast", "Defense", "Water", 10000, 1, 200);
            var slow = CreateBattleTestCharacter("timeline_slow", "Defense", "Water", 10000, 1, 50);
            var battle = new BattleSimulator(store).Simulate(
                new[] { fast },
                new[] { slow },
                new BattleOptions { RoundLimit = 1, RandomSeed = 1001 });

            var fastActions = CountActorActions(battle, "player:timeline_fast");
            var slowActions = CountActorActions(battle, "enemy:timeline_slow");
            Require(fastActions > slowActions, "高速单位应在同一时间轴周期内获得更多出手机会");
            Require(fastActions >= 3 && slowActions >= 1, "速度差应明显反映为出手频次差");
        }

        private void TestAreaDamageRollsPerTarget()
        {
            var player = CreateBattleTestCharacter("area_player", "Attack", "Wind", 100, 100, 100);
            player.SkillIds = new[] { "skill_sw_shaina_2" };
            SetSkillLevels(player, 3);
            var firstEnemy = CreateBattleTestCharacter("area_enemy_first", "Support", "Water", 1000, 10, 10);
            var normalEnemy = CreateBattleTestCharacter("area_enemy_normal", "Support", "Water", 1000, 10, 10);
            var critEnemy = CreateBattleTestCharacter("area_enemy_crit", "Support", "Water", 1000, 10, 10);
            var battle = new BattleSimulator(store).Simulate(
                new[] { player },
                new[] { firstEnemy, normalEnemy, critEnemy },
                new BattleOptions { RoundLimit = 1, RandomSeed = 35 });

            Require(battle.Logs.Count > 0, "群体伤害应产生行动日志");
            var log = battle.Logs[0];
            Require(log.SkillId == "skill_sw_shaina_2", "测试应释放复刻全体伤害技能");
            Require(log.TargetChanges.Count == 3, "全体伤害应为每个目标生成独立变化记录");
            Require(CountTargetChangesWithText(log, "暴击") == 1, "全体伤害中每个目标应独立判定暴击");
        }

        private static int CountActorActions(BattleResult result, string actorId)
        {
            var count = 0;
            foreach (var log in result.Logs)
            {
                if (log.ActorId == actorId && (log.ActionType == "BasicAttack" || log.ActionType == "Damage" || log.ActionType == "Heal" || log.ActionType == "Buff" || log.ActionType == "Debuff" || log.ActionType == "Effect" || log.ActionType == "Control"))
                {
                    count++;
                }
            }

            return count;
        }

        private void TestSameEffectBuffsMerge()
        {
            var simulator = new BattleSimulator(store);
            var applyEffect = typeof(BattleSimulator).GetMethod("ApplyEffect", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(applyEffect != null, "战斗模拟器应提供效果应用逻辑");
            Require(store.SkillEffectById.TryGetValue("effect_shield_wall_30", out var shield), "减伤效果必须存在");
            Require(store.SkillById.TryGetValue("skill_sw_megan_3", out var shortShieldSkill), "2回合减伤技能必须存在");
            Require(store.SkillById.TryGetValue("skill_sw_shannon_3", out var longShieldSkill), "3回合减伤技能必须存在");

            var target = new BattleUnit
            {
                Character = CreateBattleTestCharacter("same_effect_target", "Defense", "Water", 1000, 100, 100),
            };

            var firstApplied = (bool)applyEffect.Invoke(simulator, new object[] { target, target, shortShieldSkill.Id, shield });
            var secondApplied = (bool)applyEffect.Invoke(simulator, new object[] { target, target, longShieldSkill.Id, shield });

            Require(firstApplied && secondApplied, "相同效果应能正常应用");
            Require(target.Buffs.Count == 1, "相同减伤效果应合并为一个 Buff");
            Require(shortShieldSkill.Duration == 2 && longShieldSkill.Duration == 3, "减伤持续回合应由技能定义");
            Require(target.Buffs[0].RemainingRounds == 3, "相同效果合并后应保留较长技能持续回合");
            Require(target.Buffs[0].EffectId == "effect_shield_wall_30", "相同效果合并后应记录统一减伤效果");
        }

        private void TestVulnerableEffectDescriptionsAreCanonical()
        {
            Require(store.SkillEffectById.TryGetValue("effect_def_down_35", out var legacyVulnerable), "历史破防折算易伤效果必须存在");
            Require(store.SkillEffectById.TryGetValue("effect_vulnerable_20", out var canonicalVulnerable), "标准易伤效果必须存在");

            Require(
                GameUiTextRules.GetEffectDescriptionKey(legacyVulnerable, "易伤")
                    == GameUiTextRules.GetEffectDescriptionKey(canonicalVulnerable, "易伤"),
                "同名易伤效果在技能底部说明中应去重为同一个解释项");
            Require(
                GameUiTextRules.FormatEffectDetail(legacyVulnerable) == "受到最终伤害提升20%",
                "历史破防折算易伤说明应使用最终伤害提升口径");
            Require(
                GameUiTextRules.FormatEffectDetail(canonicalVulnerable) == "受到最终伤害提升20%",
                "标准易伤说明应使用最终伤害提升口径");
        }

        private void TestInugamiClawAttacksUseMeleeVfx()
        {
            Require(store.SkillById.TryGetValue("skill_sw_auto_dark_inugami_1", out var darkInugamiScratch), "暗犬神1技能必须存在");
            Require(darkInugamiScratch.SkillVfxMotionTag == "MeleeDashSingle", "暗犬神1技能抓伤应使用近战冲刺动画");
        }

        private void TestDamageReductionsMultiply()
        {
            var simulator = new BattleSimulator(store);
            var applyEffect = typeof(BattleSimulator).GetMethod("ApplyEffect", BindingFlags.Instance | BindingFlags.NonPublic);
            var applyDamage = typeof(BattleSimulator).GetMethod("ApplyDamage", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(applyEffect != null, "减伤乘区测试需要效果应用逻辑");
            Require(applyDamage != null, "减伤乘区测试需要伤害应用逻辑");
            Require(store.SkillEffectById.TryGetValue("effect_shield_wall_30", out var shieldWall), "减伤效果必须存在");

            var actorCharacter = CreateBattleTestCharacter("reduction_actor", "Support", "Water", 1000, 100, 100);
            var targetCharacter = CreateBattleTestCharacter("reduction_target", "Defense", "Water", 1000, 10, 100);
            var actor = new BattleUnit
            {
                Character = actorCharacter,
                BaseFinalStats = actorCharacter.BaseStats,
                CurrentHp = actorCharacter.BaseStats.Hp,
            };
            var target = new BattleUnit
            {
                Character = targetCharacter,
                BaseFinalStats = targetCharacter.BaseStats,
                CurrentHp = targetCharacter.BaseStats.Hp,
            };

            var applied = (bool)applyEffect.Invoke(simulator, new object[] { target, target, "shield_wall", shieldWall });
            var changes = new List<BattleTargetChangeLog>();
            var args = new object[] { actor, target, 1f, 0, "test_damage", null, changes, false, false };
            var damage = (int)applyDamage.Invoke(simulator, args);

            Require(applied, "减伤效果应能正常施加");
            Require(damage >= 56 && damage <= 84, "30%减伤 Buff 应在直接伤害后再做 0.8~1.2 最终伤害浮动");
        }

        private void TestInvincibleBlocksDamageAndDebuffs()
        {
            var simulator = new BattleSimulator(store);
            var applyEffect = typeof(BattleSimulator).GetMethod("ApplyEffect", BindingFlags.Instance | BindingFlags.NonPublic);
            var applyDamage = typeof(BattleSimulator).GetMethod("ApplyDamage", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(applyEffect != null, "无敌测试需要效果应用逻辑");
            Require(applyDamage != null, "无敌测试需要伤害应用逻辑");
            Require(store.SkillEffectById.TryGetValue("effect_invincible_1", out var invincible), "无敌效果必须存在");
            Require(store.SkillEffectById.TryGetValue("effect_atk_down_30", out var attackDown), "攻击减少效果必须存在");

            var actorCharacter = CreateBattleTestCharacter("invincible_actor", "Attack", "Fire", 1000, 300, 100);
            var targetCharacter = CreateBattleTestCharacter("invincible_target", "Defense", "Water", 1000, 100, 100);
            var actor = new BattleUnit
            {
                Character = actorCharacter,
                BaseFinalStats = actorCharacter.BaseStats,
                CurrentHp = actorCharacter.BaseStats.Hp,
            };
            var target = new BattleUnit
            {
                Character = targetCharacter,
                BaseFinalStats = targetCharacter.BaseStats,
                CurrentHp = targetCharacter.BaseStats.Hp,
            };

            var invincibleApplied = (bool)applyEffect.Invoke(simulator, new object[] { target, target, "invincible", invincible });
            var debuffApplied = (bool)applyEffect.Invoke(simulator, new object[] { actor, target, "attack_down", attackDown });
            var changes = new List<BattleTargetChangeLog>();
            var args = new object[] { actor, target, 1f, 0, "test_damage", null, changes, false, false };
            var damage = (int)applyDamage.Invoke(simulator, args);

            Require(invincibleApplied, "无敌应能正常施加");
            Require(!debuffApplied, "无敌状态下不应被施加新的减益");
            Require(damage == 0, "无敌状态下不应受到任何直接伤害");
            Require(target.CurrentHp == targetCharacter.BaseStats.Hp, "无敌状态下生命不应变化");
        }

        private static int CountTargetChangesWithText(BattleActionLog log, string text)
        {
            var count = 0;
            foreach (var change in log.TargetChanges)
            {
                if (change.DisplayText == text)
                {
                    count++;
                }
            }

            return count;
        }

        private static bool HasTargetChangeValue(BattleResult result, string displaySkillId, int value)
        {
            foreach (var log in result.Logs)
            {
                foreach (var change in log.TargetChanges)
                {
                    if (change.DisplaySkillId == displaySkillId && change.Value == value)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void SetSkillLevels(CharacterInstance character, int level)
        {
            character.EnsureSkillLevels(level);
            foreach (var skillLevel in character.SkillLevels)
            {
                skillLevel.Level = level;
            }
        }

        private static bool HasTargetChange(BattleResult result, string effectId, string displayEvent)
        {
            foreach (var log in result.Logs)
            {
                foreach (var change in log.TargetChanges)
                {
                    if (change.DisplayEffectId == effectId && change.DisplayEvent == displayEvent)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool HasTargetChangeText(BattleResult result, string displayText)
        {
            foreach (var log in result.Logs)
            {
                foreach (var change in log.TargetChanges)
                {
                    if (change.DisplayText == displayText)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool HasChangeText(List<BattleTargetChangeLog> changes, string displayText)
        {
            if (changes == null)
            {
                return false;
            }

            foreach (var change in changes)
            {
                if (change.DisplayText == displayText)
                {
                    return true;
                }
            }

            return false;
        }

        private void TestSkillCooldownPersistsAcrossBattles()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            var player = state.Characters[0];
            player.SkillIds = new[] { "skill_sw_raoq_2" };
            player.SkillCooldowns.Clear();

            var enemy = CreateBattleTestCharacter("cooldown_enemy", "Attack", "Water", 1, 1, 1);
            var simulator = new BattleSimulator(store);
            var preview = simulator.Simulate(
                new List<CharacterInstance> { player },
                new List<CharacterInstance> { enemy },
                new BattleOptions { RoundLimit = 3 });

            Require(preview.FinalSkillCooldowns.Count > 0, "战斗结果应记录最终技能冷却");
            Require(player.SkillCooldowns.Count == 0, "预演战斗不应直接写回角色冷却");

            runtime.SettleMonsterBattle(preview);
            Require(FindSkillCooldown(player, "skill_sw_raoq_2") > 0, "结算后技能冷却应写回角色实例");

            var secondPreview = simulator.Simulate(
                new List<CharacterInstance> { player },
                new List<CharacterInstance> { enemy },
                new BattleOptions { RoundLimit = 1 });
            Require(
                !HasActionSkill(secondPreview, "skill_sw_raoq_2"),
                "下一场战斗开始时应继承上场剩余冷却");
        }

        private static int FindSkillCooldown(CharacterInstance character, string skillId)
        {
            if (character == null || character.SkillCooldowns == null)
            {
                return 0;
            }

            foreach (var cooldown in character.SkillCooldowns)
            {
                if (cooldown != null && cooldown.SkillId == skillId)
                {
                    return cooldown.RemainingRounds;
                }
            }

            return 0;
        }

        private static bool HasActionSkill(BattleResult result, string skillId)
        {
            if (result == null || result.Logs == null)
            {
                return false;
            }

            foreach (var log in result.Logs)
            {
                if (log.SkillId == skillId)
                {
                    return true;
                }
            }

            return false;
        }

        private void TestPoisonStacksMergeAndDecay()
        {
            var simulator = new BattleSimulator(store);
            var unit = new BattleUnit
            {
                UnitId = "poison_target",
                Character = CreateBattleTestCharacter("poison_target", "Defense", "Water", 1000, 10, 100),
                Side = BattleSide.Enemy,
                BaseFinalStats = new CharacterStats(1000, 10, 100),
                CurrentHp = 1000,
            };

            var poison = new SkillEffectRecord
            {
                Id = "effect_poison_10",
                NameTextId = "TXT_EFFECT_POISON_10_NAME",
                EffectKind = "Debuff",
                EffectType = "PoisonPercent",
                Value = 0.10f,
                Duration = 1,
                Enabled = true,
                DispelType = "Dispellable",
            };

            var apply = typeof(BattleSimulator).GetMethod("ApplyEffect", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Require(apply != null, "Poison test requires ApplyEffect");
            for (var i = 0; i < 12; i++)
            {
                var applied = (bool)apply.Invoke(simulator, new object[] { unit, unit, "test_poison", poison });
                Require(applied, "Poison application should succeed");
            }

            Require(unit.Buffs.Count == 1, "Poison should merge into one debuff");
            Require(unit.Buffs[0].StackCount == 9, "Poison should cap at 9 stacks");

            var tick = typeof(BattleSimulator).GetMethod("ApplyActionStartEffects", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Require(tick != null, "Poison test requires ApplyActionStartEffects");
            tick.Invoke(simulator, new object[] { 1, unit });

            Require(unit.CurrentHp == 700, "Poison should consume one third of 9 stacks and deal 3 layers of damage");
            Require(unit.Buffs.Count == 1 && unit.Buffs[0].StackCount == 6, "Poison should decay from 9 stacks to 6 stacks");
        }

        private GameRuntimeFacade CreateRuntime(SaveService saveService = null)
        {
            return new GameRuntimeFacade(store, 1001, saveService);
        }

        private static CharacterInstance CreateManualCharacter(
            PlayerRuntimeState state,
            string modelId,
            int teamSlot,
            string row,
            int column)
        {
            return new CharacterInstance
            {
                InstanceId = state.CreateCharacterInstanceId(),
                ModelId = modelId,
                Profession = "Defense",
                Element = "Water",
                Level = 1,
                BaseStats = new CharacterStats(100, 20, 10),
                Aptitudes = new CharacterAptitudes(1000f, 1000f, 1000f),
                MaxAptitudes = new CharacterAptitudes(1500f, 1000f, 1000f),
                StatMultiplier = 1f,
                HpStatMultiplier = 1f,
                AtkStatMultiplier = 1f,
                DefStatMultiplier = 1f,
                SpdStatMultiplier = 1f,
                SkillIds = Array.Empty<string>(),
                TeamSlot = teamSlot,
                Row = row,
                Column = column,
            };
        }

        private static CharacterInstance CreateBattleTestCharacter(
            string instanceId,
            string profession,
            string element,
            int hp,
            int atk,
            int spd,
            string row = "Front",
            int column = 1)
        {
            return new CharacterInstance
            {
                InstanceId = instanceId,
                ModelId = instanceId,
                Profession = profession,
                Element = element,
                Level = 1,
                BaseStats = new CharacterStats(hp, atk, spd),
                Aptitudes = new CharacterAptitudes(1000f, 1000f, 1000f),
                MaxAptitudes = new CharacterAptitudes(1500f, 1000f, 1000f),
                StatMultiplier = 1f,
                HpStatMultiplier = 1f,
                AtkStatMultiplier = 1f,
                DefStatMultiplier = 1f,
                SpdStatMultiplier = 1f,
                SkillIds = Array.Empty<string>(),
                TeamSlot = 1,
                Row = row,
                Column = column,
            };
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
        private static void RequireInitialStatPoints(CharacterInstance character)
        {
            Require(character.BaseStats.Hp > 0, "1级生命基础属性应大于 0");
            Require(character.BaseStats.Atk > 0, "1级攻击基础属性应大于 0");
            Require(character.BaseStats.Spd > 0, "1级速度基础属性应大于 0");
            Require(character.Aptitudes.Hp >= character.BaseStats.Hp, "满级生命目标不应低于1级基础属性");
            Require(character.Aptitudes.Atk >= character.BaseStats.Atk, "满级攻击目标不应低于1级基础属性");
            Require(character.Aptitudes.Spd >= character.BaseStats.Spd, "满级速度目标不应低于1级基础属性");
        }

        private static void RequireAptitudeBudget(CharacterInstance character)
        {
            Require(character.MaxAptitudes.Hp > 0f, "满级生命目标应大于 0");
            Require(character.MaxAptitudes.Atk > 0f, "满级攻击目标应大于 0");
            Require(character.MaxAptitudes.Spd > 0f, "满级速度目标应大于 0");
            Require(Math.Abs(character.Aptitudes.Hp - character.MaxAptitudes.Hp) <= 0.001f, "生命目标属性应等于模板满级目标属性");
            Require(Math.Abs(character.Aptitudes.Atk - character.MaxAptitudes.Atk) <= 0.001f, "攻击目标属性应等于模板满级目标属性");
            Require(Math.Abs(character.Aptitudes.Spd - character.MaxAptitudes.Spd) <= 0.001f, "速度目标属性应等于模板满级目标属性");
        }

    }
}
