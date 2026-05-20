from __future__ import annotations

import argparse
import json
import math
import random
from collections import Counter, defaultdict
from dataclasses import dataclass, field
from pathlib import Path


DATA_DIR = Path("Assets/Resources/GameData/MVP")
QUALITY_RANK = {"R": 1, "SR": 2, "SSR": 3, "UR": 4, "LE": 5, "SP": 3}
ELEMENT_COUNTER = {"Water": "Fire", "Fire": "Wind", "Wind": "Water"}


RESOURCE_BANDS = [
    (1, 50, 0.70, 0.25, 0.05),
    (51, 100, 0.45, 0.45, 0.10),
    (101, 150, 0.25, 0.50, 0.25),
    (151, 200, 0.12, 0.48, 0.40),
    (201, 250, 0.05, 0.35, 0.60),
    (251, 300, 0.02, 0.18, 0.80),
]


ARCHETYPE_COUNTERS = {
    "speed": "strategy_speed_control",
    "control": "strategy_resist_cleanse",
    "sustain": "strategy_anti_sustain_burst",
    "burst": "strategy_tank_mitigation",
    "water": "element_wind",
    "fire": "element_water",
    "wind": "element_fire",
}


@dataclass
class Character:
    model_id: str
    element: str
    profession: str
    quality: str
    recommended_stats: tuple[str, ...]
    obtained_stage: int
    source: str
    level: int = 1
    inscriptions: dict[str, int] = field(default_factory=lambda: Counter())
    matched_stats: int = 0


@dataclass
class Team:
    team_id: str
    purpose: str
    preferred_element: str | None = None
    members: list[Character] = field(default_factory=list)
    swaps_in: int = 0


@dataclass
class SimulationState:
    gold: float = 0.0
    diamonds: float = 0.0
    main_gold: float = 0.0
    past_gold: float = 0.0
    future_gold: float = 0.0
    main_inscriptions: Counter = field(default_factory=Counter)
    past_inscriptions: Counter = field(default_factory=Counter)
    future_inscriptions: Counter = field(default_factory=Counter)
    draws: int = 0
    stage: int = 1
    day: int = 1
    active_team_id: str = ""
    max_stage_cleared: int = 0
    blocked: list[str] = field(default_factory=list)
    block_reports: list["BlockReport"] = field(default_factory=list)
    swaps: list[str] = field(default_factory=list)
    timeline: list[str] = field(default_factory=list)
    occupation: dict[str, int] = field(default_factory=dict)
    roster_size: int = 0


@dataclass
class BlockReport:
    stage: int
    substage: int
    encounter: str
    archetype: str
    team_id: str
    power: float
    required_power: float
    match_ratio: float
    required_match_ratio: float
    ssr_plus: int
    total_inscriptions: int
    required_ssr_plus: int
    missing_ssr_plus: int
    missing_match_points: int
    available_ssr_plus: float
    occupation_hint: str

    def one_line(self) -> str:
        return (
            f"{self.stage}-{self.substage} {self.encounter} archetype={self.archetype} team={self.team_id} "
            f"power={self.power:,.0f}/{self.required_power:,.0f} "
            f"match={self.match_ratio:.0%}/{self.required_match_ratio:.0%} "
            f"ssr+={self.ssr_plus}/{self.required_ssr_plus} missing_ssr+={self.missing_ssr_plus} "
            f"missing_match_points={self.missing_match_points} available_ssr+={self.available_ssr_plus:.1f} "
            f"{self.occupation_hint}"
        )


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
    return 10.0 + progress * 90.0


def first_clear_gold(stage_id: int) -> float:
    ratio = first_repeat_reward_ratio(stage_id)
    return stage_sub_count(stage_id) * (stage_id + 9) * ratio


def first_clear_diamonds(stage_id: int) -> float:
    diamonds = 100.0
    if any(encounter_type(stage_id, index) == "Elite" for index in range(1, stage_sub_count(stage_id) + 1)):
        diamonds += 0.10
    return diamonds


def expected_main_inscriptions(stage_id: int) -> Counter:
    count = sum(
        1
        for index in range(1, stage_sub_count(stage_id) + 1)
        if encounter_type(stage_id, index) in {"Elite", "Boss"}
    )
    weights = {"R": 100 / 126, "SR": 20 / 126, "SSR": 5 / 126, "UR": 1 / 126}
    return Counter({quality: count * chance for quality, chance in weights.items()})


def exp_to_level(exp_rows: dict[int, dict], level: int) -> int:
    level = max(1, min(max(exp_rows), int(level)))
    return int(exp_rows[level]["TotalExp"])


def unlocked_slots(level: int) -> int:
    return sum(1 for gate in (5, 15, 25, 35, 45, 55) if level >= gate)


def band_for_stage(stage_id: int) -> tuple[int, int, float, float, float]:
    for row in RESOURCE_BANDS:
        if row[0] <= stage_id <= row[1]:
            return row
    return RESOURCE_BANDS[-1]


def timespace_target_for_stage(stage_id: int) -> tuple[float, float, Counter, Counter]:
    main_share, past_share, future_share = band_for_stage(stage_id)[2:]
    main_gold = first_clear_gold(stage_id)
    main_ins = expected_main_inscriptions(stage_id)
    if main_share <= 0:
        return 0.0, 0.0, Counter(), Counter()
    total_gold = main_gold / main_share
    past_gold = total_gold * past_share
    future_gold = total_gold * future_share
    past_ins = Counter({quality: amount / main_share * past_share for quality, amount in main_ins.items()})
    future_ins = Counter({quality: amount / main_share * future_share for quality, amount in main_ins.items()})
    return past_gold, future_gold, past_ins, future_ins


def infer_archetype(group_id: str) -> str:
    lowered = group_id.lower()
    for key in ("speed", "control", "sustain", "burst", "water", "fire", "wind"):
        if key in lowered:
            return key
    if "element" in lowered:
        return "element_unknown"
    if "strategy" in lowered:
        return "strategy_unknown"
    return "normal"


def counter_for_archetype(archetype: str) -> str:
    return ARCHETYPE_COUNTERS.get(archetype, "general")


def quality_floor_for_stage(stage_id: int) -> str:
    if stage_id < 40:
        return "R"
    if stage_id < 100:
        return "SR"
    if stage_id < 200:
        return "SSR"
    return "SSR"


def required_match_ratio(stage_id: int) -> float:
    if stage_id < 50:
        return 0.15
    if stage_id < 100:
        return 0.25
    if stage_id < 150:
        return 0.40
    if stage_id < 200:
        return 0.55
    if stage_id < 250:
        return 0.70
    return 0.85


def fixed_requirement_pressure(stage_id: int, archetype: str) -> float:
    if archetype == "normal":
        return 1.0
    if stage_id < 100:
        return 1.06
    if stage_id < 150:
        return 1.12
    if stage_id < 200:
        return 1.20
    if stage_id < 250:
        return 1.30
    return 1.42


class FullTowerClearSimulator:
    def __init__(self, seed: int, mode: str, target_stage: int, season_days: int, early_ssr_ratio: float):
        self.rng = random.Random(seed)
        self.mode = mode
        self.target_stage = target_stage
        self.season_days = season_days
        self.early_ssr_ratio = early_ssr_ratio
        self.models = [row for row in load_table("character_model") if row.get("Enabled") and not row.get("IsMonster")]
        self.model_by_id = {row["Id"]: row for row in self.models}
        self.power_targets = {int(row["StageId"]): row for row in load_table("tower_power_target")}
        self.substages = {
            (int(row["StageId"]), int(row["SubStageIndex"])): row
            for row in load_table("tower_sub_stage")
        }
        self.exp_rows = {int(row["Level"]): row for row in load_table("character_exp")}
        self.initial_rows = load_table("initial_player_data")
        self.reward_rows = {int(row["StageId"]): row["CharacterModelId"] for row in load_table("tower_boss_character_reward")}
        self.territories = [row for row in load_table("territory_definition") if row.get("Enabled")]
        self.player_pool = [
            row
            for row in self.models
            if row.get("PlayerObtainable")
            and row["Element"] in {"Water", "Fire", "Wind"}
        ]
        self.recruited_ids: set[str] = set()

    def make_character(self, model_id: str, stage: int, source: str) -> Character:
        model = self.model_by_id[model_id]
        stats = tuple(x.strip() for x in str(model.get("RecommendedInscriptionStats", "")).split(",") if x.strip())
        return Character(
            model_id=model_id,
            element=model["Element"],
            profession=model["Profession"],
            quality=model["QualityId"],
            recommended_stats=stats,
            obtained_stage=stage,
            source=source,
        )

    def initial_roster(self) -> list[Character]:
        roster: list[Character] = []
        for row in self.initial_rows:
            if row.get("DataType") == "Character":
                roster.append(self.make_character(row["RefId"], 0, "initial"))
        return roster

    def initial_gold(self) -> float:
        return sum(float(row["Count"]) for row in self.initial_rows if row.get("DataType") == "Gold")

    def guaranteed_roster_count(self, stage_id: int) -> int:
        initial = sum(1 for row in self.initial_rows if row.get("DataType") == "Character")
        rewards = sum(1 for reward_stage in self.reward_rows if reward_stage <= stage_id)
        return initial + rewards

    def expected_recruits(self, total_draws: int, stage: int) -> list[Character]:
        recruits: list[Character] = []
        quality_quota = {
            "UR": int(total_draws * 0.005),
            "SSR": int(total_draws * 0.04) + int(total_draws // 100),
            "SR": int(total_draws * 0.20),
            "R": int(total_draws * 0.755),
        }
        by_quality = defaultdict(list)
        for model in self.player_pool:
            by_quality[model["QualityId"]].append(model)
        for quality, quota in quality_quota.items():
            pool = sorted(
                by_quality.get(quality, []),
                key=lambda row: (
                    row["Element"],
                    row["Profession"],
                    row["Id"],
                ),
            )
            for i, model in enumerate(pool[:quota]):
                if model["Id"] in self.recruited_ids:
                    continue
                self.recruited_ids.add(model["Id"])
                recruits.append(self.make_character(model["Id"], stage, f"recruit_expected_{quality}_{i+1}"))
        return recruits

    def build_teams(self, roster: list[Character]) -> dict[str, Team]:
        teams = {
            "general": Team("general", "general"),
            "strategy_speed_control": Team("strategy_speed_control", "counter_speed"),
            "strategy_resist_cleanse": Team("strategy_resist_cleanse", "counter_control"),
            "strategy_anti_sustain_burst": Team("strategy_anti_sustain_burst", "counter_sustain"),
            "strategy_tank_mitigation": Team("strategy_tank_mitigation", "counter_burst"),
            "element_water": Team("element_water", "pure_water", "Water"),
            "element_fire": Team("element_fire", "pure_fire", "Fire"),
            "element_wind": Team("element_wind", "pure_wind", "Wind"),
        }
        used: set[str] = set()
        for team in teams.values():
            candidates = self.rank_candidates(roster, team)
            team.members = []
            for character in candidates:
                if len(team.members) >= 5:
                    break
                if self.mode == "five-team-endgame" and character.model_id in used:
                    continue
                team.members.append(character)
                if self.mode == "five-team-endgame":
                    used.add(character.model_id)
        return teams

    def rank_candidates(self, roster: list[Character], team: Team) -> list[Character]:
        def score(character: Character) -> tuple[int, int, int, str]:
            element_score = 0
            if team.preferred_element and character.element == team.preferred_element:
                element_score += 4
            if "speed" in team.team_id and ("SpdFlat" in character.recommended_stats or character.profession == "Support"):
                element_score += 3
            if "resist" in team.team_id and ("Resistance" in character.recommended_stats or character.profession == "Support"):
                element_score += 3
            if "sustain" in team.team_id and character.profession == "Attack":
                element_score += 3
            if "tank" in team.team_id and character.profession == "Defense":
                element_score += 3
            return (
                element_score,
                QUALITY_RANK.get(character.quality, 0),
                len(character.recommended_stats),
                character.model_id,
            )

        return sorted(roster, key=score, reverse=True)

    def apply_income(self, state: SimulationState, stage_id: int) -> None:
        main_gold = first_clear_gold(stage_id)
        state.gold += main_gold
        state.main_gold += main_gold
        diamonds = first_clear_diamonds(stage_id)
        state.diamonds += diamonds
        main_ins = expected_main_inscriptions(stage_id)
        state.main_inscriptions.update(main_ins)
        if self.mode == "five-team-endgame":
            past_gold, future_gold, past_ins, future_ins = timespace_target_for_stage(stage_id)
            state.gold += past_gold + future_gold
            state.past_gold += past_gold
            state.future_gold += future_gold
            state.past_inscriptions.update(past_ins)
            state.future_inscriptions.update(future_ins)

    def update_occupation(self, state: SimulationState, stage_id: int) -> None:
        if self.mode != "five-team-endgame":
            return
        progress = stage_id / max(1, self.target_stage)
        for territory in self.territories:
            if territory["TimeSpaceType"] == "Past":
                max_floor = int(territory["MaxFloor"])
                if stage_id < int(territory["UnlockLegionReputation"]):
                    continue
                cap = max_floor if progress >= 0.75 else int(max_floor * min(1.0, progress * 1.15))
                state.occupation[territory["Id"]] = max(state.occupation.get(territory["Id"], 0), cap)
        if stage_id >= 120:
            future_count = min(6, 1 + (stage_id - 120) // 30)
            state.occupation["future_time_space_dungeons"] = max(
                state.occupation.get("future_time_space_dungeons", 0),
                future_count,
            )

    def spend_growth(self, state: SimulationState, teams: dict[str, Team], stage_id: int) -> None:
        target = self.power_targets[stage_id]
        target_level = int(target["ExpectedPlayerLevel"])
        target_quality = quality_floor_for_stage(stage_id)
        for team in teams.values():
            for character in team.members:
                if character.level < target_level:
                    cost = exp_to_level(self.exp_rows, target_level) - exp_to_level(self.exp_rows, character.level)
                    if state.gold >= cost:
                        state.gold -= cost
                        character.level = target_level
        self.allocate_inscriptions(state, teams, target_level, target_quality)

    def allocate_inscriptions(self, state: SimulationState, teams: dict[str, Team], level: int, quality_floor: str) -> None:
        available = Counter()
        available.update(state.main_inscriptions)
        available.update(state.past_inscriptions)
        available.update(state.future_inscriptions)
        for team in teams.values():
            for character in team.members:
                slots = unlocked_slots(level)
                while sum(character.inscriptions.values()) < slots:
                    quality = self.pick_inscription_quality(available, quality_floor)
                    if not quality:
                        break
                    available[quality] -= 1
                    character.inscriptions[quality] += 1
                    character.matched_stats += min(len(character.recommended_stats), 1 + QUALITY_RANK.get(quality, 1) // 2)

        for quality in state.main_inscriptions:
            used = state.main_inscriptions[quality] + state.past_inscriptions[quality] + state.future_inscriptions[quality] - available[quality]
            ratio = state.main_inscriptions[quality] / max(1.0, state.main_inscriptions[quality] + state.past_inscriptions[quality] + state.future_inscriptions[quality])
            state.main_inscriptions[quality] = max(0.0, state.main_inscriptions[quality] - used * ratio)
            state.past_inscriptions[quality] = max(0.0, state.past_inscriptions[quality] - used * (1 - ratio) * 0.35)
            state.future_inscriptions[quality] = max(0.0, state.future_inscriptions[quality] - used * (1 - ratio) * 0.65)

    def pick_inscription_quality(self, available: Counter, quality_floor: str) -> str | None:
        floor = QUALITY_RANK[quality_floor]
        for quality in ("UR", "SSR", "SR", "R"):
            if QUALITY_RANK[quality] >= floor and available[quality] >= 1:
                return quality
        for quality in ("UR", "SSR", "SR", "R"):
            if available[quality] >= 1:
                return quality
        return None

    def team_power_score(self, team: Team, stage_id: int) -> float:
        target = self.power_targets[stage_id]
        expected_members = min(int(target["ExpectedMemberCount"]), max(1, self.guaranteed_roster_count(stage_id)))
        if len(team.members) < expected_members:
            return 0.0
        expected = float(target["ExpectedTeamPower"])
        active_members = team.members[:expected_members]
        level_ratio = sum(member.level for member in active_members) / max(1, len(active_members) * int(target["ExpectedPlayerLevel"]))
        expected_quality_rank = QUALITY_RANK[quality_floor_for_stage(stage_id)]
        quality_ratio = sum(QUALITY_RANK.get(member.quality, 1) for member in active_members) / max(1, len(active_members) * expected_quality_rank)
        slots = max(1, unlocked_slots(int(target["ExpectedPlayerLevel"])))
        inscription_count = sum(sum(member.inscriptions.values()) for member in active_members)
        inscription_ratio = inscription_count / max(1, len(active_members) * slots)
        matched = sum(member.matched_stats for member in active_members)
        matched_ratio = matched / max(1, len(active_members) * slots * 3)
        quality_factor = 0.90 + 0.10 * min(1.5, quality_ratio)
        inscription_factor = 1.0 + 0.20 * inscription_ratio + 0.10 * matched_ratio
        return expected * level_ratio * quality_factor * inscription_factor

    def required_power(self, stage_id: int, substage_index: int, archetype: str) -> float:
        target = self.power_targets[stage_id]
        encounter = encounter_type(stage_id, substage_index)
        key = {
            "Monster": "MonsterRequiredTeamPower",
            "Elite": "EliteRequiredTeamPower",
            "Boss": "BossRequiredTeamPower",
        }[encounter]
        table_members = max(1, int(target["ExpectedMemberCount"]))
        effective_members = min(table_members, max(1, self.guaranteed_roster_count(stage_id)))
        early_roster_scale = effective_members / table_members
        return float(target[key]) * early_roster_scale * fixed_requirement_pressure(stage_id, archetype)

    def choose_team(self, teams: dict[str, Team], current_id: str, archetype: str) -> Team:
        if self.mode == "fixed-team":
            return teams["general"]
        desired_id = counter_for_archetype(archetype)
        if desired_id in teams and len(teams[desired_id].members) >= 5:
            return teams[desired_id]
        return teams.get(current_id) or teams["general"]

    def archetype_fit(self, team: Team, archetype: str, stage_id: int) -> float:
        if archetype == "normal":
            return 1.0
        expected_team = counter_for_archetype(archetype)
        if team.team_id == expected_team:
            return 1.08
        if stage_id < 100:
            return 0.72
        if stage_id < 150:
            return 0.62
        if stage_id < 200:
            return 0.52
        if stage_id < 250:
            return 0.42
        return 0.35

    def simulate(self) -> SimulationState:
        state = SimulationState(gold=self.initial_gold())
        roster = self.initial_roster()
        teams = self.build_teams(roster)
        state.active_team_id = "general"
        for stage_id in range(1, self.target_stage + 1):
            state.stage = stage_id
            state.day = min(self.season_days, 1 + int((stage_id - 1) / max(1, self.target_stage) * self.season_days))
            self.apply_income(state, stage_id)
            self.update_occupation(state, stage_id)
            affordable_draws = int(state.diamonds // 90)
            if self.mode != "fixed-team" and affordable_draws > 0:
                new_draws = affordable_draws
                desired_total_draws = state.draws + new_draws
                roster.extend(self.expected_recruits(desired_total_draws, stage_id))
                state.diamonds -= new_draws * 90
                state.draws = desired_total_draws
                teams = self.build_teams(roster)
            reward_id = self.reward_rows.get(stage_id)
            if reward_id and reward_id in self.model_by_id:
                roster.append(self.make_character(reward_id, stage_id, f"boss_reward_stage_{stage_id}"))
                teams = self.build_teams(roster)
            self.spend_growth(state, teams, stage_id)
            for substage_index in range(1, stage_sub_count(stage_id) + 1):
                substage = self.substages[(stage_id, substage_index)]
                archetype = infer_archetype(str(substage.get("EnemyGroupId") or ""))
                team = self.choose_team(teams, state.active_team_id, archetype)
                if team.team_id != state.active_team_id:
                    team.swaps_in += 1
                    state.swaps.append(
                        f"{stage_id}-{substage_index} {archetype}: {state.active_team_id} -> {team.team_id}"
                    )
                    state.active_team_id = team.team_id
                power = self.team_power_score(team, stage_id) * self.archetype_fit(team, archetype, stage_id)
                required = self.required_power(stage_id, substage_index, archetype)
                match_ratio = self.inscription_match_ratio(team)
                quality_ok = self.quality_requirement_ok(team, stage_id)
                required_match = 0.0 if unlocked_slots(int(self.power_targets[stage_id]["ExpectedPlayerLevel"])) <= 0 else required_match_ratio(stage_id)
                if power + 1e-6 < required or match_ratio + 1e-6 < required_match or not quality_ok:
                    report = self.build_block_report(
                        state,
                        team,
                        stage_id,
                        substage_index,
                        archetype,
                        power,
                        required,
                        match_ratio,
                        required_match,
                    )
                    state.block_reports.append(report)
                    state.blocked.append(report.one_line() + f" inscriptions={self.team_inscription_summary(team)}")
                    return state
            state.max_stage_cleared = stage_id
            state.roster_size = len({character.model_id for character in roster})
            if stage_id in {10, 50, 100, 150, 200, 250, 300}:
                state.timeline.append(
                    f"stage {stage_id}: day={state.day} active={state.active_team_id} "
                    f"gold={state.gold:,.0f} draws={state.draws} occupation={self.occupation_summary(state)}"
                )
        return state

    def inscription_match_ratio(self, team: Team) -> float:
        total_slots = sum(sum(member.inscriptions.values()) for member in team.members)
        if total_slots <= 0:
            return 0.0
        matched = sum(member.matched_stats for member in team.members)
        return min(1.0, matched / max(1, total_slots * 3))

    def quality_requirement_ok(self, team: Team, stage_id: int) -> bool:
        floor = quality_floor_for_stage(stage_id)
        if floor != "SSR":
            return True
        total = sum(sum(member.inscriptions.values()) for member in team.members)
        if total <= 0:
            return False
        ssr_plus = sum(
            count
            for member in team.members
            for quality, count in member.inscriptions.items()
            if QUALITY_RANK.get(quality, 0) >= QUALITY_RANK["SSR"]
        )
        required = self.required_ssr_ratio(stage_id)
        return ssr_plus / total >= required

    def required_ssr_ratio(self, stage_id: int) -> float:
        if quality_floor_for_stage(stage_id) != "SSR":
            return 0.0
        if stage_id >= 250:
            return 1.0
        if stage_id >= 200:
            return 0.65
        if stage_id >= 150:
            return 0.35
        return self.early_ssr_ratio

    def team_ssr_counts(self, team: Team) -> tuple[int, int]:
        total = 0
        ssr_plus = 0
        for member in team.members:
            for quality, count in member.inscriptions.items():
                total += int(count)
                if QUALITY_RANK.get(quality, 0) >= QUALITY_RANK["SSR"]:
                    ssr_plus += int(count)
        return ssr_plus, total

    def available_ssr_plus(self, state: SimulationState) -> float:
        return (
            state.main_inscriptions.get("SSR", 0)
            + state.main_inscriptions.get("UR", 0)
            + state.past_inscriptions.get("SSR", 0)
            + state.past_inscriptions.get("UR", 0)
            + state.future_inscriptions.get("SSR", 0)
            + state.future_inscriptions.get("UR", 0)
        )

    def build_block_report(
        self,
        state: SimulationState,
        team: Team,
        stage_id: int,
        substage_index: int,
        archetype: str,
        power: float,
        required: float,
        match_ratio: float,
        required_match: float,
    ) -> BlockReport:
        ssr_plus, total = self.team_ssr_counts(team)
        required_ssr_plus = math.ceil(total * self.required_ssr_ratio(stage_id))
        missing_ssr_plus = max(0, required_ssr_plus - ssr_plus)
        missing_match_points = max(0, math.ceil(total * 3 * required_match) - sum(member.matched_stats for member in team.members))
        return BlockReport(
            stage=stage_id,
            substage=substage_index,
            encounter=encounter_type(stage_id, substage_index),
            archetype=archetype,
            team_id=team.team_id,
            power=power,
            required_power=required,
            match_ratio=match_ratio,
            required_match_ratio=required_match,
            ssr_plus=ssr_plus,
            total_inscriptions=total,
            required_ssr_plus=required_ssr_plus,
            missing_ssr_plus=missing_ssr_plus,
            missing_match_points=missing_match_points,
            available_ssr_plus=self.available_ssr_plus(state),
            occupation_hint=self.block_occupation_hint(state, stage_id),
        )

    def block_occupation_hint(self, state: SimulationState, stage_id: int) -> str:
        if self.mode != "five-team-endgame":
            return "hint=needs_timespace_sources"
        past_avg = 0.0
        past_values = [floor for key, floor in state.occupation.items() if key.startswith("territory_")]
        if past_values:
            past_avg = sum(past_values) / len(past_values)
        future = state.occupation.get("future_time_space_dungeons", 0)
        if stage_id >= 100 and future <= 0:
            return "hint=future_not_occupied"
        if past_avg < 30 and stage_id >= 100:
            return f"hint=past_avg_floor_low({past_avg:.0f})"
        return f"hint=past_avg={past_avg:.0f},future={future}"

    def team_inscription_summary(self, team: Team) -> str:
        counts = Counter()
        for member in team.members:
            counts.update(member.inscriptions)
        return ",".join(f"{quality}:{counts[quality]:.0f}" for quality in ("R", "SR", "SSR", "UR") if counts[quality]) or "none"

    def occupation_summary(self, state: SimulationState) -> str:
        past_full = sum(1 for key, floor in state.occupation.items() if key.startswith("territory_") and floor >= 50)
        future = state.occupation.get("future_time_space_dungeons", 0)
        return f"past_full={past_full}/future={future}"


def print_result(mode: str, state: SimulationState, target_stage: int) -> None:
    print(f"[mode] {mode}")
    print(f"[progress] cleared={state.max_stage_cleared}/{target_stage} day={state.day}")
    print(
        f"[resources] gold_left={state.gold:,.0f} main_gold={state.main_gold:,.0f} "
        f"past_gold={state.past_gold:,.0f} future_gold={state.future_gold:,.0f} "
        f"diamonds={state.diamonds:,.0f} draws={state.draws} roster={state.roster_size}"
    )
    print(
        "[inscriptions] "
        f"main={dict(state.main_inscriptions)} past={dict(state.past_inscriptions)} future={dict(state.future_inscriptions)}"
    )
    print(f"[occupation] {state.occupation}")
    if state.swaps:
        print("[team_swaps]")
        for line in state.swaps[:30]:
            print(line)
        if len(state.swaps) > 30:
            print(f"... {len(state.swaps) - 30} more")
    else:
        print("[team_swaps] none")
    if state.timeline:
        print("[timeline]")
        for line in state.timeline:
            print(line)
    if state.blocked:
        print("[blocked]")
        for line in state.blocked:
            print(line)
        print("[block_gap]")
        for report in state.block_reports:
            print(
                f"missing_ssr_plus={report.missing_ssr_plus}, "
                f"missing_match_points={report.missing_match_points}, "
                f"available_ssr_plus={report.available_ssr_plus:.1f}, "
                f"occupation={report.occupation_hint}"
            )
    else:
        print("[blocked] none")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--mode", choices=["fixed-team", "adaptive-team", "five-team-endgame", "all"], default="all")
    parser.add_argument("--target-stage", type=int, default=300)
    parser.add_argument("--season-days", type=int, default=14)
    parser.add_argument("--seed", type=int, default=20260514)
    parser.add_argument("--early-ssr-ratio", type=float, default=0.0)
    args = parser.parse_args()

    modes = ["fixed-team", "adaptive-team", "five-team-endgame"] if args.mode == "all" else [args.mode]
    for mode in modes:
        sim = FullTowerClearSimulator(args.seed, mode, args.target_stage, args.season_days, args.early_ssr_ratio)
        state = sim.simulate()
        print_result(mode, state, args.target_stage)


if __name__ == "__main__":
    main()
