from __future__ import annotations

import argparse
import csv
import json
import math
from dataclasses import dataclass
from pathlib import Path
from statistics import median


ROOT = Path(__file__).resolve().parents[1]
GAME_DATA_DIR = ROOT / "Assets" / "Resources" / "GameData" / "MVP"
ORIGINAL_REFERENCE_PATH = ROOT / "docs" / "策划" / "原作最终形态角色档案.csv"


DEFAULT_K_VALUES = (500, 800, 1000, 1500, 2000, 3000, 5000)
DEFAULT_DEFENSE_MULTIPLIERS = (0.35, 0.40, 0.45, 0.50, 0.60, 0.75)
DEFAULT_POINT_HP_VALUES = (20.0, 30.0, 50.0)
DEFAULT_POINT_FLOORS = (0.10, 0.15, 0.20)
DEFAULT_POINT_SKILL_MULTIPLIERS = (1.0, 2.0, 4.0)
DEFAULT_HP_AFFIX_RATE = 0.20
DEFAULT_DEF_AFFIX_RATE = 0.20
DEFAULT_ATTACK_BUFF_RATE = 0.35
DEFAULT_PENETRATION_RATES = (0.25, 0.50)
DEFAULT_BREAK_RATE = 0.35


@dataclass
class CharacterDefenseSample:
    model_id: str
    quality: str
    profession: str
    role: str
    player_obtainable: bool
    hp: float
    atk: float
    original_base_def: float
    original_max_def: float
    local_def: float

    def effective_hp(self, k: float, defense_multiplier: float = 1.0) -> float:
        defense = max(0.0, self.local_def * defense_multiplier)
        return self.hp * (1.0 + defense / max(1.0, k))

    def attack_points(self) -> float:
        return max(1.0, self.atk)

    def defense_points(self, point_multiplier: float, defense_multiplier: float = 1.0) -> float:
        return max(0.0, self.local_def * defense_multiplier * max(0.0, point_multiplier))

    def hp_attack_points(self, hp_point_value: float) -> float:
        return max(1.0, self.hp / max(0.0001, hp_point_value))


def read_json_table(name: str) -> list[dict]:
    path = GAME_DATA_DIR / f"{name}.json"
    return json.loads(path.read_text(encoding="utf-8-sig"))


def read_original_defense() -> dict[str, tuple[float, float]]:
    result: dict[str, tuple[float, float]] = {}
    with ORIGINAL_REFERENCE_PATH.open("r", encoding="utf-8-sig", newline="") as file:
        for row in csv.DictReader(file):
            model_id = row.get("CharacterModelId", "").strip()
            if not model_id:
                continue
            try:
                base_def = float(row.get("OriginalBaseDef") or 0)
                max_def = float(row.get("OriginalMaxDef") or 0)
            except ValueError:
                continue
            if base_def > 0 and max_def > 0:
                result[model_id] = (base_def, max_def)
    return result


def build_samples() -> tuple[list[CharacterDefenseSample], list[str]]:
    models = {row["Id"]: row for row in read_json_table("character_model")}
    init_ranges = {row["Id"]: row for row in read_json_table("character_init_range")}
    aptitude_ranges = {row["Id"]: row for row in read_json_table("character_aptitude_range")}
    original_defense = read_original_defense()
    missing: list[str] = []
    samples: list[CharacterDefenseSample] = []

    for model in models.values():
        if model.get("IsMonster"):
            continue
        model_id = model["Id"]
        if model_id not in original_defense:
            missing.append(model_id)
            continue
        init_range = init_ranges.get(model.get("InitRangeId"))
        aptitude_range = aptitude_ranges.get(model.get("AptitudeRangeId"))
        if not init_range or not aptitude_range:
            missing.append(model_id)
            continue
        base_def, max_def = original_defense[model_id]
        # Use the exported level-99 target defense so the sandbox matches runtime data.
        local_def = float(aptitude_range["DefAptMax"])
        samples.append(
            CharacterDefenseSample(
                model_id=model_id,
                quality=model.get("QualityId", ""),
                profession=model.get("Profession", ""),
                role=model.get("RoleType", ""),
                player_obtainable=bool(model.get("PlayerObtainable")),
                hp=float(aptitude_range["HpAptMax"]),
                atk=float(aptitude_range["AtkAptMax"]),
                original_base_def=base_def,
                original_max_def=max_def,
                local_def=local_def,
            )
        )

    return samples, missing


def pct(values: list[float], percentile: float) -> float:
    if not values:
        return 0.0
    sorted_values = sorted(values)
    index = (len(sorted_values) - 1) * percentile
    lower = math.floor(index)
    upper = math.ceil(index)
    if lower == upper:
        return sorted_values[int(index)]
    weight = index - lower
    return sorted_values[lower] * (1 - weight) + sorted_values[upper] * weight


def fmt(value: float) -> str:
    if abs(value) >= 10_000_000:
        return f"{value / 1_000_000:.1f}M"
    if abs(value) >= 10_000:
        return f"{value / 1_000:.1f}K"
    if abs(value) >= 100:
        return f"{value:.0f}"
    return f"{value:.2f}"


def summarize_distribution(label: str, values: list[float]) -> None:
    if not values:
        print(f"{label}: no data")
        return
    print(
        f"{label}: min={fmt(min(values))}, p25={fmt(pct(values, 0.25))}, "
        f"median={fmt(median(values))}, p75={fmt(pct(values, 0.75))}, max={fmt(max(values))}"
    )


def summarize_by_profession(samples: list[CharacterDefenseSample], k: float) -> None:
    print(f"\n[职业分布] K={fmt(k)}")
    for profession in ("Defense", "Support", "Attack"):
        group = [sample for sample in samples if sample.profession == profession]
        if not group:
            continue
        summarize_distribution(
            f"- {profession} EHP",
            [sample.effective_hp(k) for sample in group],
        )


def summarize_k_values(samples: list[CharacterDefenseSample], k_values: list[float]) -> None:
    print("\n== K 值总览 ==")
    for k in k_values:
        ehp_values = [sample.effective_hp(k) for sample in samples]
        multiplier_values = [sample.effective_hp(k) / max(1.0, sample.hp) for sample in samples]
        print(
            f"K={fmt(k)}: EHP中位={fmt(median(ehp_values))}, "
            f"防御带来的EHP倍率中位={median(multiplier_values):.2f}x"
        )


def summarize_affix_value(samples: list[CharacterDefenseSample], k_values: list[float], hp_rate: float, def_rate: float) -> None:
    print("\n== 同档生命词条 vs 防御词条 ==")
    print(f"假设生命词条 +{hp_rate:.0%} 最大生命，防御词条 +{def_rate:.0%} 防御。")
    for k in k_values:
        hp_better = 0
        def_better = 0
        ratios: list[float] = []
        for sample in samples:
            base = sample.effective_hp(k)
            hp_gain = sample.hp * hp_rate * (1 + sample.local_def / k)
            def_gain = sample.hp * sample.local_def * def_rate / k
            if def_gain > hp_gain:
                def_better += 1
            else:
                hp_better += 1
            ratios.append(def_gain / max(1.0, hp_gain))
        print(
            f"K={fmt(k)}: 防御词条/生命词条收益中位={median(ratios):.2f}x, "
            f"防御更优 {def_better} 人，生命更优 {hp_better} 人"
        )


def summarize_multihit(samples: list[CharacterDefenseSample], k_values: list[float]) -> None:
    print("\n== 多段直伤观察 ==")
    print("在纯乘法防御公式下，多段总伤害相同且每段都吃防御时，分段数量不会改变总EHP。")
    print("防御真正克制多段，需要额外挂钩格挡、被击回能、反击、固守或每段最小伤害等机制。")
    reference_damage = 100_000
    hit_counts = (1, 3, 5, 10)
    for k in k_values[:3]:
        sample = median_sample(samples, k)
        taken = reference_damage * k / (k + sample.local_def)
        per_hit = ", ".join(f"{hits}段={fmt(taken)}" for hits in hit_counts)
        print(f"K={fmt(k)} 样本={sample.model_id}: {per_hit}")


def median_sample(samples: list[CharacterDefenseSample], k: float) -> CharacterDefenseSample:
    ranked = sorted(samples, key=lambda sample: sample.effective_hp(k))
    return ranked[len(ranked) // 2]


def summarize_penetration(samples: list[CharacterDefenseSample], k_values: list[float], penetration_rates: tuple[float, ...], break_rate: float) -> None:
    print("\n== 破防 / 穿透风险 ==")
    for k in k_values:
        base_values = [sample.effective_hp(k) for sample in samples]
        base_median = median(base_values)
        break_values = [sample.effective_hp(k, 1.0 - break_rate) for sample in samples]
        print(
            f"K={fmt(k)}: 破防{break_rate:.0%}后EHP中位={fmt(median(break_values))} "
            f"({median(break_values) / base_median:.2%} of normal)"
        )
        for rate in penetration_rates:
            values = [sample.effective_hp(k, 1.0 - rate) for sample in samples]
            print(f"  穿透{rate:.0%}: EHP中位={fmt(median(values))} ({median(values) / base_median:.2%} of normal)")


def summarize_extremes(samples: list[CharacterDefenseSample], k: float, limit: int) -> None:
    print(f"\n== 代表样本 K={fmt(k)} ==")
    ranked = sorted(samples, key=lambda sample: sample.effective_hp(k), reverse=True)
    print("最高直伤EHP:")
    for sample in ranked[:limit]:
        print(
            f"- {sample.model_id} {sample.profession}/{sample.quality}: "
            f"HP={fmt(sample.hp)}, DEF={fmt(sample.local_def)}, EHP={fmt(sample.effective_hp(k))}"
        )
    print("最低直伤EHP:")
    for sample in ranked[-limit:]:
        print(
            f"- {sample.model_id} {sample.profession}/{sample.quality}: "
            f"HP={fmt(sample.hp)}, DEF={fmt(sample.local_def)}, EHP={fmt(sample.effective_hp(k))}"
        )


def point_formula_damage(
    attacker_points: float,
    defender_points: float,
    floor_rate: float,
    skill_multiplier: float,
) -> float:
    standard_damage = max(attacker_points * floor_rate, attacker_points - defender_points)
    return standard_damage * skill_multiplier


def point_formula_hits_to_kill(
    attacker_points: float,
    defender: CharacterDefenseSample,
    point_multiplier: float,
    floor_rate: float,
    skill_multiplier: float,
    defense_multiplier: float = 1.0,
) -> float:
    damage = point_formula_damage(
        attacker_points,
        defender.defense_points(point_multiplier, defense_multiplier),
        floor_rate,
        skill_multiplier,
    )
    return defender.hp / max(1.0, damage)


def point_formula_affix_ratio(
    attacker_points: float,
    defender: CharacterDefenseSample,
    point_multiplier: float,
    floor_rate: float,
    skill_multiplier: float,
    hp_affix_rate: float,
    def_affix_rate: float,
) -> float:
    base_hits = point_formula_hits_to_kill(
        attacker_points,
        defender,
        point_multiplier,
        floor_rate,
        skill_multiplier,
    )
    hp_modified = CharacterDefenseSample(
        model_id=defender.model_id,
        quality=defender.quality,
        profession=defender.profession,
        role=defender.role,
        player_obtainable=defender.player_obtainable,
        hp=defender.hp * (1.0 + hp_affix_rate),
        atk=defender.atk,
        original_base_def=defender.original_base_def,
        original_max_def=defender.original_max_def,
        local_def=defender.local_def,
    )
    def_modified = CharacterDefenseSample(
        model_id=defender.model_id,
        quality=defender.quality,
        profession=defender.profession,
        role=defender.role,
        player_obtainable=defender.player_obtainable,
        hp=defender.hp,
        atk=defender.atk,
        original_base_def=defender.original_base_def,
        original_max_def=defender.original_max_def,
        local_def=defender.local_def * (1.0 + def_affix_rate),
    )
    hp_gain = point_formula_hits_to_kill(
        attacker_points,
        hp_modified,
        point_multiplier,
        floor_rate,
        skill_multiplier,
    ) - base_hits
    def_gain = point_formula_hits_to_kill(
        attacker_points,
        def_modified,
        point_multiplier,
        floor_rate,
        skill_multiplier,
    ) - base_hits
    return def_gain / max(0.0001, hp_gain)


def summarize_point_formula(
    samples: list[CharacterDefenseSample],
    point_multipliers: list[float],
    hp_point_values: list[float],
    floor_rates: list[float],
    skill_multipliers: list[float],
    hp_affix_rate: float,
    def_affix_rate: float,
    attack_buff_rate: float,
    break_rate: float,
) -> None:
    print("\n== 攻防点公式沙盘 ==")
    print("公式: 进攻点=技能主属性*属性折算系数；防御点=目标防御*防御折算系数；标准伤害=max(进攻点*最低比例, 进攻点-防御点)；技能伤害=标准伤害*技能倍率。")
    attack_points = [sample.attack_points() for sample in samples]
    median_attack_points = median(attack_points)
    print(f"攻击型进攻点中位={fmt(median_attack_points)}")
    ranked_configs: list[tuple[float, float, float, float, float, float, float, float, float, float]] = []

    for point_multiplier in point_multipliers:
        for floor_rate in floor_rates:
            hits_values = [
                point_formula_hits_to_kill(
                    median_attack_points,
                    sample,
                    point_multiplier,
                    floor_rate,
                    2.0,
                )
                for sample in samples
            ]
            affix_ratios = [
                point_formula_affix_ratio(
                    median_attack_points,
                    sample,
                    point_multiplier,
                    floor_rate,
                    2.0,
                    hp_affix_rate,
                    def_affix_rate,
                )
                for sample in samples
            ]
            break_hits = [
                point_formula_hits_to_kill(
                    median_attack_points,
                    sample,
                    point_multiplier,
                    floor_rate,
                    2.0,
                    defense_multiplier=1.0 - break_rate,
                )
                for sample in samples
            ]
            attack_buff_hits = [
                point_formula_hits_to_kill(
                    median_attack_points * (1.0 + attack_buff_rate),
                    sample,
                    point_multiplier,
                    floor_rate,
                    2.0,
                )
                for sample in samples
            ]
            ranked_configs.append((
                abs(median(affix_ratios) - 1.0),
                point_multiplier,
                floor_rate,
                median(hits_values),
                pct(hits_values, 0.10),
                pct(hits_values, 0.90),
                median(affix_ratios),
                median(break_hits) / max(0.0001, median(hits_values)),
                median(attack_buff_hits) / max(0.0001, median(hits_values)),
                sum(1 for ratio in affix_ratios if ratio > 1.0) / len(affix_ratios),
            ))

    print("\n攻防点候选参数，按同档防御词条接近生命词条排序。")
    print(f"战斗状态假设: 攻击提升 +{attack_buff_rate:.0%}，破防降低防御 {break_rate:.0%}。")
    for _, point_multiplier, floor_rate, hits_median, hits_p10, hits_p90, affix_ratio, break_ratio, attack_buff_ratio, def_better_rate in sorted(ranked_configs)[:8]:
        print(
            f"防御折算系数={point_multiplier:.2f}, 最低比例={floor_rate:.0%}: "
            f"200%技能击杀回合中位={hits_median:.1f}, p10={hits_p10:.1f}, p90={hits_p90:.1f}, "
            f"防御/生命词条收益中位={affix_ratio:.2f}x, 防御更优占比={def_better_rate:.0%}, "
            f"破防后击杀回合={break_ratio:.0%}, 加攻后击杀回合={attack_buff_ratio:.0%}"
        )

    print("\n生命/防御/攻击来源作为进攻点的对照。")
    median_defense = median([sample.local_def for sample in samples])
    median_hp = median([sample.hp for sample in samples])
    for point_multiplier in point_multipliers:
        defense_attack_points = median_defense * point_multiplier
        print(f"防御折算系数={point_multiplier:.2f}: 防御型进攻点中位={fmt(defense_attack_points)}")
    for hp_point_value in hp_point_values:
        hp_attack_points = median_hp / hp_point_value
        print(f"生命点值={hp_point_value:.0f}: 生命型进攻点中位={fmt(hp_attack_points)}")

    print("\n技能倍率敏感性，以防御折算系数/最低比例最接近词条同权的参数为例。")
    _, best_point_multiplier, best_floor_rate, *_ = sorted(ranked_configs)[0]
    for skill_multiplier in skill_multipliers:
        hits_values = [
            point_formula_hits_to_kill(
                median_attack_points,
                sample,
                best_point_multiplier,
                best_floor_rate,
                skill_multiplier,
            )
            for sample in samples
        ]
        print(
            f"技能倍率={skill_multiplier:.0%}: 击杀回合 min={min(hits_values):.1f}, "
            f"median={median(hits_values):.1f}, max={max(hits_values):.1f}"
        )

    print("\n多段规则：本公式应先算总标准伤害，再拆成多段显示；多段不重复扣防御。")


def main() -> None:
    parser = argparse.ArgumentParser(description="Defense return sandbox. Reads current exported data and original defense reference.")
    parser.add_argument("--k", nargs="*", type=float, default=list(DEFAULT_K_VALUES), help="Defense K values to evaluate.")
    parser.add_argument("--point-defense-values", nargs="*", type=float, default=list(DEFAULT_DEFENSE_MULTIPLIERS), help="Defense multipliers for attack-defense point formula. Kept as an argument name for existing command compatibility.")
    parser.add_argument("--point-hp-values", nargs="*", type=float, default=list(DEFAULT_POINT_HP_VALUES), help="HP point values for HP-sourced attack point comparison.")
    parser.add_argument("--point-floors", nargs="*", type=float, default=list(DEFAULT_POINT_FLOORS), help="Minimum standard damage rates for point formula.")
    parser.add_argument("--point-skill-multipliers", nargs="*", type=float, default=list(DEFAULT_POINT_SKILL_MULTIPLIERS), help="Skill multipliers for point formula sensitivity.")
    parser.add_argument("--skip-k-formula", action="store_true", help="Only print attack-defense point formula sandbox.")
    parser.add_argument("--hp-affix", type=float, default=DEFAULT_HP_AFFIX_RATE, help="HP affix percent, e.g. 0.20.")
    parser.add_argument("--def-affix", type=float, default=DEFAULT_DEF_AFFIX_RATE, help="Defense affix percent, e.g. 0.20.")
    parser.add_argument("--attack-buff", type=float, default=DEFAULT_ATTACK_BUFF_RATE, help="Attack buff percent for point formula, e.g. 0.35.")
    parser.add_argument("--break-rate", type=float, default=DEFAULT_BREAK_RATE, help="Defense reduction percent for point formula and K formula, e.g. 0.35.")
    parser.add_argument("--limit", type=int, default=8, help="Number of extreme samples to print.")
    args = parser.parse_args()

    samples, missing = build_samples()
    player_samples = [sample for sample in samples if sample.player_obtainable]
    report_samples = player_samples or samples

    print("防御回归数值沙盘")
    print(f"样本数: total={len(samples)}, player_obtainable={len(player_samples)}, missing_defense={len(missing)}")
    if missing:
        print("缺失原作防御样本前10个: " + ", ".join(missing[:10]))
    if not report_samples:
        raise SystemExit("No samples available.")

    summarize_distribution("99级HP", [sample.hp for sample in report_samples])
    summarize_distribution("原作满级DEF", [sample.local_def for sample in report_samples])
    if not args.skip_k_formula:
        summarize_k_values(report_samples, args.k)
        for k in args.k[:3]:
            summarize_by_profession(report_samples, k)
        summarize_affix_value(report_samples, args.k, args.hp_affix, args.def_affix)
        summarize_multihit(report_samples, args.k)
        summarize_penetration(report_samples, args.k, DEFAULT_PENETRATION_RATES, args.break_rate)
        summarize_extremes(report_samples, args.k[min(2, len(args.k) - 1)], args.limit)
    summarize_point_formula(
        report_samples,
        args.point_defense_values,
        args.point_hp_values,
        args.point_floors,
        args.point_skill_multipliers,
        args.hp_affix,
        args.def_affix,
        args.attack_buff,
        args.break_rate,
    )


if __name__ == "__main__":
    main()
