## 页面模板

| 模板 | 适用界面 | 结构 | 必用组件 |
| --- | --- | --- | --- |
| `Template.MainThreePart` | 主界面、背包、事件、任务、招募等一级入口 | 顶部 HUD / 中部内容 / 底部导航 | `Hud.TopResourceBar`、`Nav.BottomMain`、页面内容模板 |
| `Template.RosterDetailSplit` | 角色、图鉴详情、敌人详情 | 左侧基础信息 / 右侧技能装备 / 底部操作 | `Card.Character`、`Grid.EquipmentSlot`、`Grid.SkillSlot`、`Button.CostAction` |
| `Template.FormationStage` | 队伍、战斗演示复用区 | 上半区站位舞台 / 下半区待选列表 | `Stage.BattleFormation`、`Card.CharacterRoster`、`Indicator.PositionShadow` |
| `Template.InventoryGrid` | 背包、奖励列表、材料列表 | 标题摘要 / 可滚动网格 / 固定页签 | `Grid.ItemSlot`、`Tab.GroupMain`、`State.Empty` |
| `Template.RecruitPool` | 招募 | 卡池横幅 / 心愿进度 / 抽取按钮 / 结果区 | `Panel.RecruitStage`、`Slot.WishContract`、`Button.ResourceAction`、`Grid.RewardCard` |
| `Template.Modal` | 常规弹窗、说明、详情 | 遮罩 / 标题 / 内容 / 操作区 | `Panel.Modal`、`Button.Secondary`、`Button.Primary` |
| `Template.ConfirmDanger` | 删除、覆盖、不可逆确认 | 危险标题 / 短正文 / 取消与确认 | `Panel.ModalDanger`、`Button.Secondary`、`Button.Danger` |
| `Template.ListTwoLine` | 事件列表、任务列表、日志列表 | 图标 / 标题徽章行 / 简介行 | `List.TwoLineItem`、`Badge.Info`、`Text.Body` |
