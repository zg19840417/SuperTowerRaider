## 当前界面设计与布局规则

- 全局 UI Shell 固定为竖屏移动端结构：顶部 HUD、中央 `contentRoot`、底部导航三段。顶部 HUD 和底部导航固定高度；中央 `contentRoot` 承载当前一级页面，一级页面根节点必须铺满 `contentRoot`。
- `GameUiRoot.cs` 只负责历史 UI 总入口、Shell 调度、状态刷新和共享工具；新增或重做一级页面、二级面板、弹窗、列表、网格和复用控件时，默认拆到 `Assets/Scripts/Runtime/UI/GameUiXxxPanel.cs` 或 `GameUiXxxComponents.cs` partial 文件。
- 一级页面必须明确三层职责：Shell 负责全局 HUD / 内容区 / 导航；PageRoot 负责铺满中央内容区；PageContent 负责页面内部分区。不得让 PageContent 反向决定 PageRoot 尺寸，也不得依赖父布局“碰巧撑开”。
- Unity UI 布局只能选择一种主导方式：父对象有 `VerticalLayoutGroup` / `HorizontalLayoutGroup` / `GridLayoutGroup` 时，直接子节点用 `LayoutElement` / `SetLayout` 表达尺寸；父对象是自由锚点容器时，直接子节点必须用 `Stretch()` 或显式 anchors / offsets。禁止在自由锚点父容器下只调用 `SetLayout()` 期待子节点铺满。
- 只有滚动列表、网格内容区、正文内容区可以伸缩；顶部标题、资源栏、底部页签、主要操作按钮和固定状态栏必须有稳定高度或稳定锚点，不能被动态内容挤压变形。
- 游戏画面 UI 必须先保护画面和主操作路径。战斗、探索、地图、营地、主页和登录等界面先按 `docs/界面设计/正式UI方案/game-ui-frontend.md` 判定页面类型；中心和下中区域默认不放大面积常驻面板，每屏只允许一个最高权重主行动。
- 主界面不是临时营地卡片页，也不是散点式城内经营主页。当前有效主界面口径仍以自动挂机塔 / 世界地图示意 / 主线战斗演示为核心，采用上下两段式和底部 6 个主导航；如果引入章节地图或 `HomeSceneHub` 场景式新主界面，需要先同步本节口径、`main-screen.md` 和验收基线，再改 UI。
- 当前底部主导航固定为 6 个一级入口：角色、队伍、任务、事件、背包、招募。底部导航语义不得被页面内按钮或场景入口临时替换。
- 登录页是全屏独立界面，不使用游戏内一级页面 Shell。参考图复刻时，应先按参考图拆解侧边入口、年龄提示、服务器条、开始按钮、标题、底部声明的尺寸和位置；登录页可使用专用控件，但不得污染游戏内像素 UI 通用控件。
- 参考图还原不等于只调整颜色或字号。必须核对尺寸、位置、形状、层级、留白、点击热区、按钮状态、文字溢出和移动端安全区；不能只凭“看起来差不多”验收。
- UI 连续两轮截图无明显变化时，视为根因未定位。必须停止局部修补，改查运行时层级、父容器 RectTransform、LayoutGroup / ContentSizeFitter / AspectRatioFitter、Canvas Scaler、旧组件残留和热重载状态。
