## 关键配置 4

- `CharacterModel.ReleaseOrderId`：原作家族开放顺序 ID，数值越小越早；无法可靠区分同批先后的家族使用同一个 ID。

- `CharacterModel.IsCollabFamily`：是否为联动限定家族；联动结束后常驻的原作替身家族不标记为联动。

- `CharacterModel.Enabled`：角色模型是否存在；`false` 时导出 JSON 不包含该角色模型，运行时也会过滤，其他表不得引用。

- `CharacterModel.PlayerObtainable`：玩家是否可获取；`true` 时可进入初始角色、首领固定奖励、抽卡、心愿单和角色图鉴。当前首版玩家可获得 59 个家族，按水 / 火 / 风主力品质计算为 R 12、SR 24、SSR 18、UR 5。

- `CharacterModel.EnemyPoolEligible`：是否可进入敌方角色池；怪物池和敌方角色池按该字段筛选，不受 `PlayerObtainable` 缩减影响。

- `CharacterModel.RecommendedInscriptionStats`：角色推荐装备属性，逗号分隔；第 1 个必须是生命 / 攻击 / 速度 3 选 1，后 2 个必须是暴击 / 精通 / 命中 / 抵抗 4 选 2。字段名暂时保留历史命名，生成时结合职业、定位、技能类型、技能效果和技能机制推导，角色详情装备待选列表按命中数量排序并显示推荐角标。
