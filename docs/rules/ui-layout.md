# UI 布局规则

- UI 任务先读 `docs/界面设计/UI_TASK_STARTER.md` 和对应页面记录。
- 未说明页面类型、容器层级、布局方式前不改 UI。
- 自由锚点父容器下，子节点必须 `Stretch()` 或显式 anchors / offsets。
- 父对象有 LayoutGroup 时，子节点才用 `LayoutElement` / `SetLayout` 表达尺寸。
- 连续两轮截图无明显变化时，先查父容器和运行态层级，不继续猜修。

