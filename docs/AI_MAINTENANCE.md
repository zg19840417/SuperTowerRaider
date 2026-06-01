# AI 长期维护规范

本文件只保留长期维护入口，不重复承载硬规则细节。收到具体任务时，先读 `docs/AI_TASK_GATE.md` 和 `docs/AI_DOC_ROUTER.md`，再按 task pack 读取最小必要文档。

## 长期目标

- Unity 竖屏像素风手游。
- 默认 1 人 + AI 长期维护。
- 安卓中低端设备优先。
- 小而完整、风格统一、体验稳定、低复杂度、高可维护性。
- AI 新线程必须能快速接手，不依赖只有资深程序员才能理解的架构。

## 规则入口

- 技术优先级、禁止事项、兼容 / 兜底规则：`docs/rules/architecture-priority.md`。
- 数据主源和导出规则：`docs/rules/data-source.md`。
- 玩家可见文本规则：`docs/rules/language-text.md`。
- UI 布局和父容器排查规则：`docs/rules/ui-layout.md`。
- 美术资源规则：`docs/rules/art-source.md`。
- Git 边界：`docs/rules/git-boundary.md`。
- 完成前验证：`docs/rules/verification.md`。

## 维护入口

- 当前架构健康与复杂度复查：`docs/维护/代码模块化与数据表结构审查.md` 的“架构健康复查”子模块。
- 模块化、数据表结构和后续优先级：`docs/维护/代码模块化与数据表结构审查.md`。
- 项目瘦身、旧口径残留和四维一致性：`docs/维护/项目瘦身四维一致性审计.md`。
- UI 历史硬编码中文迁移：`docs/维护/UI硬编码中文迁移清单.md`。
- 装备内部命名迁移：`docs/维护/装备内部命名迁移计划.md`。

## 当前重点风险

- `Assets/Scripts/Runtime/UI/GameUiRoot.cs` 仍是最高优先级 UI 架构风险；新增较大 UI 必须优先拆到独立小模块。
- `Assets/Scripts/Runtime/Battle/BattleSimulator.cs` 后续新增技能机制时需要控制局部复杂度。
- 运行时代码中的直接显示文本需要继续收敛到 `LanguageText`。
- 当前唯一主 Excel 是 `docs/数据表/templates/GameData_MVP.xlsx`；禁止重新引入第二份模板或直接手改 JSON。
