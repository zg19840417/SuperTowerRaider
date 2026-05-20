from __future__ import annotations

import argparse
import copy
import json
import math
import random
from collections import Counter, defaultdict
from dataclasses import dataclass, field
from pathlib import Path


DATA_DIR = Path("Assets/Resources/GameData/MVP")
ACTION_GAUGE = 1000.0
TANK_TARGET_CHANCE = 0.65


def load_table(name: str):
    with (DATA_DIR / f"{name}.json").open("r", encoding="utf-8-sig") as handle:
        return json.load(handle)


def clamp_skill_level(level: int) -> int:
    return max(0, min(4, int(level)))


def skill_levels_by_character_level(level: int) -> list[int]:
    level = max(1, int(level))
    return [
        3 if level >= 50 else 2 if level >= 20 else 1,
        3 if level >= 60 else 2 if level >= 30 else 1,
        2 if level >= 40 else 1 if level >= 10 else 0,
    ]


def stage_sub_count(stage_id: int) -> int:
    if stage_id <= 4:
        return 2
    if stage_id <= 9:
        return 3
    return 4


def encounter_type(stage_id: int, completed_substages: int) -> str:
    index = min(stage_sub_count(stage_id), max(1, completed_substages + 1))
    count = stage_sub_count(stage_id)
    if index == count:
        return "Boss"
    if (5 <= stage_id <= 9 and index == 2) or (stage_id >= 10 and index == 2):
        return "Elite"
    return "Monster"


def enemy_level_for_unit(stage_id: int, unit_index: int) -> int:
    index = min(4, max(0, int(unit_index)))
    early = {
        1: [1],
        2: [2, 2],
        3: [3, 3, 3],
        4: [4, 4, 4],
        5: [4, 4, 5],
        6: [4, 4, 5, 5],
        7: [4, 5, 5, 5],
        8: [5, 5, 5, 5],
        9: [6, 5, 5, 5],
        10: [6, 6, 5, 5],
        11: [6, 6, 5, 5, 5],
    }.get(stage_id)
    if early and index < len(early):
        return early[index]
    stage = max(1, int(stage_id))
    levels = [6, 6, 5, 5, 5]
    priority = [2, 3, 4, 0, 1]
    for _ in range(stage - 11):
        candidates = [slot for slot in priority if levels[slot] < 60]
        if not candidates:
            break
        slot = min(candidates, key=lambda value: levels[value])
        levels[slot] += 1
    return levels[max(0, min(4, index))]


def monster_unit_budget(stage_id: int) -> int:
    if stage_id == 1:
        return 1
    if stage_id == 2:
        return 2
    if stage_id <= 5:
        return 3
    if stage_id >= 11:
        return 5
    return 4


def monster_quality_plan(stage_id: int, count: int) -> list[str]:
    r, sr, ssr, ur = 5, 1, 0, 0
    if stage_id >= 90:
        r, sr, ssr, ur = 2, 2, 1, 1
    elif stage_id >= 70:
        r, sr, ssr, ur = 3, 1, 1, 1
    elif stage_id >= 50:
        r, sr, ssr, ur = 3, 2, 1, 0
    elif stage_id >= 40:
        r, sr, ssr, ur = 4, 1, 1, 0
    elif stage_id >= 10:
        r, sr, ssr, ur = 4, 2, 0, 0
    result = (["R"] * r + ["SR"] * sr + ["SSR"] * ssr + ["UR"] * ur)[:count]
    while len(result) < count:
        result.append("R")
    return result


def special_enemy_quality(stage_id: int) -> str:
    if stage_id >= 70:
        return "UR"
    return "SSR" if stage_id >= 30 else "SR"


def early_boss_multiplier(stage_id: int) -> float:
    if stage_id <= 1:
        return 0.40
    if stage_id == 2:
        return 0.60
    if stage_id == 3:
        return 0.80
    return 0.90 if stage_id == 4 else 1.0


def profession_plan(rng: random.Random, count: int) -> list[str]:
    if count <= 1:
        return ["Attack"]
    if count == 2:
        return [rng.choice(["Defense", "Support"]), "Attack"]
    if count == 3:
        return ["Defense", "Attack", "Support"]
    if count == 4:
        return ["Defense", "Attack", "Support", rng.choice(["Defense", "Attack", "Support"])]
    extras = ["Defense", "Attack", "Support"]
    first = rng.choice(extras)
    extras.remove(first)
    return ["Defense", "Attack", "Support", first, rng.choice(extras)]


@dataclass
class Unit:
    model_id: str
    side: str
    profession: str
    element: str
    quality: str
    level: int
    row: str
    column: int
    enemy_type: str = ""
    hp: int = 1
    atk: int = 1
    spd: int = 1
    crit_rate: int = 5
    crit_damage: int = 130
    accuracy: int = 0
    resistance: int = 15
    max_hp: int = 1
    gauge: float = 0.0
    cooldowns: dict[str, int] = field(default_factory=dict)
    buffs: list[dict] = field(default_factory=list)
    skill_ids: list[str] = field(default_factory=list)
    skill_levels: dict[str, int] = field(default_factory=dict)
    growth_tag: str = ""

    @property
    def alive(self) -> bool:
        return self.hp > 0


class Sim:
    def __init__(self, intended_skill_levels: bool, seed: int, growth_mode: str = "target", team_mode: str = "fixed"):
        self.rng = random.Random(seed)
        self.models = {x["Id"]: x for x in load_table("character_model") if x.get("Enabled", True)}
        self.init = {x["Id"]: x for x in load_table("character_init_range")}
        self.apt = {x["Id"]: x for x in load_table("character_aptitude_range")}
        self.skills = {x["Id"]: x for x in load_table("skill") if x.get("Enabled", True)}
        self.effects = {x["Id"]: x for x in load_table("skill_effect") if x.get("Enabled", True)}
        self.stages = {x["StageId"]: x for x in load_table("tower_stage")}
        self.power_targets = {x["StageId"]: x for x in load_table("tower_power_target")}
        self.substages = {
            (x["StageId"], x["SubStageIndex"]): x
            for x in load_table("tower_sub_stage")
        }
        self.enemy_groups = defaultdict(list)
        for row in load_table("dungeon_enemy_group"):
            self.enemy_groups[row["GroupId"]].append(row)
        self.enemy_pool = defaultdict(list)
        for row in load_table("tower_enemy_pool"):
            self.enemy_pool[row["PoolId"]].append(row)
        self.boss_groups = defaultdict(list)
        for row in load_table("boss_group"):
            self.boss_groups[row["GroupId"]].append(row)
        self.rewards = {x["StageId"]: x["CharacterModelId"] for x in load_table("tower_boss_character_reward")}
        self.initial = load_table("initial_player_data")
        self.intended_skill_levels = intended_skill_levels
        self.growth_mode = growth_mode
        self.team_mode = team_mode

    def make_unit(
        self,
        model_id: str,
        level: int,
        side: str,
        row: str = "",
        column: int = 0,
        hp_mult: float = 1.0,
        atk_mult: float = 1.0,
        enemy_type: str = "",
        current_hp: int | None = None,
        growth_tag: str = "",
    ) -> Unit:
        model = self.models[model_id]
        init = self.init[model["InitRangeId"]]
        apt = self.apt[model["AptitudeRangeId"]]
        level_mult = math.pow(1.1, max(1, min(50, int(level))) - 1)
        hp = round(init["HpMax"] * level_mult * hp_mult)
        atk = round(init["AtkMax"] * level_mult * atk_mult)
        spd = round(init["SpdMax"])
        unit = Unit(
            model_id=model_id,
            side=side,
            profession=model["Profession"],
            element=model["Element"],
            quality=model["QualityId"],
            level=level,
            row=row or model["DefaultRow"],
            column=column,
            enemy_type=enemy_type,
            hp=max(1, hp),
            max_hp=max(1, hp),
            atk=max(1, atk),
            spd=max(1, spd),
            skill_ids=[x.strip() for x in model["TemplateSkillIds"].split(",") if x.strip()],
            growth_tag=growth_tag,
        )
        levels = skill_levels_by_character_level(level) if self.intended_skill_levels else [0, 0, 0]
        for i, skill_id in enumerate(unit.skill_ids):
            unit.skill_levels[skill_id] = clamp_skill_level(levels[i] if i < len(levels) else 0)
        if current_hp is not None:
            unit.hp = max(0, min(unit.max_hp, current_hp))
        return unit

    def initial_players(self) -> list[Unit]:
        players = []
        for row in self.initial:
            if row.get("DataType") != "Character":
                continue
            for _ in range(max(1, int(row.get("Count", 1)))):
                players.append(self.make_unit(row["RefId"], max(1, row["Level"]), "Player", row["Row"], row["Column"]))
        return players

    def level_players(self, players: list[Unit], level: int) -> list[Unit]:
        result = []
        for old in players:
            fresh = self.make_unit(old.model_id, level, "Player", old.row, old.column, current_hp=None, growth_tag=old.growth_tag)
            result.append(fresh)
        return result

    def apply_expected_growth(self, players: list[Unit], stage_id: int) -> list[Unit]:
        if self.growth_mode == "legacy":
            return players
        target = self.power_targets[stage_id]
        level = int(target["ExpectedPlayerLevel"])
        hp_atk_bonus = max(0.0, float(target.get("ExpectedInscriptionRatingMultiplier", 0)))
        hp_atk_bonus += max(0.0, float(target.get("ExpectedFamilyPrestigeRatingMultiplier", 0)))
        result = []
        for old in players:
            fresh = self.make_unit(
                old.model_id,
                level,
                "Player",
                old.row,
                old.column,
                1.0 + hp_atk_bonus,
                1.0 + hp_atk_bonus,
                current_hp=None,
                growth_tag=f"targetLv{level}+growth{hp_atk_bonus:.3f}",
            )
            result.append(fresh)
        return result

    def maybe_replace_team(self, players: list[Unit], stage_id: int) -> list[Unit]:
        if self.team_mode == "fixed" or stage_id < 10:
            return players
        if self.team_mode not in ("obtainable", "optimistic"):
            return players
        target = self.power_targets[stage_id]
        level = int(target["ExpectedPlayerLevel"])
        hp_atk_bonus = max(0.0, float(target.get("ExpectedInscriptionRatingMultiplier", 0)))
        hp_atk_bonus += max(0.0, float(target.get("ExpectedFamilyPrestigeRatingMultiplier", 0)))
        quality_floor = "SR" if stage_id < 40 else "SSR" if stage_id < 80 else "UR"
        candidates = [
            m for m in self.models.values()
            if m.get("PlayerObtainable")
            and not m.get("IsMonster")
            and quality_rank(m["QualityId"]) >= quality_rank(quality_floor)
            and m["Element"] in ("Water", "Fire", "Wind")
        ]
        if not candidates:
            return players
        picked = self.pick_team_candidates(candidates)
        if not picked:
            return players
        slots = [
            ("Front", 1),
            ("Front", 2),
            ("Back", 1),
            ("Back", 2),
            ("Back", 3),
        ]
        return [
            self.make_unit(
                model["Id"],
                level,
                "Player",
                slots[i][0],
                slots[i][1],
                1.0 + hp_atk_bonus,
                1.0 + hp_atk_bonus,
                growth_tag=f"{self.team_mode}:{quality_floor}",
            )
            for i, model in enumerate(picked[:5])
        ]

    def pick_team_candidates(self, candidates: list[dict]) -> list[dict]:
        by_profession = defaultdict(list)
        for model in candidates:
            by_profession[model["Profession"]].append(model)
        team = []
        for profession in ("Defense", "Attack", "Support", "Attack", "Defense"):
            pool = by_profession.get(profession) or candidates
            pool = sorted(pool, key=lambda m: (quality_rank(m["QualityId"]), self.init[m["InitRangeId"]]["SpdMax"]), reverse=True)
            for model in pool:
                if model["Id"] not in {x["Id"] for x in team}:
                    team.append(model)
                    break
        return team

    def pick_weighted(self, rows: list[dict]) -> dict:
        total = sum(max(0, int(x.get("Weight", 0))) for x in rows)
        if total <= 0:
            return rows[0]
        roll = self.rng.randint(1, total)
        cursor = 0
        for row in rows:
            cursor += max(0, int(row.get("Weight", 0)))
            if roll <= cursor:
                return row
        return rows[-1]

    def create_monster_records(self, stage_id: int, count: int) -> list[dict]:
        pool_id = self.stages[stage_id]["EnemyPoolId"]
        normal_pool = [r for r in self.enemy_pool[pool_id] if self.models[r["CharacterModelId"]]["Element"] not in ("Light", "Dark")]
        normal_pool = normal_pool or self.enemy_pool[pool_id]
        used = set()
        selected = []
        for profession, quality in zip(profession_plan(self.rng, count), monster_quality_plan(stage_id, count)):
            candidates = [
                r for r in normal_pool
                if r["CharacterModelId"] not in used
                and self.models[r["CharacterModelId"]]["Profession"] == profession
                and self.models[r["CharacterModelId"]]["QualityId"] == quality
            ]
            if not candidates:
                candidates = [
                    r for r in normal_pool
                    if self.models[r["CharacterModelId"]]["Profession"] == profession
                    and self.models[r["CharacterModelId"]]["QualityId"] == quality
                ]
            if not candidates:
                candidates = [
                    r for r in normal_pool
                    if r["CharacterModelId"] not in used
                    and self.models[r["CharacterModelId"]]["Profession"] == profession
                ]
            picked = self.pick_weighted(candidates or normal_pool)
            used.add(picked["CharacterModelId"])
            selected.append(picked)
        return selected

    def resolve_slots(self, records: list[dict]) -> list[tuple[str, int]]:
        used = set()
        slots = []
        for record in records:
            model = self.models[record["CharacterModelId"]]
            if model["Profession"] == "Defense" and any(("Front", c) not in used for c in (1, 2, 3)):
                row = "Front"
            else:
                pref = record.get("RowPreference") or model["DefaultRow"]
                row = pref if pref != "Any" and any((pref, c) not in used for c in (1, 2, 3)) else "Front"
                if not any((row, c) not in used for c in (1, 2, 3)):
                    row = "Back"
            col = next((c for c in (1, 2, 3) if (row, c) not in used), 3)
            used.add((row, col))
            slots.append((row, col))
        return slots

    def create_enemies(self, stage_id: int, completed: int) -> list[Unit]:
        substage_index = completed + 1
        substage = self.substages[(stage_id, substage_index)]
        fixed_group_id = str(substage.get("EnemyGroupId") or "")
        if fixed_group_id:
            enemies = []
            for row in sorted(self.enemy_groups[fixed_group_id], key=lambda item: item["SlotIndex"]):
                unit_index = max(0, int(row["SlotIndex"]) - 1)
                level = enemy_level_for_unit(stage_id, unit_index)
                enemies.append(self.make_unit(
                    row["CharacterModelId"],
                    level,
                    "Enemy",
                    row["Row"],
                    row["Column"],
                    substage["EnemyHpMultiplier"] * max(0.01, row["HpMultiplier"]),
                    substage["EnemyAtkMultiplier"] * max(0.01, row["AtkMultiplier"]),
                    row["EnemyType"]))
            return enemies
        typ = encounter_type(stage_id, completed)
        if typ == "Monster":
            records = self.create_monster_records(stage_id, monster_unit_budget(stage_id))
            slots = self.resolve_slots(records)
            enemies = []
            for i, (r, (row, col)) in enumerate(zip(records, slots)):
                level = enemy_level_for_unit(stage_id, i)
                enemies.append(self.make_unit(
                    r["CharacterModelId"],
                    level,
                    "Enemy",
                    row,
                    col,
                    substage["EnemyHpMultiplier"],
                    substage["EnemyAtkMultiplier"],
                    "小怪"))
            return enemies

        special_pool = [
            {"CharacterModelId": m["Id"], "Weight": 100}
            for m in self.models.values()
            if m.get("IsMonster") and m["Element"] in ("Light", "Dark") and m["QualityId"] == special_enemy_quality(stage_id)
        ]
        if not special_pool:
            special_pool = [
                {"CharacterModelId": m["Id"], "Weight": 100}
                for m in self.models.values()
                if m.get("IsMonster") and m["Element"] in ("Light", "Dark")
            ]
        special = self.pick_weighted(special_pool)
        if typ == "Elite":
            level = enemy_level_for_unit(stage_id, 0)
            enemies = [
                self.make_unit(
                    special["CharacterModelId"],
                    level,
                    "Enemy",
                    "Back",
                    2,
                    2.0 * substage["EnemyHpMultiplier"],
                    1.5 * substage["EnemyAtkMultiplier"],
                    "精英")
            ]
            early = 1.0
        else:
            early = early_boss_multiplier(stage_id)
            enemies = []
            stage = self.stages[stage_id]
            boss_group = sorted(self.boss_groups[stage["BossGroupId"]], key=lambda item: item["SlotIndex"])
            for row in boss_group:
                unit_index = max(0, int(row["SlotIndex"]) - 1)
                level = int(row["Level"] or 0) or enemy_level_for_unit(stage_id, unit_index)
                stat_multiplier = max(0.01, float(row.get("StatMultiplier", 1.0)))
                enemies.append(self.make_unit(
                    row["CharacterModelId"],
                    level,
                    "Enemy",
                    row["Row"],
                    row["Column"],
                    2.5 * early * stat_multiplier * substage["EnemyHpMultiplier"],
                    1.75 * early * stat_multiplier * substage["EnemyAtkMultiplier"],
                    "首领"))
        records = self.create_monster_records(stage_id, 2)
        for i, record in enumerate(records[:2]):
            col = 1 if i == 0 else 3
            unit_index = len(enemies)
            level = enemy_level_for_unit(stage_id, unit_index)
            enemies.append(self.make_unit(
                record["CharacterModelId"],
                level,
                "Enemy",
                "Front",
                col,
                early * substage["EnemyHpMultiplier"],
                early * substage["EnemyAtkMultiplier"],
                "小怪"))
        return enemies

    def current_stats(self, unit: Unit) -> tuple[int, int, int]:
        hp, atk, spd = unit.max_hp, unit.atk, unit.spd
        for buff in unit.buffs:
            if buff["turns"] <= 0:
                continue
            if buff["type"] == "AtkPercent":
                atk += round(unit.atk * buff["value"])
            elif buff["type"] == "SpdPercent":
                spd += round(unit.spd * buff["value"])
        return hp, max(1, atk), max(1, spd)

    def current_battle_stats(self, unit: Unit) -> tuple[int, int, int, int, int, int, int]:
        hp, atk, spd = self.current_stats(unit)
        crit_rate = unit.crit_rate + (15 if unit.profession == "Attack" else 0)
        accuracy = unit.accuracy + (15 if unit.profession == "Support" else 0)
        resistance = unit.resistance
        return hp, atk, spd, crit_rate, unit.crit_damage, accuracy, resistance

    def active_skills(self, unit: Unit) -> list[dict]:
        result = []
        for skill_id in unit.skill_ids:
            if unit.skill_levels.get(skill_id, 0) <= 0:
                continue
            skill = self.skills.get(skill_id)
            if skill and skill["SkillCategory"] == "Active" and unit.cooldowns.get(skill_id, 0) <= 0:
                leveled = copy.copy(skill)
                level = unit.skill_levels.get(skill_id, 1)
                leveled["Power"] = resolve_level_value(skill, "Power", level)
                leveled["Cooldown"] = int(resolve_level_value(skill, "Cooldown", level))
                result.append(leveled)
        return result

    def pick_skill(self, unit: Unit) -> dict | None:
        if any(b["type"] == "SkillBlock" and b["turns"] > 0 for b in unit.buffs):
            return None
        candidates = self.active_skills(unit)
        total = sum(max(0, int(s.get("ReleaseChance", 0))) for s in candidates)
        if not candidates or total <= 0:
            return None
        roll = self.rng.randint(1, max(100, total))
        cursor = 0
        for skill in candidates:
            cursor += max(0, int(skill.get("ReleaseChance", 0)))
            if roll <= cursor:
                return skill
        return None

    def alive(self, units: list[Unit]) -> list[Unit]:
        return [u for u in units if u.alive]

    def reachable(self, opponents: list[Unit]) -> list[Unit]:
        alive = self.alive(opponents)
        result = []
        for unit in alive:
            if unit.row == "Front" or not any(x.alive and x.row == "Front" and x.column == unit.column for x in alive):
                result.append(unit)
        return result or alive

    def pick_target(self, actor: Unit, opponents: list[Unit]) -> Unit:
        candidates = self.reachable(opponents)
        tanks = [u for u in candidates if u.profession == "Defense" or self.models[u.model_id].get("RoleType") == "Tank"]
        if tanks and self.rng.random() < TANK_TARGET_CHANCE:
            candidates = tanks
        advantaged = [u for u in candidates if element_advantage(actor.element, u.element)]
        if advantaged:
            candidates = advantaged
        lowest = min(u.hp for u in candidates)
        candidates = [u for u in candidates if u.hp == lowest]
        neutral = [u for u in candidates if not element_advantage(actor.element, u.element) and not element_advantage(u.element, actor.element)]
        if neutral:
            candidates = neutral
        return self.rng.choice(candidates)

    def select_targets(self, actor: Unit, units: list[Unit], target_type: str) -> list[Unit]:
        alive = self.alive(units)
        if not alive:
            return []
        if target_type in ("AllEnemy", "AllAlly"):
            return alive
        if target_type == "Self":
            return [actor]
        if target_type in ("SingleAlly", "LowestHpAlly", "LowestHpAlly2", "LowestHpAlly3"):
            count = 1 if target_type in ("SingleAlly", "LowestHpAlly") else int(target_type[-1])
            return sorted(alive, key=lambda u: u.hp / max(1, u.max_hp))[:count]
        if target_type == "FrontRowEnemy":
            fronts = [u for u in alive if u.row == "Front"]
            return fronts or alive
        return [self.pick_target(actor, units)]

    def effect_chance(self, raw: str) -> tuple[str, float, bool]:
        apply_self = raw.startswith("self:")
        if apply_self:
            raw = raw[len("self:") :]
        if "@" in raw:
            eid, chance = raw.split("@", 1)
            return eid, max(0.0, min(1.0, float(chance) / 100.0)), apply_self
        return raw, 1.0, apply_self

    def apply_effects(self, actor: Unit, targets: list[Unit], skill: dict):
        for raw in [x.strip() for x in skill.get("EffectIds", "").split(",") if x.strip()]:
            eid, chance, apply_self = self.effect_chance(raw)
            effect = self.effects.get(eid)
            if not effect:
                continue
            effect_targets = [actor] if apply_self else targets
            for target in effect_targets:
                if not target.alive or self.rng.random() >= chance:
                    continue
                if effect["EffectKind"] == "Debuff" and target.enemy_type in ("精英", "首领") and effect["EffectType"] in ("Stun", "SkillBlock", "HealBlock", "PoisonPercent"):
                    continue
                if effect["EffectType"] == "ActionGaugePercent":
                    target.gauge = max(0.0, min(ACTION_GAUGE, target.gauge + ACTION_GAUGE * float(effect["Value"])))
                elif effect["EffectKind"] in ("Buff", "Debuff"):
                    target.buffs.append({"kind": effect["EffectKind"], "type": effect["EffectType"], "value": float(effect["Value"]), "turns": max(1, int(skill.get("Duration", 0) or effect["Duration"]))})

    def act(self, actor: Unit, allies: list[Unit], opponents: list[Unit], actions: Counter) -> None:
        if any(b["type"] == "Stun" and b["turns"] > 0 for b in actor.buffs):
            actions["stunned"] += 1
            return
        skill = self.pick_skill(actor)
        if skill is None:
            target = self.pick_target(actor, opponents)
            self.damage(actor, target, 1.0 / 3.0, None)
            actions["basic"] += 1
            return
        actions[skill["Id"]] += 1
        if skill["SkillType"] == "Damage":
            targets = self.select_targets(actor, opponents, skill["TargetType"])
            hits = mechanic_hits(skill)
            hit_power = float(skill["Power"]) / hits if hits > 1 else float(skill["Power"])
            total_damage = 0
            for target in targets:
                for _ in range(hits):
                    if not target.alive:
                        break
                    total_damage += self.damage(actor, target, hit_power, skill)
                    if hits > 1:
                        self.apply_effects(actor, [target], skill)
            if hits <= 1:
                self.apply_effects(actor, targets, skill)
            if "LifestealDamage" in skill.get("Mechanics", "") and total_damage > 0:
                actor.hp = min(actor.max_hp, actor.hp + max(1, round(total_damage * 0.30)))
        elif skill["SkillType"] == "Heal":
            targets = self.select_targets(actor, allies, skill["TargetType"])
            for target in targets:
                base = target.max_hp if skill.get("PowerSource") == "TargetHp" else actor.atk
                target.hp = min(target.max_hp, target.hp + max(1, round(base * float(skill["Power"]) + int(skill.get("FlatValue", 0)))))
            self.apply_effects(actor, targets, skill)
        elif skill["SkillType"] in ("Buff", "Effect"):
            targets = self.select_targets(actor, allies if skill["TargetType"].endswith("Ally") or skill["TargetType"] == "Self" else opponents, skill["TargetType"])
            self.apply_effects(actor, targets, skill)
        elif skill["SkillType"] == "Debuff":
            self.apply_effects(actor, self.select_targets(actor, opponents, skill["TargetType"]), skill)
        actor.cooldowns[skill["Id"]] = max(0, int(skill["Cooldown"]))

    def damage(self, actor: Unit, target: Unit, power: float, skill: dict | None) -> int:
        _, atk, _, crit_rate, crit_damage, _, _ = self.current_battle_stats(actor)
        raw = atk * power + (int(skill.get("FlatValue", 0)) if skill else 0)
        raw *= element_multiplier(actor.element, target.element)
        if self.rng.random() < max(0, crit_rate) / 100:
            raw *= max(1.0, crit_damage / 100)
        damage = max(1, round(raw))
        if target.profession == "Defense" and self.rng.random() < 0.30:
            damage = max(1, damage - max(1, round(damage * 0.5)))
        before = target.hp
        target.hp = max(0, target.hp - damage)
        return before - target.hp

    def tick_round(self, units: list[Unit]) -> None:
        for unit in units:
            for key in list(unit.cooldowns):
                unit.cooldowns[key] = max(0, unit.cooldowns[key] - 1)
            for buff in unit.buffs:
                buff["turns"] -= 1
            unit.buffs = [b for b in unit.buffs if b["turns"] > 0]

    def battle(self, players: list[Unit], enemies: list[Unit], round_limit: int = 200):
        units = players + enemies
        acted = set()
        rounds = 0
        action_count = 0
        actions = Counter()
        while rounds < round_limit and action_count < round_limit * max(1, len(units)) * 50:
            if not self.alive(enemies):
                return True, rounds, actions
            if not self.alive(players):
                return False, rounds, actions
            actor = self.next_actor(units)
            action_count += 1
            actor.gauge = max(0.0, actor.gauge - ACTION_GAUGE)
            allies = players if actor.side == "Player" else enemies
            opponents = enemies if actor.side == "Player" else players
            if self.alive(opponents):
                self.act(actor, allies, opponents, actions)
                if actor.alive and actor.profession == "Support" and self.alive(opponents) and self.rng.random() < 0.15:
                    self.act(actor, allies, opponents, actions)
            acted.add(id(actor))
            if all((not u.alive) or id(u) in acted for u in units):
                rounds += 1
                self.tick_round(units)
                acted.clear()
        return False, rounds, actions

    def next_actor(self, units: list[Unit]) -> Unit:
        while True:
            alive = self.alive(units)
            ready = [u for u in alive if u.gauge >= ACTION_GAUGE]
            if ready:
                return sorted(ready, key=lambda u: (-u.gauge, -self.current_stats(u)[2], u.model_id))[0]
            for unit in alive:
                unit.gauge += max(1, self.current_stats(unit)[2])

    def run_chain(self, target_stage: int = 10):
        players = self.initial_players()
        legion_level = 1
        result = {
            "cleared": False,
            "fail_stage": None,
            "fail_sub": None,
            "fail_type": None,
            "fail_rounds": None,
            "actions": Counter(),
            "rounds": [],
            "player_hp_ratios": [],
            "lineup": [],
        }
        for stage_id in range(1, target_stage + 1):
            players = self.apply_expected_growth(players, stage_id)
            players = self.maybe_replace_team(players, stage_id)
            for completed in range(stage_sub_count(stage_id)):
                enemies = self.create_enemies(stage_id, completed)
                win, rounds, actions = self.battle(players, enemies, 200)
                result["rounds"].append((stage_id, completed + 1, encounter_type(stage_id, completed), rounds, win))
                alive_players = [p for p in players if p.alive]
                hp_ratio = sum(p.hp for p in alive_players) / max(1, sum(p.max_hp for p in players))
                result["player_hp_ratios"].append((stage_id, completed + 1, encounter_type(stage_id, completed), hp_ratio, len(alive_players)))
                result["actions"].update(actions)
                if not win:
                    result["fail_stage"] = stage_id
                    result["fail_sub"] = completed + 1
                    result["fail_type"] = encounter_type(stage_id, completed)
                    result["fail_rounds"] = rounds
                    result["lineup"] = [(p.model_id, p.level, p.hp, p.max_hp) for p in players]
                    return result
                is_boss = encounter_type(stage_id, completed) == "Boss"
                if not is_boss:
                    for player in players:
                        if player.alive:
                            player.hp = min(player.max_hp, player.hp + max(1, round(player.max_hp * 0.20)))
                else:
                    reward = self.rewards.get(stage_id, "")
                    if reward and reward not in [p.model_id for p in players] and len(players) < 5:
                        slot = len(players) + 1
                        model = self.models[reward]
                        row = "Front" if model["Profession"] == "Defense" else "Back"
                        players.append(self.make_unit(reward, legion_level, "Player", row, slot if slot <= 3 else slot - 3))
                    legion_level += 1
                    if self.growth_mode == "legacy":
                        players = self.level_players(players, legion_level)
        result["cleared"] = True
        result["lineup"] = [(p.model_id, p.level, p.hp, p.max_hp) for p in players]
        return result


def mechanic_hits(skill: dict) -> int:
    params = skill.get("MechanicParams", "")
    for token in params.split(";"):
        token = token.strip()
        if token.startswith("hits="):
            try:
                return max(1, int(token.split("=", 1)[1]))
            except ValueError:
                return 1
    return 1


def element_advantage(attacker: str, target: str) -> bool:
    return (attacker, target) in {
        ("Water", "Fire"),
        ("Fire", "Wind"),
        ("Wind", "Water"),
        ("Light", "Dark"),
        ("Dark", "Light"),
    }


def element_multiplier(attacker: str, target: str) -> float:
    if element_advantage(attacker, target):
        return 1.3
    if element_advantage(target, attacker):
        return 0.7
    return 1.0


def quality_rank(quality: str) -> int:
    return {
        "N": 0,
        "R": 1,
        "SR": 2,
        "SSR": 3,
        "UR": 4,
        "LE": 5,
        "SP": 6,
    }.get(quality, 0)


def resolve_level_value(row: dict, prefix: str, level: int):
    if level <= 1:
        return row.get(f"{prefix}Level1") or row.get(prefix) or 0
    if level == 2:
        return row.get(f"{prefix}Level2") or row.get(prefix) or 0
    if level == 3:
        return row.get(f"{prefix}Level3") or row.get(f"{prefix}Level2") or row.get(prefix) or 0
    return (
        row.get(f"{prefix}Level4")
        or row.get(f"{prefix}Level3")
        or row.get(f"{prefix}Level2")
        or row.get(prefix)
        or 0
    )


def audit_tables() -> list[str]:
    substages = load_table("tower_sub_stage")
    power_targets = {x["StageId"]: x for x in load_table("tower_power_target")}
    boss_groups = load_table("boss_group")
    messages: list[str] = []

    for stage_id in range(1, 301):
        rows = [x for x in substages if x["StageId"] == stage_id]
        if len(rows) != stage_sub_count(stage_id):
            messages.append(f"[配置] 第 {stage_id} 层小关数 {len(rows)} 与路线规则 {stage_sub_count(stage_id)} 不一致")

    for stage_id in range(2, 301):
        prev = [x for x in substages if x["StageId"] == stage_id - 1][-1]
        curr = [x for x in substages if x["StageId"] == stage_id][-1]
        hp_jump = curr["EnemyHpMultiplier"] / max(0.0001, prev["EnemyHpMultiplier"])
        atk_jump = curr["EnemyAtkMultiplier"] / max(0.0001, prev["EnemyAtkMultiplier"])
        if hp_jump >= 1.2 or atk_jump >= 1.2:
            messages.append(
                f"[强度台阶] 第 {stage_id} 层 Boss 倍率跳变：HP x{hp_jump:.2f}，ATK x{atk_jump:.2f}"
            )

    for stage_id in range(2, 301):
        prev = power_targets[stage_id - 1]
        curr = power_targets[stage_id]
        team_jump = curr["ExpectedTeamPower"] / max(0.0001, prev["ExpectedTeamPower"])
        if team_jump >= 1.3:
            messages.append(
                f"[成长台阶] 第 {stage_id} 层预期队伍评分跳变 x{team_jump:.2f}："
                f"{prev['ExpectedTeamPower']:.0f} -> {curr['ExpectedTeamPower']:.0f}"
            )

    for stage_id in range(292, 301):
        row = [x for x in substages if x["StageId"] == stage_id][-1]
        if abs(row["EnemyHpMultiplier"] - substages[-1]["EnemyHpMultiplier"]) < 0.0001:
            continue
        break
    else:
        messages.append("[后期平台] 292-300 层 Boss 倍率基本相同，终局 9 层缺少数值递进。")

    return messages


def expected_currency_for_stage(stage_id: int) -> tuple[float, float, int]:
    gold = 0.0
    diamond = 0.0
    fights = stage_sub_count(stage_id)
    ratio = tower_first_repeat_reward_ratio(stage_id)
    for completed in range(fights):
        typ = encounter_type(stage_id, completed)
        if typ in ("Monster", "Elite"):
            gold += (stage_id + 9) * ratio
            diamond += 0.05 * 2
        elif typ == "Boss":
            gold += (stage_id + 9) * ratio
            diamond += 100
    return gold, diamond, fights


def tower_first_repeat_reward_ratio(stage_id: int, max_stage: int = 300) -> float:
    progress = 0 if max_stage <= 1 else (max(1, min(max_stage, stage_id)) - 1) / (max_stage - 1)
    return 10 + progress * 90


def audit_economy(target_stage: int, seconds_per_fight: float) -> list[str]:
    exp_rows = {x["Level"]: x for x in load_table("character_exp")}
    power_targets = {x["StageId"]: x for x in load_table("tower_power_target")}
    max_character_level = max(exp_rows)
    total_to_max_one = exp_rows[max_character_level]["TotalExp"]
    total_to_max_team = total_to_max_one * 5
    total_gold = 0.0
    total_diamond = 0.0
    total_fights = 0
    affordable_full_max_stage = None
    affordable_full_max_fights = 0
    messages = [
        f"[升级成本] 单角色 1->{max_character_level} 需要 {total_to_max_one:,} 金币；5 人全 {max_character_level} 需要 {total_to_max_team:,} 金币。"
    ]

    checkpoints = [10, 25, 50, 75, 100, 150, 200, 250, 300]
    checkpoint_rows = []
    for stage_id in range(1, target_stage + 1):
        gold, diamond, fights = expected_currency_for_stage(stage_id)
        total_gold += gold
        total_diamond += diamond
        total_fights += fights
        if affordable_full_max_stage is None and total_gold >= total_to_max_team:
            affordable_full_max_stage = stage_id
            affordable_full_max_fights = total_fights
        if stage_id in checkpoints:
            expected_level = power_targets[stage_id]["ExpectedPlayerLevel"]
            needed = exp_rows[expected_level]["TotalExp"] * 5
            gap = needed - total_gold
            checkpoint_rows.append(
                f"{stage_id}层:收入金币{total_gold:,.0f}/需{needed:,}/差{gap:,.0f}, 钻石{total_diamond:,.0f}"
            )

    messages.append("[首通进度] " + "；".join(checkpoint_rows))
    gap_to_max = total_to_max_team - total_gold
    if affordable_full_max_stage is not None:
        messages.append(
            f"[全 {max_character_level} 可负担点] 不算初始 GM 金币，首通累计到约第 {affordable_full_max_stage} 层时，"
            f"自然金币首次足够 5 人全 {max_character_level}；纯首通战斗时间约 {format_duration(affordable_full_max_fights * seconds_per_fight)}。"
        )
    if gap_to_max > 0:
        avg_repeat_gold = max(1.0, target_stage + 9)
        repeat_fights = math.ceil(gap_to_max / avg_repeat_gold)
        repeat_seconds = repeat_fights * seconds_per_fight
        messages.append(
            f"[金币缺口] 首通到 {target_stage} 层预计金币 {total_gold:,.0f}，距离 5 人全 {max_character_level} 仍差 {gap_to_max:,.0f}。"
            f"按刷当前最高层小怪每场约 {avg_repeat_gold:.0f} 金币，需要约 {repeat_fights:,} 场。"
        )
        messages.append(
            f"[时间估算] 首通战斗 {total_fights:,} 场，按 {seconds_per_fight:.0f}s/场约 {format_duration(total_fights * seconds_per_fight)}；"
            f"补金币约 {format_duration(repeat_seconds)}；合计约 {format_duration(total_fights * seconds_per_fight + repeat_seconds)}。"
        )
    else:
        surplus = -gap_to_max
        messages.append(
            f"[金币压力] 首通到 {target_stage} 层预计金币 {total_gold:,.0f}，足够 5 人全 {max_character_level}，盈余约 {surplus:,.0f}。"
        )
        messages.append(
            f"[时间估算] 首通战斗 {total_fights:,} 场，按 {seconds_per_fight:.0f}s/场约 {format_duration(total_fights * seconds_per_fight)}。"
        )
    messages.append(
        f"[钻石收入] 排除初始 GM 钻石，首通到 {target_stage} 层期望获得约 {total_diamond:,.0f} 钻。"
        f"按十连 900 钻约 {total_diamond / 900:.1f} 次十连。"
    )
    ratio_points = [1, 50, 100, 150, 200, 250, min(300, max(1, target_stage))]
    reward_ratios = []
    for stage_id in dict.fromkeys(ratio_points):
        ratio = tower_first_repeat_reward_ratio(stage_id)
        repeat_gold = stage_id + 9
        first_gold = round(repeat_gold * ratio)
        repeat_inscription = 1.0 / ratio
        reward_ratios.append(
            f"{stage_id}层 {ratio:.1f}:1，首通金币约{first_gold}/重复金币{repeat_gold}/首通印记100%/重复印记{repeat_inscription:.2%}"
        )
    messages.append("[首通/重复差距] " + "；".join(reward_ratios))
    return messages


def format_duration(seconds: float) -> str:
    seconds = max(0, int(round(seconds)))
    hours = seconds // 3600
    minutes = (seconds % 3600) // 60
    if hours <= 0:
        return f"{minutes} 分钟"
    return f"{hours} 小时 {minutes} 分钟"


def summarize(runs: list[dict]) -> dict:
    clears = sum(1 for x in runs if x["cleared"])
    fail_counter = Counter((x["fail_stage"], x["fail_sub"]) for x in runs if not x["cleared"])
    fail_detail_counter = Counter(
        (x["fail_stage"], x["fail_sub"], x.get("fail_type"), x.get("fail_rounds"))
        for x in runs
        if not x["cleared"]
    )
    stage_reach = Counter()
    for run in runs:
        if run["cleared"]:
            stage_reach[11] += 1
        else:
            stage_reach[run["fail_stage"]] += 1
    avg_rounds = defaultdict(list)
    avg_hp_ratio = defaultdict(list)
    alive_counts = defaultdict(list)
    for run in runs:
        for stage_id, sub, typ, rounds, win in run["rounds"]:
            avg_rounds[(stage_id, sub, typ)].append(rounds)
        for stage_id, sub, typ, hp_ratio, alive_count in run.get("player_hp_ratios", []):
            avg_hp_ratio[(stage_id, sub, typ)].append(hp_ratio)
            alive_counts[(stage_id, sub, typ)].append(alive_count)
    pressure = []
    for key, ratios in avg_hp_ratio.items():
        pressure.append((
            sum(ratios) / len(ratios),
            sum(alive_counts[key]) / len(alive_counts[key]),
            sum(avg_rounds[key]) / len(avg_rounds[key]),
            key,
        ))
    pressure.sort(key=lambda x: (x[0], x[1], -x[2]))
    return {
        "runs": len(runs),
        "clears": clears,
        "clear_rate": clears / max(1, len(runs)),
        "fail_counter": fail_counter,
        "first_fail": fail_counter.most_common(5),
        "fail_details": fail_detail_counter.most_common(10),
        "avg_rounds": {k: sum(v) / len(v) for k, v in avg_rounds.items()},
        "pressure": pressure[:10],
        "actions": sum((x["actions"] for x in runs), Counter()).most_common(20),
    }


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--runs", type=int, default=200)
    parser.add_argument("--target-stage", type=int, default=10)
    parser.add_argument("--seed", type=int, default=20260507)
    parser.add_argument("--include-zero-skill-baseline", action="store_true")
    parser.add_argument("--audit", action="store_true")
    parser.add_argument("--growth-mode", choices=["target", "legacy"], default="target")
    parser.add_argument("--team-mode", choices=["fixed", "obtainable", "optimistic"], default="fixed")
    parser.add_argument("--economy", action="store_true")
    parser.add_argument("--seconds-per-fight", type=float, default=12.0)
    args = parser.parse_args()

    if args.audit:
        print("[table_audit]")
        for message in audit_tables():
            print(message)
    if args.economy:
        print("[economy_audit]")
        for message in audit_economy(args.target_stage, args.seconds_per_fight):
            print(message)

    modes = [True]
    if args.include_zero_skill_baseline:
        modes.insert(0, False)
    if args.runs <= 0:
        return

    for intended in modes:
        runs = []
        for i in range(args.runs):
            runs.append(Sim(intended, args.seed + i, args.growth_mode, args.team_mode).run_chain(args.target_stage))
        summary = summarize(runs)
        label = "current_skill_levels" if intended else "zero_skill_baseline"
        print(f"\n[{label}]")
        print(f"runs={summary['runs']} clears={summary['clears']} clear_rate={summary['clear_rate']:.1%}")
        print("top_fail_points=" + ", ".join([f"{k[0]}-{k[1]}:{v}" for k, v in summary["first_fail"]]) if summary["first_fail"] else "top_fail_points=none")
        print("fail_details=" + ", ".join(
            [
                f"{k[0]}-{k[1]} {k[2]} rounds={k[3]}:{v}"
                for k, v in summary["fail_details"]
            ]
        ) if summary["fail_details"] else "fail_details=none")
        print("top_actions=" + ", ".join([f"{k}:{v}" for k, v in summary["actions"][:12]]))
        print("pressure_points=" + ", ".join(
            [
                f"{key[0]}-{key[1]} {key[2]}:hp={hp:.0%},alive={alive:.1f},rounds={rounds:.1f}"
                for hp, alive, rounds, key in summary["pressure"]
            ]
        ))
        print("avg_rounds_first_10=")
        for key in sorted(summary["avg_rounds"])[:20]:
            stage_id, sub, typ = key
            print(f"  {stage_id}-{sub} {typ}: {summary['avg_rounds'][key]:.1f}")


if __name__ == "__main__":
    main()
