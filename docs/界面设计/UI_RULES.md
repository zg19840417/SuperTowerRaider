# UI 规则总入口

本文件是 UI 规则的唯一上层入口。UI 任务默认先读 `docs/界面设计/UI_TASK_STARTER.md` 和当前页面记录；只有开工包覆盖不了时，才按本索引读取具体子模块。

## 规则分层

- 页面方案、布局落地、组件化、验收流程：见 `docs/界面设计/正式UI方案.md`。
- Token、按钮、文字、面板、格子、页签、资源和组件映射：见 `docs/界面设计/基础美术规则索引.md`。
- UI 膨胀、拆组件、阶段优先级和改动前后检查：见 `docs/界面设计/UI架构治理清单.md`。

## 常见读取

- 参考图还原：当前页面记录 + `正式UI方案/unity-layout.md` + 必要的基础美术子模块。
- 按钮大小 / 热区：`基础美术规则索引/buttons.md`，必要时补 `正式UI方案/componentization.md`。
- 父容器 / RectTransform / LayoutGroup：`正式UI方案/unity-layout.md`。
- 页面模板 / 面板 / 格子：`基础美术规则索引/page-templates.md` + `基础美术规则索引/panels-and-grids.md`。
- 截图验收：`docs/recipes/ui-screenshot-verification.md`。

## 不读规则

- 不同时读取 `正式UI方案/` 和 `基础美术规则索引/` 的整套目录。
- 不读取与当前页面无关的 system-rework 页面记录。
- 不读取 archive，除非项目负责人明确要求回看历史。
