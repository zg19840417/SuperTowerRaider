---
applies_to: routing
must_read_when: non_chat_task
read_sections: [一级路由, 组合规则, 不读规则]
skip_when: pure_chat_or_trivial_answer
expands: [docs/DOC_INDEX.json, docs/KEYWORD_ROUTE.json, docs/task-packs/README.md]
---

# AI 文档路由

本文件只负责把需求路由到最小 task pack。具体必读和条件读取由 pack 决定。

最高原则：

1. 不漏硬规则：所有非闲聊任务先读 `docs/AI_TASK_GATE.md`。
2. 少读文档：默认一次只读一个 task pack 和一个直接相关业务文档。
3. 按需展开：只有 pack 明确要求或当前证据不足时，才读细则文档。

## 使用流程

1. 判断需求类型。
2. 读取 `docs/AI_TASK_GATE.md`。
3. 读取下表对应 task pack。
4. 只读取 pack 指定的直接相关文档。
5. 回复中列出：需求类型、必读、条件读取、本次不读。
6. 任何扩展读取都要说明理由；没有理由不得扩展。

## 一级路由

| 需求类型 | 默认 task pack | 直接相关文档示例 |
| --- | --- | --- |
| UI、布局、按钮、页面、参考图、点击热区、文字溢出 | `docs/task-packs/ui.md` | 背包读 `docs/策划/system-rework/06-bag.md`；登录读 `01-login.md`；招募读 `10-recruit.md` |
| 数据表、语言表、导出、乱码、JSON 同步 | `docs/task-packs/data.md` | `docs/数据表/Excel表结构设计.md` 的相关章节 |
| 代码实现、架构边界、测试入口、模块拆分 | `docs/task-packs/code.md` | 本次系统对应技术方案文档 |
| 玩法、战斗、角色、装备、事件、章节地图 | `docs/task-packs/gameplay.md` | `docs/context/` 下对应单个当前口径模块 |
| 美术资源、像素立绘、战斗背景、提示词 | `docs/task-packs/art.md` | 当前资源对应美术规范或清单 |
| 验收、截图、运行态、本地验证、完成前检查 | `docs/task-packs/verification.md` | 本次改动对应验证基线 |
| Git、提交、收尾 | `docs/AI_TASK_GATE.md` | 需要 issue/PR 时读 `docs/agents/issue-tracker.md` |

## 组合规则

- UI + 文本：`ui.md` + `data.md`。
- UI + 数据展示：先 `ui.md`，只有字段或表结构不清楚时再读 `data.md`。
- 战斗 / 角色 / 装备代码：`gameplay.md` + `code.md`。
- 美术替换进 UI：`art.md` + `ui.md`。
- 完成前验收：当前 pack + `verification.md`。

## 不读规则

- 默认不读 `archive/`。
- 默认不读整套同领域文档。
- 默认不读与当前页面、系统、资源无关的参考图。
- 默认不读导出 JSON 作为主源。

## 拆分规则

当一个需求默认需要读取超过 1 个 task pack 加 2 个业务文档，说明路由或文档还不够细，先优化文档系统。

拆分优先采用：

- 总文档：快速口径、模块索引、读取规则。
- 子文档：实际细则。
- task pack：压缩后的不漏规则清单。
