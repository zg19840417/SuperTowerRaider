# 项目架构健康状态

本文件记录当前项目的长期维护健康状态。它只写当前有效结论，用于后续重要开发节点后的健康度复查。

## 当前总体判断

项目核心架构仍可持续维护。运行时主链路清晰，业务服务层尚未失控；当前最大风险集中在 UI 总入口文件体量仍然过大。低风险拆分已开始，品质 / 元素 / 职业显示规则、通用文本格式化规则、图鉴面板、图鉴排序规则、招募主面板、招募翻卡展示、队伍编成界面、角色详情界面和历史战斗播放辅助逻辑已经迁移到独立 UI 辅助模块。

## 健康项

- 主数据流清晰：Excel / JSON -> `GameDataStore` -> `GameRuntimeFacade` -> Runtime Service -> UI。
- 业务服务层以 `InventoryService`、`TeamService`、`RecruitService`、`TowerProgressService`、`EventService` 等当前玩法服务为主，职责整体可读。
- 当前没有引入 ECS、DOTS、复杂事件总线、接口泛滥或过度抽象。
- Prefab 依赖较轻，主场景只保留核心入口。
- GitHub 基线已建立，Unity 缓存、临时目录、恢复目录已忽略，大型图片和 Excel 通过 Git LFS 管理。

## 警告项

- `Assets/Scripts/Runtime/UI/GameUiRoot.cs` 体量过大，是当前最高优先级技术债。
- `GameUiRoot.cs` 同时承担页面调度、界面生成、战斗演示、角色详情、图鉴、队伍、事件、招募、动画和部分文案拼装。
- `Assets/Scripts/Runtime/UI/GameUiDisplayRules.cs` 已承接品质、元素和职业显示规则，后续类似纯显示规则优先继续放入该类或同层小模块。
- `Assets/Scripts/Runtime/UI/GameUiTextRules.cs` 已承接罗马数字等级、富文本清理、百分比格式化、技能关键词上色和效果说明格式化等通用文本规则。
- `Assets/Scripts/Runtime/UI/GameUiCodexPanel.cs` 已承接图鉴主面板、筛选、品质分组、家族分组、图鉴奖励和未拥有遮罩，后续图鉴界面展示优先在该模块内收敛。
- `Assets/Scripts/Runtime/UI/GameUiCodexRules.cs` 已承接图鉴排序规则，后续图鉴列表纯排序 / 分组规则优先放入该模块。
- `Assets/Scripts/Runtime/UI/GameUiRecruitPanel.cs` 已承接招募主面板、心愿入口、招募说明、心愿选择和招募结果面板，后续招募入口展示优先在该模块内收敛。
- `Assets/Scripts/Runtime/UI/GameUiRecruitReveal.cs` 已承接招募翻卡展示逻辑，后续招募结果展示优先在该模块内收敛。
- `Assets/Scripts/Runtime/UI/GameUiTeamPanel.cs` 已承接队伍页、玩法队伍预设、阵型棋盘、待选角色和队伍拖拽投放逻辑，后续队伍编成展示优先在该模块内收敛。
- `Assets/Scripts/Runtime/UI/GameUiCharacterDetailPanel.cs` 已承接角色详情、基础信息、技能格、印记槽、印记铭刻弹窗和角色养成操作，后续角色详情展示优先在该模块内收敛。
- `Assets/Scripts/Runtime/UI/GameUiBattlePlaybackPanel.cs` 承接战斗播放 / 奖励格式化辅助逻辑；旧副本入口、准备面板和播放控制不再作为当前 UI 口径。
- `Assets/Scripts/Runtime/Battle/BattleSimulator.cs` 已经偏大，后续新增技能机制时必须控制局部复杂度。
- 运行时代码中仍存在直接显示文本，需要逐步收敛到 `LanguageText`。
- 当前完整主数据以 `docs/数据表/templates/GameData_MVP.xlsx` 和 Unity JSON 保持一致；但 `tools/build_game_data_mvp.py` 依赖的原作自动导入源文件不在仓库中，直接重跑生成脚本会丢失大量角色、技能和文本数据。

## 危险项

- 禁止继续把大型 UI 功能直接堆进 `GameUiRoot.cs`。
- 禁止重新引入第二份 `GameData_MVP.xlsx` 模板。
- 禁止直接修改 JSON 产物。
- 禁止在原作自动导入源恢复前直接用 `tools/build_game_data_mvp.py` 覆盖当前完整 Excel。
- 禁止为了未来玩法提前引入复杂框架或抽象层。

## 优先修复建议

1. 后续 UI 功能优先拆分独立小模块，让 `GameUiRoot.cs` 逐步退回总入口和调度角色。
2. 恢复或重新纳管原作自动导入源文件，使 `tools/build_game_data_mvp.py` 能稳定重建完整 Excel。
3. 新增技能机制优先在 `BattleSimulator.cs` 内部做局部化处理，避免跨多个系统散落特殊逻辑。
4. 新增显示文本优先进入 `LanguageText`，逐步减少运行时代码中的硬编码文本。
5. 每次提交前检查是否误改 JSON、重复 Excel、Unity 包版本或大资源。

## 后续健康度复查标准

每次重要开发后至少检查：

- 是否新增超过 500 行的大型单文件改动。
- 是否继续扩大 `GameUiRoot.cs` 职责。
- 是否绕过 `GameRuntimeFacade` 修改核心运行时状态。
- 是否直接手改 JSON。
- 是否新增硬编码显示文本。
- 是否混入 Unity 包版本、ProjectSettings 或 Packages 的非业务改动。
- 是否引入复杂框架、事件总线、过度接口或未来预留层。
- 是否影响竖屏移动端、像素风和中低端安卓性能。
