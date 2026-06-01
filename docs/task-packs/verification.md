---
applies_to: verification
must_read_when: before_claiming_complete
read_sections: [默认必读, 条件读取, 默认不读]
skip_when: no_completion_claim
expands: [docs/技术方案/Unity入口与测试.md, docs/recipes/ui-screenshot-verification.md]
---

# Verification Task Pack

## 默认必读

- `docs/AI_TASK_GATE.md`
- 本次改动对应 task pack 的验证段落

## 条件读取

- Unity 入口 / 测试：读 `docs/技术方案/Unity入口与测试.md`。
- UI 截图：读 `docs/recipes/ui-screenshot-verification.md`；需要尺寸和场景矩阵时再读其 `baseline.md`。
- UI Root 膨胀：运行 `python tools/check_game_ui_root_growth.py`。
- 文档 / 中文 / 文本：运行 `python tools/scan_mojibake.py`。
- 数据：运行生成和导出脚本。
- 需要记录验证发现：写入 `docs/维护/验证发现记录.md`。

## 默认不读

- 与本次改动无关的全量验收文档。
