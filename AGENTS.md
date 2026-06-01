# AI 协作入口

本项目默认面向 AI 代理协作。新线程先读本文件；非闲聊任务再读 `docs/AI_TASK_GATE.md` 和 `docs/AI_DOC_ROUTER.md`，按路由只读取本次需要的最小文档集合。

## 文档路由

- 非闲聊任务开头说明本次文档路由：需求类型、必读文档、条件读取、本次不读及原因。
- 禁止为了保险读取整套领域文档；扩展读取必须说明缺什么证据、补哪份文档、读完决定什么。
- 若路由无法覆盖需求，先补 `docs/AI_DOC_ROUTER.md`、`docs/task-packs/`、领域 `README.md` 或拆分过长文档，再继续。

## 当前产品口径

- 原始爬塔战斗：打小怪、挑战首领、进入下一层。
- 队伍最大 5 人；角色固定 3 个常规技能；不使用队长技能。
- 常规职业为 `Defense`、`Attack`、`Support`；敌方特殊单位可用 `AllRound`。
- 属性包含生命、攻击、速度、暴击、精通、效果命中、效果抵抗。
- 除非明确要求，不连接 Unity、MCP 或模拟器自动化。

## 工作规则

- 默认中文，回答简洁。
- 项目硬规则见 `docs/AI_TASK_GATE.md` 和 `docs/rules/`。
- 仅当本次改动改变既有口径时更新文档；不做无关同步。
- 数据、文本、UI、美术、Git、架构等硬规则以 `docs/AI_TASK_GATE.md` 为准。

## Superpowers 触发

- 需求、玩法、UI、资产方案或参考图还原：先用 `brainstorming` 明确目标、约束和验收。
- 报错、异常、测试失败、显示不对：先用 `systematic-debugging` 定位根因。
- 高风险实现或修 bug：优先用 `test-driven-development`；无法写测试时说明替代验证。
- 多个独立任务：可用 `dispatching-parallel-agents` 或 `subagent-driven-development`，但不得并行改同一文件、数据链路或共享状态。
- 完成前：非简单代码、UI、数据、战斗、奖励、引导、存档、美术资源改动都用 `verification-before-completion` 做收尾验证。

## 项目证据链

- 原作复刻相关问题优先考虑本机 MuMu 模拟器中的《魔灵召唤》原作客户端作为一手验证链路；MuMu Player 12 路径：`D:\Program Files\Netease\MuMu Player 12`。
- 未经明确允许，不主动操控 Unity、MCP、模拟器或外部自动化；但不能只凭记忆或缓存表下结论。
- 长期维护入口见 `docs/AI_MAINTENANCE.md`；产品细节以路由后的领域文档为准。
