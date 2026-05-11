from pathlib import Path
from statistics import mean, median, pstdev

from openpyxl import load_workbook


INPUT_PATH = Path("docs/数据表/templates/GameData_MVP.xlsx")
OUTPUT_PATH = Path("generated/balance/skill_balance_audit.md")

HIGH_SIGMA = 1.0
LOW_SIGMA = -1.0
ROTATION_TURNS = 30
DISPLAY_SCALE = 100.0
PASSIVE_ROTATION_FACTOR = 0.20


def as_float(value, default=0.0):
    try:
        if value is None or value == "":
            return default
        return float(value)
    except (TypeError, ValueError):
        return default


def as_int(value, default=0):
    try:
        if value is None or value == "":
            return default
        return int(value)
    except (TypeError, ValueError):
        return default


def read_sheet(workbook, name):
    sheet = workbook[name]
    headers = [cell.value for cell in sheet[1]]
    rows = []
    for values in sheet.iter_rows(min_row=2, values_only=True):
        row = dict(zip(headers, values))
        if row.get("Id"):
            rows.append(row)
    return rows


def split_ids(value):
    if value is None:
        return []
    return [item.strip() for item in str(value).split(",") if item and item.strip()]


def split_params(value):
    params = {}
    if value is None:
        return params
    for item in str(value).split(";"):
        if "=" not in item:
            continue
        key, raw_value = item.split("=", 1)
        try:
            params[key.strip()] = float(raw_value)
        except ValueError:
            continue
    return params


def target_count(target_type):
    if target_type in {"AllEnemy", "AllAlly"}:
        return 5
    if target_type in {"SameRowEnemy", "FrontRowEnemy", "LowestHpAlly3", "RandomEnemy"}:
        return 3
    if target_type in {"LowestHpAlly2", "LowestGaugeAlly2", "HighestGaugeEnemy2"}:
        return 2
    return 1


def skill_cooldown(skill, level):
    value = as_int(skill.get(f"CooldownLevel{level}"))
    if value > 0:
        return value
    if level >= 2:
        return as_int(skill.get("Cooldown"))
    return 0


def cooldown_factor(skill, level):
    cooldown = skill_cooldown(skill, level)
    return 1.0 if cooldown <= 0 else 1.0 / (cooldown + 1)


def release_factor(skill):
    chance = as_float(skill.get("ReleaseChance"), 100.0)
    if skill.get("SkillCategory") == "Passive":
        return 1.0
    return max(0.0, chance) / 100.0


def level_power(skill, level):
    value = as_float(skill.get(f"PowerLevel{level}"))
    if value > 0:
        return value
    return as_float(skill.get("Power"))


def effect_target_count(skill, effect_id):
    if str(effect_id).startswith("self:"):
        return 1
    return target_count(skill.get("TargetType"))


def clean_effect_id(effect_id):
    value = effect_id.split(":", 1)[1] if ":" in effect_id else effect_id
    return value.split("@", 1)[0]


def effect_chance_factor(effect_id):
    if "@" not in str(effect_id):
        return 1.0
    try:
        chance = float(str(effect_id).rsplit("@", 1)[1])
    except (TypeError, ValueError):
        return 1.0
    return max(0.0, min(100.0, chance)) / 100.0


def effect_value(skill, effect, effect_id):
    kind = effect.get("EffectKind")
    effect_type = effect.get("EffectType")
    value = as_float(effect.get("Value"))
    duration = max(1, as_int(effect.get("Duration"), 1))
    count = effect_target_count(skill, effect_id)
    duration_factor = max(1.0, duration / 2.0)

    if effect_type == "AtkPercent":
        score = abs(value) * 1.8 * duration_factor
    elif effect_type == "SpdPercent":
        score = abs(value) * 2.0 * duration_factor
    elif effect_type == "FinalDamageTakenPercent":
        score = abs(value) * 2.2 * duration_factor
    elif effect_type == "RegenPercent":
        score = abs(value) * 2.0 * duration_factor
    elif effect_type == "PoisonPercent":
        score = abs(value) * 1.8 * duration_factor
    elif effect_type == "Cleanse":
        score = 0.45 * max(1.0, value)
    elif effect_type == "DispelBuff":
        score = 0.40 * max(1.0, value)
    elif effect_type == "ActionGaugePercent":
        score = abs(value) * 1.6
    elif effect_type == "Stun":
        score = 0.90 * duration
    elif effect_type == "SkillBlock":
        score = 0.60 * duration
    elif effect_type in {"HealBlock", "BuffBlock"}:
        score = 0.35 * duration
    elif effect_type == "Immunity":
        score = 0.55 * duration
    elif effect_type == "Invincible":
        score = 1.20 * duration
    elif str(effect_type).startswith("Boss"):
        score = 0.0
    else:
        score = 0.25 * duration

    if kind == "Debuff":
        score *= 0.9
    return score * count * effect_chance_factor(effect_id)


def active_skill_cast_value(skill, effects_by_id, level):
    count = target_count(skill.get("TargetType"))
    skill_type = skill.get("SkillType")
    power_source = skill.get("PowerSource")
    power = level_power(skill, level)
    mechanics = set(split_ids(skill.get("Mechanics")))
    mechanic_params = split_params(skill.get("MechanicParams"))
    value = 0.0

    if skill_type == "Damage":
        value += power * count
        if "TargetMaxHpDamage" in mechanics:
            value += mechanic_params.get("target_max_hp", 0.04) * count * 2.5
        if "SelfMaxHpDamage" in mechanics:
            value += mechanic_params.get("self_max_hp", 0.03) * count * 2.0
        if "MissingHpDamage" in mechanics:
            value += mechanic_params.get("missing_hp", 0.75) * 0.45 * count
        if "DebuffBonusDamage" in mechanics:
            value += mechanic_params.get("debuff_bonus", 0.20) * 1.5 * count
        if "GuaranteedCrit" in mechanics:
            value += power * count * 0.25
        if "IgnoreDefense" in mechanics:
            value += power * count * 0.12
        if "IgnoreDamageReduction" in mechanics:
            value += power * count * 0.15
        if "LifestealDamage" in mechanics:
            value += mechanic_params.get("lifesteal", 0.30) * 0.8
    elif skill_type == "Heal":
        if power_source == "TargetHp":
            value += power * count * 2.4
        else:
            value += power * count * 0.9

    for raw_effect_id in split_ids(skill.get("EffectIds")):
        effect_id = clean_effect_id(raw_effect_id)
        effect = effects_by_id.get(effect_id)
        if effect:
            value += effect_value(skill, effect, raw_effect_id)

    return value * release_factor(skill)


def passive_skill_value(skill, level):
    skill_type = skill.get("SkillType")
    power = level_power(skill, level)
    flat = as_float(skill.get("FlatValue"))
    base_by_type = {
        "PassiveSwVero": 0.95,
        "PassiveSwLoren": 1.20,
        "PassiveSwDarion": 1.15,
        "PassiveSwNaomi": 1.10,
        "PassiveSwVerdehile": 1.30,
        "PassiveSwRaoq": 1.15,
        "PassiveSwHwa": 1.20,
        "PassiveSwSabrina": 1.05,
        "PassiveSwShaina": 1.20,
    }
    return base_by_type.get(skill_type, 0.8) + power * 0.6 + flat / 100.0


def skill_cast_value(skill, effects_by_id, level):
    if skill.get("SkillCategory") == "Passive":
        return passive_skill_value(skill, level)
    return active_skill_cast_value(skill, effects_by_id, level)


def skill_turn_value(skill, effects_by_id, level):
    if skill.get("SkillCategory") == "Passive":
        return passive_skill_value(skill, level) * PASSIVE_ROTATION_FACTOR
    return active_skill_cast_value(skill, effects_by_id, level) * cooldown_factor(skill, level)


def rotation_value(skills, effects_by_id, level, turns=ROTATION_TURNS):
    cooldowns = [0, 0, 0]
    active_slots = [
        index for index, skill in enumerate(skills)
        if skill.get("SkillCategory") != "Passive"
    ]
    passive_value = sum(
        skill_turn_value(skill, effects_by_id, level)
        for skill in skills
        if skill.get("SkillCategory") == "Passive"
    )
    total = 0.0

    for _ in range(turns):
        total += passive_value
        selected_slot = None
        for index in (2, 1, 0):
            if index in active_slots and cooldowns[index] <= 0:
                selected_slot = index
                break
        if selected_slot is None and active_slots:
            selected_slot = active_slots[0]

        if selected_slot is not None:
            skill = skills[selected_slot]
            total += skill_cast_value(skill, effects_by_id, level)
            cooldowns[selected_slot] = skill_cooldown(skill, level)

        cooldowns = [max(0, cooldown - 1) for cooldown in cooldowns]

    return total / turns


def display(value):
    return value * DISPLAY_SCALE


def classify(score, avg, sigma):
    if sigma <= 0:
        return "正常"
    z = (score - avg) / sigma
    if z >= HIGH_SIGMA:
        return "偏高"
    if z <= LOW_SIGMA:
        return "偏低"
    return "正常"


def main():
    workbook = load_workbook(INPUT_PATH, data_only=True)
    characters = read_sheet(workbook, "CharacterModel")
    skills = read_sheet(workbook, "Skill")
    effects = read_sheet(workbook, "SkillEffect")
    skills_by_id = {row["Id"]: row for row in skills}
    effects_by_id = {row["Id"]: row for row in effects}

    results = []
    for character in characters:
        if str(character.get("Enabled")).lower() != "true":
            continue
        skill_ids = split_ids(character.get("TemplateSkillIds"))[:3]
        if len(skill_ids) != 3:
            continue

        skill_rows = []
        cast_values_l1 = []
        cast_values_l2 = []
        turn_values_l1 = []
        turn_values_l2 = []
        missing = []
        for skill_id in skill_ids:
            skill = skills_by_id.get(skill_id)
            if not skill:
                missing.append(skill_id)
                continue
            skill_rows.append(skill)
            cast_values_l1.append(skill_cast_value(skill, effects_by_id, 1))
            cast_values_l2.append(skill_cast_value(skill, effects_by_id, 2))
            turn_values_l1.append(skill_turn_value(skill, effects_by_id, 1))
            turn_values_l2.append(skill_turn_value(skill, effects_by_id, 2))

        if missing or len(skill_rows) != 3:
            continue

        results.append(
            {
                "id": character["Id"],
                "profession": character.get("Profession") or character.get("RoleType"),
                "is_monster": str(character.get("IsMonster")).lower() == "true",
                "comment": character.get("Comment") or "",
                "skills": skill_ids,
                "l1_values": cast_values_l1,
                "l2_values": cast_values_l2,
                "l1_turn_values": turn_values_l1,
                "l2_turn_values": turn_values_l2,
                "l1_total": sum(cast_values_l1),
                "l2_total": sum(cast_values_l2),
                "l1_rotation": rotation_value(skill_rows, effects_by_id, 1),
                "l2_rotation": rotation_value(skill_rows, effects_by_id, 2),
            }
        )

    player_results = [row for row in results if not row["is_monster"]]
    l1_avg = mean(display(row["l1_total"]) for row in player_results)
    l2_avg = mean(display(row["l2_total"]) for row in player_results)
    l1_rotation_avg = mean(display(row["l1_rotation"]) for row in player_results)
    l2_rotation_avg = mean(display(row["l2_rotation"]) for row in player_results)
    l1_sigma = pstdev(display(row["l1_total"]) for row in player_results)
    l2_sigma = pstdev(display(row["l2_total"]) for row in player_results)
    l1_rotation_sigma = pstdev(display(row["l1_rotation"]) for row in player_results)
    l2_rotation_sigma = pstdev(display(row["l2_rotation"]) for row in player_results)
    l1_skill1_median = median(display(row["l1_values"][0]) for row in player_results)
    l2_skill1_median = median(display(row["l2_values"][0]) for row in player_results)
    l1_rotation_median = median(display(row["l1_rotation"]) for row in player_results)
    l2_rotation_median = median(display(row["l2_rotation"]) for row in player_results)

    for row in results:
        row["l1_status"] = classify(display(row["l1_total"]), l1_avg, l1_sigma)
        row["l2_status"] = classify(display(row["l2_total"]), l2_avg, l2_sigma)
        row["l1_rotation_status"] = classify(display(row["l1_rotation"]), l1_rotation_avg, l1_rotation_sigma)
        row["l2_rotation_status"] = classify(display(row["l2_rotation"]), l2_rotation_avg, l2_rotation_sigma)

    OUTPUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    with OUTPUT_PATH.open("w", encoding="utf-8") as output:
        output.write("# 技能组强度审计\n\n")
        output.write("计分单位：攻击力价值为 100 时，1.0 会显示为 100 价值。\n\n")
        output.write("## 玩家角色基准\n\n")
        output.write(f"- 1级 1技能单次价值中位数：{l1_skill1_median:.2f}\n")
        output.write(f"- 2级 1技能单次价值中位数：{l2_skill1_median:.2f}\n")
        output.write(f"- 1级 30 回合轮转平均每回合价值中位数：{l1_rotation_median:.2f}\n")
        output.write(f"- 2级 30 回合轮转平均每回合价值中位数：{l2_rotation_median:.2f}\n")
        output.write(f"- 1级技能组单次总价值均值：{l1_avg:.2f}，标准差：{l1_sigma:.2f}\n")
        output.write(f"- 2级技能组单次总价值均值：{l2_avg:.2f}，标准差：{l2_sigma:.2f}\n")
        output.write(f"- 1级 30 回合轮转平均每回合价值均值：{l1_rotation_avg:.2f}，标准差：{l1_rotation_sigma:.2f}\n")
        output.write(f"- 2级 30 回合轮转平均每回合价值均值：{l2_rotation_avg:.2f}，标准差：{l2_rotation_sigma:.2f}\n")
        output.write("- 轮转规则：3技能冷却完毕优先释放，其次 2技能，否则释放 1技能；被动技能按每回合持续价值计入。\n")
        output.write("- 判定：超过玩家角色均值 1 个标准差为偏高，低于 1 个标准差为偏低。\n\n")
        output.write("## 玩家角色\n\n")
        output.write("|角色|职业|1级单次总值|1级判定|1级轮转|1级轮转判定|2级单次总值|2级判定|2级轮转|2级轮转判定|2级单技能值|\n")
        output.write("|---|---:|---:|---|---:|---|---:|---|---:|---|---|\n")
        for row in sorted(player_results, key=lambda item: item["l2_rotation"], reverse=True):
            values = "/".join(f"{display(value):.2f}" for value in row["l2_values"])
            output.write(
                f"|{row['id']}|{row['profession']}|{display(row['l1_total']):.2f}|{row['l1_status']}|"
                f"{display(row['l1_rotation']):.2f}|{row['l1_rotation_status']}|"
                f"{display(row['l2_total']):.2f}|{row['l2_status']}|"
                f"{display(row['l2_rotation']):.2f}|{row['l2_rotation_status']}|{values}|\n"
            )

        output.write("\n## 怪物与首领参考\n\n")
        output.write("|角色|职业|1级单次总值|1级判定|1级轮转|1级轮转判定|2级单次总值|2级判定|2级轮转|2级轮转判定|2级单技能值|\n")
        output.write("|---|---:|---:|---|---:|---|---:|---|---:|---|---|\n")
        for row in sorted([item for item in results if item["is_monster"]], key=lambda item: item["l2_rotation"], reverse=True):
            values = "/".join(f"{display(value):.2f}" for value in row["l2_values"])
            output.write(
                f"|{row['id']}|{row['profession']}|{display(row['l1_total']):.2f}|{row['l1_status']}|"
                f"{display(row['l1_rotation']):.2f}|{row['l1_rotation_status']}|"
                f"{display(row['l2_total']):.2f}|{row['l2_status']}|"
                f"{display(row['l2_rotation']):.2f}|{row['l2_rotation_status']}|{values}|\n"
            )

    print(f"技能组强度审计完成：{OUTPUT_PATH}")
    print(f"玩家角色 1级轮转中位 {l1_rotation_median:.2f} / 2级轮转中位 {l2_rotation_median:.2f}")


if __name__ == "__main__":
    main()
