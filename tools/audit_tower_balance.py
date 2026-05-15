from __future__ import annotations

import argparse
import json
import math
from collections import defaultdict
from pathlib import Path


DATA_DIR = Path("Assets/Resources/GameData/MVP")

RESOURCE_BANDS = [
    (1, 50, 0.70, 0.25, 0.05),
    (51, 100, 0.45, 0.45, 0.10),
    (101, 150, 0.25, 0.50, 0.25),
    (151, 200, 0.12, 0.48, 0.40),
    (201, 250, 0.05, 0.35, 0.60),
    (251, 300, 0.02, 0.18, 0.80),
]


def load_table(name: str):
    with (DATA_DIR / f"{name}.json").open("r", encoding="utf-8-sig") as handle:
        return json.load(handle)


def stage_sub_count(stage_id: int) -> int:
    if stage_id <= 4:
        return 2
    if stage_id <= 9:
        return 3
    return 4


def encounter_type(stage_id: int, substage_index: int) -> str:
    count = stage_sub_count(stage_id)
    if substage_index == count:
        return "Boss"
    if (5 <= stage_id <= 9 and substage_index == 2) or (stage_id >= 10 and substage_index == 2):
        return "Elite"
    return "Monster"


def first_repeat_reward_ratio(stage_id: int, max_stage: int = 300) -> float:
    progress = 0.0 if max_stage <= 1 else (max(1, min(max_stage, stage_id)) - 1) / (max_stage - 1)
    return 5.0 + progress * 195.0


def format_duration(seconds: float) -> str:
    seconds = max(0, int(round(seconds)))
    hours = seconds // 3600
    minutes = (seconds % 3600) // 60
    if hours:
        return f"{hours}小时{minutes:02d}分"
    return f"{minutes}分钟"


def exp_to_level(exp_rows: dict[int, dict], level: int) -> int:
    level = max(1, min(max(exp_rows), int(level)))
    return int(exp_rows[level]["TotalExp"])


def first_clear_currency(stage_id: int) -> tuple[float, float, int]:
    ratio = first_repeat_reward_ratio(stage_id)
    gold = 0.0
    diamond = 0.0
    fights = stage_sub_count(stage_id)
    for substage_index in range(1, fights + 1):
        typ = encounter_type(stage_id, substage_index)
        gold += stage_id * 10 * ratio
        if typ == "Boss":
            diamond += 100
        elif typ == "Elite":
            diamond += 0.05 * 2
    return gold, diamond, fights


def expected_first_clear_inscriptions(stage_id: int) -> int:
    count = 0
    for substage_index in range(1, stage_sub_count(stage_id) + 1):
        if encounter_type(stage_id, substage_index) in ("Elite", "Boss"):
            count += 1
    return count


def quality_weights_for_stage(stage_id: int) -> dict[str, float]:
    # Current main tower exported drop table is generated from fixed weights:
    # R / SR / SSR / UR = 100 / 20 / 5 / 1.
    total = 126.0
    return {"R": 100 / total, "SR": 20 / total, "SSR": 5 / total, "UR": 1 / total}


def expected_quality_counts(stage_id: int) -> dict[str, float]:
    count = expected_first_clear_inscriptions(stage_id)
    weights = quality_weights_for_stage(stage_id)
    return {quality: count * chance for quality, chance in weights.items()}


def source_budget_for_main_value(
    main_value: float,
    main_share: float,
    past_share: float,
    future_share: float,
) -> tuple[float, float, float]:
    if main_value <= 0 or main_share <= 0:
        return 0.0, 0.0, 0.0
    total = main_value / main_share
    return total, total * past_share, total * future_share


def audit_tables(target_stage: int) -> list[str]:
    substages = load_table("tower_sub_stage")
    power_targets = {int(x["StageId"]): x for x in load_table("tower_power_target")}
    by_stage: dict[int, list[dict]] = defaultdict(list)
    for row in substages:
        by_stage[int(row["StageId"])].append(row)

    messages: list[str] = []
    for stage_id in range(1, target_stage + 1):
        actual = len(by_stage.get(stage_id, []))
        expected = stage_sub_count(stage_id)
        if actual != expected:
            messages.append(f"[配置] 第{stage_id}层小关数={actual}，规则应为{expected}")

    for stage_id in range(2, target_stage + 1):
        prev_rows = sorted(by_stage[stage_id - 1], key=lambda x: x["SubStageIndex"])
        curr_rows = sorted(by_stage[stage_id], key=lambda x: x["SubStageIndex"])
        if not prev_rows or not curr_rows:
            continue
        prev = prev_rows[-1]
        curr = curr_rows[-1]
        hp_jump = float(curr["EnemyHpMultiplier"]) / max(0.0001, float(prev["EnemyHpMultiplier"]))
        atk_jump = float(curr["EnemyAtkMultiplier"]) / max(0.0001, float(prev["EnemyAtkMultiplier"]))
        if hp_jump >= 1.18 or atk_jump >= 1.18:
            messages.append(f"[强度台阶] 第{stage_id}层Boss倍率跳变：HP x{hp_jump:.2f}，ATK x{atk_jump:.2f}")

    for stage_id in range(2, target_stage + 1):
        prev = power_targets.get(stage_id - 1)
        curr = power_targets.get(stage_id)
        if not prev or not curr:
            continue
        jump = float(curr["ExpectedTeamPower"]) / max(0.0001, float(prev["ExpectedTeamPower"]))
        if jump >= 1.28:
            messages.append(
                f"[成长台阶] 第{stage_id}层预期队伍评分跳变 x{jump:.2f}："
                f"{prev['ExpectedTeamPower']:.0f}->{curr['ExpectedTeamPower']:.0f}"
            )
    return messages


def audit_fixed_enemy_groups(target_stage: int) -> list[str]:
    substages = load_table("tower_sub_stage")
    fixed = [
        row
        for row in substages
        if int(row["StageId"]) <= target_stage and str(row.get("EnemyGroupId") or "").strip()
    ]
    by_band = {
        "1-49": 0,
        "50-99": 0,
        "100-149": 0,
        "150-199": 0,
        "200-249": 0,
        "250-300": 0,
    }
    for row in fixed:
        stage_id = int(row["StageId"])
        if stage_id < 50:
            by_band["1-49"] += 1
        elif stage_id < 100:
            by_band["50-99"] += 1
        elif stage_id < 150:
            by_band["100-149"] += 1
        elif stage_id < 200:
            by_band["150-199"] += 1
        elif stage_id < 250:
            by_band["200-249"] += 1
        else:
            by_band["250-300"] += 1
    return [
        "[固定敌阵] "
        + "；".join(f"{band}:{count}" for band, count in by_band.items())
        + f"；合计:{len(fixed)}"
    ]


def audit_economy(
    target_stage: int,
    seconds_per_fight: float,
    include_initial_gm: bool,
    required_teams: int,
    team_size: int,
) -> list[str]:
    exp_rows = {int(x["Level"]): x for x in load_table("character_exp")}
    power_targets = {int(x["StageId"]): x for x in load_table("tower_power_target")}
    initial_rows = load_table("initial_player_data")
    initial_gold = sum(int(x["Count"]) for x in initial_rows if x["DataType"] == "Gold") if include_initial_gm else 0
    initial_diamond = sum(int(x["Count"]) for x in initial_rows if x["DataType"] == "Diamond") if include_initial_gm else 0

    max_level = max(exp_rows)
    one_to_max = exp_to_level(exp_rows, max_level)
    required_characters = max(1, int(required_teams)) * max(1, int(team_size))
    core_team_to_max = one_to_max * max(1, int(team_size))
    roster_to_max = one_to_max * required_characters
    total_gold = float(initial_gold)
    total_diamond = float(initial_diamond)
    total_fights = 0
    total_first_inscriptions = 0
    quality_totals = {"R": 0.0, "SR": 0.0, "SSR": 0.0, "UR": 0.0}
    core_full_60_stage = None
    roster_full_60_stage = None
    checkpoints = [10, 25, 50, 75, 100, 150, 200, 250, 300]
    checkpoint_lines: list[str] = []

    for stage_id in range(1, target_stage + 1):
        gold, diamond, fights = first_clear_currency(stage_id)
        total_gold += gold
        total_diamond += diamond
        total_fights += fights
        total_first_inscriptions += expected_first_clear_inscriptions(stage_id)
        for quality, count in expected_quality_counts(stage_id).items():
            quality_totals[quality] += count
        if core_full_60_stage is None and total_gold >= core_team_to_max:
            core_full_60_stage = stage_id
        if roster_full_60_stage is None and total_gold >= roster_to_max:
            roster_full_60_stage = stage_id
        if stage_id in checkpoints:
            target = power_targets[stage_id]
            expected_level = int(target["ExpectedPlayerLevel"])
            expected_members = int(target["ExpectedMemberCount"])
            expected_cost = exp_to_level(exp_rows, expected_level) * expected_members
            roster_expected_cost = exp_to_level(exp_rows, expected_level) * required_characters
            checkpoint_lines.append(
                f"{stage_id}层 金币{total_gold:,.0f}/单队需{expected_cost:,.0f}/多队需{roster_expected_cost:,.0f}/"
                f"多队差{roster_expected_cost-total_gold:,.0f} 印记{total_first_inscriptions} SSR期望{quality_totals['SSR']:.1f}"
            )

    messages = [
        f"[升级成本] 单角色1->{max_level}={one_to_max:,}金币；"
        f"单队{team_size}人全{max_level}={core_team_to_max:,}金币；"
        f"{required_teams}组顶级队伍约{required_characters}人全{max_level}={roster_to_max:,}金币。",
        "[首通检查点] " + "；".join(checkpoint_lines),
    ]
    if core_full_60_stage is not None:
        messages.append(f"[单队金币] 到第{core_full_60_stage}层时自然金币首次足够单队{team_size}人全{max_level}。")
    if roster_full_60_stage is None:
        gap = roster_to_max - total_gold
        repeat_gold = max(1.0, target_stage * 10)
        repeat_fights = math.ceil(gap / repeat_gold)
        messages.append(
            f"[多队金币缺口] 到{target_stage}层首通金币{total_gold:,.0f}，"
            f"{required_teams}组顶级队伍全{max_level}仍差{gap:,.0f}；"
            f"按最高层重复小怪约{repeat_gold:.0f}金币/场，需要约{repeat_fights:,}场。"
        )
        repeat_seconds = repeat_fights * seconds_per_fight
    else:
        repeat_seconds = 0.0
        messages.append(
            f"[多队金币压力] 到第{roster_full_60_stage}层时自然金币首次足够"
            f"{required_teams}组顶级队伍全{max_level}。"
        )

    first_seconds = total_fights * seconds_per_fight
    messages.append(
        f"[时间估算] 首通战斗{total_fights:,}场，按{seconds_per_fight:.0f}s/场={format_duration(first_seconds)}；"
        f"补刷时间={format_duration(repeat_seconds)}；合计={format_duration(first_seconds + repeat_seconds)}。"
    )
    messages.append(
        f"[钻石收入] {'包含' if include_initial_gm else '排除'}初始GM钻石后，到{target_stage}层约{total_diamond:,.0f}钻，"
        f"约{total_diamond / 900:.1f}次十连。"
    )
    messages.append(
        "[首通印记] "
        f"合计{total_first_inscriptions}枚；"
        + "，".join(f"{quality}期望{count:.1f}" for quality, count in quality_totals.items())
    )
    return messages


def audit_reward_gap(target_stage: int) -> list[str]:
    points = [1, 50, 100, 150, 200, 250, target_stage]
    seen: set[int] = set()
    rows: list[str] = []
    for stage_id in points:
        stage_id = max(1, min(300, stage_id))
        if stage_id in seen:
            continue
        seen.add(stage_id)
        ratio = first_repeat_reward_ratio(stage_id)
        repeat_gold = stage_id * 10
        rows.append(
            f"{stage_id}层 {ratio:.1f}:1 首通金币约{round(repeat_gold*ratio):,}/重复金币{repeat_gold:,}/重复印记掉率约{1/ratio:.2%}"
        )
    return ["[首通/重复差距] " + "；".join(rows)]


def audit_timespace_budget(
    target_stage: int,
    season_days: int,
    required_teams: int,
    team_size: int,
) -> list[str]:
    exp_rows = {int(x["Level"]): x for x in load_table("character_exp")}
    max_level = max(exp_rows)
    required_characters = max(1, int(required_teams)) * max(1, int(team_size))
    roster_to_max = exp_to_level(exp_rows, max_level) * required_characters
    total_main_gold = 0.0
    total_main_inscriptions = 0.0
    total_target_gold = 0.0
    total_past_gold = 0.0
    total_future_gold = 0.0
    total_target_inscriptions = 0.0
    total_past_inscriptions = 0.0
    total_future_inscriptions = 0.0
    band_lines: list[str] = []

    for start, end, main_share, past_share, future_share in RESOURCE_BANDS:
        if start > target_stage:
            continue
        band_end = min(end, target_stage)
        main_gold = 0.0
        main_inscriptions = 0.0
        for stage_id in range(start, band_end + 1):
            gold, _diamond, _fights = first_clear_currency(stage_id)
            main_gold += gold
            main_inscriptions += expected_first_clear_inscriptions(stage_id)

        gold_total, past_gold, future_gold = source_budget_for_main_value(
            main_gold, main_share, past_share, future_share
        )
        inscription_total, past_inscriptions, future_inscriptions = source_budget_for_main_value(
            main_inscriptions, main_share, past_share, future_share
        )
        total_main_gold += main_gold
        total_main_inscriptions += main_inscriptions
        total_target_gold += gold_total
        total_past_gold += past_gold
        total_future_gold += future_gold
        total_target_inscriptions += inscription_total
        total_past_inscriptions += past_inscriptions
        total_future_inscriptions += future_inscriptions
        band_lines.append(
            f"{start}-{band_end}层 主线{main_share:.0%}/过去{past_share:.0%}/未来{future_share:.0%}："
            f"金币 主线{main_gold:,.0f} 过去目标{past_gold:,.0f} 未来目标{future_gold:,.0f}；"
            f"印记 主线{main_inscriptions:.0f} 过去目标{past_inscriptions:.0f} 未来目标{future_inscriptions:.0f}"
        )

    daily_gold = total_target_gold / max(1, season_days)
    daily_past_gold = total_past_gold / max(1, season_days)
    daily_future_gold = total_future_gold / max(1, season_days)
    daily_inscriptions = total_target_inscriptions / max(1, season_days)
    daily_past_inscriptions = total_past_inscriptions / max(1, season_days)
    daily_future_inscriptions = total_future_inscriptions / max(1, season_days)
    roster_gap_after_main = max(0.0, roster_to_max - total_main_gold)
    roster_gap_after_budget = max(0.0, roster_to_max - total_target_gold)

    messages = [
        "[时空资源占比目标] " + "；".join(band_lines),
        f"[{season_days}天赛季预算] 目标总金币{total_target_gold:,.0f}，其中主线首通{total_main_gold:,.0f}/过去{total_past_gold:,.0f}/未来{total_future_gold:,.0f}；"
        f"折合每日总{daily_gold:,.0f}、过去{daily_past_gold:,.0f}、未来{daily_future_gold:,.0f}。",
        f"[{season_days}天印记预算] 目标总印记{total_target_inscriptions:.0f}枚，其中主线首通{total_main_inscriptions:.0f}/过去{total_past_inscriptions:.0f}/未来{total_future_inscriptions:.0f}；"
        f"折合每日总{daily_inscriptions:.1f}、过去{daily_past_inscriptions:.1f}、未来{daily_future_inscriptions:.1f}。",
        f"[赛季养成压力] {required_teams}组队伍约{required_characters}人全{max_level}需{roster_to_max:,.0f}金币；"
        f"只靠主线首通仍差{roster_gap_after_main:,.0f}；按当前时空占比预算后仍差{roster_gap_after_budget:,.0f}。",
    ]
    if total_main_gold >= roster_to_max:
        messages.append(
            f"[设计冲突] 当前主线首通金币已达到5组全{max_level}成本的{total_main_gold / roster_to_max:.1f}倍，"
            "会让未来/过去时空的金币核心地位失效；后续应下调主线中后期首通金币或提高多队养成金币消耗。"
        )
    return messages


def audit_power_curve(target_stage: int) -> list[str]:
    targets = {int(x["StageId"]): x for x in load_table("tower_power_target")}
    substages = load_table("tower_sub_stage")
    by_stage: dict[int, list[dict]] = defaultdict(list)
    for row in substages:
        by_stage[int(row["StageId"])].append(row)
    checkpoints = [10, 25, 50, 75, 100, 150, 200, 250, 300]
    lines: list[str] = []
    for stage_id in checkpoints:
        if stage_id > target_stage:
            continue
        target = targets[stage_id]
        boss = sorted(by_stage[stage_id], key=lambda x: x["SubStageIndex"])[-1]
        lines.append(
            f"{stage_id}层 Lv{target['ExpectedPlayerLevel']} 人数{target['ExpectedMemberCount']} "
            f"印记{target['ExpectedInscriptionCount']}槽/{target['ExpectedInscriptionQuality']} "
            f"队伍{float(target['ExpectedTeamPower']):,.0f} Boss倍率HP{float(boss['EnemyHpMultiplier']):.3f}/ATK{float(boss['EnemyAtkMultiplier']):.3f}"
        )
    return ["[成长/强度曲线] " + "；".join(lines)]


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--target-stage", type=int, default=300)
    parser.add_argument("--seconds-per-fight", type=float, default=12.0)
    parser.add_argument("--include-initial-gm", action="store_true")
    parser.add_argument("--required-teams", type=int, default=5)
    parser.add_argument("--team-size", type=int, default=5)
    parser.add_argument("--season-days", type=int, default=14)
    args = parser.parse_args()

    target_stage = max(1, min(300, args.target_stage))
    sections = [
        ("table_audit", audit_tables(target_stage)),
        ("fixed_enemy_groups", audit_fixed_enemy_groups(target_stage)),
        ("power_curve", audit_power_curve(target_stage)),
        (
            "economy",
            audit_economy(
                target_stage,
                args.seconds_per_fight,
                args.include_initial_gm,
                args.required_teams,
                args.team_size,
            ),
        ),
        (
            "timespace_budget",
            audit_timespace_budget(
                target_stage,
                args.season_days,
                args.required_teams,
                args.team_size,
            ),
        ),
        ("reward_gap", audit_reward_gap(target_stage)),
    ]
    for title, messages in sections:
        print(f"[{title}]")
        if messages:
            for message in messages:
                print(message)
        else:
            print("无明显问题")


if __name__ == "__main__":
    main()
