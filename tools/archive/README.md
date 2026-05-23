本目录归档旧工具脚本。

归档内容不作为当前规范或实现参考；只有项目负责人明确要求回看历史时才读取。

## 已归档脚本

| 脚本 | 归档原因 |
| --- | --- |
| `build_game_data_mvp.mjs` | 历史 Node 转调入口；当前数据主链路直接使用 `python tools/build_game_data_mvp.py`。 |
| `simulate_tower_1_10.py` | 早期塔数值沙盘，内含旧技能等级和战后恢复假设；不作为当前塔规则审计入口。 |
| `sandbox_defense_return.py` | 防御属性回归沙盘；当前战斗已经不再使用防御属性和防御减伤公式。 |
| `audit_pvp_balance_offline.py` | 离线 PVP 强度探索沙盘；当前产品没有 PVP 玩法入口，且脚本内含独立的实验评分模型，不作为当前数值审计入口。 |
| `audit_character_balance.py` | 旧角色评分审计脚本；内含角色等级自动提升技能等级、随等级解锁装备 / 印记槽位和旧职业属性加成等过期假设，不作为当前角色强度审计入口。 |
