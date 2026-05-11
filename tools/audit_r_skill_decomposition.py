import json
import re
from collections import Counter
from pathlib import Path


DATA_DIR = Path("Assets/Resources/GameData/MVP")

SPECIAL_TEMPLATE_SKILLS = {
    "char_sw_wind_vagabond": "skill_sw_wind_vagabond_1,skill_sw_wind_vagabond_2,skill_sw_wind_vagabond_3",
    "char_sw_fire_hellhound": "skill_sw_fire_hellhound_1,skill_sw_fire_hellhound_2,skill_sw_fire_hellhound_3",
    "char_sw_water_fairy": "skill_sw_water_fairy_1,skill_sw_water_fairy_2,skill_sw_water_fairy_3",
    "char_sw_fire_living_armor": "skill_sw_fire_living_armor_1,skill_sw_fire_living_armor_2,skill_sw_fire_living_armor_3",
    "char_sw_water_magical_archer": "skill_sw_water_magical_archer_1,skill_sw_water_magical_archer_2,skill_sw_water_magical_archer_3",
    "char_sw_water_howl": "skill_sw_howl_1,skill_sw_howl_2,skill_sw_howl_3",
    "char_sw_fire_vampire": "skill_sw_verdehile_1,skill_sw_verdehile_2,skill_sw_verdehile_3",
    "char_sw_wind_garuda": "skill_sw_lindermen_1,skill_sw_lindermen_2,skill_sw_lindermen_3",
}


def load_json(name):
    return json.loads((DATA_DIR / name).read_text(encoding="utf-8-sig"))


def parse_params(skill):
    result = {}
    for item in str(skill.get("MechanicParams") or "").split(";"):
        if "=" not in item:
            continue
        key, value = item.split("=", 1)
        result[key.strip()] = value.strip()
    return result


def skill_max_level(skill_id):
    return 4


def as_float(value):
    try:
        return float(value or 0)
    except (TypeError, ValueError):
        return 0.0


def skill_powers(skill):
    return [
        as_float(skill.get("PowerLevel1")),
        as_float(skill.get("PowerLevel2")),
        as_float(skill.get("PowerLevel3")),
        as_float(skill.get("PowerLevel4")),
    ][:skill_max_level(skill.get("Id"))]


def parse_chance_levels(schedule):
    result = set()
    for item in str(schedule or "").split(","):
        if ":" not in item:
            continue
        level_text, _ = item.split(":", 1)
        try:
            result.add(int(float(level_text)))
        except ValueError:
            pass
    return result


def parse_chance_schedule(schedule):
    result = []
    for item in str(schedule or "").split(","):
        if ":" not in item:
            continue
        level_text, chance_text = item.split(":", 1)
        try:
            result.append((int(float(level_text)), float(chance_text)))
        except ValueError:
            pass
    return result


def effect_base_ids(effect_ids):
    result = []
    seen = set()
    for raw_token in str(effect_ids or "").split(","):
        token = raw_token.strip()
        if not token:
            continue
        if ":" in token:
            token = token.split(":", 1)[1]
        token = token.split("@", 1)[0]
        if token and token not in seen:
            seen.add(token)
            result.append(token)
    return result


def has_action_gauge_effect(skill, effects):
    for effect_id in effect_base_ids(skill.get("EffectIds")):
        if effects.get(effect_id, {}).get("EffectType") == "ActionGaugePercent":
            return True
    return False


def has_cleanse_effect(skill, effects):
    for effect_id in effect_base_ids(skill.get("EffectIds")):
        if effects.get(effect_id, {}).get("EffectType") == "Cleanse":
            return True
    return False


def has_dispel_buff_effect(skill, effects):
    for effect_id in effect_base_ids(skill.get("EffectIds")):
        if effects.get(effect_id, {}).get("EffectType") == "DispelBuff":
            return True
    return False


def has_effect_type(skill, effects, effect_type):
    for effect_id in effect_base_ids(skill.get("EffectIds")):
        if effects.get(effect_id, {}).get("EffectType") == effect_type:
            return True
    return False


def logic_growth_levels(skill):
    params = parse_params(skill)
    max_level = skill_max_level(skill.get("Id"))
    result = set()

    for key, value in params.items():
        if key.startswith("effect_unlock_") or key.endswith("_unlock_level"):
            try:
                level = int(float(value))
                if 1 < level <= max_level:
                    result.add(level)
            except ValueError:
                pass
            continue

        if key.startswith("effect_chance_level_"):
            result.update(level for level in parse_chance_levels(value) if 1 < level <= max_level)
            continue

        match = re.search(r"_level([2-4])$", key)
        if match:
            level = int(match.group(1))
            if level <= max_level:
                result.add(level)
            continue

        if key in {"assist_hits_unlock_level", "atk_down_unlock_level", "gauge_zero_unlock_level", "taunt_unlock_level"}:
            try:
                level = int(float(value))
                if 1 < level <= max_level:
                    result.add(level)
            except ValueError:
                pass

    cooldowns = [
        as_float(skill.get("CooldownLevel1")),
        as_float(skill.get("CooldownLevel2")),
        as_float(skill.get("CooldownLevel3")),
        as_float(skill.get("CooldownLevel4")),
    ][:max_level]
    for index in range(1, len(cooldowns)):
        if cooldowns[index - 1] > cooldowns[index]:
            result.add(index + 1)

    return result


def has_any_level_change(skill, level):
    previous_level = max(1, level - 1)
    powers = [
        as_float(skill.get("PowerLevel1")),
        as_float(skill.get("PowerLevel2")),
        as_float(skill.get("PowerLevel3")),
        as_float(skill.get("PowerLevel4")),
    ]
    cooldowns = [
        as_float(skill.get("CooldownLevel1")),
        as_float(skill.get("CooldownLevel2")),
        as_float(skill.get("CooldownLevel3")),
        as_float(skill.get("CooldownLevel4")),
    ]
    if abs(powers[level - 1] - powers[previous_level - 1]) >= 0.005:
        return True
    if cooldowns[previous_level - 1] > cooldowns[level - 1]:
        return True
    return level in logic_growth_levels(skill)


def leveled_param_value(params, key, level, default=""):
    result = params.get(key, default)
    for current_level in range(1, level + 1):
        result = params.get(f"{key}_level{current_level}", result)
    return result


def has_leveled_param_value_change(params, key, level, default=""):
    previous = as_float(leveled_param_value(params, key, level - 1, default))
    current = as_float(leveled_param_value(params, key, level, default))
    return abs(current - previous) >= 0.005


def param_level(params, key, default=1):
    value = params.get(key)
    if value is None:
        return default
    try:
        return int(float(value))
    except ValueError:
        return default


def has_latin(value):
    return bool(re.search(r"[A-Za-z]", str(value or "")))


def target_character_skill_ids(characters, skills, language):
    result = []
    owners = {}
    owner_professions = {}
    owner_qualities = {}
    for character in characters:
        if character.get("QualityId") not in {"R", "SR", "SSR"} or not character.get("Enabled") or character.get("IsMonster"):
            continue
        owner_name = language.get(character.get("NameTextId"), character.get("Id"))
        for skill_id in str(character.get("TemplateSkillIds") or "").split(","):
            skill_id = skill_id.strip()
            if not skill_id or skill_id not in skills:
                continue
            if skill_id not in owners:
                result.append(skill_id)
            owners.setdefault(skill_id, []).append(owner_name)
            owner_professions.setdefault(skill_id, set()).add(character.get("Profession", ""))
            owner_qualities.setdefault(skill_id, set()).add(character.get("QualityId", ""))
    return result, owners, owner_professions, owner_qualities


def has_leveled_param_after_level_one(params, key):
    return any(param_key.startswith(key + "_level") and param_key != key + "_level1" for param_key in params)


def split_ids(value):
    return [item.strip() for item in str(value or "").split(",") if item.strip()]


def audit():
    characters = load_json("character_model.json")
    skill_rows = load_json("skill.json")
    effect_rows = load_json("skill_effect.json")
    language_rows = load_json("language_text.json")
    skills = {row["Id"]: row for row in skill_rows}
    effects = {row["Id"]: row for row in effect_rows}
    language = {row["Id"]: row.get("ZhCN", "") for row in language_rows}

    skill_ids, owners, owner_professions, owner_qualities = target_character_skill_ids(characters, skills, language)
    issues = []
    special_mechanics = [
        "LifestealDamage",
        "SelfMaxHpDamage",
        "TargetMaxHpDamage",
        "DebuffBonusDamage",
        "TargetStunBonusDamage",
        "ControlImmuneBonusDamage",
        "HealLowestHpAllyAfterDamage",
        "SpeedScalingDamage",
    ]
    special_params = [
        "lifesteal",
        "self_max_hp",
        "target_max_hp",
        "debuff_bonus",
        "target_stun_bonus",
        "control_immune_bonus",
        "ally_heal",
        "speed_damage",
    ]

    for character in characters:
        character_id = character.get("Id")
        if character_id not in SPECIAL_TEMPLATE_SKILLS or not character.get("Enabled") or character.get("IsMonster"):
            continue
        actual = split_ids(character.get("TemplateSkillIds"))
        expected = split_ids(SPECIAL_TEMPLATE_SKILLS[character_id])
        if actual != expected:
            issues.append((
                "SPECIAL_TEMPLATE_SKILLS_NOT_APPLIED",
                character_id,
                "actual=" + ",".join(actual),
                "expected=" + ",".join(expected),
                language.get(character.get("NameTextId"), character_id),
            ))

    for skill_id in skill_ids:
        skill = skills[skill_id]
        powers = skill_powers(skill)
        params = parse_params(skill)
        skill_name = language.get(skill.get("NameTextId"), skill_id)

        if "异能" in skill_name:
            issues.append((
                "SKILL_NAME_PLACEHOLDER_TRANSLATION",
                skill_id,
                skill_name,
                owners[skill_id],
            ))

        if has_latin(skill_name):
            issues.append((
                "SKILL_NAME_CONTAINS_LATIN",
                skill_id,
                skill_name,
                owners[skill_id],
            ))

        for level in sorted(logic_growth_levels(skill)):
            if level <= len(powers) and abs(powers[level - 1] - powers[level - 2]) >= 0.005:
                if skill.get("SkillType") in {"Damage", "Heal", "Buff", "Debuff", "PassiveAssistAttack"}:
                    issues.append((
                        "POWER_ON_LOGIC",
                        skill_id,
                        level,
                        powers[level - 2],
                        powers[level - 1],
                        skill_name,
                        owners[skill_id],
                    ))

        mechanics = skill.get("Mechanics") or ""
        professions = owner_professions.get(skill_id, set())
        max_level = skill_max_level(skill_id)
        cooldowns = [
            as_float(skill.get("CooldownLevel1")),
            as_float(skill.get("CooldownLevel2")),
            as_float(skill.get("CooldownLevel3")),
            as_float(skill.get("CooldownLevel4")),
        ]
        if skill.get("SkillCategory") == "Active" and as_float(skill.get("Cooldown")) > 0:
            expected = [
                as_float(skill.get("Cooldown")) + 2,
                as_float(skill.get("Cooldown")) + 1,
                as_float(skill.get("Cooldown")) + 1,
                as_float(skill.get("Cooldown")),
            ]
            if cooldowns[:max_level] != expected[:max_level]:
                issues.append((
                    "COOLDOWN_LEVELS_NOT_LV2_LV4",
                    skill_id,
                    cooldowns[:max_level],
                    "expected=" + str(expected[:max_level]),
                    language.get(skill.get("NameTextId"), skill_id),
                    owners[skill_id],
                ))
        for level in range(2, skill_max_level(skill_id) + 1):
            if not has_any_level_change(skill, level):
                issues.append((
                    "LEVEL_HAS_NO_CHANGE",
                    skill_id,
                    level,
                    language.get(skill.get("NameTextId"), skill_id),
                    owners[skill_id],
                ))

        powers = skill_powers(skill)
        if skill.get("SkillCategory") == "Passive" and skill.get("SkillType") == "PassiveSwVerdehile":
            expected = [0.12, 0.15, 0.18, 0.20]
            if any(abs(actual - target) >= 0.005 for actual, target in zip(powers, expected)):
                issues.append((
                    "PASSIVE_VERDEHILE_GAUGE_POWER_WRONG",
                    skill_id,
                    powers,
                    "expected=" + str(expected),
                    language.get(skill.get("NameTextId"), skill_id),
                    owners[skill_id],
                ))

        if skill.get("SkillType") in {"PassiveSwWindVagabondWave", "PassiveSwWindVagabondGale", "PassiveLivingArmorLava"}:
            if skill.get("SkillType") in {"PassiveSwWindVagabondWave", "PassiveSwWindVagabondGale"}:
                for key in ("self_max_hp",):
                    for level in range(2, skill_max_level(skill_id) + 1):
                        if f"{key}_level{level}" in params and not has_leveled_param_value_change(params, key, level, "0"):
                            issues.append((
                                "SPECIAL_PASSIVE_LEVEL_PARAM_NO_VALUE_CHANGE",
                                skill_id,
                                key,
                                level,
                                language.get(skill.get("NameTextId"), skill_id),
                                owners[skill_id],
                            ))
            if skill.get("SkillType") == "PassiveLivingArmorLava":
                for level in range(2, skill_max_level(skill_id) + 1):
                    if f"max_hp_to_hp_level{level}" in params and not has_leveled_param_value_change(params, "max_hp_to_hp", level, "0.10"):
                        issues.append((
                            "SPECIAL_PASSIVE_LEVEL_PARAM_NO_VALUE_CHANGE",
                            skill_id,
                            "max_hp_to_hp",
                            level,
                            language.get(skill.get("NameTextId"), skill_id),
                            owners[skill_id],
                        ))
        for key, value in params.items():
            if key.startswith("effect_chance_level_"):
                schedule = parse_chance_schedule(value)
                if len(schedule) > 2:
                    issues.append((
                        "CHANCE_LOGIC_SPLIT_TOO_MANY_STEPS",
                        skill_id,
                        key,
                        value,
                        language.get(skill.get("NameTextId"), skill_id),
                        owners[skill_id],
                    ))

        if skill.get("SkillType") == "Damage" and skill_id.endswith("_1"):
            lv1_points = 0
            lv1_labels = []
            effect_ids = effect_base_ids(skill.get("EffectIds"))
            if effect_ids:
                lv1_effect_count = 0
                for effect_id in effect_ids:
                    if param_level(params, "effect_unlock_" + effect_id, 1) <= 1:
                        lv1_effect_count += 1
                if lv1_effect_count > 0:
                    lv1_points += 1
                    lv1_labels.append("effect")
            if "LifestealDamage" in mechanics and param_level(params, "lifesteal_unlock_level", 1) <= 1:
                lv1_points += 1
                lv1_labels.append("lifesteal")
            if "HealLowestHpAllyAfterDamage" in mechanics and param_level(params, "ally_heal_unlock_level", 1) <= 1:
                lv1_points += 1
                lv1_labels.append("ally_heal")
            if "SelfMaxHpDamage" in mechanics and param_level(params, "self_max_hp_unlock_level", 1) <= 1:
                lv1_points += 1
                lv1_labels.append("self_max_hp")
            if "TargetMaxHpDamage" in mechanics and param_level(params, "target_max_hp_unlock_level", 1) <= 1:
                lv1_points += 1
                lv1_labels.append("target_max_hp")
            if "SpeedScalingDamage" in mechanics and param_level(params, "speed_damage_unlock_level", 1) <= 1:
                lv1_points += 1
                lv1_labels.append("speed_damage")
            if "DebuffBonusDamage" in mechanics and param_level(params, "debuff_bonus_unlock_level", 1) <= 1:
                lv1_points += 1
                lv1_labels.append("debuff_bonus")
            if lv1_points > 1:
                issues.append((
                    "LV1_TOO_MANY_LOGICS",
                    skill_id,
                    ",".join(lv1_labels),
                    language.get(skill.get("NameTextId"), skill_id),
                    owners[skill_id],
                ))

        desc = language.get(skill.get("DescTextId"), "")
        effect_ids = skill.get("EffectIds") or ""
        if not desc.strip():
            issues.append(("SKILL_DESC_EMPTY", skill_id, language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if skill.get("SkillCategory") == "Passive" and skill.get("SkillType") in {"PassiveSwWindVagabondWave", "PassiveSwWindVagabondGale"}:
            if not desc.strip():
                issues.append(("PASSIVE_LV1_CURRENT_DESC_MISSING", skill_id, language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if skill.get("SkillType") == "PassiveSwWindVagabondWave":
            if param_level(params, "atk_down_unlock_level", 1) > 1 and any(word in desc for word in ["降低目标攻击", "降低其攻击", "施加弱攻", "弱攻"]):
                issues.append(("DESC_LEAKS_LOCKED_PASSIVE_ATK_DOWN", skill_id, "unlock=" + str(param_level(params, "atk_down_unlock_level", 1)), language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if any(word in desc for word in ["自身最大生命", "自身体力", "体力上限"]) and "SelfMaxHpDamage" not in mechanics and skill.get("SkillType") != "PassiveLivingArmorLava":
            issues.append(("DESC_SELF_HP_NO_MECH", skill_id, language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if any(word in desc for word in ["自身最大生命", "自身体力", "体力上限"]) and "SelfMaxHpDamage" in mechanics and param_level(params, "self_max_hp_unlock_level", 1) > 1:
            issues.append(("DESC_LEAKS_LOCKED_SELF_HP", skill_id, "unlock=" + str(param_level(params, "self_max_hp_unlock_level", 1)), language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if skill.get("SkillType") == "Damage" and any(word in desc for word in ["恢复造成伤害", "本次伤害恢复", "伤害恢复自身", "恢复自身生命"]) and "LifestealDamage" not in mechanics:
            issues.append(("DESC_LIFESTEAL_NO_MECH", skill_id, language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if skill.get("SkillType") == "Damage" and any(word in desc for word in ["恢复造成伤害", "本次伤害恢复", "伤害恢复自身", "恢复自身生命"]) and "LifestealDamage" in mechanics and param_level(params, "lifesteal_unlock_level", 1) > 1:
            issues.append(("DESC_LEAKS_LOCKED_LIFESTEAL", skill_id, "unlock=" + str(param_level(params, "lifesteal_unlock_level", 1)), language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if "目标最大生命" in desc and "TargetMaxHpDamage" not in mechanics:
            issues.append(("DESC_TARGET_HP_NO_MECH", skill_id, language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if skill.get("SkillType") == "Damage" and any(word in desc for word in ["速度提高伤害", "自身速度", "攻击速度"]) and "SpeedScalingDamage" not in mechanics:
            issues.append(("DESC_SPEED_NO_MECH", skill_id, language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if has_action_gauge_effect(skill, effects) and any(word in desc for word in ["行动条", "行动提前", "行动延后", "推进", "击退", "吸收"]):
            issues.append(("DESC_DUPLICATES_ACTION_GAUGE", skill_id, language.get(skill.get("NameTextId"), skill_id), desc, owners[skill_id]))
        if has_cleanse_effect(skill, effects) and any(word in desc for word in ["清除", "净化", "移除", "驱散"]) and "减益" in desc:
            issues.append(("DESC_DUPLICATES_CLEANSE", skill_id, language.get(skill.get("NameTextId"), skill_id), desc, owners[skill_id]))
        if has_dispel_buff_effect(skill, effects) and any(word in desc for word in ["驱散", "移除", "清除"]) and any(word in desc for word in ["增益", "强化"]):
            issues.append(("DESC_DUPLICATES_DISPEL_BUFF", skill_id, language.get(skill.get("NameTextId"), skill_id), desc, owners[skill_id]))
        if has_effect_type(skill, effects, "DispelBuff") and not has_dispel_buff_effect(skill, effects):
            issues.append(("DISPEL_BUFF_EFFECT_NOT_TREATED_AS_INSTANT_ACTION", skill_id, language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))
        if skill.get("SkillType") == "Damage" and not mechanics and not effect_ids:
            if any(word in desc for word in ["并", "概率", "降低", "恢复", "清除", "推进", "击退", "追加", "获得", "眩晕", "中毒", "吸收", "减少", "提高", "增加", "阻止", "移除", "驱散"]):
                issues.append(("DESC_LOGIC_NO_DATA", skill_id, language.get(skill.get("NameTextId"), skill_id), owners[skill_id]))

    quality_counts = Counter(quality for values in owner_qualities.values() for quality in values)
    print(f"R/SR/SSR character skills audited: {len(skill_ids)}")
    print("Owner quality coverage:", dict(quality_counts))
    print("Issue counts:", dict(Counter(issue[0] for issue in issues)))
    for issue in issues:
        print("\t".join(str(part) for part in issue))

    return 1 if issues else 0


if __name__ == "__main__":
    raise SystemExit(audit())
