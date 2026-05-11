# 美术资源索引

当前美术资源服务自动战斗爬塔、副本、角色详情和背包界面。

## 范围

- 角色和怪物卡面。
- 技能图标。
- Buff / Debuff 图标。
- 战斗像素立绘。
- 2D 平面战斗背景。
- 副本入口图标、专属战斗背景和首领半身像。

## 副本资源

- 副本专属背景放在 `Assets/Resources/UI/BattleBackgrounds`，资源 ID 写入 `DungeonDefinition.BackgroundId`。
- 印记副本首领半身像放在 `Assets/Resources/UI/BattleSprites`，资源 ID 写入 `DungeonDefinition.BossSpriteId`。
- 古岩王座、赤焰深渊、冥魂圣所的最终首领使用透明 PNG 半身像，占位方向为宽 256-300、高约 640，底部锚点居中偏下，视觉可占据后排纵向 3 格高度，但判定仍是后排中间 1 个单位。
- 属性塔使用共享背景 `dungeon_bg_element_tower`，水 / 火 / 风的差异优先通过界面主题色和后续特效表达。

## 当前占位资源

- `dungeon_bg_ancient_rock_throne.png`：古岩王座背景。
- `dungeon_bg_crimson_abyss.png`：赤焰深渊背景。
- `dungeon_bg_soul_sanctum.png`：冥魂圣所背景。
- `dungeon_bg_element_tower.png`：属性塔背景。
- `boss_ancient_rock_king.png`：古岩君王半身像。
- `boss_crimson_tyrant.png`：赤焰暴君半身像。
- `boss_soul_judicator.png`：冥魂裁决者半身像。
