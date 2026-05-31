# 数据表索引

Excel 是主数据源，JSON 是导出产物。

## 读取规则

- 先按 `docs/task-packs/data.md` 判断是否需要表结构、文本规则或导出规则。
- [Excel 表结构设计](./Excel表结构设计.md) 已拆成“总入口 + 同名目录子模块”，默认只读命中模块。
- JSON 是导出产物，不作为主源读取或手改。

## 常用文件

- [Excel 表结构设计](./Excel表结构设计.md)
- [GameData_MVP.xlsx](./templates/GameData_MVP.xlsx)

`docs/数据表/templates/GameData_MVP.xlsx` 是当前唯一主 Excel。项目内不保留第二份同名模板，避免 AI 或人工误改错误数据源。

## 当前关键表

- `LanguageText`：语言文本。
- `GlobalConfig`：全局配置；当前包含招募非保底 / 保底概率、心愿抽数、家族之力产出和属性显示上限。
- `CharacterModel`：角色和怪物模板。
- `CharacterInitRange`：1 级基础属性。
- `CharacterAptitudeRange`：60 级目标属性。
- `CharacterExp`：升级金币消耗。
- `Skill`：技能。
- `InscriptionBook` / `InscriptionBookQuality`：装备模板和品质；`InscriptionBook` 是内部历史表名。
- `ChapterDefinition` / `ChapterTask` / `ChapterMapNode`：世界地图章节、章节任务和地图节点。
- `ChapterWildNode` / `ChapterWildEnemyPool`：章节野外刷怪点和敌人池。
- `ChapterDungeon` / `ChapterDungeonEvent`：章节副本和副本事件链。
- `TowerStage`：塔层。
- `TowerEnemyPool`：小怪池。
- `BossGroup`：主线每层首领组；运行时使用表内角色、等级、站位、技能覆盖和强度系数。
- `TowerBossCharacterReward`：首领固定角色奖励；当前只配置第 2 / 5 / 10 层。
- `DropTable`：掉落。
- `InitialPlayerData`：初始玩家数据。

## 规则

- 改数据先改 `tools/build_game_data_mvp.py`。
- 再运行生成和导出脚本。
- 不直接改 `generated` 或 `Assets/Resources/GameData/MVP` 下的 JSON。

## 当前示例数据

- 覆盖 200 层起始之塔、元素塔 / 考验塔、小怪池、首领组、掉落表。
- 覆盖世界地图章节化第一章样例：村庄、6 个野外刷怪点、1 个副本和食物体力配置。
- 覆盖角色、怪物、固定 3 技能、装备模板和初始玩家数据。

