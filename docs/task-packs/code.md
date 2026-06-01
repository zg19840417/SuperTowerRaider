---
applies_to: code
must_read_when: code_change_task
read_sections: [默认必读, 条件读取, 默认不读]
skip_when: non_code_task
expands: [docs/rules/architecture-priority.md, docs/技术方案/README.md]
---

# Code Task Pack

## 默认必读

- `docs/AI_TASK_GATE.md`
- `docs/rules/architecture-priority.md`
- 本次系统对应技术方案文档

## 条件读取

- UI 代码：叠加 `docs/task-packs/ui.md`。
- 数据代码：叠加 `docs/task-packs/data.md`。
- 战斗 / 塔 / 角色：叠加 `docs/task-packs/gameplay.md`。
- 完成前复杂度复查：读 `docs/维护/代码模块化与数据表结构审查.md` 的“架构健康复查”子模块或对应维护审查文档。

## 默认不读

- 无关业务领域文档。
- 归档技术方案，除非任务是清理旧逻辑。
