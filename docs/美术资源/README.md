# 美术资源索引

当前美术资源服务自动战斗爬塔、副本、角色详情和背包界面。

## 范围

- 角色和怪物卡面。
- 技能图标。
- Buff / Debuff 图标。
- 战斗像素立绘。
- 2D 平面战斗背景。
- 副本入口图标、专属战斗背景和首领半身像。

## 自动塔战斗背景

- 自动挂机塔的塔内视角战斗背景设计见 `自动塔战斗背景设计规范.md`。
- 当前 11 座自动塔需要各自独立的塔内战斗背景：起始之塔、5 座元素塔、5 座考验塔。
- 自动塔战斗背景必须服务战斗演示可读性：清晰地面、左右站位、中间施法位、少前景遮挡、不画角色 / 怪物 / UI / 文字。
- 后续使用 Image2 生成自动塔背景时，先按 `自动塔战斗背景设计规范.md` 的统一骨架生成，再按每座塔的主题差异调整。

## 副本资源

- 副本专属背景放在 `Assets/Resources/UI/BattleBackgrounds`，资源 ID 写入 `DungeonDefinition.BackgroundId`。
- 印记副本首领半身像放在 `Assets/Resources/UI/BattleSprites`，资源 ID 写入 `DungeonDefinition.BossSpriteId`。
- 古岩王座、赤焰深渊、冥魂圣所的最终首领使用透明 PNG 半身像，占位方向为宽 256-300、高约 640，底部锚点居中偏下，视觉可占据后排纵向 3 格高度，但判定仍是后排中间 1 个单位。
- 旧属性塔共享背景 `dungeon_bg_element_tower` 仅作为未替换前的历史占位；当前自动塔美术口径要求 11 座自动塔各自拥有独立塔内战斗背景。

## 当前占位资源

- `dungeon_bg_ancient_rock_throne.png`：古岩王座背景。
- `dungeon_bg_crimson_abyss.png`：赤焰深渊背景。
- `dungeon_bg_soul_sanctum.png`：冥魂圣所背景。
- `dungeon_bg_element_tower.png`：属性塔背景。
- `boss_ancient_rock_king.png`：古岩君王半身像。
- `boss_crimson_tyrant.png`：赤焰暴君半身像。
- `boss_soul_judicator.png`：冥魂裁决者半身像。

## 当前战斗立绘缺口

运行时已支持以下确定命名别名：`_sniper_mk_i` 使用 `_sniper_mki`，`_robo` 使用 `_robo_robo`，`_dr_plasma` 使用 `_dr_plasma_dr`。这些不再视为缺图。

当前有 9 个敌方池可用模型需要重做战斗立绘。上一批生成图不符合项目像素战斗立绘规范，不能视为合格补齐资源。重做前必须先读 `战斗像素立绘生成规范.md` 和 `缺失战斗立绘参考清单.md`。

- `char_sw_fire_horus`
- `char_sw_water_horus`
- `char_sw_wind_horus`
- `char_sw_light_horus`
- `char_sw_dark_horus`
- `char_sw_dark_vampire_lord`
- `char_sw_fire_shadow_claw`
- `char_sw_wind_lollipop_warrior`
- `char_sw_light_dual_blade`

上一批不合格源图保存在 `generated/battle-sprites/source`，规整后的切片保存在 `generated/battle-sprites/slices`，批次预览图为 `generated/battle-sprites/preview/missing_battle_sprites_preview.png`。这些文件仅作为反例和重做前对照，不作为最终美术资源验收依据。
