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


def awakening_skill_levels(awakening_level: int) -> list[int]:
    if awakening_level >= 9:
        return [2, 2, 2]
    if awakening_level >= 7:
        return [2, 2, 1]
    if awakening_level >= 5:
        return [2, 1, 1]
    if awakening_level >= 3:
        return [1, 1, 1]
    if awakening_level >= 1:
        return [1, 1, 0]
    return [1, 0, 0]


def enemy_awakening_by_level(level: int) -> int:
    return min(9, max(1, level) // 10)


def stat_multiplier_by_awakening(awakening_level: int) -> float:
    return 1.0 + (max(0, awakening_level) // 2) * 0.05


def stage_sub_count(stage_id: int) -> int:
    if stage_id <= 2:
        return 2
    if stage_id <= 4:
        return 3
    if stage_id <= 9:
        return 4
    return 5


def encounter_type(stage_id: int, completed_substages: int) -> str:
    index = min(stage_sub_count(stage_id), max(1, completed_substages + 1))
    count = stage_sub_count(stage_id)
    if index == count:
        return "Boss"
    if (5 <= stage_id <= 9 and index == 2) or (stage_id >= 10 and index == 3):
        return "Elite"
    return "Monster"


def encounter_level(stage_id: int, completed_substages: int) -> int:
    index = min(stage_sub_count(stage_id), max(1, completed_substages + 1))
    if stage_id <= 1:
        return 1
    if stage_id == 2:
        return 1 if index == 1 else 2
    if stage_id <= 4:
        return stage_id - 2 if index == 1 else stage_id - 1 if index == 2 else stage_id
    if stage_id <= 9:
        if index == 1:
            return stage_id - 3
        if index == 2:
            return stage_id - 1
        return stage_id - 2 if index == 3 else stage_id
    if index == 1:
        return stage_id - 4
    if index == 2:
        return stage_id - 3
    if index == 3:
        return stage_id - 1
    return stage_id - 2 if index == 4 else stage_id


def monster_unit_budget(stage_id: int) -> int:
    return max(1, stage_id) if stage_id <= 4 else 5


def monster_quality_plan(stage_id: int, count: int) -> list[str]:
    r, sr, ssr = 5, 1, 0
    if stage_id >= 90:
        r, sr, ssr = 2, 2, 2
    elif stage_id >= 70:
        r, sr, ssr = 2, 3, 1
    elif stage_id >= 50:
        r, sr, ssr = 3, 2, 1
    elif stage_id >= 30:
        r, sr, ssr = 4, 1, 1
    elif stage_id >= 10:
        r, sr, ssr = 4, 2, 0
    result = (["R"] * r + ["SR"] * sr + ["SSR"] * ssr)[:count]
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
    crit_rate: int = 15
    crit_damage: int = 150
    accuracy: int = 0
    resistance: int = 15
    max_hp: int = 1
    gauge: float = 0.0
    cooldowns: dict[str, int] = field(default_factory=dict)
    buffs: list[dict] = field(default_factory=list)
    skill_ids: list[str] = field(default_factory=list)
    skill_levels: dict[str, int] = field(default_factory=dict)

    @property
    def alive(self) -> bool:
        return self.hp > 0


class Sim:
    def __init__(self, intended_skill_levels: bool, seed: int):
        self.rng = random.Random(seed)
        self.models = {x["Id"]: x for x in load_table("character_model") if x.get("Enabled", True)}
        self.init = {x["Id"]: x for x in load_table("character_init_range")}
        self.apt = {x["Id"]: x for x in load_table("character_aptitude_range")}
        self.skills = {x["Id"]: x for x in load_table("skill") if x.get("Enabled", True)}
        self.effects = {x["Id"]: x for x in load_table("skill_effect") if x.get("Enabled", True)}
        self.stages = {x["StageId"]: x for x in load_table("tower_stage")}
        self.enemy_mult = {x["Level"]: x for x in load_table("enemy_level_stat_multiplier")}
        self.enemy_pool = defaultdict(list)
        for row in load_table("tower_enemy_pool"):
            self.enemy_pool[row["PoolId"]].append(row)
        self.rewards = {x["StageId"]: x["CharacterModelId"] for x in load_table("tower_boss_character_reward")}
        self.initial = load_table("initial_player_data")
        self.intended_skill_levels = intended_skill_levels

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
    ) -> Unit:
        model = self.models[model_id]
        init = self.init[model["InitRangeId"]]
        apt = self.apt[model["AptitudeRangeId"]]
        t = max(0.0, min(1.0, (max(1, level) - 1) / 98.0))
        awakening = enemy_awakening_by_level(level) if side == "Enemy" else 0
        awaken_mult = stat_multiplier_by_awakening(awakening)
        hp = round((init["HpMax"] + (apt["HpAptMax"] - init["HpMax"]) * t) * hp_mult * awaken_mult)
        atk = round((init["AtkMax"] + (apt["AtkAptMax"] - init["AtkMax"]) * t) * atk_mult * awaken_mult)
        spd = round(init["SpdMax"] + (apt["SpdAptMax"] - init["SpdMax"]) * t)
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
        )
        levels = awakening_skill_levels(awakening) if self.intended_skill_levels else [0, 0, 0]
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
            fresh = self.make_unit(old.model_id, level, "Player", old.row, old.column, current_hp=None)
            result.append(fresh)
        return result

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
        level = encounter_level(stage_id, completed)
        mult = self.enemy_mult[level]
        typ = encounter_type(stage_id, completed)
        if typ == "Monster":
            records = self.create_monster_records(stage_id, monster_unit_budget(stage_id))
            slots = self.resolve_slots(records)
            return [
                self.make_unit(r["CharacterModelId"], level, "Enemy", row, col, mult["HpMultiplier"], mult["AtkMultiplier"], "小怪")
                for r, (row, col) in zip(records, slots)
            ]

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
            enemies = [
                self.make_unit(special["CharacterModelId"], level, "Enemy", "Back", 2, 2.0 * mult["HpMultiplier"], 1.5 * mult["AtkMultiplier"], "精英")
            ]
            early = 1.0
        else:
            early = early_boss_multiplier(stage_id)
            enemies = [
                self.make_unit(special["CharacterModelId"], level, "Enemy", "Back", 2, 2.5 * early * mult["HpMultiplier"], 1.75 * early * mult["AtkMultiplier"], "首领")
            ]
        records = self.create_monster_records(stage_id, 2)
        for i, record in enumerate(records[:2]):
            col = 1 if i == 0 else 3
            enemies.append(self.make_unit(record["CharacterModelId"], level, "Enemy", "Front", col, early * mult["HpMultiplier"], early * mult["AtkMultiplier"], "小怪"))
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

    def active_skills(self, unit: Unit) -> list[dict]:
        result = []
        for skill_id in unit.skill_ids:
            if unit.skill_levels.get(skill_id, 0) <= 0:
                continue
            skill = self.skills.get(skill_id)
            if skill and skill["SkillCategory"] == "Active" and unit.cooldowns.get(skill_id, 0) <= 0:
                leveled = copy.copy(skill)
                level = unit.skill_levels.get(skill_id, 1)
                leveled["Power"] = skill["PowerLevel1"] if level <= 1 else skill["PowerLevel2"]
                leveled["Cooldown"] = skill["CooldownLevel1"] if level <= 1 else skill["CooldownLevel2"]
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
                    target.buffs.append({"kind": effect["EffectKind"], "type": effect["EffectType"], "value": float(effect["Value"]), "turns": max(1, int(effect["Duration"]))})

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
        _, atk, _ = self.current_stats(actor)
        raw = atk * power + (int(skill.get("FlatValue", 0)) if skill else 0)
        raw *= element_multiplier(actor.element, target.element)
        if actor.profession == "Attack" and self.rng.random() < 0.15:
            raw *= 1.5
        if target.profession == "Defense" and not (skill and "IgnoreDefense" in skill.get("Mechanics", "")):
            raw *= 0.7
        damage = max(1, round(raw))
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
            "actions": Counter(),
            "rounds": [],
            "lineup": [],
        }
        for stage_id in range(1, target_stage + 1):
            for completed in range(stage_sub_count(stage_id)):
                enemies = self.create_enemies(stage_id, completed)
                win, rounds, actions = self.battle(players, enemies, 200)
                result["rounds"].append((stage_id, completed + 1, encounter_type(stage_id, completed), rounds, win))
                result["actions"].update(actions)
                if not win:
                    result["fail_stage"] = stage_id
                    result["fail_sub"] = completed + 1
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
        return 1.2
    if element_advantage(target, attacker):
        return 0.8
    return 1.0


def summarize(runs: list[dict]) -> dict:
    clears = sum(1 for x in runs if x["cleared"])
    fail_counter = Counter((x["fail_stage"], x["fail_sub"]) for x in runs if not x["cleared"])
    stage_reach = Counter()
    for run in runs:
        if run["cleared"]:
            stage_reach[11] += 1
        else:
            stage_reach[run["fail_stage"]] += 1
    avg_rounds = defaultdict(list)
    for run in runs:
        for stage_id, sub, typ, rounds, win in run["rounds"]:
            avg_rounds[(stage_id, sub, typ)].append(rounds)
    return {
        "runs": len(runs),
        "clears": clears,
        "clear_rate": clears / max(1, len(runs)),
        "fail_counter": fail_counter,
        "first_fail": fail_counter.most_common(5),
        "avg_rounds": {k: sum(v) / len(v) for k, v in avg_rounds.items()},
        "actions": sum((x["actions"] for x in runs), Counter()).most_common(20),
    }


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--runs", type=int, default=200)
    parser.add_argument("--target-stage", type=int, default=10)
    parser.add_argument("--seed", type=int, default=20260507)
    parser.add_argument("--include-zero-skill-baseline", action="store_true")
    args = parser.parse_args()

    modes = [True]
    if args.include_zero_skill_baseline:
        modes.insert(0, False)

    for intended in modes:
        runs = []
        for i in range(args.runs):
            runs.append(Sim(intended, args.seed + i).run_chain(args.target_stage))
        summary = summarize(runs)
        label = "current_skill_levels" if intended else "zero_skill_baseline"
        print(f"\n[{label}]")
        print(f"runs={summary['runs']} clears={summary['clears']} clear_rate={summary['clear_rate']:.1%}")
        print("top_fail_points=" + ", ".join([f"{k[0]}-{k[1]}:{v}" for k, v in summary["first_fail"]]) if summary["first_fail"] else "top_fail_points=none")
        print("top_actions=" + ", ".join([f"{k}:{v}" for k, v in summary["actions"][:12]]))
        print("avg_rounds_first_10=")
        for key in sorted(summary["avg_rounds"])[:20]:
            stage_id, sub, typ = key
            print(f"  {stage_id}-{sub} {typ}: {summary['avg_rounds'][key]:.1f}")


if __name__ == "__main__":
    main()
