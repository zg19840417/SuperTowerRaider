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
            RunCase(result, "鏂版父鎴忓垵濮嬪寲", TestNewGame);
            RunCase(result, "Replica characters use fixed skills", TestBirthSkillPoolRules);
            RunCase(result, "Character refine and fusion modes", TestCharacterRefineAndFusionModes);
            RunCase(result, "闃熶紞涓婇樀澶辫触涓嶆薄鏌撶姸鎬?", TestDeployFailureKeepsState);
            RunCase(result, "瀛樻。鍚庡疄渚?ID 涓嶉噸澶?", TestPersistentInstanceIndexes);
            RunCase(result, "灏忔€垬閾捐矾鍙墽琛?", TestMonsterBattle);
            RunCase(result, "Early monster count ramp", TestEarlyMonsterCountRamp);
            RunCase(result, "New account first three tower stages", TestNewAccountFirstThreeTowerStages);
            RunCase(result, "Manual tower battle flow advances to boss", TestManualTowerBattleFlowAdvancesToBoss);
            RunCase(result, "Defense monsters stay front row", TestDefenseMonstersStayFrontRow);
            RunCase(result, "Enemy unit scaling", TestEnemyUnitScaling);
            RunCase(result, "Encounter generation and rewards", TestEncounterGenerationAndRewards);
            RunCase(result, "World map towers use independent stage sets", TestWorldMapTowersUseIndependentStageSets);
            RunCase(result, "Boss encounter shape", RequireBossEncounterShape);
            RunCase(result, "Tutorial reward characters and battle tags", TestTutorialMilestones);
            RunCase(result, "声望与金币培养", TestLegionReputationAndTraining);
            RunCase(result, "Character level growth increases HP and ATK", TestCharacterLevelGrowthIncreasesHpAndAtk);
            RunCase(result, "鍏冪礌鍏嬪埗浼ゅ", TestElementDamageMultiplier);
            RunCase(result, "Defense profession has no block mitigation", TestDefenseProfessionHasNoBlockMitigation);
            RunCase(result, "职业机制不进入最终七围", TestProfessionMechanicsDoNotChangeFinalStats);
            RunCase(result, "技能等级不进入角色评分", TestSkillLevelsDoNotChangeRatingScore);
            RunCase(result, "辅助职业精准绕过抵抗", TestSupportPrecisionBypassesResistance);
            RunCase(result, "攻击职业要害绕过防护", TestAttackVitalStrikeBypassesProtection);
            RunCase(result, "精英和首领使用全能职业", TestProminentEnemiesUseAllRoundProfession);
            RunCase(result, "辅助职业不自带追击", TestSupportProfessionDoesNotSecondAction);
            RunCase(result, "榛樿鐩爣閫夋嫨浼樺厛绾?", TestDefaultTargetPriority);
            RunCase(result, "Battle unit ids include side", TestBattleUnitIdsIncludeSide);
            RunCase(result, "Speed controls action frequency", TestSpeedControlsActionFrequency);
            RunCase(result, "Skill cooldown persists across battles", TestSkillCooldownPersistsAcrossBattles);
            RunCase(result, "Area damage rolls per target", TestAreaDamageRollsPerTarget);
            RunCase(result, "Same effect buffs merge", TestSameEffectBuffsMerge);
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
            Require(runtime.State.Gold == 1000, "初始金币应为 1000");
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

        private void TestCharacterRefineAndFusionModes()
        {
            var runtime = CreateRuntime();
            var state = runtime.StartNewGame();
            var firstWaterDefense = CreateManualCharacter(state, "char_sw_light_vagabond", 0, "Front", 1);
            var secondWaterDefense = CreateManualCharacter(state, "char_sw_light_vagabond", 0, "Front", 2);
            state.Characters.Add(firstWaterDefense);
            state.Characters.Add(secondWaterDefense);

            var refine = runtime.FuseCharacters(firstWaterDefense.InstanceId, secondWaterDefense.InstanceId);
            Require(refine.Success, "相同英雄合成应成功进入洗炼");
            Require(refine.Mode == "Refine", "相同英雄合成模式应为 Refine");
            Require(refine.NewCharacter.Level == 1 && refine.NewCharacter.TeamSlot == 0, "洗炼结果应重置为 1 级且不上阵");
            Require(refine.NewCharacter.ModelId == "char_sw_light_vagabond", "洗炼结果应保持同一角色模板");

            var waterAttack = CreateManualCharacter(state, "char_sw_water_phoenix", 0, "Back", 1);
            var windSupport = CreateManualCharacter(state, "char_sw_wind_griffon", 0, "Back", 2);
            state.Characters.Add(waterAttack);
            state.Characters.Add(windSupport);

            var fusion = runtime.FuseCharacters(waterAttack.InstanceId, windSupport.InstanceId);
            Require(fusion.Success, "不同英雄合成应成功进入融合");
            Require(fusion.Mode == "Fusion", "不同英雄合成模式应为 Fusion");
            Require(fusion.NewCharacter.Level == 1 && fusion.NewCharacter.TeamSlot == 0, "融合结果应重置为 1 级且不上阵");
            Require(fusion.NewCharacter.Aptitudes.Hp > 0f && fusion.NewCharacter.BaseStats.Hp > 0, "融合结果应重新计算满级目标属性和1级基础属性");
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
                state.BattlePlaybackSpeed = 2f;
                var firstCharacterId = state.CreateCharacterInstanceId();
                var save = runtime.SaveGame();
                Require(save.Success, "淇濆瓨搴旀垚鍔?");

                var loadedRuntime = CreateRuntime(saveService);
                var load = loadedRuntime.LoadGame();
                Require(load.Success, "璇诲彇搴旀垚鍔?");
                Require(loadedRuntime.State.LegionReputation == 3, "读档后声望应保留");
                Require(Math.Abs(loadedRuntime.State.BattlePlaybackSpeed - 2f) < 0.01f, "读取后战斗倍速应保留");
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
            Require(Math.Abs(maxEnemy.StatMultiplier - 1f) <= 0.001f, "60级怪物不再使用等级线性修正");
            Require(maxEnemy.Level == 60, "敌方等级应被限制到 60 级");
            Require(maxEnemy.GetSkillLevel(maxEnemy.SkillIds[0]) == 3, "60级敌方1技能应达到3级上限");
            Require(maxEnemy.GetSkillLevel(maxEnemy.SkillIds[1]) == 3, "60级敌方2技能应达到3级上限");
            Require(maxEnemy.GetSkillLevel(maxEnemy.SkillIds[2]) == 2, "60级敌方3技能应通过角色等级达到2级");
            Require(CharacterSkillService.GetSkillLevelUnlockText(2, 3) == "暂未开放", "3技能3级应显示暂未开放");
        }

        private void TestEarlyMonsterCountRamp()
        {
            var player = CreateBattleTestCharacter("early_count_player", "Defense", "Water", 1000, 100, 100);
            var players = new System.Collections.Generic.List<CharacterInstance> { player };
            var factory = new TowerBattleFactory(store, 1001);
            for (var stage = 1; stage <= 5; stage++)
            {
                var setup = factory.CreateMonsterBattle(stage, players);
                Require(GetEnemyUnitBudget(setup.Enemies) == stage, "第 " + stage + " 层小怪单位预算应等于层数");
                var eliteCount = CountEliteEnemies(setup.Enemies);
                if (stage <= 2)
                {
                    Require(eliteCount == 0, "前 2 层不应出现精英怪");
                }

                Require(eliteCount <= 1, "前 5 层最多只能出现 1 只精英怪");
            }

            var stageSix = factory.CreateMonsterBattle(6, players);
            Require(GetEnemyUnitBudget(stageSix.Enemies) == 5, "第 6 层开始小怪战应固定 5 单位预算");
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
            Require(!state.Characters.Exists(character => character.ModelId == "char_sw_wind_pixie"), "第1层不应奖励风小仙子");
            Require(runtime.AdvanceTowerStage(), "第1层应能手动进入第2层");
            Require(state.CurrentStage == 2 && state.StageProgress == 0 && !state.TowerNextStageReady, "进入第2层后应从第1小关重新开始");

            ClearCurrentTowerStageByBattles(runtime, 2);
            Require(state.CurrentStage == 2, "第2层首领胜利后应停在第2层等待下一层");
            Require(state.TowerNextStageReady, "第2层首领胜利后下一层按钮应可用");
            Require(state.Characters.Exists(character => character.ModelId == "char_sw_wind_pixie"), "第2层首领应奖励风小仙子");
            Require(runtime.AdvanceTowerStage(), "第2层应能手动进入第3层");
            Require(state.CurrentStage == 3 && state.StageProgress == 0 && !state.TowerNextStageReady, "进入第3层后应从第1小关重新开始");

            ClearCurrentTowerStageByBattles(runtime, 3);
            Require(state.CurrentStage == 3, "第3层首领胜利后应停在第3层等待下一层");
            Require(state.TowerNextStageReady, "第3层首领胜利后下一层按钮应可用");
            Require(state.Inscriptions.Exists(inscription => inscription.TemplateId == "book_energy_weapon_atkpercent_r" && inscription.InscriptionType == "Weapon"), "第3层首通应提供R祝福武器");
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
            Require(state.TowerNextStageReady, "第1层首领胜利后下一层按钮应可用");
            Require(!state.Characters.Exists(character => character.ModelId == "char_sw_wind_pixie"), "第1层不应奖励风小仙子");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 2);
            Require(state.Characters.Exists(character => character.ModelId == "char_sw_wind_pixie"), "第2层首领应奖励风小仙子");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 3);
            Require(state.Inscriptions.Exists(inscription => inscription.TemplateId == "book_energy_weapon_atkpercent_r" && inscription.InscriptionType == "Weapon"), "第3层首通应提供R祝福武器");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 4);
            Require(state.Inscriptions.Exists(inscription => inscription.TemplateId == "book_swift_weapon_atkpercent_r" && inscription.InscriptionType == "Weapon"), "第4层首通应提供R迅速武器");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 5);
            var waterWarbear = state.Characters.Find(character => character.ModelId == "char_sw_water_warbear");
            Require(waterWarbear != null, "第5层首领应奖励水战熊");
            Require(waterWarbear.Row == "Back" && waterWarbear.Column == 3, "水战熊默认应放在下路后排，供新手引导调整");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 6);
            Require(state.Inscriptions.Exists(inscription => inscription.TemplateId == "book_fatal_weapon_atkpercent_r" && inscription.InscriptionType == "Weapon"), "第6层首通应提供R猛攻武器");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 7);
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 8);
            Require(state.Inscriptions.Exists(inscription => inscription.TemplateId == "book_energy_weapon_atkpercent_r" && inscription.InscriptionType == "Weapon"), "第8层首通应再次提供R祝福武器");
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 9);
            runtime.AdvanceTowerStage();

            ClearTowerStage(runtime, 10);
            Require(state.Characters.Exists(character => character.ModelId == "char_sw_wind_imp"), "第10层首领应奖励风小恶魔");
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

        private void RequireFindEliteEncounter()
        {
            var player = CreateBattleTestCharacter("encounter_player", "Defense", "Water", 1000, 100, 100);
            for (var seed = 1; seed <= 200; seed++)
            {
                var factory = new TowerBattleFactory(store, seed);
                var setup = factory.CreateMonsterBattle(6, 1, new System.Collections.Generic.List<CharacterInstance> { player });
                var elite = setup.Enemies.Find(enemy => enemy.EnemyType == "精英");
                if (elite == null)
                {
                    continue;
                }

                Require(setup.EncounterType == "Monster", "精英单位仍属于小怪战斗");
                Require(GetEnemyUnitBudget(setup.Enemies) == 5, "含精英的小怪战仍应保持 5 单位预算");
                Require(elite.Element == "Light" || elite.Element == "Dark", "精英怪应来自光/暗元素");
                Require(Math.Abs(elite.HpStatMultiplier - 1.96f) <= 0.001f, "精英生命修正应为 2倍身份倍率乘第 6 层小关系数");
                Require(Math.Abs(elite.AtkStatMultiplier - 1.35f) <= 0.001f, "精英攻击修正应为 1.5倍身份倍率乘第 6 层小关系数");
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
            Require(stageSix.Enemies.Count == 3, "第 6 层 BOSS 战也应生成 1 个首领 + 2 个小怪");
            Require(Math.Abs(stageSix.Enemies[0].HpStatMultiplier - 2.45f) <= 0.001f, "第 6 层首领生命应使用完整 2.5倍身份倍率乘第 6 层小关系数");
            Require(Math.Abs(stageSix.Enemies[0].AtkStatMultiplier - 1.575f) <= 0.001f, "第 6 层首领攻击应使用 1.75倍身份倍率乘第 6 层小关系数");
            Require(Math.Abs(stageSix.Enemies[0].DefStatMultiplier - 1f) <= 0.001f, "第 6 层首领历史防御倍率兼容字段应保持默认值");
            Require(Math.Abs(stageSix.Enemies[1].HpStatMultiplier - 0.98f) <= 0.001f, "第 6 层 BOSS 战随从应为 1倍身份倍率乘第 6 层小关系数");
            Require(Math.Abs(stageSix.Enemies[2].AtkStatMultiplier - 0.90f) <= 0.001f, "第 6 层 BOSS 战随从应为 1倍身份倍率乘第 6 层小关系数");
            Require(Math.Abs(stageSix.Enemies[1].DefStatMultiplier - 1f) <= 0.001f, "第 6 层 BOSS 战随从历史防御倍率兼容字段应保持默认值");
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
            Require(battle.Logs[0].TargetChanges[0].Value >= 104 && battle.Logs[0].TargetChanges[0].Value <= 156, "水打火应在 130% 伤害基础上 0.8~1.2 浮动");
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

        private void TestSupportPrecisionBypassesResistance()
        {
            var actorCharacter = CreateBattleTestCharacter("precision_actor", RuntimeGameRules.ProfessionSupport, "Wind", 1000, 10, 100);
            var targetCharacter = CreateBattleTestCharacter("precision_target", RuntimeGameRules.ProfessionDefense, "Water", 1000, 10, 100);
            targetCharacter.BaseStats = new CharacterStats(1000, 10, 0, 100, 0, 130, 0, 100);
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

            Require(store.SkillEffectById.TryGetValue("effect_atk_down_30", out var attackDown), "精准测试需要减益效果");
            for (var seed = 1; seed < 1000; seed++)
            {
                var simulator = new BattleSimulator(store);
                simulator.Simulate(
                    new[] { actorCharacter },
                    new[] { targetCharacter },
                    new BattleOptions { RoundLimit = 0, RandomSeed = seed });
                var tryApply = typeof(BattleSimulator).GetMethod("TryApplySkillEffectById", BindingFlags.Instance | BindingFlags.NonPublic);
                Require(tryApply != null, "精准测试需要技能效果应用逻辑");
                var changes = new List<BattleTargetChangeLog>();
                var applied = (bool)tryApply.Invoke(simulator, new object[] { actor, target, "skill_sw_shannon_1", attackDown.Id, changes, false });
                if (HasChangeText(changes, "精准"))
                {
                    Require(applied, "精准触发时应绕过效果命中和效果抵抗并成功施加减益");
                    Require(target.Buffs.Exists(buff => buff.EffectId == attackDown.Id), "精准触发后目标应获得对应减益");
                    return;
                }

                target.Buffs.Clear();
            }

            throw new InvalidOperationException("1000 个随机种子内应能观察到精准触发");
        }

        private void TestAttackVitalStrikeBypassesProtection()
        {
            Require(store.SkillEffectById.TryGetValue("effect_invincible_1", out var invincible), "要害测试需要无敌效果");
            var applyEffectMethod = typeof(BattleSimulator).GetMethod("ApplyEffect", BindingFlags.Instance | BindingFlags.NonPublic);
            var applyDamageMethod = typeof(BattleSimulator).GetMethod("ApplyDamage", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(applyEffectMethod != null, "要害测试需要效果应用逻辑");
            Require(applyDamageMethod != null, "要害测试需要伤害应用逻辑");

            for (var seed = 1; seed < 1000; seed++)
            {
                var actorCharacter = CreateBattleTestCharacter("vital_actor_" + seed, RuntimeGameRules.ProfessionAttack, "Fire", 1000, 300, 100);
                var targetCharacter = CreateBattleTestCharacter("vital_target_" + seed, RuntimeGameRules.ProfessionDefense, "Water", 1000, 10, 100);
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
                var simulator = new BattleSimulator(store);
                simulator.Simulate(
                    new[] { actorCharacter },
                    new[] { targetCharacter },
                    new BattleOptions { RoundLimit = 0, RandomSeed = seed });
                var invincibleApplied = (bool)applyEffectMethod.Invoke(simulator, new object[] { target, target, "invincible", invincible });
                var changes = new List<BattleTargetChangeLog>();
                var args = new object[] { actor, target, 1f, 0, "vital_test", null, changes, false, false };
                var damage = (int)applyDamageMethod.Invoke(simulator, args);
                Require(invincibleApplied, "要害测试应能先施加无敌");
                if (HasChangeText(changes, "要害"))
                {
                    Require(damage > 0, "要害触发时应绕过无敌并造成生命伤害");
                    Require(target.CurrentHp < targetCharacter.BaseStats.Hp, "要害触发时目标生命应下降");
                    return;
                }
            }

            throw new InvalidOperationException("1000 个随机种子内应能观察到要害触发");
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




