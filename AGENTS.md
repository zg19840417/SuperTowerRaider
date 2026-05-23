# AI 协作入口

本项目默认面向 AI 代理协作。新线程先读本文件，再读 `docs/AI_CONTEXT.md`。

## 动手前硬门禁

凡是会新增、替换或修改项目代码、数据、配置、文档、美术资源、生成脚本或运行时资源的任务，必须先完成以下步骤，未完成不得动手：

1. 读取 `AGENTS.md`、`docs/AI_CONTEXT.md` 和本次任务所属领域的规范文档。
2. 说明需求理解、影响范围、将修改的系统 / 文件类型、潜在风险和低复杂度方案。
3. 确认现有脚本、工具或工作流是否符合当前项目规则；仓库里存在的脚本不自动等于认可流程。
4. 对美术资源，必须先建立原作参考和项目画风对照，再生成或替换资源。
5. 对数据，必须从 Excel / 生成脚本链路修改，不直接改 JSON。
6. 对玩家可见文本，必须使用语言表 ID，不硬编码。

## 当前产品口径

- 游戏是原始爬塔战斗：打小怪、挑战首领、进入下一层。
- 队伍最大 5 人。
- 角色固定 3 个常规技能；不使用队长技能。
- 职业只有 `Defense`、`Attack`、`Support`。
- 角色属性包含生命、攻击、速度、暴击、爆伤、效果命中、效果抵抗。
- 数据必须从 Excel 生成 JSON，不直接改 JSON。
- 文本必须通过语言表 ID 引用。
- 除非明确要求，不连接 Unity 调试。

## 工作规则

- 默认中文，回答简洁。
- 遵守全局自定义指令中的技能路由规则；本项目额外使用下方项目专用技能触发。
- 每次先做技能路由判断；除极简单问答或无匹配外，默认使用至少一个最匹配技能。
- 回复开头必须说明“本次使用技能：xxx”；未使用则说明“本次未使用技能：原因”。
- 技能由 AI 按需求自动选择，不需要项目负责人点名；多技能匹配时选最小充分组合，不为刷次数滥用。
- 项目规则高于技能流程；技能只服务当前需求，不得扩大范围。若通用技能与本文件或 `docs/AI_CONTEXT.md` 冲突，以项目规则为准。
- 先读 `AGENTS.md` 和 `docs/AI_CONTEXT.md`，再按需读相关规范。
- 游戏数据必须走 Excel / 生成脚本转 JSON，不能直接改 JSON。
- 语言文本必须走 `LanguageText` ID，不能直接写死文本。
- 新手引导、教程旁白、弹窗、按钮、提示和日志等玩家可见文本必须先在 `LanguageText` 建 ID，再由运行时代码引用；禁止在 `GameUiRoot.cs` 等运行时代码中新增长中文硬编码。
- 仅当本次改动改变既有口径时更新文档；不做无关同步。
- 过期方案、历史参考、旧预览和已废弃实验文件必须移动到所属领域的 `archive/` 子目录，并在归档目录中写明“归档内容不作为当前规范或实现参考”；当前实现和后续 AI 接手默认不读取 `archive/` 内容，除非项目负责人明确要求回看历史。
- 完成一个边界清晰、可追溯的工作单元后，AI 默认应进行一次本地 Git 提交，方便后续追溯历史；提交前必须检查工作区，只暂存和提交本次任务相关文件。
- AI 不自动推送到远端，只有项目负责人明确要求推送时才执行。
- 若工作区存在来源不明、混杂或不属于本次任务的改动，AI 不得擅自回退、覆盖或一并提交；应优先只提交本次任务相关文件，无法清晰区分时先询问项目负责人。
- 完成后说明改了哪些实现和验证情况。
- 当准备加入兼容、兜底或同时支持新旧口径的逻辑时，必须先说明为什么需要兜底，并提供“不兜底方案”和“兜底方案”让项目负责人选择；未确认前不直接实现兜底。
- 每次重要开发前必须先说明需求理解、影响范围、会修改的系统、潜在风险和低复杂度方案。
- 项目优先级为：可维护性 > 一致性 > 可读性 > 稳定性 > 开发效率 > 高级架构。
- 禁止主动引入 ECS、DOTS、复杂事件总线、过度抽象、接口泛滥、泛型套娃、不必要设计模式和未经确认的大规模重构。
- UI 新增或修改优先复用既有像素风规则，保持竖屏移动端、单手操作和信息密度适中；不得引入现代高清柔光风格污染像素 UI。
- 移动端以安卓中低端设备优先，开发时持续控制 GC、Update 滥用、Instantiate 频率、DrawCall、过重 Shader、无意义粒子和长时间 CPU 占用。
- `GameUiRoot.cs` 只作为历史 UI 总入口和调度入口维护；新增一级 / 二级界面、较大弹窗、列表 / 网格、可复用控件时，默认新建 `GameUiXxxPanel.cs` / `GameUiXxxComponents.cs` 这类独立 partial 小模块，`GameUiRoot.cs` 只保留入口调度、状态刷新和少量共享工具方法。
- 修改 UI 代码后，提交前默认运行 `python tools/check_game_ui_root_growth.py`；若确实必须扩大 `GameUiRoot.cs`，需要先在回复中说明原因、影响和后续拆分计划。
- 重要开发节点后必须做一次项目健康度复查，检查复杂度、职责污染、耦合、UI 膨胀、命名漂移和 AI 可接手性。

## 通用技能触发

- 报错、异常、失败、卡顿、排查：`diagnose`、`debug-pro`、`systematic-debugging`、`debug-investigator`。必须先定位根因，再提出或实施修复。
- 改代码、修复、实现：`tdd` 或 `code`。涉及玩家可见行为时同步考虑对应领域专用技能。
- 结构性问题、架构、模块边界、技术债：`architecture-designer`、`architecture-reviewer`、`improve-codebase-architecture`。
- 大改动、跨系统、计划、拆任务：`writing-plans`、`plan-review`、`task-decomposer`、`grill-with-docs`。
- 按已有方案落地：`executing-plans`。若已有实现计划且任务可在当前会话内拆成多个相对独立小任务，使用 `subagent-driven-development`；每个子任务必须独立上下文、独立验收，并经过需求符合性与代码质量两轮检查后再合入。
- 多个独立问题并行排查：`dispatching-parallel-agents`。仅当问题之间没有共享文件/共享状态/顺序依赖时使用；Unity 场景、数据生成、同一 C# 文件或同一 Excel 链路不得并行改。
- 完成前验收：`verification-before-completion`、`territory-verification`、`qa-systematic`、`surrogate-verifier`。没有新鲜验证输出，不得宣称完成、修好、通过或可提交；无法运行 Unity/MCP/截图验收时必须明确说明。
- 审查、质量检查：`review`、`pr-review`、`repo-sentinel`。大功能完成后优先做需求符合性审查，再做代码质量审查。
- UI、布局、视觉、动效、溢出：`ui-ux-pro-max`、`frontend-design`、`design-an-interface`、`prototype`，并优先叠加项目专用 `territory-ui-qa` / `territory-ui-design-system`。
- 查历史对话、统计调用：`session-logs`。
- Git 分支、提交、变更整理：`git-essentials`、`using-git-worktrees`、`finishing-a-development-branch`。
- 请求/处理代码审查：`requesting-code-review`、`receiving-code-review`。
- 长线程、换线程、交接：`handoff`。
- 创建/修改技能：`write-a-skill`、`skill-creator`、`writing-skills`。若要沉淀长期技能，优先用 `writing-skills` 的压力场景验证法：先定义会诱发错误的真实任务，再验证技能是否能阻止错误；项目专属约束优先写入 `AGENTS.md` 或项目专用技能，不写成泛化过度的全局技能。
- 安全、登录、支付、外部输入、凭据：`security-auditor`、`clawdefender`、`1password`。
- 视频、录屏、截帧分析：`video-frames`、`ffmpeg-video-editor`。

## 执行要求

- 先读项目入口规则和相关上下文，再动手。
- 涉及写文档、改配置、安装 hooks、创建 issue、外部账号、凭据、联网发布、删除、批量重构或安装/启用 Codex 插件时，先说明影响并等待确认。
- 当有新的结论口径时，需要在新增、修改、删除数据表、美术资源和代码前，先更新对应规则文档，包含新增没有的口径、优化已有口径、删除已经废除的口径。
- 使用 `subagent-driven-development` 或 `dispatching-parallel-agents` 时，必须明确子任务边界、可改文件、禁止事项和合入验收；不得让多个代理同时修改同一文件或同一数据链路。
- 使用 `verification-before-completion` 时，必须先识别能证明结论的命令或运行态证据，再执行验证；验证失败或无法验证时，只能报告真实状态，不能用“应该”“看起来”替代证据。
- 完成后简洁说明改了什么、验证了什么、剩余风险。

## 项目专用技能触发

- Unity 运行态调试：明确允许连接 Unity / MCP 时使用 `unity-mcp-debugging`，并优先用运行态证据验证 UI、战斗、新手引导、掉落和存档状态。
- 原作客户端验证：当审查《魔灵召唤》原作技能、最高觉醒形态、技能文本、图鉴链条或复刻正确性时，必须优先考虑本机 MuMu 模拟器中的原作客户端作为一手验证链路；MuMu Player 12 安装路径为 `D:\Program Files\Netease\MuMu Player 12`。除非用户明确要求或已允许使用相关自动化 / 运行态工具，不主动操控模拟器；但不能忽略这条链路，只用缓存表或记忆下结论。
- UI 设计系统：新增或修改按钮、面板、气泡、指针、导航、通用控件时使用 `territory-ui-design-system`，先判断是否需要复用或抽成控件。
- UI 验收：处理布局、重叠、文字溢出、点击热区、动效反馈、新手引导表现时使用 `territory-ui-qa`。
- 参考图还原：用户提供截图/参考图并要求像、还原、1:1、或指出丑/变形时使用 `territory-reference-match`，先分析形状、比例、导入、缩放、材质、遮罩和后处理，再决定是否重画。
- 数值平衡：处理主塔、怪物强度、金币/钻石、印记掉落、通关时间、策略队/纯色队时使用 `territory-balance-review`。
- 需求同步：多轮改口径、旧新规则可能冲突、或大改动前使用 `territory-requirement-sync`，只保留当前有效口径。
- 完成前验收：非简单代码、UI、数据、战斗、奖励、引导、存档改动完成前使用 `territory-verification` 做收尾检查。

## 长期协作规范

- 详细规则见 `docs/AI_MAINTENANCE.md`。

## Agent skills

### Issue tracker

Issues and PRDs for this repo live in GitHub Issues. See `docs/agents/issue-tracker.md`.

### Triage labels

Use the default mattpocock/skills triage label vocabulary. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context repo using `AGENTS.md` and `docs/AI_CONTEXT.md` as the required project context. See `docs/agents/domain.md`.
