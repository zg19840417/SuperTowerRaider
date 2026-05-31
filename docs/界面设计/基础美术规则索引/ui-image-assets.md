## 正式 UI 图片资源

- 当前正式基础皮肤目录为 `Assets/Resources/UI/FormalPixel`，运行时皮肤加载优先级为 `FormalPixel` -> `PixelTown` -> `Pixel`。
- `FormalPixel` 只放通用 UI 皮肤，不放具体角色、怪物、地图或一次性界面截图。
- 当前已落地资源包括：`ui_panel_dark`、`ui_panel_modal`、`ui_button_primary`、`ui_button_secondary`、`ui_button_disabled`、`ui_button_danger`、`ui_tab_active`、`ui_tab_inactive`、`ui_slot_item`、`ui_slot_skill`、`ui_slot_inscription`、`ui_card_character_frame`、`ui_selection_bottom_light`、`ui_bar_progress_track`、`ui_bar_progress_fill`。
- 新增正式资源时，优先保持 9-slice 可拉伸、像素边缘清晰、深暖石底、铁边、青铜分割、暗红选中和暖金主行动；禁止回到木纹、羊皮纸、布料、玻璃拟态或大面积柔光。
- 页面代码不得直接引用 `FormalPixel` 资源路径；必须通过 `LoadUiSkinSprite` 或统一组件入口加载。
