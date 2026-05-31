# 美术资源索引

当前美术资源服务自动战斗爬塔、事件、角色详情和背包界面。

## 读取规则

- 先按 `docs/task-packs/art.md` 选择当前资源类型。
- 长文档采用“总入口 + 同名目录子模块”，默认只读命中的资源或提示词。
- 旧资源、反例和归档素材不作为当前验收依据。

## 范围

- 角色和怪物卡面。
- 技能图标。
- Buff / Debuff 图标。
- 战斗像素立绘。
- 2D 平面战斗背景。
- 自动塔世界地图、塔节点立绘、事件入口图标和事件首领展示资源。

## 自动塔战斗背景

- 自动挂机塔的塔内视角战斗背景设计见 `自动塔战斗背景设计规范.md`。
- 当前 11 座自动塔需要各自独立的塔内战斗背景：起始之塔、5 座元素塔、5 座考验塔。
- 自动塔战斗背景必须服务战斗演示可读性：清晰地面、左右站位、中间施法位、少前景遮挡、不画角色 / 怪物 / UI / 文字。
- 后续使用 Image2 生成自动塔背景时，先按 `自动塔战斗背景设计规范.md` 的统一骨架生成，再按每座塔的主题差异调整。

## 历史副本资源

旧副本、旧属性塔和过去时空入口已经退出当前玩法和 UI 口径。历史副本背景、首领半身像和旧属性塔共享背景不再作为新增或替换资源目标，已从正式运行时资源目录移除；后续资源制作优先服务 11 座自动挂机塔、事件首领和角色 / 怪物战斗立绘。

## 当前占位资源

正式资源目录只保留当前玩法会引用的资源。若后续需要回看历史副本素材，必须先从归档或生成记录中恢复，并重新按当前美术规范和引用链路验收。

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
