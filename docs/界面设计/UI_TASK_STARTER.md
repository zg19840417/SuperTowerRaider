---
applies_to: ui
must_read_when: ui_layout_or_reference_task
read_sections: [开工前必须判断, UI 硬规则, 基础控件规则]
skip_when: non_ui_task
expands: [docs/界面设计/UI_RULES.md]
---

# UI 任务开工包

本文件是普通 UI 修改的最小必读入口。只有当本文件无法回答问题时，才按“扩展读取”进入更细模块。

## 适用范围

- 调整一级页面、二级面板、弹窗、列表、网格、按钮、页签、点击热区。
- 对照参考图修改某个页面。
- 排查 UI 变小、错位、重叠、文字溢出、点击无效。

## 开工前必须判断

1. 页面类型：先判定游戏 UI 类型 `LoginStandalone`、`PlayableSceneHUD`、`HomeSceneHub`、`SystemPage`、`ModalOverlay`；再判定具体页面是登录页、主界面 Shell、一级导航页、二级面板、弹窗、列表 / 网格、战斗覆盖层、参考图复刻页。
2. 容器层级：Shell、PageRoot、PageContent、局部滚动区或局部固定区。
3. 布局方式：LayoutGroup 主导，还是自由锚点主导。
4. 控件来源：复用现有组件、扩展现有组件，还是新增专用组件。
5. 游戏画面保护：该页面是否需要保护中心 / 下中区域，常驻 HUD 是否过密，主行动是否唯一。
6. 验收证据：参考图、Unity 截图、运行态层级、点击热区、文本溢出。

## UI 硬规则

- UI 口径是暗色清晰、像素硬边、边境冒险、组件固定。
- 战斗、探索、地图、营地、主页和登录等游戏画面 UI 必须先读 `docs/界面设计/正式UI方案/game-ui-frontend.md`；禁止把游戏画面做成普通后台页面或密集控制台。
- 每屏只允许一个最高权重主行动；长说明、日志、设置、任务详情和低频功能默认进入抽屉、弹窗、二级页或暂停层。
- `PlayableSceneHUD` 必须保护中心和下中区域，常驻 UI 默认不超过视口的 20%-25%；`SystemPage` 才允许高信息密度。
- 全局 Shell 是顶部 HUD、中央 `contentRoot`、底部导航三段；一级页面根节点必须铺满 `contentRoot`。
- PageRoot 负责铺满内容区，PageContent 负责页面内部分区；不得让 PageContent 反向决定 PageRoot 尺寸。
- 父对象使用 `VerticalLayoutGroup`、`HorizontalLayoutGroup` 或 `GridLayoutGroup` 时，直接子节点才使用 `LayoutElement` / `SetLayout` 表达尺寸。
- 父对象是自由锚点容器时，直接子节点必须使用 `Stretch()` 或显式 anchors / offsets。
- 禁止在自由锚点父容器下只调用 `SetLayout()` 期待子节点铺满。
- 只有滚动列表、网格内容区、正文内容区可以伸缩；标题、资源栏、底部页签、主要操作按钮和固定状态栏必须稳定。
- 参考图还原必须核对尺寸、位置、形状、层级、留白、点击热区、按钮状态、文字溢出和移动端安全区。
- 连续两轮截图无明显变化时，停止局部修补，先查运行时层级、父容器 RectTransform、LayoutGroup、ContentSizeFitter、AspectRatioFitter、Canvas Scaler、旧组件残留和热重载状态。

## 基础控件规则

- 页面模板先行：先判定页面属于登录、一级页、二级面板、弹窗、列表或网格，再选布局。
- 按钮先判定类型：主按钮、次按钮、图标按钮、页签按钮、关闭按钮、列表项点击热区。
- 文字先判定层级：标题、按钮字、标签、数值、正文、状态提示。
- 面板 / 格子先判定用途：容器面板、列表项、背包格、奖励格、详情弹窗。
- 同类控件优先复用现有 Token 和组件，不做孤立手调。

## 扩展读取

- 需要完整风格边界：读 `docs/界面设计/正式UI方案/design-principles.md`。
- 需要组件抽象规则：读 `docs/界面设计/正式UI方案/componentization.md`。
- 需要 RectTransform / LayoutGroup 细则：读 `docs/界面设计/正式UI方案/unity-layout.md`。
- 需要截图验收流程：读 `docs/界面设计/正式UI方案/acceptance-flow.md`。
- 需要页面模板细节：读 `docs/界面设计/基础美术规则索引/page-templates.md`。
- 需要按钮细节：读 `docs/界面设计/基础美术规则索引/buttons.md`。
- 需要格子 / 列表细节：读 `docs/界面设计/基础美术规则索引/panels-and-grids.md`。
- 需要组件映射：读 `docs/界面设计/基础美术规则索引/page-component-map.md`。

## 普通页面默认读取组合

- `AGENTS.md` 的最高优先级协作方法和硬门禁。
- 本文件。
- 当前页面对应的策划 / 参考图记录。

只有需求明确涉及数据、语言表、运行态验收或组件抽象时，再读对应扩展文档。
