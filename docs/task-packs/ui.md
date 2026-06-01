---
applies_to: ui
must_read_when: ui_task
read_sections: [默认必读, 条件读取, 默认不读]
skip_when: non_ui_task
expands: [docs/界面设计/UI_TASK_STARTER.md]
---

# UI Task Pack

## 默认必读

- `docs/AI_TASK_GATE.md`
- `docs/界面设计/UI_TASK_STARTER.md`
- 当前页面对应文档：例如背包读 `docs/策划/system-rework/06-bag.md`

## 条件读取

- 战斗、探索、地图、营地、主页、登录等游戏画面 UI：读 `docs/界面设计/正式UI方案/game-ui-frontend.md`。
- 参考图：先查 `docs/preview/system-rework/reference-index.json`，只打开当前页面对应图片。
- 截图验收：读 `docs/recipes/ui-screenshot-verification.md`；需要尺寸和场景矩阵时再读其 `baseline.md`。
- UI 膨胀或拆组件：读 `docs/界面设计/UI架构治理清单.md`。
- 开工包覆盖不了的细则：先查 `docs/界面设计/UI_RULES.md`，再只读命中的具体子模块。
- 文本新增：叠加 `docs/task-packs/data.md`。

## 默认不读

- `docs/界面设计/archive/`
- 整套 `docs/策划/system-rework/`
- 与当前页面无关的参考图和页面记录

