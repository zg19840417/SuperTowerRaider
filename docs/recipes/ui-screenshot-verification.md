# UI 截图验收

## 最小读取

- `docs/AI_TASK_GATE.md`
- `docs/task-packs/verification.md`
- 当前 UI task pack 或 recipe

## 条件读取

- 竖屏截图基线：`docs/recipes/ui-screenshot-verification/baseline.md`
- 页面参考记录：当前页面对应 `docs/策划/system-rework/*.md`

## 验收点

- 页面根节点是否铺满目标容器。
- 固定区域是否稳定。
- 按钮大小、位置、热区是否符合页面参考。
- 文本是否溢出或重叠。
- 连续两轮无变化时，改查运行态层级和父容器。

## 记录位置

- 验收发现统一写入 `docs/维护/验证发现记录.md`。
