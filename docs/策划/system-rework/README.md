# 系统重构逆向拆解记录

本目录是新系统重构的当前有效记录入口，用来承接用户提供的参考截图、逆向拆解说明和本项目转译结论。

当前阶段只记录和拆解，不直接进入实现。等用户明确表示“内容输出完毕 / 可以开始重构”后，再基于这里的模块文档形成执行方案。

## 阅读顺序

1. [00-global-rules.md](00-global-rules.md)：记录方式、拆解原则和当前工作边界。
2. [reference-index.json](../../preview/system-rework/reference-index.json)：页面到参考图文件名的轻量索引。
3. [01-login.md](01-login.md)：登录界面、区服选择和进入游戏流程。
4. [02-camp-main.md](02-camp-main.md)：营地主界面、强制新手引导、入口体系。
5. [03-servants.md](03-servants.md)：仆从列表、图鉴、通用双维筛选、碎片口径。
6. [04-formation.md](04-formation.md)：独立布阵界面和头像选择框资源规格。
7. [05-servant-detail.md](05-servant-detail.md)：仆从详情、装备槽、升级、升星、技能弹窗。
8. [06-bag.md](06-bag.md)：背包网格、道具 / 装备 / 碎片页签。
9. [07-exploration.md](07-exploration.md)：探险 / 征战主线地图、放置收益、单线挑战进度。
10. [08-battle.md](08-battle.md)：全屏战斗界面布局。
11. [09-tasks.md](09-tasks.md)：日常 / 周常任务、活跃度宝箱。
12. [10-recruit.md](10-recruit.md)：普通招募 / 特殊招募。
13. [11-trial-tower.md](11-trial-tower.md)：试炼之塔主界面。
14. [pending-questions.md](pending-questions.md)：跨模块待确认问题。

## 当前确认的总体方向

- 这是对参考游戏的逆向拆解，不是直接照搬题材；最终要结合本项目核心战斗和仆从体系生成一款新的游戏。
- 界面和游戏内容必须拆开记录：参考游戏有什么、本项目怎么转译、界面架构如何落地。
- 登录、营地、仆从、布阵、图鉴、详情等模块先按参考图建立骨架，未提供功能的入口先保留占位。
- 玩家称为“团长”，召唤师概念保留在底层关系中但不直接展示；玩家与队伍是主人和仆从关系。
- 新架构强调正常世界探险和营地体验，不再强调爬塔包装。

## 截图资源

截图文件统一存放在 `docs/preview/system-rework/references/`，文档中只引用这些本地资源。

## 维护规则

- 新截图先存入截图目录并改成语义化文件名，再登记到 [reference-index.json](../../preview/system-rework/reference-index.json)。
- 新口径优先追加到对应模块文档；跨模块规则写入 [00-global-rules.md](00-global-rules.md)。
- 待确认问题统一收敛到 [pending-questions.md](pending-questions.md)，不要散落在长文档末尾。
