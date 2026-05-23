# 工具说明

本目录只放当前仍可能被使用的本地工具。归档脚本放入 `tools/archive/`，归档内容不作为当前规范或实现参考。

使用原则：

- 数据改动必须先改 `tools/build_game_data_mvp.py`，再生成 Excel / JSON，不能手工改导出的 JSON。
- 运行时数据导出使用 `tools/export_game_data_mvp.py`。
- 审计脚本只用于发现问题或校准数值，不直接代表当前产品口径。
- 美术生成脚本只替换对应资源文件，不应修改数据表或导出 JSON。

## 当前工具索引

| 类别 | 脚本 | 用途 | 状态 |
| --- | --- | --- | --- |
| 数据主链路 | `build_game_data_mvp.py` | 生成 / 更新 MVP Excel 和配套数据源。 | 当前可用 |
| 数据主链路 | `export_game_data_mvp.py` | 从 Excel 导出 JSON，可同步到 Unity Resources。 | 当前可用 |
| 数据主链路 | `scan_mojibake.py` | 定位玩家可见文本乱码源头。 | 当前可用 |
| UI 健康检查 | `check_game_ui_root_growth.py` | 检查 `GameUiRoot.cs` 是否继续膨胀。 | 当前可用 |
| 数值审计 | `audit_tower_balance.py` | 审计自动挂机塔数值、奖励和装备掉落预期。 | 当前审计 |
| 数值审计 | `audit_character_balance.py` | 审计角色属性成长和评分口径。 | 当前审计 |
| 数值审计 | `audit_skill_balance.py` | 审计技能倍率和效果强度。 | 当前审计 |
| 数值审计 | `audit_available_skill_decomposition.py` / `audit_r_skill_decomposition.py` / `audit_original_skill_replication.py` | 审计原作技能拆分和复刻参考。 | 当前审计，结果需人工判断 |
| 数值审计 | `audit_pvp_balance_offline.py` | 离线 PVP 强度探索。 | 实验审计，不作为当前玩法入口 |
| 数值审计 | `simulate_tower_1_10.py` / `sandbox_defense_return.py` | 早期塔和防御收益临时模拟。 | 实验审计，后续可归档 |
| 数值审计 | `summarize_character_battle_audit.py` | 汇总角色战斗审计 CSV。 | 辅助审计 |
| 原作资料 | `fetch_swarfarm_sources.py` / `export_original_character_reference.py` / `polish_skill_texts.py` | 抓取、导出和整理原作参考资料。 | 当前参考，不能单独决定当前口径 |
| 美术生成 | `generate_character_portraits.py` / `generate_monster_portraits.py` | 生成角色和怪物立绘。 | 当前可用 |
| 美术生成 | `generate_missing_battle_sprites.py` / `generate_battle_pixel_effects.py` / `generate_role_pixel_icons.py` / `generate_tower_pixel_animation.py` | 生成战斗像素资源、图标和塔动画资源。 | 当前可用，需按美术规范验收 |
| 美术辅助 | `build_battle_sprite_board_template.py` / `build_battle_sprite_image2_prompts.py` / `portrait_review_server.py` | 生成提示词、评审模板或本地预览。 | 辅助工具 |
| 兼容入口 | `build_game_data_mvp.mjs` | 历史 Node 入口。 | 暂不作为当前推荐入口，后续确认无引用后归档 |

## MVP 数据导出

主数据源：

```text
docs/数据表/templates/GameData_MVP.xlsx
```

导出命令：

```text
python tools/export_game_data_mvp.py
```

运行依赖：

```text
pip install -r tools/requirements.txt
```

默认输出目录：

```text
generated/game-data/mvp
```

同步输出到 Unity `Resources`：

```text
python tools/export_game_data_mvp.py --unity-output Assets/Resources/GameData/MVP
```

导出规则：

- 每个 Sheet 导出为一个 JSON 文件，文件名使用小写下划线。
- `Comment` 字段只作为策划备注，不写入 JSON。
- `manifest.json` 记录 Sheet、文件名和行数。
- JSON 是导出产物，不能作为手工维护入口。

校验命令：

```text
python tools/export_game_data_mvp.py --validate-only
```

当前校验范围：

- 必要 Sheet 必须存在。
- 表内唯一键不能重复。
- 引用 ID 必须存在。
- `NameTextId`、`DescTextId` 等语言字段必须引用 `LanguageText`。
- 数值范围必须满足 `Min <= Max`。
- 权重字段必须大于 0。
- 小人评分权重总和必须为 1。
- `CharacterExp` 必须覆盖 1-60 级。
- `TowerStage` 必须覆盖 1-300 层。
- BOSS 阵容每组至少配置 1 个单位；首领从光 / 暗参考角色中轮换，且站位不能重复。
- `TowerEnemyPool` 普通小怪池混用水 / 火 / 风三系专用小怪和 `EnemyPoolEligible=true` 的角色型敌人；光 / 暗只允许作为精英或首领出现。

## 角色立绘生成

正式角色和怪物立绘统一为 `1024×1312` PNG，资源放在：

```text
Assets/Resources/CardPortrait
```

正式角色立绘通过本地 ComfyUI 生成并按 `CharacterModel.SpriteId` 同名替换：

```text
python tools/generate_character_portraits.py --skip-valid --delete-unreferenced-invalid
```

脚本读取导出的 `character_model.json` 来确认正式角色引用，只替换同名 PNG 资源，不直接修改 JSON 数据；未被正式角色引用且尺寸不符合规范的旧角色测试图会被清理。
