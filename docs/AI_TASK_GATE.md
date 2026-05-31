---
applies_to: all_tasks
must_read_when: non_chat_task
read_sections: [必做流程, 全局硬规则, 完成前验证]
skip_when: pure_chat_or_trivial_answer
expands: [docs/rules/README.md, docs/task-packs/README.md]
---

# AI 任务门禁

本文件是所有非闲聊任务的最小硬规则清单。目标是在不漏关键规则的前提下，避免每次读取大量文档。

## 必做流程

1. 先按 `docs/AI_DOC_ROUTER.md` 判断任务类型和 task pack。
2. 回复开头说明本次文档路由：需求类型、必读、条件读取、本次不读。
3. 只读本次 task pack 和直接相关页面 / 系统文档。
4. 扩展读取必须先写明理由：当前 pack 缺什么证据、要补哪份文档、读完后决定什么。
5. 如果 task pack 无法覆盖需求，先补路由或拆文档，再继续。

## 全局硬规则

- 数据：Excel / 生成脚本是主源，JSON 是导出物；不直接改 JSON。
- 文本：玩家可见文本必须走 `LanguageText` ID；不在运行时代码中新增长中文硬编码。
- UI：先读 `docs/界面设计/UI_TASK_STARTER.md` 和对应页面记录；未说明页面类型、容器层级、布局方式前不改 UI。
- 美术：先建立原作参考和项目画风对照，再生成或替换资源。
- 归档：默认不读 `archive/`，除非项目负责人明确要求回看历史。
- Unity：除非明确允许，不连接 Unity / MCP / 模拟器自动化。
- 兼容 / 兜底：准备加入兼容、兜底或新旧口径并行时，先说明“不兜底方案”和“兜底方案”，未确认不实现。
- Git：只提交本次任务相关文件；不回退、覆盖或提交来源不明改动；不自动推送。
- 架构：可维护性 > 一致性 > 可读性 > 稳定性 > 开发效率 > 高级架构；不主动引入 ECS、DOTS、复杂事件总线、过度抽象或未经确认的大重构。

细则按需展开：`docs/rules/`。

## 完成前验证

- 代码 / UI 改动后说明验证了什么，没验证什么。
- UI 改动提交前默认运行 `python tools/check_game_ui_root_growth.py`。
- 文档或中文文本改动后默认运行 `python tools/scan_mojibake.py`。
- 数据改动走生成脚本和导出链路。
