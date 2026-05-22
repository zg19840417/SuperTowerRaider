# Unity 入口与测试

## Unity 入口

- `GameDataBootstrap` 加载数据并创建运行时。
- `GameUiRoot` 构建主界面。
- 主导航按正式 UI 入口组织：角色、队伍、事件、任务、背包、招募。
- 游戏默认进入主线塔战斗演示界面；底部“事件”入口承载随机事件和驻扎队伍，旧副本、旧属性塔、过去时空和未来时空不再作为当前入口。
- 主线塔从默认主界面发起，每次从当前层第 1 小关挑战本层，应用失焦和暂停恢复不按失败结算、不重置层内进度。
- 爬塔不消耗体力，每场战斗胜利后掉落立即入账；退出游戏或离线不会触发临时掉落清算。
- 主线塔挑战不会因战斗阶段、掉落结算、首领切换或层切换关闭/覆盖玩家当前界面；本层挑战结束后停留在主线塔战斗演示界面。

## 测试入口

- `GameRuntimeSmokeTest`：快速验证数据加载和主流程。
- `GameRuntimeRegressionSuite`：覆盖关键运行时规则。
- 测试应只验证当前爬塔战斗主线。

## 常用验证

```text
python tools\build_game_data_mvp.py
python tools\export_game_data_mvp.py --unity-output Assets\Resources\GameData\MVP
python tools\export_game_data_mvp.py --validate-only
```
