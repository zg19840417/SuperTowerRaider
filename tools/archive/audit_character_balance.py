from __future__ import annotations

import argparse
import csv
import json
import math
from collections import Counter, defaultdict
from dataclasses import dataclass
from pathlib import Path


DATA_DIR = Path("Assets/Resources/GameData/MVP")
QUALITY_RANK = {"R": 1, "SR": 2, "SSR": 3, "UR": 4, "LE": 5, "SP": 3}
MILESTONE_LEVELS = [1, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60]
TEAM_TAGS = [
    "damage",
    "burst",
    "tank",
    "heal",
    "buff",
    "debuff",
    "control",
    "gauge",
    "speed",
    "cleanse",
    "dot",
    "survive",
]


@dataclass
class CharacterScore:
    model_id: str
    level: int
    quality: str
    profession: str
    element: str
    combat: float
    synergy: float
    total: float
    tags: Counter
    recommended_stats: tuple[str, ...]
    top_teammates: list[str]
    combat_z: float = 0.0
    synergy_z: float = 0.0


def load_table(name: str):
    with (DATA_DIR / f"{name}.json").open("r", encoding="utf-8-sig") as handle:
        return json.load(handle)


def skill_levels_for_character_level(level: int) -> list[int]:
    return [
        3 if level >= 50 else 2 if level >= 20 else 1,
        3 if level >= 60 else 2 if level >= 30 else 1,
        2 if level >= 40 else 1 if level >= 10 else 0,
    ]


def unlocked_slots(level: int) -> int:
    return sum(1 for gate in (5, 15, 25, 35, 45, 55) if level >= gate)


def level_value(row: dict, prefix: str, level: int) -> float:
    if level >= 3:
        return float(row.get(f"{prefix}Level3") or row.get(f"{prefix}Level2") or row.get(f"{prefix}Level1") or row.get(prefix) or 0)
    if level == 2:
        return float(row.get(f"{prefix}Level2") or row.get(f"{prefix}Level1") or row.get(prefix) or 0)
    return float(row.get(f"{prefix}Level1") or row.get(prefix) or 0)


def effect_chance(raw: str) -> tuple[str, float]:
    token = raw.strip()
    if token.startswith("self:"):
        token = token[len("self:") :]
    if "@" in token:
        effect_id, chance = token.split("@", 1)
        return effect_id, max(0.0, min(1.0, float(chance) / 100.0))
    return token, 1.0


def target_multiplier(target_type: str) -> float:
    return {
        "SingleEnemy": 1.0,
        "AllEnemy": 2.5,
        "FrontRowEnemy": 1.6,
        "LowestHpAlly2": 1.7,
        "LowestHpAlly3": 2.1,
        "AllAlly": 2.4,
    }.get(target_type, 1.0)


def cooldown_multiplier(cooldown: float) -> float:
    if cooldown <= 0:
        return 1.0
    return 1.0 / (1.0 + cooldown * 0.55)


def inscription_bonus_for_level(level: int) -> float:
    slots = unlocked_slots(level)
    if slots <= 0:
        return 0.0
    # Same-strength inscriptions for everyone. Later slots represent stronger set/stat availability.
    per_slot = 0.075 if level < 25 else 0.09 if level < 45 else 0.11
    return slots * per_slot


def stat_at_level(init: dict, level: int, stat: str) -> float:
    if stat == "Hp":
        base = float(init["HpMax"])
    elif stat == "Atk":
        base = float(init["AtkMax"])
    else:
        return float(init[f"{stat}Max"])
    return base * math.pow(1.1, max(0, level - 1))


def base_combat_score(model: dict, init: dict, level: int, recommended_stats: tuple[str, ...]) -> float:
    hp = stat_at_level(init, level, "Hp")
    atk = stat_at_level(init, level, "Atk")
    spd = stat_at_level(init, level, "Spd")
    crit_rate = float(init["CritRateMax"]) + (15 if model["Profession"] == "Attack" else 0)
    crit_damage = float(init["CritDamageMax"])
    accuracy = float(init["AccuracyMax"]) + (15 if model["Profession"] == "Support" else 0)
    resistance = float(init["ResistanceMax"])
    inscription_bonus = inscription_bonus_for_level(level)
    if "HpPercent" in recommended_stats or "HpFlat" in recommended_stats:
        hp *= 1.0 + inscription_bonus
    if "AtkPercent" in recommended_stats or "AtkFlat" in recommended_stats:
        atk *= 1.0 + inscription_bonus
    if "SpdFlat" in recommended_stats:
        spd *= 1.0 + inscription_bonus * 0.45
    if "CritRate" in recommended_stats:
        crit_rate += inscription_bonus * 100 * 0.45
    if "CritDamage" in recommended_stats:
        crit_damage += inscription_bonus * 100 * 0.9
    if "Accuracy" in recommended_stats:
        accuracy += inscription_bonus * 100 * 0.75
    if "Resistance" in recommended_stats:
        resistance += inscription_bonus * 100 * 0.75
    crit_factor = 1.0 + min(1.0, crit_rate / 100.0) * max(0.0, crit_damage / 100.0 - 1.0)
    utility_factor = 1.0 + min(0.35, accuracy / 300.0) + min(0.25, resistance / 400.0)
    defense_factor = 1.0 + (0.15 if model["Profession"] == "Defense" else 0.0)
    return math.sqrt(hp * atk) * (0.75 + spd / 400.0) * crit_factor * utility_factor * defense_factor


def skill_score_and_tags(skill: dict, effects: dict[str, dict], level: int) -> tuple[float, Counter]:
    if level <= 0:
        return 0.0, Counter()
    tags = Counter()
    score = 0.0
    category = skill["SkillCategory"]
    skill_type = skill["SkillType"]
    power = level_value(skill, "Power", min(3, level))
    cooldown = level_value(skill, "Cooldown", min(3, level))
    target_mult = target_multiplier(skill["TargetType"])
    uptime = cooldown_multiplier(cooldown)
    release = max(0.0, min(1.0, float(skill.get("ReleaseChance") or 100) / 100.0))
    if category == "Passive":
        uptime = 1.0
        release = 1.0
        tags["survive" if "Passive" in skill_type else "buff"] += 1
    if "Heal" in skill_type or skill.get("PowerSource") == "TargetMaxHp":
        tags["heal"] += 1
        score += abs(power) * 120 * target_mult * uptime * release
    elif "Damage" in skill_type or skill.get("PowerSource") == "Attack":
        tags["damage"] += 1
        score += abs(power) * 100 * target_mult * uptime * release
    else:
        score += abs(power) * 70 * target_mult * uptime * release

    raw_tags = {x.strip() for x in str(skill.get("Tags") or "").split(",") if x.strip()}
    mechanics = str(skill.get("Mechanics") or "")
    if "Gauge" in raw_tags or "Gauge" in mechanics:
        tags["gauge"] += 1
        score += 30 * target_mult * uptime
    if "Dot" in raw_tags or "Poison" in mechanics:
        tags["dot"] += 1
        score += 18 * target_mult * uptime
    if "SpeedScalingDamage" in mechanics:
        tags["speed"] += 1
        score += 25 * uptime
    if "IgnoreDefense" in mechanics or "GuaranteedCrit" in mechanics:
        tags["burst"] += 1
        score += 35 * uptime
    if "LifeSteal" in mechanics:
        tags["survive"] += 1
        score += 25 * uptime

    for raw in [x for x in str(skill.get("EffectIds") or "").split(",") if x.strip()]:
        effect_id, chance = effect_chance(raw)
        effect = effects.get(effect_id)
        if not effect:
            continue
        kind = effect["EffectKind"]
        effect_type = effect["EffectType"]
        value = abs(float(effect.get("Value") or 0))
        effect_ev = (18 + value * 55) * target_mult * uptime * chance
        if kind == "Buff":
            tags["buff"] += 1
        if kind == "Debuff":
            tags["debuff"] += 1
        if effect_type in {"Stun", "SkillBlock", "HealBlock"}:
            tags["control"] += 1
            effect_ev += 35 * target_mult * uptime * chance
        if effect_type in {"ActionGaugePercent"}:
            tags["gauge"] += 1
        if effect_type in {"Cleanse"}:
            tags["cleanse"] += 1
            effect_ev += 30 * target_mult * uptime * chance
        if effect_type in {"RegenPercent"}:
            tags["heal"] += 1
        if effect_type in {"FinalDamageTakenPercent"} and float(effect.get("Value") or 0) < 0:
            tags["survive"] += 1
        score += effect_ev
    return score, tags


def character_score(model: dict, init: dict, skills: dict[str, dict], effects: dict[str, dict], level: int) -> tuple[float, Counter]:
    recommended = tuple(x.strip() for x in str(model.get("RecommendedInscriptionStats") or "").split(",") if x.strip())
    score = base_combat_score(model, init, level, recommended)
    tags = Counter()
    skill_levels = skill_levels_for_character_level(level)
    for index, skill_id in enumerate([x.strip() for x in model["TemplateSkillIds"].split(",") if x.strip()]):
        skill = skills.get(skill_id)
        if not skill:
            continue
        skill_score, skill_tags = skill_score_and_tags(skill, effects, skill_levels[index] if index < len(skill_levels) else 0)
        score += skill_score * 12
        tags.update(skill_tags)
    if model["Profession"] == "Defense":
        tags["tank"] += 2
    if model["Profession"] == "Attack":
        tags["damage"] += 1
    if model["Profession"] == "Support":
        tags["buff"] += 1
    return score, tags


def complement_score(a: tuple[dict, float, Counter], b: tuple[dict, float, Counter]) -> float:
    model_a, combat_a, tags_a = a
    model_b, combat_b, tags_b = b
    score = 0.0
    if model_a["Element"] != model_b["Element"]:
        score += 8
    if model_a["Profession"] != model_b["Profession"]:
        score += 10
    combined = tags_a + tags_b
    coverage = sum(1 for tag in TEAM_TAGS if combined[tag] > 0)
    score += coverage * 4
    if tags_a["damage"] and (tags_b["buff"] or tags_b["debuff"] or tags_b["control"]):
        score += 12
    if tags_a["tank"] and (tags_b["heal"] or tags_b["cleanse"] or tags_b["buff"]):
        score += 10
    if tags_a["speed"] and (tags_b["control"] or tags_b["burst"]):
        score += 8
    score += min(20.0, combat_b / max(1.0, combat_a) * 6)
    return score


def normalize(values: list[float], value: float) -> float:
    if not values:
        return 0.0
    mean = sum(values) / len(values)
    variance = sum((x - mean) ** 2 for x in values) / max(1, len(values))
    std = math.sqrt(variance)
    if std <= 0.0001:
        return 0.0
    return (value - mean) / std


def audit(levels: list[int], include_non_obtainable: bool) -> list[CharacterScore]:
    models = [
        row for row in load_table("character_model")
        if row.get("Enabled") and not row.get("IsMonster") and (include_non_obtainable or row.get("PlayerObtainable"))
    ]
    init = {row["Id"]: row for row in load_table("character_init_range")}
    skills = {row["Id"]: row for row in load_table("skill") if row.get("Enabled")}
    effects = {row["Id"]: row for row in load_table("skill_effect") if row.get("Enabled")}
    all_scores: list[CharacterScore] = []
    for level in levels:
        raw: list[tuple[dict, float, Counter]] = []
        for model in models:
            init_row = init[model["InitRangeId"]]
            combat, tags = character_score(model, init_row, skills, effects, level)
            raw.append((model, combat, tags))
        for model, combat, tags in raw:
            partners = sorted(
                [item for item in raw if item[0]["Id"] != model["Id"]],
                key=lambda item: complement_score((model, combat, tags), item),
                reverse=True,
            )[:4]
            synergy = sum(complement_score((model, combat, tags), item) for item in partners) / max(1, len(partners))
            recommended = tuple(x.strip() for x in str(model.get("RecommendedInscriptionStats") or "").split(",") if x.strip())
            all_scores.append(CharacterScore(
                model_id=model["Id"],
                level=level,
                quality=model["QualityId"],
                profession=model["Profession"],
                element=model["Element"],
                combat=combat,
                synergy=synergy,
                total=combat * 0.75 + synergy * 220,
                tags=tags,
                recommended_stats=recommended,
                top_teammates=[item[0]["Id"] for item in partners],
            ))
    return all_scores


def print_findings(scores: list[CharacterScore], outliers: int) -> None:
    by_level_quality_profession = defaultdict(list)
    for score in scores:
        by_level_quality_profession[(score.level, score.quality, score.profession)].append(score)

    persistent = defaultdict(lambda: {"combat_high": 0, "combat_low": 0, "synergy_high": 0, "synergy_low": 0})
    for key, group in sorted(by_level_quality_profession.items()):
        combat_values = [x.combat for x in group]
        synergy_values = [x.synergy for x in group]
        for score in group:
            combat_z = normalize(combat_values, score.combat)
            synergy_z = normalize(synergy_values, score.synergy)
            score.combat_z = combat_z
            score.synergy_z = synergy_z
            if combat_z >= 1.8:
                persistent[score.model_id]["combat_high"] += 1
            if combat_z <= -1.8:
                persistent[score.model_id]["combat_low"] += 1
            if synergy_z >= 1.8:
                persistent[score.model_id]["synergy_high"] += 1
            if synergy_z <= -1.8:
                persistent[score.model_id]["synergy_low"] += 1

    print("[persistent_outliers]")
    ranked = sorted(
        persistent.items(),
        key=lambda item: sum(item[1].values()),
        reverse=True,
    )[:30]
    for model_id, counts in ranked:
        if sum(counts.values()) <= 0:
            continue
        print(f"{model_id}: {dict(counts)}")

    print("[cohort_outliers]")
    for level in MILESTONE_LEVELS:
        level_outliers = [
            score for score in scores
            if score.level == level and (
                abs(score.combat_z) >= 1.8 or abs(score.synergy_z) >= 1.8
            )
        ]
        if not level_outliers:
            continue
        level_outliers = sorted(
            level_outliers,
            key=lambda score: max(abs(score.combat_z), abs(score.synergy_z)),
            reverse=True,
        )[: outliers * 4]
        print(f"level {level}")
        for score in level_outliers:
            flags = []
            if score.combat_z >= 1.8:
                flags.append(f"combat_high z={score.combat_z:.1f}")
            if score.combat_z <= -1.8:
                flags.append(f"combat_low z={score.combat_z:.1f}")
            if score.synergy_z >= 1.8:
                flags.append(f"synergy_high z={score.synergy_z:.1f}")
            if score.synergy_z <= -1.8:
                flags.append(f"synergy_low z={score.synergy_z:.1f}")
            print(
                "  "
                + f"{score.model_id}({score.quality}/{score.profession}/{score.element}) "
                + ", ".join(flags)
                + f" teammates={','.join(score.top_teammates[:3])}"
            )

    print("[milestone_extremes]")
    for level in MILESTONE_LEVELS:
        level_scores = [x for x in scores if x.level == level]
        combat_sorted = sorted(level_scores, key=lambda x: x.combat, reverse=True)
        synergy_sorted = sorted(level_scores, key=lambda x: x.synergy, reverse=True)
        print(f"level {level}")
        print("  combat_high: " + ", ".join(f"{x.model_id}({x.quality}/{x.profession}:{x.combat:.0f})" for x in combat_sorted[:outliers]))
        print("  combat_low: " + ", ".join(f"{x.model_id}({x.quality}/{x.profession}:{x.combat:.0f})" for x in combat_sorted[-outliers:]))
        print("  synergy_high: " + ", ".join(f"{x.model_id}({x.quality}/{x.profession}:{x.synergy:.1f})" for x in synergy_sorted[:outliers]))
        print("  synergy_low: " + ", ".join(f"{x.model_id}({x.quality}/{x.profession}:{x.synergy:.1f})" for x in synergy_sorted[-outliers:]))


def write_csv(scores: list[CharacterScore], path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", newline="", encoding="utf-8-sig") as handle:
        writer = csv.DictWriter(handle, fieldnames=[
            "level",
            "model_id",
            "quality",
            "profession",
            "element",
            "combat",
            "synergy",
            "total",
            "tags",
            "recommended_stats",
            "top_teammates",
            "combat_z",
            "synergy_z",
        ])
        writer.writeheader()
        for score in scores:
            writer.writerow({
                "level": score.level,
                "model_id": score.model_id,
                "quality": score.quality,
                "profession": score.profession,
                "element": score.element,
                "combat": round(score.combat, 2),
                "synergy": round(score.synergy, 2),
                "total": round(score.total, 2),
                "tags": ";".join(f"{key}:{value}" for key, value in sorted(score.tags.items())),
                "recommended_stats": ",".join(score.recommended_stats),
                "top_teammates": ",".join(score.top_teammates),
                "combat_z": round(score.combat_z, 3),
                "synergy_z": round(score.synergy_z, 3),
            })


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--include-non-obtainable", action="store_true")
    parser.add_argument("--outliers", type=int, default=5)
    parser.add_argument("--csv", default="Temp/character_balance_audit.csv")
    args = parser.parse_args()

    scores = audit(MILESTONE_LEVELS, args.include_non_obtainable)
    print_findings(scores, args.outliers)
    write_csv(scores, Path(args.csv))
    print(f"[csv] {args.csv}")


if __name__ == "__main__":
    main()
