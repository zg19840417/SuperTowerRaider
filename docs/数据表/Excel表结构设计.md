# Excel 表结构设计

Excel 是游戏主数据源。新增或修改游戏数据时，先改 `tools/build_game_data_mvp.py`，再生成 Excel 和 JSON。

## Sheet

- `LanguageText`：语言文本。
- `GlobalConfig`：全局配置。
- `CharacterModel`：角色和怪物模板。
- `CharacterInitRange`：1 级基础属性。
- `CharacterAptitudeRange`：99 级目标属性。
- `CharacterRatingWeight`：评分权重。
- `CharacterExp`：升级消耗。
- `Skill`：技能；复刻角色自动导入技能时取原作图鉴链条最高觉醒形态作为锚点，并按原作 1 / 2 / 3 技能槽位顺序直接落表；技能 1 / 2 / 3 最高均支持 4 级，`PowerLevel1/2/3/4` 存各级数值；`CooldownLevel1/2/3/4` 存各级冷却；`PowerSource` 标记倍率来源。
- `Skill` 使用 `Mechanics` / `MechanicParams` 承载原作专属机制扩展；`Mechanics` 为逗号分隔标签，`MechanicParams` 为分号分隔的 `key=value` 参数。
- `SkillEffect`：Buff / Debuff / 特殊效果。
- `InscriptionBook`：印记书道具；配置印记家族、品质、类型、共鸣、主词条展示范围、副词条池、词条数量、出售金币和图标。
- `InscriptionBookQuality`：印记书品质、主题色、共鸣点数、出售基准和排序。
- `InscriptionResonance`：印记共鸣；配置同系列 3 / 6 点共鸣效果。
- `TowerStage`：塔层。
- `TowerPowerTarget`：主线成长标准和强度目标；按层记录玩家预期等级、预期人数、技能等级与技能倍率、预期开启印记槽、预期印记数量和品质、预期家族声望等级和倍率、单人成长实力、队伍成长实力，以及小怪 / 精英 / 首领战验收评分。
- `TowerSubStage`：层内连续小关，配置小关序号、战斗类型、怪物等级、按玩家最多越 3 级打怪目标反推后的敌方生命 / 攻击倍率和掉落表。
- `TowerEnemyPool`：小怪池。
- `BossGroup`：首领组。
- `TowerBossCharacterReward`：首领固定角色奖励；当前只配置第 1-3 层。
- `DungeonDefinition`：副本入口定义；配置副本类型、开放军团等级、最大层数、玩法队伍预设 ID、背景资源 ID、首领半身像资源 ID、属性塔规则和奖励模式。
- `DungeonStage`：副本层配置；配置层数、展示等级、体力消耗、掉落表和属性塔首次通关奖励。
- `DungeonEncounter`：副本层内 5 个连续小关；配置小关序号、战斗类型、怪物等级、连续战斗位置系数和敌方组。
- `DungeonEnemyGroup`：副本敌方组；配置敌方模型、站位、敌人类型、生命 / 攻击倍率和首领特殊机制图标 ID。
- `DropTable`：掉落。
- `InitialPlayerData`：初始玩家数据，当前初始金币 100000、初始钻石 100000。

## 关键配置

- `MaxTeamSize = 5`。
- `MaxSkillSlot = 3`。
- `MaxInscriptionBookBag = 300`。
- `StageProgressRequired = 5` 表示每层最多 5 个连续小关；实际小关数写在 `TowerStage.ProgressRequired`，第 1-2 层为 2，第 3-4 层为 3，第 5-9 层为 4，第 10 层起为 5。
- `TowerMaxStage = 99`。
- `TowerStaminaMax = 100` 表示体力初始值和上限；爬塔不消耗体力。
- `TowerStaminaRecoverSeconds = 300` 表示每 300 秒恢复 1 点体力。
- `RecruitSingleDiamondCost = 100` 表示招募单抽钻石消耗。
- `RecruitTenDiamondCost = 900` 表示招募十连钻石消耗。
- 招募概率使用两组参数：`RecruitNormalRate*Permille` 表示非保底池，当前 R / SR / SSR / UR 为 850 / 130 / 20 / 0；`RecruitPityRate*Permille` 表示十连保底池，当前 R / SR / SSR / UR 为 0 / 830 / 120 / 50。心愿单每 100 抽额外 1 张 SSR，综合展示概率为 R / SR / SSR / UR = 75.5% / 20.0% / 4.0% / 0.5%。
- 家族声望参数包含：`FamilyPrestigeDuplicateR/SR/SSR/UR/LE = 10/40/200/1600/6400`。只有 `R` / `SR` / `SSR` / `UR` / `LE` 角色进入家族模式并享受家族加成，`SP` 不进入家族模式、不享受家族加成、重复获得不转化为家族声望。重复获得同元素同角色时给对应家族声望；家族声望 30 级后溢出的声望按 1:1 转化为钻石。
- 技能等级和印记槽由角色等级自动提升或解锁，不配置声望消耗。
- 评分公式按乘法基础实力计算：基础评分 = 生命等价点 × 攻击等价点 × 速度倍率 × `RatingScoreScale`，当前 `RatingScoreScale = 0.02`；技能贡献按已解锁技能 EV / 551 汇总为倍率，最终评分 = 基础评分 × (1 + 技能倍率)。角色和敌人模板 1 级基础评分按 `RatingLevelOneR/SR/SSR/UR/LE = 200/250/300/350/400` 校准；仙女女王写入金色 `SP` 品质，排序高于 `LE`，属性按 `SSR` 口径生成；99 级通过 `R/SR/SSR/UR/LELevel99HpAtkPointMultiplier` 配置的差异化成长倍率收敛到同一基础实力。角色和敌人模板 1 级生命 / 攻击按职业和品质使用标准点，并叠加原作同职业同品质内相对中位数偏移；速度完全复刻原作初值，不随等级成长；`HpAtkRatioLevel1 = 2.0`，`HpAtkRatioLevel99 = 6.0`。等级压制配置暂时全为 0，当前不生效。
- `CharacterModel.ReleaseOrderId`：原作家族开放顺序 ID，数值越小越早；无法可靠区分同批先后的家族使用同一个 ID。
- `CharacterModel.IsCollabFamily`：是否为联动限定家族；联动结束后常驻的原作替身家族不标记为联动。
- `CharacterModel.Enabled`：角色家族是否可用；`false` 时导出 JSON 不包含该角色模型，运行时也会过滤，其他表不得引用。当前首批可用口径为 `ReleaseOrderId <= 19300` 或品质为 `R` 的非联动角色，所有联动限定家族为 `false`。
- `InscriptionBook` 生成 9 个印记书家族，每个家族包含初级、中级、高级 3 档；主线战斗只开放初级印记书，副本玩法开放初级、中级和高级印记书。
- 印记书品质只决定词条数量：初级 1 条，中级 2 条，高级 3 条；单词条上限不随品质变化。铭刻每条词条时先随机 C / B / A / S 档，默认概率由 `InscriptionTierRateCPermille/BPermille/APermille/SPermille` 配置为 500 / 300 / 150 / 50，再在档内随机数值；百分比词条为 2.1%-4% / 4.1%-6% / 6.1%-8% / 8.1%-10%，保留千分位；速度词条为 2-4 / 5-6 / 7-8 / 9-10，保留整数。`InscriptionBook.MainMin/MainMax` 仅展示当前主词条可能范围，百分比为 0.021-0.100，速度为 2-10。
- `EnemyLevelStatMultiplier` 全等级为 1，仅保留表结构；敌方等级强度只来自角色属性成长。主线敌方强度主要由 `TowerPowerTarget` 按玩家最多越 3 级打怪目标反推到 `TowerSubStage.EnemyHpMultiplier` / `EnemyAtkMultiplier`；副本连续战斗削弱仍写入 `DungeonEncounter.EnemyHpMultiplier` / `EnemyAtkMultiplier`。
- 古岩王座、赤焰深渊、冥魂圣所是重复挑战副本，各 11 层，体力消耗按 1-3 / 4-6 / 7-9 / 10-11 层为 5 / 6 / 7 / 8；每层胜利固定掉落 1 本印记书，副本内部 3 个印记家族等权。
- 属性塔包含水塔、火塔、风塔，各 99 层，不消耗体力，不重复挑战；首次通关奖励由 `DungeonStage.FirstClearDiamond` 和 `FirstClearGoldFormula` 表达。

## 文本规则

所有显示文本使用 `LanguageText` 的 ID 引用，不在业务表直接写显示文本。角色名和技能名控制在 2 到 6 个汉字。

## 导出规则

- `tools/build_game_data_mvp.py` 生成 `docs/数据表/templates/GameData_MVP.xlsx`。
- `tools/export_game_data_mvp.py` 导出 `generated/game-data/mvp` 和 `Assets/Resources/GameData/MVP`。
- `generated` 和 `Assets/Resources/GameData/MVP` 是产物，不手改。


