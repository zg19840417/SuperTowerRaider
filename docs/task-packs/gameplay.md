---
applies_to: gameplay
must_read_when: gameplay_or_balance_task
read_sections: [默认必读, 条件读取, 默认不读]
skip_when: non_gameplay_task
expands: [docs/context/]
---

# Gameplay Task Pack

## 默认必读

- `docs/AI_TASK_GATE.md`
- 按需求只读一个当前口径模块：
  - 自动塔 / 主线 / 奖励 / 新手引导：`docs/context/core-gameplay.md`
  - 角色 / 职业 / 属性 / 品质：`docs/context/characters-and-attributes.md`
  - 装备：`docs/context/equipment.md`
  - 事件 / 驻扎：`docs/context/events.md`
  - 章节地图：`docs/context/chapter-map-current.md`

## 条件读取

- 战斗、Buff、首领：读 `docs/策划/战斗技能与首领.md` 和 `docs/技术方案/战斗爬塔与敌人.md`。
- 技能复刻 / 描述 / 等级拆分：读 `docs/策划/技能复刻与拆分防错指南.md`。
- 世界地图章节化：读 `docs/策划/世界地图章节化玩法方案.md` 或 `docs/策划/当前章节地图与演绎区方案.md`。
- 数据落地：叠加 `docs/task-packs/data.md`。

## 默认不读

- UI 详细规范，除非需求涉及界面。
- 美术资源，除非需求涉及资源生成或替换。
