# 新增或修改玩家可见文本

## 最小读取

- `docs/AI_TASK_GATE.md`
- `docs/task-packs/data.md`
- `docs/rules/language-text.md`

## 修改路径

- 先改 `tools/build_game_data_mvp.py`
- 再生成 Excel 和 JSON
- 运行时代码只引用 `LanguageText` ID

## 禁止

- 不在运行时代码中新增长中文硬编码。
- 不直接手改导出 JSON。

## 验证

- `python tools/scan_mojibake.py`
- 数据生成和导出脚本

