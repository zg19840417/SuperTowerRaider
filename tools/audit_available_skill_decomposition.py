import json
import re
from collections import Counter, defaultdict
from pathlib import Path


DATA_DIR = Path("Assets/Resources/GameData/MVP")
OUT_DIR = Path("generated/audit")
OUT_PATH = OUT_DIR / "available_skill_decomposition_audit.tsv"


def load_json(name):
    return json.loads((DATA_DIR / name).read_text(encoding="utf-8-sig"))


def split_ids(value):
    return [item.strip() for item in str(value or "").split(",") if item.strip()]


def as_float(value):
    try:
        return float(value or 0)
    except (TypeError, ValueError):
        return 0.0


def as_bool(value):
    return str(value).strip().lower() == "true" if isinstance(value, str) else value is True


def skill_slot_index(skill_id):
    value = str(skill_id or "")
    match = re.search(r"_(\d+)$", value)
    if match:
        return int(match.group(1))
    if "_1" in value:
        return 1
    if "_2" in value:
        return 2
    if "_3" in value:
        return 3
    return 1


def skill_max_level(skill_id):
    return 3


def parse_params(skill):
    result = {}
    for item in str(skill.get("MechanicParams") or "").split(";"):
        if "=" not in item:
            continue
        key, value = item.split("=", 1)
        result[key.strip()] = value.strip()
    return result


def parse_required_level(value):
    try:
        return int(float(value))
    except (TypeError, ValueError):
        return None


def parse_chance_schedule(value):
    result = []
    for item in str(value or "").split(","):
        if ":" not in item:
            continue
        level_text, chance_text = item.split(":", 1)
        level = parse_required_level(level_text)
        if level is None:
            continue
        try:
            chance = float(chance_text)
        except ValueError:
            chance = 0.0
        result.append((level, chance))
    return result


def numeric_or_none(value):
    try:
        return float(value)
    except (TypeError, ValueError):
        return None


def powers(skill):
    return [as_float(skill.get(f"PowerLevel{level}")) for level in range(1, 5)]


def cooldowns(skill):
    return [as_float(skill.get(f"CooldownLevel{level}")) for level in range(1, 5)]


def base_effect_id(token):
    value = str(token or "").strip()
    if ":" in value:
        value = value.split(":", 1)[1]
    return value.split("@", 1)[0]


def effect_ids(skill):
    result = []
    seen = set()
    for token in split_ids(skill.get("EffectIds")):
        effect_id = base_effect_id(token)
        if effect_id and effect_id not in seen:
            seen.add(effect_id)
            result.append(effect_id)
    return result


def logic_growth_levels(skill):
    params = parse_params(skill)
    max_level = skill_max_level(skill.get("Id"))
    result = set()

    for key, value in params.items():
        if key.startswith("effect_unlock_") or key.endswith("_unlock_level"):
            level = parse_required_level(value)
            if level is not None and 1 < level <= max_level:
                result.add(level)
            continue
        if key.startswith("effect_chance_level_"):
            for level, _ in parse_chance_schedule(value):
                if 1 < level <= max_level:
                    result.add(level)
            continue
        match = re.search(r"_level([2-4])$", key)
        if match:
            level = int(match.group(1))
            if level <= max_level:
                result.add(level)

    skill_cooldowns = cooldowns(skill)
    for index in range(1, max_level):
        if skill_cooldowns[index - 1] > skill_cooldowns[index]:
            result.add(index + 1)
    return result


def level_numeric_params(params):
    result = defaultdict(dict)
    for key, value in params.items():
        match = re.search(r"^(.*)_level([1-4])$", key)
        if not match:
            continue
        number = numeric_or_none(value)
        if number is None:
            continue
        result[match.group(1)][int(match.group(2))] = number
    return result


def has_level_change(skill, level):
    p = powers(skill)
    c = cooldowns(skill)
    if abs(p[level - 1] - p[level - 2]) >= 0.005:
        return True
    if c[level - 2] > c[level - 1]:
        return True
    return level in logic_growth_levels(skill)


def mechanic_set(skill):
    return set(split_ids(skill.get("Mechanics")))


def mechanic_param_float(params, key, default=0.0):
    try:
        return float(params.get(key, default))
    except (TypeError, ValueError):
        return default


def hit_count(skill, params):
    if "MultiHitIndependent" not in mechanic_set(skill):
        return 1
    return max(1, round(mechanic_param_float(params, "hits", 1)))


def final_cooldown(skill, max_level):
    cooldown_values = cooldowns(skill)
    value = cooldown_values[max_level - 1] if 0 <= max_level - 1 < len(cooldown_values) else 0
    return value if value > 0 else as_float(skill.get("Cooldown"))


def per_hit_power_limit(skill, max_level):
    cooldown = final_cooldown(skill, max_level)
    if cooldown >= 4:
        return 2.35
    if cooldown >= 2:
        return 1.9
    return 1.6


def text_for(language, text_id, fallback=""):
    return language.get(text_id) or fallback or text_id or ""


def target_characters(characters):
    return [
        row for row in characters
        if as_bool(row.get("Enabled"))
        and not as_bool(row.get("IsMonster"))
        and (as_bool(row.get("PlayerObtainable")) or as_bool(row.get("EnemyPoolEligible")))
    ]


def add_issue(issues, issue_type, owner_id, owner_name, skill, skill_name, detail):
    issues.append({
        "Issue": issue_type,
        "OwnerId": owner_id,
        "OwnerName": owner_name,
        "SkillId": skill.get("Id", ""),
        "SkillName": skill_name,
        "Detail": detail,
    })


def audit():
    characters = load_json("character_model.json")
    skills = {row["Id"]: row for row in load_json("skill.json")}
    language = {row["Id"]: row.get("ZhCN", "") for row in load_json("language_text.json")}

    owners_by_skill = defaultdict(list)
    for character in target_characters(characters):
        owner_name = text_for(language, character.get("NameTextId"), character.get("Id"))
        for skill_id in split_ids(character.get("TemplateSkillIds")):
            if skill_id in skills:
                owners_by_skill[skill_id].append((character.get("Id"), owner_name))

    issues = []
    param_to_mechanic = {
        "lifesteal": {"LifestealDamage"},
        "self_max_hp": {"SelfMaxHpDamage"},
        "target_max_hp": {"TargetMaxHpDamage"},
        "target_missing_hp": {"TargetMissingHpDamage"},
        "debuff_bonus": {"DebuffBonusDamage"},
        "target_stun_bonus": {"TargetStunBonusDamage"},
        "control_immune_bonus": {"ControlImmuneBonusDamage"},
        "ally_heal": {"HealLowestHpAllyAfterDamage", "PassiveHealBoost"},
        "speed_damage": {"SpeedScalingDamage"},
    }

    for skill_id, owners in sorted(owners_by_skill.items()):
        skill = skills[skill_id]
        skill_name = text_for(language, skill.get("NameTextId"), skill_id)
        params = parse_params(skill)
        max_level = skill_max_level(skill_id)
        skill_powers = powers(skill)
        skill_cooldowns = cooldowns(skill)
        mechanics = mechanic_set(skill)

        for owner_id, owner_name in owners:
            if skill.get("SkillType") == "Damage" and skill_powers[0] <= 0:
                add_issue(issues, "DAMAGE_LV1_POWER_ZERO", owner_id, owner_name, skill, skill_name, "PowerLevel1 <= 0")

            for level in range(2, max_level + 1):
                if not has_level_change(skill, level):
                    add_issue(issues, "LEVEL_HAS_NO_REAL_CHANGE", owner_id, owner_name, skill, skill_name, f"Lv{level}")

            for level in sorted(logic_growth_levels(skill)):
                if 2 <= level <= max_level and abs(skill_powers[level - 1] - skill_powers[level - 2]) >= 0.005:
                    if skill.get("SkillCategory") == "Passive" and skill.get("PowerSource") == "Passive":
                        continue
                    add_issue(
                        issues,
                        "POWER_GROWS_ON_LOGIC_LEVEL",
                        owner_id,
                        owner_name,
                        skill,
                        skill_name,
                        f"Lv{level} power {skill_powers[level - 2]} -> {skill_powers[level - 1]}",
                    )

            if skill.get("SkillCategory") == "Active" and skill_cooldowns[0] > 0:
                final_level = max_level
                if not skill_cooldowns[final_level - 2] > skill_cooldowns[final_level - 1]:
                    add_issue(
                        issues,
                        "ACTIVE_FINAL_LEVEL_NOT_COOLDOWN",
                        owner_id,
                        owner_name,
                        skill,
                        skill_name,
                        f"CooldownLevel{final_level - 1}={skill_cooldowns[final_level - 2]}, CooldownLevel{final_level}={skill_cooldowns[final_level - 1]}",
                    )
                mixed = False
                if abs(skill_powers[final_level - 1] - skill_powers[final_level - 2]) >= 0.005:
                    mixed = True
                for key, value in params.items():
                    level = None
                    if key.startswith("effect_unlock_") or key.endswith("_unlock_level"):
                        level = parse_required_level(value)
                    elif key.startswith("effect_chance_level_"):
                        if any(schedule_level == final_level for schedule_level, _ in parse_chance_schedule(value)):
                            level = final_level
                    else:
                        match = re.search(r"_level([2-4])$", key)
                        if match:
                            level = int(match.group(1))
                    if level == final_level:
                        mixed = True
                if mixed:
                    add_issue(issues, "ACTIVE_FINAL_LEVEL_MIXED_GROWTH", owner_id, owner_name, skill, skill_name, f"Lv{final_level}")

            for key, value in params.items():
                if key.startswith("effect_chance_level_"):
                    schedule = [(level, chance) for level, chance in parse_chance_schedule(value) if level <= max_level]
                    if len(schedule) > 2:
                        add_issue(issues, "CHANCE_SPLIT_TOO_MANY_STEPS", owner_id, owner_name, skill, skill_name, f"{key}={value}")

            beneficial_numeric_prefixes = {
                "ally_heal",
                "control_immune_bonus",
                "debuff_bonus",
                "lifesteal",
                "self_max_hp",
                "speed_damage",
                "target_max_hp",
                "target_stun_bonus",
            }
            for prefix, by_level in level_numeric_params(params).items():
                if prefix not in beneficial_numeric_prefixes:
                    continue
                previous_level = None
                previous_value = None
                for level in sorted(level for level in by_level if level <= max_level):
                    value = by_level[level]
                    if previous_value is not None and value + 0.000001 < previous_value:
                        add_issue(
                            issues,
                            "BENEFICIAL_NUMERIC_LEVEL_DECREASES",
                            owner_id,
                            owner_name,
                            skill,
                            skill_name,
                            f"{prefix}: Lv{previous_level} {previous_value} -> Lv{level} {value}",
                        )
                    previous_level = level
                    previous_value = value

            for param_key, required_mechanics in param_to_mechanic.items():
                has_param = any(key == param_key or key.startswith(param_key + "_") for key in params)
                if has_param and not mechanics.intersection(required_mechanics):
                    add_issue(issues, "PARAM_WITHOUT_MECHANIC", owner_id, owner_name, skill, skill_name, f"{param_key} requires one of {','.join(sorted(required_mechanics))}")

            if skill.get("SkillType") == "Damage" and skill_slot_index(skill_id) == 1:
                lv1_logic_count = 0
                lv1_mechanics = {
                    "ChanceIgnoreDefense",
                    "CriticalRateExtraHit",
                    "GuaranteedCrit",
                    "IgnoreDamageReduction",
                    "IgnoreDefense",
                    "KillExtraTurn",
                    "MultiHitIndependent",
                    "SelfMaxHpDamage",
                    "ControlImmuneBonusDamage",
                    "HealLowestHpAllyAfterDamage",
                    "TargetMissingHpDamage",
                }
                if mechanics.intersection(lv1_mechanics):
                    lv1_logic_count += 1
                for effect_id in effect_ids(skill):
                    unlock = parse_required_level(params.get("effect_unlock_" + effect_id, "1")) or 1
                    if unlock <= 1:
                        lv1_logic_count += 1
                        break
                for param_key, required_mechanics in param_to_mechanic.items():
                    if not mechanics.intersection(required_mechanics):
                        continue
                    unlock = parse_required_level(params.get(param_key + "_unlock_level", "1")) or 1
                    has_param = any(key == param_key or key.startswith(param_key + "_") for key in params)
                    if has_param and unlock <= 1:
                        lv1_logic_count += 1
                if lv1_logic_count == 0:
                    add_issue(issues, "DAMAGE_SLOT1_LV1_NO_EXTRA_LOGIC", owner_id, owner_name, skill, skill_name, "")

            if skill.get("SkillType") == "Heal":
                final_power = skill_powers[max_level - 1]
                power_source = skill.get("PowerSource")
                if power_source == "TargetHp" and final_power > 0.35:
                    add_issue(issues, "HEAL_TARGET_HP_POWER_TOO_HIGH", owner_id, owner_name, skill, skill_name, f"PowerLevel{max_level}={final_power}")
                if power_source == "Attack" and final_power > 2.0:
                    add_issue(issues, "HEAL_ATTACK_POWER_TOO_HIGH", owner_id, owner_name, skill, skill_name, f"PowerLevel{max_level}={final_power}")

            if skill.get("SkillType") == "Damage":
                final_power = skill_powers[max_level - 1]
                hits = hit_count(skill, params)
                per_hit = final_power / max(1, hits)
                if final_power > 3.0:
                    add_issue(issues, "DAMAGE_TOTAL_POWER_TOO_HIGH", owner_id, owner_name, skill, skill_name, f"PowerLevel{max_level}={final_power}, hits={hits}")
                limit = per_hit_power_limit(skill, max_level)
                if per_hit > limit:
                    add_issue(issues, "DAMAGE_PER_HIT_POWER_TOO_HIGH", owner_id, owner_name, skill, skill_name, f"PowerLevel{max_level}={final_power}, hits={hits}, perHit={per_hit:.4f}, limit={limit:.2f}")
                if skill.get("TargetType") == "AllEnemy" and final_power > 0.9:
                    add_issue(issues, "DAMAGE_AOE_POWER_TOO_HIGH", owner_id, owner_name, skill, skill_name, f"PowerLevel{max_level}={final_power}")
                if final_power > 0 and final_power < 0.12:
                    add_issue(issues, "DAMAGE_POWER_TOO_LOW", owner_id, owner_name, skill, skill_name, f"PowerLevel{max_level}={final_power}")

            desc = text_for(language, skill.get("DescTextId"), "")
            if not desc.strip():
                add_issue(issues, "SKILL_DESC_EMPTY", owner_id, owner_name, skill, skill_name, "")
            if re.search(r"[A-Za-z]", skill_name):
                add_issue(issues, "SKILL_NAME_CONTAINS_LATIN", owner_id, owner_name, skill, skill_name, "")

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    with OUT_PATH.open("w", encoding="utf-8", newline="") as file:
        file.write("Issue\tOwnerId\tOwnerName\tSkillId\tSkillName\tDetail\n")
        for issue in issues:
            file.write("\t".join(str(issue[key]).replace("\t", " ") for key in ("Issue", "OwnerId", "OwnerName", "SkillId", "SkillName", "Detail")) + "\n")

    print(f"Characters audited: {len(target_characters(characters))}")
    print(f"Unique skills audited: {len(owners_by_skill)}")
    print(f"Details: {OUT_PATH}")
    for issue, count in Counter(row["Issue"] for row in issues).most_common():
        print(f"{issue}: {count}")
    return 1 if issues else 0


if __name__ == "__main__":
    raise SystemExit(audit())
