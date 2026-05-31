## 常用代码入口

- 数据生成：`tools/build_game_data_mvp.py`
- 数据导出：`tools/export_game_data_mvp.py`
- UI 根文件膨胀检查：`tools/check_game_ui_root_growth.py`
- 数据加载：`Assets/Scripts/Runtime/Data`
- 属性计算：`Assets/Scripts/Runtime/Characters/CharacterAttributeCalculator.cs`
- 战斗模拟：`Assets/Scripts/Runtime/Battle/BattleSimulator.cs`
- 爬塔入口：`Assets/Scripts/Runtime/Tower`
- UI 入口：`Assets/Scripts/Runtime/UI/GameUiRoot.cs`，仅作为历史 UI 总入口和调度入口维护；新增较大 UI 默认拆到同目录独立 `GameUiXxxPanel.cs` / `GameUiXxxComponents.cs` partial 文件，提交前运行 `python tools/check_game_ui_root_growth.py`。
