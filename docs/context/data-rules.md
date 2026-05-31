## 数据规则

- Excel 是主数据源，JSON 是导出产物。
- 改游戏数据时先改 `tools/build_game_data_mvp.py`，再生成 Excel 和 JSON。
- 文本通过 `LanguageText` ID 引用；角色、技能和常规增益 / 减益名称优先使用本地原作数据中的名称。
- 玩家可见文本出现典型 UTF-8 / GBK 错读乱码时，先跑 `python tools/scan_mojibake.py` 定位源文件；修复时必须修源代码或 Excel / 生成脚本，不只改导出的 JSON。
