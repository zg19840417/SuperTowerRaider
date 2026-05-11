# Unity 入口与测试

## Unity 入口

- `GameDataBootstrap` 加载数据并创建运行时。
- `GameUiRoot` 构建主界面。
- 主导航按正式 UI 入口组织：角色、队伍、副本、探险、任务、背包、招募。
- 探险模块承载主线爬塔、当前小关进度、首领状态、挂机收益和自动推进状态。
- 玩家进入游戏后，爬塔自动从当前层第 1 小关推进；应用失焦和暂停恢复不停止、不按失败结算、不重置层内进度。
- 爬塔不消耗体力，每场战斗胜利后掉落立即入账；退出游戏或离线不会触发临时掉落清算。
- 自动爬塔不会因战斗阶段、掉落结算、首领切换或层切换关闭/覆盖玩家当前界面；玩家不在探险界面时，只做数据结算和顶部状态刷新。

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
