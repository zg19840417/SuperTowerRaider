# 工具说明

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
