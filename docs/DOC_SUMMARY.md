# 文档摘要索引

默认先读 `docs/AI_TASK_GATE.md`、`docs/AI_DOC_ROUTER.md`、`docs/DOC_INDEX.json` 和命中的 task pack。只有 task pack 指向正文时才打开正文。

## 入口层

- `docs/AI_TASK_GATE.md`：压缩硬门禁，防止漏掉数据、文本、UI、美术、Git、架构规则。
- `docs/AI_DOC_ROUTER.md`：一级分流，只选择 task pack。
- `docs/DOC_INDEX.json`：机器可读索引，记录 pack、关键词和常见直达文档。
- `docs/KEYWORD_ROUTE.json`：关键词到 pack / 直达文档的映射。

## 领域层

- `docs/task-packs/ui.md`：UI、布局、参考图、点击热区。
- `docs/task-packs/data.md`：Excel、语言表、导出、乱码。
- `docs/task-packs/code.md`：代码实现、架构边界、测试入口。
- `docs/task-packs/gameplay.md`：玩法、战斗、角色、装备、事件、章节地图。
- `docs/task-packs/art.md`：美术资源、立绘、背景。
- `docs/task-packs/verification.md`：完成前验证、截图、运行态。

## 实际内容模块

- 核心玩法：`docs/context/core-gameplay.md`，细节见 `docs/context/core-gameplay/`。
- 角色属性：`docs/context/characters-and-attributes.md`，细节见 `docs/context/characters-and-attributes/`。
- 技能复刻防错：`docs/策划/技能复刻与拆分防错指南.md`，细节见同名目录。
- 战斗技能策划：`docs/策划/战斗技能与首领.md`，细节见同名目录。
- 战斗技术方案：`docs/技术方案/战斗爬塔与敌人.md`，细节见同名目录。
- Excel 表结构：`docs/数据表/Excel表结构设计.md`，细节见同名目录。
- 章节地图方案：`docs/策划/当前章节地图与演绎区方案.md`，细节见同名目录。
- 怪物立绘提示词：`docs/美术资源/怪物立绘提示词.md`，按怪物 ID 拆到同名目录。
- 页面复刻记录：`docs/策划/system-rework/*.md`，长页面已拆到对应同名目录。
- 页面参考图：先查 `docs/preview/system-rework/reference-index.json`，只打开当前页面对应图片。
- 数据运行时：`docs/技术方案/数据与运行时.md`，细节见同名目录。
- 维护审计：`docs/维护/项目瘦身四维一致性审计.md`、`docs/维护/代码模块化与数据表结构审查.md`，细节见同名目录；架构健康复查已并入后者。
- 缺失立绘参考：`docs/美术资源/缺失战斗立绘参考清单.md`，细节见同名目录。

## 常见直达

- 背包 UI：`docs/task-packs/ui.md` + `docs/策划/system-rework/06-bag.md`
- 登录 UI：`docs/task-packs/ui.md` + `docs/策划/system-rework/01-login.md`
- 文本 / 语言表：`docs/task-packs/data.md`
- UI 截图验收：当前 pack + `docs/task-packs/verification.md`
- 页面参考图：`docs/preview/system-rework/reference-index.json`
