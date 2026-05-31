## 关键配置 6

- 世界地图章节化第一版按章节推进。`ChapterDefinition` 定义章节等级段；`ChapterMapNode` 只记录可点击节点，不承载自由行走或寻路。每章第一版配置 6 个 `ChapterWildNode`，分别偏向 6 个装备部位掉落；野外主要产出金币和绿 / 蓝装备，并沿用连续小关链条。`ChapterDungeon` 是新的章节副本表，不复活旧副本表；副本由 `ChapterDungeonEvent` 事件选择推进，首通后可扫荡，挑战和扫荡消耗食物。

- 旧副本、旧属性塔和过去时空相关表已经退出当前主数据口径；历史说明只保留在对应 archive 文档中。
