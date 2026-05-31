# 玩家可见文本规则

- 玩家可见文本必须走 `LanguageText` ID。
- 不在运行时代码中新增长中文硬编码。
- UI 文本新增要同步语言表主链路。
- 乱码问题先运行 `python tools/scan_mojibake.py` 定位源文件。

