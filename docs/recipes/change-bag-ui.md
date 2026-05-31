# 修改背包界面

## 最小读取

- `docs/AI_TASK_GATE.md`
- `docs/task-packs/ui.md`
- `docs/界面设计/UI_TASK_STARTER.md`
- `docs/策划/system-rework/06-bag.md`

## 条件读取

- 文本新增：`docs/task-packs/data.md`
- 装备字段不清楚：`docs/context/equipment.md`
- 参考图：只打开背包相关 `ref-bag-*.png`
- 完成前截图验收：`docs/task-packs/verification.md`

## 代码入口

- `Assets/Scripts/Runtime/UI/GameUiBagPanel.cs`
- 必要时看 `Assets/Scripts/Runtime/UI/GameUiDesignSystemComponents.cs`
- 避免无必要扩大 `GameUiRoot.cs`

## 验证

- `python tools/check_game_ui_root_growth.py`
- 文本变更时 `python tools/scan_mojibake.py`

