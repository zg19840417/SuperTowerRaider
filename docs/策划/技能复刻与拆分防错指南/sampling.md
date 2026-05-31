## 推荐抽查方式

- 对专项角色逐个检查 3 个技能的全部有效等级展示。
- 对带 `effect_unlock_*` 的技能抽查 Lv.1，确认未来等级效果不出现。
- 对带 `effect_condition_*` 的技能抽查升级模块，确认新增效果不是只显示效果名。
- 对升级模块出现多个可持续效果名的技能，抽查底部效果说明是否覆盖这些效果名；即时行为只检查当前描述和升级项是否写清。
- 对带 `LifestealDamage`、`SelfMaxHpDamage`、`DebuffBonusDamage`、`TargetStunBonusDamage` 的技能抽查公式行和升级模块，确认只读表内参数、按当前等级显示且不重复。
- 对辅助 / 防御角色的治疗技能抽查当前等级公式和升级模块，确认治疗从低等级尽快拉满，后续等级没有继续慢拆治疗比例。
- 对带冷却的技能抽查最后一次升级，确认是冷却 -1，且没有和解锁、概率、机制数值、倍率成长同级出现。
- 对专项技能的手工倍率覆盖，抽查原作 `multiplier_formula`，确认没有无依据压平不同技能的相对倍率。
- 对所有已启用 R / SR / SSR 角色跑技能拆分审计，确认没有 `SKILL_NAME_CONTAINS_LATIN`、`SKILL_DESC_EMPTY`、`PASSIVE_LV1_CURRENT_DESC_MISSING`。
