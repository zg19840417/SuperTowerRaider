## 页面级正式图片资源

- 页面级背景、地图、战斗场景、招募舞台等不属于 `FormalPixel`，必须放在对应业务目录，并由对应页面模块集中加载。
- 正式页面图不得包含玩家可见文字、按钮文字、数值或交互状态；这些内容仍由运行时 UI 文本和组件渲染。
- 生成页面级正式图时，必须保留 HUD、底部导航、标签、节点和按钮的可读空间，不能让图片高频细节压住文字。
- 世界地图章节化后，地图资源按三层管理：世界地图只表现章节地块，章节地图表现本章落脚点 / 6 个家族区域 / 塔副本入口，区域内景表现玩家点击地块后的局部场景；塔不能再作为世界地图主视觉。
- 世界地图和章节地图的正式底图沿用当前下半区地图容器比例，尺寸为 `940x728`。生成时顶部和底部保留低细节暗区，避免与顶部 HUD、地图标题、任务追踪和底部导航冲突。
- 区域内景正式单张用于上半演绎区 / 地点背景，尺寸为 `1742x903`，与当前战斗背景比例一致；预览拼图只用于风格审查，不能直接拆成正式资源。
- 章节地图与区域内景必须体现剧情语义：第一章表层是边境村魔物异动，暗线是起始之塔循环实验失败、旧王都残碑、失效封印、被抹去的记录和契约精神被扭曲。

| 资源 | 用途 | 路径 | 调用入口 | 状态 |
| --- | --- | --- | --- | --- |
| `Art.WorldMap.AutoTowerFormal` | 自动塔章节世界地图底图 | `Assets/Resources/UI/WorldMap/auto_tower_world_map_formal.png` | `GameUiWorldMapPanel.LoadAutoTowerWorldMapSprite` | 当前正式 |
| `Art.WorldMap.ChapterOverviewStory` | 章节化世界地图正式底图，12 章地块与旧王都实验暗线 | `Assets/Resources/UI/WorldMap/chapter_world_map_story.png` | `GameUiWorldMapPanel.LoadChapterWorldOverviewMapSprite` | 当前正式，`940x728` |
| `Art.ChapterMap.Forest01Story` | 第一章边境森林章节地图正式底图，村庄 / 6 家族区域 / 塔副本入口 | `Assets/Resources/UI/WorldMap/chapter_forest_01_map_story.png` | `GameUiWorldMapPanel.LoadChapterMapSprite` | 当前正式，`940x728` |
| `Art.ChapterInterior.Forest01PreviewSheet` | 第一章区域内景风格预览拼图 | `docs/界面设计/previews/chapter-map-art/chapter1_interiors_sheet_1742x1806.png` | 不直接接入运行时；正式资源需逐张生成 `1742x903` | 风格预览 |
| `Art.Recruit.StageHallFormal` | 招募页召唤舞台底图 | `Assets/Resources/UI/Recruit/recruit_stage_hall_formal.png` | `GameUiRecruitPanel.LoadRecruitStageBackgroundSprite` | 当前正式 |
| `Art.Login.Background` | 登录 / Loading 背景 | `Assets/Resources/UI/Login/login_background.png` | `GameUiLoginPanel.LoadLoginBackgroundSprite` | 可用，后续仅需暖化优化 |
| `Art.Battle.ForestBackground` | 主线战斗背景 | `Assets/Resources/UI/BattleBackgrounds/battle_bg_forest.png` | `GameUiBattleStagePanel.GetPlaneBattleBackgroundSprite` | 可用，后续按塔主题扩展 |
