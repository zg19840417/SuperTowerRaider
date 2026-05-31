---
applies_to: code
must_read_when: code_change_task
read_sections: [默认必读, 条件读取, 默认不读]
skip_when: non_code_task
expands: [docs/AI_MAINTENANCE.md, docs/技术方案/README.md]
---

# Code Task Pack

## 默认必读

- `docs/AI_TASK_GATE.md`
- `docs/AI_MAINTENANCE.md` 中 `技术优先级`、`代码与架构规则`
- 本次系统对应技术方案文档

## 条件读取

- UI 代码：叠加 `docs/task-packs/ui.md`。
- 数据代码：叠加 `docs/task-packs/data.md`。
- 战斗 / 塔 / 角色：叠加 `docs/task-packs/gameplay.md`。
- 完成前复杂度复查：读 `docs/ARCHITECTURE_HEALTH.md` 或对应维护审查文档。

## 默认不读

- 无关业务领域文档。
- 归档技术方案，除非任务是清理旧逻辑。
