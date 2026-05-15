# Excel 表结构设计

Excel 是游戏主数据源。新增或修改游戏数据时，先改 `tools/build_game_data_mvp.py`，再生成 Excel 和 JSON。

## Sheet

- `LanguageText`：语言文本。
- `GlobalConfig`：全局配置。
- `CharacterModel`：角色和怪物模板。
- `CharacterSkillSlotOverride`：角色固定技能槽位覆盖；默认按原作 1 / 2 / 3 技能顺序，少数需要调整解锁节奏的角色在本表记录 1 / 2 / 3 槽实际技能 ID，生成 `CharacterModel.TemplateSkillIds` 和 `GuaranteedSkillIds` 时按本表覆盖。
- `CharacterInitRange`：1 级基础属性。
- `CharacterAptitudeRange`：60 级目标属性。
- `CharacterRatingWeight`：评分权重。
- `CharacterExp`：升级消耗。
- `Skill`：技能；复刻角色自动导入技能时取原作图鉴链条最高觉醒形态作为锚点，并按原作 1 / 2 / 3 技能槽位顺序直接落表；技能 1 / 2 / 3 当前最高均为 3 级，`PowerLevel1/2/3` 存各级数值，`CooldownLevel1/2/3` 存各级冷却；`PowerSource` 标记倍率来源。
- `Skill` 使用 `Mechanics` / `MechanicParams` 承载原作专属机制扩展；`Mechanics` 为逗号分隔标签，`MechanicParams` 为分号分隔的 `key=value` 参数。
- `SkillEffect`：Buff / Debuff / 特殊效果。普通技能施加的 Buff / Debuff 只在这里定义类型和数值，持续回合由 `Skill.Duration` 定义。
- `InscriptionBook`：印记模板；配置印记家族、品质、类型、共鸣、主词条展示范围、副词条池、词条数量、出售金币和图标。表名保留内部历史命名，运行时掉落会实例化为成品印记。
- `InscriptionBookQuality`：印记品质、主题色、共鸣点数、出售基准和排序。
- `InscriptionResonance`：印记共鸣；配置同系列 2 / 4 点共鸣效果。
- `TowerStage`：塔层。
- `TowerPowerTarget`：主线成长标准和强度目标；按层记录玩家预期等级、预期人数、技能等级与技能倍率、预期开启印记槽、预期印记数量和品质、预期永久家族之力等级和倍率、单人成长实力、队伍成长实力，以及小怪 / 精英 / 首领战验收评分。
- `TowerSubStage`：层内连续小关，配置小关序号、战斗类型、怪物等级、按玩家最多越 3 级打怪目标反推后的敌方生命 / 攻击倍率、可选固定敌阵和掉落表。
- `TowerEnemyPool`：小怪池。
- `BossGroup`：首领组；运行时使用表内角色、等级、站位、技能覆盖和 `StatMultiplier` 强度系数，`StatMultiplier` 与首领身份倍率、早期首领战削弱共同相乘。
- `TowerBossCharacterReward`：首领固定角色奖励；当前只配置第 2 / 5 / 10 层。
- `DungeonDefinition`：副本入口定义；配置副本类型、开放军团声望、最大层数、玩法队伍预设 ID、背景资源 ID、首领半身像资源 ID、属性塔规则和奖励模式。
- `DungeonStage`：副本层配置；配置层数、展示等级、体力消耗、掉落表和属性塔首次通关奖励。
- `DungeonEncounter`：副本层内 5 个连续小关；配置小关序号、战斗类型、怪物等级、连续战斗位置系数和敌方组。
- `DungeonEnemyGroup`：副本敌方组；配置敌方模型、站位、敌人类型、生命 / 攻击倍率和首领特殊机制图标 ID。
- `TerritoryDefinition`：过去时空塔定义；配置塔 ID、名称文本 ID、时空类型、排序、开放军团声望、最大层数、准入评分基础值、每层准入评分增量、要求属性、首领机制组、队伍预设 ID、图标和启用状态。`TimeSpaceType=Past` 表示过去时空，未来时空预留 `Future`。
- `DropTable`：掉落。
- `InitialPlayerData`：初始玩家数据，当前初始金币 1000、初始钻石 100000。

## 关键配置

- `MaxTeamSize = 5`。
- `MaxSkillSlot = 3`。
- `MaxInscriptionBookBag = 300`，表示成品印记实例背包上限；配置名保留内部历史命名。
- `StageProgressRequired = 4` 表示每层最多 4 个连续小关；实际小关数写在 `TowerStage.ProgressRequired`，第 1-4 层为 2，第 5-9 层为 3，第 10 层起为 4。
- `TowerMaxStage = 300`。
- `TowerStaminaMax = 100` 表示体力初始值和上限；爬塔不消耗体力。
- `TowerStaminaRecoverSeconds = 300` 表示每 300 秒恢复 1 点体力。
- `RecruitSingleDiamondCost = 100` 表示招募单抽钻石消耗。
- `RecruitTenDiamondCost = 900` 表示招募十连钻石消耗。
- 招募概率使用两组参数：`RecruitNormalRate*Permille` 表示非保底池，当前 R / SR / SSR / UR 为 850 / 130 / 20 / 0；`RecruitPityRate*Permille` 表示十连保底池，当前 R / SR / SSR / UR 为 0 / 830 / 120 / 50。心愿单每 100 抽额外 1 张 SSR，综合展示概率为 R / SR / SSR / UR = 75.5% / 20.0% / 4.0% / 0.5%。
- 家族之力参数包含：`FamilyPrestigeDuplicateR/SR/SSR/UR/LE = 10/40/200/1600/6400`。只有 `R` / `SR` / `SSR` / `UR` / `LE` 角色进入家族模式并享受家族加成，`SP` 不进入家族模式、不享受家族加成、重复获得不转化为家族之力。重复获得同元素同角色时，该家族永久家族之力未满级则给永久家族之力，满级后给赛季家族之力；赛季家族之力每个赛季清空。
- 技能等级和印记槽由角色等级自动提升或解锁，不配置声望消耗。
- 评分公式按乘法基础实力计算：基础评分 = 生命等价点 × 攻击等价点 × 速度倍率 × `RatingScoreScale`，当前 `RatingScoreScale = 0.02`；技能贡献按已解锁技能 EV / 551 汇总为倍率，最终评分 = 基础评分 × (1 + 技能倍率)。印记提供真实属性词条并通过属性变化进入评分。角色和敌人模板 1 级基础评分按 `RatingLevelOneR/SR/SSR/UR/LE = 200/250/300/350/400` 校准；仙女女王写入金色 `SP` 品质，排序高于 `LE`，属性按 `SSR` 口径生成；60 级生命 / 攻击为 1 级的 `1.1^59` 倍。角色和敌人模板 1 级生命 / 攻击按职业和品质使用标准点，并叠加原作同职业同品质内相对中位数偏移；速度、暴击、爆伤、效果命中和效果抵抗不随等级成长；`HpAtkRatioLevel1 = 2.0`，`HpAtkRatioLevelMax = 2.0`。等级压制配置暂时全为 0，当前不生效。
- `CharacterModel.ReleaseOrderId`：原作家族开放顺序 ID，数值越小越早；无法可靠区分同批先后的家族使用同一个 ID。
- `CharacterModel.IsCollabFamily`：是否为联动限定家族；联动结束后常驻的原作替身家族不标记为联动。
- `CharacterModel.Enabled`：角色模型是否存在；`false` 时导出 JSON 不包含该角色模型，运行时也会过滤，其他表不得引用。
- `CharacterModel.PlayerObtainable`：玩家是否可获取；`true` 时可进入初始角色、首领固定奖励、抽卡、心愿单和角色图鉴。当前首版玩家可获得 59 个家族，按水 / 火 / 风主力品质计算为 R 12、SR 24、SSR 18、UR 5。
- `CharacterModel.EnemyPoolEligible`：是否可进入敌方角色池；怪物池和敌方角色池按该字段筛选，不受 `PlayerObtainable` 缩减影响。
- `CharacterModel.RecommendedInscriptionStats`：角色推荐印记属性，逗号分隔；第 1 个必须是生命 / 攻击 / 速度 3 选 1，后 2 个必须是暴击 / 爆伤 / 命中 / 抵抗 4 选 2。生成时结合职业、定位、技能类型、技能效果和技能机制推导，角色详情印记待选列表按命中数量排序并显示推荐角标。
- `InscriptionBook` 生成 R / SR / SSR / UR 四档印记模板。R 为通用印记且没有套装效果；SR 起有套装效果，套装类型决定可装配槽。SR 只生成 2 件套模板；SSR / UR 生成 2 件和 4 件套模板。每个模板覆盖生命、攻击、速度、暴击、爆伤、效果命中和效果抵抗 7 种主词条。
- R / SR / SSR / UR 分别带 1 / 2 / 3 / 3 条数值词条，运行时掉落时实例化成品印记并生成具体词条。每条数值词条先按 S / A / B / C 权重 10 / 30 / 50 / 80 生成档位，再在档位内随机数值。R 档位边界为 7.2% / 10.8% / 14.4% / 18.0%，SR 为 5.4% / 8.1% / 10.8% / 14.0%，SSR / UR 为 4.8% / 7.2% / 9.6% / 12.0%。百分比保留 1 位小数；速度按同档位乘 100 后取整数并显示 1 位小数。`InscriptionBook.MainMin/MainMax` 仅展示当前主词条可能范围。UR 数值词条和 SSR 一致，额外带 1 条角色限定特效；特效不写入 `InscriptionBook` 数值字段，实例化时写明指定角色，当前临时效果为该指定角色穿戴时生命 / 攻击 +10%。
- 敌方等级强度只来自角色属性成长。主线塔 300 层不占用角色活力值，敌人最高 60 级。前 11 层按新手表固定敌人数量和槽位等级；第 12 层起每层只让敌方队伍中 1 个单位在上一层基础上提升 1 级，优先把 5 只敌人铺满到 60 级；全员 60 级后通过 `TowerSubStage.EnemyHpMultiplier` / `EnemyAtkMultiplier` 继续抬高属性水平。主线敌方强度主要由 `TowerPowerTarget` 按玩家最多越 3 级打怪目标反推到 `TowerSubStage.EnemyHpMultiplier` / `EnemyAtkMultiplier`；第 50 层起部分主塔小关通过 `TowerSubStage.EnemyGroupId` 引用 `DungeonEnemyGroup` 固定敌阵，用于策略队和纯色队验证；副本连续战斗削弱仍写入 `DungeonEncounter.EnemyHpMultiplier` / `EnemyAtkMultiplier`。
- 主线塔按层内小关记录奖励首通状态，掉落入口以 `TowerSubStage.DropTableId` 为准。小怪关仅掉落金币，不掉落印记、钻石或其他掉落表物品；精英关和首领关首通必掉 1 枚成品印记，重复刷精英关和首领关时先按层数反推印记掉率，命中后再抽品质。重复刷同一关时金币使用层数基础值并做 0.8~1.2 浮动，第 1 层从 10 金币开始；首通金币按重复金币乘以首通 / 重复差距反推且固定发放。首通与重复差距从第 1 层约 5:1 逐步拉大到第 300 层约 200:1。
- 古岩王座、赤焰深渊、冥魂圣所是重复挑战副本，各 11 层，体力消耗按 1-3 / 4-6 / 7-9 / 10-11 层为 5 / 6 / 7 / 8；每层胜利固定掉落 1 枚成品印记，副本内部 3 个印记家族等权。
- 属性塔包含水塔、火塔、风塔，各 50 层，不消耗体力，不重复挑战；首次通关奖励由 `DungeonStage.FirstClearDiamond` 和 `FirstClearGoldFormula` 表达。
- 军团声望用于过去时空塔和部分副本入口开放。过去时空塔当前为消耗活力点且不会遇到其他玩家的玩法入口；每座塔固定 50 层，层数等于怪物等级，每层按 `AdmissionPowerBase + (层数 - 1) * AdmissionPowerPerFloor` 检查队伍评分。每座塔每层首次通关给 1 枚成品印记，并按第 1 层 10、第 2 层 11、依次每层 +1 给军团声望；重复挑战已通关层消耗 5 体力，并必掉 1 枚成品印记。单塔金币产出按已通关层数计算为 `(已通关层数 + 9) * 10` / 分钟，所有塔相加后在线和离线都按分钟累计到待领取池，最多保存 8 小时产出，玩家在主界面手动收取。`RequiredElement` 为空表示任意角色可进；水 / 火 / 风塔按层段要求对应属性人数 1 / 2 / 3 / 4。首领机制保存在 `BossMechanicGroup`，用于古岩王座、赤焰深渊和冥魂圣所后续复刻首领机制。

## 文本规则

所有显示文本使用 `LanguageText` 的 ID 引用，不在业务表直接写显示文本。角色名和技能名控制在 2 到 6 个汉字。

## 导出规则

- `tools/build_game_data_mvp.py` 生成 `docs/数据表/templates/GameData_MVP.xlsx`。
- `tools/export_game_data_mvp.py` 导出 `generated/game-data/mvp` 和 `Assets/Resources/GameData/MVP`。
- `generated` 和 `Assets/Resources/GameData/MVP` 是产物，不手改。

