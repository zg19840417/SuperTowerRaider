## 页面到组件映射

| 页面 | 模板 | 按钮 | 文字 | 面板 / 格子 | 修饰 |
| --- | --- | --- | --- | --- | --- |
| 主界面 | `Template.MainThreePart` | `Button.IconCompact`、`Button.Primary` | `Text.Caption`、`Text.SectionTitle` | `Hud.TopResourceBar`、`Stage.BattleFormation` | `Decor.DividerBronze` |
| 角色 | `Template.RosterDetailSplit` | `Button.CostAction`、`Button.Secondary` | `Text.PageTitle`、`Text.Body`、`Text.NumberResource` | `Card.Character`、`Grid.SkillSlot`、`Grid.EquipmentSlot` | `Decor.SelectedLightBar`、`Decor.CornerBadge` |
| 队伍 | `Template.FormationStage` | `Button.Secondary`、`Button.Selected` | `Text.SectionTitle`、`Text.Caption` | `Stage.BattleFormation`、`Card.CharacterRoster` | `Indicator.PositionShadow`、`Decor.SelectedLightBar` |
| 事件 | `Template.ListTwoLine` | `Button.Primary`、`Button.Secondary` | `Text.SectionTitle`、`Text.Body`、`Text.Caption` | `List.TwoLineItem`、`Panel.Modal` | `Badge.Info`、`Decor.DividerBronze` |
| 任务 | `Template.MainThreePart` | `Button.Secondary` | `Text.PageTitle`、`Text.Muted` | `Panel.Page`、`State.Empty` | `Decor.EmptyStateIcon` |
| 背包 | `Template.InventoryGrid` | `Tab.GroupMain`、`Button.Secondary` | `Text.SectionTitle`、`Text.Caption`、`Text.NumberResource` | `Grid.ItemSlot`、`Panel.Card` | `Decor.SelectedLightBar`、`Decor.EmptyStateIcon` |
| 招募 | `Template.RecruitPool` | `Button.ResourceAction`、`Button.IconCompact`、`Button.Primary` | `Text.PageTitle`、`Text.SectionTitle`、`Text.NumberResource` | `Panel.RecruitStage`、`Slot.WishContract`、`Grid.RewardCard` | `Decor.SummonLight`、`Decor.DividerBronze` |
| 图鉴 | `Template.InventoryGrid`、`Template.RosterDetailSplit` | `Tab.FilterSmall`、`Button.Secondary` | `Text.PageTitle`、`Text.Caption` | `Card.CharacterRoster`、`Panel.Modal` | `Decor.CornerBadge`、`Decor.SelectedLightBar` |
| 弹窗详情 | `Template.Modal` | `Button.Primary`、`Button.Secondary`、`Button.Danger` | `Text.PageTitle`、`Text.Body`、`Text.Warning` | `Panel.Modal`、`Panel.ModalDanger` | `Decor.DividerBronze` |
