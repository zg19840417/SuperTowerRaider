## 关键配置 1

- `MaxTeamSize = 5`。

- `MaxSkillSlot = 3`。

- `MaxInscriptionBookBag = 300`，表示成品装备实例背包上限；配置名保留内部历史命名。

- `StageProgressRequired = 4` 表示每层最多 4 个连续小关；实际小关数写在 `TowerStage.ProgressRequired`，第 1-4 层为 2，第 5-9 层为 3，第 10 层起为 4。

- `TowerMaxStage = 200`，表示起始之塔最大层数；元素塔和考验塔以 `AutoTowerDefinition.MaxStage` 为准。

- `FoodMax = 120` 表示食物上限。
