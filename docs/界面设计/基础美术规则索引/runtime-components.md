## 运行时组件入口

新增或优化 UI 时，优先调用以下运行时组件入口；只有现有入口无法表达语义时，才新增组件规则并补回本文档。

| 规范组件 | 运行时入口 | 当前用途 |
| --- | --- | --- |
| `Panel.Page` / `Panel.Card` | `CreateUiSurfacePanel` | 深色像素面板、卡片底板、弹窗内容块 |
| `Panel.Modal` | `CreateUiModalPanel` | 角色详情、招募说明、图鉴筛选、事件预览、章节任务、装备 / 铭文弹窗主体 |
| `Decor.DividerBronze` | `CreateUiDivider` | 分区线、标题线、模块分隔 |
| `Text.SectionTitle` | `CreateUiSectionTitle` | 页面内分区标题 |
| `Button.Primary` / `Button.Secondary` / `Button.Selected` / `Button.Danger` | `CreateUiTextButton` | 常规文本按钮、选中页签、危险操作按钮 |
| `Tab.GroupMain` | `CreateUiTabButton` | 背包等一级页内主分组页签，选中态统一使用铁锈红 |
| `Button.ResourceAction` | `CreateUiResourceActionButton` | 单抽、十连、刷新、养成资源消耗按钮 |
| `Grid.ItemSlot` / `Grid.EquipmentSlot` / `Grid.SkillSlot` | `CreateUiStorageSlot` | 道具格、装备格、技能格、奖励格的收纳盒底板 |
| `List.TwoLineItem` / `Panel.Card` | `CreateUiListItem` | 事件列表项、事件队伍选择项、图鉴家族行、弹窗内信息行 |
| `Badge.Info` | `CreateUiInfoBadge` | 事件信息徽章、图鉴家族名牌、短状态徽章 |
| `Progress.Track` | `CreateUiProgressTrack` | 心愿进度、家族之力进度、驻扎存储等面板内进度条轨道 |
