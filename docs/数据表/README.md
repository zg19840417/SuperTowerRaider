# 数据表索引

Excel 是主数据源，JSON 是导出产物。

## 常用文件

- [Excel 表结构设计](./Excel表结构设计.md)
- [GameData_MVP.xlsx](./templates/GameData_MVP.xlsx)

`docs/数据表/templates/GameData_MVP.xlsx` 是当前唯一主 Excel。项目内不保留第二份同名模板，避免 AI 或人工误改错误数据源。

## 当前关键表

- `LanguageText`：语言文本。
- `GlobalConfig`：全局配置；当前包含招募非保底 / 保底概率、心愿抽数、家族声望产出和属性显示上限。
- `CharacterModel`：角色和怪物模板。
- `CharacterInitRange`：1 级基础属性。
- `CharacterAptitudeRange`：99 级目标属性。
- `CharacterExp`：升级金币消耗。
- `Skill`：技能。
- `InscriptionBook` / `InscriptionBookQuality`：印记书道具和品质。
- `TowerStage`：塔层。
- `TowerEnemyPool`：小怪池。
- `BossGroup`：首领轮换。
- `TowerBossCharacterReward`：首领固定角色奖励；当前只配置第 1-3 层。
- `DropTable`：掉落。
- `InitialPlayerData`：初始玩家数据。

## 规则

- 改数据先改 `tools/build_game_data_mvp.py`。
- 再运行生成和导出脚本。
- 不直接改 `generated` 或 `Assets/Resources/GameData/MVP` 下的 JSON。

## 当前示例数据

- 覆盖 99 层塔、小怪池、首领组、掉落表。
- 覆盖角色、怪物、固定 3 技能、印记书和初始玩家数据。

