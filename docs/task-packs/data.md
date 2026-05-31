---
applies_to: data
must_read_when: data_or_text_task
read_sections: [默认必读, 条件读取, 默认不读]
skip_when: non_data_task
expands: [docs/context/data-rules.md, docs/数据表/README.md]
---

# Data Task Pack

## 默认必读

- `docs/AI_TASK_GATE.md`
- `docs/context/data-rules.md`
- `docs/数据表/README.md`
- 需要改表结构或字段时读 `docs/数据表/Excel表结构设计.md`

## 条件读取

- 运行时加载或存档：读 `docs/技术方案/数据与运行时.md`。
- UI 文本迁移：读 `docs/界面设计/UI硬编码中文迁移清单.md`。
- 装备数据：读 `docs/context/equipment.md`。
- 角色 / 技能数据：读对应 gameplay pack 条目。

## 默认不读

- 直接编辑导出 JSON。
- 与本次表无关的全量数据文档。
