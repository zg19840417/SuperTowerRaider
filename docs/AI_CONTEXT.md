# AI 当前上下文

本项目是自动战斗爬塔游戏，英文名为 `Super Tower Raider`。本文件只保留快速接手入口；实际内容按模块拆到 `docs/context/`，收到需求后必须先按 `docs/AI_DOC_ROUTER.md` 路由读取最小必要模块。

## 快速口径

- 游戏是竖屏像素风自动战斗爬塔手游。
- 队伍最大 5 人，角色固定 3 个常规技能，不使用队长技能。
- 常规角色职业为 `Defense`、`Attack`、`Support`；精英 / 首领等敌方特殊单位可使用 `AllRound`。
- 数据主链路是 Excel / 生成脚本到 JSON，玩家可见文本走 `LanguageText` ID。
- UI 修改必须先按文档路由读取界面设计模块，不得直接凭截图局部猜修。

## 模块索引

| 模块 | 读取场景 |
| --- | --- |
| [当前 AI 协作方法](./context/ai-collaboration.md) | 新线程、文档路由、协作流程 |
| [当前核心玩法](./context/core-gameplay.md) | 自动塔、主线战斗、奖励、引导总体口径 |
| [角色与属性](./context/characters-and-attributes.md) | 角色、职业、属性、品质、家族之力 |
| [事件](./context/events.md) | 事件列表、驻扎、事件战斗、探险等级 |
| [装备](./context/equipment.md) | 装备栏位、品质、穿戴、回收、产出 |
| [数据规则](./context/data-rules.md) | Excel、JSON、语言表、乱码处理 |
| [文档归档规则](./context/doc-archive-rules.md) | archive 使用和旧口径处理 |
| [Git 协作规则](./context/git-rules.md) | 本地提交、暂存边界、推送规则 |
| [常用代码入口](./context/code-entrypoints.md) | 数据、UI、战斗、塔入口 |
| [常用美术规范](./context/art-entrypoints.md) | 美术规范入口 |
| [世界地图章节化当前口径](./context/chapter-map-current.md) | 章节地图、村庄、野外、副本 |
| [当前界面设计与布局规则](./context/ui-layout-current.md) | UI Shell、contentRoot、布局硬规则 |

## 读取规则

- 不要把本文件当作全部产品细节来源；按上表进入具体模块。
- 如果一个需求需要超过 4 个长模块才能判断入口，先补 `docs/AI_DOC_ROUTER.md` 或继续拆分文档。