## 数据字段使用规则

### 普通效果

- 普通 Buff / Debuff 写入 `EffectIds`。
- 明确概率可写入效果 token，如 `effect_stun_1@50`。
- 等级概率变化写入 `effect_chance_level_<effectId>=1:25,2:50`。
- 等级解锁写入 `effect_unlock_<effectId>=N`。
- 条件生效写入 `effect_condition_<effectId>=ConditionName`。
- `effect_cleanse_1` 例外：清除减益是确定性即时行为，不允许写 token 概率或等级概率成长。

### 专属机制

- 专属机制写入 `Mechanics`，参数写入 `MechanicParams`。
- 常见参数示例：
  - `self_max_hp=0.05625`
  - `self_max_hp_unlock_level=3`
  - `self_max_hp_level1=0.05625`
  - `self_max_hp_level4=0.08`
  - `ally_heal_level1=0.08`
  - `ally_heal_level4=0.14`
  - `lifesteal_level1=0.15`
  - `lifesteal_level3=0.30`
  - `debuff_bonus=0.15`
  - `target_stun_bonus=0.50`
  - `control_immune_bonus=0.50`
- UI 展示专属机制数值时只能读取这些显式参数，不能自行使用默认值补写。
