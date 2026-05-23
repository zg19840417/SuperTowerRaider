import csv
import json
import math
import random
import sys
from collections import defaultdict
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / "Assets" / "Resources" / "GameData" / "MVP"
DEFAULT_OUTPUT_DIR = Path(r"D:\77-myProject\audit_outputs")

QUALITY_WEIGHT = {
    "R": 1.00,
    "SR": 1.08,
    "SSR": 1.17,
    "UR": 1.28,
    "LE": 1.40,
    "SP": 1.17,
}

ELEMENT_ADVANTAGE = {
    "Water": "Fire",
    "Fire": "Wind",
    "Wind": "Water",
    "Light": "Dark",
    "Dark": "Light",
}


def load_json(name):
    with (DATA / name).open("r", encoding="utf-8-sig") as f:
        return json.load(f)


def parse_list(value):
    if not value:
        return []
    return [item.strip() for item in str(value).split(",") if item.strip()]


def parse_effect_ids(value):
    result = []
    for part in parse_list(value):
        effect_id, chance = part, 100.0
        if "@" in part:
            effect_id, raw_chance = part.split("@", 1)
            try:
                chance = float(raw_chance)
            except ValueError:
                chance = 100.0
        result.append((effect_id.strip(), max(0.0, min(100.0, chance))))
    return result


def target_count(target_type):
    if target_type in ("AllEnemy", "AllAlly"):
        return 5
    return 1


def cooldown_factor(skill):
    cooldown = skill.get("CooldownLevel3") or skill.get("Cooldown") or 0
    cooldown = max(0, int(cooldown))
    if cooldown <= 0:
        return 1.0
    return 1.0 / (1.0 + cooldown * 0.42)


def mechanic_params(params):
    result = {}
    for part in parse_list(str(params).replace(";", ",")):
        if "=" not in part:
            continue
        key, value = part.split("=", 1)
        result[key.strip()] = value.strip()
    return result


def value_float(raw, default=0.0):
    if raw is None:
        return default
    try:
        text = str(raw).strip().rstrip("%")
        value = float(text)
        return value / 100.0 if str(raw).strip().endswith("%") else value
    except ValueError:
        return default


def skill_power(skill):
    return float(skill.get("PowerLevel3") or skill.get("PowerLevel2") or skill.get("Power") or 0.0)


def skill_value(skill, effects, stats):
    tags = set(parse_list(skill.get("Tags")))
    mechanics = set(parse_list(skill.get("Mechanics")))
    params = mechanic_params(skill.get("MechanicParams", ""))
    stype = skill.get("SkillType", "")
    target = skill.get("TargetType", "")
    count = target_count(target)
    cd = cooldown_factor(skill)
    power = skill_power(skill)

    atk = stats["atk"]
    hp = stats["hp"]
    spd = stats["spd"]
    crit_rate = min(1.0, max(0.0, stats["crit_rate"] / 100.0))
    crit_damage = max(1.0, stats["crit_damage"] / 100.0)
    expected_crit = 1.0 + crit_rate * (crit_damage - 1.0)

    damage = 0.0
    healing = 0.0
    control = 0.0
    support = 0.0
    survival = 0.0
    pressure = 0.0

    if stype == "Damage" or "Damage" in tags or power > 0:
        source = skill.get("PowerSource", "Attack")
        base = hp if source in ("SelfMaxHp", "TargetMaxHp") else atk
        damage = base * power * expected_crit * count * cd
        if "SpeedScalingDamage" in mechanics:
            damage *= 1.0 + max(0, spd - 100) * 0.004
        if "TargetMaxHpDamage" in mechanics:
            damage += hp * value_float(params.get("target_max_hp"), 0.035) * count * cd
        if "SelfMaxHpDamage" in mechanics:
            damage += hp * value_float(params.get("self_max_hp"), 0.035) * count * cd
        if "MissingHpDamage" in mechanics or "TargetMissingHpDamage" in mechanics:
            damage *= 1.12
        if "DebuffBonusDamage" in mechanics:
            damage *= 1.18
        if "GuaranteedCrit" in mechanics:
            damage *= max(1.0, crit_damage / expected_crit)
        if "IgnoreDefense" in mechanics or "ChanceIgnoreDefense" in mechanics:
            damage *= 1.45 if "IgnoreDefense" in mechanics else 1.18
        if "IgnoreDamageReduction" in mechanics:
            damage *= 1.18
        if "MultiHitIndependent" in mechanics:
            damage *= 1.10
        if "KillExtraTurn" in mechanics:
            pressure += 0.16 * cd
        if "LifestealDamage" in mechanics:
            survival += damage * 0.16

    if stype == "Heal" or "Heal" in tags:
        source = skill.get("PowerSource", "Attack")
        base = hp if source in ("TargetMaxHp", "SelfMaxHp") else atk
        healing += base * max(power, 0.20) * target_count(target) * cd
    if stype in ("Buff", "Effect") or target in ("AllAlly", "Self", "SingleAlly"):
        support += 0.04 * count * cd

    for effect_id, chance in parse_effect_ids(skill.get("EffectIds")):
        effect = effects.get(effect_id)
        if not effect:
            continue
        chance_factor = chance / 100.0
        effect_type = effect.get("EffectType", "")
        effect_kind = effect.get("EffectKind", "")
        value = abs(float(effect.get("Value") or 0.0))
        duration = max(1.0, float(skill.get("Duration") or effect.get("Duration") or 1.0))
        weight = chance_factor * duration * count * cd
        if effect_type in ("Stun", "SkillBlock"):
            control += 1.00 * weight
        elif effect_type in ("ActionGaugePercent",):
            amount = value if value > 1 else value * 100
            if amount < 0 or "down" in effect_id:
                control += min(1.0, abs(amount) / 100.0) * 0.75 * weight
            else:
                support += min(1.0, abs(amount) / 100.0) * 0.55 * weight
        elif effect_type in ("SpdPercent",):
            if effect_kind == "Debuff":
                control += 0.35 * weight
            else:
                support += 0.35 * weight
        elif effect_type in ("AtkPercent", "CritRate"):
            support += 0.30 * weight
        elif effect_type in ("FinalDamageTakenPercent", "NoCrit", "HealBlock", "BuffBlock"):
            control += 0.30 * weight
        elif effect_type in ("PoisonPercent",):
            pressure += 0.18 * weight
        elif effect_type in ("Cleanse", "ReduceCooldown", "TeamUp", "DispelBuff"):
            support += 0.35 * weight
        elif effect_type in ("ShieldHp", "Endure", "Invincible", "Immunity", "Guard", "RegenPercent", "CounterState"):
            survival += hp * max(value, 0.08) * weight

    if stype.startswith("Passive"):
        support += 0.14
        survival += hp * 0.025
        if any(token in stype for token in ("Counter", "Lifesteal", "Reflect", "Block")):
            pressure += 0.20
        if any(token in stype for token in ("Heal", "Vero", "Darion", "Mists")):
            support += 0.20
            survival += hp * 0.035

    return {
        "damage": damage,
        "healing": healing,
        "control": control,
        "support": support,
        "survival": survival,
        "pressure": pressure,
    }


def apply_recommended_ssr_inscriptions(model, stats):
    recommended = parse_list(model.get("RecommendedInscriptionStats"))
    result = dict(stats)
    for stat in recommended[:3]:
        # Six SSR slots, each with main + two sub stats. This approximates the
        # audit profile used by the Unity-side character battle audit.
        stacks = 6
        value = 0.096 * stacks
        if stat == "HpPercent":
            result["hp"] *= 1.0 + value
        elif stat == "AtkPercent":
            result["atk"] *= 1.0 + value
        elif stat == "SpdFlat":
            result["spd"] += 10 * stacks
        elif stat == "CritRate":
            result["crit_rate"] += 9.6 * stacks
        elif stat == "CritDamage":
            result["crit_damage"] += 9.6 * stacks
        elif stat == "Accuracy":
            result["accuracy"] += 9.6 * stacks
        elif stat == "Resistance":
            result["resistance"] += 9.6 * stacks
    if model.get("Profession") == "Attack":
        result["crit_rate"] += 15
    elif model.get("Profession") == "Support":
        result["accuracy"] += 15
    result["crit_rate"] = min(result["crit_rate"], 100)
    result["accuracy"] = min(result["accuracy"], 100)
    result["resistance"] = min(result["resistance"], 100)
    return result


def build_character_rows():
    models = [m for m in load_json("character_model.json") if m.get("Enabled") and m.get("PlayerObtainable") and not m.get("IsMonster")]
    aptitudes = {a["Id"]: a for a in load_json("character_aptitude_range.json")}
    skills = {s["Id"]: s for s in load_json("skill.json") if s.get("Enabled")}
    effects = {e["Id"]: e for e in load_json("skill_effect.json") if e.get("Enabled")}
    rows = []
    for model in models:
        apt = aptitudes.get(model.get("AptitudeRangeId"))
        if not apt:
            continue
        base = {
            "hp": float(apt["HpAptMax"]),
            "atk": float(apt["AtkAptMax"]),
            "spd": float(apt["SpdAptMax"]),
            "crit_rate": float(apt.get("CritRateAptMax") or 0),
            "crit_damage": float(apt.get("CritDamageAptMax") or 130),
            "accuracy": float(apt.get("AccuracyAptMax") or 0),
            "resistance": float(apt.get("ResistanceAptMax") or 0),
        }
        stats = apply_recommended_ssr_inscriptions(model, base)
        skill_totals = defaultdict(float)
        for skill_id in parse_list(model.get("GuaranteedSkillIds") or model.get("TemplateSkillIds")):
            skill = skills.get(skill_id)
            if not skill:
                continue
            values = skill_value(skill, effects, stats)
            for key, value in values.items():
                skill_totals[key] += value

        speed_factor = 0.75 + stats["spd"] / 240.0
        durability = stats["hp"] * (1.0 + max(0, stats["resistance"] - 15) * 0.003)
        if model.get("Profession") == "Defense":
            durability *= 1.18
            skill_totals["survival"] += stats["hp"] * 0.05
        role_quality = QUALITY_WEIGHT.get(model.get("QualityId"), 1.0)
        burst = skill_totals["damage"] * speed_factor * role_quality
        sustain = (skill_totals["healing"] + skill_totals["survival"]) * speed_factor
        control = skill_totals["control"] * (1.0 + stats["accuracy"] * 0.006) * speed_factor
        support = skill_totals["support"] * speed_factor
        pressure = skill_totals["pressure"] * speed_factor

        offense = burst + control * 18000 + pressure * 22000 + support * 12000
        defense = durability + sustain + control * 11000 + support * 18000
        overall = offense * 0.58 + defense * 0.42
        rows.append({
            "character_id": model["Id"],
            "element": model.get("Element", ""),
            "profession": model.get("Profession", ""),
            "quality": model.get("QualityId", ""),
            "recommended": model.get("RecommendedInscriptionStats", ""),
            "hp": round(stats["hp"]),
            "atk": round(stats["atk"]),
            "spd": round(stats["spd"], 1),
            "crit_rate": round(stats["crit_rate"], 1),
            "crit_damage": round(stats["crit_damage"], 1),
            "accuracy": round(stats["accuracy"], 1),
            "resistance": round(stats["resistance"], 1),
            "burst_score": burst,
            "sustain_score": sustain,
            "control_score": control,
            "support_score": support,
            "durability_score": durability,
            "pressure_score": pressure,
            "offense_score": offense,
            "defense_score": defense,
            "overall_score": overall,
        })
    return rows


def element_factor(attacker, defender):
    if ELEMENT_ADVANTAGE.get(attacker["element"]) == defender["element"]:
        return 1.08
    if ELEMENT_ADVANTAGE.get(defender["element"]) == attacker["element"]:
        return 0.92
    return 1.0


def select_team(pool, mode, rng):
    def score(row):
        jitter = rng.uniform(0.94, 1.06)
        if mode == "burst":
            return (row["offense_score"] * 0.85 + row["control_score"] * 22000) * jitter
        if mode == "control":
            return (row["control_score"] * 50000 + row["support_score"] * 18000 + row["offense_score"] * 0.35) * jitter
        if mode == "sustain":
            return (row["defense_score"] * 0.75 + row["sustain_score"] * 0.45 + row["support_score"] * 22000) * jitter
        if mode == "bruiser":
            return (row["overall_score"] + row["durability_score"] * 0.25) * jitter
        return row["overall_score"] * jitter

    sorted_rows = sorted(pool, key=score, reverse=True)
    team = []
    professions = defaultdict(int)
    elements = defaultdict(int)
    for row in sorted_rows:
        if row in team:
            continue
        if professions[row["profession"]] >= 3:
            continue
        if elements[row["element"]] >= 3:
            continue
        team.append(row)
        professions[row["profession"]] += 1
        elements[row["element"]] += 1
        if len(team) == 5:
            return team
    return sorted_rows[:5]


def team_strength(team, opponent):
    offense = sum(r["offense_score"] for r in team)
    defense = sum(r["defense_score"] for r in team)
    control = sum(r["control_score"] for r in team) * 42000
    support = sum(r["support_score"] for r in team) * 22000
    speed = sum(r["spd"] for r in team) / max(1, len(team))
    element = 1.0
    for a in team:
        element += sum(element_factor(a, d) - 1.0 for d in opponent) / 25.0
    return (offense * 0.58 + defense * 0.32 + control * 0.07 + support * 0.03) * element * (0.85 + speed / 420.0)


def run_matchups(rows, sample_count, seed):
    rng = random.Random(seed)
    modes = ["burst", "control", "sustain", "bruiser", "balanced"]
    top_pool = sorted(rows, key=lambda r: r["overall_score"], reverse=True)[:140]
    all_pool = list(rows)
    stats = {r["character_id"]: {
        "appearances": 0,
        "wins": 0,
        "losses": 0,
        "attack_appearances": 0,
        "defense_appearances": 0,
        "weighted_margin": 0.0,
    } for r in rows}
    match_rows = []
    for index in range(sample_count):
        attack_mode = modes[index % len(modes)]
        defense_mode = modes[(index * 2 + 1) % len(modes)]
        attack_team = select_team(top_pool if index % 3 else all_pool, attack_mode, rng)
        defense_team = select_team(top_pool if index % 4 else all_pool, defense_mode, rng)
        attack_strength = team_strength(attack_team, defense_team)
        defense_strength = team_strength(defense_team, attack_team) * 1.04
        attack_win = attack_strength >= defense_strength
        margin = (attack_strength - defense_strength) / max(1.0, (attack_strength + defense_strength) * 0.5)
        winners = attack_team if attack_win else defense_team
        losers = defense_team if attack_win else attack_team
        for row in attack_team:
            item = stats[row["character_id"]]
            item["appearances"] += 1
            item["attack_appearances"] += 1
            item["wins" if attack_win else "losses"] += 1
            item["weighted_margin"] += margin
        for row in defense_team:
            item = stats[row["character_id"]]
            item["appearances"] += 1
            item["defense_appearances"] += 1
            item["wins" if not attack_win else "losses"] += 1
            item["weighted_margin"] -= margin
        if index < 500:
            match_rows.append({
                "match_index": index,
                "attack_mode": attack_mode,
                "defense_mode": defense_mode,
                "attack_win": attack_win,
                "margin": margin,
                "attack_team": "|".join(r["character_id"] for r in attack_team),
                "defense_team": "|".join(r["character_id"] for r in defense_team),
            })
    return stats, match_rows


def build_focus_team(rows, focus, mode, rng):
    used = {focus["character_id"]}
    team = [focus]
    same_element = [r for r in rows if r["character_id"] not in used and r["element"] == focus["element"]]
    all_rows = [r for r in rows if r["character_id"] not in used]

    def add_best(candidates, score_fn, limit=1):
        nonlocal team
        added = 0
        for row in sorted(candidates, key=lambda r: score_fn(r) * rng.uniform(0.985, 1.015), reverse=True):
            if row["character_id"] in used:
                continue
            if sum(1 for item in team if item["profession"] == row["profession"]) >= 3:
                continue
            team.append(row)
            used.add(row["character_id"])
            added += 1
            if added >= limit or len(team) >= 5:
                return

    add_best(same_element, lambda r: r["defense_score"] if r["profession"] == "Defense" else 0)
    add_best(same_element, lambda r: r["support_score"] * 25000 + r["control_score"] * 18000 if r["profession"] == "Support" else 0)
    add_best(all_rows, lambda r: r["offense_score"] if r["profession"] == "Attack" else 0)

    if mode == "burst":
        add_best(all_rows, lambda r: r["offense_score"], 5)
    elif mode == "control":
        add_best(all_rows, lambda r: r["control_score"] * 50000 + r["support_score"] * 12000, 5)
    elif mode == "sustain":
        add_best(all_rows, lambda r: r["defense_score"] + r["sustain_score"], 5)
    else:
        add_best(all_rows, lambda r: r["overall_score"], 5)

    return team[:5]


def build_archetype_teams(rows, rng):
    modes = ["burst", "control", "sustain", "bruiser", "balanced"]
    teams = []
    for mode in modes:
        for _ in range(5):
            teams.append((mode, select_team(rows, mode, rng)))
    for element in ["Water", "Fire", "Wind", "Light", "Dark"]:
        element_rows = [r for r in rows if r["element"] == element]
        if len(element_rows) >= 5:
            teams.append(("pure_" + element.lower(), select_team(element_rows, "balanced", rng)))
    return teams


def run_focus_audit(rows, seed):
    rng = random.Random(seed)
    top_pool = sorted(rows, key=lambda r: r["overall_score"], reverse=True)[:160]
    attack_defenses = build_archetype_teams(top_pool, rng)
    defense_attacks = build_archetype_teams(top_pool, rng)
    focus_rows = []
    modes = ["balanced", "burst", "control", "sustain"]

    for focus in rows:
        attack_wins = 0
        attack_total = 0
        attack_margin = 0.0
        defense_holds = 0
        defense_total = 0
        defense_margin = 0.0
        best_contribution = 0.0
        team_samples = []

        for mode in modes:
            attack_team = build_focus_team(top_pool, focus, mode, rng)
            if len(team_samples) < 2:
                team_samples.append("|".join(r["character_id"] for r in attack_team))
            focus_strength = max(1.0, focus["overall_score"])
            team_total = max(1.0, sum(r["overall_score"] for r in attack_team))
            best_contribution = max(best_contribution, focus_strength / team_total)
            for defense_mode, defense_team in attack_defenses:
                attack_strength = team_strength(attack_team, defense_team)
                defense_strength = team_strength(defense_team, attack_team) * 1.04
                margin = (attack_strength - defense_strength) / max(1.0, (attack_strength + defense_strength) * 0.5)
                attack_total += 1
                attack_margin += margin
                if attack_strength >= defense_strength:
                    attack_wins += 1

            defense_team = build_focus_team(top_pool, focus, mode, rng)
            for attack_mode, enemy_attack in defense_attacks:
                enemy_strength = team_strength(enemy_attack, defense_team)
                defense_strength = team_strength(defense_team, enemy_attack) * 1.04
                margin = (defense_strength - enemy_strength) / max(1.0, (enemy_strength + defense_strength) * 0.5)
                defense_total += 1
                defense_margin += margin
                if defense_strength >= enemy_strength:
                    defense_holds += 1

        attack_win_rate = attack_wins / max(1, attack_total)
        defense_hold_rate = defense_holds / max(1, defense_total)
        avg_attack_margin = attack_margin / max(1, attack_total)
        avg_defense_margin = defense_margin / max(1, defense_total)
        focus_rows.append({
            "character_id": focus["character_id"],
            "focus_attack_win_rate": attack_win_rate,
            "focus_defense_hold_rate": defense_hold_rate,
            "focus_avg_attack_margin": avg_attack_margin,
            "focus_avg_defense_margin": avg_defense_margin,
            "focus_best_team_contribution": best_contribution,
            "focus_team_sample": " || ".join(team_samples),
        })
    return {row["character_id"]: row for row in focus_rows}


def percentile(sorted_values, value):
    if not sorted_values:
        return 0.0
    below = sum(1 for item in sorted_values if item <= value)
    return below / len(sorted_values)


def write_csv(path, rows, fields):
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", encoding="utf-8-sig", newline="") as f:
        writer = csv.DictWriter(f, fieldnames=fields)
        writer.writeheader()
        for row in rows:
            writer.writerow({field: row.get(field, "") for field in fields})


def main():
    output_dir = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT_OUTPUT_DIR
    sample_count = int(sys.argv[2]) if len(sys.argv) > 2 else 3000
    rows = build_character_rows()
    matchup_stats, match_rows = run_matchups(rows, sample_count, 20260517)
    focus_stats = run_focus_audit(rows, 20260518)

    overall_values = sorted(r["overall_score"] for r in rows)
    offense_values = sorted(r["offense_score"] for r in rows)
    defense_values = sorted(r["defense_score"] for r in rows)
    enriched = []
    for row in rows:
        stat = matchup_stats[row["character_id"]]
        appearances = stat["appearances"]
        win_rate = stat["wins"] / appearances if appearances else 0.0
        pick_rate = appearances / max(1, sample_count * 10)
        focus = focus_stats[row["character_id"]]
        focus_index = (
            focus["focus_attack_win_rate"] * 32
            + focus["focus_defense_hold_rate"] * 28
            + max(-0.30, min(0.30, focus["focus_avg_attack_margin"])) * 35
            + max(-0.30, min(0.30, focus["focus_avg_defense_margin"])) * 25
            + min(1.0, focus["focus_best_team_contribution"] / 0.24) * 15
        )
        pvp_index = (
            percentile(overall_values, row["overall_score"]) * 25
            + percentile(offense_values, row["offense_score"]) * 12
            + percentile(defense_values, row["defense_score"]) * 10
            + focus_index * 0.48
            + win_rate * 5
            + min(1.0, pick_rate / 0.06) * 3
        )
        flags = []
        if pvp_index >= 88:
            flags.append("overpowered_candidate")
        if pvp_index <= 18:
            flags.append("weak_candidate")
        if row["offense_score"] > row["defense_score"] * 2.2:
            flags.append("burst_skew")
        if row["defense_score"] > row["offense_score"] * 2.2:
            flags.append("defense_skew")
        if row["control_score"] >= 1.5:
            flags.append("control_pressure")
        enriched.append({
            **row,
            **stat,
            "win_rate": win_rate,
            "pick_rate": pick_rate,
            "avg_margin": stat["weighted_margin"] / appearances if appearances else 0.0,
            "pvp_index": pvp_index,
            **focus,
            "flags": "|".join(flags),
        })

    fields = [
        "character_id", "element", "profession", "quality", "recommended",
        "hp", "atk", "spd", "crit_rate", "crit_damage", "accuracy", "resistance",
        "burst_score", "sustain_score", "control_score", "support_score",
        "durability_score", "pressure_score", "offense_score", "defense_score",
        "overall_score", "appearances", "wins", "losses", "attack_appearances",
        "defense_appearances", "win_rate", "pick_rate", "avg_margin",
        "focus_attack_win_rate", "focus_defense_hold_rate",
        "focus_avg_attack_margin", "focus_avg_defense_margin",
        "focus_best_team_contribution", "pvp_index", "flags", "focus_team_sample",
    ]
    for row in enriched:
        for key in fields:
            if isinstance(row.get(key), float):
                row[key] = round(row[key], 6)

    write_csv(output_dir / "pvp_offline_character_scores.csv", sorted(enriched, key=lambda r: r["pvp_index"], reverse=True), fields)
    write_csv(output_dir / "pvp_offline_overpowered_candidates.csv", sorted(enriched, key=lambda r: r["pvp_index"], reverse=True)[:40], fields)
    write_csv(output_dir / "pvp_offline_weak_candidates.csv", sorted(enriched, key=lambda r: r["pvp_index"])[:40], fields)
    write_csv(output_dir / "pvp_offline_match_samples.csv", match_rows, ["match_index", "attack_mode", "defense_mode", "attack_win", "margin", "attack_team", "defense_team"])

    print(f"characters={len(enriched)} matchups={sample_count}")
    print(output_dir / "pvp_offline_character_scores.csv")
    print("top")
    for row in sorted(enriched, key=lambda r: r["pvp_index"], reverse=True)[:15]:
        print(row["character_id"], row["quality"], row["profession"], row["element"], f"idx={row['pvp_index']}", f"wr={row['win_rate']}", row["flags"])
    print("bottom")
    for row in sorted(enriched, key=lambda r: r["pvp_index"])[:15]:
        print(row["character_id"], row["quality"], row["profession"], row["element"], f"idx={row['pvp_index']}", f"wr={row['win_rate']}", row["flags"])


if __name__ == "__main__":
    raise SystemExit(main())
