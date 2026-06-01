# 正式 UI 方案

本文件是 UI 页面方案与布局落地入口。UI 规则上层入口是 `docs/界面设计/UI_RULES.md`；实际规则已拆到 `docs/界面设计/正式UI方案/`，收到 UI 需求后必须先按 `docs/AI_DOC_ROUTER.md` 选择最小必要模块。

## 快速硬规则

- UI 口径是暗色清晰、像素硬边、边境冒险、组件固定。
- 游戏 UI 先保护画面和主操作路径；战斗、探索、地图、营地、主页必须先判定 `LoginStandalone`、`PlayableSceneHUD`、`HomeSceneHub`、`SystemPage` 或 `ModalOverlay`。
- 每屏只允许一个最高权重主行动；中心和下中区域默认不放大面积常驻面板。
- UI 任务必须先判断页面类型、容器层级、布局方式和可复用控件。
- 自由锚点父容器下不得只用 `SetLayout()` 期待子节点铺满。
- 参考图还原必须核对尺寸、位置、形状、层级、留白、点击热区和按钮状态。
- 连续两轮截图无明显变化时，停止局部修补，先查父容器、RectTransform、LayoutGroup、ContentSizeFitter、Canvas Scaler 和旧组件残留。

## 模块索引

| 模块 | 读取场景 |
| --- | --- |
| [游戏 UI 前端硬规则](./正式UI方案/game-ui-frontend.md) | 战斗、探索、地图、营地、主页、登录等游戏画面 UI |
| [主导航](./正式UI方案/main-navigation.md) | 底部导航、主入口命名 |
| [主界面](./正式UI方案/main-screen.md) | 主界面结构、主线战斗演示、世界地图入口 |
| [UI 设计总原则](./正式UI方案/design-principles.md) | 任何 UI 修改前的风格边界 |
| [UI 组件化规范](./正式UI方案/componentization.md) | 按钮、面板、弹窗、列表、复用组件 |
| [Unity UI 布局落地规范](./正式UI方案/unity-layout.md) | RectTransform、LayoutGroup、像素对齐 |
| [基础 UI 资源化规范](./正式UI方案/ui-assets.md) | 基础 UI Kit、资源拆分 |
| [UI 验收流程](./正式UI方案/acceptance-flow.md) | 截图、运行态、验收清单 |
| [通用文字规范](./正式UI方案/text-rules.md) | 像素文字、描边、语言表文本 |
| [一级与二级入口](./正式UI方案/entry-pages.md) | 一级页、二级面板、弹窗入口 |
| [主线战斗界面](./正式UI方案/main-battle-ui.md) | 战斗 HUD、统计、角色详情覆盖层 |
| [战斗立绘规格](./正式UI方案/battle-sprite-spec.md) | 战斗像素立绘尺寸和切分 |
| [队伍](./正式UI方案/team-ui.md) | 队伍页、布阵和相关入口 |

## 读取规则

- UI 通用改动先读 `../UI_TASK_STARTER.md` 和对应页面模块；只有开工包无法覆盖时，再读取本目录具体子模块。
- 页面复刻只读对应页面记录和必要 UI 通用模块，不读取整套 system-rework。
- 历史归档不作为当前规范，除非项目负责人明确要求回看。
