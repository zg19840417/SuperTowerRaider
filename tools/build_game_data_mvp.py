from pathlib import Path

from collections import Counter
import csv
import json
import math
import re
import statistics

from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill


OUT_DIR = Path("docs/数据表/templates")
OUT_PATH = OUT_DIR / "GameData_MVP.xlsx"
ORIGINAL_CHARACTER_ARCHIVE_PATH = Path("docs/策划/原作最终形态角色档案.csv")
HP_ATK_GLOBAL_SCALE = 0.2
HP_ATTRIBUTE_POINT_VALUE_LEVEL_1 = 3.0
HP_ATTRIBUTE_POINT_VALUE_LEVEL_MAX = 6.0
LEVEL_ONE_TARGET_RATING = 100.0
MAX_CHARACTER_LEVEL = 99
MAX_TOWER_ENEMY_LEVEL = MAX_CHARACTER_LEVEL
ORIGIN_TOWER_MAX_STAGE = 200
ELEMENT_TOWER_MAX_STAGE = 300
LEVEL_ONE_TOTAL_ATTRIBUTE_POINTS = 230.0
TOWER_MIN_ENEMY_POWER_MULTIPLIER = 0.5
TOWER_EARLY_ENEMY_POWER_MULTIPLIERS = {
    1: (0.70, 0.60),
    2: (0.72, 0.62),
    3: (0.74, 0.64),
    4: (0.76, 0.66),
    5: (0.80, 0.70),
    6: (0.84, 0.74),
    7: (1.02, 0.94),
    8: (1.06, 0.98),
    9: (1.10, 1.02),
    10: (1.14, 1.06),
    11: (1.18, 1.10),
    12: (1.22, 1.14),
}
ORIGINAL_MEDIAN_LEVEL_HP_ATK_GROWTH_RATE = 0.0127
TARGET_MEDIAN_LEVEL_HP_ATK_GROWTH_RATE = 0.02
FIRST_DECADE_LEVEL_HP_ATK_GROWTH_RATE = 0.50
LAST_DECADE_LEVEL_HP_ATK_GROWTH_RATE = 1.00
INITIAL_HP_ATK_SCALE = 0.50
ORIGINAL_SELF_MAX_HP_DAMAGE_HP_ATK_RATIO = 15.0
SELF_MAX_HP_DAMAGE_RATIO_SCALE = ORIGINAL_SELF_MAX_HP_DAMAGE_HP_ATK_RATIO / HP_ATTRIBUTE_POINT_VALUE_LEVEL_MAX
SELF_MAX_HP_DAMAGE_RATIO_2 = 0.02 * SELF_MAX_HP_DAMAGE_RATIO_SCALE
SELF_MAX_HP_DAMAGE_RATIO_3 = 0.03 * SELF_MAX_HP_DAMAGE_RATIO_SCALE
SELF_MAX_HP_DAMAGE_RATIO_4 = 0.04 * SELF_MAX_HP_DAMAGE_RATIO_SCALE
ATTACK_LEVEL_MAX_MULTIPLIER = 6.0
SPEED_LEVEL_MAX_MULTIPLIER = 1.15
CARD_POWER_DISPLAY_SCALE = 0.0001
ATK_PANEL_SCALE = 3
ATTACK_POWER_SCALE = 1 / ATK_PANEL_SCALE
SKILL_DAMAGE_NORMALIZATION_SCALE = 1.291
RATING_SCORE_SCALE = 0.0001
DEFAULT_CRIT_RATE_PERCENT = 0
DEFAULT_CRIT_DAMAGE_PERCENT = 130
DEFAULT_MASTERY_PERCENT = 0
MAX_MASTERY_PERCENT = 100
DEFAULT_ACCURACY_PERCENT = 0
DEFAULT_RESISTANCE_PERCENT = 0
CODEX_DISPLAY_LEVEL = MAX_CHARACTER_LEVEL
CODEX_DISPLAY_SKILL_LEVEL = 3


def load_original_defense_archive():
    result = {}
    if not ORIGINAL_CHARACTER_ARCHIVE_PATH.exists():
        return result
    with ORIGINAL_CHARACTER_ARCHIVE_PATH.open("r", encoding="utf-8-sig", newline="") as file:
        for row in csv.DictReader(file):
            model_id = str(row.get("CharacterModelId") or "").strip()
            if not model_id:
                continue
            try:
                base_def = float(row.get("OriginalBaseDef") or 0)
                max_def = float(row.get("OriginalMaxDef") or 0)
            except (TypeError, ValueError):
                continue
            if base_def > 0 and max_def > 0:
                result[model_id] = (base_def, max_def)
    return result


ORIGINAL_DEFENSE_ARCHIVE = load_original_defense_archive()
SKILL_EV_TARGETS = {
    1: {1: 100, 2: 112, 3: 124, 4: 136},
    2: {1: 125, 2: 145, 3: 165, 4: 185},
    3: {1: 150, 2: 176, 3: 203, 4: 230},
}
SKILL_EV_DAMAGE_SCALE = 0.01
SKILL_EV_EFFECT_UNLOCK_RATES = {
    1: (0.0, 0.35, 0.70, 1.00),
    2: (0.35, 0.55, 0.78, 1.00),
    3: (0.45, 0.62, 0.82, 1.00),
}
SKILL_BUDGET_AUDIT_LEVELS = (1, 3, 5, 10, 99)
SKILL_BUDGET_STARTER_CORE_IDS = {
    "char_sw_wind_vagabond",
    "char_sw_fire_hellhound",
    "char_sw_water_howl",
    "char_sw_fire_warbear",
    "char_sw_wind_imp",
}
ATTRIBUTE_BALANCE = {
    "hp_attribute_point_value_level_max": HP_ATTRIBUTE_POINT_VALUE_LEVEL_MAX,
    "median_total_points": 1800,
}
QUALITY_BASE_RATING_TARGETS = {
    "R": 100,
    "SR": 100,
    "SSR": 100,
    "UR": 100,
    "LE": 100,
}
def decade_growth_rate_for_level(target_level):
    target_level = max(10, min(90, int(target_level)))
    progress = (target_level - 10) / 80
    return FIRST_DECADE_LEVEL_HP_ATK_GROWTH_RATE + (
        LAST_DECADE_LEVEL_HP_ATK_GROWTH_RATE - FIRST_DECADE_LEVEL_HP_ATK_GROWTH_RATE) * progress


def decade_growth_multiplier_for_level(level):
    level = max(1, min(MAX_CHARACTER_LEVEL, int(level)))
    multiplier = 1.0
    for target_level in range(10, level + 1, 10):
        multiplier *= 1 + decade_growth_rate_for_level(target_level)
    return multiplier


R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER = (
    (1 + TARGET_MEDIAN_LEVEL_HP_ATK_GROWTH_RATE) ** (MAX_CHARACTER_LEVEL - 1)
    * decade_growth_multiplier_for_level(MAX_CHARACTER_LEVEL)
)
QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIERS = {
    quality_id: R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER * math.sqrt(QUALITY_BASE_RATING_TARGETS["R"] / target)
    for quality_id, target in QUALITY_BASE_RATING_TARGETS.items()
}
PROFESSION_LEVEL_ONE_HP_SHARE_RANGE = {
    "Defense": (0.60, 0.75),
    "Support": (0.40, 0.60),
    "Attack": (0.25, 0.40),
}
PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS = {
    profession: {
        quality_id: (round((low + high) * 50), round((2 - low - high) * 50))
        for quality_id in QUALITY_BASE_RATING_TARGETS
    }
    for profession, (low, high) in PROFESSION_LEVEL_ONE_HP_SHARE_RANGE.items()
}
FIRST_RELEASE_ORDER_MAX = 19300
SWARFARM_MONSTERS_PATH = Path("generated/audit/original_vs_current/swarfarm_monsters.json")
ORIGINAL_EFFECT_NAME_BY_EFFECT_ID = {
    "effect_atk_up_30": "Increase ATK",
    "effect_crit_rate_up_30": "暴击",
    "effect_atk_down_30": "Decrease ATK",
    "effect_spd_up_30": "Increase ATK SPD",
    "effect_spd_down_30": "Decrease ATK SPD",
    "effect_def_up_40": "Guard",
    "effect_def_down_35": "Vulnerable",
    "effect_vulnerable_20": "Vulnerable",
    "effect_shield_wall_30": "Damage Reduction",
    "effect_glancing_1": "Glancing",
    "effect_guard_15": "Guard",
    "effect_endure_1": "Endure",
    "effect_shield_20": "Shield",
    "effect_regen_10": "Continuous Recovery",
    "effect_poison_10": "Continuous Damage",
    "effect_cleanse_1": "Cleanse",
    "effect_stun_1": "Stun",
    "effect_skill_block_1": "Silence",
    "effect_heal_block_1": "Unrecoverable",
    "effect_buff_block_2": "Beneficial Effects Blocked",
    "effect_gauge_up_30": "Increase ATB",
    "effect_gauge_up_15": "Increase ATB",
    "effect_gauge_up_10": "Increase ATB",
    "effect_gauge_up_20": "Increase ATB",
    "effect_gauge_up_25": "Increase ATB",
    "effect_gauge_up_35": "Increase ATB",
    "effect_gauge_up_50": "Increase ATB",
    "effect_gauge_up_100": "Increase ATB",
    "effect_gauge_down_30": "Decrease ATB",
    "effect_gauge_down_10": "Decrease ATB",
    "effect_gauge_down_15": "Decrease ATB",
    "effect_gauge_down_20": "Decrease ATB",
    "effect_gauge_down_25": "Decrease ATB",
    "effect_gauge_down_50": "Decrease ATB",
    "effect_gauge_down_75": "Decrease ATB",
    "effect_immunity_2": "Immunity",
    "effect_invincible_1": "Invincibility",
    "effect_dispel_buff_1": "Remove Beneficial Effect",
    "effect_reduce_cooldown_1": "Decrease Cooltime",
    "effect_team_up_1": "Ally Attack",
}
PLAYER_QUALITY_STAT_VALUE_MULTIPLIER = {
    "R": 1.0,
    "SR": 1.0,
    "SSR": 1.0,
    "UR": 1.0,
    "LE": 1.0,
}
PLAYER_QUALITY_LEVEL_ONE_RATING_FLOOR = {
    "R": 100,
    "SR": 100,
    "SSR": 100,
    "UR": 100,
    "LE": 100,
}
PLAYER_FULL_BUILD_RATING_TARGET = 12000
PLAYER_LEVEL_MAX_BASE_RATING_TARGET = round(QUALITY_BASE_RATING_TARGETS["R"] * R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER ** 2)
MAX_PLAYER_ENEMY_LEVEL_GAP = 3
TOWER_ENEMY_OVERLEVEL_GATE_STEP = 0.25
TOWER_ENEMY_OVERLEVEL_GATE_CAP = 2.00
DEFAULT_BATTLE_SHADOW_ANCHOR_Y = 0.0
SPECIAL_BATTLE_SHADOW_ANCHOR_Y_BY_MODEL_ID = {
    "char_sw_water_elemental": 0.1,
}
DISABLED_INCOMPLETE_PLAYER_CHARACTER_IDS = {
    "char_sw_water_fairy_queen",
    "char_sw_fire_fairy_queen",
    "char_sw_wind_fairy_queen",
    "char_sw_dark_fairy_queen",
    "char_sw_fire_low_elemental",
    "char_sw_water_low_elemental",
    "char_sw_wind_low_elemental",
    "char_sw_dark_low_elemental",
}
SPECIAL_CHARACTER_QUALITY_OVERRIDES = {
    "char_sw_light_fairy_queen": "SP",
}
SPECIAL_CHARACTER_STAT_QUALITY_OVERRIDES = {
    "char_sw_light_fairy_queen": "SSR",
}


def battle_shadow_anchor_y(char_id):
    return SPECIAL_BATTLE_SHADOW_ANCHOR_Y_BY_MODEL_ID.get(str(char_id or ""), DEFAULT_BATTLE_SHADOW_ANCHOR_Y)
MANUAL_PLAYER_FAMILY_KEYS = {
    "boomerang",
    "chakram",
    "fairy",
    "fairy_queen",
    "garuda",
    "griffon",
    "harpu",
    "hellhound",
    "howl",
    "ifrit",
    "imp",
    "inugami",
    "joker",
    "martialcat",
    "mysticwitch",
    "paladin",
    "phoenix",
    "pixie",
    "rakshasa",
    "salamander",
    "sylph",
    "vagabond",
    "vampire",
    "viking",
    "warbear",
    "yeti",
}
AUTO_IMPORT_FAMILY_KEY_BY_MANUAL_FAMILY = {
    "boomerang": "boomerang_warrior",
    "chakram": "chakram_dancer",
    "martial_cat": "martialcat",
    "martialcat": "martial_cat",
    "mysticwitch": "mystic_witch",
}
MANUAL_FAMILY_IMPORT_DEFINITIONS = {
    "fairy": (10100, "Fairy"),
    "imp": (10200, "Imp"),
    "pixie": (10300, "Pixie"),
    "yeti": (10400, "Yeti"),
    "hellhound": (10600, "Hellhound"),
    "warbear": (10700, "Warbear"),
    "garuda": (10900, "Garuda"),
    "inugami": (11000, "Inugami"),
    "salamander": (11100, "Salamander"),
    "griffon": (11500, "Griffon"),
    "sylph": (11800, "Sylph"),
    "harpu": (12100, "Harpu"),
    "howl": (13200, "Howl"),
    "joker": (13400, "Joker"),
    "phoenix": (14500, "Phoenix"),
    "vampire": (14700, "Vampire"),
    "viking": (14800, "Viking"),
    "vagabond": (15200, "Vagabond"),
    "rakshasa": (15500, "Rakshasa"),
    "paladin": (21800, "Paladin"),
    "ifrit": (19200, "Ifrit"),
    "fairy_queen": (19100, "Fairy Queen"),
}
SPECIAL_PLAYER_TEMPLATE_SKILLS = {
    "char_sw_wind_vagabond": "skill_sw_wind_vagabond_1,skill_sw_wind_vagabond_2,skill_sw_wind_vagabond_3",
    "char_sw_fire_hellhound": "skill_sw_fire_hellhound_1,skill_sw_fire_hellhound_2,skill_sw_fire_hellhound_3",
    "char_sw_water_fairy": "skill_sw_water_fairy_1,skill_sw_water_fairy_2,skill_sw_water_fairy_3",
    "char_sw_wind_pixie": "skill_sw_shannon_1,skill_sw_shannon_2,skill_sw_shannon_3",
    "char_sw_fire_living_armor": "skill_sw_fire_living_armor_1,skill_sw_fire_living_armor_2,skill_sw_fire_living_armor_3",
    "char_sw_water_magical_archer": "skill_sw_water_magical_archer_1,skill_sw_water_magical_archer_2,skill_sw_water_magical_archer_3",
    "char_sw_water_howl": "skill_sw_howl_1,skill_sw_howl_2,skill_sw_howl_3",
    "char_sw_fire_vampire": "skill_sw_verdehile_1,skill_sw_verdehile_2,skill_sw_verdehile_3",
    "char_sw_wind_garuda": "skill_sw_lindermen_1,skill_sw_lindermen_2,skill_sw_lindermen_3",
    "char_sw_wind_joker": "skill_sw_lushen_1,skill_sw_lushen_2,skill_sw_lushen_3",
}
SPECIAL_ORIGINAL_REFERENCE_MONSTERS = {
    "char_sw_wind_vagabond": ("Wind", "Vagabond"),
    "char_sw_fire_hellhound": ("Fire", "Hellhound"),
    "char_sw_water_fairy": ("Water", "Fairy"),
    "char_sw_fire_living_armor": ("Fire", "Living Armor"),
    "char_sw_water_magical_archer": ("Water", "Magical Archer"),
}
SPECIAL_SKILL_POWER_LEVEL_OVERRIDES = {
    # 这 5 个首发/前 3 层角色按“每级只增加 1 个成长点”手工锁定倍率。
    # 原作 1 技能基础伤害段中位数 3.8*ATK = 本作攻击力 100%；原作含 DEF/HP 系数的技能折算为自身生命追加伤害机制。
    # 自身生命追加伤害按原作血攻比 15 / 本作满级血攻比折算。
    # 风流浪者：原作 1.3*ATK+0.21*MAX HP，满技能伤害 +20%；本作把末级成长放到自身生命追加伤害，基础攻击倍率锁定。
    "skill_sw_wind_vagabond_1": (1.00, 1.00, 1.00, 1.00),
    # 风流浪者被动 2：原作追加攻击 2 次，0.6*ATK+0.06*MAX HP，满技能伤害 +20%；本作按被动触发预算折算。
    "skill_sw_wind_vagabond_2": (0.82, 0.82, 0.82, 0.82),
    # 风流浪者被动 3：原作追加攻击，1.0*ATK+0.13*MAX HP，满技能伤害 +20%；本作按被动触发预算折算。
    "skill_sw_wind_vagabond_3": (0.88, 0.88, 0.88, 0.88),
    # 原作可获得魔灵最终形态 1 技能基础伤害段中位数 3.8*ATK = 本作 100%。
    # 火地狱犬撕咬原作 4.5*ATK，满技能伤害 +20%，折算为 118% -> 142%。
    "skill_sw_fire_hellhound_1": (1.18, 1.18, 1.18, 1.18),
    # 火地狱犬二连击：原作总 4.5*ATK，2 段，满技能伤害 +20%；本作显示为每段 120%。
    "skill_sw_fire_hellhound_2": (1.20, 1.20, 1.20, 1.20),
    # 水仙女水之飓风：原作 1.4*ATK，3 段，满技能伤害 +15%；本作显示为每段 100% -> 112%。
    "skill_sw_water_fairy_1": (1.00, 1.00, 1.00, 1.12),
    # 水仙女净化：原作治疗 4.8*ATK，满技能治疗 +20%，另有行动条成长；本作治疗预算折算为攻击力 146%。
    "skill_sw_water_fairy_2": (1.46, 1.46, 1.46, 1.46),
    # 火活体铠甲粉碎：原作 2.4*ATK+2.8*DEF，满技能伤害 +20%；终态逻辑足够拆满等级，本作不再追加 C 类倍率成长。
    "skill_sw_fire_living_armor_1": (1.00, 1.00, 1.00, 1.00),
    # 火活体铠甲强力粉碎：原作 3.7*ATK+5.0*DEF，满技能伤害 +20%；本作无防御属性，折算为攻击伤害+生命追加伤害。
    "skill_sw_fire_living_armor_2": (1.16, 1.16, 1.16, 1.16),
    "skill_sw_fire_living_armor_3": (0.00, 0.00, 0.00, 0.00),
    # 水魔法弓手魔法箭原作 3.7*ATK，满技能伤害 +30%，折算为 97% -> 127%。
    "skill_sw_water_magical_archer_1": (0.97, 0.97, 0.97, 1.27),
    # 水魔法弓手楔形箭：原作 3.2*ATK 全体，满技能伤害 +25% 并冷却 -1；本作按全体伤害预算折算。
    "skill_sw_water_magical_archer_2": (0.41, 0.41, 0.41, 0.41),
    # 水魔法弓手水之箭：原作 3.2*ATK，3 段，满技能伤害 +25%、概率成长、冷却 -1；本作显示为每段 141%。
    "skill_sw_water_magical_archer_3": (1.41, 1.41, 1.41, 1.41),
    # 风精灵巡游者异能：原作 1.6*ATK 两段，按暴击率概率追加 1 段，满技能伤害 +25%；本作按总段伤折算。
    "skill_sw_auto_wind_elven_ranger_1": (0.84, 0.91, 0.98, 1.05),
    "skill_sw_auto_water_vagabond_1": (1.00, 1.00, 1.00, 1.00),
    "skill_sw_auto_water_vagabond_2": (1.1161, 1.1161, 1.1161, 1.1161),
    "skill_sw_auto_fire_warbear_1": (1.00, 1.00, 1.00, 1.00),
    "skill_sw_auto_wind_warbear_1": (1.00, 1.00, 1.00, 1.00),
    "skill_sw_auto_fire_yeti_2": (1.1888, 1.1888, 1.1888, 1.1888),
    "skill_sw_auto_fire_yeti_3": (1.3680, 1.3680, 1.3680, 1.3680),
    "skill_sw_auto_water_elemental_3": (1.3680, 1.3680, 1.3680, 1.3680),
    # 卢申切断魔法：原作 0.68*ATK，3 段，全体无视防御；本作以每段 68% 表达。
    "skill_sw_lushen_3": (0.68, 0.68, 0.68, 0.68),
}

R_ATTACK_CORE_DAMAGE_POWER_LOCK_SKILLS = {
    "skill_sw_auto_water_hellhound_1",
    "skill_sw_auto_water_hellhound_2",
    "skill_sw_auto_water_hellhound_3",
    "skill_sw_auto_wind_hellhound_1",
    "skill_sw_auto_wind_hellhound_2",
    "skill_sw_auto_water_imp_1",
    "skill_sw_auto_water_imp_2",
    "skill_sw_auto_water_imp_3",
    "skill_sw_auto_fire_imp_1",
    "skill_sw_auto_fire_imp_2",
    "skill_sw_auto_fire_imp_3",
    "skill_sw_auto_wind_imp_1",
    "skill_sw_auto_wind_imp_2",
    "skill_sw_auto_wind_imp_3",
    "skill_sw_auto_water_viking_1",
    "skill_sw_auto_water_viking_2",
    "skill_sw_auto_wind_viking_1",
    "skill_sw_auto_wind_viking_2",
    "skill_sw_auto_wind_viking_3",
    "skill_sw_auto_water_elemental_1",
    "skill_sw_auto_water_elemental_2",
    "skill_sw_auto_fire_elemental_1",
    "skill_sw_auto_fire_elemental_2",
    "skill_sw_auto_wind_elemental_1",
    "skill_sw_auto_wind_elemental_3",
}

MANUAL_IMPORTED_SKILL_OVERRIDES = {
    # 自动导入缺漏的低星可获得角色 1 技能原作逻辑。这里只补当前运行时已支持的机制，保持数据、战斗和描述一致。
    "skill_sw_auto_water_griffon_1": {
        "desc": "攻击目标，伤害随自身速度结算。",
        "mechanics": "SpeedScalingDamage",
        "params": "speed_damage=0.003",
    },
    "skill_sw_auto_fire_griffon_1": {
        "desc": "攻击目标，伤害随自身速度结算。",
        "mechanics": "SpeedScalingDamage",
        "params": "speed_damage=0.003",
    },
    "skill_sw_auto_water_pixie_1": {
        "desc": "攻击目标，50%概率降低其攻击。",
        "effect_ids": "effect_atk_down_30@50",
        "params": "effect_chance_level_effect_atk_down_30=1:25,2:50",
    },
    "skill_sw_auto_wind_elven_ranger_1": {
        "desc": "连续射击目标2次，并有等同自身暴击率的概率追加1次射击。",
        "mechanics": "MultiHitIndependent,CriticalRateExtraHit",
        "params": "hits=2;extra_hits=1",
    },
    "skill_sw_auto_water_charger_shark_1": {
        "desc": "攻击目标，并使自身获得暴击率增加。",
        "effect_ids": "self:effect_crit_rate_up_30",
    },
    "skill_sw_auto_fire_charger_shark_1": {
        "desc": "攻击目标，并使自身获得暴击率增加。",
        "effect_ids": "self:effect_crit_rate_up_30",
    },
    "skill_sw_auto_wind_charger_shark_1": {
        "desc": "攻击目标，并使自身获得暴击率增加。",
        "effect_ids": "self:effect_crit_rate_up_30",
    },
    "skill_sw_auto_water_hellhound_1": {
        "desc": "攻击目标，并根据本次伤害恢复自身生命。",
        "mechanics": "LifestealDamage",
        "params": "lifesteal_level1=0.30",
    },
    "skill_sw_auto_wind_hellhound_1": {
        "desc": "攻击目标，并根据本次伤害恢复自身生命。",
        "mechanics": "LifestealDamage",
        "params": "lifesteal_level1=0.30",
    },
    "skill_sw_auto_water_epikion_priest_1": {
        "desc": "攻击目标，并根据本次伤害恢复自身生命。",
        "mechanics": "SelfMaxHpDamage,LifestealDamage",
        "params": f"self_max_hp={SELF_MAX_HP_DAMAGE_RATIO_3:g};lifesteal=0.5",
    },
    "skill_sw_auto_wind_epikion_priest_1": {
        "desc": "攻击目标，并根据本次伤害恢复自身生命。",
        "mechanics": "SelfMaxHpDamage,LifestealDamage",
        "params": f"self_max_hp={SELF_MAX_HP_DAMAGE_RATIO_3:g};lifesteal=0.5",
    },
    "skill_sw_auto_water_amazon_1": {
        "desc": "攻击目标，本次攻击暴击率提高，并按目标最大生命追加伤害。",
        "replace_mechanics": "TargetMaxHpDamage,SkillCritRateBonus",
        "replace_params": "target_max_hp=0.04;crit_rate_bonus=0.30",
    },
    "skill_sw_auto_fire_amazon_1": {
        "desc": "攻击目标，本次攻击暴击率提高，并按目标最大生命追加伤害。",
        "replace_mechanics": "TargetMaxHpDamage,SkillCritRateBonus",
        "replace_params": "target_max_hp=0.04;crit_rate_bonus=0.30",
    },
    "skill_sw_auto_wind_amazon_1": {
        "desc": "攻击目标，本次攻击暴击率提高，并按目标最大生命追加伤害。",
        "replace_mechanics": "TargetMaxHpDamage,SkillCritRateBonus",
        "replace_params": "target_max_hp=0.04;crit_rate_bonus=0.30",
    },
    "skill_sw_auto_water_vagabond_1": {
        "replace_params": f"self_max_hp_unlock_level=4;self_max_hp_level4=0.08;effect_unlock_effect_def_down_35=1;effect_unlock_effect_skill_block_1=2;effect_chance_level_effect_skill_block_1=1:10,3:20",
    },
    "skill_sw_auto_water_vagabond_2": {
        "replace_params": f"self_max_hp_level1={SELF_MAX_HP_DAMAGE_RATIO_3:g};effect_unlock_effect_skill_block_1=1",
    },
    "skill_sw_auto_fire_warbear_1": {
        "desc": "攻击目标。",
        "effect_ids": "effect_gauge_down_25@85",
        "replace_mechanics": "SelfMaxHpDamage,LifestealDamage",
        "replace_params": "self_max_hp_unlock_level=4;self_max_hp_level4=0.08;lifesteal_unlock_level=3;lifesteal_level3=0.45;effect_unlock_effect_gauge_down_25=1;effect_chance_level_effect_gauge_down_25=1:42,2:85",
    },
    "skill_sw_auto_wind_warbear_1": {
        "replace_params": "self_max_hp_unlock_level=2;self_max_hp_level2=0.05625;self_max_hp_level3=0.068;self_max_hp_level4=0.08;effect_unlock_effect_gauge_down_25=1",
    },
    "skill_sw_auto_fire_yeti_2": {
        "replace_params": f"self_max_hp_level1={SELF_MAX_HP_DAMAGE_RATIO_3:g};effect_unlock_effect_spd_down_30=1",
    },
    "skill_sw_auto_fire_yeti_3": {
        "replace_params": f"self_max_hp_level1=0.08;self_max_hp_level2={SELF_MAX_HP_DAMAGE_RATIO_3:g};effect_unlock_effect_shield_wall_30=1",
    },
    "skill_sw_auto_water_elemental_3": {
        "replace_params": f"self_max_hp_level1=0.08;self_max_hp_level2={SELF_MAX_HP_DAMAGE_RATIO_3:g};effect_unlock_effect_shield_wall_30=1",
    },
    "skill_sw_auto_wind_ninja_3": {
        "desc": "连续攻击目标6次，伤害随自身速度结算；暴击时附加持续伤害。",
        "effect_ids": "effect_poison_10@30",
        "replace_mechanics": "MultiHitIndependent,SpeedScalingDamage,CritConditionalEffect",
        "replace_params": "hits=6;speed_damage=0.003;crit_conditional_effect=effect_poison_10;effect_chance_level_effect_poison_10=1:15,2:30",
    },
    "skill_sw_auto_wind_magical_archer_3": {
        "desc": "被动：暴击率提高，生命越低暴击伤害越高。",
        "replace_mechanics": "",
        "replace_params": "",
        "skill_type": "PassiveSwArdella",
        "power": 0.25,
    },
    "skill_sw_auto_water_beast_hunter_1": {
        "desc": "攻击目标，并无视所有减伤效果。",
        "mechanics": "IgnoreDamageReduction",
    },
    "skill_sw_auto_fire_beast_hunter_1": {
        "desc": "攻击目标，并无视所有减伤效果。",
        "mechanics": "IgnoreDamageReduction",
    },
    "skill_sw_auto_wind_beast_hunter_1": {
        "desc": "攻击目标，并无视所有减伤效果。",
        "mechanics": "IgnoreDamageReduction",
    },
    "skill_sw_auto_water_bounty_hunter_1": {
        "desc": "连续射击目标2次，每击有25%概率造成易伤。",
        "replace_mechanics": "MultiHitIndependent",
        "replace_params": "hits=2",
        "effect_ids": "effect_vulnerable_20@25",
    },
    "skill_sw_auto_fire_bounty_hunter_1": {
        "desc": "连续射击目标2次，每击有25%概率造成易伤。",
        "replace_mechanics": "MultiHitIndependent",
        "replace_params": "hits=2",
        "effect_ids": "effect_vulnerable_20@25",
    },
    "skill_sw_auto_wind_bounty_hunter_1": {
        "desc": "连续射击目标2次，每击有25%概率造成易伤。",
        "replace_mechanics": "MultiHitIndependent",
        "replace_params": "hits=2",
        "effect_ids": "effect_vulnerable_20@25",
    },
    "skill_sw_auto_fire_grim_reaper_1": {
        "desc": "攻击目标，击杀目标时立即获得额外回合。",
        "mechanics": "KillExtraTurn",
    },
}


def add_sheet(workbook, name, rows):
    sheet = workbook.create_sheet(name)
    for row in rows:
        sheet.append(row)
    for cell in sheet[1]:
        cell.fill = PatternFill("solid", fgColor="1F4E78")
        cell.font = Font(bold=True, color="FFFFFF")
    sheet.freeze_panes = "A2"
    for column in sheet.columns:
        width = max(len(str(cell.value)) if cell.value is not None else 0 for cell in column)
        sheet.column_dimensions[column[0].column_letter].width = min(max(width + 2, 10), 42)


def infer_exclusive_group(skill_id):
    return ""


def sanitize_id(value):
    value = re.sub(r"[^a-z0-9_]+", "_", str(value or "").lower())
    value = re.sub(r"_+", "_", value).strip("_")
    return value or "unknown"


def infer_skill_tags(row):
    skill_id = row[0]
    category = row[4]
    skill_type = row[5]
    target_type = row[6]
    effect_ids = str(row[13] or "")
    tags = []
    if skill_type == "Damage":
        tags.append("Damage")
        if row[7] >= 2.5:
            tags.append("Burst")
    if skill_type == "Heal":
        tags.append("Heal")
    if skill_type == "Buff":
        tags.append("TeamBuff" if "Ally" in target_type else "Protect")
    if skill_type == "Debuff":
        tags.append("Control" if "stun" in effect_ids or "skill_block" in effect_ids else "Debuff")
    if "cleanse" in effect_ids:
        tags.append("Cleanse")
    if "shield_wall" in effect_ids:
        tags.append("Protect")
    if "vulnerable" in effect_ids:
        tags.append("ShieldBreak")
    if "skill_block" in effect_ids:
        tags.append("Control")
    if "heal_block" in effect_ids:
        tags.append("AntiHeal")
    if "poison" in effect_ids:
        tags.append("Dot")
    if "spd_down" in effect_ids or "spd_up" in effect_ids:
        tags.append("SpeedControl")
    if "gauge_up" in effect_ids or "gauge_down" in effect_ids:
        tags.append("GaugeControl")
    if category == "Passive":
        passive_tags = {
            "PassiveCombo": "MultiHit",
            "PassiveChase": "MultiHit",
            "PassiveFlying": "Precision",
            "PassiveBlock": "Protect",
            "PassiveHealBoost": "Heal",
            "PassiveMomentum": "GaugeControl",
            "PassiveControlCleanse": "ControlCleanse",
            "PassiveElementMastery": "Damage",
            "PassiveExorcism": "ReviveBlock",
            "PassiveReflect": "Protect",
            "PassiveCounterAttack": "Damage",
            "PassiveBuffDispel": "Dispel",
            "PassiveShieldBreaker": "ShieldBreak",
            "PassiveSummonSlayer": "Damage",
        }
        tag = passive_tags.get(skill_type)
        if tag:
            tags.append(tag)
    if "boss" in skill_id:
        tags.append("Boss")
    return ",".join(dict.fromkeys(tags))


def infer_skill_vfx_tags(row, desc):
    skill_id = row[0]
    skill_vfx_overrides = {
        "skill_sw_belladeon_1": ("MeleeDashSingle", "BladeWave", "SlashHit"),
        "skill_sw_belladeon_2": ("MeleeDashSingle", "ClawMark", "SlashHit"),
        "skill_sw_auto_dark_inugami_1": ("MeleeDashSingle", "BladeWave", "SlashHit"),
    }
    if skill_id in skill_vfx_overrides:
        return skill_vfx_overrides[skill_id]

    slot_index = skill_slot_index(skill_id)
    skill_category = row[4]
    skill_type = row[5]
    target_type = row[6]
    effect_ids = str(row[13] or "").lower()
    text = str(row[1] or "") + "；" + str(desc or "")
    is_aoe = target_type in {"AllEnemy", "AllAlly"} or "全体" in text or "全队" in text or "所有" in text
    is_enemy = "Enemy" in target_type
    melee_words = ("撕咬", "爪击", "重击", "冲撞", "拳", "斩", "砍", "刺", "踢", "挥舞", "粉碎", "连击")
    projectile_words = ("发射", "投掷", "射击", "箭", "子弹", "飞牌", "风刃", "光线", "射线", "能量", "魔法箭", "飞镖")
    drop_words = ("落下", "召唤", "陨石", "雷击", "冰块", "冰锥", "岩石", "木头", "审判", "爆发", "咒语", "睡眠")

    if skill_type == "Heal":
        motion = "CastDropAoE" if is_aoe else "CastDropSingle"
        return motion, "AuraBurst", "HealGlow"
    if skill_type == "Buff" or ("effect_gauge_up" in effect_ids and not is_enemy):
        motion = "CastDropAoE" if is_aoe else "CastDropSingle"
        return motion, "AuraBurst", "BuffGlow"
    if "cleanse" in effect_ids:
        motion = "CastDropAoE" if is_aoe else "CastDropSingle"
        return motion, "AuraBurst", "CleanseGlow"
    if skill_type in {"Debuff", "Effect"} and not is_enemy:
        motion = "CastDropAoE" if is_aoe else "CastDropSingle"
        return motion, "AuraBurst", "BuffGlow"

    active_slot2_or_3 = skill_category == "Active" and slot_index in {2, 3}
    is_melee_skill = any(word in text for word in melee_words)
    if "warbear" in skill_id and is_enemy and not is_aoe and skill_type == "Damage":
        is_melee_skill = True

    if not is_aoe and is_melee_skill:
        if active_slot2_or_3:
            theme = "HeavyImpact" if any(word in text for word in ("重击", "冲撞", "粉碎", "岩石粉碎")) else "ClawMark"
            impact = "HeavyHit" if theme == "HeavyImpact" else "SlashHit"
            return "MeleeDashSingle", theme, impact
        return "MeleeDashSingle", "BladeWave", "SlashHit"

    if any(word in text for word in drop_words):
        motion = "CastDropAoE" if is_aoe else "CastDropSingle"
        if "冰" in text:
            theme = "IceShard"
        elif "陨石" in text or "火" in text:
            theme = "Meteor"
        elif "岩" in text or "石" in text or "木" in text:
            theme = "RockFall"
        else:
            theme = "AuraBurst"
        return motion, theme, "MagicBurst"

    if any(word in text for word in projectile_words):
        motion = "CastProjectileAoE" if is_aoe else "CastProjectileSingle"
        if "风刃" in text or "斩" in text or "爪" in text:
            theme = "BladeWave"
        elif "光线" in text or "射线" in text:
            theme = "Beam"
        elif "箭" in text or "子弹" in text or "飞牌" in text or "飞镖" in text:
            theme = "MagicBolt"
        else:
            theme = "ElementOrb"
        return motion, theme, "ElementBurst"

    if active_slot2_or_3 and is_melee_skill:
        theme = "HeavyImpact" if any(word in text for word in ("重击", "冲撞", "粉碎", "岩石粉碎")) else "ClawMark"
        impact = "HeavyHit" if theme == "HeavyImpact" else "SlashHit"
        return ("CastImpactAoE" if is_aoe else "CastImpactSingle"), theme, impact

    if is_aoe:
        return "CastDropAoE", "AuraBurst", "MagicBurst"
    if skill_type == "Damage":
        return "CastProjectileSingle", "ElementOrb", "ElementBurst"
    if skill_type == "Debuff" or "effect_gauge_down" in effect_ids or "dispel_buff" in effect_ids:
        return "CastDropSingle", "AuraBurst", "DebuffMark"
    return "CastDropSingle", "AuraBurst", "MagicBurst"


def calculate_player_level_one_stat(max_value):
    return max(1, round(max_value * 0.2))


def scale_hp_atk_stat(value):
    return max(1, round(value * HP_ATK_GLOBAL_SCALE))


def scale_atk_panel_stat(value):
    return max(1, round(value * ATK_PANEL_SCALE))


def scale_attack_power(value):
    return round(value * ATTACK_POWER_SCALE, 4)


def scale_skill_damage_power(value):
    return round(value * SKILL_DAMAGE_NORMALIZATION_SCALE, 4)


def round_away_from_zero(value):
    if value >= 0:
        return int(math.floor(value + 0.5))
    return int(math.ceil(value - 0.5))


def estimate_target_count(target_type):
    if target_type in {"AllEnemy", "AllAlly"}:
        return 5
    if target_type in {"SameRowEnemy", "FrontRowEnemy", "LowestHpAlly3", "RandomEnemy"}:
        return 3
    if target_type in {"LowestHpAlly2", "LowestGaugeAlly2", "HighestGaugeEnemy2"}:
        return 2
    return 1


def parse_ev_effect_token(token):
    value = str(token or "").strip()
    prefix = ""
    if ":" in value:
        prefix, value = value.split(":", 1)
    chance = None
    if "@" in value:
        value, chance_text = value.split("@", 1)
        try:
            chance = float(chance_text) / 100
        except ValueError:
            chance = None
    return prefix, value, chance


def skill_target_coverage(target_type):
    if target_type in {"AllEnemy", "AllAlly"}:
        return 2.75
    if target_type in {"SameRowEnemy", "FrontRowEnemy", "LowestHpAlly3"}:
        return 1.9
    if target_type == "RandomEnemy":
        return 1.45
    if target_type in {"LowestHpAlly2", "LowestGaugeAlly2", "HighestGaugeEnemy2"}:
        return 1.55
    return 1.0


def effect_duration_factor(duration):
    duration = max(1, int(duration or 1))
    if duration <= 1:
        return 1.0
    if duration == 2:
        return 1.65
    return 2.15 + max(0, duration - 3) * 0.35


def base_effect_ev(effect_id):
    values = {
        "effect_atk_down_30": 18,
        "effect_spd_down_30": 16,
        "effect_def_down_35": 24,
        "effect_vulnerable_20": 20,
        "effect_heal_block_1": 12,
        "effect_buff_block_2": 18,
        "effect_poison_10": 14,
        "effect_stun_1": 45,
        "effect_skill_block_1": 35,
        "effect_gauge_down_10": 10,
        "effect_gauge_down_15": 14,
        "effect_gauge_down_20": 19,
        "effect_gauge_down_25": 24,
        "effect_gauge_down_30": 28,
        "effect_gauge_down_50": 42,
        "effect_gauge_down_75": 58,
        "effect_atk_up_30": 22,
        "effect_crit_rate_up_30": 18,
        "effect_spd_up_30": 20,
        "effect_shield_wall_30": 24,
        "effect_regen_10": 15,
        "effect_cleanse_1": 20,
        "effect_gauge_up_10": 9,
        "effect_gauge_up_15": 13,
        "effect_gauge_up_20": 17,
        "effect_gauge_up_25": 20,
        "effect_gauge_up_30": 24,
        "effect_gauge_up_35": 27,
        "effect_gauge_up_50": 38,
        "effect_gauge_up_100": 65,
        "effect_immunity_2": 28,
        "effect_invincible_1": 40,
        "effect_reduce_cooldown_1": 24,
        "effect_team_up_1": 38,
    }
    return values.get(effect_id, 10)


def condition_coverage_from_mechanics(effect_id, mechanics, mechanic_params):
    text = f"{mechanics or ''};{mechanic_params or ''}".lower()
    key = f"effect_condition_{effect_id}".lower()
    if key not in text:
        return 1.0
    if "elementadvantage" in text or "elementdisadvantage" in text or "elementneutral" in text:
        return 0.33
    if "halfhp" in text or "lowhp" in text:
        return 0.50
    if "buff" in text or "debuff" in text:
        return 0.60
    return 0.50


def effect_unlock_level(effect_id, params):
    return parse_required_level(params.get(f"effect_unlock_{effect_id}"))


def effect_chance_at_level(effect_id, token_chance, params, level):
    schedule = params.get(f"effect_chance_level_{effect_id}")
    if schedule:
        selected = None
        for raw_item in str(schedule or "").split(","):
            if ":" not in raw_item:
                continue
            level_text, chance_text = raw_item.split(":", 1)
            chance_level = parse_required_level(level_text)
            if chance_level is None or chance_level > level:
                continue
            try:
                selected = float(str(chance_text).strip()) / 100
            except ValueError:
                continue
        if selected is not None:
            return max(0.0, min(1.0, selected))

    return 1.0 if token_chance is None else max(0.0, min(1.0, token_chance))


def skill_effect_duration(effect_id, skill_duration, skill_effect_duration_by_id, lasting_effect_ids):
    if effect_id not in lasting_effect_ids:
        return 1
    if int(skill_duration or 0) > 0:
        return int(skill_duration)
    return int(skill_effect_duration_by_id.get(effect_id, 1) or 1)


def skill_cooldown_ev_factor(skill_cooldown):
    cooldown = max(0, int(skill_cooldown or 0))
    return max(0.75, min(1.35, math.sqrt(4.0 / max(1, cooldown + 1))))


def calculate_effect_ev(
    effect_ids,
    target_type,
    mechanics="",
    mechanic_params="",
    unlock_rate=1.0,
    level=3,
    skill_cooldown=0,
    skill_duration=0,
    skill_effect_duration_by_id=None,
    lasting_effect_ids=None,
):
    if not effect_ids:
        return 0.0
    params = parse_mechanic_params(mechanic_params)
    skill_effect_duration_by_id = skill_effect_duration_by_id or {}
    lasting_effect_ids = lasting_effect_ids or set()
    total = 0.0
    target_coverage = skill_target_coverage(target_type)
    for raw in str(effect_ids or "").split(","):
        token = raw.strip()
        if not token:
            continue
        prefix, effect_id, chance = parse_ev_effect_token(token)
        required_level = effect_unlock_level(effect_id, params)
        if required_level is not None and level < required_level:
            continue
        chance = effect_chance_at_level(effect_id, chance, params, level)
        is_debuff = not prefix.startswith("self")
        hit_rate = 0.85 if is_debuff else 1.0
        condition = condition_coverage_from_mechanics(effect_id, mechanics, mechanic_params)
        duration = skill_effect_duration(effect_id, skill_duration, skill_effect_duration_by_id, lasting_effect_ids)
        total += base_effect_ev(effect_id) * chance * hit_rate * condition * target_coverage * effect_duration_factor(duration)
    return total * max(0.0, min(1.0, unlock_rate)) * skill_cooldown_ev_factor(skill_cooldown)


def skill_ev_target(slot_index, level):
    table = SKILL_EV_TARGETS.get(slot_index) or SKILL_EV_TARGETS[1]
    return table.get(level, table[max(table.keys())])


def infer_power_source(skill_type, original_power):
    if skill_type in {"Damage", "PassiveAssistAttack"}:
        return "Attack"
    if skill_type == "Heal":
        return "TargetHp" if original_power < 1 else "Attack"
    if skill_type in {"Buff", "Debuff", "Effect"}:
        return "Effect"
    return "Passive"


def calculate_skill_ev_power_levels(
    skill_id,
    skill_type,
    target_type,
    power_source,
    effect_ids,
    mechanics,
    mechanic_params,
    original_power=0.0,
    skill_cooldown=0,
    skill_duration=0,
    skill_effect_duration_by_id=None,
    lasting_effect_ids=None,
):
    slot_index = skill_slot_index(skill_id)
    target_coverage = skill_target_coverage(target_type)
    levels = []
    for level in range(1, 5):
        unlock_rate = SKILL_EV_EFFECT_UNLOCK_RATES.get(slot_index, SKILL_EV_EFFECT_UNLOCK_RATES[1])[level - 1]
        target_ev = skill_ev_target(slot_index, level)
        effect_ev = calculate_effect_ev(
            effect_ids,
            target_type,
            mechanics,
            mechanic_params,
            unlock_rate,
            level,
            skill_cooldown,
            skill_duration,
            skill_effect_duration_by_id,
            lasting_effect_ids,
        )
        remaining_ev = max(target_ev * 0.35, target_ev - effect_ev)
        if skill_type == "Damage":
            anchor = max(0.0, float(original_power or 0.0))
            ev_power = remaining_ev * SKILL_EV_DAMAGE_SCALE / max(0.1, target_coverage)
            power = min(anchor, ev_power) if anchor > 0 else ev_power
        elif skill_type == "Heal":
            anchor = max(0.0, float(original_power or 0.0))
            growth = (0.85, 0.92, 1.0, 1.0)[level - 1]
            power = anchor * growth
        elif skill_type == "PassiveAssistAttack":
            power = remaining_ev * SKILL_EV_DAMAGE_SCALE / max(0.1, target_coverage)
        elif skill_type in {"Buff", "Debuff", "Effect"} or power_source == "Effect":
            power = max(0.1, remaining_ev * 0.01)
        elif str(skill_type).startswith("Passive") or power_source == "Passive":
            power = max(0.05, target_ev * 0.0025)
        else:
            power = remaining_ev * SKILL_EV_DAMAGE_SCALE / max(0.1, target_coverage)
        levels.append(round(power, 4))
    return levels[0], levels[1], levels[2], levels[3]


def skill_budget_level_value(skill_row, prefix, level):
    if level <= 0 or not skill_row:
        return 0
    index_by_prefix = {
        "Power": (21, 22, 23, 7),
        "Cooldown": (24, 25, 26, 9),
    }
    level_indices = index_by_prefix[prefix]
    index = level_indices[min(max(level, 1), 3) - 1]
    fallback_index = level_indices[3]
    try:
        value = float(skill_row[index] or 0)
    except (TypeError, ValueError):
        value = 0
    if value > 0:
        return value
    try:
        return float(skill_row[fallback_index] or 0)
    except (TypeError, ValueError):
        return 0


def skill_budget_param_value(params, base_key, level, default=0.0):
    selected = None
    for candidate_level in range(1, min(max(level, 1), 3) + 1):
        key = f"{base_key}_level{candidate_level}"
        if key in params:
            selected = params[key]
    if selected is None:
        selected = params.get(base_key)
    try:
        return float(selected)
    except (TypeError, ValueError):
        return default


def skill_budget_param_unlocked(params, key, level):
    required_level = parse_required_level(params.get(key))
    return required_level is None or level >= required_level


def skill_budget_mechanic_trigger_factor(params, base_key, default=1.0):
    try:
        return max(0.0, min(1.0, float(params.get(f"{base_key}_trigger", default))))
    except (TypeError, ValueError):
        return default


def calculate_skill_budget_ev(
    skill_row,
    level,
    skill_effect_duration_by_id=None,
    lasting_effect_ids=None,
):
    if not skill_row or level <= 0:
        return 0.0
    skill_type = str(skill_row[5] or "")
    target_type = skill_row[6]
    power_source = skill_row[20]
    power = skill_budget_level_value(skill_row, "Power", level)
    cooldown = skill_budget_level_value(skill_row, "Cooldown", level)
    mechanics = str(skill_row[27] or "")
    mechanic_items = {item.strip() for item in mechanics.split(",") if item.strip()}
    params = parse_mechanic_params(skill_row[28])
    target_coverage = skill_target_coverage(target_type)

    if skill_type == "Heal":
        heal_scale = 100.0 if power_source == "Attack" else 520.0
        base_ev = power * heal_scale * target_coverage * 0.85
    elif skill_type == "Buff" or skill_type == "Debuff" or skill_type == "Effect" or power_source == "Effect":
        base_ev = max(0.0, power) * 20.0 * target_coverage
    elif skill_type.startswith("Passive") or power_source == "Passive":
        base_ev = max(0.0, power) * 60.0 * target_coverage
    else:
        base_ev = max(0.0, power) * 100.0 * target_coverage

    effect_ev = calculate_effect_ev(
        skill_row[13],
        target_type,
        mechanics,
        skill_row[28],
        1.0,
        level,
        cooldown,
        skill_row[10],
        skill_effect_duration_by_id,
        lasting_effect_ids,
    )

    mechanic_ev = 0.0
    if "SelfMaxHpDamage" in mechanic_items and skill_budget_param_unlocked(params, "self_max_hp_unlock_level", level):
        ratio = skill_budget_param_value(params, "self_max_hp", level, 0.0)
        mechanic_ev += ratio * 100.0 * HP_ATTRIBUTE_POINT_VALUE_LEVEL_MAX * target_coverage
    if "TargetMaxHpDamage" in mechanic_items and skill_budget_param_unlocked(params, "target_max_hp_unlock_level", level):
        ratio = skill_budget_param_value(params, "target_max_hp", level, 0.0)
        mechanic_ev += ratio * 100.0 * HP_ATTRIBUTE_POINT_VALUE_LEVEL_MAX * target_coverage * 0.75
    if "HealLowestHpAllyAfterDamage" in mechanic_items and skill_budget_param_unlocked(params, "ally_heal_unlock_level", level):
        ratio = skill_budget_param_value(params, "ally_heal", level, 0.0)
        mechanic_ev += ratio * 100.0 * 0.85
    if "LifestealDamage" in mechanic_items and skill_budget_param_unlocked(params, "lifesteal_unlock_level", level):
        ratio = skill_budget_param_value(params, "lifesteal", level, 0.30)
        mechanic_ev += base_ev * ratio * 0.45
    if "IgnoreDamageReduction" in mechanic_items:
        mechanic_ev += base_ev * 0.15
    if "GuaranteedCrit" in mechanic_items:
        mechanic_ev += base_ev * 0.20
    if "DebuffBonusDamage" in mechanic_items and skill_budget_param_unlocked(params, "debuff_bonus_unlock_level", level):
        ratio = skill_budget_param_value(params, "debuff_bonus", level, 0.20)
        mechanic_ev += base_ev * ratio * 0.60
    if "TargetStunBonusDamage" in mechanic_items and skill_budget_param_unlocked(params, "target_stun_bonus_unlock_level", level):
        ratio = skill_budget_param_value(params, "target_stun_bonus", level, 0.50)
        mechanic_ev += base_ev * ratio * 0.35
    if "SpeedScalingDamage" in mechanic_items and skill_budget_param_unlocked(params, "speed_damage_unlock_level", level):
        ratio = skill_budget_param_value(params, "speed_damage", level, 0.20)
        mechanic_ev += base_ev * ratio * 0.50
    if "PassiveLivingArmorLava" in mechanic_items:
        hp_bonus = skill_budget_param_value(params, "max_hp_to_hp", level, 0.0)
        mechanic_ev += hp_bonus * 120.0
    if skill_type == "PassiveSwWindVagabondWave":
        assist_power = skill_budget_param_value(params, "assist_power", level, power)
        assist_hits = skill_budget_param_value(params, "assist_hits", level, 1.0) if skill_budget_param_unlocked(params, "assist_hits_unlock_level", level) else 1.0
        trigger = skill_budget_mechanic_trigger_factor(params, "assist", 0.60)
        mechanic_ev += assist_power * 100.0 * max(1.0, assist_hits) * trigger
    if skill_type == "PassiveSwWindVagabondGale":
        assist_power = skill_budget_param_value(params, "assist_power", level, power)
        trigger = skill_budget_mechanic_trigger_factor(params, "assist", 0.70)
        mechanic_ev += assist_power * 100.0 * trigger
        if skill_budget_param_unlocked(params, "gauge_zero_unlock_level", level):
            mechanic_ev += 32.0 * trigger
        if skill_budget_param_unlocked(params, "taunt_unlock_level", level):
            mechanic_ev += 24.0 * trigger

    return round((base_ev + effect_ev + mechanic_ev) * skill_cooldown_ev_factor(cooldown), 2)


def build_cooldown_levels(skill_category, max_level_cooldown):
    level2 = max(0, int(max_level_cooldown or 0))
    if skill_category != "Active" or level2 <= 0:
        return 0, 0

    return level2 + 1, level2


def skill_display_max_level(skill_id):
    return 3


def build_cooldown_level_values(skill_id, skill_category, max_level_cooldown):
    final_cooldown = max(0, int(max_level_cooldown or 0))
    if skill_category != "Active" or final_cooldown <= 0:
        return 0, 0, 0, 0

    max_level = skill_display_max_level(skill_id)
    if max_level <= 2:
        return final_cooldown + 1, final_cooldown, 0, 0

    return final_cooldown + 1, final_cooldown + 1, final_cooldown, 0


def effect_token_chance(token):
    _, _, suffix = split_effect_token(token)
    if not suffix:
        return None
    try:
        return max(0, min(100, round(float(suffix[1:]))))
    except ValueError:
        return None


def skill_effect_ids_in_order(effect_ids):
    result = []
    seen = set()
    for token in [item.strip() for item in str(effect_ids or "").split(",") if item.strip()]:
        _, effect_id, _ = split_effect_token(token)
        if effect_id and effect_id not in seen:
            seen.add(effect_id)
            result.append(effect_id)
    return result


def apply_global_skill_level_decomposition(skill_id, skill_category, skill_type, effect_ids, mechanics, params, cooldown_levels):
    max_level = skill_display_max_level(skill_id)
    if max_level <= 1:
        return params

    effect_tokens = [item.strip() for item in str(effect_ids or "").split(",") if item.strip()]
    effect_ids_ordered = skill_effect_ids_in_order(effect_ids)
    available_logic_levels = list(range(2, max_level + 1))
    cooldown_growth_levels = set()
    if skill_category == "Active":
        ordered_cooldowns = list(cooldown_levels or [])[:max_level]
        for index in range(1, len(ordered_cooldowns)):
            if ordered_cooldowns[index - 1] > ordered_cooldowns[index]:
                cooldown_growth_levels.add(index + 1)
    if cooldown_growth_levels:
        available_logic_levels = [level for level in available_logic_levels if level not in cooldown_growth_levels]

    mechanic_items = {item.strip() for item in str(mechanics or "").split(",") if item.strip()}

    # Lv1 至少保留一段非基础逻辑；其余效果按等级逐步开放。
    for index, effect_id in enumerate(effect_ids_ordered):
        if (
            index == 0
            and available_logic_levels
            and skill_category == "Active"
            and skill_type == "Damage"
            and "MultiHitIndependent" in mechanic_items
        ):
            params.setdefault(f"effect_unlock_{effect_id}", str(available_logic_levels[0]))
            continue
        if index == 0:
            params.setdefault(f"effect_unlock_{effect_id}", "1")
            continue
        unlock_level = available_logic_levels[min(index - 1, max(0, len(available_logic_levels) - 1))] if available_logic_levels else max_level
        params.setdefault(f"effect_unlock_{effect_id}", str(unlock_level))

    # 效果不够拆时，把第一个可拆效果拆成概率成长，形成 B1 级成长。
    occupied_levels = {
        int(value)
        for key, value in params.items()
        if key.startswith("effect_unlock_") and str(value).isdigit()
    }
    open_logic_levels = [level for level in available_logic_levels if level not in occupied_levels]
    chance_by_effect = {}
    for token in effect_tokens:
        _, effect_id, _ = split_effect_token(token)
        if effect_id and effect_id not in chance_by_effect:
            chance_by_effect[effect_id] = effect_token_chance(token)

    chance_split_candidates = []
    for token in effect_tokens:
        self_target, effect_id, _ = split_effect_token(token)
        if not effect_id:
            continue
        if effect_id != "effect_cleanse_1" and effect_id not in chance_split_candidates:
            chance_split_candidates.append(effect_id)

    if open_logic_levels:
        candidate = chance_split_candidates[0] if chance_split_candidates else ""
        if candidate:
            final_chance = chance_by_effect.get(candidate) or 100
            lower_chance = 50 if final_chance >= 100 else max(10, min(final_chance - 10, round(final_chance * 0.5)))
            if lower_chance < final_chance:
                level = open_logic_levels[0]
                params.setdefault(f"effect_chance_level_{candidate}", f"1:{lower_chance},{level}:{final_chance}")

    return params


def parse_required_level(value):
    try:
        return int(round(float(str(value).strip())))
    except (TypeError, ValueError):
        return None


def parse_effect_chance_schedule_levels(value):
    levels = set()
    for raw_item in str(value or "").split(","):
        if ":" not in raw_item:
            continue
        level_text, _ = raw_item.split(":", 1)
        level = parse_required_level(level_text)
        if level is not None:
            levels.add(level)
    return levels


def skill_non_power_growth_levels(skill_id, skill_category, params, cooldown_levels):
    max_level = skill_display_max_level(skill_id)
    levels = set()
    for key, value in params.items():
        if key.startswith("effect_unlock_") or key.endswith("_unlock_level"):
            level = parse_required_level(value)
            if level is not None and 1 < level <= max_level:
                levels.add(level)
            continue
        if key.startswith("effect_chance_level_"):
            levels.update(level for level in parse_effect_chance_schedule_levels(value) if 1 < level <= max_level)
            continue
        match = re.search(r"_level([2-4])$", str(key))
        if match:
            level = int(match.group(1))
            if level <= max_level:
                levels.add(level)

    if skill_category == "Active":
        ordered_cooldowns = list(cooldown_levels or [])[:max_level]
        for index in range(1, len(ordered_cooldowns)):
            if ordered_cooldowns[index - 1] > ordered_cooldowns[index]:
                levels.add(index + 1)

    return levels


def suppress_power_growth_on_logic_levels(skill_id, skill_category, power_levels, params, cooldown_levels):
    levels = list(power_levels)
    max_level = min(skill_display_max_level(skill_id), len(levels))
    logic_levels = skill_non_power_growth_levels(skill_id, skill_category, params, cooldown_levels)
    for level in range(2, max_level + 1):
        if level in logic_levels:
            levels[level - 1] = levels[level - 2]
    return tuple(levels)


def ensure_final_power_growth_if_needed(skill_id, skill_category, skill_type, power_levels, params, cooldown_levels):
    levels = list(power_levels)
    max_level = min(skill_display_max_level(skill_id), len(levels))
    if max_level <= 1 or skill_type not in {"Damage", "PassiveAssistAttack"}:
        return tuple(levels)

    logic_levels = skill_non_power_growth_levels(skill_id, skill_category, params, cooldown_levels)
    final_level = max_level
    if final_level in logic_levels:
        return tuple(levels)
    if abs(levels[final_level - 1] - levels[final_level - 2]) >= 0.005:
        return tuple(levels)

    anchor = levels[final_level - 1]
    if anchor <= 0:
        return tuple(levels)

    lowered = round(max(0.01, anchor * 0.92), 4)
    for index in range(final_level - 1):
        levels[index] = min(levels[index], lowered)
    return tuple(levels)


def move_active_final_level_logic_off_cooldown(skill_id, skill_category, params, cooldown_levels):
    max_level = skill_display_max_level(skill_id)
    if skill_category != "Active" or max_level <= 1:
        return params

    ordered_cooldowns = list(cooldown_levels or [])[:max_level]
    if len(ordered_cooldowns) < max_level or ordered_cooldowns[max_level - 2] <= ordered_cooldowns[max_level - 1]:
        return params

    target_level = max_level - 1 if max_level > 2 else 1
    adjusted = dict(params)
    for key, value in list(adjusted.items()):
        if key.startswith("effect_unlock_") or key.endswith("_unlock_level"):
            level = parse_required_level(value)
            if level is not None and level >= max_level:
                adjusted[key] = str(target_level)
            continue

        if key.startswith("effect_chance_level_"):
            pairs = []
            for raw_item in str(value or "").split(","):
                if ":" not in raw_item:
                    continue
                level_text, chance_text = raw_item.split(":", 1)
                level = parse_required_level(level_text)
                if level is None:
                    continue
                pairs.append((target_level if level >= max_level else level, chance_text.strip()))
            if pairs:
                deduped = {}
                for level, chance in pairs:
                    deduped[level] = chance
                adjusted[key] = ",".join(f"{level}:{deduped[level]}" for level in sorted(deduped))
            continue

        match = re.search(r"_level([2-4])$", str(key))
        if match and int(match.group(1)) >= max_level:
            target_key = re.sub(r"_level[2-4]$", f"_level{target_level}", str(key))
            adjusted[target_key] = value
            if target_key != key:
                adjusted.pop(key, None)

    return adjusted


def compact_skill_levels_to_display_max(skill_id, power_levels, cooldown_levels, params):
    max_level = skill_display_max_level(skill_id)
    powers = list(power_levels)
    cooldowns = list(cooldown_levels)
    for index in range(max_level, len(powers)):
        powers[index] = 0
    for index in range(max_level, len(cooldowns)):
        cooldowns[index] = 0

    compacted = {}
    for key, value in params.items():
        target_key = key
        match = re.search(r"_level([1-4])$", str(key))
        if match:
            level = int(match.group(1))
            if level > max_level:
                target_key = re.sub(r"_level[1-4]$", f"_level{max_level}", str(key))
        elif key.startswith("effect_unlock_") or key.endswith("_unlock_level"):
            level = parse_required_level(value)
            if level is not None and level > max_level:
                value = str(max_level)
        elif key.startswith("effect_chance_level_"):
            pairs = []
            for raw_item in str(value or "").split(","):
                if ":" not in raw_item:
                    continue
                level_text, chance_text = raw_item.split(":", 1)
                level = parse_required_level(level_text)
                if level is None:
                    continue
                pairs.append((min(level, max_level), chance_text.strip()))
            if pairs:
                deduped = {}
                for level, chance in pairs:
                    deduped[level] = chance
                value = ",".join(f"{level}:{deduped[level]}" for level in sorted(deduped))

        compacted[target_key] = value

    return tuple(powers), tuple(cooldowns), compacted


def compact_skill_row_to_display_max(row):
    if not row:
        return

    params = parse_mechanic_params(row[28] if len(row) > 28 else "")
    powers, cooldowns, params = compact_skill_levels_to_display_max(
        row[0],
        (float(row[21] or 0), float(row[22] or 0), float(row[23] or 0), float(row[23] or 0)),
        (int(row[24] or 0), int(row[25] or 0), int(row[26] or 0), int(row[26] or 0)),
        params)
    row[21], row[22], row[23] = powers[:3]
    row[24], row[25], row[26] = cooldowns[:3]
    row[7] = powers[skill_display_max_level(row[0]) - 1]
    row[28] = format_mechanic_params(params)


def skill_slot_index(skill_id):
    value = str(skill_id or "")
    if "_1" in value:
        return 1
    if "_2" in value:
        return 2
    if "_3" in value:
        return 3
    match = re.search(r"_(\d+)$", value)
    if match:
        return int(match.group(1))
    return 1


def median_or_default(values, default):
    values = [value for value in values if value > 0]
    return statistics.median(values) if values else default


def configure_attribute_balance(original_stats, skills):
    total_points = 528
    ATTRIBUTE_BALANCE["hp_attribute_point_value_level_max"] = HP_ATTRIBUTE_POINT_VALUE_LEVEL_MAX
    ATTRIBUTE_BALANCE["median_total_points"] = total_points


def rating_score_from_points(
        hp_point,
        atk_point,
        spd,
        profession="Attack",
        crit_rate=DEFAULT_CRIT_RATE_PERCENT,
        mastery=DEFAULT_MASTERY_PERCENT,
        accuracy=DEFAULT_ACCURACY_PERCENT,
        resistance=DEFAULT_RESISTANCE_PERCENT):
    crit_multiplier = 1 + max(0, min(100, crit_rate)) / 100 * mastery_rating_crit_damage_multiplier(profession, mastery)
    effect_multiplier = 1 + max(0, accuracy) / 100 + max(0, resistance) / 100
    return max(1, hp_point) * max(1, atk_point) * max(1, spd) * crit_multiplier * effect_multiplier * RATING_SCORE_SCALE


def mastery_rating_crit_damage_multiplier(profession, mastery):
    if profession == "Attack":
        return (DEFAULT_CRIT_DAMAGE_PERCENT + max(0, min(MAX_MASTERY_PERCENT, mastery)) * 0.5) / 100
    return DEFAULT_CRIT_DAMAGE_PERCENT / 100


def clamp(value, lower, upper):
    return max(lower, min(upper, value))


def apply_original_level_one_shape_to_standard_points(
        original_base_hp,
        original_base_atk,
        original_base_spd,
        profession,
        quality_id,
        median_points_by_profession_quality):
    hp_share_min, hp_share_max = PROFESSION_LEVEL_ONE_HP_SHARE_RANGE.get(
        profession,
        PROFESSION_LEVEL_ONE_HP_SHARE_RANGE["Attack"])
    standard_hp_ratio, standard_atk_ratio = PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS.get(
        profession,
        PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS["Attack"]).get(
            quality_id,
            PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS.get(profession, PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS["Attack"])["R"])
    original_median_hp_point, original_median_atk_point = median_points_by_profession_quality.get(
        (profession, quality_id),
        (standard_hp_ratio, standard_atk_ratio))
    hp_shape = (original_base_hp / HP_ATTRIBUTE_POINT_VALUE_LEVEL_1) / max(1, original_median_hp_point)
    atk_shape = original_base_atk / max(1, original_median_atk_point)
    original_preference = hp_shape / max(0.05, hp_shape + atk_shape)
    baseline_share = (hp_share_min + hp_share_max) / 2
    hp_share = clamp(original_preference, hp_share_min, hp_share_max)
    hp_share = clamp((hp_share + baseline_share) / 2, hp_share_min, hp_share_max)
    original_spd = max(1, round(original_base_spd))
    target_point_product = LEVEL_ONE_TARGET_RATING / max(0.000001, RATING_SCORE_SCALE * original_spd)
    hp_to_atk_ratio = hp_share / max(0.01, 1 - hp_share)
    hp_point = max(1, math.sqrt(target_point_product * hp_to_atk_ratio))
    atk_point = max(1, target_point_product / hp_point)

    best = None
    for hp_candidate in range(max(1, round(hp_point) - 120), round(hp_point) + 121):
        atk_estimate = target_point_product / max(1, hp_candidate)
        for atk_candidate in {max(1, math.floor(atk_estimate)), max(1, round(atk_estimate)), max(1, math.ceil(atk_estimate))}:
            score = rating_score_from_points(hp_candidate, atk_candidate, original_spd, profession)
            actual_hp_share = hp_candidate / max(1, hp_candidate + atk_candidate)
            range_error = max(0, hp_share_min - actual_hp_share, actual_hp_share - hp_share_max)
            share_error = abs(actual_hp_share - hp_share)
            score_error = abs(score - LEVEL_ONE_TARGET_RATING)
            candidate = (range_error, score_error, share_error, abs(hp_candidate - hp_point), hp_candidate, atk_candidate)
            if best is None or candidate < best:
                best = candidate
    _, _, _, _, hp_point, atk_point = best
    return (
        max(1, round(hp_point * HP_ATTRIBUTE_POINT_VALUE_LEVEL_1)),
        max(1, round(atk_point)),
        original_spd,
    )


def calculate_original_level_one_medians_by_profession_quality(original_shape_rows):
    grouped = {}
    for profession, quality_id, original_base_hp, original_base_atk in original_shape_rows:
        if profession not in PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS or quality_id not in QUALITY_BASE_RATING_TARGETS:
            continue
        grouped.setdefault((profession, quality_id), {"hp": [], "atk": []})
        grouped[(profession, quality_id)]["hp"].append(max(1, original_base_hp) / HP_ATTRIBUTE_POINT_VALUE_LEVEL_1)
        grouped[(profession, quality_id)]["atk"].append(max(1, original_base_atk))

    result = {}
    for key, values in grouped.items():
        profession, quality_id = key
        standard_hp_point, standard_atk_point = PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS[profession][quality_id]
        result[key] = (
            median_or_default(values["hp"], standard_hp_point),
            median_or_default(values["atk"], standard_atk_point),
        )
    return result


def derive_level_max_hp_atk_from_level_one(base_hp, base_atk, quality_id):
    multiplier = R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER
    return (
        max(1, round(base_hp * multiplier)),
        max(1, round(base_atk * multiplier)),
    )


def target_median_level_growth_multiplier():
    return level_growth_multiplier(MAX_CHARACTER_LEVEL)


def median_or_one(values):
    values = [float(value) for value in values if value and value > 0]
    return statistics.median(values) if values else 1.0


def calculate_level_max_stat_scale(original_pairs):
    median_original_base = median_or_one([base for base, _ in original_pairs])
    median_original_max = median_or_one([max_value for _, max_value in original_pairs])
    target_median_max = median_original_base * INITIAL_HP_ATK_SCALE * target_median_level_growth_multiplier()
    return target_median_max / max(1.0, median_original_max)


def calculate_new_level_max_stat(original_base, original_max, max_stat_scale):
    scaled_base = max(1, round(max(1, float(original_base)) * INITIAL_HP_ATK_SCALE))
    original_max = max(original_base, float(original_max))
    return max(scaled_base, round(original_max * max_stat_scale))


def calculate_growth_stat_for_level(base_value, max_value, level):
    safe_base = max(1.0, float(base_value))
    level = max(1, min(MAX_CHARACTER_LEVEL, int(level)))
    if level <= 1:
        return safe_base
    return safe_base * level_growth_multiplier(level)


def hp_attribute_point_value_for_level(level):
    level = max(1, min(MAX_CHARACTER_LEVEL, int(level)))
    t = (level - 1) / max(1, MAX_CHARACTER_LEVEL - 1)
    return HP_ATTRIBUTE_POINT_VALUE_LEVEL_1 + (HP_ATTRIBUTE_POINT_VALUE_LEVEL_MAX - HP_ATTRIBUTE_POINT_VALUE_LEVEL_1) * t


def apply_player_quality_stat_value_multiplier(base_hp, base_atk, hp_max, atk_max, quality_id):
    multiplier = PLAYER_QUALITY_STAT_VALUE_MULTIPLIER.get(quality_id, 1.0)
    if multiplier <= 0 or abs(multiplier - 1.0) <= 0.0001:
        return base_hp, base_atk, hp_max, atk_max

    stat_multiplier = math.sqrt(multiplier)
    return (
        max(1, round(base_hp * stat_multiplier)),
        max(1, round(base_atk * stat_multiplier)),
        max(1, round(hp_max * stat_multiplier)),
        max(1, round(atk_max * stat_multiplier)),
    )


def enforce_profession_level_one_identity(base_hp, base_atk, profession, quality_id):
    if profession != "Attack":
        return base_hp, base_atk

    standard_points = PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS["Attack"].get(
        quality_id,
        PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS["Attack"]["R"])
    _, min_attack_point = standard_points
    if base_atk >= min_attack_point:
        return base_hp, base_atk

    original_product = max(1, round(base_hp / HP_ATTRIBUTE_POINT_VALUE_LEVEL_1)) * max(1, base_atk)
    base_atk = max(base_atk, min_attack_point)
    hp_point = max(1, round(original_product / max(1, base_atk)))
    return max(1, round(hp_point * HP_ATTRIBUTE_POINT_VALUE_LEVEL_1)), base_atk


def scale_hp_atk_to_rating(
        hp,
        atk,
        spd,
        level,
        target,
        skill_multiplier,
        profession="Attack",
        crit_rate=DEFAULT_CRIT_RATE_PERCENT,
        mastery=DEFAULT_MASTERY_PERCENT,
        accuracy=DEFAULT_ACCURACY_PERCENT,
        resistance=DEFAULT_RESISTANCE_PERCENT):
    current = calculate_rating_score(
        hp,
        atk,
        spd,
        level,
        skill_multiplier,
        profession,
        crit_rate,
        mastery,
        accuracy,
        resistance)
    scale = target / max(0.01, current)
    hp = max(1, round(hp * scale))
    atk = max(1, round(atk * scale))

    guard = 0
    while calculate_rating_score(
            hp,
            atk,
            spd,
            level,
            skill_multiplier,
            profession,
            crit_rate,
            mastery,
            accuracy,
            resistance) < target and guard < 1000:
        hp += max(1, round(calculate_hp_to_atk_ratio(level)))
        atk += 1
        guard += 1

    return hp, atk


def calculate_hp_to_atk_ratio(level):
    return hp_attribute_point_value_for_level(level)


def calculate_rating_score(
        hp,
        atk,
        spd,
        level,
        skill_multiplier=1.0,
        profession="Attack",
        crit_rate=DEFAULT_CRIT_RATE_PERCENT,
        mastery=DEFAULT_MASTERY_PERCENT,
        accuracy=DEFAULT_ACCURACY_PERCENT,
        resistance=DEFAULT_RESISTANCE_PERCENT):
    hp_value = max(1, hp) / max(0.01, calculate_hp_to_atk_ratio(level))
    atk_value = max(1, atk)
    speed_value = max(1, spd)
    base_power = hp_value * atk_value * speed_value
    crit_multiplier = 1 + max(0, min(100, crit_rate)) / 100 * mastery_rating_crit_damage_multiplier(profession, mastery)
    effect_multiplier = 1 + max(0, accuracy) / 100 + max(0, resistance) / 100
    attribute_score = (
        base_power
        * crit_multiplier
        * effect_multiplier
        * RATING_SCORE_SCALE
    )
    skill_score_multiplier = 1 + max(0, skill_multiplier)
    return attribute_score * skill_score_multiplier


def level_growth_multiplier(level):
    level = max(1, min(MAX_CHARACTER_LEVEL, int(level)))
    multiplier = (1 + TARGET_MEDIAN_LEVEL_HP_ATK_GROWTH_RATE) ** (level - 1)
    multiplier *= decade_growth_multiplier_for_level(level)
    return multiplier


def level_base_power_multiplier(level):
    return level_growth_multiplier(level) ** 2


def skill_rating_multiplier_for_level(level):
    skill_levels = expected_skill_levels_for_level(level)
    total = 0
    for index, skill_level in enumerate(skill_levels):
        if skill_level <= 0:
            continue
        total += skill_ev_target(index + 1, skill_level)
    return total / 551.0


def expected_skill_levels_for_level(level):
    return [
        3 if level >= 50 else 2 if level >= 20 else 1,
        3 if level >= 60 else 2 if level >= 30 else 1,
        2 if level >= 40 else 1 if level >= 10 else 0,
    ]


def expected_player_member_count_for_stage(stage):
    if stage <= 1:
        return 2
    if stage <= 2:
        return 2
    if stage <= 4:
        return 3
    if stage <= 6:
        return 4
    return 5


def expected_unlocked_inscription_slots(stage):
    return sum(1 for level in (5, 15, 25, 35, 45, 55) if stage >= level)


def expected_inscription_count(stage):
    if stage < 5:
        return 0
    return min(expected_unlocked_inscription_slots(stage), 1 + (stage - 5) // 10)


def expected_inscription_quality(stage):
    if stage < 5:
        return "None"
    return "R/SR/SSR/UR"


def expected_inscription_rating_multiplier(stage):
    if stage < 5:
        return 0.0
    if stage < 30:
        return min(0.18, (stage - 4) * 0.006)
    if stage < 50:
        return 0.18 + min(0.17, (stage - 29) * 0.0085)
    return 0.35 + min(0.25, (stage - 49) * 0.005)


def expected_family_prestige_rating_multiplier(stage):
    return min(0.20, max(0, stage - 10) * 0.0025)


def expected_family_prestige_level(stage):
    if stage < 10:
        return 0
    return min(30, (stage - 10) // 3)


def expected_player_member_power(stage):
    level = main_tower_max_enemy_level(stage)
    return expected_player_member_power_for_level(level, stage)


def expected_player_member_power_for_level(level, progression_stage):
    level = max(1, min(MAX_CHARACTER_LEVEL, level))
    progression_stage = max(1, int(progression_stage or level))
    base_power = QUALITY_BASE_RATING_TARGETS["R"] * level_base_power_multiplier(level)
    return base_power * (
        1
        + skill_rating_multiplier_for_level(level)
        + expected_inscription_rating_multiplier(progression_stage)
        + expected_family_prestige_rating_multiplier(progression_stage)
    )


def expected_player_team_power(stage):
    return expected_player_member_power(stage) * expected_player_member_count_for_stage(stage)


def expected_player_team_power_for_enemy_level(enemy_level):
    gate_level = max(1, min(MAX_CHARACTER_LEVEL, enemy_level - MAX_PLAYER_ENEMY_LEVEL_GAP))
    return expected_player_member_power_for_level(gate_level, gate_level) * expected_player_member_count_for_stage(gate_level)


def main_tower_baseline_inscription_rating_multiplier(stage):
    if stage < 5:
        return 0.0
    if stage < 30:
        return min(0.14, (stage - 4) * 0.0045)
    if stage < 50:
        return 0.14 + min(0.08, (stage - 29) * 0.004)
    return min(0.32, 0.22 + (stage - 49) * 0.0015)


def main_tower_baseline_member_power_for_level(level, progression_stage):
    level = max(1, min(MAX_CHARACTER_LEVEL, level))
    progression_stage = max(1, int(progression_stage or level))
    base_power = QUALITY_BASE_RATING_TARGETS["R"] * level_base_power_multiplier(level)
    return base_power * (
        1
        + skill_rating_multiplier_for_level(level)
        + main_tower_baseline_inscription_rating_multiplier(progression_stage)
        + expected_family_prestige_rating_multiplier(progression_stage)
    )


def main_tower_baseline_team_power(stage):
    level = main_tower_max_enemy_level(stage)
    return main_tower_baseline_member_power_for_level(level, stage) * expected_player_member_count_for_stage(stage)


def main_tower_baseline_team_power_for_enemy_level(enemy_level):
    gate_level = max(1, min(MAX_CHARACTER_LEVEL, enemy_level - MAX_PLAYER_ENEMY_LEVEL_GAP))
    return main_tower_baseline_member_power_for_level(gate_level, gate_level) * expected_player_member_count_for_stage(gate_level)


def main_tower_enemy_pressure_scale(stage):
    if stage < 5:
        return 0.60
    if stage < 10:
        return 0.60 + (stage - 5) * (0.04 / 5)
    if stage < 30:
        return 0.64 - (stage - 10) * (0.12 / 20)
    if stage < 70:
        return 0.24
    if stage < 100:
        return 0.24 + (stage - 70) * (0.06 / 30)
    if stage < 180:
        return 0.30 + (stage - 100) * (0.04 / 80)
    if stage <= 250:
        return 0.34 + (stage - 180) * (0.02 / 70)
    return 0.36 + min(0.08, (stage - 250) * 0.0016)


def main_tower_enemy_levels(stage):
    stage = max(1, int(stage or 1))
    if stage == 1:
        levels = [1]
    elif stage == 2:
        levels = [2, 2]
    elif stage == 3:
        levels = [2, 2, 2]
    elif stage == 4:
        levels = [3, 2, 2]
    elif stage == 5:
        levels = [3, 3, 3]
    elif stage == 6:
        levels = [4, 4, 3]
    elif stage == 7:
        levels = [4, 4, 4]
    else:
        leading_level = (stage + 1) // 2
        trailing_level = stage // 2
        levels = [leading_level, leading_level, trailing_level, trailing_level, trailing_level]
    return [min(MAX_TOWER_ENEMY_LEVEL, max(1, level)) for level in levels]


def main_tower_enemy_level(stage, unit_index):
    levels = main_tower_enemy_levels(stage)
    unit_index = max(0, min(len(levels) - 1, int(unit_index or 0)))
    return levels[unit_index]


def main_tower_max_enemy_level(stage):
    return max(main_tower_enemy_levels(stage))


def overlevel_gate_multiplier(enemy_level):
    overlevel = max(0, enemy_level - (1 + MAX_PLAYER_ENEMY_LEVEL_GAP))
    if overlevel <= 0:
        return 1
    if enemy_level <= 10:
        step = 0.10
    elif enemy_level <= 20:
        step = 0.10 + (enemy_level - 10) * 0.01
    else:
        step = TOWER_ENEMY_OVERLEVEL_GATE_STEP
    return 1 + min(TOWER_ENEMY_OVERLEVEL_GATE_CAP, overlevel * step)


def tower_target_ratio(stage, encounter_type):
    progress = max(0.0, min(1.0, (stage - 1) / 98.0))
    endgame = max(0.0, min(1.0, (stage - 250) / 50.0))
    if encounter_type == "Monster":
        return 0.48 + progress * 0.17 + endgame * 0.03
    if encounter_type == "Elite":
        return 0.66 + progress * 0.24 + endgame * 0.05
    return 0.82 + progress * 0.28 + endgame * 0.07


def estimate_rating_target_multiplier(target_type):
    if target_type in {"AllEnemy", "AllAlly"}:
        return 3.0
    if target_type in {"SameRowEnemy", "FrontRowEnemy", "LowestHpAlly3", "RandomEnemy"}:
        return 2.0
    if target_type in {"LowestHpAlly2", "LowestGaugeAlly2", "HighestGaugeEnemy2"}:
        return 1.5
    return 1.0


def resolve_rating_skill_power(skill_row, level):
    power = float(skill_row[21] or 0)
    power_level2 = float(skill_row[22] or 0)
    power_level3 = float(skill_row[23] or 0)
    if level <= 1:
        return power
    if level == 2:
        return power_level2 or power
    return power_level3 or power_level2 or power


def resolve_rating_skill_cooldown(skill_row, level):
    cooldown = int(skill_row[24] or 0)
    cooldown_level2 = int(skill_row[25] or 0)
    cooldown_level3 = int(skill_row[26] or 0)
    if level <= 1:
        return cooldown
    if level == 2:
        return cooldown_level2 or cooldown
    return cooldown_level3 or cooldown_level2 or cooldown


def estimate_skill_rating_contribution(skill_row, level, slot_index):
    if level <= 0:
        return 0
    slot = slot_index + 1
    return skill_ev_target(slot, level) / 100.0


def estimate_skill_rating_multiplier(skill_ids, skill_rows_by_id, skill_levels):
    if isinstance(skill_ids, str):
        skill_ids = [item for item in skill_ids.split(",") if item]
    total = 0
    for index, skill_id in enumerate(skill_ids):
        level = skill_levels[index] if index < len(skill_levels) else 0
        contribution = estimate_skill_rating_contribution(skill_rows_by_id.get(skill_id), level, index)
        if contribution <= 0:
            continue
        total += contribution
    return 0 if total <= 0 else max(0, total / 5.51)


def calibrate_player_rating_growth(
        base_hp,
        base_atk,
        base_spd,
        hp_max,
        atk_max,
        spd_max,
        template_skills,
        skill_rows_by_id,
        quality_id,
        crit_rate=DEFAULT_CRIT_RATE_PERCENT,
        mastery=DEFAULT_MASTERY_PERCENT,
        accuracy=DEFAULT_ACCURACY_PERCENT,
        resistance=DEFAULT_RESISTANCE_PERCENT):
    target = PLAYER_QUALITY_LEVEL_ONE_RATING_FLOOR.get(quality_id)
    if target:
        base_hp, base_atk = scale_hp_atk_to_rating(
            base_hp,
            base_atk,
            base_spd,
            1,
            target,
            estimate_skill_rating_multiplier(template_skills, skill_rows_by_id, [1, 0, 0]),
            "Attack",
            crit_rate,
            mastery,
            accuracy,
            resistance)

    hp_max, atk_max = scale_hp_atk_to_rating(
        hp_max,
        atk_max,
        spd_max,
        MAX_CHARACTER_LEVEL,
        PLAYER_LEVEL_MAX_BASE_RATING_TARGET,
        estimate_skill_rating_multiplier(template_skills, skill_rows_by_id, [4, 3, 3]),
        "Attack",
        crit_rate,
        mastery,
        accuracy,
        resistance)

    hp_max = max(hp_max, base_hp)
    atk_max = max(atk_max, base_atk)

    return base_hp, base_atk, hp_max, atk_max


FAMILY_NAME_ZH_OVERRIDES = {
    "abellio": "德鲁伊",
    "amelia": "独角兽",
    "parjanya": "雷帝",
    "family_23411": "石像鬼",
    "imperfect": "忍者",
    "imperfect_11600": "水精灵",
    "imperfect_16900": "武士",
    "imperfect_20600": "荷鲁斯",
    "imperfect_kung_fu": "功夫妞",
    "aya": "绫女",
    "cowgirl": "牛仔女郎",
    "dual_blade": "双刃战士",
    "dragon": "巨龙",
    "elite_magical_archer": "精锐魔法弓手",
    "fairyqueen": "仙灵女王",
    "garuda": "迦楼罗",
    "hellhound": "地狱犬",
    "jack_o_lantern": "南瓜灯",
    "kai": "凯影",
    "joker": "小丑",
    "kung_fu_girl": "功夫妞",
    "lollipop_warrior": "棒棒糖战士",
    "maned_boar": "鬃毛野猪",
    "martialcat": "武斗猫",
    "monster_flower": "怪物花",
    "mysticwitch": "神秘女巫",
    "nine_tailed_fox": "九尾狐",
    "paladin": "圣骑士",
    "ryu": "隆拳",
    "shadow_claw": "影爪",
    "sniper_mk_i": "狙击手一型",
    "surprise_box": "惊喜箱",
}

FAMILY_TOKEN_ZH = {
    "arcane": "秘法", "archangel": "大天使", "art": "画", "angel": "天使", "assassin": "刺客",
    "asura": "阿修罗", "azure": "苍龙", "barbaric": "蛮荒", "battle": "战斗", "beast": "兽",
    "bearman": "熊人", "beetle": "甲虫", "black": "黑茶", "blade": "刃", "boomerang": "回旋镖", "brownie": "布朗尼",
    "bunny": "兔", "cannon": "炮击", "centaur": "半人马", "chakram": "环刃", "choco": "巧克力",
    "chimera": "奇美拉", "cookie": "曲奇", "cyborg": "机械改造人", "dancer": "舞者", "death": "死亡",
    "demon": "恶魔", "desert": "沙漠", "devil": "恶魔", "dice": "骰子", "dokkaebi": "鬼怪",
    "dragon": "龙", "drakan": "龙裔", "dryad": "树妖", "druid": "德鲁伊", "duke": "公爵",
    "elementalist": "元素师", "emperor": "帝王", "enchantress": "咒术师", "epikion": "艾匹基恩",
    "fairy": "仙灵", "family": "复刻", "frankenstein": "科学怪人", "gargoyle": "石像鬼",
    "gladiatrix": "女斗士", "guard": "守卫", "guardian": "守护者",
    "hacker": "骇客", "harg": "哈格", "harp": "竖琴", "hell": "地狱", "high": "高等",
    "hollyberry": "莓果", "horus": "荷鲁斯", "hypnomeow": "催眠猫",
    "indra": "因陀罗", "justice": "正义", "king": "王", "knight": "骑士", "lady": "女王",
    "lich": "巫妖", "lightning": "雷霆", "lizardman": "蜥蜴人", "lord": "领主",
    "macaron": "马卡龙", "mage": "法师", "magic": "魔法",
    "magician": "魔术师", "maiden": "少女", "master": "大师", "mercenary": "佣兵", "monk": "僧",
    "monkey": "猿", "mki": "一型", "neostone": "新石", "ninja": "忍者", "occult": "神秘", "onimusha": "鬼武者",
    "onmyouji": "阴阳师", "oracle": "神谕者", "panda": "熊猫", "plasma": "等离子", "polar": "极地",
    "pierrette": "皮埃雷特", "pirate": "海盗", "princess": "公主", "priest": "祭司",
    "pudding": "布丁", "puppeteer": "傀儡师", "pure": "纯香草",
    "qilin": "麒麟", "queen": "女王", "ranger": "游侠", "rider": "骑手", "sage": "贤者",
    "rune": "符文", "sapsaree": "萨普萨里", "sea": "海", "shadowcaster": "影术师",
    "sky": "天空", "slasher": "斩手",
    "slayer": "屠戮者", "specter": "幽影", "steel": "钢铁", "striker": "格斗家", "surfer": "冲浪手",
    "surprise": "惊喜", "swordsinger": "剑歌者", "swordsman": "剑士", "taebaek": "太白",
    "tea": "茶", "tiger": "白虎", "tomb": "古墓",
    "totemist": "图腾师", "twin": "双子", "undine": "水精灵", "unicorn": "独角兽", "valkyrja": "女武神",
    "vanilla": "香草", "vermilion": "朱雀", "warrior": "战士", "weapon": "兵器", "white": "白",
    "amazon": "亚马逊", "anubis": "阿努比斯", "dragon": "龙", "elemental": "元素",
    "fairy": "仙灵", "griffon": "格里芬",
    "golem": "魔像", "gollum": "咕噜", "grim": "死神", "harpy": "哈比", "imp": "小恶魔",
    "inferno": "火精灵", "jack": "南瓜", "lantern": "灯笼", "kobold": "炸弹狂",
    "living": "活体", "armor": "铠甲", "magical": "魔法", "archer": "弓手",
    "mammoth": "猛犸", "martial": "武术", "artist": "家", "mermaid": "人鱼",
    "minotauros": "牛头人", "mummy": "木乃伊", "mystic": "神秘", "witch": "女巫",
    "nine": "九尾", "tailed": "", "phantom": "幻影", "thief": "盗贼",
    "penguin": "企鹅", "pixie": "小仙子", "rakshasa": "罗刹", "robo": "机械",
    "salamander": "蜥蜴", "samurai": "武士", "serpent": "蛇妖", "succubus": "魅魔",
    "sylph": "希尔芙", "sylphid": "希尔菲德", "taoist": "道士", "vagabond": "流浪者",
    "vampire": "吸血鬼", "viking": "维京", "warden": "守卫", "warbear": "战熊", "werewolf": "狼人",
    "yeti": "雪人", "cow": "牛仔", "girl": "女郎", "bounty": "赏金", "hunter": "猎人",
    "charger": "冲锋手", "champion": "勇士", "drunken": "醉拳", "madeleine": "玛德琳",
}

FAMILY_TOKEN_ZH.update({
    "agent": "特工", "and": "与", "angels": "天使", "blacksmith": "铁匠",
    "bomber": "炸弹手", "captain": "船长", "cat": "猫", "commander": "指挥官",
    "elven": "精灵", "espresso": "浓缩咖啡", "fighter": "斗士", "giant": "巨人",
    "low": "低等", "o": "", "poison": "毒", "reaper": "收割者", "shark": "鲨鱼",
    "sniper": "狙击手", "string": "琴弦", "tailedfox": "九尾狐",
    "claw": "爪", "dual": "双", "elite": "精锐", "fox": "狐", "fu": "", "i": "一型",
    "kung": "功夫", "lollipop": "棒棒糖", "mk": "", "shadow": "影",
})

PROPER_NAME_ZH = {
    "aya": "绫", "bayek": "巴耶克", "ciri": "希里", "eivor": "艾沃尔", "ezio": "艾吉奥",
    "gandalf": "甘道夫", "geralt": "杰洛特", "hwoarang": "花郎", "inosuke": "伊之助",
    "jin": "仁", "kazama": "风间", "kassandra": "卡珊德拉", "legolas": "莱戈拉斯",
    "megumi": "惠", "fushiguro": "伏黑", "nezuko": "祢豆子", "kamado": "灶门",
    "nina": "妮娜", "williams": "威廉姆斯", "nobara": "野蔷薇", "kugisaki": "钉崎",
    "paul": "保罗", "phoenix": "菲尼克斯", "rick": "瑞克", "ryu": "隆",
    "satoru": "悟", "gojo": "五条", "shasha": "莎莎", "tanjiro": "炭治郎",
    "tetsuya": "铁也", "triss": "特莉丝", "werner": "维尔纳", "yennefer": "叶奈法",
    "yuji": "悠仁", "itadori": "虎杖", "zenitsu": "善逸", "agatsuma": "我妻",
    "chun": "春", "li": "丽", "dhalsim": "达尔西姆", "bison": "拜森",
    "aragorn": "阿拉贡", "kai": "凯",
    "hashibira": "嘴平", "ifrit": "伊夫里特", "inugami": "犬神", "harpu": "哈勒普",
    "howl": "霍尔", "m": "", "order": "秩序",
}

ELEMENT_NAME_ZH = {
    "WATER": "水",
    "FIRE": "火",
    "WIND": "风",
    "LIGHT": "光",
    "DARK": "暗",
}

EFFECT_NAME_ZH = {
    "Increase ATK": "强攻",
    "Decrease ATK": "弱攻",
    "Increase ATK SPD": "加速",
    "Decrease ATK SPD": "减速",
    "Decrease DEF": "易伤",
    "Vulnerable": "易伤",
    "Shield": "护盾",
    "Continuous Recovery": "愈合",
    "Continuous Damage": "中毒",
    "Cleanse": "净化",
    "Stun": "眩晕",
    "Silence": "沉默",
    "Unrecoverable": "禁疗",
    "Beneficial Effects Blocked": "禁锢",
    "Increase ATB": "行动条增加",
    "Decrease ATB": "行动条减少",
    "Immunity": "免疫",
    "Invincibility": "无敌",
    "Remove Beneficial Effect": "驱散增益",
    "Decrease Cooltime": "冷却缩短",
    "Ally Attack": "协同攻击",
}

SKILL_NAME_PHRASE_ZH = {
    "Aqua Hurricane": "水之飓风",
    "Dark Gust": "黑暗强风",
    "Double Arrow": "双重箭",
    "Fire Hurricane": "火焰飓风",
    "Light Hurricane": "光之飓风",
    "Fiery Spear": "火焰之矛",
    "Heart Pierce": "穿心",
    "Triple Attack": "三连击",
    "Icy Spear": "冰之矛",
    "Ice Ball": "冰球",
    "Violent Stab": "猛烈突刺",
    "Lightning Spear": "闪电之矛",
    "Hurricane Swing": "飓风挥击",
    "Dark Spear": "黑暗之矛",
    "Massacre": "屠杀",
    "Holy Spear": "神圣之矛",
    "Light Ball": "光球",
    "Furious Pierce": "愤怒穿刺",
    "Spirit Ball": "灵气球",
    "Shooting Star": "流星",
    "Pep Talk": "激励",
    "Crow Summoning": "乌鸦召唤",
    "Toad Poison": "蟾蜍毒液",
    "Spell of Strengthening": "强化咒文",
    "Jealousy": "嫉妒",
    "Spell of Removal": "解除咒文",
    "Comet Summoning": "彗星召唤",
    "Thorny Bush Summoning": "荆棘丛召唤",
    "Absorb Energy": "吸收能量",
    "Holy Call": "神圣召唤",
    "Slash Hook": "钩斩",
    "Fire Burst": "火焰爆发",
    "Heavy Slash": "重斩",
    "Wall of Ice": "冰墙",
    "Shadow Burst": "暗影爆发",
    "Bite": "撕咬",
    "Double Attack": "双重攻击",
    "Begin Hunt": "开始狩猎",
    "Group Hunt": "集体狩猎",
    "Thrash": "猛击",
    "Roar": "咆哮",
    "Counterblow": "反击",
    "Crouch": "蹲伏",
    "Clean Shot": "精准射击",
    "Onslaught": "猛攻",
    "Fire Ball": "火球",
    "Rapidity": "迅捷",
    "Resurge": "再动",
    "Peace": "平静",
    "Lightning Ball": "闪电球",
    "Triple Thunder": "三重雷击",
    "Shadow Ball": "暗影球",
    "Light of Recovery": "恢复之光",
    "Scratch": "抓伤",
    "Team Up": "协同攻击",
    "Seize": "夺取",
    "Smother": "窒息",
    "Mobilize": "动员",
    "Scar": "伤痕",
    "Purify": "净化",
    "Gust": "强风",
    "Ignite": "点燃",
    "Decelerate": "减速",
    "Ambush": "伏击",
    "Clash": "冲突",
}

SKILL_NAME_TOKEN_ZH = {
    "absorb": "吸收", "accelerate": "加速", "acid": "酸液", "ambush": "伏击",
    "ancestors": "先祖", "annihilate": "歼灭", "arrow": "箭", "attack": "攻击",
    "aura": "灵气", "aqua": "水之", "ball": "球", "barrier": "屏障", "bite": "撕咬",
    "blast": "爆破", "blessing": "祝福", "blood": "血", "blow": "一击",
    "body": "身体", "bolt": "电光", "bomb": "炸弹", "breath": "吐息", "burst": "爆发",
    "call": "召唤", "charge": "冲锋", "clean": "精准", "cleanse": "净化", "clash": "冲突",
    "counter": "反击", "counterattack": "反击", "counterblow": "反击", "curse": "诅咒",
    "cut": "斩击", "dark": "黑暗", "darkness": "黑暗", "dash": "突进", "death": "死亡",
    "decelerate": "减速", "destroy": "毁灭", "divine": "神圣", "double": "双重",
    "dragon": "龙", "energy": "能量", "enrage": "激怒", "explosion": "爆炸",
    "fang": "利牙", "fiery": "火焰", "fire": "火焰", "flame": "火焰", "frozen": "冰冻",
    "furious": "愤怒", "gale": "疾风", "god": "神", "group": "集体", "gust": "强风",
    "hammer": "重锤", "heart": "心脏", "heavy": "重", "holy": "神圣", "hook": "钩",
    "hostility": "敌意", "hunt": "狩猎", "hurricane": "飓风", "ice": "冰", "icy": "冰",
    "ignite": "点燃", "impact": "冲击", "light": "光", "lightning": "闪电",
    "massacre": "屠杀", "mobilize": "动员", "onslaught": "猛攻", "passive": "被动",
    "peace": "平静", "pierce": "穿刺", "poison": "毒", "power": "力量", "purify": "净化",
    "rage": "怒气", "rapidity": "迅捷", "recovery": "恢复", "resurge": "再动",
    "risky": "冒险", "roar": "咆哮", "scar": "伤痕", "scratch": "抓伤", "shadow": "暗影",
    "shield": "护盾", "shot": "射击", "slash": "斩", "sleep": "睡眠", "smother": "窒息",
    "spear": "矛", "spell": "咒语", "spirit": "灵魂", "spirits": "灵魂", "spurt": "突进",
    "stab": "突刺", "star": "星", "storm": "风暴", "strike": "打击", "swing": "挥击",
    "synergy": "协同", "tailwind": "顺风", "team": "协同", "thunder": "雷击",
    "thrash": "猛击", "triple": "三重", "violent": "猛烈", "wall": "墙", "will": "意志",
    "wind": "风", "wrath": "愤怒",
}

SKILL_NAME_TOKEN_ZH.update({
    "airbender": "驭风", "amputation": "截断", "angel": "天使", "armor": "铠甲",
    "backlash": "反冲", "bat": "蝙蝠", "blackout": "昏击", "blaze": "烈焰",
    "body": "身体", "boiling": "沸腾", "box": "盒", "camouflage": "伪装",
    "cards": "卡牌", "corrupt": "腐蚀", "crash": "冲击", "cyclone": "旋风",
    "dance": "舞", "dart": "飞镖", "deadly": "致命", "dispel": "驱散",
    "earthquake": "地震", "eternity": "永恒", "feast": "盛宴", "field": "领域",
    "flying": "飞舞", "friends": "伙伴", "fury": "狂怒", "glacial": "冰河",
    "great": "伟大", "guardian": "守护", "hailstorm": "冰雹风暴", "heal": "治疗",
    "immortality": "不灭", "kick": "踢", "killing": "杀戮", "magic": "魔法",
    "multiple": "多重", "nightfall": "夜幕", "noble": "贵族", "nova": "新星",
    "of": "之", "orb": "宝珠", "path": "道路", "pursuit": "追击",
    "purifying": "净化", "regenerate": "再生", "remove": "解除", "revenge": "复仇",
    "revival": "复活", "sandstorm": "沙暴", "shock": "冲击", "silent": "沉默",
    "slaughter": "屠戮", "slam": "猛撞", "snatch": "掠夺", "special": "特殊",
    "stomp": "践踏", "surprise": "惊喜", "tempest": "暴风", "throw": "投掷",
    "throwing": "投掷", "turbulence": "乱流", "vampire": "吸血", "volcano": "火山",
    "wave": "波浪", "weaken": "弱化", "whirlpool": "漩涡",
})

SKILL_NAME_TOKEN_ZH.update({
    "agreement": "契约", "aim": "瞄准", "ancient": "远古", "arcane": "奥术",
    "assault": "突袭", "axe": "斧", "battle": "战斗", "blade": "刃",
    "blessed": "祝福", "boomerang": "回旋镖", "brand": "烙印", "challenge": "挑战",
    "claws": "爪", "combo": "连击", "conversion": "转化", "crushing": "粉碎",
    "cure": "治愈", "cursed": "诅咒", "dancing": "舞动", "delicate": "精巧",
    "destroyer": "毁灭者", "devil": "恶魔", "devourer": "吞噬者", "elemental": "元素",
    "fairy": "仙灵", "fast": "疾速", "firing": "飞射", "fist": "拳",
    "flood": "洪流", "force": "力量", "forest": "森林", "grace": "恩典",
    "heavenly": "天界", "hell": "地狱", "horn": "角", "inevitable": "必然",
    "internal": "内在", "justice": "正义", "king": "王", "knighthood": "骑士道",
    "living": "生命", "mach": "马赫", "march": "进军", "master": "大师",
    "mega": "巨型", "moonlight": "月光", "mother": "母亲", "nature": "自然",
    "phoenix": "凤凰", "prayer": "祈祷", "protection": "守护", "provocation": "挑衅",
    "punishment": "惩戒", "return": "归来", "rocks": "岩石", "roundhouse": "回旋",
    "run": "奔跑", "savior": "救世主", "shout": "呐喊", "shriek": "尖啸",
    "slash": "斩击", "smash": "猛砸", "soaring": "腾空", "soul": "灵魂",
    "stones": "岩石", "strong": "强韧", "super": "超强", "taunting": "嘲讽",
    "teeth": "牙", "threat": "威胁", "throwing": "投掷", "touch": "触碰",
    "underworld": "冥界", "victory": "胜利", "wanderer": "流浪者", "waves": "波浪",
    "whip": "鞭", "wild": "野性", "wings": "羽翼", "wound": "创伤", "yoga": "瑜伽",
})


def family_display_name_zh(family):
    family_key = sanitize_id(family.get("family_key"))
    if family_key in FAMILY_NAME_ZH_OVERRIDES:
        return FAMILY_NAME_ZH_OVERRIDES[family_key]
    base_key = re.sub(r"_\d+$", "", family_key)
    words = [word for word in base_key.split("_") if word and word != "dr"]
    translated = [FAMILY_TOKEN_ZH.get(word) or PROPER_NAME_ZH.get(word) or "" for word in words]
    if any(translated):
        return "".join(part or "异界" for part in translated)
    family_id = str(family.get("family_id") or "").strip()
    return f"复刻族{family_id[-4:]}" if family_id else "复刻族"


def original_family_display_name(family):
    name = str(family.get("family_name_en") or "").strip()
    if name:
        return name
    family_key = sanitize_id(family.get("family_key"))
    return family_key.replace("_", " ").title() if family_key else "Unknown"


def original_monster_display_name(monster, fallback="Unknown"):
    name = str((monster or {}).get("name") or "").strip()
    return name or fallback


def original_skill_display_name(skill_record, fallback):
    name = str((skill_record or {}).get("name") or "").strip()
    return name or fallback


GENERIC_SKILL_NAMES = {
    "之", "之（被动）", "战技", "战技（被动）", "攻击", "魔法", "火焰", "灵魂", "刃", "爪", "牙", "拳", "踢", "箭",
    "射击", "打击", "斩击", "一击", "波浪", "冲击", "狩猎", "身体", "恶魔", "黑暗", "伙伴", "投掷",
    "力量", "黑暗力量",
}

SKILL_NAME_ACTION_BY_FAMILY = {
    "amazon": "穿心箭", "anubis": "噬魂击", "arcane_weapon": "秘械拳", "archangel": "天界裁决",
    "art_master": "墨影咒", "assassin": "影刃袭", "asura": "修罗斩", "barbaric_king": "蛮王斧",
    "battle_angel": "天使枪击", "battle_mammoth": "猛犸冲撞", "bearman": "熊掌重击", "beast_hunter": "猎兽矢",
    "beast_monk": "兽僧掌", "beast_rider": "骑兽突袭", "beetle_guardian": "甲角冲锋", "black_tea_bunny": "茶兔魔弹",
    "blade_dancer": "刃舞连斩", "boomerang_warrior": "回旋镖击", "bounty_hunter": "赏金连射",
    "brownie_magician": "布朗尼戏法", "cannon_girl": "炮火轰击", "centaur_knight": "人马枪击",
    "chakram_dancer": "环刃旋舞", "charger_shark": "鲨浪冲锋", "chimera": "兽爪突袭", "choco_knight": "巧骑重击",
    "cow_girl": "牛仔火枪", "cyborg": "机械飞踢", "death_knight": "死骑斩", "demon": "恶魔撕裂",
    "desert_queen": "沙后诅咒", "desert_warrior": "沙刃斩", "devil_maiden": "魔女冲击",
    "dice_magician": "骰子幻术", "dokkaebi_lord": "鬼王咒击", "dokkaebi_princess_and_sapsaree": "萨普萨里袭",
    "dr_plasma": "电浆冲击", "dragon": "龙息爆裂", "dragon_knight": "龙骑突刺", "drakan_warrior": "龙裔斩",
    "druid": "德鲁伊触击", "drunken_master": "醉拳踢", "dryad": "树妖藤击", "elemental": "元素冲击",
    "elven_ranger": "精灵连射", "epikion_priest": "祭司祷击", "fairy": "仙灵风击", "fairy_king": "仙王咒",
    "frankenstein": "科学怪拳", "gargoyle": "石像爪击", "garuda": "迦楼雷击", "giant_warrior": "巨人投掷",
    "gladiatrix": "女斗士刺", "golem": "魔像震击", "grim_reaper": "死神收割", "griffon": "格里芬突袭",
    "hacker": "骇客脉冲", "harg": "哈格突击", "harp_magician": "竖琴音波", "harpu": "哈勒普猛袭",
    "harpy": "哈比猎爪", "hell_lady": "地狱女王裁", "hellhound": "地狱犬扑咬", "high_elemental": "高等元素击",
    "horus": "荷鲁斯令", "howl": "霍尔轻咬", "ifrit": "魔力冲击", "imp": "小恶魔刺击",
    "inugami": "犬神撕裂", "joker": "小丑飞牌", "living_armor": "铠甲粉碎", "lizardman": "蜥蜴利牙",
    "magical_archer": "魔法箭", "martial_cat": "武斗猫拳", "martialcat": "武斗猫拳", "mystic_witch": "女巫召唤",
    "maned_boar": "野猪冲撞", "monster_flower": "藤花抽击",
    "mysticwitch": "女巫召唤", "ninja": "忍者疾斩", "pixie": "灵气球", "rakshasa": "罗刹鞭击",
    "salamander": "火蜥吐息", "sylph": "希尔芙投掷", "vagabond": "流浪斩", "vampire": "吸血蝙蝠",
    "viking": "维京斧击", "warbear": "战熊猛击", "yeti": "雪人重砸", "surprise_box": "机关礼盒",
    "pierrette": "幻牌突袭", "sage": "贤者星印", "sea_emperor": "海皇怒潮", "weapon_master": "兵刃风暴",
}

SKILL_NAME_EFFECT_SUFFIX = {
    "effect_stun_1": "震击", "effect_skill_block_1": "封技", "effect_heal_block_1": "断疗",
    "effect_buff_block_2": "禁锢", "effect_atk_down_30": "弱化", "effect_spd_down_30": "迟缓",
    "effect_def_down_35": "破甲", "effect_vulnerable_20": "破甲", "effect_glancing_1": "迷影",
    "effect_poison_10": "毒袭", "effect_dispel_buff_1": "驱散", "effect_atk_up_30": "战吼",
    "effect_spd_up_30": "疾行", "effect_shield_wall_30": "守护", "effect_guard_15": "固守",
    "effect_endure_1": "不屈", "effect_shield_20": "护盾", "effect_regen_10": "愈合",
    "effect_cleanse_1": "净化", "effect_immunity_2": "庇护", "effect_invincible_1": "无敌",
    "effect_reduce_cooldown_1": "重整", "effect_team_up_1": "协击",
}

SKILL_NAME_ROLE_PREFIX_ALIASES = {
    "amazon": ("亚马逊",),
    "anubis": ("阿努比斯",),
    "archangel": ("天界", "大天使"),
    "battle_mammoth": ("战斗", "猛犸"),
    "bearman": ("熊人", "熊掌"),
    "beast_hunter": ("猎兽", "兽猎"),
    "beast_monk": ("兽僧",),
    "beast_rider": ("兽骑",),
    "brownie_magician": ("布朗尼",),
    "cannon_girl": ("炮击女郎", "炮火"),
    "centaur_knight": ("人马",),
    "charger_shark": ("鲨浪", "冲锋手鲨鱼"),
    "cow_girl": ("牛仔",),
    "death_knight": ("死骑", "死亡骑士"),
    "demon": ("恶魔",),
    "desert_queen": ("沙后", "沙漠女王"),
    "dice_magician": ("骰子",),
    "dragon": ("龙",),
    "dragon_knight": ("龙骑",),
    "elemental": ("元素",),
    "elven_ranger": ("精灵",),
    "epikion_priest": ("祭司", "艾匹基恩祭"),
    "fairy": ("仙灵", "仙女"),
    "fairy_king": ("仙王", "仙灵王"),
    "frankenstein": ("科学怪",),
    "gargoyle": ("石像",),
    "garuda": ("迦楼", "迦楼罗"),
    "giant_warrior": ("巨人",),
    "golem": ("魔像",),
    "grim_reaper": ("死神",),
    "griffon": ("格里芬",),
    "harg": ("哈格",),
    "harp_magician": ("竖琴",),
    "harpu": ("哈勒普",),
    "harpy": ("哈比",),
    "hellhound": ("地狱犬",),
    "high_elemental": ("高等元素",),
    "horus": ("荷鲁斯",),
    "howl": ("霍尔",),
    "imp": ("小恶魔",),
    "inugami": ("犬神",),
    "joker": ("小丑",),
    "lizardman": ("蜥蜴", "蜥蜴人"),
    "magic_knight": ("魔法骑士",),
    "magical_archer": ("魔法", "魔法弓手"),
    "martial_artist": ("武术家",),
    "martial_cat": ("武斗猫",),
    "martialcat": ("武斗猫",),
    "mermaid": ("人鱼",),
    "minotauros": ("牛头人",),
    "mummy": ("木乃伊",),
    "mystic_witch": ("女巫",),
    "mysticwitch": ("女巫",),
    "ninja": ("忍者",),
    "nine_tailed_fox": ("九尾狐",),
    "panda_warrior": ("熊猫战士",),
    "penguin_knight": ("企鹅骑士",),
    "phoenix": ("凤凰",),
    "pixie": ("灵气", "小仙子"),
    "polar_queen": ("极地女王",),
    "rakshasa": ("罗刹",),
    "salamander": ("火蜥", "蜥蜴"),
    "samurai": ("武士",),
    "sea_emperor": ("海皇", "海帝王"),
    "serpent": ("蛇妖",),
    "sniper_mk_i": ("狙击手异", "狙击手一型", "狙击手"),
    "string_master": ("琴弦大师",),
    "sylph": ("希尔芙",),
    "sylphid": ("希尔菲德",),
    "taoist": ("道士",),
    "undine": ("水精灵",),
    "unicorn": ("独角兽",),
    "vagabond": ("流浪者", "流浪"),
    "valkyrja": ("女武神",),
    "vampire": ("吸血鬼", "吸血"),
    "viking": ("维京",),
    "warbear": ("战熊",),
    "werewolf": ("狼人",),
    "yeti": ("雪人",),
}

LEGACY_SKILL_OWNER_BY_KEY = {
    "battle_scorpion": ("战斗蝎", "Attack", "Dark"),
    "belladeon": ("犬神", "Support", "Light"),
    "bernard": ("格里芬", "Support", "Wind"),
    "colleen": ("哈勒普", "Support", "Fire"),
    "darion": ("流浪骑士", "Defense", "Light"),
    "elemental": ("元素", "Attack", "Fire"),
    "fairy": ("仙女", "Support", "Light"),
    "forest_keeper": ("森林守卫", "Defense", "Wind"),
    "fran": ("仙女女王", "Support", "Light"),
    "ghost": ("幽灵", "Attack", "Dark"),
    "hellhound": ("地狱犬", "Attack", "Fire"),
    "howl": ("霍尔", "Support", "Water"),
    "horned_frog": ("角蛙", "Defense", "Water"),
    "hwa": ("罗刹", "Attack", "Fire"),
    "imp": ("小恶魔", "Attack", "Fire"),
    "jeanne": ("圣骑士", "Defense", "Light"),
    "konamiya": ("迦楼罗", "Support", "Water"),
    "kro": ("犬神", "Attack", "Dark"),
    "lindermen": ("低阶元素", "Attack", "Light"),
    "loren": ("牛仔", "Support", "Light"),
    "lushen": ("小丑", "Attack", "Wind"),
    "low_elemental": ("低等元素", "Attack", "Water"),
    "maned_boar": ("鬃毛野猪", "Defense", "Water"),
    "mav": ("企鹅骑士", "Defense", "Wind"),
    "megan": ("女巫", "Support", "Water"),
    "mimick": ("宝箱怪", "Defense", "Dark"),
    "mischievous_bat": ("恶作剧蝙蝠", "Attack", "Dark"),
    "martialcat_counter": ("武斗猫", "Attack", "Wind"),
    "monster_bite": ("怪物", "Attack", "Water"),
    "monster_body_bump": ("怪物", "Defense", "Water"),
    "monster_bully": ("怪物", "Attack", "Water"),
    "monster_claw_attack": ("怪物", "Attack", "Water"),
    "monster_crushing_rocks": ("岩石怪", "Attack", "Light"),
    "monster_flower": ("怪物花", "Attack", "Fire"),
    "monster_gust_of_sand": ("沙尘怪", "Attack", "Water"),
    "monster_sacred_water": ("元素怪", "Support", "Water"),
    "monster_slashing_air": ("风刃怪", "Attack", "Wind"),
    "monster_splinter_attack": ("森林守卫", "Attack", "Wind"),
    "monster_spore_shoot": ("怪物花", "Attack", "Wind"),
    "monster_spore_throw": ("蘑菇", "Attack", "Wind"),
    "monster_ultrasonic_wave": ("蝙蝠", "Attack", "Dark"),
    "mushroom": ("蘑菇", "Attack", "Water"),
    "naomi": ("武斗猫", "Attack", "Wind"),
    "raoq": ("犬神", "Attack", "Fire"),
    "sabrina": ("回旋镖战士", "Attack", "Water"),
    "salamander": ("火蜥蜴", "Attack", "Fire"),
    "sandman": ("睡魔", "Support", "Light"),
    "shaina": ("环刃舞女", "Attack", "Fire"),
    "shannon": ("小仙子", "Support", "Wind"),
    "sigmarus": ("凤凰", "Attack", "Water"),
    "skull_soldier": ("骷髅士兵", "Defense", "Dark"),
    "slime": ("史莱姆", "Defense", "Water"),
    "spectra": ("格里芬", "Attack", "Fire"),
    "surprise_box": ("惊喜箱", "Defense", "Water"),
    "talia": ("环刃舞女", "Attack", "Water"),
    "tyron": ("希尔芙", "Support", "Water"),
    "verdehile": ("吸血鬼", "Attack", "Fire"),
    "veromos": ("伊夫里特", "Support", "Dark"),
    "viking": ("维京", "Attack", "Dark"),
    "warbear": ("战熊", "Defense", "Water"),
    "yeti": ("雪人", "Defense", "Water"),
}


def is_generic_skill_name(name):
    value = str(name or "").strip()
    plain = value.replace("（被动）", "")
    if not value:
        return True
    if len(plain) <= 1:
        return True
    if value in GENERIC_SKILL_NAMES or plain in GENERIC_SKILL_NAMES:
        return True
    if "复刻角色" in plain or "异界" in plain:
        return True
    if plain.startswith("之") or plain.endswith("之"):
        return True
    if plain.startswith("触碰之") or plain.startswith("角之") or plain.endswith("之黑暗"):
        return True
    if plain.endswith("奥义") or plain.endswith("打击") or plain.endswith("忍耐"):
        return True
    return False


def family_key_from_skill_id(skill_id):
    value = str(skill_id or "")
    match = re.match(r"skill_sw_auto_(?:water|fire|wind|light|dark)_(.+)_([123])$", value)
    if match:
        return match.group(1)
    match = re.match(r"skill_sw_(.+)_([123])$", value)
    if match and match.group(1) in LEGACY_SKILL_OWNER_BY_KEY:
        return match.group(1)
    match = re.match(r"skill_sw_(?:water|fire|wind|light|dark)_(.+)_([123])$", value)
    if match:
        return match.group(1)
    if value.startswith("skill_sw_monster_"):
        return value.removeprefix("skill_sw_")
    return ""


def skill_owner_profile(skill_id, preferred_family_zh=""):
    family_key = family_key_from_skill_id(skill_id)
    skill_element = element_from_skill_id(skill_id)
    owner = LEGACY_SKILL_OWNER_BY_KEY.get(family_key)
    if owner:
        family_zh, profession, element = owner
        if skill_element:
            element = skill_element
        return family_key, family_zh, profession, element
    family_zh = str(preferred_family_zh or translate_family_key_zh(family_key) or "").strip()
    if family_zh in {"复刻角色", "异界"}:
        family_zh = ""
    return family_key, family_zh, "", skill_element


def primary_effect_id(effect_ids):
    for token in str(effect_ids or "").split(","):
        _, effect_id, _ = split_effect_token(token.strip())
        if effect_id and effect_id != "effect_team_up_1":
            return effect_id
    return ""


def strip_role_prefix_from_skill_name(name, family_key="", family_zh=""):
    value = str(name or "").strip()
    if not value:
        return value
    passive_suffix = "（被动）" if "（被动）" in value else ""
    core = re.sub(r"[（(]\s*被.*$", "", value.replace("（被动）", "").replace("(被动)", "")).strip()
    if not core:
        return value
    prefixes = set(SKILL_NAME_ROLE_PREFIX_ALIASES.get(str(family_key or ""), ()))
    translated = translate_family_key_zh(family_key)
    if translated and translated not in {"复刻角色", "异界"}:
        prefixes.add(translated)
        prefixes.add(normalize_short_hanzi_name(translated, max_len=4, filler=""))
    if family_zh:
        prefixes.add(str(family_zh).strip())
        prefixes.add(normalize_short_hanzi_name(family_zh, max_len=4, filler=""))
    for prefix in sorted((item for item in prefixes if item), key=len, reverse=True):
        if len(prefix) < 2 or not core.startswith(prefix):
            continue
        candidate = core[len(prefix):].strip("之· ")
        if is_valid_skill_name_without_role(candidate):
            return candidate + passive_suffix
    return value


def is_valid_skill_name_without_role(name):
    value = str(name or "").strip()
    if len(value) < 2 or len(value) > 6:
        return False
    if value in GENERIC_SKILL_NAMES:
        return False
    if value in {"爆发", "突袭", "连击", "击", "技", "术"}:
        return False
    if value.startswith("之") or value.endswith("之"):
        return False
    return True


def skill_name_is_role_only(name, family_key="", family_zh=""):
    core = re.sub(r"[（(]\s*被.*$", "", str(name or "").replace("（被动）", "").replace("(被动)", "")).strip()
    if not core:
        return True
    prefixes = set(SKILL_NAME_ROLE_PREFIX_ALIASES.get(str(family_key or ""), ()))
    translated = translate_family_key_zh(family_key)
    if translated and translated not in {"复刻角色", "异界"}:
        prefixes.add(translated)
        prefixes.add(normalize_short_hanzi_name(translated, max_len=4, filler=""))
    if family_zh:
        prefixes.add(str(family_zh).strip())
        prefixes.add(normalize_short_hanzi_name(family_zh, max_len=4, filler=""))
    return any(core == prefix for prefix in prefixes if prefix)


def passive_skill_display_name(base):
    value = re.sub(r"[（(]\s*被.*$", "", str(base or "").replace("（被动）", "").replace("(被动)", "")).strip()
    value = normalize_generated_skill_name_zh(value)
    value = normalize_short_hanzi_name(value, max_len=4, filler="技")
    return f"{value}（被动）"


def build_evocative_skill_name(skill_id, fallback_name, family_zh, slot_index, skill_category, skill_type, target_type, effect_ids, labels):
    family_key = family_key_from_skill_id(skill_id)
    fallback_plain = re.sub(r"[（(]\s*被.*$", "", str(fallback_name or "").replace("（被动）", "").replace("(被动)", "")).strip()
    family_plain = normalize_short_hanzi_name(family_zh, max_len=4, filler="")
    fallback_is_bad_passive = (
        skill_category == "Passive"
        and (
            not fallback_plain
            or "异" in fallback_plain
            or fallback_plain == family_plain
            or skill_name_is_role_only(fallback_plain, family_key, family_zh)
            or fallback_plain in {"爆发", "突袭", "连击"}
        )
    )
    if skill_category == "Passive" and fallback_name and not has_latin(fallback_name) and not fallback_is_bad_passive:
        return passive_skill_display_name(strip_role_prefix_from_skill_name(fallback_name, family_key, family_zh))
    if fallback_name and not fallback_is_bad_passive and not is_generic_skill_name(fallback_name) and not has_latin(fallback_name):
        return normalize_generated_skill_name_zh(strip_role_prefix_from_skill_name(fallback_name, family_key, family_zh))
    base = SKILL_NAME_ACTION_BY_FAMILY.get(family_key)
    if not base:
        base = build_auto_skill_name(family_zh, slot_index, skill_type, labels)
    base = strip_role_prefix_from_skill_name(base, family_key, family_zh)
    if skill_category == "Passive":
        return passive_skill_display_name(base)
    if skill_type == "Heal":
        suffix = "疗愈" if target_type != "AllAlly" else "祝福"
    elif skill_type == "Buff":
        suffix = "战吼" if "effect_atk_up_30" in str(effect_ids or "") else "庇护"
    elif skill_type == "Debuff":
        suffix = "压制"
    elif skill_type == "Effect":
        suffix = "守护" if target_type == "Self" else "灵印"
    else:
        suffix = SKILL_NAME_EFFECT_SUFFIX.get(primary_effect_id(effect_ids), "")
    if suffix and suffix not in base and len(base) <= 4:
        base = f"{base}{suffix}"
    return normalize_generated_skill_name_zh(normalize_short_hanzi_name(strip_role_prefix_from_skill_name(base, family_key, family_zh), max_len=6, filler="技"))


def has_hanzi(value):
    return bool(re.search(r"[\u4e00-\u9fff]", str(value or "")))


def has_latin(value):
    return bool(re.search(r"[A-Za-z]", str(value or "")))


def translate_family_key_zh(family_key):
    family_key = sanitize_id(family_key)
    if not family_key or family_key == "unknown":
        return "复刻角色"
    if family_key in FAMILY_NAME_ZH_OVERRIDES:
        return FAMILY_NAME_ZH_OVERRIDES[family_key]
    if family_key in FAMILY_TOKEN_ZH:
        return FAMILY_TOKEN_ZH[family_key]
    if family_key in PROPER_NAME_ZH:
        return PROPER_NAME_ZH[family_key]
    words = [word for word in family_key.split("_") if word and word != "dr"]
    translated = [FAMILY_TOKEN_ZH.get(word) or PROPER_NAME_ZH.get(word) or "异界" for word in words]
    return "".join(translated) if translated else "复刻角色"


def translate_character_name_from_text_id(text_id, english_name):
    match = re.match(r"TXT_CHAR_SW_([A-Z]+)_(.+)_(?:NAME|PREFIX)$", str(text_id or ""))
    if not match:
        return ""
    family = translate_family_key_zh(match.group(2).lower())
    base = family
    if has_latin(base):
        base = re.sub(r"[A-Za-z]+", "异界", base)
    if has_hanzi(base):
        return base
    return str(english_name or "")


def translate_skill_name_zh(name):
    value = str(name or "").strip()
    if not value or has_hanzi(value):
        return normalize_generated_skill_name_zh(value)
    passive = bool(re.search(r"\(\s*Passive\s*\)", value, flags=re.IGNORECASE))
    clean = re.sub(r"\(\s*Passive\s*\)", "", value, flags=re.IGNORECASE).strip()
    if clean in SKILL_NAME_PHRASE_ZH:
        translated = SKILL_NAME_PHRASE_ZH[clean]
    else:
        readable = re.sub(r"([a-z])([A-Z])", r"\1 \2", clean)
        readable = re.sub(r"'s\b", "", readable, flags=re.IGNORECASE)
        readable = readable.replace("'", " ")
        parts = re.findall(r"[A-Za-z]+|\d+", readable)
        translated_parts = []
        for part in parts:
            if part.isdigit():
                translated_parts.append(part)
                continue
            token = SKILL_NAME_TOKEN_ZH.get(part.lower(), "")
            if token:
                translated_parts.append(token)
        translated = "".join(translated_parts) if translated_parts else "战技"
    if translated != clean and has_latin(translated):
        translated_parts = [
            part if part.isdigit() else SKILL_NAME_TOKEN_ZH.get(part.lower(), part)
            for part in re.findall(r"[A-Za-z]+|\d+", translated)
        ]
        translated = "".join(translated_parts) if translated_parts else translated
    if passive and "被动" not in translated:
        translated = f"{translated}（被动）"
    return normalize_generated_skill_name_zh(translated)


def normalize_generated_skill_name_zh(name):
    value = str(name or "").strip()
    if not value:
        return value
    value = value.replace("秘术", "")
    value = re.sub(r"(战技)+", "战技", value)
    value = re.sub(r"(灵印)+", "灵印", value)
    value = value.strip(" ·-_/")
    return value or "战技"


def translate_language_text_zh(text_id, zh, en, comment):
    zh_value = "" if zh is None else str(zh)
    en_value = "" if en is None else str(en)
    text_id = str(text_id or "")
    comment = str(comment or "")
    source_en = en_value or zh_value

    if not has_latin(zh_value) or has_hanzi(zh_value):
        if text_id.startswith("TXT_CHAR_SW_") and text_id.endswith("_DESC") and has_latin(zh_value):
            return translate_character_desc_zh(text_id, zh_value, source_en), source_en
        return zh_value, en_value

    if text_id.startswith("TXT_EFFECT_") and text_id.endswith("_NAME"):
        return EFFECT_NAME_ZH.get(source_en, translate_skill_name_zh(source_en)), source_en
    if text_id.startswith("TXT_SKILL_") and text_id.endswith("_NAME"):
        return translate_skill_name_zh(source_en), source_en
    if text_id.startswith("TXT_CHAR_SW_") and (text_id.endswith("_NAME") or text_id.endswith("_PREFIX")):
        return translate_character_name_from_text_id(text_id, source_en) or translate_skill_name_zh(source_en), source_en
    if text_id.startswith("TXT_CHAR_SW_") and text_id.endswith("_DESC"):
        return translate_character_desc_zh(text_id, zh_value, source_en), source_en
    return zh_value, en_value


def translate_character_desc_zh(text_id, zh, en):
    match = re.match(r"TXT_CHAR_SW_([A-Z]+)_(.+)_DESC$", str(text_id or ""))
    if not match:
        return zh
    name = translate_character_name_from_text_id(f"TXT_CHAR_SW_{match.group(1)}_{match.group(2)}_NAME", en)
    if has_latin(name):
        name = re.sub(r"[A-Za-z]+", "异界", name)
    profession_match = re.search(r"职业定位为([\u4e00-\u9fff]+)", str(zh or ""))
    profession = profession_match.group(1) if profession_match else "战斗"
    return f"{name}，固定三项常规技能，职业定位为{profession}。"


def normalize_defense_stat_terms(text_id, text):
    value = "" if text is None else str(text)
    if not value:
        return value

    text_id = str(text_id or "")
    if not (
        text_id.startswith("TXT_SKILL_")
        or text_id.startswith("TXT_EFFECT_")
        or (text_id.startswith("TXT_CHAR_") and text_id.endswith("_DESC"))
        or text_id.startswith("TXT_CHAT_")
    ):
        return value

    replacements = [
        ("已破防目标", "带易伤目标"),
        ("未破防目标", "未带易伤目标"),
        ("降低其攻击和防御", "降低其攻击并施加易伤"),
        ("降低攻击和防御", "降低攻击并施加易伤"),
        ("降低目标防御", "施加易伤"),
        ("降低防御", "施加易伤"),
        ("降低其防御", "施加易伤"),
        ("破防", "易伤"),
        ("防御减少", "易伤"),
        ("防御提升", "获得固守"),
        ("防御增加", "获得固守"),
        ("增加防御", "获得固守"),
        ("提升防御", "获得固守"),
        ("无视防御", "造成强力伤害"),
        ("ignore defense", "deal heavy damage"),
        ("ignores defense", "deals heavy damage"),
        ("defense is ignored", "heavy damage is dealt"),
        ("enemy's defense is ignored", "heavy damage is dealt"),
        ("decrease its defense", "apply vulnerable"),
        ("decrease the enemy's defense", "apply vulnerable"),
        ("decrease def", "apply vulnerable"),
    ]
    for old, new in replacements:
        value = value.replace(old, new)
    return value


def normalize_status_effect_name_terms(text_id, text):
    value = "" if text is None else str(text)
    if not value:
        return value

    text_id = str(text_id or "")
    if not (
        text_id.startswith("TXT_SKILL_")
        or text_id.startswith("TXT_EFFECT_")
        or text_id.startswith("TXT_CHAT_")
    ):
        return value

    replacements = [
        ("攻击增加", "强攻"),
        ("攻击减少", "弱攻"),
        ("速度增加", "加速"),
        ("速度减少", "减速"),
        ("持续恢复", "愈合"),
        ("持续伤害", "中毒"),
        ("阻止强化", "禁锢"),
        ("降低攻击", "施加弱攻"),
        ("降低其攻击", "对其施加弱攻"),
        ("降低目标攻击", "对目标施加弱攻"),
        ("降低速度", "施加减速"),
        ("降低其速度", "对其施加减速"),
        ("降低目标速度", "对目标施加减速"),
    ]
    for old, new in replacements:
        value = value.replace(old, new)
    return value


def localize_language_text_rows(text_rows):
    localized = []
    for index, row in enumerate(text_rows):
        if index == 0 and row[:4] == ["Id", "ZhCN", "EnUS", "Comment"]:
            localized.append(row)
            continue
        if len(row) < 4:
            localized.append(row)
            continue
        text_id, zh, en, comment = row[:4]
        zh, en = translate_language_text_zh(text_id, zh, en, comment)
        zh = normalize_defense_stat_terms(text_id, zh)
        en = normalize_defense_stat_terms(text_id, en)
        zh = normalize_status_effect_name_terms(text_id, zh)
        en = normalize_status_effect_name_terms(text_id, en)
        localized.append([text_id, zh, en, comment, *row[4:]])
    return localized


def strip_element_display_prefix(name):
    value = str(name or "")
    if len(value) > 1 and value[0] in "水火风光暗":
        return value[1:]
    return value


def normalize_short_hanzi_name(name, max_len=6, filler="名"):
    value = str(name or "").strip().replace(" ", "")
    if len(value) > max_len:
        value = value[:max_len]
    if not filler:
        return value
    while len(value) < 2:
        value += filler
    return value


def load_swarfarm_skill_records():
    import_path = Path("generated/audit/original_vs_current/swarfarm_skills.json")
    if not import_path.exists():
        return {}
    records = json.loads(import_path.read_text(encoding="utf-8"))
    return {int(row.get("id")): row for row in records if row.get("id") is not None}


def load_swarfarm_monster_records():
    if not SWARFARM_MONSTERS_PATH.exists():
        return []
    records = json.loads(SWARFARM_MONSTERS_PATH.read_text(encoding="utf-8"))
    if isinstance(records, dict):
        return list(records.values())
    return records


def original_final_cooldown(skill_record):
    if not skill_record or skill_record.get("passive"):
        return 0
    cooldown = int(skill_record.get("cooltime") or 0)
    if cooldown <= 0:
        return 0
    reduction = 0
    for upgrade in skill_record.get("upgrades") or []:
        if "Cooltime" in str(upgrade.get("effect") or ""):
            reduction += int(upgrade.get("amount") or 0)
    return max(0, cooldown - reduction)


def parse_attack_power_from_formula(skill_record):
    formula = str((skill_record or {}).get("multiplier_formula") or "")
    atk_coeffs = [float(item) for item in re.findall(r"([0-9]+(?:\.[0-9]+)?)\s*\*\s*\{ATK\}", formula)]
    if atk_coeffs:
        return min(9.0, max(0.5, sum(atk_coeffs)))
    if int((skill_record or {}).get("hits") or 0) > 0:
        return 3.4
    return 0


def parse_original_formula_coefficients(skill_record):
    formula = str((skill_record or {}).get("multiplier_formula") or "")
    result = {}
    token_map = {
        "ATK": "atk",
        "DEF": "def",
        "MAX HP": "self_max_hp",
        "Target MAX HP": "target_max_hp",
        "SPD": "speed",
    }
    for value, token in re.findall(r"([0-9]+(?:\.[0-9]+)?)\s*\*\s*\{([^}]+)\}", formula):
        key = token_map.get(token.strip())
        if key:
            result[key] = result.get(key, 0.0) + float(value)
    return result


def original_formula_attack_power(skill_record):
    coeffs = parse_original_formula_coefficients(skill_record)
    return min(9.0, max(0.5, coeffs.get("atk", 0.0))) if coeffs.get("atk", 0.0) > 0 else 0


def original_formula_mechanic_params(skill_record):
    coeffs = parse_original_formula_coefficients(skill_record)
    params = {}
    mechanics = []
    if coeffs.get("self_max_hp", 0) > 0:
        mechanics.append("SelfMaxHpDamage")
        params["self_max_hp"] = f"{coeffs['self_max_hp'] * SELF_MAX_HP_DAMAGE_RATIO_SCALE:g}"
    if coeffs.get("target_max_hp", 0) > 0:
        mechanics.append("TargetMaxHpDamage")
        params["target_max_hp"] = f"{coeffs['target_max_hp']:g}"
    if coeffs.get("speed", 0) > 0:
        mechanics.append("SpeedScalingDamage")
        params["speed_damage"] = f"{coeffs['speed']:g}"
    return mechanics, params


def effect_token(effect_id, chance=None, self_target=False):
    prefix = "self:" if self_target else ""
    if effect_id == "effect_cleanse_1":
        chance = None
    if chance is not None and 0 < chance < 100:
        return f"{prefix}{effect_id}@{int(round(chance))}"
    return f"{prefix}{effect_id}"


POSITIVE_EFFECT_IDS = {
    "effect_atk_up_30", "effect_spd_up_30", "effect_shield_wall_30", "effect_guard_15", "effect_endure_1", "effect_shield_20",
    "effect_regen_10", "effect_cleanse_1", "effect_gauge_up_10", "effect_gauge_up_15",
    "effect_gauge_up_20", "effect_gauge_up_25", "effect_gauge_up_30", "effect_gauge_up_35",
    "effect_gauge_up_50", "effect_gauge_up_100", "effect_immunity_2", "effect_invincible_1",
    "effect_reduce_cooldown_1", "effect_team_up_1",
}

ENEMY_EFFECT_IDS = {
    "effect_atk_down_30", "effect_spd_down_30", "effect_def_down_35", "effect_vulnerable_20", "effect_glancing_1", "effect_poison_10",
    "effect_stun_1", "effect_skill_block_1", "effect_heal_block_1", "effect_buff_block_2",
    "effect_gauge_down_10", "effect_gauge_down_15", "effect_gauge_down_20", "effect_gauge_down_25",
    "effect_gauge_down_30", "effect_gauge_down_50", "effect_gauge_down_75", "effect_dispel_buff_1",
}

EFFECT_LABELS = {
    "effect_atk_up_30": "强攻", "effect_atk_down_30": "弱攻",
    "effect_spd_up_30": "加速", "effect_spd_down_30": "减速",
    "effect_def_up_40": "固守", "effect_def_down_35": "易伤",
    "effect_vulnerable_20": "易伤", "effect_shield_wall_30": "减伤",
    "effect_glancing_1": "偏斜", "effect_guard_15": "固守",
    "effect_endure_1": "忍耐", "effect_shield_20": "护盾",
    "effect_regen_10": "愈合", "effect_poison_10": "中毒", "effect_cleanse_1": "净化",
    "effect_stun_1": "眩晕", "effect_skill_block_1": "禁技", "effect_heal_block_1": "禁疗",
    "effect_buff_block_2": "禁锢", "effect_immunity_2": "免疫", "effect_invincible_1": "无敌",
    "effect_dispel_buff_1": "驱散", "effect_reduce_cooldown_1": "冷却缩短", "effect_team_up_1": "协同攻击",
}


def split_effect_token(token):
    value = str(token or "")
    self_target = value.startswith("self:")
    if self_target:
        value = value[len("self:"):]
    if "@" in value:
        effect_id, chance = value.split("@", 1)
        suffix = f"@{chance}"
    else:
        effect_id, suffix = value, ""
    return self_target, effect_id, suffix


def normalize_effect_tokens_for_skill(effect_ids, skill_type, target_type):
    if isinstance(effect_ids, str):
        effect_ids = [item.strip() for item in effect_ids.split(",") if item.strip()]
    normalized = []
    mechanic_labels = [token for token in effect_ids if token and not str(token).startswith("effect_") and not str(token).startswith("self:effect_")]
    for token in effect_ids:
        self_target, effect_id, suffix = split_effect_token(token)
        if not effect_id:
            continue
        if skill_type in {"Damage", "Debuff"} and effect_id in ENEMY_EFFECT_IDS:
            self_target = False
        if skill_type in {"Damage", "Debuff"} and effect_id in POSITIVE_EFFECT_IDS:
            self_target = True
        if (skill_type in {"Heal", "Buff"} or (skill_type == "Effect" and ("Ally" in target_type or target_type == "Self"))) and effect_id in ENEMY_EFFECT_IDS:
            continue
        normalized.append(("self:" if self_target else "") + effect_id + suffix)

    labels = []
    for token in normalized:
        _, effect_id, _ = split_effect_token(token)
        if effect_id.startswith("effect_gauge_up_"):
            label = "行动提前"
        elif effect_id.startswith("effect_gauge_down_"):
            label = "行动延后"
        else:
            label = EFFECT_LABELS.get(effect_id)
        if label:
            labels.append(label)
    labels.extend(mechanic_labels)
    return normalized, labels


AUTO_SKILL_LABEL_ALIASES = {
    "攻击减少": "弱攻",
    "速度减少": "减速",
    "攻击增加": "强攻",
    "速度增加": "加速",
    "阻止强化": "禁锢",
}


def normalize_auto_skill_labels(labels):
    normalized = []
    for label in labels or []:
        label = AUTO_SKILL_LABEL_ALIASES.get(str(label), str(label))
        if label and label not in normalized:
            normalized.append(label)
    return normalized


ORIGINAL_CORE_EFFECT_KEYWORDS = [
    ("effect_spd_down_30", ("decrease its attack speed", "decrease the enemy's attack speed", "decrease atk spd", "decrease spd")),
    ("effect_atk_down_30", ("decrease its attack power", "decrease the enemy's attack power", "decrease atk", "decrease attack power")),
    ("effect_vulnerable_20", ("brand", "increase damage")),
    ("effect_vulnerable_20", ("decrease its defense", "decrease the enemy's defense", "decrease def")),
    ("effect_heal_block_1", ("disturb its hp recovery", "disturb hp recovery", "unrecoverable")),
    ("effect_buff_block_2", ("block beneficial effects", "beneficial effects block", "beneficial effects blocked")),
    ("effect_stun_1", ("stun", "freeze", "sleep")),
]


def ensure_original_core_effect_tokens(effect_ids, labels, skill_record):
    desc = str((skill_record or {}).get("description") or "").lower()
    if not desc:
        return effect_ids, labels

    tokens = list(effect_ids or [])
    label_list = list(labels or [])
    existing = {split_effect_token(token)[1] for token in tokens if split_effect_token(token)[1]}
    for effect_id, keywords in ORIGINAL_CORE_EFFECT_KEYWORDS:
        if effect_id in existing or not any(keyword in desc for keyword in keywords):
            continue
        tokens.append(effect_token(effect_id))
        label = EFFECT_LABELS.get(effect_id)
        if label:
            label_list.append(label)
        existing.add(effect_id)
    return tokens, label_list


def closest_gauge_effect(quantity, positive):
    value = abs(int(quantity or 0))
    choices = [10, 15, 20, 25, 30, 35, 50, 75, 100] if positive else [10, 15, 20, 25, 30, 50, 75]
    best = min(choices, key=lambda item: abs(item - value))
    return f"effect_gauge_{'up' if positive else 'down'}_{best}"


def infer_additional_turn_chance(skill_record, chance):
    text = f"{skill_record.get('name') or ''} {skill_record.get('description') or ''}".lower()
    if ("dice" in text or "die" in text) and "same number" in text:
        return 100 / 6
    if chance is None and int(skill_record.get("slot") or 0) == 1:
        return 30
    return chance


def effect_condition_from_note(note):
    value = str(note or "").strip().lower()
    if value == "elemental advantage":
        return "ElementAdvantage"
    if value == "elemental disadvantage":
        return "ElementDisadvantage"
    if value == "no elemental advantage":
        return "ElementNeutral"
    if "if the enemy has beneficial" in value or "if target has beneficial" in value:
        return "TargetHasBuff"
    if "if the enemy has no beneficial" in value or "if target has no beneficial" in value or "if no beneficial" in value:
        return "TargetNoBuff"
    if "harmful effect" in value or "debuff" in value:
        return "TargetHasDebuff"
    if "decrease atk spd" in value or "slow" in value:
        return "TargetHasSpeedDown"
    if "half" in value and ("hp" in value or "life" in value):
        return "TargetHalfHpOrBelow"
    return ""


def map_original_effect(effect_row, skill_record):
    if effect_row.get("on_death"):
        return [], []

    effect = effect_row.get("effect") or {}
    name = str(effect.get("name") or "").lower()
    raw_chance = effect_row.get("chance")
    note = str(effect_row.get("note") or "").strip()
    if raw_chance in (None, 100):
        chance = None
    elif raw_chance == 0:
        chance = 30 if note and name not in {"ignore resistance"} else None
    else:
        chance = float(raw_chance)
    if effect_row.get("on_crit") and chance is None:
        chance = 30
    quantity = effect_row.get("quantity") or 0
    self_target = bool(effect_row.get("self_effect"))
    tokens = []
    labels = []
    if name in {"stun", "freeze", "sleep"}:
        tokens.append(effect_token("effect_stun_1", chance, self_target)); labels.append("眩晕")
    elif name == "provoke":
        tokens.append(effect_token("effect_guard_15", chance, True)); labels.append("固守")
    elif name in {"silence", "oblivion"}:
        tokens.append(effect_token("effect_skill_block_1", chance, self_target)); labels.append("禁技")
    elif name == "unrecoverable":
        tokens.append(effect_token("effect_heal_block_1", chance, self_target)); labels.append("禁疗")
    elif name in {"beneficial effects block", "block beneficial effects", "beneficial effects blocked"}:
        tokens.append(effect_token("effect_buff_block_2", chance, self_target)); labels.append("阻止强化")
    elif name in {"continuous damage", "continuous dmg", "bleed"}:
        layers = max(1, min(3, int(skill_record.get("hits") or 1)))
        for _ in range(layers):
            tokens.append(effect_token("effect_poison_10", chance, self_target))
        labels.append("中毒")
    elif name == "decrease atk":
        tokens.append(effect_token("effect_atk_down_30", chance, self_target)); labels.append("攻击减少")
    elif name in {"decrease atk spd", "decrease spd"}:
        tokens.append(effect_token("effect_spd_down_30", chance, self_target)); labels.append("速度减少")
    elif name == "brand":
        tokens.append(effect_token("effect_vulnerable_20", chance, self_target)); labels.append("易伤")
    elif name == "decrease def":
        tokens.append(effect_token("effect_vulnerable_20", chance, self_target)); labels.append("易伤")
    elif name == "increase damage":
        tokens.append(effect_token("effect_vulnerable_20", chance, self_target)); labels.append("易伤")
    elif name in {"remove beneficial effect", "remove buff", "steal beneficial effect", "steal buff", "strip"}:
        tokens.append(effect_token("effect_dispel_buff_1", chance, self_target)); labels.append("驱散")
    elif name == "increase atk":
        tokens.append(effect_token("effect_atk_up_30", chance, self_target)); labels.append("攻击增加")
    elif name in {"increase spd", "increase atk spd"}:
        tokens.append(effect_token("effect_spd_up_30", chance, self_target)); labels.append("速度增加")
    elif name == "shield":
        tokens.append(effect_token("effect_shield_20", chance, self_target)); labels.append("护盾")
    elif name == "increase def":
        tokens.append(effect_token("effect_shield_wall_30", chance, self_target)); labels.append("减伤")
    elif name == "immunity":
        tokens.append(effect_token("effect_immunity_2", chance, self_target)); labels.append("免疫")
    elif name == "endure":
        tokens.append(effect_token("effect_endure_1", chance, self_target)); labels.append("忍耐")
    elif name in {"invincibility", "invincible", "soul protection"}:
        tokens.append(effect_token("effect_invincible_1", chance, self_target)); labels.append("无敌")
    elif "glancing" in name:
        tokens.append(effect_token("effect_glancing_1", chance, self_target)); labels.append("偏斜")
    elif name in {"cleanse", "remove harmful effect"}:
        tokens.append(effect_token("effect_cleanse_1", chance, self_target)); labels.append("净化")
    elif name in {"increase atb", "absorb atb"}:
        tokens.append(effect_token(closest_gauge_effect(quantity or 20, True), chance, self_target)); labels.append("行动提前")
        if name == "absorb atb":
            tokens.append(effect_token(closest_gauge_effect(quantity or 20, False), chance, False)); labels.append("行动延后")
    elif name == "decrease atb":
        tokens.append(effect_token(closest_gauge_effect(quantity or 20, False), chance, self_target)); labels.append("行动延后")
    elif name in {"heal", "recovery", "self-heal"} and self_target and not effect_row.get("damage"):
        tokens.append(effect_token("effect_regen_10", chance, True)); labels.append("愈合")
    elif name in {"heal", "recovery", "self-heal"} and self_target and effect_row.get("damage"):
        labels.append("吸血")
    elif name == "additional turn":
        chance = infer_additional_turn_chance(skill_record, chance)
        tokens.append(effect_token("effect_gauge_up_100", chance, True)); labels.append("行动充满")
    elif name == "reduce cooltime":
        tokens.append(effect_token("effect_reduce_cooldown_1", chance, self_target)); labels.append("冷却缩短")
    elif name == "ally attack":
        tokens.append(effect_token("effect_team_up_1", chance, self_target)); labels.append("协同攻击")
    return tokens, labels


def infer_effect_conditions_from_desc(desc, effect_ids):
    value = str(desc or "").lower()
    conditions = {}
    tokens = [item.strip() for item in str(effect_ids or "").split(",") if item.strip()]

    def set_condition_for(predicate, condition):
        for token in tokens:
            _, effect_id, _ = split_effect_token(token)
            if effect_id and predicate(effect_id):
                conditions[f"effect_condition_{effect_id}"] = condition

    if "若目标无增益" in value or "目标无增益" in value or "no beneficial effect" in value or "no buff" in value:
        set_condition_for(lambda effect_id: effect_id.startswith("effect_gauge_up_") or effect_id.startswith("effect_gauge_down_"), "TargetNoBuff")
    if "若目标减速" in value or "目标减速" in value or "decrease atk spd" in value or "decrease spd" in value:
        set_condition_for(lambda effect_id: effect_id.startswith("effect_gauge_down_") or effect_id == "effect_stun_1", "TargetHasSpeedDown")
    if "满血友方" in value or "full hp" in value:
        set_condition_for(lambda effect_id: effect_id.startswith("effect_gauge_up_"), "TargetFullHp")
    if "未眩晕" in value:
        set_condition_for(lambda effect_id: effect_id.startswith("effect_gauge_down_"), "TargetNoStun")
    if "目标每有1个减益" in value or "目标带减益" in value or "harmful effect" in value or "debuff" in value:
        set_condition_for(lambda effect_id: effect_id.startswith("effect_gauge_down_"), "TargetHasDebuff")
    if ("生命不高于一半" in value or "生命低于一半" in value or "below half" in value or "under half" in value) and "hp" in value:
        set_condition_for(lambda effect_id: effect_id.startswith("effect_gauge_down_") or effect_id == "effect_stun_1", "TargetHalfHpOrBelow")

    return conditions


def infer_effect_chance_from_desc(desc, effect_id):
    value = str(desc or "")
    keyword_by_effect = {
        "effect_stun_1": ["眩晕", "冻结", "睡眠"],
        "effect_skill_block_1": ["禁技", "沉默"],
        "effect_guard_15": ["固守", "挑衅"],
        "effect_heal_block_1": ["禁疗", "无法恢复"],
        "effect_buff_block_2": ["阻止强化", "阻止目标获得新的增益"],
        "effect_atk_down_30": ["降低攻击", "攻击减少"],
        "effect_glancing_1": ["偏斜"],
        "effect_spd_down_30": ["降低速度", "速度减少", "减速"],
        "effect_def_down_35": ["易伤"],
        "effect_vulnerable_20": ["烙印", "易伤"],
        "effect_poison_10": ["中毒"],
        "effect_gauge_down_10": ["击退", "延后", "吸收"],
        "effect_gauge_down_15": ["击退", "延后", "吸收"],
        "effect_gauge_down_20": ["击退", "延后", "吸收"],
        "effect_gauge_down_25": ["击退", "延后", "吸收"],
        "effect_gauge_down_30": ["击退", "延后", "吸收"],
        "effect_gauge_down_50": ["击退", "延后", "吸收"],
        "effect_gauge_down_75": ["击退", "延后", "吸收"],
        "effect_gauge_up_10": ["推进", "提前", "行动条增加", "行动充满", "额外回合"],
        "effect_gauge_up_15": ["推进", "提前", "行动条增加", "行动充满", "额外回合"],
        "effect_gauge_up_20": ["推进", "提前", "行动条增加", "行动充满", "额外回合"],
        "effect_gauge_up_25": ["推进", "提前", "行动条增加", "行动充满", "额外回合"],
        "effect_gauge_up_30": ["推进", "提前", "行动条增加", "行动充满", "额外回合"],
        "effect_gauge_up_35": ["推进", "提前", "行动条增加", "行动充满", "额外回合"],
        "effect_gauge_up_50": ["推进", "提前", "行动条增加", "行动充满", "额外回合"],
        "effect_gauge_up_100": ["行动充满", "额外回合"],
    }
    keywords = keyword_by_effect.get(effect_id)
    if not keywords:
        return None

    clauses = re.split(r"[。；;，,]", value)
    for clause in clauses:
        if not any(keyword in clause for keyword in keywords):
            continue
        match = re.search(r"([0-9]+(?:\.[0-9]+)?)\s*%?\s*概率", clause)
        if match:
            return max(0, min(100, round(float(match.group(1)))))
        if "有概率" in clause:
            return 30
        if "随机附加" in clause:
            return 50
        if "击中破绽" in clause:
            return 30

    return None


def apply_desc_chance_to_effect_tokens(desc, effect_ids):
    normalized = []
    for token in [item.strip() for item in str(effect_ids or "").split(",") if item.strip()]:
        self_target, effect_id, suffix = split_effect_token(token)
        if suffix:
            normalized.append(token)
            continue
        chance = infer_effect_chance_from_desc(desc, effect_id)
        if chance is None or chance >= 100:
            normalized.append(token)
            continue
        normalized.append(effect_token(effect_id, chance, self_target))
    return ",".join(normalized)


def remove_effect_token(effect_ids, remove_effect_id):
    kept = []
    for token in [item.strip() for item in str(effect_ids or "").split(",") if item.strip()]:
        _, effect_id, _ = split_effect_token(token)
        if effect_id == remove_effect_id:
            continue
        kept.append(token)
    return ",".join(kept)


def infer_auto_passive_skill_type(skill_record, effect_names, has_heal):
    text = f"{skill_record.get('name') or ''} {skill_record.get('description') or ''}".lower()
    names = set(effect_names)
    if "counterattack" in text or "counterattacks" in text:
        chance_match = re.search(r"([0-9]+)% chance[^.]*counterattack|counterattacks?[^.]*?([0-9]+)% chance", text)
        chance = float(next((item for item in chance_match.groups() if item), "15")) / 100 if chance_match else 0.15
        return "PassiveCounterAttack", chance, 0
    if "reflect" in text or "reflect dmg" in names or "passive reflect dmg" in names:
        return "PassiveReflect", 0.10, 0
    if "recovers hp by" in text or "inflicted damage" in text or "self-heal" in names or "steal buff" in names:
        return "PassiveLifesteal", 0.30, 0
    if "anti-revive" in names or "unrevivable" in text or "cannot be revived" in text:
        return "PassiveExorcism", 0.20, 0
    if "revive" in names and ("yourself" in text or "self" in text):
        return "PassiveGhost", 0.30, 2
    if "decrease damage" in names or "decreases the inflicted damage" in text or "damage reduction" in text:
        return "PassiveBlock", 1.00, 25
    if has_heal:
        return "PassiveHealBoost", 0.20, 0
    return "PassiveElementMastery", 0.12, 0


def build_auto_skill_name(family_zh, slot_index, skill_type, labels):
    if "协同攻击" in labels:
        suffix = "协击"
    elif skill_type == "Heal":
        suffix = "疗愈" if slot_index < 3 else "祝福"
    elif skill_type == "Buff":
        suffix = "守护" if slot_index < 3 else "庇护"
    elif skill_type == "Debuff":
        suffix = "压制" if slot_index < 3 else "封禁"
    elif skill_type == "Effect":
        suffix = "灵印" if slot_index < 3 else "仪式"
    elif slot_index == 1:
        suffix = "突袭"
    elif slot_index == 2:
        suffix = "连击"
    else:
        suffix = "爆发"
    return normalize_generated_skill_name_zh(normalize_short_hanzi_name(suffix, max_len=6, filler="技"))


def build_auto_skill_desc(skill_type, target_type, power, cooldown, labels):
    target_text = {
        "SingleEnemy": "单个敌人", "AllEnemy": "全体敌人", "SingleAlly": "单个友方",
        "AllAlly": "全体友方", "LowestHpAlly": "生命最低的友方", "Self": "自身",
    }.get(target_type, "目标")
    if skill_type == "Damage":
        parts = [f"攻击{target_text}"]
    elif skill_type == "Heal":
        parts = [f"恢复{target_text}生命"]
    elif skill_type == "Buff":
        parts = [f"强化{target_text}"]
    elif skill_type == "Debuff":
        parts = [f"干扰{target_text}"]
    elif skill_type == "Effect":
        parts = [f"影响{target_text}"]
    elif skill_type == "PassiveReflect":
        parts = ["被动：受到攻击时反弹部分伤害"]
    elif skill_type == "PassiveCounterAttack":
        parts = ["被动：受到直接伤害后有概率反击"]
    elif skill_type == "PassiveLifesteal":
        parts = ["被动：攻击造成伤害后恢复自身生命"]
    elif skill_type == "PassiveExorcism":
        parts = ["被动：击败目标时阻止其复活"]
    elif skill_type == "PassiveGhost":
        parts = ["被动：死亡后延迟复活"]
    elif skill_type == "PassiveBlock":
        parts = ["被动：受到攻击时有概率降低最终伤害"]
    elif skill_type == "PassiveHealBoost":
        parts = ["被动：自身造成的治疗效果提高"]
    elif skill_type == "PassiveElementMastery":
        parts = ["被动：强化自身的属性克制收益"]
    elif skill_type == "PassiveSwDarkMagePain":
        parts = ["被动：自身行动开始时为敌人补充缺失减益"]
    elif skill_type == "PassiveSwLightMermaidMists":
        parts = ["被动：降低队友受到的伤害，并在自身行动开始时治疗生命最低友方"]
    elif skill_type == "PassiveSwLightUnicornDazzle":
        parts = ["被动：敌人攻击己方时暴击几率降低"]
    else:
        parts = ["被动生效"]
    unique_labels = [label for label in normalize_auto_skill_labels(labels) if label != "协同攻击"]
    if unique_labels:
        action_gauge_labels = {"行动提前", "行动延后", "行动充满"}
        non_mechanic_labels = [
            label for label in unique_labels
            if label != "吸血" and label not in action_gauge_labels
        ]
        if "吸血" in unique_labels:
            parts.append("根据本次伤害恢复自身生命")
        if non_mechanic_labels:
            parts.append("附加" + "、".join(non_mechanic_labels))
    if "协同攻击" in labels:
        parts.append("触发1名友方协同攻击")
    return "，".join(parts) + "。"


def effect_tokens_list(effect_ids):
    if isinstance(effect_ids, (list, tuple)):
        raw_tokens = effect_ids
    else:
        raw_tokens = str(effect_ids or "").split(",")
    return [str(token).strip() for token in raw_tokens if str(token).strip()]


def skill_effects_are_all_self(effect_ids):
    tokens = effect_tokens_list(effect_ids)
    return bool(tokens) and all(token.startswith("self:") for token in tokens)


def skill_targets_self(target_type, effect_ids):
    return target_type == "Self" or (not skill_targets_enemy(target_type) and skill_effects_are_all_self(effect_ids))


def skill_targets_all_ally(target_type):
    return target_type == "AllAlly"


def skill_targets_single_ally(target_type):
    return target_type in {"SingleAlly", "LowestHpAlly"}


def skill_targets_ally(target_type, effect_ids):
    return skill_targets_self(target_type, effect_ids) or skill_targets_all_ally(target_type) or skill_targets_single_ally(target_type)


def skill_targets_enemy(target_type):
    return target_type in {"SingleEnemy", "AllEnemy", "RandomEnemy"}


CASTER_WAND_FAMILIES = {
    "fairy", "pixie", "mystic_witch", "howl", "epikion_priest", "undine", "sylphid", "mermaid",
    "brownie_magician", "sky_dancer", "harg", "dice_magician", "string_master", "magic_order_enchantress",
    "fran", "fairy_queen", "megan",
}

COMMANDER_BUFF_FAMILIES = {
    "vagabond", "viking", "paladin", "archangel", "pirate_captain", "horus", "fairy_king",
    "druid", "beast_monk", "bearman", "centaur_knight",
}

BEAST_BUFF_FAMILIES = {
    "warbear", "hellhound", "griffon", "harpy", "yeti", "dragon", "chimera", "vampire_lord",
    "jack_o_lantern",
}


def is_fairy_like_actor(actor, family_key):
    return family_key in {"fairy", "pixie"} or any(token in str(actor or "") for token in ("小仙子", "仙女", "仙子"))


def skill_all_ally_buff_action_sentence(actor, family_key):
    if is_fairy_like_actor(actor, family_key):
        return f"{actor}挥舞魔法棒，洒出鼓舞全队的灵光。"
    if family_key in CASTER_WAND_FAMILIES:
        return f"{actor}挥动法器，铺开支援全队的祝福。"
    if family_key in COMMANDER_BUFF_FAMILIES:
        return f"{actor}举起武器发出号令，鼓舞全队稳住阵线。"
    if family_key in BEAST_BUFF_FAMILIES:
        return f"{actor}发出振奋的咆哮，带动全队进入攻势。"
    if family_key in {"golem", "living_armor", "frankenstein"}:
        return f"{actor}踏稳前线，用坚实身躯护住全队。"
    return f"{actor}展开祝福，支援全队进入战斗节奏。"


def skill_self_buff_action_sentence(actor, family_key):
    if is_fairy_like_actor(actor, family_key):
        return f"{actor}轻挥魔法棒，让灵光环绕自身。"
    if family_key in CASTER_WAND_FAMILIES:
        return f"{actor}收束法力，让祝福回绕自身。"
    if family_key in COMMANDER_BUFF_FAMILIES:
        return f"{actor}稳住架势，强化自己的守备节奏。"
    if family_key in BEAST_BUFF_FAMILIES:
        return f"{actor}压低身形，唤起体内的战意。"
    if family_key in {"golem", "living_armor", "frankenstein"}:
        return f"{actor}收紧沉重身躯，稳固自身防线。"
    return f"{actor}调整姿态，强化自身状态。"


def skill_single_ally_buff_action_sentence(actor, family_key):
    if is_fairy_like_actor(actor, family_key):
        return f"{actor}挥舞魔法棒，将祝福点向目标友方。"
    if family_key in CASTER_WAND_FAMILIES:
        return f"{actor}牵引法力，把守护祝福送向友方。"
    if family_key in COMMANDER_BUFF_FAMILIES:
        return f"{actor}抬手示意，把战术支援交给目标友方。"
    if family_key in BEAST_BUFF_FAMILIES:
        return f"{actor}低吼一声，激起目标友方的斗志。"
    return f"{actor}把支援力量引向目标友方。"


ELEMENT_ACTION_WORDS = {
    "Water": {"trail": "水光", "burst": "寒流", "blessing": "水色祝福", "aura": "水光"},
    "Fire": {"trail": "火光", "burst": "烈焰", "blessing": "火色祝福", "aura": "火光"},
    "Wind": {"trail": "清风", "burst": "风息", "blessing": "风之祝福", "aura": "清风"},
    "Light": {"trail": "圣光", "burst": "光辉", "blessing": "圣光祝福", "aura": "圣光"},
    "Dark": {"trail": "暗影", "burst": "暗潮", "blessing": "暗影祝福", "aura": "暗影"},
}


def element_from_skill_id(skill_id):
    match = re.match(r"skill_sw_auto_(water|fire|wind|light|dark)_", str(skill_id or ""))
    if not match:
        match = re.match(r"skill_sw_(water|fire|wind|light|dark)_", str(skill_id or ""))
    if not match:
        return ""
    return {
        "water": "Water",
        "fire": "Fire",
        "wind": "Wind",
        "light": "Light",
        "dark": "Dark",
    }.get(match.group(1), "")


def normalize_model_element(element):
    value = str(element or "").strip()
    if not value:
        return ""
    lower = value.lower()
    return {
        "water": "Water",
        "fire": "Fire",
        "wind": "Wind",
        "light": "Light",
        "dark": "Dark",
    }.get(lower, value if value in ELEMENT_ACTION_WORDS else "")


def element_action_words(element):
    return ELEMENT_ACTION_WORDS.get(normalize_model_element(element), {"trail": "战意", "burst": "劲风", "blessing": "祝福", "aura": "微光"})


def safe_actor_label(family_zh, family_key):
    actor = normalize_short_hanzi_name(family_zh or translate_family_key_zh(family_key), max_len=5, filler="者")
    actor = actor.rstrip("与和及、")
    if not actor or "复刻角色" in actor or "异界" in actor or actor in {"未知者", "者"}:
        return ""
    return actor


def profession_key(profession):
    value = str(profession or "")
    return value if value in {"Defense", "Attack", "Support"} else ""


def actor_is_elemental_body(family_key, actor):
    return family_key in {"elemental", "low_elemental", "high_elemental", "inferno"} or any(
        token in str(actor or "") for token in ("元素", "火精灵"))


def actor_is_caster(actor, family_key, profession):
    return family_key in CASTER_WAND_FAMILIES or is_fairy_like_actor(actor, family_key)


def actor_is_defender(family_key, profession):
    return family_key in COMMANDER_BUFF_FAMILIES or family_key in {"golem", "living_armor", "frankenstein", "warbear"}


def actor_is_attacker(family_key, profession):
    return profession_key(profession) == "Attack" or family_key in BEAST_BUFF_FAMILIES


def actor_has_shield(family_key, actor):
    return family_key in {"paladin", "archangel", "vagabond", "living_armor", "golem", "choco_knight", "centaur_knight"} or any(
        token in str(actor or "") for token in ("骑士", "铠甲", "魔像", "圣骑士", "流浪者"))


def actor_is_blade_user(family_key, actor):
    return family_key in {
        "vagabond", "death_knight", "samurai", "ninja", "assassin", "blade_dancer", "weapon_master",
        "magic_knight", "paladin", "living_armor", "drakan_warrior", "desert_warrior",
    } or any(token in str(actor or "") for token in ("骑士", "武士", "忍者", "刺客", "剑", "刃", "铠甲", "流浪者"))


def actor_is_ranged_weapon_user(family_key, actor):
    return family_key in {
        "magical_archer", "amazon", "bounty_hunter", "elven_ranger", "sniper_mk_i",
        "beast_hunter", "cow_girl", "cannon_girl",
    } or any(token in str(actor or "") for token in ("弓", "枪", "狙击", "猎人", "牛仔", "炮"))


def actor_is_beast_body(family_key, actor):
    return family_key in {
        "warbear", "hellhound", "griffon", "harpy", "yeti", "inugami", "chimera", "dragon",
        "charger_shark", "serpent", "battle_mammoth", "manticore", "battle_scorpion",
    } or any(token in str(actor or "") for token in ("犬", "熊", "格里芬", "哈比", "雪人", "龙", "鲨", "蛇", "蝎", "猛犸"))


def action_theme_name(skill_name, actor="", family_key=""):
    value = str(skill_name or "").strip()
    value = value.replace("（被动）", "").replace("(被动)", "").replace("被动", "")
    value = re.sub(r"[（(]\s*被.*$", "", value).strip()
    value = value.strip("（）()")
    actor_text = str(actor or "").strip()
    family_text = translate_family_key_zh(family_key)
    for token in sorted({actor_text, family_text}, key=len, reverse=True):
        token = str(token or "").strip()
        if len(token) >= 2:
            value = value.replace(token, "")
            short = normalize_short_hanzi_name(token, max_len=4, filler="")
            if len(short) >= 2:
                value = value.replace(short, "")
    for suffix in sorted(set(SKILL_NAME_EFFECT_SUFFIX.values()) | {"爆发", "突袭", "连击", "击", "术", "技"}, key=len, reverse=True):
        if len(value) > 2 and value.endswith(suffix):
            value = value[: -len(suffix)]
            break
    value = value.strip("（）()之 ")
    if not value:
        value = str(skill_name or "").replace("（被动）", "").strip("（）()")
    return value


def action_theme_is_actor_echo(theme, actor, family_key):
    value = str(theme or "").strip()
    actor_text = str(actor or "").strip()
    family_text = translate_family_key_zh(family_key)
    candidates = {actor_text, family_text}
    for token in list(candidates):
        token = str(token or "").strip()
        if len(token) >= 3:
            candidates.add(normalize_short_hanzi_name(token, max_len=4, filler=""))
    for token in candidates:
        token = str(token or "").strip()
        if len(token) >= 3 and value and len(value) >= 3 and (value in token or token in value):
            return True
        if len(token) >= 3:
            for length in range(min(len(token), len(value)), 2, -1):
                if token[:length] and value.startswith(token[:length]):
                    return True
    return False


def passive_action_sentence(actor, family_key, skill_name, mechanics_text, profession="", element=""):
    words = element_action_words(element)
    name = action_theme_name(skill_name, actor, family_key) or "本能"
    named_sentence = named_attack_action_sentence(actor, family_key, skill_name, words, profession)
    if named_sentence:
        return named_sentence
    echo_theme = action_theme_is_actor_echo(name, actor, family_key)
    if name in {"睡眠", "冻结", "眩晕", "爆发", "突袭", "连击"} or echo_theme:
        name = "战斗本能"
    if "Counter" in mechanics_text or "反击" in mechanics_text:
        return f"{actor}压低身形摆出{name}架势，准备在受击瞬间反扑。"
    if "Lifesteal" in mechanics_text:
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}身周浮起暗红法阵，法术命中后会汲取生命。"
        return f"{actor}身周浮起暗红气息，近身攻势会汲取生命。"
    if "IgnoreDamageReduction" in mechanics_text:
        return f"{actor}亮出{name}的锋芒，攻势直刺目标护甲缝隙。"
    if "SelfMaxHpDamage" in mechanics_text:
        return f"{actor}绷紧身躯，让{name}化作沉重冲撞。"
    if "SpeedScalingDamage" in mechanics_text:
        return f"{actor}踏出{name}的疾步，拖出一串{words['trail']}残影。"
    if actor_is_caster(actor, family_key, profession):
        return f"{actor}让{words['aura']}法阵环绕身旁，随时回应战局。"
    if actor_is_ranged_weapon_user(family_key, actor):
        return f"{actor}稳住准星，武器旁浮起{words['trail']}弹道。"
    if actor_is_defender(family_key, profession):
        return f"{actor}架起{name}的守势，身前浮现厚重护光。"
    if actor_is_elemental_body(family_key, actor):
        return f"{actor}让{words['aura']}流光环绕身体，随时化作反击。"
    if actor_is_attacker(family_key, profession):
        if actor_is_blade_user(family_key, actor):
            return f"{actor}压低重心，手中兵刃泛起{words['trail']}。"
        if actor_is_beast_body(family_key, actor):
            return f"{actor}绷紧身躯，爪牙间泛起{words['trail']}。"
        return f"{actor}蓄起攻势，身旁浮现淡淡{words['aura']}。"
    return f"{actor}调整姿态，身旁浮现淡淡{words['aura']}。"


def poison_attack_sentence(actor, family_key, words, profession):
    if family_key in {"monster_flower", "dryad"}:
        return f"{actor}抖动花冠，洒出带毒花粉卷向目标。"
    if family_key in {"battle_scorpion", "manticore"}:
        return f"{actor}扬起尾刺，把毒意扎入目标。"
    if actor_is_caster(actor, family_key, profession):
        return f"{actor}挥动法器，放出混着毒雾的{words['burst']}。"
    if family_key in {"inugami", "hellhound", "warbear", "harpy", "griffon"}:
        return f"{actor}扑咬目标，把毒意带进爪牙攻势。"
    return f"{actor}让毒雾缠上{words['trail']}攻势，逼近目标。"


def weakening_attack_sentence(actor, family_key, target_type, words, profession):
    if skill_targets_all_ally(target_type):
        return f"{actor}卷起{words['trail']}扫过敌阵，吹散敌人的攻势。"
    if actor_is_caster(actor, family_key, profession):
        return f"{actor}挥动法器，引出{words['burst']}缠住目标手脚。"
    if actor_has_shield(family_key, actor):
        return f"{actor}举起盾势逼近目标，用沉重身形撞开敌人。"
    if family_key in {"griffon", "harpy", "garuda"}:
        return f"{actor}振翼掠过目标，用{words['trail']}搅乱敌人的动作。"
    if family_key in {"inugami", "hellhound", "warbear", "yeti"}:
        return f"{actor}贴身扑咬目标，用凶猛冲势削弱敌人。"
    return f"{actor}切入目标身侧，用{words['trail']}扫乱敌人的姿态。"


def vulnerability_attack_sentence(actor, family_key, target_type, words, profession):
    if actor_is_caster(actor, family_key, profession):
        return f"{actor}牵出{words['burst']}贯向目标，撕开敌人的防护。"
    if family_key in {"magical_archer", "amazon", "bounty_hunter", "elven_ranger", "sniper_mk_i"}:
        return f"{actor}稳住准星，射出贯穿防线的{words['trail']}。"
    if actor_is_defender(family_key, profession):
        return f"{actor}压上前线，以沉重身躯撞开目标防护。"
    if family_key in {"inugami", "hellhound", "warbear", "harpy", "griffon"}:
        return f"{actor}扑向目标破绽，用爪牙撕开防护。"
    return f"{actor}贴近目标空门，借{words['trail']}撕开防护。"


def multihit_attack_sentence(actor, family_key, words, profession):
    if actor_is_caster(actor, family_key, profession):
        return f"{actor}连续挥动法器，让{words['aura']}法球接连落向目标。"
    if family_key in {"vampire", "rakshasa", "martial_cat", "martialcat", "kung_fu_girl"}:
        return f"{actor}展开连环身法，拳脚和武器残影接连压上。"
    if family_key in {"magical_archer", "amazon", "bounty_hunter", "elven_ranger", "sniper_mk_i"}:
        return f"{actor}快速连发，射出数道裹着{words['trail']}的弹道。"
    return f"{actor}踏步追击，让裹着{words['trail']}的连击层层推进。"


def named_attack_action_sentence(actor, family_key, action_name, words, profession):
    name = action_theme_name(action_name, actor, family_key)
    if not name:
        return ""
    if "召唤" in name:
        if "乌鸦" in name:
            if actor_is_caster(actor, family_key, profession):
                return f"{actor}挥动法器召来乌鸦，黑羽裹着{words['trail']}扑向目标。"
            return f"{actor}抬手放出乌鸦群，黑羽裹着{words['trail']}扑向目标。"
        if "荆棘" in name:
            return f"{actor}挥动法器召出荆棘藤蔓，从地面刺向敌阵。"
        if "彗星" in name:
            return f"{actor}举起法器召下彗星，拖着{words['trail']}坠向敌阵。"
        return f"{actor}抬手展开召唤法阵，让{words['aura']}从阵中涌向目标。"
    if "碎岩" in name:
        if actor_is_blade_user(family_key, actor):
            return f"{actor}挥舞手中剑刃劈断岩石，碎石裹着{words['trail']}飞向目标。"
        if actor_is_elemental_body(family_key, actor):
            return f"{actor}凝聚岩块并引爆{words['burst']}，碎石飞溅砸向目标。"
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}举起法器召出岩块，再以{words['burst']}将岩石震碎砸向目标。"
        if actor_is_beast_body(family_key, actor):
            return f"{actor}挥动爪牙砸碎岩石，碎块随着{words['trail']}扑向目标。"
        return f"{actor}猛击地面震碎岩石，让碎石伴随{words['trail']}砸向目标。"
    if "斩击岩石" in name or "岩石粉碎" in name or "粉碎岩石" in name:
        if actor_is_blade_user(family_key, actor):
            return f"{actor}挥剑斩开岩石，岩片随着{words['trail']}轰向目标。"
        if actor_is_elemental_body(family_key, actor):
            return f"{actor}凝聚岩块并引爆{words['burst']}，碎岩飞溅砸向目标。"
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}凝出岩块并引爆{words['burst']}，碎岩飞溅砸向目标。"
        if actor_is_beast_body(family_key, actor):
            return f"{actor}用爪牙击碎岩块，碎石飞溅压向目标。"
        return f"{actor}抬起重击砸碎岩石，碎块飞散压向目标。"
    if "劈空" in name:
        if actor_is_blade_user(family_key, actor):
            return f"{actor}扬起武器劈开空气，弧形{words['trail']}斩向目标。"
        return f"{actor}挥动前肢劈开空气，弧形{words['trail']}扫向目标。"
    if "波浪斩" in name or "斩击波浪" in name:
        if actor_is_blade_user(family_key, actor):
            return f"{actor}挥舞手中剑刃，将斩击化作巨型波浪涌向敌人。"
        return f"{actor}挥出弧形斩击，将{words['trail']}化作巨型波浪涌向敌人。"
    if "撕裂" in name or "伤口" in name:
        if actor_is_blade_user(family_key, actor):
            return f"{actor}贴近目标挥出利刃，在目标身上撕开伤口。"
        return f"{actor}扑向目标，用爪牙撕开伤口。"
    if "夺取" in name:
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}挥动法器牵走目标身上的护光。"
        return f"{actor}扑向目标，利爪撕下敌人身上的护光。"
    if "穿刺" in name or "突刺" in name:
        if actor_is_blade_user(family_key, actor):
            return f"{actor}压低身体向前突刺，尖锐武器贯向目标。"
        return f"{actor}凝出尖锐{words['trail']}，像长枪一样刺向目标。"
    if "飞牌" in name or "卡牌" in name:
        return f"{actor}甩出飞舞卡牌，牌影裹着{words['trail']}切向目标。"
    if "飞镖" in name:
        return f"{actor}抬手掷出飞镖，细小弹道刺向目标。"
    if "鞭" in name or "挥舞" in name:
        return f"{actor}挥开长鞭，鞭影卷着{words['trail']}抽向目标。"
    if "箭" in name or "弓" in name:
        if actor_is_ranged_weapon_user(family_key, actor):
            return f"{actor}拉开弓弦，射出裹着{words['trail']}的箭矢。"
        return f"{actor}凝出箭形{words['trail']}，让魔法箭射向目标。"
    if "射击" in name or "子弹" in name:
        if actor_is_ranged_weapon_user(family_key, actor):
            return f"{actor}稳住武器瞄准，射出裹着{words['trail']}的弹道。"
        if actor_is_beast_body(family_key, actor):
            return f"{actor}甩出爪风般的{words['trail']}，像弹道一样扑向目标。"
        return f"{actor}凝出弹丸般的{words['trail']}，向目标疾射。"
    if "闪电球" in name:
        return f"{actor}凝聚跳动的雷电球，让电光拖着{words['trail']}砸向目标。"
    if "三重雷击" in name:
        return f"{actor}抬手召下三道雷光，接连劈向目标。"
    if "乌鸦召唤" in name:
        return f"{actor}挥动法器召来乌鸦，黑羽裹着{words['trail']}扑向目标。"
    if "毒孢子" in name:
        return f"{actor}抛出鼓胀的毒孢子，孢粉在目标身前炸开。"
    if "吸血孢子" in name:
        return f"{actor}射出吸血孢子，孢丝扎入目标后把生命气息拉回。"
    if "风刺" in name:
        return f"{actor}抬手甩出尖锐风刺，细长弹道刺向目标。"
    if "超音波" in name:
        return f"{actor}张口放出扩散音波，透明波纹震向敌阵。"
    if "身体冲撞" in name:
        if actor_is_beast_body(family_key, actor) or actor_has_shield(family_key, actor):
            return f"{actor}压低身体猛冲，用肩背撞向目标。"
        return f"{actor}裹着{words['trail']}向前撞去，身体正面冲向目标。"
    if "黏液喷射" in name:
        return f"{actor}喷出黏稠液团，水亮弹道糊向目标。"
    if "冲锋" in name:
        if actor_is_beast_body(family_key, actor):
            return f"{actor}四肢发力向前冲锋，身后拖出{words['trail']}残影。"
        return f"{actor}压低身体向前冲锋，身后拖出{words['trail']}残影。"
    if "重锤" in name or "猛击" in name or "粉碎" in name:
        if actor_is_blade_user(family_key, actor):
            return f"{actor}高举武器重重砸下，让{words['trail']}在命中处炸开。"
        if actor_is_beast_body(family_key, actor):
            return f"{actor}抬起爪掌猛砸目标，让{words['trail']}在命中处炸开。"
        return f"{actor}凝出沉重的{words['trail']}冲击，砸向目标。"
    return ""


def skill_all_ally_buff_action_sentence(actor, family_key, profession="", element=""):
    words = element_action_words(element)
    if is_fairy_like_actor(actor, family_key):
        return f"{actor}挥舞魔法棒，洒出鼓舞全队的{words['aura']}。"
    if family_key in {"bernard", "griffon"}:
        return f"{actor}振动双翼，卷起带动全队行动的{words['aura']}。"
    if family_key in {"belladeon", "inugami"}:
        return f"{actor}昂首唤出{words['aura']}，鼓舞全队重新站稳。"
    if actor_is_caster(actor, family_key, profession):
        return f"{actor}挥动法器，铺开支援全队的{words['blessing']}。"
    if actor_is_defender(family_key, profession):
        return f"{actor}架起守势，用{words['trail']}护住全队阵线。"
    if actor_is_attacker(family_key, profession):
        return f"{actor}发出振奋的咆哮，卷起{words['trail']}带动全队进攻。"
    return f"{actor}展开{words['blessing']}，让光纹铺到全队脚下。"


def skill_self_buff_action_sentence(actor, family_key, profession="", element=""):
    words = element_action_words(element)
    if is_fairy_like_actor(actor, family_key):
        return f"{actor}轻挥魔法棒，让{words['aura']}环绕自身。"
    if actor_is_caster(actor, family_key, profession):
        return f"{actor}收束法力，让{words['blessing']}回绕自身。"
    if actor_is_defender(family_key, profession):
        return f"{actor}稳住守势，用{words['trail']}加固自身防线。"
    if actor_is_attacker(family_key, profession):
        return f"{actor}压低身形，唤起裹着{words['trail']}的战意。"
    return f"{actor}收紧姿态，让{words['aura']}沿身体轮廓亮起。"


def skill_single_ally_buff_action_sentence(actor, family_key, profession="", element=""):
    words = element_action_words(element)
    if is_fairy_like_actor(actor, family_key):
        return f"{actor}挥舞魔法棒，将{words['blessing']}点向目标友方。"
    if actor_is_caster(actor, family_key, profession):
        return f"{actor}牵引法力，把{words['blessing']}送向友方。"
    if actor_is_defender(family_key, profession):
        return f"{actor}抬起盾势，用{words['trail']}护住目标友方。"
    if actor_is_attacker(family_key, profession):
        return f"{actor}低吼一声，以{words['trail']}激起目标友方的斗志。"
    return f"{actor}抬手牵出{words['blessing']}，让光束落到目标友方身上。"


def skill_heal_action_sentence(actor, family_key, target_type, effect_ids, profession="", element=""):
    words = element_action_words(element)
    if skill_targets_self(target_type, effect_ids):
        if family_key in {"warbear"}:
            return f"{actor}压低身形，借{words['aura']}稳住自身伤势。"
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}收拢法力，让{words['aura']}修复自身伤势。"
        return f"{actor}收拢气息，恢复自身伤势。"
    if skill_targets_all_ally(target_type):
        if family_key in {"belladeon", "inugami"}:
            return f"{actor}昂首唤出{words['aura']}，为全队稳住伤势。"
        if family_key in {"bernard", "griffon"}:
            return f"{actor}振动双翼，让{words['aura']}拂过全队。"
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}挥动法器，展开笼罩全队的{words['blessing']}。"
        return f"{actor}展开{words['blessing']}，笼罩全队。"
    if skill_targets_single_ally(target_type):
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}引出{words['aura']}，送向受伤的伙伴。"
        if actor_is_defender(family_key, profession):
            return f"{actor}稳住阵线，把护持之力交给伤势最重的友方。"
        return f"{actor}靠近受伤友方，把恢复气息送入伤口。"
    return f"{actor}靠近受伤友方，把恢复气息送入伤口。"


def skill_debuff_action_sentence(actor, family_key, target_type, profession="", element=""):
    words = element_action_words(element)
    if skill_targets_enemy(target_type):
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}挥动法器，放出扰乱敌人的{words['burst']}。"
        if actor_has_shield(family_key, actor):
            return f"{actor}踏稳前线，举盾逼近并压乱敌阵。"
        return f"{actor}卷起{words['trail']}压向敌阵，吹乱敌人的动作。"
    return f"{actor}凝出{words['trail']}气息，缠住目标动作。"


def skill_attack_action_sentence(actor, family_key, skill_name, target_type, effect_text, mechanics_text, profession="", element=""):
    words = element_action_words(element)
    action_name = str(skill_name or "").strip()
    theme_name = action_theme_name(action_name, actor, family_key)
    generic_action_name = (
        theme_name in {"力量", "黑暗力量", "魔法", "攻击", "打击", "射击", "斩击", "爆发", "突袭", "连击", "击"}
        or len(theme_name) <= 1
        or theme_name.endswith(("打击", "奥义", "忍耐"))
    )
    named_sentence = named_attack_action_sentence(actor, family_key, action_name, words, profession)
    if named_sentence and skill_targets_enemy(target_type):
        return named_sentence
    if "effect_team_up_1" in effect_text and skill_targets_enemy(target_type):
        return f"{actor}率先冲向目标，引导友方一同夹击。"
    if "effect_poison_10" in effect_text and skill_targets_enemy(target_type):
        return poison_attack_sentence(actor, family_key, words, profession)
    if "effect_stun_1" in effect_text and skill_targets_enemy(target_type):
        return f"{actor}蓄起{words['burst']}猛击目标，打乱敌人的动作。"
    if "effect_dispel_buff_1" in effect_text and skill_targets_enemy(target_type):
        return f"{actor}挥出裹着{words['trail']}的破魔一击，撕开目标防护。"
    if ("effect_vulnerable_20" in effect_text or "effect_def_down_35" in effect_text) and skill_targets_enemy(target_type):
        return vulnerability_attack_sentence(actor, family_key, target_type, words, profession)
    if ("effect_atk_down_30" in effect_text or "effect_spd_down_30" in effect_text) and skill_targets_enemy(target_type):
        return weakening_attack_sentence(actor, family_key, target_type, words, profession)
    if "LifestealDamage" in mechanics_text and skill_targets_enemy(target_type):
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}放出吸血法球，让{words['aura']}从目标身上回流。"
        return f"{actor}扑向目标，在利爪和尖牙间汲取生命。"
    if "MultiHitIndependent" in mechanics_text:
        return multihit_attack_sentence(actor, family_key, words, profession)
    if family_key in {"warbear"}:
        return f"{actor}挥舞锐利前爪，扑向敌人。"
    if family_key in {"hellhound"}:
        return f"{actor}低伏蓄势，张开利齿冲向目标。"
    if family_key in {"vagabond"}:
        return f"{actor}踏前挥剑，以粗粝剑势劈向目标。"
    if family_key in {"fairy", "pixie"} or actor_is_caster(actor, family_key, profession):
        return f"{actor}凝出{words['aura']}，向目标掷出闪耀的法球。"
    if family_key in {"magical_archer", "amazon", "bounty_hunter", "elven_ranger"}:
        return f"{actor}拉开武器，朝目标射出裹着{words['trail']}的一击。"
    if family_key in {"golem", "living_armor", "frankenstein"}:
        return f"{actor}以沉重身躯压上前线，砸向目标。"
    if family_key in {"pierrette"}:
        return f"{actor}翻出戏法般的身法，借{words['trail']}突袭目标。"
    if family_key in {"gladiatrix"}:
        return f"{actor}压低武器冲入阵线，借{words['trail']}横扫敌群。"
    if family_key in {"sea_emperor"}:
        return f"{actor}掀起帝王般的攻势，借{words['trail']}压向目标。"
    if family_key in {"sage"}:
        return f"{actor}展开星印般的术式，借{words['trail']}轰向敌阵。"
    if family_key in {"weapon_master"}:
        return f"{actor}轮转手中兵器，卷起{words['trail']}斩向敌阵。"
    if generic_action_name:
        if actor_is_caster(actor, family_key, profession):
            return f"{actor}凝出{words['aura']}，向目标放出法术。"
        if actor_is_defender(family_key, profession):
            return f"{actor}踏稳阵线，借{words['trail']}向目标压上。"
        if actor_is_attacker(family_key, profession):
            return f"{actor}抓住破绽，借{words['trail']}向目标突袭。"
    if actor_is_caster(actor, family_key, profession):
        return f"{actor}借{words['aura']}催动术式，向目标放出法术。"
    if actor_has_shield(family_key, actor):
        return f"{actor}稳步压上，举起盾势撞向目标。"
    if actor_is_attacker(family_key, profession):
        if actor_is_blade_user(family_key, actor):
            return f"{actor}抓住出手机会，挥起兵刃直取目标。"
        if actor_is_beast_body(family_key, actor):
            return f"{actor}抓住出手机会，扑身直取目标。"
        return f"{actor}抓住出手机会，借{words['trail']}直取目标。"
    return f"{actor}借{words['trail']}催动攻势，向目标压去。"


def skill_action_sentence(skill_id, skill_name, family_zh, skill_category, skill_type, target_type, effect_ids, mechanics, labels, profession="", element=""):
    family_key = family_key_from_skill_id(skill_id)
    element = normalize_model_element(element)
    if not element:
        element = element_from_skill_id(skill_id)
    actor = safe_actor_label(family_zh, family_key)
    if not actor:
        return ""
    name = str(skill_name or "").replace("（被动）", "")
    effect_text = str(effect_ids or "")
    mechanics_text = str(mechanics or "")
    if skill_category == "Passive":
        return passive_action_sentence(actor, family_key, name, mechanics_text, profession, element)
    if skill_type == "Heal":
        return skill_heal_action_sentence(actor, family_key, target_type, effect_ids, profession, element)
    if skill_type == "Buff":
        if skill_targets_self(target_type, effect_ids):
            return skill_self_buff_action_sentence(actor, family_key, profession, element)
        if skill_targets_all_ally(target_type):
            return skill_all_ally_buff_action_sentence(actor, family_key, profession, element)
        if skill_targets_single_ally(target_type):
            return skill_single_ally_buff_action_sentence(actor, family_key, profession, element)
        return skill_single_ally_buff_action_sentence(actor, family_key, profession, element)
    if skill_type == "Debuff":
        return skill_debuff_action_sentence(actor, family_key, target_type, profession, element)
    if skill_type == "Effect":
        if skill_targets_self(target_type, effect_ids):
            return skill_self_buff_action_sentence(actor, family_key, profession, element)
        if skill_targets_all_ally(target_type):
            return skill_all_ally_buff_action_sentence(actor, family_key, profession, element)
        if skill_targets_single_ally(target_type):
            return skill_single_ally_buff_action_sentence(actor, family_key, profession, element)
        return skill_debuff_action_sentence(actor, family_key, target_type, profession, element)
    if skill_targets_self(target_type, effect_ids):
        return skill_self_buff_action_sentence(actor, family_key, profession, element)
    if skill_targets_all_ally(target_type):
        return skill_all_ally_buff_action_sentence(actor, family_key, profession, element)
    if skill_targets_single_ally(target_type):
        return skill_single_ally_buff_action_sentence(actor, family_key, profession, element)
    return skill_attack_action_sentence(actor, family_key, name, target_type, effect_text, mechanics_text, profession, element)


def split_first_sentence(text):
    value = str(text or "").strip()
    if not value:
        return "", ""
    match = re.match(r"^([^。！？!?]{4,40}[。！？!?])(.*)$", value)
    if not match:
        return "", value
    first = match.group(1).strip()
    rest = match.group(2).strip()
    return first, rest


def has_action_intro(desc):
    first, _ = split_first_sentence(desc)
    if not first:
        return False
    logic_markers = [
        "攻击", "恢复", "强化", "干扰", "被动", "获得", "施加", "附加", "降低", "驱散", "清除",
        "连续", "按", "造成", "触发", "全队", "有", "影响", "用", "投掷", "召唤", "强力攻击", "赋予",
        "自身", "为",
    ]
    return not any(first.startswith(marker) for marker in logic_markers)


def prepend_skill_action_intro(desc, intro):
    text = str(desc or "").strip()
    action = str(intro or "").strip()
    if not text or not action or has_action_intro(text):
        return text
    if not action.endswith("。"):
        action += "。"
    return action + text


def append_effect_labels_to_auto_desc(desc, effect_ids):
    labels = []
    for token in [item.strip() for item in str(effect_ids or "").split(",") if item.strip()]:
        self_target, effect_id, _ = split_effect_token(token)
        if effect_id == "effect_team_up_1":
            continue
        label = EFFECT_LABELS.get(effect_id)
        if label:
            display_label = f"自身获得{label}" if self_target else label
            if display_label not in labels:
                labels.append(display_label)
    if not labels:
        return desc
    text = str(desc or "").strip()
    if text.endswith("。"):
        text = text[:-1]
    if any(label in text for label in labels):
        return text + "。"
    if all(label.startswith("自身获得") for label in labels):
        return text + "，" + "、".join(labels) + "。"
    return text + "，附加" + "、".join(labels) + "。"


def format_mechanic_params(params):
    return ";".join(f"{key}={value}" for key, value in params.items())


def parse_mechanic_params(text):
    params = {}
    for item in str(text or "").split(";"):
        if "=" not in item:
            continue
        key, value = item.split("=", 1)
        key = key.strip()
        if key:
            params[key] = value.strip()
    return params


def merge_mechanic_params_prefer_existing(*texts):
    merged = {}
    for text in texts:
        for key, value in parse_mechanic_params(text).items():
            merged.setdefault(key, value)
    return format_mechanic_params(merged)


def effect_ids_from_tokens(effect_ids):
    return {
        split_effect_token(token)[1]
        for token in [item.strip() for item in str(effect_ids or "").split(",") if item.strip()]
        if split_effect_token(token)[1]
    }


def prune_orphan_effect_mechanic_params(effect_ids, mechanic_params):
    valid_effect_ids = effect_ids_from_tokens(effect_ids)
    if not valid_effect_ids:
        valid_effect_ids = set()
    kept = {}
    effect_param_prefixes = (
        "effect_condition_",
        "effect_unlock_",
        "effect_chance_level_",
    )
    for key, value in parse_mechanic_params(mechanic_params).items():
        matched_prefix = next((prefix for prefix in effect_param_prefixes if key.startswith(prefix)), None)
        if matched_prefix is None:
            kept[key] = value
            continue
        effect_id = key[len(matched_prefix):]
        if effect_id in valid_effect_ids:
            kept[key] = value
    return format_mechanic_params(kept)


def prune_orphan_damage_mechanic_params(skill_type, mechanics, mechanic_params):
    mechanic_items = {item for item in str(mechanics or "").split(",") if item}
    params = parse_mechanic_params(mechanic_params)
    param_requirements = {
        "self_max_hp": {"SelfMaxHpDamage", "PassiveLivingArmorLava", "PassiveSwWindVagabondWave", "PassiveSwWindVagabondGale"},
        "self_max_hp_unlock_level": {"SelfMaxHpDamage", "PassiveSwWindVagabondWave", "PassiveSwWindVagabondGale"},
        "target_max_hp": {"TargetMaxHpDamage"},
        "target_half_hp_bonus": {"TargetHalfHpBonusDamage"},
        "lifesteal": {"LifestealDamage", "PassiveLifesteal"},
        "debuff_bonus": {"DebuffBonusDamage", "PassiveSwNaomi"},
        "target_stun_bonus": {"TargetStunBonusDamage"},
        "control_immune_bonus": {"ControlImmuneBonusDamage"},
        "speed_damage": {"SpeedScalingDamage"},
        "crit_rate_bonus": {"SkillCritRateBonus"},
    }
    kept = {}
    for key, value in params.items():
        allowed_mechanics = param_requirements.get(key)
        if allowed_mechanics and not (allowed_mechanics & mechanic_items):
            continue
        kept[key] = value
    return format_mechanic_params(kept)


def parse_percentish_float(value, default):
    try:
        text = str(value).strip()
        if text.endswith("%"):
            return float(text[:-1]) / 100
        return float(text)
    except (TypeError, ValueError):
        return default


DESC_LITERAL_PATTERN = re.compile(r"(?<![A-Za-z_{])\d+(?:\.\d+)?%?")


def parameterize_skill_description(desc, mechanic_params):
    """Keep language text numeric-free by storing display literals in Skill.MechanicParams."""
    if not desc:
        return desc, mechanic_params

    params = parse_mechanic_params(mechanic_params)
    next_index = 1

    def next_key():
        nonlocal next_index
        while f"desc_param_{next_index}" in params:
            next_index += 1
        key = f"desc_param_{next_index}"
        next_index += 1
        return key

    def replace(match):
        literal = match.group(0).strip()
        key = next_key()
        params[key] = literal
        return "{" + key + "}"

    result = DESC_LITERAL_PATTERN.sub(replace, desc)
    return result, format_mechanic_params(params)


def infer_hit_count_from_text(text):
    value = str(text or "").lower()
    ignored_hit_phrases = [
        "threat state",
        "single-target skill",
        "accumulates up to",
        "up to 5 times",
        "each time an enemy gains a turn",
        "whenever an ally's attack bar decreases",
        "every time you use",
        "accumulate 7 hits",
    ]
    if any(phrase in value for phrase in ignored_hit_phrases):
        return 0
    hit_patterns = [
        r"(?:连续攻击目标|攻击目标|攻击|射击目标|连续射击目标|投掷.*?攻击目标)([2-8])次",
        r"连续([2-8])次(?:攻击|打击|射击)目标",
        r"attacks? [^.|;]*?([2-8])\s*to\s*([2-8])\s*times",
        r"attacks? [^.|;]*?several times[^.|;]*?up to\s*([2-8])\s*times",
        r"attacks? [^.|;]*?up to\s*([2-8])\s*times",
        r"attacks? [^.|;]*?([2-8])\s*times",
        r"summons? [^.|;]*?to attack [^.|;]*?([2-8])\s*to\s*([2-8])\s*times",
        r"hurls? [^.|;]*?to attack [^.|;]*?([2-8])\s*times",
        r"inflicts damage ([2-8])\s*times",
        r"number of strikes will increase up to\s*([2-8])\s*hits",
        r"([2-8])\s*hits?",
    ]
    for pattern in hit_patterns:
        hit_match = re.search(pattern, value)
        if hit_match:
            return max(int(item) for item in hit_match.groups() if item)
    return 0


def infer_mechanics_from_text(text, hits=0):
    value = str(text or "").lower()
    if not hits:
        hits = infer_hit_count_from_text(value)
    mechanics = []
    params = {}

    def add(mechanic):
        if mechanic not in mechanics:
            mechanics.append(mechanic)

    if hits and hits > 1:
        add("MultiHitIndependent")
        params["hits"] = int(min(8, max(2, hits)))
    if "ignore def" in value or "defense is ignored" in value or "enemy's defense is ignored" in value or "无视防御" in value:
        params["former_ignore_defense"] = 1
    if "ignore damage reduction" in value or "ignores all damage reduction" in value or "无视减伤" in value:
        add("IgnoreDamageReduction")
    if "guaranteed critical hit" in value or "critical rate increases to 100%" in value or "必定暴击" in value or "暴击率提高至100%" in value:
        add("GuaranteedCrit")
    if "recovers hp by" in value or "inflicted damage" in value or "恢复本次伤害" in value or "恢复造成伤害" in value or "伤害一定比例的生命" in value:
        add("LifestealDamage")
        lifesteal_match = re.search(r"recovers? hp by ([0-9]+)% of (?:the )?inflicted damage", value)
        params.setdefault("lifesteal", f"{(float(lifesteal_match.group(1)) / 100):g}" if lifesteal_match else 0.30)
    if "heal" in value and "ally with the lowest hp" in value:
        add("HealLowestHpAllyAfterDamage")
        ally_heal_match = re.search(r"heal(?:s)?(?: up to)? ([0-9]+)% of (?:the ally's |their )?hp", value)
        params.setdefault("ally_heal", f"{(float(ally_heal_match.group(1)) / 100):g}" if ally_heal_match else 0.15)
    if ("additional turn" in value or "额外回合" in value) and ("enemy dies" in value or "击杀" in value or "目标死亡" in value):
        add("KillExtraTurn")
    if "target's max hp" in value or "enemy's max hp" in value or "目标最大生命" in value:
        add("TargetMaxHpDamage")
        params.setdefault("target_max_hp", 0.04)
    if "your max hp" in value or "自身最大生命" in value:
        add("SelfMaxHpDamage")
        params.setdefault("self_max_hp", f"{SELF_MAX_HP_DAMAGE_RATIO_3:g}")
    if "lost hp" in value or "decreased hp" in value or "已损失生命" in value:
        add("MissingHpDamage")
        params.setdefault("missing_hp", 0.75)
    if "target's hp condition is bad" in value or "enemy's hp condition is bad" in value or "目标生命越低" in value:
        add("TargetMissingHpDamage")
        params.setdefault("target_missing_hp", 0.50)
    if ("half" in value and ("hp" in value or "life" in value)) or "生命不高于一半" in value or "生命低于一半" in value:
        add("TargetHalfHpBonusDamage")
        params.setdefault("target_half_hp_bonus", 0.50)
    if "自身速度" in value or re.search(r"damage (?:increases |is increased )?(?:according|proportionate) to (?:your |the )?attack speed", value):
        add("SpeedScalingDamage")
        params.setdefault("speed_damage", 0.003)
    if ("harmful effect" in value or "debuff" in value or "减益" in value) and any(word in value for word in ["damage is increased", "damage increases", "伤害提高", "伤害大幅提高"]):
        add("DebuffBonusDamage")
        params.setdefault("debuff_bonus", 0.20)
    blocks_counterattack = "cannot counterattack" in value or "can't counterattack" in value or "cannot attack together or counterattack" in value
    only_counterattack_modifier = "when counterattacking" in value and "counterattacks" not in value and "counterattack for" not in value
    if ("counterattack" in value or "counterattacks" in value) and not blocks_counterattack and not only_counterattack_modifier:
        counter_match = re.search(r"([0-9]+)% chance[^.]*counterattack|counterattacks?[^.]*?([0-9]+)% chance", value)
        grants_state = "for " in value and ("turn" in value or "turns" in value)
        if grants_state:
            add("CounterState")
        else:
            add("CounterAttack")
        if counter_match:
            params.setdefault("counter_chance", f"{float(next(item for item in counter_match.groups() if item)) / 100:g}")
        else:
            params.setdefault("counter_chance", 1.0 if grants_state else 0.15)
        params.setdefault("counter_power", f"{1 / 3:g}")
    return ",".join(mechanics), format_mechanic_params(params)


def infer_mechanics_from_original(skill_record):
    if not skill_record:
        return "", ""
    hits = int(skill_record.get("hits") or 0)
    text = f"{skill_record.get('name') or ''} {skill_record.get('description') or ''}"
    hits = max(hits, infer_hit_count_from_text(text))
    mechanics, mechanic_params = infer_mechanics_from_text(text, hits)
    params = parse_mechanic_params(mechanic_params)
    mechanic_items = [item for item in str(mechanics or "").split(",") if item]
    for effect_row in skill_record.get("effects") or []:
        effect = effect_row.get("effect") or {}
        name = str(effect.get("name") or "").lower()
        if name in {"heal", "recovery", "self-heal"} and effect_row.get("self_effect") and effect_row.get("damage"):
            if "LifestealDamage" not in mechanic_items:
                mechanic_items.append("LifestealDamage")
            quantity = effect_row.get("quantity") or 30
            params.setdefault("lifesteal", f"{float(quantity) / 100:g}")
    return ",".join(mechanic_items), format_mechanic_params(params)


def filter_active_damage_mechanics(skill_category, skill_type, mechanics, mechanic_params):
    if skill_category == "Active" and skill_type == "Damage":
        return mechanics, mechanic_params
    if skill_category == "Passive":
        kept = [
            item
            for item in str(mechanics or "").split(",")
            if item in {"CounterAttack"}
        ]
        if skill_type == "PassiveCounterAttack" and "CounterAttack" not in kept:
            kept.append("CounterAttack")
        params = parse_mechanic_params(mechanic_params)
        if "CounterAttack" not in kept:
            params = {
                key: value
                for key, value in params.items()
                if not key.startswith("counter_")
            }
        elif skill_type == "PassiveCounterAttack":
            params.setdefault("counter_chance", "0.15")
            params.setdefault("counter_power", f"{1 / 3:g}")
        return ",".join(kept), format_mechanic_params(params)
    if skill_category == "Active" and skill_type in {"Buff", "Heal", "Effect", "Debuff"}:
        mechanic_items = [item for item in str(mechanics or "").split(",") if item]
        if "CounterState" in mechanic_items:
            params = parse_mechanic_params(mechanic_params)
            return "CounterState", format_mechanic_params(params)
    kept = [
        item
        for item in str(mechanics or "").split(",")
        if item in {"IgnoreResistance"}
    ]
    return ",".join(kept), mechanic_params
    return "", ""


def profession_zh(profession):
    return {"Defense": "防御", "Attack": "攻击", "Support": "辅助"}.get(profession, "通用")


FAMILY_BATTLE_CHAT_LINE_COUNT = 6
FAMILY_BATTLE_CHAT_LINES = {
    "fairy": ["风会替我们指路。", "别害怕，我会守住大家。", "光点已经聚起来了。", "跟上节奏，伤口会合上。", "这阵风很温柔，也很锋利。", "下一次施法会更准。"],
    "imp": ["小个子也能掀翻大敌。", "别眨眼，火花要炸开了。", "我先试试它的破绽。", "轮到我们捣乱了。", "再近一点，我就能打中。", "塔里回声真吵。"],
    "pixie": ["叶片已经听见命令。", "别踩乱我的魔法阵。", "一点光尘就够了。", "我会让敌人慢下来。", "森林的法术跟上来了。", "小小的咒语也能改局。"],
    "yeti": ["雪会压住他们的脚步。", "站稳，风暴要来了。", "我皮厚，可以往前顶。", "冷一点，脑子更清醒。", "这一下会很重。", "他们跑不出雪线。"],
    "hellhound": ["闻到弱点了。", "撕开阵线，别让它合上。", "我会先扑过去。", "火在牙缝里响。", "别拦我，猎物就在前面。", "这一口会很疼。"],
    "warbear": ["站到我身后。", "这条路我来挡。", "吼声会把他们压回去。", "皮肉伤，不算什么。", "越疼，反击越重。", "让它们先撞上来。"],
    "garuda": ["风翼已经展开。", "我会把节奏抬起来。", "别掉队，我能拉住你。", "天空看得更远。", "先手在我们这边。", "羽光会护住队伍。"],
    "inugami": ["我咬住目标了。", "破绽已经露出来。", "倒下一个，就追下一个。", "别让猎物喘气。", "我会把它拖出来。", "血味会带路。"],
    "salamander": ["热浪会逼他们后退。", "鳞片还烫着。", "我能撑住第一轮。", "火舌会找到缝隙。", "靠近一点，就会烧起来。", "这层空气很适合燃烧。"],
    "griffon": ["速度就是战术。", "我先把风压下来。", "抬头，机会在上面。", "阵线要跟着我的翅膀走。", "抢到先手，局面就稳。", "我会把他们的节奏吹散。"],
    "sylph": ["风暴已经成形。", "别急，气流会聚拢。", "我会把他们卷在原地。", "天空的怒意落下来了。", "这阵风不是用来躲的。", "听，塔顶在回应。"],
    "harpu": ["我会啄开他们的防线。", "小伤口也会变成大问题。", "别小看翅尖。", "我能让他们乱起来。", "节拍乱了，他们就慢了。", "再给我一瞬。"],
    "howl": ["我会守着大家的血线。", "别硬撑，往我这里靠。", "这一声会把勇气叫回来。", "伤口还来得及补。", "队伍不能散。", "我看着后排。"],
    "joker": ["猜猜哪一张会爆。", "笑一笑，压力会小点。", "机关已经藏好了。", "别踩错牌面。", "我喜欢这种混乱。", "现在该轮到惊喜了。"],
    "phoenix": ["灰烬会再燃起来。", "火光不会在这里熄灭。", "我从高处看见胜路。", "一次坠落不代表结束。", "焰羽已经张开。", "让他们见识重生的火。"],
    "vampire": ["他们的力气会变成我的。", "别浪费每一滴血。", "夜色站在我们这边。", "我会拖长这场战斗。", "越久，对我越有利。", "脉搏声很清楚。"],
    "viking": ["举盾，砍进去。", "号角响了就别回头。", "这层归敢冲的人。", "先抢他们的阵脚。", "斧头会回答一切。", "跟我撞开这道门。"],
    "vagabond": ["脚下稳，心里就不乱。", "我走过比这更难的路。", "先护住队形。", "别急，机会会自己露出来。", "风沙教过我忍耐。", "这一层也只是路过。"],
    "rakshasa": ["舞步会割开他们。", "别让他们看清我的方向。", "节奏越快，刀越准。", "我会绕到痛处。", "这场战斗适合起舞。", "下一击会更深。"],
    "paladin": ["盾线立起来。", "誓言会护住队伍。", "我不会让后排暴露。", "敌人会先撞上我。", "圣光不退。", "稳住，防线还在。"],
    "ifrit": ["清掉杂音，继续向上。", "元素已经听令。", "塔里的黑暗也能被驯服。", "别让减益拖住脚步。", "我会拆掉他们的节奏。", "这一层还不够格拦路。"],
    "fairy_queen": ["光还够用。", "别急，我会把队伍拉回来。", "每个人都要站到最后。", "希望不是装饰。", "我会照亮下一步。", "让伤口先安静下来。"],
}


def make_generic_family_battle_chat_lines(family_key):
    return [
        "队伍已经就位。",
        "先稳住队形。",
        "看清目标再出手。",
        "这一层交给我们。",
        "别让节奏断掉。",
        "继续向上。",
    ]


def main():
    sheets = {
        "LanguageText": [["Id", "ZhCN", "EnUS", "Comment"]],
        "GlobalConfig": [
            ["Id", "Value", "ValueType", "Comment"],
            ["MaxTeamSize", "5", "int", "出战人数上限"],
            ["MaxCharacterBag", "100", "int", "小人背包上限"],
            ["MaxInscriptionBookBag", "300", "int", "装备背包实例上限；配置名保留内部历史命名"],
            ["MaxCharacterLevel", str(MAX_CHARACTER_LEVEL), "int", "角色等级上限"],
            ["TowerMaxStage", str(ORIGIN_TOWER_MAX_STAGE), "int", "起始之塔最大层数"],
            ["StageProgressRequired", "4", "int", "每层最多 4 个连续小关"],
            ["FoodMax", "120", "int", "食物上限；食物用于章节副本挑战和扫荡"],
            ["FoodRecoverMinutes", "6", "int", "每恢复1点食物所需分钟数"],
            ["DungeonDefaultFoodCost", "10", "int", "章节副本重复挑战和扫荡默认食物消耗"],
            ["DungeonFirstClearFoodCost", "0", "int", "章节主线副本首通默认不消耗食物，避免卡章节推进"],
            ["DungeonSweepRewardRatePermille", "1000", "int", "章节副本扫荡奖励比例，1000=等同重复通关奖励"],
            ["MaxSkillSlot", "3", "int", "固定常规技能数量"],
            ["RecruitSingleDiamondCost", "100", "int", "招募单抽钻石消耗"],
            ["RecruitTenDiamondCost", "900", "int", "招募十连钻石消耗"],
            ["RecruitWishTargetDraws", "100", "int", "招募心愿单保底抽数"],
            ["RecruitNormalRateRPermille", "850", "int", "招募非保底 R 掉率千分比"],
            ["RecruitNormalRateSRPermille", "130", "int", "招募非保底 SR 掉率千分比"],
            ["RecruitNormalRateSSRPermille", "20", "int", "招募非保底 SSR 掉率千分比"],
            ["RecruitNormalRateURPermille", "0", "int", "招募非保底 UR 掉率千分比"],
            ["RecruitPityRateRPermille", "0", "int", "招募保底 R 掉率千分比"],
            ["RecruitPityRateSRPermille", "830", "int", "招募保底 SR 掉率千分比"],
            ["RecruitPityRateSSRPermille", "120", "int", "招募保底 SSR 掉率千分比"],
            ["RecruitPityRateURPermille", "50", "int", "招募保底 UR 掉率千分比"],
            ["RecruitFullSpeedR", "8", "float", "R 相对吃满速度参数"],
            ["RecruitFullSpeedSR", "5", "float", "SR 相对吃满速度参数"],
            ["RecruitFullSpeedSSR", "3", "float", "SSR 相对吃满速度参数"],
            ["RecruitFullSpeedUR", "1", "float", "UR 相对吃满速度参数"],
            ["RecruitFullSpeedLE", "1", "float", "LE 相对吃满速度参数"],
            ["RatingLevelOneR", str(QUALITY_BASE_RATING_TARGETS["R"]), "int", "R 1级裸评分"],
            ["RatingLevelOneSR", str(QUALITY_BASE_RATING_TARGETS["SR"]), "int", "SR 1级裸评分"],
            ["RatingLevelOneSSR", str(QUALITY_BASE_RATING_TARGETS["SSR"]), "int", "SSR 1级裸评分"],
            ["RatingLevelOneUR", str(QUALITY_BASE_RATING_TARGETS["UR"]), "int", "UR 1级裸评分"],
            ["RatingLevelOneLE", str(QUALITY_BASE_RATING_TARGETS["LE"]), "int", "LE 1级裸评分"],
            ["RatingLevelMaxBase", str(PLAYER_LEVEL_MAX_BASE_RATING_TARGET), "int", "满级满技能裸属性统一基础评分"],
            ["RatingFullBuild", str(PLAYER_FULL_BUILD_RATING_TARGET), "int", "满级满培养参考评分"],
            ["RatingScoreScale", str(RATING_SCORE_SCALE), "float", "评分显示缩放系数"],
            ["HpAttributePointValueLevel1", str(HP_ATTRIBUTE_POINT_VALUE_LEVEL_1), "float", "1级每点生命属性点对应生命值"],
            ["HpAttributePointValueLevel99", str(HP_ATTRIBUTE_POINT_VALUE_LEVEL_MAX), "float", "99级每点生命属性点对应生命值"],
            ["RLevelMaxHpAtkPointMultiplier", f"{R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER:.4f}", "float", "1级到99级生命/攻击中位成长倍率"],
            ["SRLevelMaxHpAtkPointMultiplier", f"{R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER:.4f}", "float", "1级到99级生命/攻击中位成长倍率"],
            ["SSRLevelMaxHpAtkPointMultiplier", f"{R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER:.4f}", "float", "1级到99级生命/攻击中位成长倍率"],
            ["URLevelMaxHpAtkPointMultiplier", f"{R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER:.4f}", "float", "1级到99级生命/攻击中位成长倍率"],
            ["LELevelMaxHpAtkPointMultiplier", f"{R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER:.4f}", "float", "1级到99级生命/攻击中位成长倍率"],
            ["SkillDamageNormalizationScale", str(SKILL_DAMAGE_NORMALIZATION_SCALE), "float", "技能伤害倍率标准化系数"],
            ["LevelSuppressionDamageBonusCsv", "0,0,0,0,0,0", "csv_float", "等级压制暂时关闭"],
            ["LevelSuppressionDamageReductionCsv", "0,0,0,0,0,0", "csv_float", "等级压制暂时关闭"],
            ["FamilyPrestigeDuplicateR", "10", "int", "重复 R 角色获得家族点数"],
            ["FamilyPrestigeDuplicateSR", "40", "int", "重复 SR 角色获得家族点数"],
            ["FamilyPrestigeDuplicateSSR", "200", "int", "重复 SSR 角色获得家族点数"],
            ["FamilyPrestigeDuplicateUR", "1600", "int", "重复 UR 角色获得家族点数"],
            ["FamilyPrestigeDuplicateLE", "6400", "int", "重复 LE 角色获得家族点数"],
            ["InscriptionTierRateCPermille", "80", "int", "装备词条 C 档权重"],
            ["InscriptionTierRateBPermille", "50", "int", "装备词条 B 档权重"],
            ["InscriptionTierRateAPermille", "30", "int", "装备词条 A 档权重"],
            ["InscriptionTierRateSPermille", "10", "int", "装备词条 S 档权重"],
            ["InscriptionAffixPercentMaxPermille", "180", "int", "装备百分比附加词条理论上限，180=18%；满刷可支持两项关键百分比维度接近或达到显示上限"],
            ["InscriptionAffixSpeedMax", "13", "int", "装备速度附加词条理论上限；与百分比词条上限联动平衡，避免速度词条失去选择价值"],
            ["CharacterStatMaxCritRate", "100", "int", "暴击几率显示上限"],
            ["CharacterStatMaxCritDamage", str(MAX_MASTERY_PERCENT), "int", "精通显示上限（历史字段名CritDamage兼容）"],
            ["CharacterStatMaxAccuracy", "100", "int", "效果命中显示上限"],
            ["CharacterStatMaxResistance", "100", "int", "效果抵抗显示上限"],
        ],
        "CharacterModel": [["Id", "PrefixTextId", "NameTextId", "DescTextId", "IsMonster", "RoleType", "Profession", "Element", "QualityId", "SpriteId", "DefaultRow", "TemplateSkillIds", "GuaranteedSkillIds", "WeightId", "InitRangeId", "AptitudeRangeId", "CodexLevel", "CodexSkillLevel", "CodexMaxHp", "CodexMaxAtk", "CodexMaxDef", "CodexMaxSpd", "ShadowAnchorY", "ReleaseOrderId", "IsCollabFamily", "Enabled", "PlayerObtainable", "EnemyPoolEligible", "RecommendedInscriptionStats", "Comment"]],
        "CharacterSkillSlotOverride": [["CharacterModelId", "Slot1SkillId", "Slot2SkillId", "Slot3SkillId", "Enabled", "Comment"]],
        "CharacterSkillBudgetAudit": [[
            "CharacterModelId",
            "QualityId",
            "Profession",
            "Element",
            "AuditLevel",
            "Skill1Id",
            "Skill1Ev",
            "Skill1Frequency",
            "Skill1WeightedEv",
            "Skill2Id",
            "Skill2Ev",
            "Skill2Frequency",
            "Skill2WeightedEv",
            "Skill3Id",
            "Skill3Ev",
            "Skill3Frequency",
            "Skill3WeightedEv",
            "TotalSkillEv",
            "TargetSkillEv",
            "DeviationPercent",
            "AuditStatus",
            "IsStarterCore",
            "ExceptionCategory",
            "ExceptionPolicy",
            "MainReason",
            "Comment",
        ]],
        "CharacterInitRange": [["Id", "HpMin", "HpMax", "AtkMin", "AtkMax", "DefMin", "DefMax", "SpdMin", "SpdMax", "CritRateMin", "CritRateMax", "CritDamageMin", "CritDamageMax", "AccuracyMin", "AccuracyMax", "ResistanceMin", "ResistanceMax", "Comment"]],
        "CharacterAptitudeRange": [["Id", "HpAptMin", "HpAptMax", "AtkAptMin", "AtkAptMax", "DefAptMin", "DefAptMax", "SpdAptMin", "SpdAptMax", "CritRateAptMin", "CritRateAptMax", "CritDamageAptMin", "CritDamageAptMax", "AccuracyAptMin", "AccuracyAptMax", "ResistanceAptMin", "ResistanceAptMax", "Comment"]],
        "CharacterRatingWeight": [
            ["Id", "RoleType", "HpWeight", "AtkWeight", "SpdWeight", "Comment"],
            ["weight_tank", "Tank", 0.55, 0.15, 0.30, "防御评分权重"],
            ["weight_damage", "Damage", 0.20, 0.55, 0.25, "攻击评分权重"],
            ["weight_support", "Support", 0.35, 0.20, 0.45, "辅助评分权重"],
            ["weight_balance", "Balance", 0.34, 0.33, 0.33, "均衡评分权重"],
        ],
        "CharacterExp": [["Level", "ExpToNext", "TotalExp", "Comment"]],
        "Skill": [["Id", "NameTextId", "DescTextId", "SkillTier", "SkillCategory", "SkillType", "TargetType", "Power", "FlatValue", "Cooldown", "Duration", "BuffStat", "ReleaseChance", "EffectIds", "IconId", "EffectId", "Enabled", "Tags", "ExclusiveGroup", "AcquireType", "PowerSource", "PowerLevel1", "PowerLevel2", "PowerLevel3", "CooldownLevel1", "CooldownLevel2", "CooldownLevel3", "Mechanics", "MechanicParams", "SkillVfxMotionTag", "SkillVfxThemeTag", "SkillVfxImpactTag", "Comment"]],
        "OriginalFinalFormReference": [["CharacterModelId", "FamilyKey", "Element", "OriginalMonsterId", "OriginalMonsterName", "OriginalBestiarySlug", "SkillSlot", "OriginalSkillId", "OriginalSkillName", "OriginalMultiplierFormula", "OriginalCooldown", "OriginalMaxLevel", "OriginalLevelProgress", "OriginalDescription", "Comment"]],
        "SkillEffect": [["Id", "NameTextId", "EffectKind", "EffectType", "Value", "Duration", "Enabled", "DispelType", "IsMechanic", "Comment"]],
        "InscriptionBookQuality": [["Id", "NameTextId", "Color", "SellGoldBase", "SortOrder", "Comment"]],
        "InscriptionBook": [["Id", "FamilyId", "Tier", "InscriptionType", "NameTextId", "DescTextId", "QualityId", "RuneRarity", "SlotNumber", "MainStat", "MainMin", "MainMax", "SubStatPool", "SubStatCount", "SellGold", "IconId", "Enabled", "Comment"]],
        "StackableItemDefinition": [["Id", "NameTextId", "ItemType", "Element", "IconId", "SortOrder", "Enabled", "Comment"]],
        "RedDotRule": [["Id", "AppearRule", "DisappearRule", "TargetControl", "Scope", "Enabled", "Comment"]],
        "ChapterDefinition": [["ChapterId", "NameTextId", "DescTextId", "LevelMin", "LevelMax", "UnlockType", "UnlockChapterId", "UnlockTaskId", "VillageNodeId", "MapTheme", "MapAssetId", "SortOrder", "Enabled", "Comment"]],
        "ChapterTask": [["TaskId", "ChapterId", "TitleTextId", "DescTextId", "TaskType", "AcceptMode", "ObjectiveType", "ObjectiveRefId", "TargetCount", "RewardDropTableId", "NextTaskId", "RequiredTaskIds", "SortOrder", "Enabled", "Comment"]],
        "ChapterMapNode": [["NodeId", "ChapterId", "NodeType", "NameTextId", "DescTextId", "MapX", "MapY", "IconId", "UnlockTaskId", "RefId", "Enabled", "Comment"]],
        "ChapterWildNode": [["WildNodeId", "ChapterId", "NameTextId", "DescTextId", "RecommendedLevelMin", "RecommendedLevelMax", "TargetEquipmentSlot", "PrimaryFamilyIds", "AmbientFamilyIds", "StageSetId", "EnemyPoolId", "BossGroupId", "DropTableId", "GoldMultiplier", "EquipmentQualityCsv", "Enabled", "Comment"]],
        "ChapterWildEnemyPool": [["PoolId", "CharacterModelId", "FamilyId", "PoolRole", "Weight", "MinLevel", "MaxLevel", "MinCount", "MaxCount", "RowPreference", "Comment"]],
        "ChapterDungeon": [["DungeonId", "ChapterId", "NameTextId", "DescTextId", "RecommendedLevelMin", "RecommendedLevelMax", "FoodCost", "FirstClearFoodCost", "ProgressRequired", "BossEventId", "FirstClearDropTableId", "RepeatDropTableId", "SweepEnabled", "Enabled", "Comment"]],
        "ChapterDungeonEvent": [["EventId", "DungeonId", "EventType", "TitleTextId", "DescTextId", "ChoiceGroupId", "EnemyPoolId", "BossGroupId", "ProgressValue", "DropTableId", "Weight", "Enabled", "Comment"]],
        "AutoTowerDefinition": [["Id", "NameTextId", "TowerType", "Element", "UnlockType", "UnlockTowerId", "UnlockStage", "MaxStage", "TeamPresetId", "RuleType", "RuleElement", "RewardMode", "StageSetId", "MapNodeX", "MapNodeY", "IconId", "Enabled", "Comment"]],
        "TowerStage": [["StageSetId", "StageId", "NameTextId", "ProgressRequired", "EnemyPoolId", "BossGroupId", "RoundLimit", "Comment"]],
        "TowerPowerTarget": [[
            "StageSetId",
            "StageId",
            "ExpectedPlayerLevel",
            "ExpectedMemberCount",
            "ExpectedSkill1Level",
            "ExpectedSkill2Level",
            "ExpectedSkill3Level",
            "ExpectedSkillRatingMultiplier",
            "ExpectedUnlockedInscriptionSlots",
            "ExpectedInscriptionCount",
            "ExpectedInscriptionQuality",
            "ExpectedInscriptionRatingMultiplier",
            "ExpectedFamilyPrestigeLevel",
            "ExpectedFamilyPrestigeRatingMultiplier",
            "ExpectedMemberPower",
            "ExpectedTeamPower",
            "MonsterPowerRatio",
            "ElitePowerRatio",
            "BossPowerRatio",
            "MonsterRequiredTeamPower",
            "EliteRequiredTeamPower",
            "BossRequiredTeamPower",
            "Comment",
        ]],
        "TowerSubStage": [["StageSetId", "StageId", "SubStageIndex", "EncounterType", "EnemyLevel", "EnemyHpMultiplier", "EnemyAtkMultiplier", "EnemyGroupId", "DropTableId", "Comment"]],
        "TowerBossCharacterReward": [["StageSetId", "StageId", "CharacterModelId", "Comment"]],
        "TowerEnemyPool": [["PoolId", "CharacterModelId", "MinLevel", "MaxLevel", "Weight", "MinCount", "MaxCount", "RowPreference", "Comment"]],
        "BossGroup": [["GroupId", "SlotIndex", "CharacterModelId", "Level", "Row", "Column", "StatMultiplier", "SkillOverride", "Comment"]],
        "FixedEnemyGroup": [["GroupId", "SlotIndex", "CharacterModelId", "Row", "Column", "EnemyType", "HpMultiplier", "AtkMultiplier", "SkillOverride", "MechanicIconIds", "Comment"]],
        "DropTable": [["DropTableId", "DropItemId", "DropType", "RefId", "Weight", "MinCount", "MaxCount", "QualityId", "StageMin", "StageMax", "Comment"]],
        "InitialPlayerData": [["Id", "DataType", "RefId", "Count", "Level", "TeamSlot", "Row", "Column", "Comment"]],
    }
    text_rows = [["TXT_STAGE_NAME", "第{0}层", "Stage {0}", "塔层名称模板"]]

    sheets["CharacterSkillSlotOverride"].append([
        "char_sw_wind_pixie",
        "skill_sw_shannon_1",
        "skill_sw_shannon_3",
        "skill_sw_shannon_2",
        "true",
        "风小仙子特殊槽位：原作 3 技能提前到 2 槽，原作 2 技能后置到 3 槽",
    ])
    sheets["CharacterSkillSlotOverride"].append([
        "char_sw_fire_martialcat",
        "skill_sw_naomi_1",
        "skill_sw_martialcat_counter_2",
        "skill_sw_naomi_3",
        "true",
        "火武斗猫 2 技为主动反击状态，避免复用风武斗猫 2 技",
    ])
    sheets["CharacterSkillSlotOverride"].append([
        "char_sw_light_martialcat",
        "skill_sw_naomi_1",
        "skill_sw_martialcat_counter_2",
        "skill_sw_naomi_3",
        "true",
        "光武斗猫 2 技为主动反击状态，避免复用风武斗猫 2 技",
    ])
    sheets["CharacterSkillSlotOverride"].append([
        "char_sw_dark_martialcat",
        "skill_sw_dark_martialcat_1",
        "skill_sw_naomi_2",
        "skill_sw_dark_martialcat_3",
        "true",
        "暗武斗猫 1 技带吸血、3 技为被暴击后反击，避免复用风武斗猫技能",
    ])
    sheets["CharacterSkillSlotOverride"].append([
        "char_sw_fire_chakram",
        "skill_sw_talia_1",
        "skill_sw_fire_chakram_2",
        "skill_sw_fire_chakram_3",
        "true",
        "火环刃舞女 2/3 技与水塔莉娅不同，使用元素专属复刻",
    ])
    sheets["CharacterSkillSlotOverride"].append([
        "char_sw_light_chakram",
        "skill_sw_talia_1",
        "skill_sw_fire_chakram_2",
        "skill_sw_light_chakram_3",
        "true",
        "光环刃舞女 2/3 技与水塔莉娅不同，使用元素专属复刻",
    ])
    sheets["CharacterSkillSlotOverride"].append([
        "char_sw_wind_chakram",
        "skill_sw_talia_1",
        "skill_sw_wind_chakram_2",
        "skill_sw_wind_chakram_3",
        "true",
        "风环刃舞女 2/3 技与水塔莉娅不同，使用元素专属复刻",
    ])
    sheets["CharacterSkillSlotOverride"].append([
        "char_sw_dark_mysticwitch",
        "skill_sw_megan_1",
        "skill_sw_dark_mysticwitch_2",
        "skill_sw_dark_mysticwitch_3",
        "true",
        "暗神秘女巫 2/3 技与水梅根不同，使用元素专属复刻",
    ])
    sheets["CharacterSkillSlotOverride"].append([
        "char_sw_light_mysticwitch",
        "skill_sw_megan_1",
        "skill_sw_light_mysticwitch_2",
        "skill_sw_light_mysticwitch_3",
        "true",
        "光神秘女巫 2/3 技与水梅根不同，使用元素专属复刻",
    ])

    skill_effects = [
        ("effect_atk_up_30", "强攻", "Buff", "AtkPercent", 0.30, 2, "攻击+30%"),
        ("effect_crit_rate_up_30", "暴击", "Buff", "CritRate", 0.30, 3, "暴击率+30%"),
        ("effect_atk_down_30", "弱攻", "Debuff", "AtkPercent", -0.30, 2, "攻击-30%"),
        ("effect_spd_up_30", "加速", "Buff", "SpdPercent", 0.30, 2, "速度+30%"),
        ("effect_spd_down_30", "减速", "Debuff", "SpdPercent", -0.30, 2, "速度-30%"),
        ("effect_def_up_40", "固守", "Buff", "Guard", 0.15, 2, "历史防御增益折算为固守"),
        ("effect_def_down_35", "易伤", "Debuff", "Vulnerable", 0.20, 2, "历史破防折算为易伤"),
        ("effect_vulnerable_20", "易伤", "Debuff", "FinalDamageTakenPercent", 0.20, 2, "受到最终伤害+20%"),
        ("effect_shield_wall_30", "减伤", "Buff", "FinalDamageTakenPercent", -0.30, 2, "受到最终伤害-30%"),
        ("effect_glancing_1", "偏斜", "Debuff", "NoCrit", 1.0, 2, "无法暴击"),
        ("effect_guard_15", "固守", "Buff", "Guard", 0.15, 2, "成为最高优先级攻击目标，受到直接伤害-15%"),
        ("effect_endure_1", "忍耐", "Buff", "Endure", 1.0, 2, "受到致命伤害时保留1点生命"),
        ("effect_shield_20", "护盾", "Buff", "ShieldHp", 0.20, 2, "获得最大生命20%的护盾，不叠加，高值覆盖低值"),
        ("effect_counter_state", "反击", "Buff", "CounterState", 1.0, 2, "受到直接伤害后反击"),
        ("effect_regen_10", "愈合", "Buff", "RegenPercent", 0.10, 2, "每次行动恢复10%生命"),
        ("effect_poison_10", "中毒", "Debuff", "PoisonPercent", 0.10, 1, "每层每次行动损失10%生命，最多9层"),
        ("effect_cleanse_1", "净化", "Effect", "Cleanse", 1, 1, "清除1个减益"),
        ("effect_stun_1", "眩晕", "Debuff", "Stun", 1, 1, "无法行动"),
        ("effect_skill_block_1", "禁技", "Debuff", "SkillBlock", 1, 1, "无法释放主动技能"),
        ("effect_heal_block_1", "禁疗", "Debuff", "HealBlock", 1, 2, "受到治疗降低"),
        ("effect_buff_block_2", "禁锢", "Debuff", "BuffBlock", 1, 2, "无法获得增益效果"),
        ("effect_gauge_up_30", "行动提前", "Effect", "ActionGaugePercent", 0.30, 1, "行动条+30%"),
        ("effect_gauge_up_15", "行动提前", "Effect", "ActionGaugePercent", 0.15, 1, "行动条+15%"),
        ("effect_gauge_up_10", "行动提前", "Effect", "ActionGaugePercent", 0.10, 1, "行动条+10%"),
        ("effect_gauge_up_20", "行动提前", "Effect", "ActionGaugePercent", 0.20, 1, "行动条+20%"),
        ("effect_gauge_up_25", "行动提前", "Effect", "ActionGaugePercent", 0.25, 1, "行动条+25%"),
        ("effect_gauge_up_35", "行动提前", "Effect", "ActionGaugePercent", 0.35, 1, "行动条+35%"),
        ("effect_gauge_up_50", "行动提前", "Effect", "ActionGaugePercent", 0.50, 1, "行动条+50%"),
        ("effect_gauge_up_100", "行动充满", "Effect", "ActionGaugePercent", 1.00, 1, "行动条+100%"),
        ("effect_gauge_down_30", "行动延后", "Effect", "ActionGaugePercent", -0.30, 1, "行动条-30%"),
        ("effect_gauge_down_10", "行动延后", "Effect", "ActionGaugePercent", -0.10, 1, "行动条-10%"),
        ("effect_gauge_down_15", "行动延后", "Effect", "ActionGaugePercent", -0.15, 1, "行动条-15%"),
        ("effect_gauge_down_20", "行动延后", "Effect", "ActionGaugePercent", -0.20, 1, "行动条-20%"),
        ("effect_gauge_down_25", "行动延后", "Effect", "ActionGaugePercent", -0.25, 1, "行动条-25%"),
        ("effect_gauge_down_50", "行动延后", "Effect", "ActionGaugePercent", -0.50, 1, "行动条-50%"),
        ("effect_gauge_down_75", "行动延后", "Effect", "ActionGaugePercent", -0.75, 1, "行动条-75%"),
        ("effect_gauge_down_100", "行动归零", "Effect", "ActionGaugePercent", -1.00, 1, "行动条归零"),
        ("effect_immunity_2", "免疫", "Buff", "Immunity", 1, 2, "不会被施加新的减益"),
        ("effect_invincible_1", "无敌", "Buff", "Invincible", 1, 1, "不受任何伤害，且不会被施加新的减益"),
        ("effect_dispel_buff_1", "驱散", "Effect", "DispelBuff", 1, 1, "移除1个增益"),
        ("effect_reduce_cooldown_1", "冷却缩短", "Effect", "ReduceCooldown", 1, 1, "技能冷却-1回合"),
        ("effect_team_up_1", "协同攻击", "Effect", "TeamUp", 1, 1, "触发1名友方协同攻击"),
    ]
    skill_effect_duration_by_id = {effect_id: duration for effect_id, _, _, _, _, duration, _ in skill_effects}
    lasting_effect_ids = {
        effect_id
        for effect_id, _, kind, effect_type, _, _, _ in skill_effects
        if kind in {"Buff", "Debuff"} and effect_type not in {"PoisonPercent", "BleedPercent"}
    }
    for effect_id, name, kind, effect_type, value, duration, comment in skill_effects:
        text_id = f"TXT_{effect_id.upper()}_NAME"
        original_name = ORIGINAL_EFFECT_NAME_BY_EFFECT_ID.get(effect_id, name)
        if effect_id == "effect_shield_wall_30":
            zh_name = "减伤"
            en_name = "Damage Reduction"
        elif effect_type == "Guard":
            zh_name = "固守"
            en_name = "Guard"
        else:
            zh_name = original_name
            en_name = original_name
        text_rows.append([text_id, zh_name, en_name, "原作技能效果名称"])
        dispel_type = "Undispellable" if effect_type in {"Stun", "SkillBlock", "HealBlock"} else "Dispellable"
        exported_duration = 1 if kind in {"Buff", "Debuff"} else duration
        sheets["SkillEffect"].append([effect_id, text_id, kind, effect_type, value, exported_duration, "true", dispel_type, "false", comment])

    boss_mechanic_effects = [
        ("effect_boss_summon_count", "召唤", "Debuff", "BossSummonCountdown", 1, 3, "首领机制：倒计时召唤压力"),
        ("effect_boss_layer_guard", "重甲", "Buff", "BossLayerGuard", 1, 4, "首领机制：多层减伤压力"),
        ("effect_boss_buff_lock", "加护", "Buff", "BossBuffLock", 1, 3, "首领机制：核心增益不可驱散"),
        ("effect_boss_control_mark", "镇魂", "Debuff", "BossControlMark", 1, 2, "首领机制：关键控制标记"),
    ]
    for effect_id, name, kind, effect_type, value, duration, comment in boss_mechanic_effects:
        text_id = f"TXT_{effect_id.upper()}_NAME"
        text_rows.append([text_id, name, "", "首领机制状态名称"])
        sheets["SkillEffect"].append([effect_id, text_id, kind, effect_type, value, duration, "true", "Undispellable", "true", comment])

    skills = []

    sw_skills = [
        ["skill_sw_veromos_1", "魔力猛击", "攻击单个敌人，伤害随自身速度提高，并有50%概率附加1层中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 3.6, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_veromos_1", "fx_skill_sw_veromos_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_veromos_2", "超能粉碎", "攻击全体敌人，按目标最大生命造成额外伤害。", "Advanced", "Active", "Damage", "AllEnemy", 1.15, 0, 4, 0, "None", 100, "effect_stun_1,effect_gauge_down_50", "icon_skill_sw_veromos_2", "fx_skill_sw_veromos_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_veromos_3", "魔力转换", "被动：每次行动为全队清除1个非控制类减益，并根据清除结果恢复生命和推进行动条。", "Advanced", "Passive", "PassiveSwVero", "Self", 0.05, 15, 0, 0, "None", 0, "", "icon_skill_sw_veromos_3", "fx_skill_sw_veromos_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_fran_1", "光之飓风", "连续攻击目标3次，每击有20%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 1.20, 0, 0, 0, "None", 100, "effect_atk_down_30,effect_gauge_down_10", "icon_skill_sw_fran_1", "fx_skill_sw_fran_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_fran_2", "净化", "按目标最大生命恢复最低血友方生命。", "Advanced", "Active", "Heal", "SingleAlly", 0.20, 0, 3, 0, "None", 100, "effect_cleanse_1", "icon_skill_sw_fran_2", "fx_skill_sw_fran_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_fran_3", "妖精祝福", "恢复全队生命，并为全队附加攻击增加和免疫2回合。", "Advanced", "Active", "Heal", "AllAlly", 0.20, 0, 5, 0, "None", 100, "effect_atk_up_30,effect_immunity_2", "icon_skill_sw_fran_3", "fx_skill_sw_fran_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_loren_1", "交叉射击", "连续射击3次，每击有30%概率降低目标速度。", "Advanced", "Active", "Damage", "SingleEnemy", 1.34, 0, 0, 0, "None", 100, "effect_spd_down_30", "icon_skill_sw_loren_1", "fx_skill_sw_loren_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_loren_2", "镀银子弹", "攻击目标2次，驱散1个增益，并有60%概率施加禁疗。", "Advanced", "Active", "Damage", "SingleEnemy", 3.00, 0, 4, 0, "None", 100, "effect_dispel_buff_1,effect_heal_block_1", "icon_skill_sw_loren_2", "fx_skill_sw_loren_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_loren_3", "追击者", "被动：每次攻击击退目标20%行动条，并有75%概率破防1回合。", "Advanced", "Passive", "PassiveSwLoren", "Self", 0.75, 20, 0, 0, "None", 0, "", "icon_skill_sw_loren_3", "fx_skill_sw_loren_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_belladeon_1", "撕裂", "攻击目标，必定破防2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 0, 0, "None", 100, "effect_def_down_35,effect_gauge_down_15", "icon_skill_sw_belladeon_1", "fx_skill_sw_belladeon_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_belladeon_2", "夺取", "攻击目标并移除其所有增益。", "Advanced", "Active", "Damage", "SingleEnemy", 6.50, 0, 3, 0, "None", 100, "effect_dispel_buff_1,self:effect_gauge_up_30", "icon_skill_sw_belladeon_2", "fx_skill_sw_belladeon_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_belladeon_3", "动员", "全队恢复生命。", "Advanced", "Active", "Heal", "AllAlly", 0.30, 0, 4, 0, "None", 100, "effect_gauge_up_35", "icon_skill_sw_belladeon_3", "fx_skill_sw_belladeon_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_bernard_1", "掠夺", "按自身速度提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 0, 0, "None", 100, "effect_gauge_down_15", "icon_skill_sw_bernard_1", "fx_skill_sw_bernard_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_bernard_2", "身体冲撞", "按自身速度提高伤害攻击目标，并降低其攻击和防御2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 2, 0, "None", 100, "effect_atk_down_30,effect_def_down_35", "icon_skill_sw_bernard_2", "fx_skill_sw_bernard_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_bernard_3", "顺风", "全队获得速度增加2回合。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 3, 0, "None", 100, "effect_gauge_up_30,effect_spd_up_30", "icon_skill_sw_bernard_3", "fx_skill_sw_bernard_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_shannon_1", "灵气球", "攻击目标，75%概率施加弱攻。", "Advanced", "Active", "Damage", "SingleEnemy", 4.40, 0, 0, 0, "None", 100, "effect_atk_down_30,effect_gauge_down_15,self:effect_gauge_up_15", "icon_skill_sw_shannon_1", "fx_skill_sw_shannon_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_shannon_2", "减速", "攻击全体敌人并降低速度2回合。", "Advanced", "Active", "Damage", "AllEnemy", 2.50, 0, 3, 0, "None", 100, "effect_spd_down_30,effect_gauge_down_20,self:effect_gauge_up_20", "icon_skill_sw_shannon_2", "fx_skill_sw_shannon_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_shannon_3", "激励", "全队获得攻击增加和减伤3回合。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_30,effect_shield_wall_30", "icon_skill_sw_shannon_3", "fx_skill_sw_shannon_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_darion_1", "碎岩斩", "按自身最大生命提高伤害攻击目标，并破防2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 2.10, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_darion_1", "fx_skill_sw_darion_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_darion_2", "波浪斩", "攻击目标2次，每击70%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 1.90, 0, 3, 0, "None", 100, "effect_atk_down_30,effect_gauge_down_10,self:effect_gauge_up_10", "icon_skill_sw_darion_2", "fx_skill_sw_darion_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_darion_3", "骑士精神", "被动：其他队友受到伤害降低，自身受到伤害提高。", "Advanced", "Passive", "PassiveSwDarion", "Self", 0.30, 15, 0, 0, "None", 0, "", "icon_skill_sw_darion_3", "fx_skill_sw_darion_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_kro_1", "撕裂", "攻击目标，80%概率破防2回合并附加1层中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 0, 0, "None", 100, "effect_def_down_35,effect_poison_10", "icon_skill_sw_kro_1", "fx_skill_sw_kro_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_kro_2", "协同攻击", "与1名队友一同攻击，目标每有1个减益，双方伤害提高。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 3, 0, "None", 100, "", "icon_skill_sw_kro_2", "fx_skill_sw_kro_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_kro_3", "伤口撕裂", "攻击目标并附加烙印；目标每有1个减益，伤害大幅提高。", "Advanced", "Active", "Damage", "SingleEnemy", 7.20, 0, 3, 0, "None", 100, "effect_vulnerable_20", "icon_skill_sw_kro_3", "fx_skill_sw_kro_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_naomi_1", "能量拳", "攻击目标，50%概率眩晕1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 4.45, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_naomi_1", "fx_skill_sw_naomi_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_naomi_2", "连锁攻击", "攻击目标2次，50%概率烙印2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.90, 0, 3, 0, "None", 100, "effect_vulnerable_20,effect_gauge_down_25", "icon_skill_sw_naomi_2", "fx_skill_sw_naomi_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_naomi_3", "虎之姿态", "被动：攻击带减益目标时必定暴击，且目标每有1个减益，伤害提高。", "Advanced", "Passive", "PassiveSwNaomi", "Self", 0.20, 0, 0, 0, "None", 0, "", "icon_skill_sw_naomi_3", "fx_skill_sw_naomi_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_dark_martialcat_1", "能量拳", "攻击目标，50%概率眩晕1回合，并恢复造成伤害20%的生命。", "Advanced", "Active", "Damage", "SingleEnemy", 4.45, 0, 0, 0, "None", 100, "effect_stun_1@50", "icon_skill_sw_dark_martialcat_1", "fx_skill_sw_dark_martialcat_1", "true", "魔灵复刻固定技能", "LifestealDamage", "lifesteal=0.20"],
        ["skill_sw_martialcat_counter_2", "反击", "自身获得暴击和反击2回合，并立即增加行动条。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 3, 0, "None", 100, "effect_crit_rate_up_30,self:effect_counter_state,self:effect_gauge_up_50", "icon_skill_sw_martialcat_counter_2", "fx_skill_sw_martialcat_counter_2", "true", "魔灵复刻固定技能", "CounterState", "counter_chance=1;counter_power=0.333333"],
        ["skill_sw_dark_martialcat_3", "以眼还眼", "被动：受到暴击攻击时，增加自身行动条并以必定暴击反击攻击者。", "Advanced", "Passive", "PassiveCounterAttack", "Self", 0.40, 0, 0, 0, "None", 0, "", "icon_skill_sw_dark_martialcat_3", "fx_skill_sw_dark_martialcat_3", "true", "魔灵复刻固定技能", "CounterAttack,GuaranteedCrit", "counter_chance=1;counter_power=0.333333;counter_requires_critical_hit=1"],
        ["skill_sw_sigmarus_1", "神秘爆破", "攻击目标，18%概率眩晕1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 4.20, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_sigmarus_1", "fx_skill_sw_sigmarus_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_sigmarus_2", "冰冻宝珠", "按目标最大生命提高伤害攻击目标，并冻结1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 5.50, 0, 3, 0, "None", 100, "effect_stun_1", "icon_skill_sw_sigmarus_2", "fx_skill_sw_sigmarus_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_sigmarus_3", "冰火山", "按目标最大生命提高伤害攻击全体敌人，降低攻击2回合并冻结1回合。", "Advanced", "Active", "Damage", "AllEnemy", 1.45, 0, 5, 0, "None", 100, "effect_atk_down_30,effect_stun_1", "icon_skill_sw_sigmarus_3", "fx_skill_sw_sigmarus_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_verdehile_1", "吸血蝙蝠", "连续攻击目标2次，并恢复本次伤害一定比例的生命。", "Advanced", "Active", "Damage", "SingleEnemy", 2.00, 0, 0, 0, "None", 100, "", "icon_skill_sw_verdehile_1", "fx_skill_sw_verdehile_1", "true", "魔灵复刻固定技能", "MultiHitIndependent,LifestealDamage", "hits=2;lifesteal=0.30"],
        ["skill_sw_verdehile_2", "贵族协定", "连续攻击目标2次，本次攻击暴击率提高。", "Advanced", "Active", "Damage", "SingleEnemy", 3.00, 0, 3, 0, "None", 100, "", "icon_skill_sw_verdehile_2", "fx_skill_sw_verdehile_2", "true", "魔灵复刻固定技能", "MultiHitIndependent,SkillCritRateBonus", "hits=2;crit_rate_bonus=0.30"],
        ["skill_sw_verdehile_3", "沸腾之血", "被动：自身暴击时，全队行动条增加{desc_param_1}。", "Advanced", "Passive", "PassiveSwVerdehile", "Self", 0.20, 0, 0, 0, "None", 0, "", "icon_skill_sw_verdehile_3", "fx_skill_sw_verdehile_3", "true", "魔灵复刻固定技能", "", "desc_param_1=12%;desc_param_1_level2=15%;desc_param_1_level3=18%;desc_param_1_level4=20%"],
        ["skill_sw_megan_1", "乌鸦召唤", "召唤乌鸦攻击目标，并附加1层中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 4.40, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_megan_1", "fx_skill_sw_megan_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_megan_2", "蟾蜍毒液", "攻击目标，移除1个增益，并阻止目标获得新的增益。", "Advanced", "Active", "Damage", "SingleEnemy", 6.20, 0, 3, 0, "None", 100, "effect_dispel_buff_1,effect_buff_block_2", "icon_skill_sw_megan_2", "fx_skill_sw_megan_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_megan_3", "强化咒文", "全队获得攻击增加和减伤2回合。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_gauge_up_20,effect_atk_up_30,effect_shield_wall_30", "icon_skill_sw_megan_3", "fx_skill_sw_megan_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_dark_mysticwitch_2", "蟾蜍毒液", "攻击全体敌人，移除1个增益，并阻止目标获得新的增益。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 3, 0, "None", 100, "effect_dispel_buff_1,effect_buff_block_2", "icon_skill_sw_dark_mysticwitch_2", "fx_skill_sw_dark_mysticwitch_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_dark_mysticwitch_3", "荆棘召唤", "攻击全体敌人4次，每击有60%概率附加中毒，最后一击有60%概率眩晕。", "Advanced", "Active", "Damage", "AllEnemy", 1.30, 0, 5, 0, "None", 100, "effect_poison_10@60,effect_stun_1@60", "icon_skill_sw_dark_mysticwitch_3", "fx_skill_sw_dark_mysticwitch_3", "true", "魔灵复刻固定技能", "MultiHitIndependent", "hits=4"],
        ["skill_sw_light_mysticwitch_2", "嫉妒", "攻击全体敌人，降低防御并吸收行动条；目标有增益时效果更稳定。", "Advanced", "Active", "Damage", "AllEnemy", 3.30, 0, 3, 0, "None", 100, "effect_def_down_35@50,effect_gauge_down_20@50", "icon_skill_sw_light_mysticwitch_2", "fx_skill_sw_light_mysticwitch_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_light_mysticwitch_3", "彗星召唤", "攻击全体敌人4次，每击附加弱攻、减速、偏斜或禁锢中的一种。", "Advanced", "Active", "Damage", "AllEnemy", 1.50, 0, 5, 0, "None", 100, "effect_atk_down_30,effect_spd_down_30,effect_glancing_1,effect_buff_block_2", "icon_skill_sw_light_mysticwitch_3", "fx_skill_sw_light_mysticwitch_3", "true", "魔灵复刻固定技能", "MultiHitIndependent", "hits=4"],
        ["skill_sw_spectra_1", "掠夺", "按自身速度提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 0, 0, "None", 100, "", "icon_skill_sw_spectra_1", "fx_skill_sw_spectra_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_spectra_2", "特攻", "按目标最大生命提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 5.30, 0, 3, 0, "None", 100, "", "icon_skill_sw_spectra_2", "fx_skill_sw_spectra_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_spectra_3", "逆流", "降低全体敌人攻击和速度2回合。", "Advanced", "Active", "Debuff", "AllEnemy", 0.00, 0, 3, 0, "None", 100, "effect_gauge_down_30,effect_atk_down_30,effect_spd_down_30", "icon_skill_sw_spectra_3", "fx_skill_sw_spectra_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_raoq_1", "撕裂", "攻击目标，70%概率破防2回合，并有30%概率追加攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_raoq_1", "fx_skill_sw_raoq_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_raoq_2", "协同攻击", "与2名其他队友一同攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 3, 0, "None", 100, "", "icon_skill_sw_raoq_2", "fx_skill_sw_raoq_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_raoq_3", "歼灭", "被动：击杀敌人时立即获得额外回合，并使自身技能冷却减少1回合。", "Advanced", "Passive", "PassiveSwRaoq", "Self", 1.00, 1, 0, 0, "None", 0, "", "icon_skill_sw_raoq_3", "fx_skill_sw_raoq_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_colleen_1", "断光踢", "攻击目标2次，每击70%概率降低攻击2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 2.20, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_colleen_1", "fx_skill_sw_colleen_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_colleen_2", "致命飞镖", "攻击目标3次，施加禁疗，并有30%概率附加烙印。", "Advanced", "Active", "Damage", "SingleEnemy", 2.25, 0, 3, 0, "None", 100, "effect_heal_block_1,effect_vulnerable_20", "icon_skill_sw_colleen_2", "fx_skill_sw_colleen_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_colleen_3", "火之舞", "全队恢复生命并获得攻击增加3回合。", "Advanced", "Active", "Heal", "AllAlly", 0.20, 0, 3, 0, "None", 100, "effect_atk_up_30,effect_gauge_up_15", "icon_skill_sw_colleen_3", "fx_skill_sw_colleen_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_mav_1", "名誉攻击", "攻击目标，20%概率眩晕1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_mav_1", "fx_skill_sw_mav_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_mav_2", "宣战", "恢复自身生命，并使自身获得固守。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 3, 0, "None", 100, "effect_guard_15,self:effect_regen_10", "icon_skill_sw_mav_2", "fx_skill_sw_mav_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_mav_3", "风之翼", "减少技能冷却，并获得速度增加2回合。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_cleanse_1,effect_spd_up_30,effect_gauge_up_20", "icon_skill_sw_mav_3", "fx_skill_sw_mav_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_tyron_1", "精灵投掷", "攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, -20, 0, 0, "None", 100, "effect_gauge_down_30", "icon_skill_sw_tyron_1", "fx_skill_sw_tyron_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_tyron_2", "旋风", "攻击全体敌人2次，每击40%概率施加弱攻。", "Advanced", "Active", "Damage", "AllEnemy", 1.30, 0, 4, 0, "None", 100, "effect_atk_down_30,effect_gauge_down_75", "icon_skill_sw_tyron_2", "fx_skill_sw_tyron_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_tyron_3", "冰雹", "攻击全体敌人，降低速度2回合并冻结1回合。", "Advanced", "Active", "Damage", "AllEnemy", 3.00, 0, 5, 0, "None", 100, "effect_spd_down_30,effect_stun_1", "icon_skill_sw_tyron_3", "fx_skill_sw_tyron_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_jeanne_1", "正义打击", "按自身最大生命提高伤害攻击目标，15%概率眩晕，并治疗最低血友方。", "Advanced", "Active", "Damage", "SingleEnemy", 2.10, 0, 0, 0, "None", 100, "effect_stun_1,self:effect_regen_10", "icon_skill_sw_jeanne_1", "fx_skill_sw_jeanne_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_jeanne_2", "守护祈祷", "赋予目标友方无敌；若目标没有减益，无敌时间更长。", "Advanced", "Active", "Buff", "SingleAlly", 0.00, 0, 5, 0, "None", 100, "effect_cleanse_1,effect_invincible_1", "icon_skill_sw_jeanne_2", "fx_skill_sw_jeanne_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_jeanne_3", "固守呐喊", "自身获得固守，并立即获得额外回合。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 6, 0, "None", 100, "effect_guard_15,self:effect_gauge_up_100", "icon_skill_sw_jeanne_3", "fx_skill_sw_jeanne_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_hwa_1", "挥舞", "按自身速度提高伤害攻击目标，50%概率降低速度2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 0, 0, "None", 100, "effect_spd_down_30", "icon_skill_sw_hwa_1", "fx_skill_sw_hwa_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_hwa_2", "燃烧挥舞", "按自身速度提高伤害攻击目标，附加1层中毒，目标每有1个减益伤害提高。", "Advanced", "Active", "Damage", "SingleEnemy", 4.60, 0, 4, 0, "None", 100, "effect_poison_10", "icon_skill_sw_hwa_2", "fx_skill_sw_hwa_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_hwa_3", "燃烧之鞭", "被动：每次攻击击退目标25%行动条，并有25%概率追加攻击；对风系必定追加，每次行动最多触发1次追击。", "Advanced", "Passive", "PassiveSwHwa", "Self", 0.25, 25, 0, 0, "None", 0, "", "icon_skill_sw_hwa_3", "fx_skill_sw_hwa_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_sabrina_1", "回旋镖回击", "攻击目标，50%概率破防1回合；队内有环刃舞女时触发协同攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_sabrina_1", "fx_skill_sw_sabrina_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_sabrina_2", "三重打击", "攻击目标3次，每击50%概率破防和降攻，并施加禁疗。", "Advanced", "Active", "Damage", "SingleEnemy", 1.80, 0, 3, 0, "None", 100, "effect_def_down_35,effect_atk_down_30,effect_heal_block_1", "icon_skill_sw_sabrina_2", "fx_skill_sw_sabrina_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_sabrina_3", "女战士", "被动：攻击无增益敌人时伤害提高，受到有增益敌人的伤害降低，并强化双子协同。", "Advanced", "Passive", "PassiveSwSabrina", "Self", 0.20, 0, 0, 0, "None", 0, "", "icon_skill_sw_sabrina_3", "fx_skill_sw_sabrina_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_talia_1", "月牙斩", "攻击目标2次，目标生命越低伤害越高；队内有回旋镖战士时触发协同攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 2.40, 0, 0, 0, "None", 100, "", "icon_skill_sw_talia_1", "fx_skill_sw_talia_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_talia_2", "精神集中", "自身获得攻击增加，并立即获得额外回合。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 5, 0, "None", 100, "effect_cleanse_1,effect_atk_up_30,self:effect_gauge_up_100", "icon_skill_sw_talia_2", "fx_skill_sw_talia_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_talia_3", "致命之舞", "攻击目标2次；目标生命不高于一半时伤害提高，并强化双子协同伤害。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 5, 0, "None", 100, "", "icon_skill_sw_talia_3", "fx_skill_sw_talia_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_fire_chakram_2", "环刃粉碎", "攻击全体敌人2次，每击有30%概率眩晕。", "Advanced", "Active", "Damage", "AllEnemy", 1.70, 0, 4, 0, "None", 100, "effect_stun_1@30", "icon_skill_sw_fire_chakram_2", "fx_skill_sw_fire_chakram_2", "true", "魔灵复刻固定技能", "MultiHitIndependent", "hits=2"],
        ["skill_sw_fire_chakram_3", "精准", "被动：自身效果命中提高，每次攻击降低目标防御。", "Advanced", "Passive", "PassiveSwShaina", "Self", 1.00, 0, 0, 0, "None", 0, "", "icon_skill_sw_fire_chakram_3", "fx_skill_sw_fire_chakram_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_light_chakram_3", "银色环刃", "被动：每次攻击有概率附加中毒，并按目标最大生命追加伤害。", "Advanced", "Passive", "PassiveEffect", "Self", 0.00, 0, 0, 0, "None", 0, "", "icon_skill_sw_light_chakram_3", "fx_skill_sw_light_chakram_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_wind_chakram_2", "双重打击", "攻击目标2次，第一击降低防御，第二击有50%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 2.70, 0, 3, 0, "None", 100, "effect_def_down_35,effect_atk_down_30@50", "icon_skill_sw_wind_chakram_2", "fx_skill_sw_wind_chakram_2", "true", "魔灵复刻固定技能", "MultiHitIndependent", "hits=2"],
        ["skill_sw_wind_chakram_3", "屠杀之舞", "攻击目标2次，无视目标减伤效果，目标增益和减益越多伤害越高。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 5, 0, "None", 100, "", "icon_skill_sw_wind_chakram_3", "fx_skill_sw_wind_chakram_3", "true", "魔灵复刻固定技能", "MultiHitIndependent,IgnoreDamageReduction,DebuffBonusDamage", "hits=2;debuff_bonus=0.10"],
        ["skill_sw_shaina_1", "月牙斩", "攻击目标2次，目标生命越低伤害越高；队内有回旋镖战士时触发协同攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 2.40, 0, 0, 0, "None", 100, "", "icon_skill_sw_shaina_1", "fx_skill_sw_shaina_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_shaina_2", "环刃粉碎", "攻击全体敌人2次，每击30%概率眩晕。", "Advanced", "Active", "Damage", "AllEnemy", 1.70, 0, 4, 0, "None", 100, "effect_stun_1", "icon_skill_sw_shaina_2", "fx_skill_sw_shaina_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_shaina_3", "精准", "被动：每次攻击破防1回合，并强化双子体系命中表现。", "Advanced", "Passive", "PassiveSwShaina", "Self", 1.00, 0, 0, 0, "None", 0, "", "icon_skill_sw_shaina_3", "fx_skill_sw_shaina_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_lushen_1", "飞牌", "攻击目标，75%概率施加禁疗2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_heal_block_1", "icon_skill_sw_lushen_1", "fx_skill_sw_lushen_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_lushen_2", "惊喜盒子", "攻击全体敌人，并随机附加眩晕、弱攻或减速中的一种。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 4, 0, "None", 100, "effect_stun_1,effect_atk_down_30,effect_spd_down_30", "icon_skill_sw_lushen_2", "fx_skill_sw_lushen_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_lushen_3", "切断魔法", "强力攻击全体敌人3次。", "Advanced", "Active", "Damage", "AllEnemy", 0.68, 0, 5, 0, "None", 100, "", "icon_skill_sw_lushen_3", "fx_skill_sw_lushen_3", "true", "魔灵复刻固定技能", "MultiHitIndependent", "hits=3"],
        ["skill_sw_lindermen_1", "猛攻", "高速攻击目标，24%概率眩晕。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, -15, 0, 0, "None", 100, "effect_stun_1@24", "icon_skill_sw_lindermen_1", "fx_skill_sw_lindermen_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_lindermen_2", "闪电球", "用闪电球攻击目标，并眩晕目标。", "Advanced", "Active", "Damage", "SingleEnemy", 4.80, 50, 4, 0, "None", 100, "effect_stun_1", "icon_skill_sw_lindermen_2", "fx_skill_sw_lindermen_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_lindermen_3", "三重雷击", "用多重雷击连续攻击目标3次，并造成无法抵抗的眩晕。", "Advanced", "Active", "Damage", "SingleEnemy", 2.10, 17, 5, 0, "None", 100, "effect_stun_1", "icon_skill_sw_lindermen_3", "fx_skill_sw_lindermen_3", "true", "魔灵复刻固定技能", "MultiHitIndependent,IgnoreResistance", "hits=3"],
        ["skill_sw_konamiya_1", "猛攻", "高速攻击目标，24%概率眩晕。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, -15, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_konamiya_1", "fx_skill_sw_konamiya_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_konamiya_2", "重整", "使一个友方获得攻击增加1回合。", "Advanced", "Active", "Buff", "LowestGaugeAlly", 0.00, 0, 4, 0, "None", 100, "effect_gauge_up_100,effect_atk_up_30", "icon_skill_sw_konamiya_2", "fx_skill_sw_konamiya_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_konamiya_3", "和平", "按目标最大生命恢复全队生命。", "Advanced", "Active", "Heal", "AllAlly", 0.15, 0, 5, 0, "None", 100, "effect_cleanse_1", "icon_skill_sw_konamiya_3", "fx_skill_sw_konamiya_3", "true", "魔灵复刻固定技能"],
    ]
    skills.extend(sw_skills)

    scenario_monster_skills = [
        ["skill_sw_monster_jump_attack", "跳跃攻击", "跳向空中攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 30, 0, 0, "None", 100, "effect_gauge_down_15", "icon_skill_sw_monster_jump_attack", "fx_skill_sw_monster_jump_attack", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_jump_slam", "跳跃猛击", "跳起猛击目标，30%概率降低目标速度。", "Advanced", "Active", "Damage", "SingleEnemy", 3.30, 35, 0, 0, "None", 100, "effect_spd_down_30", "icon_skill_sw_monster_jump_slam", "fx_skill_sw_monster_jump_slam", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_bite", "撕咬", "撕咬目标，50%概率降低目标防御1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_monster_bite", "fx_skill_sw_monster_bite", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_gust_of_sand", "沙尘突风", "用沙尘攻击目标，30%概率使目标睡眠1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_monster_gust_of_sand", "fx_skill_sw_monster_gust_of_sand", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_claw_attack", "爪击", "用利爪连续攻击目标，50%概率附加1层中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_monster_claw_attack", "fx_skill_sw_monster_claw_attack", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_body_bump", "身体冲撞", "用身体撞击目标，必定降低目标防御1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_monster_body_bump", "fx_skill_sw_monster_body_bump", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_ultrasonic_wave", "超音波", "用超音波攻击全体敌人。", "Advanced", "Active", "Damage", "AllEnemy", 3.20, 0, 4, 0, "None", 100, "effect_gauge_down_30", "icon_skill_sw_monster_ultrasonic_wave", "fx_skill_sw_monster_ultrasonic_wave", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_splinter_attack", "风刺攻击", "投掷尖锐风刃攻击目标，15%概率眩晕目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_monster_splinter_attack", "fx_skill_sw_monster_splinter_attack", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_spore_shoot", "吸血孢子", "投掷吸血孢子攻击目标，并恢复造成伤害30%的生命。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 0, 0, "None", 100, "", "icon_skill_sw_monster_spore_shoot", "fx_skill_sw_monster_spore_shoot", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_spore_throw", "毒孢子", "投掷毒孢子攻击目标，并附加1层中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 3.00, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_monster_spore_throw", "fx_skill_sw_monster_spore_throw", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_sacred_water", "元素凝云", "投掷凝聚的元素云攻击目标2次，每击20%概率降低攻击2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_monster_sacred_water", "fx_skill_sw_monster_sacred_water", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_crushing_rocks", "岩石粉碎", "连续4次打击目标，每击30%概率降低防御2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 5.20, 0, 3, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_monster_crushing_rocks", "fx_skill_sw_monster_crushing_rocks", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_bully", "欺压", "附身攻击目标，50%概率施加弱攻1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_monster_bully", "fx_skill_sw_monster_bully", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_slashing_air", "劈空斩", "用钝刃攻击目标，50%概率降低攻击2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_monster_slashing_air", "fx_skill_sw_monster_slashing_air", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_spinning_slash", "旋转斩", "旋转斩击全体敌人，并使目标无法恢复生命。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 4, 0, "None", 100, "effect_heal_block_1", "icon_skill_sw_monster_spinning_slash", "fx_skill_sw_monster_spinning_slash", "true", "魔灵主线怪物固定技能"],
    ]
    skills.extend(scenario_monster_skills)
    low_star_skills = [
        ["skill_sw_forest_keeper_1", "风刺攻击", "投掷尖刺攻击目标，15%概率眩晕。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_forest_keeper_1", "fx_skill_sw_forest_keeper_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_forest_keeper_2", "根须束缚", "攻击目标并降低速度。", "Advanced", "Active", "Damage", "SingleEnemy", 4.10, 0, 3, 0, "None", 100, "effect_spd_down_30,effect_gauge_down_15,self:effect_gauge_up_15", "icon_skill_sw_forest_keeper_2", "fx_skill_sw_forest_keeper_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_forest_keeper_3", "森林庇护", "为全队提供减伤，并恢复自身生命。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_shield_wall_30,self:effect_regen_10", "icon_skill_sw_forest_keeper_3", "fx_skill_sw_forest_keeper_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_ghost_1", "欺压", "附身攻击目标，50%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_ghost_1", "fx_skill_sw_ghost_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_ghost_2", "怨念", "攻击目标并附加中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 4.00, 0, 3, 0, "None", 100, "effect_poison_10,effect_gauge_down_20", "icon_skill_sw_ghost_2", "fx_skill_sw_ghost_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_ghost_3", "幽体屏障", "自身获得免疫。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 4, 0, "None", 100, "effect_immunity_2,self:effect_gauge_up_30", "icon_skill_sw_ghost_3", "fx_skill_sw_ghost_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_horned_frog_1", "跳跃攻击", "跳向空中攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 30, 0, 0, "None", 100, "effect_gauge_down_15", "icon_skill_sw_horned_frog_1", "fx_skill_sw_horned_frog_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_horned_frog_2", "湿滑撞击", "按自身最大生命提高伤害攻击目标，并降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 2.30, 0, 3, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_horned_frog_2", "fx_skill_sw_horned_frog_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_horned_frog_3", "厚皮", "被动：自身受到最终伤害降低。", "Advanced", "Passive", "PassiveElementMastery", "Self", 0.10, 0, 0, 0, "None", 0, "", "icon_skill_sw_horned_frog_3", "fx_skill_sw_horned_frog_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_low_elemental_1", "元素凝云", "投掷元素云攻击目标2次，每击20%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_low_elemental_1", "fx_skill_sw_low_elemental_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_low_elemental_2", "岩石粉碎", "连续4次攻击目标，每击30%概率降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 5.20, 0, 3, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_low_elemental_2", "fx_skill_sw_low_elemental_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_low_elemental_3", "元素回流", "全队获得减伤，最低血友方恢复生命。", "Advanced", "Active", "Heal", "SingleAlly", 0.18, 0, 4, 0, "None", 100, "effect_shield_wall_30", "icon_skill_sw_low_elemental_3", "fx_skill_sw_low_elemental_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mimick_1", "撕咬", "撕咬目标，50%概率降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_mimick_1", "fx_skill_sw_mimick_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mimick_2", "宝箱伏击", "攻击目标并驱散1个增益。", "Advanced", "Active", "Damage", "SingleEnemy", 4.80, 0, 3, 0, "None", 100, "effect_dispel_buff_1", "icon_skill_sw_mimick_2", "fx_skill_sw_mimick_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mimick_3", "伪装", "自身获得减伤。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 4, 0, "None", 100, "effect_shield_wall_30,self:effect_gauge_up_30", "icon_skill_sw_mimick_3", "fx_skill_sw_mimick_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mushroom_1", "毒孢子", "投掷毒孢子攻击目标，并附加中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 3.00, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_mushroom_1", "fx_skill_sw_mushroom_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mushroom_2", "吸血孢子", "攻击目标，并恢复造成伤害的一部分生命。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 3, 0, "None", 100, "self:effect_regen_10", "icon_skill_sw_mushroom_2", "fx_skill_sw_mushroom_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mushroom_3", "麻痹粉尘", "攻击全体敌人，降低速度并有概率眩晕。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 4, 0, "None", 100, "effect_spd_down_30,effect_stun_1", "icon_skill_sw_mushroom_3", "fx_skill_sw_mushroom_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_sandman_1", "沙尘突风", "用沙尘攻击目标，30%概率眩晕。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_sandman_1", "fx_skill_sw_sandman_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_sandman_2", "睡意之砂", "攻击全体敌人，降低攻击。", "Advanced", "Active", "Damage", "AllEnemy", 2.30, 0, 3, 0, "None", 100, "effect_atk_down_30,effect_gauge_down_20", "icon_skill_sw_sandman_2", "fx_skill_sw_sandman_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_sandman_3", "沙之护甲", "自身获得减伤和免疫。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 4, 0, "None", 100, "effect_shield_wall_30,effect_immunity_2", "icon_skill_sw_sandman_3", "fx_skill_sw_sandman_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_slime_1", "跳跃猛击", "跳起猛击目标，30%概率降低速度。", "Advanced", "Active", "Damage", "SingleEnemy", 3.30, 35, 0, 0, "None", 100, "effect_spd_down_30", "icon_skill_sw_slime_1", "fx_skill_sw_slime_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_slime_2", "黏液喷射", "攻击目标并阻止强化。", "Advanced", "Active", "Damage", "SingleEnemy", 4.20, 0, 3, 0, "None", 100, "effect_buff_block_2", "icon_skill_sw_slime_2", "fx_skill_sw_slime_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_slime_3", "分裂再生", "恢复自身生命。", "Advanced", "Active", "Heal", "Self", 0.24, 0, 4, 0, "None", 100, "effect_gauge_up_30", "icon_skill_sw_slime_3", "fx_skill_sw_slime_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_battle_scorpion_1", "爪击", "用利爪攻击目标，50%概率附加中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_battle_scorpion_1", "fx_skill_sw_battle_scorpion_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_battle_scorpion_2", "毒尾刺", "攻击目标并附加中毒和禁疗。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 3, 0, "None", 100, "effect_poison_10,effect_heal_block_1", "icon_skill_sw_battle_scorpion_2", "fx_skill_sw_battle_scorpion_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_battle_scorpion_3", "甲壳伏击", "按目标减益数量提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 5.60, 0, 4, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_battle_scorpion_3", "fx_skill_sw_battle_scorpion_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_elemental_1", "元素冲击", "攻击目标，按自身速度提高伤害。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "", "icon_skill_sw_elemental_1", "fx_skill_sw_elemental_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_elemental_2", "元素爆发", "攻击全体敌人，降低攻击。", "Advanced", "Active", "Damage", "AllEnemy", 2.55, 0, 3, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_elemental_2", "fx_skill_sw_elemental_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_elemental_3", "元素专注", "自身获得攻击增加。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_30,self:effect_gauge_up_30", "icon_skill_sw_elemental_3", "fx_skill_sw_elemental_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_fairy_1", "光之柱", "攻击目标，20%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_fairy_1", "fx_skill_sw_fairy_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_fairy_2", "净化之手", "恢复目标友方生命。", "Advanced", "Active", "Heal", "SingleAlly", 0.20, 0, 3, 0, "None", 100, "effect_cleanse_1", "icon_skill_sw_fairy_2", "fx_skill_sw_fairy_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_fairy_3", "仙灵祝福", "全队获得免疫和攻击增加。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 5, 0, "None", 100, "effect_immunity_2,effect_atk_up_30", "icon_skill_sw_fairy_3", "fx_skill_sw_fairy_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_hellhound_1", "咬碎", "攻击目标，50%概率降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_hellhound_1", "fx_skill_sw_hellhound_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_hellhound_2", "二连撕咬", "连续攻击目标2次，每击有概率降低速度。", "Advanced", "Active", "Damage", "SingleEnemy", 2.70, 0, 3, 0, "None", 100, "effect_spd_down_30", "icon_skill_sw_hellhound_2", "fx_skill_sw_hellhound_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_hellhound_3", "狩猎号令", "全队获得攻击增加。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_30,effect_gauge_up_20", "icon_skill_sw_hellhound_3", "fx_skill_sw_hellhound_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_wind_vagabond_1", "碎岩斩", "攻击目标，并降低其防御。", "Advanced", "Active", "Damage", "SingleEnemy", 2.10, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_wind_vagabond_1", "fx_skill_sw_wind_vagabond_1", "true", "初始角色专项复刻", "SelfMaxHpDamage", f"self_max_hp={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_unlock_level=3;effect_chance_level_effect_def_down_35=1:70,2:100"],
        ["skill_sw_wind_vagabond_2", "波浪斩", "被动：自己回合攻击已破防目标后追加攻击；追加攻击按自身最大生命提高伤害。", "Advanced", "Passive", "PassiveSwWindVagabondWave", "Self", 0.82, 0, 0, 0, "None", 0, "", "icon_skill_sw_wind_vagabond_2", "fx_skill_sw_wind_vagabond_2", "true", "初始角色专项复刻"],
        ["skill_sw_wind_vagabond_3", "疾风斩", "被动：自己回合攻击未破防目标后追加攻击；追加攻击按自身最大生命提高伤害。", "Advanced", "Passive", "PassiveSwWindVagabondGale", "Self", 0.88, 0, 0, 0, "None", 0, "", "icon_skill_sw_wind_vagabond_3", "fx_skill_sw_wind_vagabond_3", "true", "初始角色专项复刻"],
        ["skill_sw_fire_hellhound_1", "撕咬", "攻击目标，并降低其速度。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 0, 0, "None", 100, "effect_spd_down_30", "icon_skill_sw_fire_hellhound_1", "fx_skill_sw_fire_hellhound_1", "true", "初始角色专项复刻", "LifestealDamage", "lifesteal_unlock_level=3;lifesteal_level3=0.30;effect_chance_level_effect_spd_down_30=1:70,2:100"],
        ["skill_sw_fire_hellhound_2", "二连击", "连续攻击目标2次，每击阻止其恢复生命。", "Advanced", "Active", "Damage", "SingleEnemy", 2.00, 0, 2, 0, "None", 100, "effect_heal_block_1", "icon_skill_sw_fire_hellhound_2", "fx_skill_sw_fire_hellhound_2", "true", "初始角色专项复刻", "MultiHitIndependent", "hits=2;effect_unlock_effect_heal_block_1=2"],
        ["skill_sw_fire_hellhound_3", "狩猎开始", "全队获得攻击增加和暴击率增加。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 3, 0, "None", 100, "effect_atk_up_30,effect_crit_rate_up_30", "icon_skill_sw_fire_hellhound_3", "fx_skill_sw_fire_hellhound_3", "true", "初始角色专项复刻"],
        ["skill_sw_water_fairy_1", "水之飓风", "连续攻击目标3次，并冻结目标。", "Advanced", "Active", "Damage", "SingleEnemy", 1.20, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_water_fairy_1", "fx_skill_sw_water_fairy_1", "true", "前3层奖励角色专项复刻", "MultiHitIndependent", "hits=3;effect_chance_level_effect_stun_1=1:60,2:80,3:100"],
        ["skill_sw_water_fairy_2", "净化", "按自身攻击恢复目标友方生命。", "Advanced", "Active", "Heal", "SingleAlly", 2.80, 0, 2, 0, "None", 100, "effect_cleanse_1,effect_gauge_up_25", "icon_skill_sw_water_fairy_2", "fx_skill_sw_water_fairy_2", "true", "前3层奖励角色专项复刻", "", "effect_unlock_effect_gauge_up_25=2"],
        ["skill_sw_water_fairy_3", "睡眠咒语", "使目标陷入无法抵抗的睡眠。", "Advanced", "Active", "Debuff", "SingleEnemy", 0.00, 0, 3, 0, "None", 100, "effect_stun_1", "icon_skill_sw_water_fairy_3", "fx_skill_sw_water_fairy_3", "true", "前3层奖励角色专项复刻", "IgnoreResistance", "effect_chance_level_effect_stun_1=1:60,2:100"],
        ["skill_sw_fire_living_armor_1", "粉碎", "攻击目标；目标免疫控制时追加伤害；眩晕目标；按自身最大生命追加伤害；命中带减益目标时降低速度。", "Advanced", "Active", "Damage", "SingleEnemy", 2.80, 0, 0, 0, "None", 100, "effect_stun_1,effect_spd_down_30", "icon_skill_sw_fire_living_armor_1", "fx_skill_sw_fire_living_armor_1", "true", "前3层奖励角色专项复刻", "SelfMaxHpDamage,ConditionalEffect,ControlImmuneBonusDamage", f"self_max_hp={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_unlock_level=3;control_immune_bonus=0.50;effect_unlock_effect_stun_1=2;effect_chance_level_effect_stun_1=2:50;effect_condition_effect_spd_down_30=TargetHasDebuff;effect_unlock_effect_spd_down_30=4"],
        ["skill_sw_fire_living_armor_2", "强力粉碎", "攻击目标，按自身最大生命追加伤害，并施加易伤。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 3, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_fire_living_armor_2", "fx_skill_sw_fire_living_armor_2", "true", "前3层奖励角色专项复刻", "SelfMaxHpDamage", f"self_max_hp={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_unlock_level=2;effect_unlock_effect_def_down_35=1"],
        ["skill_sw_fire_living_armor_3", "熔岩铠甲", "被动：开战时按自身最大生命提高生命上限，攻击时无视所有减伤效果。", "Advanced", "Passive", "PassiveLivingArmorLava", "Self", 0.00, 0, 0, 0, "None", 0, "", "icon_skill_sw_fire_living_armor_3", "fx_skill_sw_fire_living_armor_3", "true", "前3层奖励角色专项复刻", "IgnoreDamageReduction", "max_hp_to_hp_level1=0.10;max_hp_to_hp_level2=0.20;max_hp_to_hp_level3=0.30"],
        ["skill_sw_water_magical_archer_1", "魔法箭", "攻击目标；克制时降低防御，无克制关系时降低攻击，被克制时眩晕；目标每有1个减益时追加伤害。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "effect_def_down_35,effect_atk_down_30,effect_stun_1", "icon_skill_sw_water_magical_archer_1", "fx_skill_sw_water_magical_archer_1", "true", "前3层奖励角色专项复刻", "DebuffBonusDamage,ConditionalEffect", "debuff_bonus=0.15;effect_condition_effect_def_down_35=ElementAdvantage;effect_condition_effect_atk_down_30=ElementNeutral;effect_condition_effect_stun_1=ElementDisadvantage"],
        ["skill_sw_water_magical_archer_2", "楔形箭", "攻击全体敌人，75%概率降低速度。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 3, 0, "None", 100, "effect_spd_down_30@75", "icon_skill_sw_water_magical_archer_2", "fx_skill_sw_water_magical_archer_2", "true", "前3层奖励角色专项复刻", "", "effect_chance_level_effect_spd_down_30=1:55,2:75"],
        ["skill_sw_water_magical_archer_3", "水之箭", "连续攻击目标3次，每击有概率眩晕；目标无法行动时追加伤害。", "Advanced", "Active", "Damage", "SingleEnemy", 1.40, 0, 4, 0, "None", 100, "effect_stun_1@45", "icon_skill_sw_water_magical_archer_3", "fx_skill_sw_water_magical_archer_3", "true", "前3层奖励角色专项复刻", "MultiHitIndependent,TargetStunBonusDamage", "hits=3;target_stun_bonus=0.50;effect_chance_level_effect_stun_1=1:25,2:45"],
        ["skill_sw_howl_1", "轻咬", "攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 0, 0, "None", 100, "", "icon_skill_sw_howl_1", "fx_skill_sw_howl_1", "true", "魔灵低星复刻固定技能", "HealLowestHpAllyAfterDamage", "ally_heal_level1=0.14"],
        ["skill_sw_howl_2", "治愈叫声", "恢复最低血友方生命。", "Advanced", "Active", "Heal", "SingleAlly", 0.22, 0, 3, 0, "None", 100, "effect_cleanse_1", "icon_skill_sw_howl_2", "fx_skill_sw_howl_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_howl_3", "守护叫声", "全队恢复生命并获得减伤。", "Advanced", "Active", "Heal", "AllAlly", 0.16, 0, 4, 0, "None", 100, "effect_shield_wall_30", "icon_skill_sw_howl_3", "fx_skill_sw_howl_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_imp_1", "长枪突刺", "攻击目标，30%概率眩晕。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_imp_1", "fx_skill_sw_imp_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_imp_2", "穿刺", "攻击目标并降低防御，若目标带减益则伤害提高。", "Advanced", "Active", "Damage", "SingleEnemy", 4.60, 0, 3, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_imp_2", "fx_skill_sw_imp_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_imp_3", "突击姿态", "自身获得攻击增加。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_30,self:effect_gauge_up_30", "icon_skill_sw_imp_3", "fx_skill_sw_imp_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_maned_boar_1", "猛烈冲撞", "攻击目标，降低其攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_maned_boar_1", "fx_skill_sw_maned_boar_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_maned_boar_2", "厚鬃防御", "自身获得减伤并恢复生命。", "Advanced", "Active", "Heal", "Self", 0.22, 0, 3, 0, "None", 100, "effect_shield_wall_30", "icon_skill_sw_maned_boar_2", "fx_skill_sw_maned_boar_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_maned_boar_3", "野性突进", "攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 5.10, 0, 4, 0, "None", 100, "effect_gauge_down_50", "icon_skill_sw_maned_boar_3", "fx_skill_sw_maned_boar_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mischievous_bat_1", "身体冲撞", "用身体撞击目标，降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_mischievous_bat_1", "fx_skill_sw_mischievous_bat_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mischievous_bat_2", "超音波", "攻击全体敌人。", "Advanced", "Active", "Damage", "AllEnemy", 3.20, 0, 4, 0, "None", 100, "effect_gauge_down_30", "icon_skill_sw_mischievous_bat_2", "fx_skill_sw_mischievous_bat_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mischievous_bat_3", "暗影飞行", "自身获得速度增加。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 3, 0, "None", 100, "effect_spd_up_30,self:effect_gauge_up_30", "icon_skill_sw_mischievous_bat_3", "fx_skill_sw_mischievous_bat_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_monster_flower_1", "吸血孢子", "攻击目标，并恢复造成伤害的一部分生命。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 0, 0, "None", 100, "self:effect_regen_10", "icon_skill_sw_monster_flower_1", "fx_skill_sw_monster_flower_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_monster_flower_2", "藤蔓抽击", "攻击目标并降低速度。", "Advanced", "Active", "Damage", "SingleEnemy", 4.20, 0, 3, 0, "None", 100, "effect_spd_down_30,effect_gauge_down_20", "icon_skill_sw_monster_flower_2", "fx_skill_sw_monster_flower_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_monster_flower_3", "花粉爆发", "攻击全体敌人并附加中毒。", "Advanced", "Active", "Damage", "AllEnemy", 2.60, 0, 4, 0, "None", 100, "effect_poison_10", "icon_skill_sw_monster_flower_3", "fx_skill_sw_monster_flower_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_salamander_1", "火舌", "攻击目标，附加中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_salamander_1", "fx_skill_sw_salamander_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_salamander_2", "岩鳞守护", "自身获得减伤。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 3, 0, "None", 100, "effect_shield_wall_30,effect_cleanse_1", "icon_skill_sw_salamander_2", "fx_skill_sw_salamander_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_salamander_3", "元素吐息", "攻击全体敌人，降低攻击和防御。", "Advanced", "Active", "Damage", "AllEnemy", 2.45, 0, 4, 0, "None", 100, "effect_atk_down_30,effect_def_down_35", "icon_skill_sw_salamander_3", "fx_skill_sw_salamander_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_skull_soldier_1", "劈空斩", "用钝刃攻击目标，50%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_skull_soldier_1", "fx_skill_sw_skull_soldier_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_skull_soldier_2", "旋转斩", "旋转攻击全体敌人，并施加禁疗。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 4, 0, "None", 100, "effect_heal_block_1", "icon_skill_sw_skull_soldier_2", "fx_skill_sw_skull_soldier_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_skull_soldier_3", "亡者意志", "被动：攻击带减益目标时伤害提高。", "Advanced", "Passive", "PassiveElementMastery", "Self", 0.12, 0, 0, 0, "None", 0, "", "icon_skill_sw_skull_soldier_3", "fx_skill_sw_skull_soldier_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_surprise_box_1", "惊吓盒子", "攻击目标，随机附加眩晕或减速。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 0, 0, 0, "None", 100, "effect_stun_1,effect_spd_down_30", "icon_skill_sw_surprise_box_1", "fx_skill_sw_surprise_box_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_surprise_box_2", "爆裂礼物", "攻击全体敌人，降低攻击。", "Advanced", "Active", "Damage", "AllEnemy", 2.20, 0, 3, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_surprise_box_2", "fx_skill_sw_surprise_box_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_surprise_box_3", "诡计机关", "阻止全体敌人获得强化。", "Advanced", "Active", "Debuff", "AllEnemy", 0.00, 0, 4, 0, "None", 100, "effect_buff_block_2,effect_gauge_down_30", "icon_skill_sw_surprise_box_3", "fx_skill_sw_surprise_box_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_viking_1", "斧击", "攻击目标，降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_viking_1", "fx_skill_sw_viking_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_viking_2", "掠夺号令", "攻击目标并驱散1个增益。", "Advanced", "Active", "Damage", "SingleEnemy", 4.70, 0, 3, 0, "None", 100, "effect_dispel_buff_1", "icon_skill_sw_viking_2", "fx_skill_sw_viking_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_viking_3", "战吼", "全队获得攻击增加和速度增加。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_30,effect_spd_up_30", "icon_skill_sw_viking_3", "fx_skill_sw_viking_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_warbear_1", "重击", "攻击目标，按自身最大生命追加伤害，恢复造成伤害的生命。", "Advanced", "Active", "Damage", "SingleEnemy", 2.40, 0, 0, 0, "None", 100, "effect_gauge_down_25@85", "icon_skill_sw_warbear_1", "fx_skill_sw_warbear_1", "true", "魔灵低星复刻固定技能", "SelfMaxHpDamage,LifestealDamage", "self_max_hp_level1=0.05625;self_max_hp_level4=0.08;lifesteal_level1=0.30;lifesteal_level3=0.45;effect_chance_level_effect_gauge_down_25=1:42,2:85"],
        ["skill_sw_warbear_2", "咆哮", "自身获得固守并恢复自身生命。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 3, 0, "None", 100, "effect_guard_15,self:effect_regen_10", "icon_skill_sw_warbear_2", "fx_skill_sw_warbear_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_warbear_3", "会心一击", "按自身已损失生命提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 5.20, 0, 4, 0, "None", 100, "effect_def_down_35", "icon_skill_sw_warbear_3", "fx_skill_sw_warbear_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_yeti_1", "冰冷重击", "攻击目标，30%概率眩晕。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_yeti_1", "fx_skill_sw_yeti_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_yeti_2", "雪原恢复", "恢复全队生命。", "Advanced", "Active", "Heal", "AllAlly", 0.14, 0, 3, 0, "None", 100, "", "icon_skill_sw_yeti_2", "fx_skill_sw_yeti_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_yeti_3", "雪崩", "攻击全体敌人，降低速度。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 4, 0, "None", 100, "effect_spd_down_30,effect_gauge_down_20", "icon_skill_sw_yeti_3", "fx_skill_sw_yeti_3", "true", "魔灵低星复刻固定技能"],
    ]
    skills.extend(low_star_skills)

    def load_swarfarm_family_imports():
        import_path = Path("generated/audit/original_vs_current/swarfarm_family_imports.json")
        if not import_path.exists():
            return []
        family_imports = json.loads(import_path.read_text(encoding="utf-8"))
        family_imports = remove_silver_monster_templates_from_family_imports(family_imports)
        return merge_low_star_yellow_family_imports(family_imports)

    def load_manual_family_skill_imports():
        monster_rows = load_swarfarm_monster_records()
        result = []
        for family_key, (family_id, family_name) in MANUAL_FAMILY_IMPORT_DEFINITIONS.items():
            elements = {}
            for monster in monster_rows:
                if int(monster.get("family_id") or 0) != family_id:
                    continue
                element = monster.get("element")
                if element in {"Water", "Fire", "Wind", "Light", "Dark"} and element not in elements:
                    elements[element] = final_awakened_monster(monster)
            if elements:
                result.append({
                    "family_id": family_id,
                    "family_key": family_key,
                    "family_name_en": family_name,
                    "elements": elements,
                })
        return result

    def is_silver_monster_template(monster):
        if str(monster.get("archetype") or "") == "Material":
            return False
        if int(monster.get("awaken_level") or 0) != 0:
            return False
        if bool(monster.get("can_awaken")):
            return False
        return int(monster.get("natural_stars") or 0) in (1, 2)

    def remove_silver_monster_templates_from_family_imports(family_imports):
        result = []
        for family in family_imports:
            elements = {
                element: monster
                for element, monster in (family.get("elements") or {}).items()
                if not is_silver_monster_template(monster)
            }
            if not elements:
                continue
            copied = dict(family)
            copied["elements"] = elements
            result.append(copied)
        return result

    def is_yellow_star_player_template(monster):
        if not bool(monster.get("obtainable")):
            return False
        if int(monster.get("natural_stars") or 0) <= 2 and not bool(monster.get("can_awaken")):
            return False
        if bool(monster.get("homunculus")):
            return False
        if str(monster.get("archetype") or "") == "Material":
            return False
        if int(monster.get("awaken_level") or 0) != 0:
            return False
        if not bool(monster.get("can_awaken")):
            return False
        return int(monster.get("natural_stars") or 0) in (1, 2, 3, 4, 5)

    def merge_low_star_yellow_family_imports(family_imports):
        existing_by_key = {
            sanitize_id(family.get("family_key")): family
            for family in family_imports
            if family.get("family_key")
        }
        low_star_by_family = {}
        for monster in load_swarfarm_monster_records():
            if not is_yellow_star_player_template(monster):
                continue
            family_id = int(monster.get("family_id") or 0)
            if family_id <= 0:
                continue
            natural_stars = int(monster.get("natural_stars") or 0)
            if natural_stars > 2:
                continue
            family_key = sanitize_id(str(monster.get("name") or f"family_{family_id}"))
            family = low_star_by_family.setdefault(family_id, {
                "family_id": family_id,
                "family_key": family_key,
                "family_name_en": str(monster.get("name") or family_key),
                "elements": {},
            })
            family["elements"][monster.get("element")] = final_awakened_monster(monster)

        for family_id, family in low_star_by_family.items():
            family_key = sanitize_id(family.get("family_key"))
            if family_key in MANUAL_PLAYER_FAMILY_KEYS:
                continue
            existing = existing_by_key.get(family_key)
            if existing:
                existing.setdefault("elements", {}).update(family.get("elements", {}))
                continue
            family_imports.append(family)
            existing_by_key[family_key] = family
        return family_imports

    def sanitize_id(value):
        value = re.sub(r"[^a-z0-9_]+", "_", str(value or "").lower())
        value = re.sub(r"_+", "_", value).strip("_")
        return value or "unknown"

    def element_key_from_model_element(element):
        return {
            "Water": "water",
            "Fire": "fire",
            "Wind": "wind",
            "Light": "light",
            "Dark": "dark",
        }.get(element, "water")

    def element_zh_from_model_element(element):
        return {
            "Water": "水",
            "Fire": "火",
            "Wind": "风",
            "Light": "光",
            "Dark": "暗",
        }.get(element, "")

    def model_element_from_swarfarm(element):
        return "Wind" if element == "Wind" else element

    def profession_from_archetype(archetype):
        if archetype == "Attack":
            return "Attack"
        if archetype in {"Defense", "HP"}:
            return "Defense"
        return "Support"

    def quality_from_natural_stars(stars, element):
        natural_stars = int(stars or 3)
        if element in {"Light", "Dark"}:
            return {
                1: "SR",
                2: "SR",
                3: "SSR",
                4: "UR",
                5: "LE",
            }.get(natural_stars, "SR")

        return {
            1: "R",
            2: "R",
            3: "SR",
            4: "SSR",
            5: "UR",
        }.get(natural_stars, "R")

    def quality_to_natural_stars(quality):
        return {
            "N": 1,
            "R": 2,
            "SR": 3,
            "SSR": 4,
            "UR": 5,
            "LE": 5,
        }.get(str(quality or "").upper(), 3)

    def remap_birth_quality(quality, element):
        return quality_from_natural_stars(quality_to_natural_stars(quality), element)

    def imported_quality_from_natural_stars(stars):
        return {
            1: "N",
            2: "R",
            3: "SR",
            4: "SSR",
            5: "UR",
        }.get(int(stars or 3), "SR")

    def auto_effects_for(element, profession, slot):
        if slot == 1:
            if profession == "Attack":
                return "effect_vulnerable_20"
            if profession == "Defense":
                return "effect_atk_down_30"
            return "effect_gauge_down_15"
        if slot == 2:
            if profession == "Attack":
                return "effect_spd_down_30,effect_gauge_down_20"
            if profession == "Defense":
                return "effect_guard_15,self:effect_shield_wall_30"
            return "effect_cleanse_1,effect_gauge_up_20"
        element_effects = {
            "Water": "effect_spd_down_30,effect_stun_1",
            "Fire": "effect_poison_10,effect_atk_down_30",
            "Wind": "effect_gauge_down_30,effect_spd_down_30",
            "Light": "effect_immunity_2,effect_atk_up_30",
            "Dark": "effect_buff_block_2,effect_vulnerable_20",
        }
        if profession == "Support":
            return "effect_cleanse_1,effect_immunity_2"
        if profession == "Defense":
            return "effect_shield_wall_30,effect_atk_down_30"
        return element_effects.get(element, "effect_vulnerable_20")

    swarfarm_skill_by_id = load_swarfarm_skill_records()
    swarfarm_monster_by_id = {
        int(row.get("id")): row
        for row in load_swarfarm_monster_records()
        if row.get("id") is not None
    }
    swarfarm_obtainable_monster_by_element_name = {
        (str(row.get("element") or ""), str(row.get("name") or "")): row
        for row in load_swarfarm_monster_records()
        if row.get("obtainable")
    }
    swarfarm_monster_rows = load_swarfarm_monster_records()

    def final_awakened_monster(monster):
        current = monster or {}
        seen = set()
        while current:
            current_id = int(current.get("id") or 0)
            if current_id in seen:
                break
            seen.add(current_id)
            awakened_id = int(current.get("awakens_to") or 0)
            awakened = swarfarm_monster_by_id.get(awakened_id)
            if not awakened:
                break
            current = awakened
        return current or monster or {}

    def unawakened_monster(monster):
        current = monster or {}
        seen = set()
        while current:
            current_id = int(current.get("id") or 0)
            if current_id in seen:
                break
            seen.add(current_id)
            previous_id = int(current.get("awakens_from") or 0)
            previous = swarfarm_monster_by_id.get(previous_id)
            if not previous:
                break
            current = previous
        return current or monster or {}

    def original_stat_pair_for_monster(monster, fallback_hp, fallback_atk, fallback_spd):
        base_monster = unawakened_monster(monster)
        final_monster = final_awakened_monster(monster)
        return (
            max(1, round(base_monster.get("base_hp") or fallback_hp or 1)),
            max(1, round(base_monster.get("base_attack") or fallback_atk or 1)),
            max(1, round(base_monster.get("speed") or fallback_spd or 100)),
            max(1, round(final_monster.get("max_lvl_hp") or base_monster.get("max_lvl_hp") or fallback_hp or 1)),
            max(1, round(final_monster.get("max_lvl_attack") or base_monster.get("max_lvl_attack") or fallback_atk or 1)),
            max(1, round(final_monster.get("speed") or base_monster.get("speed") or fallback_spd or 100)),
        )

    def original_defense_pair_for_monster(monster, fallback_base_def, fallback_max_def):
        base_monster = unawakened_monster(monster)
        final_monster = final_awakened_monster(monster)
        return (
            max(1, round(base_monster.get("base_defense") or fallback_base_def or 1)),
            max(1, round(final_monster.get("max_lvl_defense") or base_monster.get("max_lvl_defense") or fallback_max_def or fallback_base_def or 1)),
        )

    def monster_from_family_element_slug(family_key, model_element):
        slug_family = str(family_key or "").replace("_", "-")
        slug_part = f"-{slug_family}-"
        candidates = [
            monster for monster in swarfarm_monster_rows
            if monster.get("element") == model_element and slug_part in str(monster.get("bestiary_slug") or "")
        ]
        if not candidates:
            return None
        terminals = [monster for monster in candidates if not monster.get("awakens_to")]
        return max(terminals or candidates, key=lambda item: int(item.get("awaken_level") or 0))

    def original_defense_pair_for_model(model_id, family_key, model_element, fallback_base_def, fallback_max_def):
        monster = swarfarm_monster_by_family_element.get((family_key, model_element))
        if monster:
            return original_defense_pair_for_monster(monster, fallback_base_def, fallback_max_def)
        slug_monster = monster_from_family_element_slug(family_key, model_element)
        if slug_monster:
            return original_defense_pair_for_monster(slug_monster, fallback_base_def, fallback_max_def)
        archived = ORIGINAL_DEFENSE_ARCHIVE.get(model_id)
        if archived:
            return archived
        return fallback_base_def, fallback_max_def

    def raw_final_skill_ids(monster):
        final_monster = final_awakened_monster(monster)
        return [int(item) for item in (final_monster or {}).get("skills", []) if item]

    def select_original_regular_skill_records(monster):
        selected_by_slot = {}
        for raw_skill_id in raw_final_skill_ids(monster):
            skill_record = swarfarm_skill_by_id.get(raw_skill_id)
            if not skill_record:
                continue
            slot = int(skill_record.get("slot") or 0)
            if slot <= 0 or slot > 3 or slot in selected_by_slot:
                continue
            selected_by_slot[slot] = skill_record
            if len(selected_by_slot) >= 3:
                break
        return [selected_by_slot.get(slot) for slot in range(1, 4) if selected_by_slot.get(slot)]

    def add_original_final_form_reference(character_model_id, family_key, element_key, monster, comment):
        final_monster = final_awakened_monster(monster)
        selected_records = select_original_regular_skill_records(monster)
        selected_by_slot = {int(record.get("slot") or 0): record for record in selected_records if record}
        for slot in range(1, 4):
            skill_record = selected_by_slot.get(slot)
            if not skill_record:
                continue
            sheets["OriginalFinalFormReference"].append([
                character_model_id,
                family_key,
                element_key,
                int(final_monster.get("id") or 0),
                final_monster.get("name") or "",
                final_monster.get("bestiary_slug") or "",
                slot,
                int(skill_record.get("id") or 0),
                skill_record.get("name") or "",
                skill_record.get("multiplier_formula") or "",
                "" if skill_record.get("cooltime") is None else int(skill_record.get("cooltime") or 0),
                int(skill_record.get("max_level") or 0),
                "|".join(str(item) for item in (skill_record.get("level_progress_description") or [])),
                skill_record.get("description") or "",
                comment,
            ])

    def build_auto_imported_skill_rows(family, sw_element, monster):
        family_key = sanitize_id(family.get("family_key"))
        family_zh = family_display_name_zh(family)
        selected_records = select_original_regular_skill_records(monster)
        while len(selected_records) < 3:
            selected_records.append(None)

        rows = []
        for index, skill_record in enumerate(selected_records[:3], start=1):
            base_id = f"skill_sw_auto_{element_key_from_model_element(sw_element)}_{family_key}_{index}"
            if not skill_record:
                power = 3.6 if index == 1 else 4.2
                cooldown = 0 if index == 1 else index + 1
                skill_type = "Damage"
                target_type = "SingleEnemy" if index < 3 else "AllEnemy"
                labels = []
                effect_ids = auto_effects_for(sw_element, profession_from_archetype(monster.get("archetype")), index)
                name = build_evocative_skill_name(base_id, "", family_zh, index, "Active", skill_type, target_type, effect_ids, labels)
                desc = build_auto_skill_desc(skill_type, target_type, power, cooldown, labels)
                desc = prepend_skill_action_intro(desc, skill_action_sentence(base_id, name, family_zh, "Active", skill_type, target_type, effect_ids, "", labels))
                rows.append([base_id, name, desc, "Advanced", "Active", skill_type, target_type, power, 0, cooldown, 0, "None", 100, effect_ids, f"icon_{base_id}", f"fx_{base_id}", "true", "原作导入技能", "", ""])
                continue

            effect_ids = []
            labels = []
            conditional_effect_params = {}
            for effect_row in skill_record.get("effects") or []:
                tokens, effect_labels = map_original_effect(effect_row, skill_record)
                effect_ids.extend(tokens)
                labels.extend(effect_labels)
                condition = effect_condition_from_note(effect_row.get("note"))
                if condition:
                    for token in tokens:
                        _, effect_id, _ = split_effect_token(token)
                        if effect_id:
                            conditional_effect_params[f"effect_condition_{effect_id}"] = condition
            effect_ids, labels = ensure_original_core_effect_tokens(effect_ids, labels, skill_record)

            has_damage = int(skill_record.get("hits") or 0) > 0 or parse_attack_power_from_formula(skill_record) > 0
            effect_names = [str((item.get("effect") or {}).get("name") or "").lower() for item in skill_record.get("effects") or []]
            has_heal = any(name in {"heal", "recovery", "self-heal"} for name in effect_names)
            has_enemy_debuff = any(token.split(":", 1)[-1].split("@", 1)[0] in {
                "effect_stun_1", "effect_skill_block_1", "effect_heal_block_1", "effect_buff_block_2",
                "effect_atk_down_30", "effect_spd_down_30", "effect_def_down_35", "effect_vulnerable_20", "effect_glancing_1", "effect_poison_10",
                "effect_gauge_down_10", "effect_gauge_down_15", "effect_gauge_down_20", "effect_gauge_down_25",
                "effect_gauge_down_30", "effect_gauge_down_50", "effect_gauge_down_75",
            } for token in effect_ids)
            has_ally_effect = any(token.startswith("self:") or token.split(":", 1)[-1].split("@", 1)[0] in {
                "effect_atk_up_30", "effect_spd_up_30", "effect_shield_wall_30", "effect_guard_15", "effect_endure_1", "effect_shield_20",
                "effect_regen_10", "effect_cleanse_1", "effect_gauge_up_10", "effect_gauge_up_15",
                "effect_gauge_up_20", "effect_gauge_up_25", "effect_gauge_up_30", "effect_gauge_up_35",
                "effect_gauge_up_50", "effect_gauge_up_100",
                "effect_immunity_2", "effect_invincible_1", "effect_reduce_cooldown_1", "effect_team_up_1",
            } for token in effect_ids)

            if skill_record.get("passive"):
                skill_category = "Passive"
                skill_type, power, flat_value = infer_auto_passive_skill_type(skill_record, effect_names, has_heal)
                target_type = "Self"
                cooldown = 0
                release_chance = 0
                effect_ids = ""
                labels = []
                if base_id == "skill_sw_auto_dark_mage_3":
                    skill_type = "PassiveSwDarkMagePain"
                    power = 0.04
                    flat_value = 0
                    labels = ["减速", "禁疗", "偏斜", "禁强"]
                elif base_id == "skill_sw_auto_light_mermaid_3":
                    skill_type = "PassiveSwLightMermaidMists"
                    power = 0.15
                    flat_value = 20
                    labels = ["减伤", "治疗"]
                elif base_id == "skill_sw_auto_light_unicorn_3":
                    skill_type = "PassiveSwLightUnicornDazzle"
                    power = 0.15
                    flat_value = 15
                    labels = ["偏斜", "防暴击"]
            else:
                skill_category = "Active"
                if has_damage:
                    skill_type = "Damage"
                    target_type = "AllEnemy" if skill_record.get("aoe") else "SingleEnemy"
                    power = parse_attack_power_from_formula(skill_record)
                elif has_heal:
                    skill_type = "Heal"
                    target_type = "AllAlly" if skill_record.get("aoe") else ("Self" if all(token.startswith("self:") for token in effect_ids) else "LowestHpAlly")
                    power = 0.18
                elif has_enemy_debuff:
                    skill_type = "Debuff"
                    target_type = "AllEnemy" if skill_record.get("aoe") else "SingleEnemy"
                    power = 0
                elif has_ally_effect:
                    skill_type = "Buff"
                    target_type = "AllAlly" if skill_record.get("aoe") else "Self"
                    power = 0
                else:
                    skill_type = "Effect"
                    target_type = "Self"
                    power = 0
                if index == 1 and skill_type != "Damage":
                    skill_type = "Damage"
                    target_type = "SingleEnemy"
                    power = parse_attack_power_from_formula(skill_record) or 3.60
                cooldown = original_final_cooldown(skill_record)
                release_chance = 100

            if not effect_ids and skill_category == "Active" and index > 1:
                effect_ids = auto_effects_for(sw_element, profession_from_archetype(monster.get("archetype")), index)
                labels = []
            if not effect_ids and skill_category == "Active" and index == 1 and skill_type == "Damage":
                effect_ids = auto_effects_for(sw_element, profession_from_archetype(monster.get("archetype")), index)
                labels = []
            if not effect_ids and skill_category == "Active" and skill_type == "Effect" and target_type == "Self":
                effect_ids = "self:effect_shield_wall_30"
                labels = []

            if skill_category == "Active":
                effect_ids, labels = normalize_effect_tokens_for_skill(effect_ids, skill_type, target_type)

            name = build_evocative_skill_name(
                base_id,
                translate_skill_name_zh(original_skill_display_name(skill_record, "")),
                family_zh,
                index,
                skill_category,
                skill_type,
                target_type,
                ",".join(effect_ids) if isinstance(effect_ids, list) else effect_ids,
                labels,
            )
            desc = build_auto_skill_desc(skill_type, target_type, power, cooldown, labels)
            mechanics, mechanic_params = infer_mechanics_from_original(skill_record)
            formula_mechanics, formula_params = original_formula_mechanic_params(skill_record)
            mechanic_items = [item for item in str(mechanics or "").split(",") if item]
            for mechanic in formula_mechanics:
                if mechanic not in mechanic_items:
                    mechanic_items.append(mechanic)
            mechanics = ",".join(mechanic_items)
            mechanic_params = merge_mechanic_params_prefer_existing(mechanic_params, format_mechanic_params(formula_params))
            if effect_ids and "附加" not in desc and ("攻击单个敌人" in desc or "影响自身" in desc):
                desc = append_effect_labels_to_auto_desc(desc, ",".join(effect_ids) if isinstance(effect_ids, list) else effect_ids)
            desc = prepend_skill_action_intro(
                desc,
                skill_action_sentence(
                    base_id,
                    name,
                    family_zh,
                    skill_category,
                    skill_type,
                    target_type,
                    ",".join(effect_ids) if isinstance(effect_ids, list) else effect_ids,
                    mechanics,
                    labels,
                ),
            )
            desc_conditions = infer_effect_conditions_from_desc(skill_record.get("description"), ",".join(effect_ids) if isinstance(effect_ids, list) else effect_ids)
            if desc_conditions:
                conditional_effect_params.update(desc_conditions)
            if conditional_effect_params:
                mechanic_items = [item for item in str(mechanics or "").split(",") if item]
                if "ConditionalEffect" not in mechanic_items:
                    mechanic_items.append("ConditionalEffect")
                mechanics = ",".join(mechanic_items)
                mechanic_params = ";".join(item for item in [mechanic_params, format_mechanic_params(conditional_effect_params)] if item)
            mechanics, mechanic_params = filter_active_damage_mechanics(skill_category, skill_type, mechanics, mechanic_params)
            mechanic_params = prune_orphan_effect_mechanic_params(
                ",".join(effect_ids) if isinstance(effect_ids, list) else effect_ids,
                mechanic_params,
            )
            mechanic_params = prune_orphan_damage_mechanic_params(skill_type, mechanics, mechanic_params)
            rows.append([
                base_id,
                name,
                desc,
                "Advanced",
                skill_category,
                skill_type,
                target_type,
                power,
                flat_value if skill_category == "Passive" else 0,
                cooldown,
                0,
                "None",
                release_chance,
                ",".join(effect_ids) if isinstance(effect_ids, list) else effect_ids,
                f"icon_{base_id}",
                f"fx_{base_id}",
                "true",
                "原作导入技能",
                mechanics,
                mechanic_params,
            ])
        return rows

    def auto_imported_skill_ids_for(family_key, element_key):
        base_id = f"skill_sw_auto_{element_key}_{sanitize_id(family_key)}"
        return [f"{base_id}_{index}" for index in range(1, 4)]

    def has_complete_original_skill_set(family_key, sw_element, monster):
        return len(select_original_regular_skill_records(monster)) >= 3

    def add_auto_imported_skills(family_imports):
        for family in family_imports:
            for sw_element, monster in family.get("elements", {}).items():
                skills.extend(build_auto_imported_skill_rows(family, sw_element, monster))

    auto_family_imports = load_swarfarm_family_imports()
    swarfarm_monster_by_family_element = {}
    for family in auto_family_imports:
        family_key = sanitize_id(family.get("family_key"))
        for sw_element, monster in (family.get("elements") or {}).items():
            swarfarm_monster_by_family_element[(family_key, model_element_from_swarfarm(sw_element))] = monster
    manual_family_skill_imports = load_manual_family_skill_imports()
    skill_family_imports = manual_family_skill_imports + auto_family_imports
    complete_auto_skill_keys = {
        (sanitize_id(family.get("family_key")), sw_element)
        for family in skill_family_imports
        for sw_element, monster in (family.get("elements") or {}).items()
        if has_complete_original_skill_set(family.get("family_key"), sw_element, monster)
    }
    add_auto_imported_skills(skill_family_imports)
    skills = [row for row in skills if row[0].startswith("skill_sw_")]

    for row in skills:
        if row[4] == "Active" and row[13]:
            normalized_effects, _ = normalize_effect_tokens_for_skill(
                [item.strip() for item in str(row[13]).split(",") if item.strip()],
                row[5],
                row[6],
            )
            row[13] = ",".join(normalized_effects)
        skill_type = row[5]
        original_power = row[7]
        power_source = infer_power_source(skill_type, original_power)
        if skill_type == "Damage":
            row[7] = scale_skill_damage_power(scale_attack_power(row[7]))
        elif skill_type == "Heal" and power_source == "Attack":
            row[7] = scale_attack_power(row[7])
        elif skill_type == "PassiveAssistAttack":
            row[7] = scale_skill_damage_power(scale_attack_power(row[7]))
        heal_power_anchor = row[7] if skill_type == "Heal" else None
        mechanics = row[18] if len(row) > 18 else ""
        mechanic_params = row[19] if len(row) > 19 else ""
        row_effect_ids_for_ev = skill_effect_ids_in_order(row[13])
        if row[4] == "Active" and row_effect_ids_for_ev:
            lasting_ids = [effect_id for effect_id in row_effect_ids_for_ev if effect_id in lasting_effect_ids]
            if lasting_ids and int(row[10] or 0) <= 0:
                duration_match = re.search(r"(\d+)\s*回合", str(row[2] or ""))
                if duration_match:
                    row[10] = max(1, int(duration_match.group(1)))
                else:
                    row[10] = max(1, max(skill_effect_duration_by_id.get(effect_id, 1) for effect_id in lasting_ids))
        power_level1, power_level2_mid, power_level3, power_level4 = calculate_skill_ev_power_levels(
            row[0],
            skill_type,
            row[6],
            power_source,
            row[13],
            mechanics,
            mechanic_params,
            row[7],
            row[9],
            row[10],
            skill_effect_duration_by_id,
            lasting_effect_ids,
        )
        row[7] = power_level4
        if power_source == "Effect":
            row[7] = original_power
            power_level1 = power_level2_mid = power_level3 = power_level4 = original_power
        cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2 = build_cooldown_level_values(row[0], row[4], row[9])

        upper = row[0].upper()
        override = MANUAL_IMPORTED_SKILL_OVERRIDES.get(row[0], {})
        if override:
            if "skill_category" in override:
                row[4] = override["skill_category"]
            if "skill_type" in override:
                row[5] = override["skill_type"]
                skill_type = row[5]
            if "target_type" in override:
                row[6] = override["target_type"]
            if "power" in override:
                row[7] = override["power"]
            if "desc" in override:
                row[2] = override["desc"]
            if "effect_ids" in override:
                row[13] = override["effect_ids"]
            if "replace_mechanics" in override:
                while len(row) <= 18:
                    row.append("")
                row[18] = override["replace_mechanics"]
            if "replace_params" in override:
                while len(row) <= 19:
                    row.append("")
                row[19] = override["replace_params"]
            if "mechanics" in override:
                existing = [item for item in str(row[18] if len(row) > 18 else "").split(",") if item]
                for item in str(override["mechanics"] or "").split(","):
                    item = item.strip()
                    if item and item not in existing:
                        existing.append(item)
                while len(row) <= 18:
                    row.append("")
                row[18] = ",".join(existing)
            if "params" in override:
                while len(row) <= 19:
                    row.append("")
                row[19] = merge_mechanic_params_prefer_existing(row[19], override["params"])
        desc = row[2]
        text_rows.append([f"TXT_{upper}_NAME", row[1], row[1], "技能名称"])
        comment = row[17]
        mechanics = row[18] if len(row) > 18 else ""
        mechanic_params = row[19] if len(row) > 19 else ""
        row[13] = apply_desc_chance_to_effect_tokens(desc, row[13])
        row_effect_ids = skill_effect_ids_in_order(row[13])
        if row[4] == "Active" and row_effect_ids:
            lasting_ids = [effect_id for effect_id in row_effect_ids if effect_id in lasting_effect_ids]
            if lasting_ids and int(row[10] or 0) <= 0:
                duration_match = re.search(r"(\d+)\s*回合", str(desc or ""))
                if duration_match:
                    row[10] = max(1, int(duration_match.group(1)))
                else:
                    row[10] = max(1, max(skill_effect_duration_by_id.get(effect_id, 1) for effect_id in lasting_ids))
        inferred_mechanics, inferred_params = infer_mechanics_from_text(desc)
        mechanics = ",".join(dict.fromkeys([item for item in str(mechanics or "").split(",") + str(inferred_mechanics or "").split(",") if item]))
        if override and "replace_mechanics" in override:
            mechanics = override["replace_mechanics"]
        effect_conditions = infer_effect_conditions_from_desc(desc, row[13])
        if effect_conditions:
            mechanic_items = [item for item in str(mechanics or "").split(",") if item]
            if "ConditionalEffect" not in mechanic_items:
                mechanic_items.append("ConditionalEffect")
            mechanics = ",".join(mechanic_items)
        mechanic_params = merge_mechanic_params_prefer_existing(mechanic_params, inferred_params, format_mechanic_params(effect_conditions))
        if override and "replace_params" in override:
            mechanic_params = override["replace_params"]
        mechanics, mechanic_params = filter_active_damage_mechanics(row[4], row[5], mechanics, mechanic_params)
        if row[5] == "Damage" and "LifestealDamage" in [item for item in str(mechanics or "").split(",") if item]:
            row[13] = remove_effect_token(row[13], "effect_regen_10")
        desc, mechanic_params = parameterize_skill_description(desc, mechanic_params)
        params = parse_mechanic_params(mechanic_params)
        if row[5] == "PassiveSwWindVagabondWave":
            mechanics = "SelfMaxHpDamage"
            params["assist_power"] = "0.82"
            params["assist_hits"] = "2"
            params.pop("self_max_hp", None)
            params["self_max_hp_level1"] = f"{SELF_MAX_HP_DAMAGE_RATIO_2:g}"
            params["self_max_hp_unlock_level"] = "1"
            params["assist_hits_unlock_level"] = "2"
            params["atk_down_chance"] = "0.70"
            params["atk_down_unlock_level"] = "3"
            power_level1 = power_level2_mid = power_level3 = power_level4 = 0.82
        elif row[5] == "PassiveSwWindVagabondGale":
            mechanics = "SelfMaxHpDamage"
            params["assist_power"] = "0.88"
            params.pop("self_max_hp", None)
            params["self_max_hp_level1"] = f"{SELF_MAX_HP_DAMAGE_RATIO_4:g}"
            params["self_max_hp_unlock_level"] = "1"
            params["gauge_zero_unlock_level"] = "2"
            params["taunt_unlock_level"] = "3"
            power_level1 = power_level2_mid = power_level3 = power_level4 = 0.88
        elif row[5] == "PassiveLivingArmorLava":
            mechanics = "IgnoreDamageReduction"
            params["max_hp_to_hp_level1"] = "0.10"
            params["max_hp_to_hp_level2"] = "0.20"
            params["max_hp_to_hp_level3"] = "0.30"
            params["max_hp_to_hp_level4"] = "0.40"
            power_level1 = power_level2_mid = power_level3 = power_level4 = 0
        elif row[5] == "PassiveSwVerdehile":
            power_level1, power_level2_mid, power_level3, power_level4 = 0.12, 0.15, 0.18, 0.20
        elif row[5] == "PassiveSwArdella":
            power_level1, power_level2_mid, power_level3, power_level4 = 0.15, 0.25, 0.25, 0.25
        if row[0] == "skill_sw_water_magical_archer_1":
            params["debuff_bonus"] = "0.15"
        params = apply_global_skill_level_decomposition(
            row[0],
            row[4],
            row[5],
            row[13],
            mechanics,
            params,
            (cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2),
        )
        params = move_active_final_level_logic_off_cooldown(
            row[0],
            row[4],
            params,
            (cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2),
        )
        params = parse_mechanic_params(prune_orphan_effect_mechanic_params(row[13], format_mechanic_params(params)))
        params = parse_mechanic_params(prune_orphan_damage_mechanic_params(row[5], mechanics, format_mechanic_params(params)))
        power_level1, power_level2_mid, power_level3, power_level4 = suppress_power_growth_on_logic_levels(
            row[0],
            row[4],
            (power_level1, power_level2_mid, power_level3, power_level4),
            params,
            (cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2),
        )
        if row[0] in SPECIAL_SKILL_POWER_LEVEL_OVERRIDES:
            power_level1, power_level2_mid, power_level3, power_level4 = SPECIAL_SKILL_POWER_LEVEL_OVERRIDES[row[0]]
        if row[0] in R_ATTACK_CORE_DAMAGE_POWER_LOCK_SKILLS:
            power_level1 = power_level2_mid = power_level3 = power_level4
        if row[5] == "Heal" and row[0] in {
            "skill_sw_auto_fire_harpu_3",
            "skill_sw_auto_water_garuda_3",
            "skill_sw_howl_2",
            "skill_sw_howl_3",
            "skill_sw_auto_fire_howl_2",
            "skill_sw_auto_wind_howl_2",
            "skill_sw_auto_wind_warbear_2",
        }:
            power_level1 = power_level2_mid = power_level3 = power_level4
        if row[5] == "PassiveSwVerdehile":
            power_level1, power_level2_mid, power_level3, power_level4 = 0.12, 0.15, 0.18, 0.20
        if row[5] == "PassiveSwArdella":
            power_level1, power_level2_mid, power_level3, power_level4 = 0.15, 0.25, 0.25, 0.25
        (
            (power_level1, power_level2_mid, power_level3, power_level4),
            (cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2),
            params,
        ) = compact_skill_levels_to_display_max(
            row[0],
            (power_level1, power_level2_mid, power_level3, power_level4),
            (cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2),
            params)
        if row[5] == "PassiveSwVerdehile":
            power_level1, power_level2_mid, power_level3 = 0.12, 0.15, 0.18
            params["desc_param_1"] = "12%"
            params["desc_param_1_level2"] = "15%"
            params["desc_param_1_level3"] = "18%"
            params.pop("desc_param_1_level4", None)
        if row[5] == "PassiveSwArdella":
            power_level1, power_level2_mid, power_level3 = 0.15, 0.20, 0.25
        if row[5] == "PassiveSwDarkMagePain":
            power_level1, power_level2_mid, power_level3, power_level4 = 0.02, 0.03, 0.04, 0.04
        if row[5] == "PassiveSwLightMermaidMists":
            power_level1, power_level2_mid, power_level3, power_level4 = 0.10, 0.12, 0.15, 0.15
        if row[5] == "PassiveSwLightUnicornDazzle":
            power_level1, power_level2_mid, power_level3, power_level4 = 0.08, 0.12, 0.15, 0.15
        if row[5] == "Heal" and heal_power_anchor is not None and row[0] not in SPECIAL_SKILL_POWER_LEVEL_OVERRIDES:
            heal_levels = [power_level1, power_level2_mid, power_level3, power_level4]
            final_index = max(0, min(skill_display_max_level(row[0]) - 1, len(heal_levels) - 1))
            cooldown_levels = [cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2]
            anchor_index = final_index
            if (
                row[4] == "Active"
                and final_index > 0
                and cooldown_levels[final_index - 1] > cooldown_levels[final_index]
            ):
                anchor_index = final_index - 1

            anchor_value = round(float(heal_power_anchor or 0), 4)
            logic_levels = skill_non_power_growth_levels(row[0], row[4], params, cooldown_levels)
            if any(2 <= level <= anchor_index + 1 for level in logic_levels):
                anchor_index = 0

            heal_levels[anchor_index] = anchor_value
            for index in range(anchor_index + 1, len(heal_levels)):
                heal_levels[index] = anchor_value
            power_level1, power_level2_mid, power_level3, power_level4 = heal_levels
        power_level1, power_level2_mid, power_level3, power_level4 = ensure_final_power_growth_if_needed(
            row[0],
            row[4],
            row[5],
            (power_level1, power_level2_mid, power_level3, power_level4),
            params,
            (cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2),
        )
        max_skill_level = skill_display_max_level(row[0])
        row[7] = [power_level1, power_level2_mid, power_level3, power_level4][max_skill_level - 1]
        mechanic_params = format_mechanic_params(params)
        if row[4] == "Active" and row[5] == "Effect" and row[6] == "Self" and not str(row[13] or "").strip():
            row[13] = "self:effect_shield_wall_30"
            desc = append_effect_labels_to_auto_desc(desc, row[13])
            mechanic_params = "effect_chance_level_effect_shield_wall_30=1:60,2:100"
        mechanic_items_for_effects = [item.strip() for item in str(mechanics or "").split(",") if item.strip()]
        if row[4] == "Active" and "CounterState" in mechanic_items_for_effects and "effect_counter_state" not in skill_effect_ids_in_order(row[13]):
            row[13] = ",".join([item for item in [row[13], "self:effect_counter_state"] if str(item or "").strip()])
            desc = append_effect_labels_to_auto_desc(desc, row[13])
        skill_family_key, skill_family_zh, skill_owner_profession, skill_owner_element = skill_owner_profile(row[0])
        skill_slot_match = re.search(r"_([123])$", str(row[0] or ""))
        skill_slot_index = int(skill_slot_match.group(1)) if skill_slot_match else 1
        row[1] = build_evocative_skill_name(
            row[0],
            row[1],
            skill_family_zh,
            skill_slot_index,
            row[4],
            row[5],
            row[6],
            row[13],
            [],
        )
        desc = prepend_skill_action_intro(
            desc,
            skill_action_sentence(
                row[0],
                row[1],
                skill_family_zh,
                row[4],
                row[5],
                row[6],
                row[13],
                mechanics,
                [],
                skill_owner_profession,
                skill_owner_element,
            ),
        )
        text_rows.append([f"TXT_{upper}_DESC", desc, "", "技能描述"])
        acquire_type = "Exclusive" if comment == "出生必带技能" else "BossOnly" if comment == "首领机制技能" else "Common"
        tags = infer_skill_tags(row)
        vfx_motion, vfx_theme, vfx_impact = infer_skill_vfx_tags(row, desc)
        exclusive_group = infer_exclusive_group(row[0])
        sheets["Skill"].append([row[0], f"TXT_{upper}_NAME", f"TXT_{upper}_DESC", *row[3:17], tags, exclusive_group, acquire_type, power_source, power_level1, power_level2_mid, power_level3, cooldown_level1, cooldown_level2_mid, cooldown_level3, mechanics, mechanic_params, vfx_motion, vfx_theme, vfx_impact, comment])

    skill_rows_by_id = {row[0]: row for row in sheets["Skill"][1:]}

    inscription_stats = ["HpPercent", "AtkPercent", "SpdFlat", "CritRate", "CritDamage", "Accuracy", "Resistance"]
    inscription_stat_names = {
        "HpPercent": "生命",
        "AtkPercent": "攻击",
        "SpdFlat": "速度",
        "CritRate": "暴击",
        "CritDamage": "精通",
        "Accuracy": "命中",
        "Resistance": "抵抗",
    }
    inscription_qualities = [
        ("GREEN", "绿装", 0, 20),
        ("BLUE", "蓝装", 1, 70),
        ("PURPLE", "紫装", 2, 180),
        ("ORANGE", "橙装", 3, 500),
    ]
    equipment_quality_level_offsets = {
        "GREEN": 0,
        "BLUE": 3,
        "PURPLE": 5,
        "ORANGE": 7,
    }
    rune_slots = [
        ("Weapon", 1, "武器"),
        ("Top", 2, "上衣"),
        ("Bottom", 3, "裤子"),
        ("Shoes", 4, "鞋子"),
        ("Hands", 5, "手部"),
        ("Accessory", 6, "装饰"),
    ]
    slot_name_by_type = {slot_id: slot_name for slot_id, _, slot_name in rune_slots}
    text_rows.extend([
        ["TXT_INSCRIPTION_AFFIX_COUNT_0", "基础装备", "", "装备属性数量"],
        ["TXT_INSCRIPTION_AFFIX_COUNT_1", "1条附加属性", "", "装备属性数量"],
        ["TXT_INSCRIPTION_AFFIX_COUNT_2", "2条附加属性", "", "装备属性数量"],
        ["TXT_INSCRIPTION_AFFIX_COUNT_3", "3条附加属性", "", "装备属性数量"],
        ["TXT_INSCRIPTION_OVERWRITE_BUTTON", "覆盖", "", "装备覆盖按钮"],
        ["TXT_INSCRIPTION_OVERWRITE_CONFIRM_TITLE", "确认覆盖", "", "装备覆盖确认标题"],
        ["TXT_INSCRIPTION_OVERWRITE_CONFIRM_MESSAGE", "更换后，当前装备不会回到背包内，而是直接消失。", "", "装备覆盖确认提示"],
        ["TXT_INSCRIPTION_OVERWRITE_SKIP_THIS_LOGIN", "本次登录不再提示", "", "装备覆盖确认复选框"],
        ["TXT_INSCRIPTION_OVERWRITE_CONFIRM_OK", "覆盖", "", "装备覆盖确认按钮"],
        ["TXT_INSCRIPTION_OVERWRITE_CONFIRM_CANCEL", "取消", "", "装备覆盖取消按钮"],
        ["TXT_INSCRIPTION_EQUIP_BUTTON", "装备", "", "装备穿戴按钮"],
        ["TXT_INSCRIPTION_EQUIP_SUCCESS", "装备已穿戴", "", "装备穿戴成功提示"],
        ["TXT_INSCRIPTION_REPLACE_SUCCESS", "装备已更换，原装备已消失", "", "装备更换成功提示"],
        ["TXT_INSCRIPTION_UPGRADE_BUTTON", "强化", "", "装备强化按钮"],
        ["TXT_INSCRIPTION_REPLACE_BUTTON", "更换", "", "装备更换按钮"],
        ["TXT_INSCRIPTION_UPGRADE_SUCCESS", "装备强化成功", "", "装备强化成功提示"],
        ["TXT_INVENTORY_ERROR_EMPTY_STATE", "玩家状态为空", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_EQUIPMENT_NOT_FOUND", "装备不存在", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_CHARACTER_NOT_FOUND", "角色不存在", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_NO_AVAILABLE_SLOT", "该角色没有可用装备栏位", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_SLOT_NOT_FOUND", "装备栏位不存在", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_SLOT_LOCKED", "装备栏位尚未解锁", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_TYPE_MISMATCH", "装备类型不匹配", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_UPGRADE_MAX", "装备已强化到上限", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_UPGRADE_DISABLED", "当前装备不能强化", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_GOLD_NOT_ENOUGH", "金币不足", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_DEPLOYED_CHARACTER_CANNOT_SELL", "上阵角色不能出售", "", "背包错误"],
        ["TXT_INVENTORY_ERROR_DEPLOYED_CHARACTER_CANNOT_RELEASE", "上阵角色不能放生", "", "背包错误"],
        ["TXT_TRAINING_ERROR_EMPTY_STATE", "玩家状态为空", "", "角色升级错误"],
        ["TXT_TRAINING_ERROR_CHARACTER_NOT_FOUND", "角色不存在", "", "角色升级错误"],
        ["TXT_TRAINING_ERROR_LEVEL_CAP", "已达等级上限", "", "角色升级错误"],
        ["TXT_TRAINING_ERROR_MISSING_COST", "缺少升级消耗", "", "角色升级错误"],
        ["TXT_TRAINING_ERROR_GOLD_NOT_ENOUGH", "金币不足", "", "角色升级错误"],
        ["TXT_TRAINING_ERROR_MATERIAL_NOT_ENOUGH", "升级材料不足", "", "角色升级错误"],
        ["TXT_TRAINING_ERROR_BREAKTHROUGH_EQUIPMENT_REQUIRED", "突破需要穿齐本阶段6件装备", "", "角色升级错误"],
        ["TXT_TRAINING_ERROR_ALREADY_LEVEL_ONE", "已经是1级", "", "角色升级错误"],
        ["TXT_TEAM_ERROR_CHARACTER_NOT_FOUND", "角色不存在", "", "队伍错误"],
        ["TXT_TEAM_ERROR_INVALID_SLOT", "上阵槽位不合法", "", "队伍错误"],
        ["TXT_TEAM_ERROR_INVALID_POSITION", "站位不合法", "", "队伍错误"],
        ["TXT_TEAM_ERROR_POSITION_OCCUPIED", "站位已被占用", "", "队伍错误"],
        ["TXT_TEAM_ERROR_NOT_DEPLOYED", "未上阵角色不能移动站位", "", "队伍错误"],
        ["TXT_TEAM_ERROR_DUPLICATE_SLOT", "上阵槽位重复", "", "队伍错误"],
        ["TXT_TEAM_ERROR_DUPLICATE_POSITION", "站位重复", "", "队伍错误"],
        ["TXT_TEAM_ERROR_EMPTY_STATE", "玩家状态为空", "", "队伍错误"],
        ["TXT_TEAM_ERROR_PRESET_NOT_FOUND", "队伍预设不存在", "", "队伍错误"],
        ["TXT_TEAM_ERROR_INVALID_CHARACTER", "队伍中存在无效角色", "", "队伍错误"],
        ["TXT_SAVE_ERROR_EMPTY_STATE", "玩家状态为空", "", "存档错误"],
        ["TXT_SAVE_ERROR_NOT_FOUND", "存档不存在", "", "存档错误"],
        ["TXT_SAVE_ERROR_PARSE_FAILED", "存档解析失败", "", "存档错误"],
        ["TXT_RECRUIT_ERROR_EMPTY_STATE", "玩家状态为空", "", "招募错误"],
        ["TXT_RECRUIT_ERROR_WISH_PROGRESS_NOT_ENOUGH", "心愿进度不足", "", "招募错误"],
        ["TXT_RECRUIT_ERROR_WISH_NOT_SELECTED", "未选择心愿角色", "", "招募错误"],
        ["TXT_RECRUIT_ERROR_CHARACTER_BAG_FULL", "角色背包空间不足", "", "招募错误"],
        ["TXT_RECRUIT_ERROR_DIAMOND_NOT_ENOUGH", "钻石不足", "", "招募错误"],
        ["TXT_FAMILY_PRESTIGE_ERROR_EMPTY_STATE", "玩家状态为空", "", "家族之力错误"],
        ["TXT_FAMILY_PRESTIGE_ERROR_FAMILY_NOT_FOUND", "家族不存在", "", "家族之力错误"],
        ["TXT_FAMILY_PRESTIGE_ERROR_LEVEL_CAP", "家族之力已满级", "", "家族之力错误"],
        ["TXT_FAMILY_PRESTIGE_ERROR_NOT_ENOUGH", "家族之力不足", "", "家族之力错误"],
        ["TXT_UI_CLOSE", "关闭", "", "通用关闭按钮"],
        ["TXT_BATTLE_FLOATING_BLOCK", "格挡", "Block", "战斗浮字：格挡触发"],
        ["TXT_UI_CHARACTER_SECTION_ENGRAVING", "铭文", "Engraving", "角色详情铭文占位分区标题"],
        ["TXT_UI_CHARACTER_ENGRAVING_PLACEHOLDER", "待开放", "Coming soon", "角色详情铭文占位格"],
        ["TXT_UI_STAT_MASTERY", "精通", "Mastery", "角色七围属性名"],
        ["TXT_UI_STAT_ELEMENT_ADVANTAGE", "克制效果", "Advantage", "装备属性名"],
        ["TXT_UI_MASTERY_TIP_DEFENSE", "当前精通：{0}。防御职业每1%精通提升0.5%格挡概率，当前格挡率为{1}；格挡触发后减免{2}直接伤害。", "Current Mastery: {0}. Defense units gain +0.5% block chance per 1% Mastery. Current block chance: {1}; blocking reduces direct damage by {2}.", "防御职业精通说明"],
        ["TXT_UI_MASTERY_TIP_SUPPORT", "当前精通：{0}。辅助职业每1%精通获得0.3%追击概率，当前追击率为{1}；每次行动最多触发1次追击。", "Current Mastery: {0}. Support units gain +0.3% chase chance per 1% Mastery. Current chase chance: {1}; chase can trigger at most once per action.", "辅助职业精通说明"],
        ["TXT_UI_MASTERY_TIP_ATTACK", "当前精通：{0}。攻击职业每1%精通提升0.5%暴击伤害，当前暴击伤害为{1}。", "Current Mastery: {0}. Attack units gain +0.5% critical damage per 1% Mastery. Current critical damage: {1}.", "攻击职业精通说明"],
        ["TXT_UI_MASTERY_TIP_ALLROUND", "当前精通：{0}。全能职业同时享受三类职业效果：当前格挡率为{1}，格挡减伤{2}；当前追击率为{3}；当前暴击伤害为{4}。", "Current Mastery: {0}. All-round units gain all three profession effects: block chance {1} with {2} damage reduction; chase chance {3}; critical damage {4}.", "全能职业精通说明"],
        ["TXT_UI_PROFESSION_DESC_DEFENSE", "格挡：默认30%概率触发，触发后减免50%直接伤害。提升精通可以获得额外的触发几率。", "Block: triggers at a base 30% chance and reduces direct damage by 50%. Increasing Mastery grants extra trigger chance.", "防御职业详情说明"],
        ["TXT_UI_PROFESSION_DESC_SUPPORT", "追击：默认10%概率额外行动1次，每次行动只能触发1次。提升精通可以获得额外的触发几率。", "Chase: has a base 10% chance to act one extra time and can trigger only once per action. Increasing Mastery grants extra trigger chance.", "辅助职业详情说明"],
        ["TXT_UI_PROFESSION_DESC_ATTACK", "暴击伤害：默认获得20%暴击伤害，提升暴击时的伤害倍率。提升精通可以获得额外的暴击伤害。", "Critical Damage: gains 20% critical damage by default, increasing the damage multiplier on critical hits. Increasing Mastery grants extra critical damage.", "攻击职业详情说明"],
        ["TXT_UI_PROFESSION_DESC_ALLROUND", "全能职业同时拥有格挡、追击和暴击伤害三类职业特色。", "All-round units have all three profession traits: Block, Chase, and Critical Damage.", "全能职业详情说明"],
    ])
    quality_order_for_inscription = {"GREEN": 1, "BLUE": 2, "PURPLE": 3, "ORANGE": 4}
    equipment_extra_stat_pool_by_profession = {
        "Defense": ["HpPercent", "Resistance", "CritDamage", "AtkPercent", "Accuracy", "CritRate", "SpdFlat"],
        "Attack": ["AtkPercent", "CritRate", "CritDamage", "HpPercent", "Accuracy", "Resistance", "SpdFlat"],
        "Support": ["HpPercent", "AtkPercent", "Accuracy", "Resistance", "CritDamage", "CritRate", "SpdFlat"],
    }
    rune_main_stat_names = {
        "HpPercent": "生命",
        "AtkPercent": "攻击",
        "SpdFlat": "速度",
        "CritRate": "暴击率",
        "CritDamage": "精通",
        "Accuracy": "效果命中",
        "Resistance": "效果抵抗",
        "ElementAdvantage": "克制效果",
    }
    book_ids_by_profession_quality_tier = {}

    equipment_professions = [
        ("Defense", "坦克", 0.70, 0.30),
        ("Attack", "攻击", 0.35, 0.65),
        ("Support", "辅助", 0.52, 0.48),
    ]
    equipment_tiers = [1] + list(range(10, 100, 10))
    equipment_base_budget_ratio = 0.90

    def equipment_stage_target_level(base_tier):
        return 10 if base_tier <= 1 else min(90, base_tier + 10)

    def equipment_stage_budget_points(base_tier):
        target_level = equipment_stage_target_level(base_tier)
        before_level = max(1, target_level - 1)
        stage_delta = level_growth_multiplier(target_level) - level_growth_multiplier(before_level)
        return LEVEL_ONE_TOTAL_ATTRIBUTE_POINTS * stage_delta

    def equipment_base_total_for_tier(base_tier):
        return equipment_stage_budget_points(base_tier) * equipment_base_budget_ratio / 6.0

    equipment_slot_hp_ratio_kind = {
        1: "Attack",
        2: "Hp",
        3: "Hp",
        4: "Balanced",
        5: "Attack",
        6: "Balanced",
    }
    equipment_base_distribution_cache = {}

    def equipment_profession_hp_ratio(profession_id):
        for item in equipment_professions:
            if item[0] == profession_id:
                return item[2]
        return 0.5

    def equipment_profession_base_totals(profession_id, base_tier):
        total = equipment_base_total_for_tier(base_tier)
        hp_point_value = hp_attribute_point_value_for_level(base_tier)
        hp_ratio = equipment_profession_hp_ratio(profession_id)
        per_slot_hp = int(round(total * hp_ratio * hp_point_value))
        per_slot_atk = int(round(total * (1.0 - hp_ratio)))
        return per_slot_hp * 6, per_slot_atk * 6

    def equipment_slot_hp_ratios(profession_id):
        base_hp_ratio = equipment_profession_hp_ratio(profession_id)
        attack_slot_hp_ratio = max(0.15, min(0.85, base_hp_ratio - 0.20))
        hp_slot_hp_ratio = max(0.15, min(0.85, base_hp_ratio + 0.20))
        return {
            "Attack": attack_slot_hp_ratio,
            "Balanced": base_hp_ratio,
            "Hp": hp_slot_hp_ratio,
        }

    def distribute_integer_delta(values, delta, preferred_indexes):
        if delta == 0:
            return values
        step = 1 if delta > 0 else -1
        remaining = abs(delta)
        groups = [list(preferred_indexes), list(range(len(values)))]
        for indexes in groups:
            if not indexes:
                continue
            cursor = 0
            idle = 0
            while remaining > 0 and idle < len(indexes):
                index = indexes[cursor % len(indexes)]
                if step > 0 or values[index] > 1:
                    values[index] += step
                    remaining -= 1
                    idle = 0
                else:
                    idle += 1
                cursor += 1
        return values

    def equipment_base_distribution(profession_id, base_tier):
        key = (profession_id, base_tier)
        if key in equipment_base_distribution_cache:
            return equipment_base_distribution_cache[key]
        total = equipment_base_total_for_tier(base_tier)
        hp_point_value = hp_attribute_point_value_for_level(base_tier)
        profession_hp_ratio = equipment_profession_hp_ratio(profession_id)
        target_hp_total, target_atk_total = equipment_profession_base_totals(profession_id, base_tier)
        ratios = equipment_slot_hp_ratios(profession_id)
        rows = []
        for slot_id, slot_number, _ in rune_slots:
            ratio = ratios[equipment_slot_hp_ratio_kind.get(slot_number, "Balanced")]
            rows.append([
                slot_id,
                slot_number,
                int(round(total * ratio * hp_point_value)),
                int(round(total * (1.0 - ratio))),
            ])
        hp_values = [row[2] for row in rows]
        atk_values = [row[3] for row in rows]
        hp_preferred = [index for index, row in enumerate(rows) if equipment_slot_hp_ratio_kind.get(row[1]) == "Hp"]
        atk_preferred = [index for index, row in enumerate(rows) if equipment_slot_hp_ratio_kind.get(row[1]) == "Attack"]
        hp_values = distribute_integer_delta(hp_values, target_hp_total - sum(hp_values), hp_preferred)
        atk_values = distribute_integer_delta(atk_values, target_atk_total - sum(atk_values), atk_preferred)
        distribution = {}
        for index, row in enumerate(rows):
            distribution[row[1]] = (hp_values[index], atk_values[index])
        if sum(item[0] for item in distribution.values()) != target_hp_total:
            raise ValueError(f"Equipment HP total drift: profession={profession_id}, base_tier={base_tier}")
        if sum(item[1] for item in distribution.values()) != target_atk_total:
            raise ValueError(f"Equipment ATK total drift: profession={profession_id}, base_tier={base_tier}")
        equipment_base_distribution_cache[key] = distribution
        return distribution

    def equipment_base_values(profession_id, base_tier, slot_number):
        return equipment_base_distribution(profession_id, base_tier).get(slot_number, (0, 0))

    def equipment_display_tier(base_tier, quality_id):
        return base_tier + equipment_quality_level_offsets.get(quality_id, 0)

    def append_inscription_template(profession_id, profession_name, base_tier, slot_id, slot_number, slot_name, quality_id, sell_gold):
        tier = equipment_display_tier(base_tier, quality_id)
        book_id = f"book_{profession_id.lower()}_t{tier}_{slot_id.lower()}_{quality_id.lower()}"
        upper = book_id.upper()
        base_hp, base_atk = equipment_base_values(profession_id, base_tier, slot_number)
        sub_pool = ",".join(equipment_extra_stat_pool_by_profession.get(profession_id, equipment_extra_stat_pool_by_profession["Support"]))
        text_rows.append([f"TXT_{upper}_NAME", f"{tier}级{profession_name}{slot_name}", "", "装备名称"])
        text_rows.append([f"TXT_{upper}_DESC", f"{profession_name}职业通用的{tier}级{slot_name}装备，归属{base_tier}级目标装备段，可通过覆盖追求更高品质和附加属性。", "", "装备描述"])
        sheets["InscriptionBook"].append([
            book_id, profession_id, str(tier), slot_id, f"TXT_{upper}_NAME", f"TXT_{upper}_DESC", quality_id,
            "", slot_number, "EquipmentBase", base_hp, base_atk, sub_pool, max(0, min(3, quality_order_for_inscription[quality_id] - 1)), sell_gold, f"icon_{book_id}", "true", f"新装备模板；FamilyId存职业，Tier存实际装备等级，基础目标等级段={base_tier}，MainMin/MainMax存基础生命/攻击",
        ])

        key = (profession_id, quality_id, base_tier)
        book_ids_by_profession_quality_tier.setdefault(key, []).append(book_id)

    for profession_id, profession_name, _, _ in equipment_professions:
        for tier in equipment_tiers:
            for quality_id, _, sub_count, sell_gold in inscription_qualities:
                for slot_id, slot_number, slot_name in rune_slots:
                    append_inscription_template(profession_id, profession_name, tier, slot_id, slot_number, slot_name, quality_id, sell_gold)
    skill_category_by_id = {row[0]: row[4] for row in skills}

    def reorder_fixed_skill_slots(skill_list):
        return skill_list

    def recommended_inscription_stats_for_character(profession, role, template_skill_ids):
        skill_rows = {row[0]: row for row in sheets["Skill"][1:]}
        skill_ids = [item.strip() for item in str(template_skill_ids or "").split(",") if item.strip()]
        score = {
            "HpPercent": 0,
            "AtkPercent": 0,
            "SpdFlat": 0,
            "CritRate": 0,
            "CritDamage": 0,
            "Accuracy": 0,
            "Resistance": 0,
        }

        if profession == "Defense":
            score["HpPercent"] += 5
            score["Resistance"] += 2
        elif profession == "Attack":
            score["AtkPercent"] += 5
            score["CritRate"] += 2
            score["CritDamage"] += 2
        else:
            score["SpdFlat"] += 5
            score["Resistance"] += 1

        if role == "Tank":
            score["HpPercent"] += 2
            score["Resistance"] += 1
        elif role == "Damage":
            score["AtkPercent"] += 2
            score["CritRate"] += 1
            score["CritDamage"] += 1
        elif role == "Support":
            score["SpdFlat"] += 2
            score["Resistance"] += 1

        for skill_id in skill_ids:
            row = skill_rows.get(skill_id)
            if row is None:
                continue

            skill_category = str(row[4] or "")
            skill_type = str(row[5] or "")
            target_type = str(row[6] or "")
            effect_ids = str(row[13] or "")
            power_source = str(row[20] or "")
            mechanics = str(row[27] or "") if len(row) > 27 else ""
            mechanic_params = str(row[28] or "") if len(row) > 28 else ""
            combined = ",".join([effect_ids, mechanics, mechanic_params])

            if skill_type in {"Damage", "PassiveAssistAttack"}:
                score["AtkPercent"] += 1
                score["CritRate"] += 1
                score["CritDamage"] += 1
            if skill_type == "Heal":
                if power_source == "Attack":
                    score["AtkPercent"] += 2
                else:
                    score["HpPercent"] += 1
                score["SpdFlat"] += 1
                score["Resistance"] += 1
            if skill_type in {"Buff", "Debuff", "Effect"} or skill_category == "Passive":
                score["SpdFlat"] += 1

            if "SelfMaxHpDamage" in mechanics or "self_max_hp" in mechanic_params:
                score["HpPercent"] += 4
                score["AtkPercent"] -= 1
            if "SpeedScalingDamage" in mechanics or "speed_damage" in mechanic_params:
                score["SpdFlat"] += 3
            if "TargetMaxHpDamage" in mechanics or "target_max_hp" in mechanic_params:
                score["CritRate"] += 1
                score["CritDamage"] += 1
            if "SkillCritRateBonus" in mechanics or "crit_rate_bonus" in mechanic_params:
                score["CritDamage"] += 2
            if "LifestealDamage" in mechanics or "lifesteal" in mechanic_params:
                score["HpPercent"] += 1
                score["CritRate"] += 1
            if "PassiveSwVerdehile" in skill_type or "PassiveAssistAttack" in skill_type:
                score["CritRate"] += 3
                score["SpdFlat"] += 1

            if any(token in combined for token in (
                "effect_vulnerable",
                "effect_atk_down",
                "effect_spd_down",
                "effect_stun",
                "effect_skill_block",
                "effect_heal_block",
                "effect_buff_block",
                "effect_gauge_down",
                "effect_poison",
                "effect_dispel_buff",
            )):
                score["Accuracy"] += 3
                score["SpdFlat"] += 1
            if any(token in combined for token in (
                "effect_atk_up",
                "effect_crit_rate_up",
                "effect_spd_up",
                "effect_shield_wall",
                "effect_immunity",
                "effect_cleanse",
                "effect_gauge_up",
                "ReduceCooldown",
            )):
                score["SpdFlat"] += 2
                score["Resistance"] += 1
            if target_type in {"AllAlly", "LowestHpAlly", "SingleAlly"}:
                score["SpdFlat"] += 1
                score["Resistance"] += 1

        primary_candidates = ["HpPercent", "AtkPercent", "SpdFlat"]
        if profession == "Defense":
            primary_tie = {"HpPercent": 0, "SpdFlat": 1, "AtkPercent": 2}
        elif profession == "Attack":
            primary_tie = {"AtkPercent": 0, "SpdFlat": 1, "HpPercent": 2}
        else:
            primary_tie = {"SpdFlat": 0, "HpPercent": 1, "AtkPercent": 2}
        primary = sorted(primary_candidates, key=lambda stat: (-score[stat], primary_tie[stat], stat))[0]

        secondary_candidates = ["CritRate", "CritDamage", "Accuracy", "Resistance"]
        if profession == "Attack":
            secondary_tie = {"CritRate": 0, "CritDamage": 1, "Accuracy": 2, "Resistance": 3}
        elif profession == "Defense":
            secondary_tie = {"Resistance": 0, "Accuracy": 1, "CritRate": 2, "CritDamage": 3}
        else:
            secondary_tie = {"Accuracy": 0, "Resistance": 1, "CritRate": 2, "CritDamage": 3}
        secondary = sorted(secondary_candidates, key=lambda stat: (-score[stat], secondary_tie[stat], stat))[:2]
        return ",".join([primary] + secondary)

    characters = []
    monster_characters = []
    all_characters = characters
    IDX_ID = 0
    IDX_IS_MONSTER = 4
    IDX_PROFESSION = 6
    IDX_ELEMENT = 7
    IDX_QUALITY = 8
    IDX_DEFAULT_ROW = 10
    IDX_TEMPLATE_SKILL_IDS = 11
    IDX_ENABLED = 25
    IDX_PLAYER_OBTAINABLE = 26
    IDX_ENEMY_POOL_ELIGIBLE = 27
    IDX_RECOMMENDED_INSCRIPTION_STATS = 28

    birth_quality_by_family = {
        "ifrit": "UR",
        "phoenix": "UR",
        "paladin": "UR",
        "vampire": "SSR",
        "sylph": "SSR",
        "rakshasa": "SSR",
        "boomerang": "SSR",
        "chakram": "SSR",
        "joker": "SSR",
        "fairy_queen": "SR",
        "inugami": "SR",
        "griffon": "SR",
        "vagabond": "SR",
        "martialcat": "SR",
        "mysticwitch": "SR",
        "pixie": "R",
        "harpu": "R",
        "garuda": "R",
        "fairy": "R",
        "hellhound": "R",
        "howl": "R",
        "imp": "R",
        "salamander": "R",
        "viking": "R",
        "warbear": "R",
        "yeti": "R",
    }

    birth_quality_by_family_element = {
        "ifrit": {"Water": "UR", "Fire": "UR", "Wind": "UR", "Light": "UR", "Dark": "UR"},
        "phoenix": {"Water": "UR", "Fire": "UR", "Wind": "UR", "Light": "UR", "Dark": "UR"},
        "paladin": {"Water": "UR", "Fire": "UR", "Wind": "UR", "Light": "UR", "Dark": "UR"},
        "vampire": {"Water": "SSR", "Fire": "SSR", "Wind": "SSR", "Light": "UR", "Dark": "UR"},
        "sylph": {"Water": "SSR", "Fire": "SSR", "Wind": "SSR", "Light": "SSR", "Dark": "SSR"},
        "rakshasa": {"Water": "SSR", "Fire": "SSR", "Wind": "SSR", "Light": "SSR", "Dark": "SSR"},
        "boomerang": {"Water": "SSR", "Fire": "SSR", "Wind": "SSR", "Light": "SSR", "Dark": "SSR"},
        "chakram": {"Water": "SSR", "Fire": "SSR", "Wind": "SSR", "Light": "SSR", "Dark": "SSR"},
        "joker": {"Water": "SSR", "Fire": "SSR", "Wind": "SSR", "Light": "SSR", "Dark": "SSR"},
        "fairy_queen": {"Light": "SR"},
        "inugami": {"Water": "SR", "Fire": "SR", "Wind": "SR", "Light": "SR", "Dark": "SR"},
        "griffon": {"Water": "SR", "Fire": "SR", "Wind": "SR", "Light": "SR", "Dark": "SR"},
        "vagabond": {"Water": "R", "Fire": "SR", "Wind": "R", "Light": "SR", "Dark": "SR"},
        "martialcat": {"Water": "SR", "Fire": "SR", "Wind": "SR", "Light": "SR", "Dark": "SR"},
        "mysticwitch": {"Water": "SR", "Fire": "SR", "Wind": "SR", "Light": "SR", "Dark": "SR"},
        "pixie": {"Water": "R", "Fire": "R", "Wind": "R", "Light": "R", "Dark": "R"},
        "harpu": {"Water": "R", "Fire": "R", "Wind": "R", "Light": "SR", "Dark": "SR"},
        "garuda": {"Water": "R", "Fire": "R", "Wind": "R", "Light": "SR", "Dark": "R"},
        "fairy": {"Water": "SR", "Fire": "SR", "Wind": "R", "Light": "SR", "Dark": "R"},
        "hellhound": {"Water": "R", "Fire": "R", "Wind": "R", "Light": "R", "Dark": "SR"},
        "howl": {"Water": "R", "Fire": "R", "Wind": "R", "Light": "R", "Dark": "R"},
        "imp": {"Water": "R", "Fire": "R", "Wind": "R", "Light": "R", "Dark": "R"},
        "salamander": {"Water": "R", "Fire": "SR", "Wind": "R", "Light": "R", "Dark": "R"},
        "viking": {"Water": "R", "Fire": "SR", "Wind": "R", "Light": "R", "Dark": "SR"},
        "warbear": {"Water": "SR", "Fire": "R", "Wind": "R", "Light": "SR", "Dark": "R"},
        "yeti": {"Water": "R", "Fire": "R", "Wind": "R", "Light": "R", "Dark": "SR"},
    }

    character_family_aliases = {
        "boomerang_sabrina": "boomerang",
        "boomerang_shaina": "boomerang",
        "chakram_talia": "chakram",
        "fairy_elucia": "fairy",
        "fairy_queen_fran": "fairy_queen",
        "garuda_konamiya": "garuda",
        "griffon_bernard": "griffon",
        "griffon_spectra": "griffon",
        "harpu_colleen": "harpu",
        "hellhound_sieq": "hellhound",
        "howl_lulu": "howl",
        "ifrit_veromos": "ifrit",
        "imp_cogma": "imp",
        "inugami_belladeon": "inugami",
        "inugami_kro": "inugami",
        "inugami_raoq": "inugami",
        "joker_lushen": "joker",
        "martialcat_naomi": "martialcat",
        "mysticwitch_megan": "mysticwitch",
        "paladin_jeanne": "paladin",
        "phoenix_sigmarus": "phoenix",
        "pixie_shannon": "pixie",
        "rakshasa_hwa": "rakshasa",
        "salamander_krakdon": "salamander",
        "sylph_tyron": "sylph",
        "vagabond_darion": "vagabond",
        "vampire_verdehile": "vampire",
        "viking_huga": "viking",
        "warbear_ursha": "warbear",
        "yeti_tantra": "yeti",
    }

    def character_element_key(model_id):
        value = str(model_id or "")
        prefix = "char_sw_"
        if value.startswith(prefix):
            value = value[len(prefix):]
        element_by_key = {
            "water_": "Water",
            "fire_": "Fire",
            "wind_": "Wind",
            "light_": "Light",
            "dark_": "Dark",
        }
        for element_key, element in element_by_key.items():
            if value.startswith(element_key):
                return element
        return ""

    def character_family_key(model_id):
        value = str(model_id or "")
        prefix = "char_sw_"
        if value.startswith(prefix):
            value = value[len(prefix):]
        for element_key in ("water_", "fire_", "wind_", "light_", "dark_"):
            if value.startswith(element_key):
                value = value[len(element_key):]
                break
        return character_family_aliases.get(value, value)

    client_family_order_ids = {
        "fairy": 10100,
        "imp": 10200,
        "pixie": 10300,
        "yeti": 10400,
        "hellhound": 10600,
        "warbear": 10700,
        "garuda": 10900,
        "inugami": 11000,
        "salamander": 11100,
        "griffon": 11500,
        "sylph": 11800,
        "harpu": 12100,
        "howl": 13200,
        "joker": 13400,
        "phoenix": 14500,
        "vampire": 14700,
        "viking": 14800,
        "martialcat": 15000,
        "vagabond": 15200,
        "rakshasa": 15500,
        "mysticwitch": 15900,
        "fairy_queen": 19100,
        "ifrit": 19200,
        "paladin": 21800,
        "chakram": 21900,
        "boomerang": 22000,
    }
    for family in auto_family_imports:
        family_key = sanitize_id(family.get("family_key"))
        family_id = int(family.get("family_id") or 0)
        if family_key and family_id > 0:
            client_family_order_ids[family_key] = family_id

    collab_families = {
        "ryu",
        "m_bison",
        "dhalsim",
        "chun_li",
        "pure_vanilla_cookie",
        "hollyberry_cookie",
        "espresso_cookie",
        "madeleine_cookie",
        "ezio",
        "bayek",
        "kassandra",
        "eivor",
        "geralt",
        "ciri",
        "yennefer",
        "triss",
        "satoru_gojo",
        "yuji_itadori",
        "megumi_fushiguro",
        "nobara_kugisaki",
        "tanjiro_kamado",
        "nezuko_kamado",
        "nezuko_kamado_32000",
        "inosuke_hashibira",
        "zenitsu_agatsuma",
        "jin_kazama",
        "hwoarang",
        "paul_phoenix",
        "nina_williams",
        "gandalf",
        "aragorn",
        "legolas",
        "gollum",
    }

    def character_release_order_id(model_id, is_monster):
        if is_monster:
            return 0
        family = character_family_key(model_id)
        return client_family_order_ids.get(family, 999999)

    def is_collab_family(model_id, is_monster):
        return (not is_monster) and character_family_key(model_id) in collab_families

    def is_first_release_available(model_id, is_monster, quality_id):
        if is_monster:
            return True
        if is_collab_family(model_id, is_monster):
            return False
        return True

    def is_player_obtainable_family(model_id, is_monster, enabled):
        return False

    def is_enemy_pool_eligible(model_id, is_monster, enabled):
        if not enabled:
            return False
        if is_monster:
            return True
        return not is_collab_family(model_id, is_monster)

    def infer_birth_quality_by_family_element_key(family, element):
        element_quality = birth_quality_by_family_element.get(family, {}).get(element)
        if element_quality:
            return remap_birth_quality(element_quality, element)
        return remap_birth_quality(birth_quality_by_family.get(family, "SR"), element)

    def infer_monster_quality(model_id, element):
        element = element or character_element_key(model_id)
        family = character_family_key(model_id)
        monster = swarfarm_monster_by_family_element.get((family, element))
        if monster:
            return quality_from_natural_stars(monster.get("natural_stars"), element)
        return quality_from_natural_stars(1, element)

    def infer_birth_quality(model_id, is_monster, element=""):
        if is_monster:
            return infer_monster_quality(model_id, element)
        family = character_family_key(model_id)
        element = character_element_key(model_id)
        return infer_birth_quality_by_family_element_key(family, element)

    def original_replicated_stats_for_model(model_id, is_monster, base_hp, base_atk, base_spd, hp_max, atk_max, spd_max):
        if is_monster:
            return base_hp, base_atk, base_spd, hp_max, atk_max, spd_max
        family = character_family_key(model_id)
        element = character_element_key(model_id)
        monster = swarfarm_monster_by_family_element.get((family, element))
        if monster:
            return original_stat_pair_for_monster(monster, base_hp, base_atk, base_spd)
        slug_monster = monster_from_family_element_slug(family, element)
        if slug_monster:
            return original_stat_pair_for_monster(slug_monster, base_hp, base_atk, base_spd)
        manual_model = sw_character_by_family_element.get((family, element))
        if manual_model and manual_model[0] in sw_original_stats:
            return sw_original_stats[manual_model[0]][:6]
        return base_hp, base_atk, base_spd, hp_max, atk_max, spd_max

    level_max_hp_scale = 1.0
    level_max_atk_scale = 1.0

    def add_character_model(
        char_id,
        prefix_text_id,
        name_text_id,
        desc_text_id,
        is_monster,
        role,
        profession,
        element,
        sprite_id,
        default_row,
        template_skills,
        guaranteed_skills,
        weight,
        hp_max,
        atk_max,
        spd_max,
        comment,
        base_hp=None,
        base_atk=None,
        base_def=None,
        base_spd=None,
        def_max=None,
        crit_rate=DEFAULT_CRIT_RATE_PERCENT,
        crit_damage=DEFAULT_CRIT_DAMAGE_PERCENT,
        accuracy=DEFAULT_ACCURACY_PERCENT,
        resistance=DEFAULT_RESISTANCE_PERCENT):
        template_skills = reorder_fixed_skill_slots(template_skills)
        guaranteed_skills = reorder_fixed_skill_slots(guaranteed_skills)
        quality_id = infer_birth_quality(char_id, is_monster, element)
        stat_quality_id = SPECIAL_CHARACTER_STAT_QUALITY_OVERRIDES.get(char_id, quality_id)
        display_quality_id = SPECIAL_CHARACTER_QUALITY_OVERRIDES.get(char_id, quality_id)
        base_hp = hp_max if base_hp is None else base_hp
        base_atk = atk_max if base_atk is None else base_atk
        base_def = base_atk if base_def is None else base_def
        base_spd = spd_max if base_spd is None else base_spd
        def_max = base_def if def_max is None else def_max

        base_hp, base_atk, base_spd, hp_max, atk_max, spd_max = original_replicated_stats_for_model(
            char_id,
            is_monster,
            base_hp,
            base_atk,
            base_spd,
            hp_max,
            atk_max,
            spd_max)
        original_growth_base_hp = max(1, round(base_hp))
        original_growth_base_atk = max(1, round(base_atk))
        original_growth_max_hp = max(original_growth_base_hp, round(hp_max))
        original_growth_max_atk = max(original_growth_base_atk, round(atk_max))
        base_spd = max(1, round(base_spd))
        base_hp, base_atk, base_spd = apply_original_level_one_shape_to_standard_points(
            original_growth_base_hp,
            original_growth_base_atk,
            base_spd,
            profession,
            stat_quality_id,
            original_level_one_medians_by_profession_quality)
        level_max_point_multiplier = R_QUALITY_LEVEL_MAX_HP_ATK_POINT_MULTIPLIER
        hp_max = max(
            base_hp,
            round((base_hp / HP_ATTRIBUTE_POINT_VALUE_LEVEL_1) * level_max_point_multiplier * HP_ATTRIBUTE_POINT_VALUE_LEVEL_MAX))
        atk_max = max(base_atk, round(base_atk * level_max_point_multiplier))
        base_def = 0
        def_max = 0
        spd_max = base_spd
        enabled = is_first_release_available(char_id, is_monster, stat_quality_id)
        if char_id in DISABLED_INCOMPLETE_PLAYER_CHARACTER_IDS:
            enabled = False
        player_obtainable = is_player_obtainable_family(char_id, is_monster, enabled)
        enemy_pool_eligible = is_enemy_pool_eligible(char_id, is_monster, enabled)
        crit_rate = DEFAULT_CRIT_RATE_PERCENT
        mastery = DEFAULT_MASTERY_PERCENT
        accuracy = DEFAULT_ACCURACY_PERCENT
        resistance = DEFAULT_RESISTANCE_PERCENT
        level_one_score = calculate_rating_score(
            base_hp,
            base_atk,
            base_spd,
            1,
            0,
            profession,
            crit_rate,
            mastery,
            accuracy,
            resistance)
        if abs(level_one_score - LEVEL_ONE_TARGET_RATING) > 1.0:
            raise ValueError(f"Level one rating mismatch for {char_id}: score={level_one_score:.4f}, hp={base_hp}, atk={base_atk}, spd={base_spd}")
        sheets["CharacterInitRange"].append([f"init_{char_id}", base_hp, base_hp, base_atk, base_atk, base_def, base_def, base_spd, base_spd, crit_rate, crit_rate, mastery, mastery, accuracy, accuracy, resistance, resistance, "1级属性点反推生命/攻击，防御字段废弃填0，CritDamage列兼容存精通，速度使用原作最高觉醒速度"])
        sheets["CharacterAptitudeRange"].append([f"apt_{char_id}", hp_max, hp_max, atk_max, atk_max, def_max, def_max, spd_max, spd_max, crit_rate, crit_rate, mastery, mastery, accuracy, accuracy, resistance, resistance, "99级成长后属性点目标，防御字段废弃填0，CritDamage列兼容存精通，速度固定"])
        codex_max_hp = max(1, round_away_from_zero(hp_max))
        codex_max_atk = max(1, round_away_from_zero(atk_max))
        codex_max_def = 0
        codex_max_spd = max(1, round_away_from_zero(spd_max))
        row = [
            char_id,
            prefix_text_id,
            name_text_id,
            desc_text_id,
            "true" if is_monster else "false",
            role,
            profession,
            element,
            display_quality_id,
            sprite_id,
            default_row,
            template_skills,
            guaranteed_skills,
            weight,
            f"init_{char_id}",
            f"apt_{char_id}",
            CODEX_DISPLAY_LEVEL,
            CODEX_DISPLAY_SKILL_LEVEL,
            codex_max_hp,
            codex_max_atk,
            codex_max_def,
            codex_max_spd,
            battle_shadow_anchor_y(char_id),
            character_release_order_id(char_id, is_monster),
            "true" if is_collab_family(char_id, is_monster) else "false",
            "true" if enabled else "false",
            "true" if player_obtainable else "false",
            "true" if enemy_pool_eligible else "false",
            recommended_inscription_stats_for_character(profession, role, template_skills),
            comment,
        ]
        characters.append(row)
        if is_monster:
            monster_characters.append(row)
        return row

    sw_characters = [
        ("char_sw_dark_ifrit_veromos", "暗伊夫里特", "维洛摩斯", "Veromos", "Dark", "Support", "Support", "Back", "weight_support", "skill_sw_veromos_1,skill_sw_veromos_2,skill_sw_veromos_3", 1280, 860, 1360, "解控与稳定控制核心"),
        ("char_sw_light_fairy_queen_fran", "光仙女女王", "芙兰", "Fran", "Light", "Support", "Support", "Back", "weight_support", "skill_sw_fran_1,skill_sw_fran_2,skill_sw_fran_3", 1200, 900, 1400, "治疗、免疫、攻击强化"),
        ("char_sw_light_inugami_belladeon", "光犬神", "贝拉德恩", "Belladeon", "Light", "Support", "Support", "Back", "weight_support", "skill_sw_belladeon_1,skill_sw_belladeon_2,skill_sw_belladeon_3", 1250, 880, 1370, "破防、驱散、治疗拉条"),
        ("char_sw_wind_griffon_bernard", "风格里芬", "伯纳德", "Bernard", "Wind", "Support", "Support", "Back", "weight_support", "skill_sw_bernard_1,skill_sw_bernard_2,skill_sw_bernard_3", 1160, 850, 1490, "加速与团队启动"),
        ("char_sw_wind_pixie_shannon", "风小仙子", "香农", "Shannon", "Wind", "Support", "Support", "Back", "weight_support", "skill_sw_shannon_1,skill_sw_shannon_2,skill_sw_shannon_3", 1230, 820, 1450, "攻防增益与减速控制"),
        ("char_sw_light_vagabond_darion", "光流浪骑士", "达里恩", "Darion", "Light", "Defense", "Tank", "Front", "weight_tank", "skill_sw_darion_1,skill_sw_darion_2,skill_sw_darion_3", 1480, 820, 1200, "全队减伤与前排保护"),
        ("char_sw_dark_inugami_kro", "暗犬神", "克罗", "Kro", "Dark", "Attack", "Damage", "Back", "weight_damage", "skill_sw_kro_1,skill_sw_kro_2,skill_sw_kro_3", 900, 1460, 1140, "对减益目标爆发输出"),
        ("char_sw_wind_martialcat_naomi", "风武斗猫", "娜欧米", "Naomi", "Wind", "Attack", "Damage", "Back", "weight_damage", "skill_sw_naomi_1,skill_sw_naomi_2,skill_sw_naomi_3", 920, 1400, 1180, "稳定单体输出"),
        ("char_sw_water_phoenix_sigmarus", "水凤凰", "希格玛鲁斯", "Sigmarus", "Water", "Attack", "Damage", "Back", "weight_damage", "skill_sw_sigmarus_1,skill_sw_sigmarus_2,skill_sw_sigmarus_3", 940, 1480, 1080, "Boss 伤害与群体控制"),
        ("char_sw_fire_vampire_verdehile", "火吸血鬼", "维德海尔", "Verdehile", "Fire", "Attack", "Damage", "Back", "weight_damage", "skill_sw_verdehile_1,skill_sw_verdehile_2,skill_sw_verdehile_3", 980, 1220, 1300, "行动循环核心"),
        ("char_sw_water_mysticwitch_megan", "水神秘女巫", "梅根", "Megan", "Water", "Support", "Support", "Back", "weight_support", "skill_sw_megan_1,skill_sw_megan_2,skill_sw_megan_3", 1120, 940, 1440, "增益启动与驱散"),
        ("char_sw_fire_griffon_spectra", "火格里芬", "斯佩克特拉", "Spectra", "Fire", "Attack", "Damage", "Back", "weight_damage", "skill_sw_spectra_1,skill_sw_spectra_2,skill_sw_spectra_3", 900, 1180, 1420, "Boss 百分比伤害语义与退条"),
        ("char_sw_fire_inugami_raoq", "火犬神", "拉奥克", "Raoq", "Fire", "Attack", "Damage", "Back", "weight_damage", "skill_sw_raoq_1,skill_sw_raoq_2,skill_sw_raoq_3", 950, 1380, 1170, "协战与清怪输出"),
        ("char_sw_fire_harpu_colleen", "火哈勒普", "克琳", "Colleen", "Fire", "Support", "Support", "Back", "weight_support", "skill_sw_colleen_1,skill_sw_colleen_2,skill_sw_colleen_3", 1160, 980, 1360, "治疗、破攻、禁疗"),
        ("char_sw_water_sylph_tyron", "水希尔芙", "泰伦", "Tyron", "Water", "Support", "Support", "Back", "weight_support", "skill_sw_tyron_1,skill_sw_tyron_2,skill_sw_tyron_3", 1080, 1020, 1400, "普通塔群控核心"),
        ("char_sw_light_paladin_jeanne", "光圣骑士", "珍妮", "Jeanne", "Light", "Defense", "Tank", "Front", "weight_tank", "skill_sw_jeanne_1,skill_sw_jeanne_2,skill_sw_jeanne_3", 1490, 830, 1180, "免疫保护与全体控制"),
        ("char_sw_fire_rakshasa_hwa", "火罗刹", "花", "Hwa", "Fire", "Attack", "Damage", "Back", "weight_damage", "skill_sw_hwa_1,skill_sw_hwa_2,skill_sw_hwa_3", 930, 1300, 1270, "Boss 单体压制"),
        ("char_sw_water_boomerang_sabrina", "水回旋镖战士", "萨布丽娜", "Sabrina", "Water", "Attack", "Damage", "Back", "weight_damage", "skill_sw_sabrina_1,skill_sw_sabrina_2,skill_sw_sabrina_3", 980, 1420, 1100, "多段爆发组件"),
        ("char_sw_water_chakram_talia", "水环刃舞女", "塔莉娅", "Talia", "Water", "Attack", "Damage", "Back", "weight_damage", "skill_sw_talia_1,skill_sw_talia_2,skill_sw_talia_3", 920, 1450, 1130, "多段爆发组件"),
        ("char_sw_fire_boomerang_shaina", "火回旋镖战士", "夏伊娜", "Shaina", "Fire", "Attack", "Damage", "Back", "weight_damage", "skill_sw_shaina_1,skill_sw_shaina_2,skill_sw_shaina_3", 930, 1360, 1210, "群体破防与退条"),
        ("char_sw_wind_joker_lushen", "风丑丑", "卢申", "Lushen", "Wind", "Attack", "Damage", "Back", "weight_damage", "skill_sw_lushen_1,skill_sw_lushen_2,skill_sw_lushen_3", 860, 1500, 1140, "清场效率输出"),
        ("char_sw_water_garuda_konamiya", "水鸟", "科纳米亚", "Konamiya", "Water", "Support", "Support", "Back", "weight_support", "skill_sw_konamiya_1,skill_sw_konamiya_2,skill_sw_konamiya_3", 1260, 840, 1400, "净化与拉条补稳定"),
        ("char_sw_water_fairy_elucia", "水仙女", "艾露莎", "Elucia", "Water", "Support", "Support", "Back", "weight_support", "skill_sw_fairy_1,skill_sw_fairy_2,skill_sw_fairy_3", 1060, 850, 1380, "低星治疗与免疫辅助"),
        ("char_sw_fire_hellhound_sieq", "火地狱犬", "席克", "Sieq", "Fire", "Attack", "Damage", "Back", "weight_damage", "skill_sw_hellhound_1,skill_sw_hellhound_2,skill_sw_hellhound_3", 900, 1360, 1280, "低星攻速启动输出"),
        ("char_sw_water_howl_lulu", "水霍尔", "露露", "Lulu", "Water", "Support", "Support", "Back", "weight_support", "skill_sw_howl_1,skill_sw_howl_2,skill_sw_howl_3", 1280, 780, 1300, "低星治疗与净化辅助"),
        ("char_sw_fire_imp_cogma", "火小恶魔", "科格玛", "Cogma", "Fire", "Attack", "Damage", "Back", "weight_damage", "skill_sw_imp_1,skill_sw_imp_2,skill_sw_imp_3", 860, 1420, 1200, "低星单体爆发输出"),
        ("char_sw_fire_salamander_krakdon", "火蜥蜴", "克拉克敦", "Krakdon", "Fire", "Defense", "Tank", "Front", "weight_tank", "skill_sw_salamander_1,skill_sw_salamander_2,skill_sw_salamander_3", 1440, 820, 1120, "低星防御承压与群体减益"),
        ("char_sw_water_viking_huga", "水维京", "休加", "Huga", "Water", "Attack", "Damage", "Back", "weight_damage", "skill_sw_viking_1,skill_sw_viking_2,skill_sw_viking_3", 1100, 1180, 1220, "低星驱散与战吼输出"),
        ("char_sw_fire_warbear_ursha", "火战熊", "乌尔沙", "Ursha", "Fire", "Defense", "Tank", "Front", "weight_tank", "skill_sw_warbear_1,skill_sw_warbear_2,skill_sw_warbear_3", 1540, 760, 1080, "低星生命承压前排"),
        ("char_sw_fire_yeti_tantra", "火雪人", "坦特拉", "Tantra", "Fire", "Defense", "Tank", "Front", "weight_tank", "skill_sw_yeti_1,skill_sw_yeti_2,skill_sw_yeti_3", 1500, 780, 1100, "低星治疗与群体控制前排"),
    ]
    sw_original_stats = {
        "char_sw_dark_ifrit_veromos": (10710, 670, 100, 10710, 670, 100, "Support"),
        "char_sw_light_fairy_queen_fran": (5520, 362, 103, 10215, 670, 103, "Support"),
        "char_sw_light_inugami_belladeon": (10710, 571, 108, 10710, 571, 108, "Support"),
        "char_sw_wind_griffon_bernard": (11370, 549, 111, 11370, 549, 111, "Support"),
        "char_sw_wind_pixie_shannon": (10380, 648, 111, 10380, 648, 111, "Support"),
        "char_sw_light_vagabond_darion": (11370, 637, 98, 11370, 637, 98, "Defense"),
        "char_sw_dark_inugami_kro": (9555, 769, 108, 9555, 769, 108, "Attack"),
        "char_sw_wind_martialcat_naomi": (10050, 769, 119, 10050, 769, 119, "Attack"),
        "char_sw_water_phoenix_sigmarus": (9720, 988, 99, 9720, 988, 99, "Attack"),
        "char_sw_fire_vampire_verdehile": (7260, 597, 99, 9885, 812, 99, "Support"),
        "char_sw_water_mysticwitch_megan": (11040, 659, 97, 11040, 659, 97, "Support"),
        "char_sw_fire_griffon_spectra": (10215, 659, 126, 10215, 659, 126, "Support"),
        "char_sw_fire_inugami_raoq": (9720, 801, 108, 9720, 801, 108, "Attack"),
        "char_sw_fire_harpu_colleen": (11535, 626, 106, 11535, 626, 106, "Support"),
        "char_sw_water_sylph_tyron": (7995, 533, 105, 10875, 725, 105, "Support"),
        "char_sw_light_paladin_jeanne": (12180, 615, 102, 12180, 615, 102, "Defense"),
        "char_sw_fire_rakshasa_hwa": (7140, 557, 104, 9720, 758, 104, "Attack"),
        "char_sw_water_boomerang_sabrina": (6660, 573, 101, 9060, 780, 101, "Attack"),
        "char_sw_water_chakram_talia": (6780, 573, 103, 9225, 780, 103, "Attack"),
        "char_sw_fire_boomerang_shaina": (6900, 549, 103, 9390, 747, 103, "Attack"),
        "char_sw_wind_joker_lushen": (6780, 662, 103, 9225, 900, 103, "Attack"),
        "char_sw_water_garuda_konamiya": (4650, 153, 91, 11700, 384, 91, "Support"),
        "char_sw_water_fairy_elucia": (7245, 560, 98, 7245, 560, 98, "Support"),
        "char_sw_fire_hellhound_sieq": (6585, 747, 110, 6585, 747, 110, "Attack"),
        "char_sw_water_howl_lulu": (8400, 428, 99, 8400, 428, 99, "Support"),
        "char_sw_fire_imp_cogma": (5925, 790, 105, 5925, 790, 105, "Attack"),
        "char_sw_fire_salamander_krakdon": (9390, 472, 95, 9390, 472, 95, "Defense"),
        "char_sw_water_viking_huga": (7905, 681, 97, 7905, 681, 97, "Attack"),
        "char_sw_fire_warbear_ursha": (10215, 406, 102, 10215, 406, 102, "Defense"),
        "char_sw_fire_yeti_tantra": (9885, 428, 101, 9885, 428, 101, "Defense"),
    }
    configure_attribute_balance(sw_original_stats, sw_skills)
    sw_character_rows = []
    sw_element_variants = [
        ("water", "水", "Water", "Water"),
        ("fire", "火", "Fire", "Fire"),
        ("wind", "风", "Wind", "Wind"),
        ("light", "光", "Light", "Light"),
        ("dark", "暗", "Dark", "Dark"),
    ]

    def strip_element_prefix(prefix):
        value = str(prefix or "")
        return value[1:] if value[:1] in ("水", "火", "风", "光", "暗") else value

    def make_element_variant_id(char_id, element_key):
        family = character_family_key(char_id)
        return f"char_sw_{element_key}_{family}"

    character_skill_slot_overrides = {
        str(row[0]).strip(): ",".join(str(skill_id).strip() for skill_id in row[1:4] if str(skill_id).strip())
        for row in sheets["CharacterSkillSlotOverride"][1:]
        if len(row) >= 5 and str(row[4]).strip().lower() == "true" and str(row[0]).strip()
    }

    sw_character_by_family = {}
    sw_character_by_family_element = {}
    for character in sw_characters:
        char_id = character[0]
        family = character_family_key(char_id)
        _, _, _, _, element, *_ = character
        sw_character_by_family.setdefault(family, character)
        sw_character_by_family_element[(family, element)] = character

    original_shape_rows = []
    for character in sw_characters:
        char_id = character[0]
        if char_id not in sw_original_stats:
            continue
        family = character_family_key(char_id)
        element = character_element_key(char_id)
        quality_id = infer_birth_quality_by_family_element_key(family, element)
        original_base_hp, original_base_atk, _, _, _, _, original_profession = sw_original_stats[char_id]
        original_shape_rows.append((original_profession, quality_id, original_base_hp, original_base_atk))
    for family in auto_family_imports:
        family_key = sanitize_id(family.get("family_key"))
        for sw_element, monster in (family.get("elements") or {}).items():
            model_element = model_element_from_swarfarm(sw_element)
            quality_id = remap_birth_quality(imported_quality_from_natural_stars(monster.get("natural_stars")), model_element)
            profession = profession_from_archetype(monster.get("archetype"))
            original_shape_rows.append((
                profession,
                quality_id,
                monster.get("base_hp") or 1,
                monster.get("base_attack") or 1,
            ))
    original_level_one_medians_by_profession_quality = calculate_original_level_one_medians_by_profession_quality(original_shape_rows)

    level_max_stat_source_rows = list(sw_original_stats.values())
    for family in auto_family_imports:
        canonical_manual_family_key = AUTO_IMPORT_FAMILY_KEY_BY_MANUAL_FAMILY.get(sanitize_id(family.get("family_key")))
        if canonical_manual_family_key in MANUAL_PLAYER_FAMILY_KEYS:
            continue
        for monster in (family.get("elements") or {}).values():
            base_hp, base_atk, _, max_hp, max_atk, _ = original_stat_pair_for_monster(
                monster,
                monster.get("base_hp") or 1,
                monster.get("base_attack") or 1,
                monster.get("speed") or 100)
            level_max_stat_source_rows.append((base_hp, base_atk, 100, max_hp, max_atk, 100, ""))
    level_max_hp_scale = calculate_level_max_stat_scale([(row[0], row[3]) for row in level_max_stat_source_rows])
    level_max_atk_scale = calculate_level_max_stat_scale([(row[1], row[4]) for row in level_max_stat_source_rows])
    sheets["GlobalConfig"].append(["Level99OriginalMaxHpScale", f"{level_max_hp_scale:.6f}", "float", "历史兼容：当前生命改由属性点生成，不再直接使用原作满级倍率"])
    sheets["GlobalConfig"].append(["Level99OriginalMaxAtkScale", f"{level_max_atk_scale:.6f}", "float", "历史兼容：当前攻击改由属性点生成，不再直接使用原作满级倍率"])
    sheets["GlobalConfig"].append(["LevelOneTargetRating", f"{LEVEL_ONE_TARGET_RATING:.4f}", "float", "1级裸评分固定目标"])

    sw_family_order = []
    seen_sw_families = set()
    for character in sw_characters:
        family = character_family_key(character[0])
        if family in seen_sw_families:
            continue
        seen_sw_families.add(family)
        sw_family_order.append(family)

    for family in sw_family_order:
        family_representative = sw_character_by_family[family]
        _, family_prefix_source, _, _, _, _, _, _, _, _, _, _, _, _ = family_representative
        family_prefix = strip_element_prefix(family_prefix_source)
        family_prefix = FAMILY_NAME_ZH_OVERRIDES.get(family, family_prefix)
        for element_key, zh_element, model_element, en_element in sw_element_variants:
            source_character = sw_character_by_family_element.get((family, model_element), family_representative)
            char_id, prefix, real_name, en_name, element, profession, role, default_row, weight, template_skills, hp_max, atk_max, spd_max, comment = source_character
            auto_family_key = AUTO_IMPORT_FAMILY_KEY_BY_MANUAL_FAMILY.get(family, family)
            if (auto_family_key, model_element) in complete_auto_skill_keys:
                template_skills = ",".join(auto_imported_skill_ids_for(auto_family_key, element_key))
            original_base_hp, original_base_atk, original_base_spd, original_hp_max, original_atk_max, original_spd_max, profession = sw_original_stats[char_id]
            variant_id = make_element_variant_id(char_id, element_key)
            archived_base_def, archived_def_max = ORIGINAL_DEFENSE_ARCHIVE.get(
                variant_id,
                ORIGINAL_DEFENSE_ARCHIVE.get(char_id, (original_base_atk, original_atk_max)))
            original_base_def, original_def_max = original_defense_pair_for_model(
                variant_id,
                auto_family_key,
                model_element,
                archived_base_def,
                archived_def_max)
            base_hp = original_base_hp
            base_atk = original_base_atk
            base_def = original_base_def
            base_spd = original_spd_max
            hp_max = original_hp_max
            atk_max = original_atk_max
            def_max = original_def_max
            spd_max = original_spd_max
            role = "Tank" if profession == "Defense" else ("Damage" if profession == "Attack" else "Support")
            default_row = "Front" if profession == "Defense" else "Back"
            weight = "weight_tank" if profession == "Defense" else ("weight_damage" if profession == "Attack" else "weight_support")
            if (auto_family_key, model_element) in complete_auto_skill_keys:
                skill_base_id = f"skill_sw_auto_{element_key}_{auto_family_key}"
                template_skills = f"{skill_base_id}_1,{skill_base_id}_2,{skill_base_id}_3"
            template_skills = character_skill_slot_overrides.get(
                variant_id,
                SPECIAL_PLAYER_TEMPLATE_SKILLS.get(variant_id, template_skills))
            original_reference_monster = None
            if variant_id in SPECIAL_ORIGINAL_REFERENCE_MONSTERS:
                original_reference_monster = swarfarm_obtainable_monster_by_element_name.get(SPECIAL_ORIGINAL_REFERENCE_MONSTERS[variant_id])
            if original_reference_monster is None:
                original_reference_monster = swarfarm_monster_by_family_element.get((auto_family_key, model_element))
            if original_reference_monster:
                add_original_final_form_reference(variant_id, auto_family_key, model_element, original_reference_monster, "原作最终形态参考")
            original_name = str(en_name or "").strip() or strip_element_display_prefix(family_prefix)
            variant_prefix = original_name
            prefix_id = f"TXT_{variant_id.upper()}_PREFIX"
            name_id = f"TXT_{variant_id.upper()}_NAME"
            desc_id = f"TXT_{variant_id.upper()}_DESC"
            clean_comment = str(comment or "").replace("Boss", "首领")
            text_rows.append([prefix_id, variant_prefix, original_name, "原作角色前缀"])
            text_rows.append([name_id, variant_prefix, original_name, "原作角色名字"])
            text_rows.append([desc_id, f"{variant_prefix}，固定三项常规技能，职业定位为{profession_zh(profession)}。{clean_comment}。", clean_comment, "魔灵复刻角色描述"])
            sw_character_rows.append(add_character_model(
                variant_id,
                prefix_id,
                name_id,
                desc_id,
                False,
                role,
                profession,
                model_element,
                f"portrait_{variant_id}",
                default_row,
                template_skills,
                template_skills,
                weight,
                hp_max,
                atk_max,
                spd_max,
                f"魔灵复刻五属性固定三常规技能：{comment}",
                base_hp=base_hp,
                base_atk=base_atk,
                base_def=base_def,
                base_spd=base_spd,
                def_max=def_max))

    def add_auto_imported_characters():
        auto_rows = []
        for family in auto_family_imports:
            family_key = sanitize_id(family.get("family_key"))
            canonical_manual_family_key = AUTO_IMPORT_FAMILY_KEY_BY_MANUAL_FAMILY.get(family_key)
            if canonical_manual_family_key in MANUAL_PLAYER_FAMILY_KEYS:
                continue
            family_name = family_display_name_zh(family)
            original_family_name = original_family_display_name(family)
            for sw_element, monster in family.get("elements", {}).items():
                element_key = element_key_from_model_element(sw_element)
                model_element = model_element_from_swarfarm(sw_element)
                profession = profession_from_archetype(monster.get("archetype"))
                role = "Tank" if profession == "Defense" else ("Damage" if profession == "Attack" else "Support")
                default_row = "Front" if profession == "Defense" else "Back"
                weight = "weight_tank" if profession == "Defense" else ("weight_damage" if profession == "Attack" else "weight_support")
                variant_id = f"char_sw_{element_key}_{family_key}"
                special_template_skills = SPECIAL_PLAYER_TEMPLATE_SKILLS.get(variant_id)
                variant_name = original_monster_display_name(monster, original_family_name)
                prefix_id = f"TXT_{variant_id.upper()}_PREFIX"
                name_id = f"TXT_{variant_id.upper()}_NAME"
                desc_id = f"TXT_{variant_id.upper()}_DESC"
                text_rows.append([prefix_id, variant_name, variant_name, "原作自动导入角色前缀"])
                text_rows.append([name_id, variant_name, variant_name, "原作自动导入角色名字"])
                text_rows.append([desc_id, f"{variant_name}，固定三项常规技能，职业定位为{profession_zh(profession)}。", "", "魔灵自动导入角色描述"])
                add_original_final_form_reference(variant_id, family_key, model_element, monster, "原作最终形态参考")
                birth_quality_by_family_element.setdefault(family_key, {})[model_element] = imported_quality_from_natural_stars(monster.get("natural_stars"))
                original_id = int(monster.get("id") or 0)
                base_hp, base_atk, base_spd, hp_max, atk_max, spd_max = original_stat_pair_for_monster(
                    monster,
                    monster.get("base_hp") or 1,
                    monster.get("base_attack") or 1,
                    monster.get("speed") or 100)
                final_monster_for_def = final_awakened_monster(monster)
                base_def = float(monster.get("base_defense") or base_atk)
                def_max = float((final_monster_for_def or monster).get("max_lvl_defense") or base_def)
                base_spd = spd_max
                skill_base_id = f"skill_sw_auto_{element_key}_{family_key}"
                template_skills = reorder_fixed_skill_slots(f"{skill_base_id}_1,{skill_base_id}_2,{skill_base_id}_3")
                template_skills = character_skill_slot_overrides.get(
                    variant_id,
                    special_template_skills or template_skills)
                final_monster = final_awakened_monster(monster)
                original_skill_ids = ",".join(str(item) for item in raw_final_skill_ids(monster))
                auto_rows.append(add_character_model(
                    variant_id,
                    prefix_id,
                    name_id,
                    desc_id,
                    False,
                    role,
                    profession,
                    model_element,
                    f"portrait_{variant_id}",
                    default_row,
                    template_skills,
                    template_skills,
                    weight,
                    hp_max,
                    atk_max,
                    spd_max,
                    f"魔灵自动导入：family_id={family.get('family_id')}，最终形态={final_monster.get('id') or original_id}，技能={original_skill_ids or '未知'}",
                    base_hp=base_hp,
                    base_atk=base_atk,
                    base_def=base_def,
                    base_spd=base_spd,
                    def_max=def_max,
                    crit_rate=DEFAULT_CRIT_RATE_PERCENT,
                    accuracy=DEFAULT_ACCURACY_PERCENT,
                    resistance=DEFAULT_RESISTANCE_PERCENT))
        return auto_rows

    sw_character_rows.extend(add_auto_imported_characters())

    scenario_monsters = [
        ("monster_sw_scenario_water_defense_horned_frog", "水角蛙", "Horned Frog", "Water", "Defense", "Tank", "Front", "weight_tank", "skill_sw_monster_jump_attack", 1400, 800, 1300, "主线关卡敌方小怪，厚皮跳跃型前排"),
        ("monster_sw_scenario_water_attack_slime", "水史莱姆", "Slime", "Water", "Attack", "Damage", "Back", "weight_damage", "skill_sw_monster_jump_slam", 1000, 1320, 1180, "主线关卡敌方小怪，基础软泥攻击者"),
        ("monster_sw_scenario_water_defense_maned_boar", "水鬃毛野猪", "Maned Boar", "Water", "Defense", "Tank", "Front", "weight_tank", "skill_sw_maned_boar_1,skill_sw_maned_boar_2,skill_sw_maned_boar_3", 2325, 136, 93, "主线关卡敌方小怪，银星鬃毛野猪"),
        ("monster_sw_scenario_water_support_mimick", "水宝箱怪", "Mimic", "Water", "Support", "Support", "Back", "weight_support", "skill_sw_monster_bite", 1180, 860, 1460, "主线关卡敌方小怪，伪装宝箱型干扰者"),
        ("monster_sw_scenario_water_defense_surprise_box", "水惊喜箱", "Surprise Box", "Water", "Defense", "Tank", "Front", "weight_tank", "skill_sw_surprise_box_1,skill_sw_surprise_box_2,skill_sw_surprise_box_3", 2280, 91, 92, "主线关卡敌方小怪，银星机关箱"),
        ("monster_sw_scenario_fire_defense_sandman", "火沙人", "Sandman", "Fire", "Defense", "Tank", "Front", "weight_tank", "skill_sw_monster_gust_of_sand", 1380, 900, 1220, "主线关卡敌方小怪，沙尘凝成的前排"),
        ("monster_sw_scenario_fire_attack_battle_scorpion", "火战斗蝎子", "Battle Scorpion", "Fire", "Attack", "Damage", "Back", "weight_damage", "skill_sw_monster_claw_attack", 900, 1450, 1150, "主线关卡敌方小怪，尾刺突袭型输出"),
        ("monster_sw_scenario_fire_defense_maned_boar", "火鬃毛野猪", "Maned Boar", "Fire", "Defense", "Tank", "Front", "weight_tank", "skill_sw_maned_boar_1,skill_sw_maned_boar_2,skill_sw_maned_boar_3", 2220, 139, 93, "主线关卡敌方小怪，银星鬃毛野猪"),
        ("monster_sw_scenario_fire_support_mischievous_bat", "火恶作剧蝙蝠", "Mischievous Bat", "Fire", "Support", "Support", "Back", "weight_support", "skill_sw_monster_body_bump,skill_sw_monster_ultrasonic_wave", 980, 1020, 1500, "主线关卡敌方小怪，飞行骚扰型辅助"),
        ("monster_sw_scenario_fire_attack_monster_flower", "火怪物花", "Monster Flower", "Fire", "Attack", "Damage", "Back", "weight_damage", "skill_sw_monster_flower_1,skill_sw_monster_flower_2,skill_sw_monster_flower_3", 2640, 133, 95, "主线关卡敌方小怪，银星怪物花"),
        ("monster_sw_scenario_fire_defense_surprise_box", "火惊喜箱", "Surprise Box", "Fire", "Defense", "Tank", "Front", "weight_tank", "skill_sw_surprise_box_1,skill_sw_surprise_box_2,skill_sw_surprise_box_3", 2415, 106, 92, "主线关卡敌方小怪，银星机关箱"),
        ("monster_sw_scenario_wind_defense_forest_keeper", "风森林守卫", "Forest Keeper", "Wind", "Defense", "Tank", "Front", "weight_tank", "skill_sw_monster_splinter_attack", 1460, 800, 1240, "主线关卡敌方小怪，森林守卫型前排"),
        ("monster_sw_scenario_wind_defense_maned_boar", "风鬃毛野猪", "Maned Boar", "Wind", "Defense", "Tank", "Front", "weight_tank", "skill_sw_maned_boar_1,skill_sw_maned_boar_2,skill_sw_maned_boar_3", 2280, 145, 93, "主线关卡敌方小怪，银星鬃毛野猪"),
        ("monster_sw_scenario_wind_attack_monster_flower", "风怪物花", "Monster Flower", "Wind", "Attack", "Damage", "Back", "weight_damage", "skill_sw_monster_spore_shoot", 920, 1360, 1220, "主线关卡敌方小怪，藤蔓抽击型输出"),
        ("monster_sw_scenario_wind_support_mushroom", "风蘑菇", "Mushroom", "Wind", "Support", "Support", "Back", "weight_support", "skill_sw_monster_spore_throw", 1240, 820, 1440, "主线关卡敌方小怪，孢子干扰型辅助"),
        ("monster_sw_scenario_wind_defense_surprise_box", "风惊喜箱", "Surprise Box", "Wind", "Defense", "Tank", "Front", "weight_tank", "skill_sw_surprise_box_1,skill_sw_surprise_box_2,skill_sw_surprise_box_3", 2220, 103, 92, "主线关卡敌方小怪，银星机关箱"),
        ("monster_sw_scenario_dark_attack_monster_flower", "暗怪物花", "Monster Flower", "Dark", "Attack", "Damage", "Back", "weight_damage", "skill_sw_monster_flower_1,skill_sw_monster_flower_2,skill_sw_monster_flower_3", 2730, 118, 95, "主线关卡敌方精英小怪，银星怪物花"),
        ("monster_sw_scenario_dark_defense_surprise_box", "暗惊喜箱", "Surprise Box", "Dark", "Defense", "Tank", "Front", "weight_tank", "skill_sw_surprise_box_1,skill_sw_surprise_box_2,skill_sw_surprise_box_3", 2505, 88, 92, "主线关卡敌方精英小怪，银星机关箱"),
        ("monster_sw_scenario_light_defense_low_elemental", "光低阶元素", "Low Elemental", "Light", "Defense", "Tank", "Front", "weight_tank", "skill_sw_monster_sacred_water,skill_sw_monster_crushing_rocks", 1450, 820, 1230, "主线关卡敌方精英小怪，低阶元素体"),
        ("monster_sw_scenario_light_defense_surprise_box", "光惊喜箱", "Surprise Box", "Light", "Defense", "Tank", "Front", "weight_tank", "skill_sw_surprise_box_1,skill_sw_surprise_box_2,skill_sw_surprise_box_3", 2460, 97, 92, "主线关卡敌方精英小怪，银星机关箱"),
        ("monster_sw_scenario_light_support_ghost", "光幽灵", "Ghost", "Light", "Support", "Support", "Back", "weight_support", "skill_sw_monster_bully", 1100, 900, 1500, "主线关卡敌方精英小怪，漂浮干扰者"),
        ("monster_sw_scenario_dark_attack_skull_soldier", "暗骷髅士兵", "Skull Soldier", "Dark", "Attack", "Damage", "Back", "weight_damage", "skill_sw_monster_slashing_air,skill_sw_monster_spinning_slash", 960, 1400, 1140, "主线关卡敌方精英小怪，亡骸士兵"),
        ("monster_sw_scenario_dark_support_mimick", "暗宝箱怪", "Mimic", "Dark", "Support", "Support", "Back", "weight_support", "skill_sw_monster_bite", 1120, 960, 1420, "主线关卡敌方精英小怪，伪装宝箱型干扰者"),
    ]
    scenario_monster_original_stats = {
        "monster_sw_scenario_water_defense_horned_frog": (1500, 68, 100, 8235, 373, 100, "Defense"),
        "monster_sw_scenario_water_attack_slime": (900, 60, 102, 4935, 329, 102, "Defense"),
        "monster_sw_scenario_water_defense_maned_boar": (2325, 136, 93, 8400, 494, 93, "Defense"),
        "monster_sw_scenario_water_support_mimick": (1050, 66, 86, 5760, 362, 86, "Support"),
        "monster_sw_scenario_water_defense_surprise_box": (2280, 91, 92, 8235, 329, 92, "Defense"),
        "monster_sw_scenario_fire_defense_sandman": (840, 82, 102, 4605, 450, 102, "Defense"),
        "monster_sw_scenario_fire_attack_battle_scorpion": (1725, 118, 103, 6255, 428, 103, "Defense"),
        "monster_sw_scenario_fire_defense_maned_boar": (2220, 139, 93, 8070, 505, 93, "Defense"),
        "monster_sw_scenario_fire_support_mischievous_bat": (1770, 194, 105, 6420, 703, 105, "Attack"),
        "monster_sw_scenario_fire_attack_monster_flower": (2640, 133, 95, 9555, 483, 95, "Defense"),
        "monster_sw_scenario_fire_defense_surprise_box": (2415, 106, 92, 8730, 384, 92, "Defense"),
        "monster_sw_scenario_wind_defense_forest_keeper": (1110, 72, 88, 6090, 395, 88, "Defense"),
        "monster_sw_scenario_wind_defense_maned_boar": (2280, 145, 93, 8235, 527, 93, "Defense"),
        "monster_sw_scenario_wind_attack_monster_flower": (2685, 121, 95, 9720, 439, 95, "Defense"),
        "monster_sw_scenario_wind_support_mushroom": (1380, 90, 104, 7575, 494, 104, "Support"),
        "monster_sw_scenario_wind_defense_surprise_box": (2220, 103, 92, 8070, 373, 92, "Defense"),
        "monster_sw_scenario_dark_attack_monster_flower": (2730, 118, 95, 9885, 428, 95, "Defense"),
        "monster_sw_scenario_dark_defense_surprise_box": (2505, 88, 92, 9060, 318, 92, "Defense"),
        "monster_sw_scenario_light_defense_low_elemental": (1170, 120, 100, 6420, 659, 100, "Support"),
        "monster_sw_scenario_light_defense_surprise_box": (2460, 97, 92, 8895, 351, 92, "Defense"),
        "monster_sw_scenario_light_support_ghost": (1260, 98, 101, 6915, 538, 101, "Support"),
        "monster_sw_scenario_dark_attack_skull_soldier": (1995, 130, 99, 7245, 472, 99, "Defense"),
        "monster_sw_scenario_dark_support_mimick": (1110, 74, 86, 6090, 406, 86, "Support"),
    }
    sw_monster_skill_order = [
        "skill_sw_monster_jump_attack",
        "skill_sw_monster_jump_slam",
        "skill_sw_monster_bite",
        "skill_sw_monster_gust_of_sand",
        "skill_sw_monster_claw_attack",
        "skill_sw_monster_body_bump",
        "skill_sw_monster_ultrasonic_wave",
        "skill_sw_monster_splinter_attack",
        "skill_sw_monster_spore_shoot",
        "skill_sw_monster_spore_throw",
        "skill_sw_maned_boar_1",
        "skill_sw_maned_boar_2",
        "skill_sw_maned_boar_3",
        "skill_sw_monster_flower_1",
        "skill_sw_monster_flower_2",
        "skill_sw_monster_flower_3",
        "skill_sw_surprise_box_1",
        "skill_sw_surprise_box_2",
        "skill_sw_surprise_box_3",
        "skill_sw_monster_sacred_water",
        "skill_sw_monster_crushing_rocks",
        "skill_sw_monster_bully",
        "skill_sw_monster_slashing_air",
        "skill_sw_monster_spinning_slash",
    ]

    def make_fixed_sw_monster_skills(raw_skill_ids):
        result = [skill_id for skill_id in raw_skill_ids.split(",") if skill_id]
        start = 0
        if result and result[0] in sw_monster_skill_order:
            start = sw_monster_skill_order.index(result[0]) + 1
        cursor = 0
        while len(result) < 3 and cursor < len(sw_monster_skill_order) * 2:
            candidate = sw_monster_skill_order[(start + cursor) % len(sw_monster_skill_order)]
            if candidate not in result:
                result.append(candidate)
            cursor += 1
        return ",".join(result[:3])

    scenario_monster_rows = []
    for monster_id, name, en_name, element, profession, role, default_row, weight, template_skills, hp_max, atk_max, spd_max, comment in scenario_monsters:
        base_hp, base_atk, base_spd, hp_max, atk_max, spd_max, profession = scenario_monster_original_stats[monster_id]
        base_def, def_max = ORIGINAL_DEFENSE_ARCHIVE.get(monster_id, (base_atk, atk_max))
        base_spd = spd_max
        role = "Tank" if profession == "Defense" else ("Damage" if profession == "Attack" else "Support")
        default_row = "Front" if profession == "Defense" else "Back"
        weight = "weight_tank" if profession == "Defense" else ("weight_damage" if profession == "Attack" else "weight_support")
        name_id = f"TXT_{monster_id.upper()}_NAME"
        desc_id = f"TXT_{monster_id.upper()}_DESC"
        template_skills = make_fixed_sw_monster_skills(template_skills)
        guaranteed_skills = template_skills
        text_rows.append([name_id, name, en_name, "魔灵主线怪物名称"])
        text_rows.append([desc_id, f"{name}，主线关卡敌方单位。", comment, "魔灵主线怪物描述"])
        scenario_monster_rows.append(add_character_model(
            monster_id,
            name_id,
            name_id,
            desc_id,
            True,
            role,
            profession,
            element,
            f"portrait_{monster_id}",
            default_row,
            template_skills,
            guaranteed_skills,
            weight,
            hp_max,
            atk_max,
            spd_max,
            comment,
            base_hp=base_hp,
            base_atk=base_atk,
            base_def=base_def,
            base_spd=base_spd,
            def_max=def_max))

    characters = sw_character_rows + scenario_monster_rows

    chapter_player_obtainable_extra_families = {
        "battle_mammoth",
        "charger_shark",
        "dryad",
        "frankenstein",
        "martial_artist",
        "mermaid",
        "mummy",
    }

    def refresh_player_obtainable_flags_from_generated_characters():
        families = {}
        for character in characters:
            if character[IDX_IS_MONSTER] != "false" or character[IDX_ENABLED] != "true":
                continue
            family_key = character_family_key(character[IDX_ID])
            if family_key in collab_families:
                continue
            families.setdefault(family_key, []).append(character)

        quality_rank = {"R": 1, "SR": 2, "SSR": 3, "UR": 4, "LE": 5, "SP": 6}
        families_by_quality = {"R": [], "SR": [], "SSR": [], "UR": []}
        for family_key, family_characters in families.items():
            core_characters = [
                character for character in family_characters
                if character[IDX_ELEMENT] in ("Water", "Fire", "Wind")
            ] or family_characters
            quality_counts = Counter(character[IDX_QUALITY] for character in core_characters)
            main_quality = sorted(
                quality_counts.items(),
                key=lambda item: (-item[1], quality_rank.get(item[0], 999), item[0]))[0][0]
            if main_quality in families_by_quality:
                families_by_quality[main_quality].append(family_key)

        for family_keys in families_by_quality.values():
            family_keys.sort(key=lambda key: (client_family_order_ids.get(key, 999999), key))

        r_count = len(families_by_quality["R"])
        selected = set(families_by_quality["R"])
        selected.update(families_by_quality["SR"][:r_count * 2])
        selected.update(families_by_quality["SSR"][:round(r_count * 1.5)])
        selected.update(families_by_quality["UR"][:5])
        selected.update(chapter_player_obtainable_extra_families)

        for character in characters:
            character[IDX_PLAYER_OBTAINABLE] = (
                "true"
                if character[IDX_IS_MONSTER] == "false"
                and character[IDX_ENABLED] == "true"
                and character_family_key(character[IDX_ID]) in selected
                else "false")

    refresh_player_obtainable_flags_from_generated_characters()

    monster_characters = [
        character for character in characters
        if character[IDX_IS_MONSTER] == "true" and character[IDX_ENABLED] == "true" and character[IDX_ELEMENT] in ("Water", "Fire", "Wind")
    ]
    normal_enemy_characters = [
        character for character in characters
        if character[IDX_IS_MONSTER] == "false" and character[IDX_ENEMY_POOL_ELIGIBLE] == "true" and character[IDX_ELEMENT] in ("Water", "Fire", "Wind")
    ]
    boss_characters = [
        character for character in characters
        if character[IDX_IS_MONSTER] == "false" and character[IDX_ENEMY_POOL_ELIGIBLE] == "true" and character[IDX_ELEMENT] in ("Light", "Dark")
    ]
    active_init_range_ids = {f"init_{character[IDX_ID]}" for character in characters}
    active_aptitude_range_ids = {f"apt_{character[IDX_ID]}" for character in characters}
    sheets["CharacterInitRange"] = [
        row for index, row in enumerate(sheets["CharacterInitRange"])
        if index == 0 or row[0] in active_init_range_ids
    ]
    sheets["CharacterAptitudeRange"] = [
        row for index, row in enumerate(sheets["CharacterAptitudeRange"])
        if index == 0 or row[0] in active_aptitude_range_ids
    ]
    sheets["CharacterModel"].extend(characters)

    def parse_bool(value):
        return str(value).strip().lower() == "true"

    def split_ids(value):
        return [item.strip() for item in str(value or "").split(",") if item.strip()]

    def normalize_r_sr_skill_decomposition():
        skill_rows = {row[0]: row for row in sheets["Skill"][1:]}
        owner_professions = {}
        owner_qualities = {}
        for character in characters:
            if parse_bool(character[IDX_IS_MONSTER]) or not parse_bool(character[IDX_ENABLED]):
                continue
            quality = character[IDX_QUALITY]
            if quality not in {"R", "SR", "SSR"}:
                continue
            for skill_id in split_ids(character[11]):
                if skill_id not in skill_rows:
                    continue
                owner_professions.setdefault(skill_id, set()).add(character[IDX_PROFESSION])
                owner_qualities.setdefault(skill_id, set()).add(quality)

        special_params = (
            "lifesteal",
            "self_max_hp",
            "target_max_hp",
            "debuff_bonus",
            "target_stun_bonus",
            "control_immune_bonus",
            "ally_heal",
            "speed_damage",
        )

        def row_float(value):
            try:
                return float(value or 0)
            except (TypeError, ValueError):
                return 0.0

        def chance_schedule_levels(value):
            result = set()
            for item in str(value or "").split(","):
                if ":" not in item:
                    continue
                level_text, _ = item.split(":", 1)
                try:
                    result.add(int(float(level_text)))
                except ValueError:
                    pass
            return result

        def row_logic_growth_levels(row, params):
            max_level = skill_display_max_level(row[0])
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
                    result.update(level for level in chance_schedule_levels(value) if 1 < level <= max_level)
                    continue
                match = re.search(r"_level([2-3])$", str(key))
                if match:
                    level = int(match.group(1))
                    if level <= max_level:
                        result.add(level)

            cooldowns = [row_float(row[index]) for index in range(24, 27)]
            for index in range(1, min(max_level, len(cooldowns))):
                if cooldowns[index - 1] > cooldowns[index]:
                    result.add(index + 1)
            return result

        def row_has_level_change(row, params, level):
            powers = [row_float(row[index]) for index in range(21, 24)]
            cooldowns = [row_float(row[index]) for index in range(24, 27)]
            previous_level = max(1, level - 1)
            if abs(powers[level - 1] - powers[previous_level - 1]) >= 0.005:
                return True
            if cooldowns[previous_level - 1] > cooldowns[level - 1]:
                return True
            return level in row_logic_growth_levels(row, params)

        def chance_schedule_pairs(value):
            pairs = []
            for item in str(value or "").split(","):
                if ":" not in item:
                    continue
                level_text, chance_text = item.split(":", 1)
                try:
                    pairs.append((int(float(level_text)), int(float(chance_text))))
                except ValueError:
                    pass
            return pairs

        def ensure_effect_chance_growth(row, params, level):
            effect_ids = skill_effect_ids_in_order(row[13])
            if not effect_ids:
                return False

            effect_id = next((item for item in effect_ids if item != "effect_cleanse_1"), "")
            if not effect_id:
                return False
            key = f"effect_chance_level_{effect_id}"
            pairs = chance_schedule_pairs(params.get(key, ""))
            if pairs:
                if len(pairs) > 2:
                    return False
                start_level, start_chance = pairs[0]
                final_chance = pairs[-1][1]
                if start_level <= 1 and start_chance < final_chance:
                    params[key] = f"1:{start_chance},{level}:{final_chance}"
                    return True
                return False

            final_chance = 100
            for token in [item.strip() for item in str(row[13] or "").split(",") if item.strip()]:
                _, token_effect_id, _ = split_effect_token(token)
                if token_effect_id != effect_id:
                    continue
                final_chance = effect_token_chance(token) or 100
                break
            lower_chance = max(10, min(final_chance - 10, round(final_chance * 0.6)))
            if lower_chance >= final_chance:
                return False
            params[key] = f"1:{lower_chance},{level}:{final_chance}"
            return True

        def ensure_r_sr_ssr_skill_levels_change(row, params):
            max_level = skill_display_max_level(row[0])
            if max_level <= 1:
                return
            if all(row_has_level_change(row, params, level) for level in range(2, max_level + 1)):
                return

            powers = [row_float(row[index]) for index in range(21, 24)]
            final_power = powers[max_level - 1]
            if final_power <= 0:
                return

            locked_levels = row_logic_growth_levels(row, params)
            grow_levels = [level for level in range(2, max_level + 1) if level not in locked_levels]
            if not grow_levels:
                return

            # 保留满级终态，把没有非倍率成长的等级拆成 C 类倍率台阶，避免任何等级显示“无变化”。
            base_power = max(0.01, final_power * (1.0 - 0.08 * len(grow_levels)))
            current_power = base_power
            powers[0] = current_power
            step = (final_power - base_power) / max(1, len(grow_levels))
            for level in range(2, max_level + 1):
                if level in grow_levels:
                    current_power = min(final_power, current_power + step)
                powers[level - 1] = current_power

            for offset, value in enumerate(powers):
                row[21 + offset] = round(value, 4)

        def lock_power_to_display_final_level(row):
            max_level = skill_display_max_level(row[0])
            final_power = row[21 + max_level - 1]
            for offset in range(max_level):
                row[21 + offset] = final_power

        for skill_id, professions in owner_professions.items():
            row = skill_rows[skill_id]
            skill_type = row[5]
            skill_category = row[4]
            mechanics = str(row[27] or "")
            params = parse_mechanic_params(row[28])

            if skill_category == "Active" and int(row[9] or 0) > 0:
                final_cooldown = int(row[9] or 0)
                cooldown_values = build_cooldown_level_values(skill_id, skill_category, final_cooldown)
                row[24], row[25], row[26] = cooldown_values[:3]

            if skill_category == "Active" and skill_type == "Effect" and row[6] == "Self" and not str(row[13] or "").strip():
                row[13] = "self:effect_shield_20"
                desc_text = str(row[2] or "").strip()
                if "护盾" not in desc_text:
                    row[2] = append_effect_labels_to_auto_desc(desc_text, row[13])

            fixed_special_param = any(
                key in params and not any(param_key.startswith(key + "_level") for param_key in params)
                for key in special_params
            )
            should_lock_power = (
                skill_type == "Damage" and ("Attack" in professions or fixed_special_param)
            ) or (
                skill_type == "Heal" and ("Support" in professions or "Defense" in professions)
            )
            if should_lock_power:
                lock_power_to_display_final_level(row)

            effect_ids = skill_effect_ids_in_order(row[13])
            has_lv1_effect = any(int(params.get(f"effect_unlock_{effect_id}", "1") or 1) <= 1 for effect_id in effect_ids)
            damage_special_unlocks = (
                ("LifestealDamage", "lifesteal_unlock_level", "lifesteal"),
                ("HealLowestHpAllyAfterDamage", "ally_heal_unlock_level", "ally_heal"),
                ("SelfMaxHpDamage", "self_max_hp_unlock_level", "self_max_hp"),
                ("TargetMaxHpDamage", "target_max_hp_unlock_level", "target_max_hp"),
                ("SpeedScalingDamage", "speed_damage_unlock_level", "speed_damage"),
                ("DebuffBonusDamage", "debuff_bonus_unlock_level", "debuff_bonus"),
            )
            if skill_type == "Damage" and has_lv1_effect:
                for mechanic, unlock_key, base_key in damage_special_unlocks:
                    if mechanic in mechanics and int(float(params.get(unlock_key, "1") or 1)) <= 1:
                        if base_key in params or any(key.startswith(base_key + "_level") for key in params):
                            params[unlock_key] = "3"
            if skill_type == "Damage" and not has_lv1_effect:
                lv1_specials = []
                for mechanic, unlock_key, base_key in damage_special_unlocks:
                    if mechanic not in mechanics:
                        continue
                    if base_key not in params and not any(key.startswith(base_key + "_level") for key in params):
                        continue
                    if int(float(params.get(unlock_key, "1") or 1)) <= 1:
                        lv1_specials.append((unlock_key, base_key))
                for unlock_key, _ in lv1_specials[1:]:
                    params[unlock_key] = "3"

            if skill_id == "skill_sw_water_fairy_1":
                params["effect_chance_level_effect_stun_1"] = "1:60,3:100"
            if skill_id in {
                "skill_sw_auto_water_epikion_priest_1",
                "skill_sw_auto_fire_epikion_priest_1",
                "skill_sw_auto_wind_epikion_priest_1",
                "skill_sw_auto_dark_epikion_priest_1",
            }:
                params["lifesteal_unlock_level"] = "1"
                params["self_max_hp_unlock_level"] = "3"
            if skill_id in {"skill_sw_fire_living_armor_1", "skill_sw_fire_living_armor_2"}:
                params["self_max_hp_unlock_level"] = "1"
            if skill_id == "skill_sw_fire_living_armor_3" and "SelfMaxHpDamage" in mechanics:
                mechanics = ",".join(item for item in split_ids(mechanics) if item != "SelfMaxHpDamage")
                row[27] = mechanics
            if skill_id == "skill_sw_auto_light_howl_3":
                mechanic_items = split_ids(mechanics)
                if "HealLowestHpAllyAfterDamage" not in mechanic_items:
                    mechanic_items.append("HealLowestHpAllyAfterDamage")
                mechanics = ",".join(mechanic_items)
                row[27] = mechanics
            if skill_id == "skill_sw_auto_fire_harg_3":
                mechanic_items = split_ids(mechanics)
                if "PassiveHealBoost" not in mechanic_items:
                    mechanic_items.append("PassiveHealBoost")
                mechanics = ",".join(mechanic_items)
                row[27] = mechanics
            params = move_active_final_level_logic_off_cooldown(
                row[0],
                row[4],
                params,
                (row[24], row[25], row[26], row[26]),
            )
            for level in range(2, skill_display_max_level(skill_id) + 1):
                if not row_has_level_change(row, params, level):
                    ensure_effect_chance_growth(row, params, level)
            ensure_r_sr_ssr_skill_levels_change(row, params)
            row[28] = format_mechanic_params(params)
            compact_skill_row_to_display_max(row)

    normalize_r_sr_skill_decomposition()
    verdehile_skill = skill_rows_by_id.get("skill_sw_verdehile_3")
    if verdehile_skill:
        verdehile_skill[7] = 0.18
        verdehile_skill[21] = 0.12
        verdehile_skill[22] = 0.15
        verdehile_skill[23] = 0.18
        verdehile_skill[24] = 0
        compact_skill_row_to_display_max(verdehile_skill)
        verdehile_skill[7] = 0.18
        verdehile_skill[21] = 0.12
        verdehile_skill[22] = 0.15
        verdehile_skill[23] = 0.18
        verdehile_params = parse_mechanic_params(verdehile_skill[28])
        verdehile_params["desc_param_1"] = "12%"
        verdehile_params["desc_param_1_level2"] = "15%"
        verdehile_params["desc_param_1_level3"] = "18%"
        verdehile_params.pop("desc_param_1_level4", None)
        verdehile_skill[28] = format_mechanic_params(verdehile_params)
    ardella_skill = skill_rows_by_id.get("skill_sw_auto_wind_magical_archer_3")
    if ardella_skill:
        ardella_skill[7] = 0.25
        ardella_skill[21] = 0.15
        ardella_skill[22] = 0.20
        ardella_skill[23] = 0.25

    def apply_original_multiplier_anchors_to_local_skills():
        skill_rows = {row[0]: row for row in sheets["Skill"][1:]}
        formulas_by_skill_id = {}
        refs_by_character = {}
        for row in sheets["OriginalFinalFormReference"][1:]:
            refs_by_character.setdefault(str(row[0]), {})[int(row[6] or 0)] = str(row[9] or "")

        for character in characters:
            refs = refs_by_character.get(character[IDX_ID])
            if not refs:
                continue
            skill_ids = split_ids(character[IDX_TEMPLATE_SKILL_IDS])
            for slot, skill_id in enumerate(skill_ids[:3], start=1):
                formula = refs.get(slot)
                if formula:
                    formulas_by_skill_id.setdefault(skill_id, formula)

        for skill_id, formula in formulas_by_skill_id.items():
            row = skill_rows.get(skill_id)
            if not row or row[5] != "Damage":
                continue
            attack_anchor = original_formula_attack_power({"multiplier_formula": formula})
            if attack_anchor <= 0:
                continue
            final_anchor = scale_skill_damage_power(scale_attack_power(attack_anchor))
            max_level = skill_display_max_level(skill_id)
            old_final = float(row[20 + max_level] or 0)
            if old_final <= 0:
                power_levels = [final_anchor, final_anchor, final_anchor]
            else:
                scale = final_anchor / old_final
                power_levels = [
                    round(float(row[21] or 0) * scale, 4),
                    round(float(row[22] or 0) * scale, 4),
                    round(float(row[23] or 0) * scale, 4),
                ]
                power_levels[max_level - 1] = final_anchor
            row[21], row[22], row[23] = power_levels[:3]
            row[7] = row[20 + max_level]

            formula_mechanics, formula_params = original_formula_mechanic_params({"multiplier_formula": formula})
            if formula_mechanics:
                mechanics = split_ids(row[27])
                for mechanic in formula_mechanics:
                    if mechanic not in mechanics:
                        mechanics.append(mechanic)
                row[27] = ",".join(mechanics)
                row[28] = merge_mechanic_params_prefer_existing(row[28], format_mechanic_params(formula_params))

    apply_original_multiplier_anchors_to_local_skills()

    def apply_starter_core_skill_strength_tuning():
        skill_rows = {row[0]: row for row in sheets["Skill"][1:]}

        def set_power_levels(skill_id, values):
            row = skill_rows.get(skill_id)
            if not row:
                return
            row[21], row[22], row[23] = values
            row[7] = values[skill_display_max_level(skill_id) - 1]

        def merge_params(skill_id, params_text):
            row = skill_rows.get(skill_id)
            if row:
                row[28] = merge_mechanic_params_prefer_existing(params_text, row[28])

        # 初始五人按角色总技能 EV 回拉到同品质中位线附近；不改技能效果结构，只调数值和审核触发覆盖。
        set_power_levels("skill_sw_wind_vagabond_1", (0.60, 0.62, 0.64))
        merge_params("skill_sw_wind_vagabond_1", "self_max_hp=0.025;self_max_hp_unlock_level=3;effect_chance_level_effect_def_down_35=1:55,2:80")

        set_power_levels("skill_sw_wind_vagabond_2", (0.52, 0.46, 0.36))
        merge_params("skill_sw_wind_vagabond_2", "assist_power=0.50;assist_trigger=0.42;assist_hits=2;assist_hits_unlock_level=2;atk_down_chance=0.70;atk_down_unlock_level=3;self_max_hp_level1=0.012;self_max_hp_unlock_level=1")

        set_power_levels("skill_sw_wind_vagabond_3", (0.34, 0.36, 0.38))
        merge_params("skill_sw_wind_vagabond_3", "assist_power=0.32;assist_trigger=0.24;gauge_zero_unlock_level=2;taunt_unlock_level=3;self_max_hp_level1=0.014;self_max_hp_unlock_level=1")

        set_power_levels("skill_sw_fire_hellhound_1", (1.00, 1.06, 1.12))
        merge_params("skill_sw_fire_hellhound_1", "lifesteal_unlock_level=3;lifesteal_level3=0.18;effect_chance_level_effect_spd_down_30=1:45,2:70")

        set_power_levels("skill_sw_fire_hellhound_2", (1.00, 1.05, 1.10))

        set_power_levels("skill_sw_auto_water_warbear_1", (1.10, 1.12, 1.03))
        merge_params("skill_sw_auto_water_warbear_1", "self_max_hp=0.035;self_max_hp_unlock_level=3;effect_chance_level_effect_gauge_down_25=1:50,2:85")

        set_power_levels("skill_sw_auto_water_warbear_2", (0.22, 0.23, 0.20))
        set_power_levels("skill_sw_auto_water_warbear_3", (0.40, 0.44, 0.46))

        set_power_levels("skill_sw_shannon_1", (1.05, 1.02, 0.72))
        merge_params("skill_sw_shannon_1", "effect_chance_level_effect_atk_down_30=1:65,3:75")

        set_power_levels("skill_sw_shannon_2", (0.30, 0.25, 0.12))
        set_power_levels("skill_sw_shannon_3", (0.00, 0.00, 0.00))

        set_power_levels("skill_sw_auto_water_imp_1", (0.96, 1.04, 1.16))
        set_power_levels("skill_sw_auto_water_imp_2", (1.20, 1.34, 1.48))
        set_power_levels("skill_sw_auto_water_imp_3", (1.30, 1.00, 0.72))

    apply_starter_core_skill_strength_tuning()

    def apply_priority_fail_skill_strength_tuning():
        skill_rows = {row[0]: row for row in sheets["Skill"][1:]}

        def set_power_levels(skill_id, values):
            row = skill_rows.get(skill_id)
            if not row:
                return
            row[21], row[22], row[23] = values
            row[7] = values[skill_display_max_level(skill_id) - 1]

        # 剩余 FAIL 的单体定向修正；只调技能倍率，不动机制、效果和冷却。
        set_power_levels("skill_sw_auto_dark_kobold_bomber_3", (1.11, 1.11, 1.11))
        set_power_levels("skill_sw_auto_dark_nine_tailed_fox_3", (4.80, 4.80, 4.80))
        set_power_levels("skill_sw_auto_light_bounty_hunter_2", (2.05, 2.05, 2.05))
        set_power_levels("skill_sw_auto_light_bounty_hunter_3", (2.35, 2.35, 2.35))
        set_power_levels("skill_sw_auto_dark_succubus_3", (0.82, 0.82, 0.82))
        set_power_levels("skill_sw_auto_dark_fairy_2", (1.35, 1.35, 1.35))
        set_power_levels("skill_sw_auto_fire_drunken_master_3", (2.15, 2.15, 2.15))
        set_power_levels("skill_sw_auto_fire_nine_tailed_fox_3", (1.62, 1.62, 1.62))
        set_power_levels("skill_sw_naomi_1", (0.93, 1.02, 1.02))
        set_power_levels("skill_sw_naomi_2", (1.28, 1.28, 1.28))
        set_power_levels("skill_sw_naomi_3", (0.44, 0.52, 0.60))

    def skill_levels_for_budget_audit(character_level):
        return (
            3 if character_level >= 50 else 2 if character_level >= 20 else 1,
            3 if character_level >= 60 else 2 if character_level >= 30 else 1,
            2 if character_level >= 40 else 1 if character_level >= 10 else 0,
        )

    def skill_budget_frequency(skill_row, slot_index, level):
        if not skill_row or level <= 0:
            return 0.0
        if skill_row[4] == "Passive":
            return 1.0
        base_frequency = (1.0, 0.60, 0.45)[slot_index]
        cooldown = skill_budget_level_value(skill_row, "Cooldown", level)
        if cooldown <= 0:
            return base_frequency
        return round(base_frequency * max(0.55, min(1.15, math.sqrt(3.0 / (cooldown + 1.0)))), 4)

    def collect_character_skill_budget_audit_items():
        raw_rows = []
        totals_by_quality_level = {}

        for character in characters:
            if (
                character[IDX_ENABLED] != "true"
                or character[IDX_IS_MONSTER] == "true"
                or character[IDX_PLAYER_OBTAINABLE] != "true"
            ):
                continue
            skill_ids = split_ids(character[IDX_TEMPLATE_SKILL_IDS])[:3]
            if len(skill_ids) != 3:
                continue
            for audit_level in SKILL_BUDGET_AUDIT_LEVELS:
                skill_levels = skill_levels_for_budget_audit(audit_level)
                skill_cells = []
                total_ev = 0.0
                reasons = []
                for slot_index, skill_id in enumerate(skill_ids):
                    skill_row = skill_rows_by_id.get(skill_id)
                    skill_level = skill_levels[slot_index]
                    skill_ev = calculate_skill_budget_ev(
                        skill_row,
                        skill_level,
                        skill_effect_duration_by_id,
                        lasting_effect_ids,
                    )
                    frequency = skill_budget_frequency(skill_row, slot_index, skill_level)
                    weighted_ev = round(skill_ev * frequency, 2)
                    if skill_level <= 0:
                        reasons.append(f"技能{slot_index + 1}未解锁")
                    skill_cells.extend([skill_id, skill_ev, frequency, weighted_ev])
                    total_ev += weighted_ev

                total_ev = round(total_ev, 2)
                key = (character[IDX_QUALITY], audit_level)
                totals_by_quality_level.setdefault(key, []).append(total_ev)
                raw_rows.append({
                    "character": character,
                    "audit_level": audit_level,
                    "skill_cells": skill_cells,
                    "total_ev": total_ev,
                    "reasons": reasons,
                    "key": key,
                })

        targets = {
            key: round(statistics.median(values), 2)
            for key, values in totals_by_quality_level.items()
            if values
        }
        return raw_rows, targets

    def classify_skill_budget_exception(character, skill_ids):
        categories = []
        has_direct_power = False
        strong_effect_count = 0
        for skill_id in skill_ids[:3]:
            row = skill_rows_by_id.get(skill_id)
            if not row:
                continue
            skill_type = str(row[5] or "")
            target_type = str(row[6] or "")
            power_source = str(row[20] or "")
            mechanics = {item.strip() for item in str(row[27] or "").split(",") if item.strip()}
            effect_ids = {split_effect_token(token.strip())[1] for token in str(row[13] or "").split(",") if token.strip()}

            if skill_type == "Damage" or power_source in {"Attack", "SelfHp", "TargetHp"}:
                has_direct_power = True
            if mechanics & {"BombDetonate", "Bomb", "DelayedDamage"}:
                categories.append("BombOrDelayedBurst")
            if mechanics & {"CounterAttack", "TeamUp", "AssistAttack", "FollowUpAttack"} or skill_type.startswith("PassiveSwWindVagabond"):
                categories.append("CounterAssistFollowUp")
            if mechanics & {"SelfMaxHpDamage", "TargetMaxHpDamage", "MissingHpDamage", "TargetMissingHpDamage", "TargetHalfHpBonusDamage"} or power_source in {"SelfHp", "TargetHp"}:
                categories.append("HpScaling")
            if mechanics & {"Revive", "Endure", "Invincible", "Immortality"} or effect_ids & {"effect_revive", "effect_endure", "effect_invincible"}:
                categories.append("SurvivalSpecial")
            if mechanics & {"IgnoreDamageReduction", "GuaranteedCrit", "KillExtraTurn", "SpeedScalingDamage", "DebuffBonusDamage"}:
                categories.append("BurstSpecial")
            if effect_ids & {"effect_stun", "effect_skill_block", "effect_gauge_down", "effect_gauge_up", "effect_spd_down_30"}:
                strong_effect_count += 1
            if target_type in {"AllEnemy", "RandomEnemy"} and effect_ids & {"effect_stun", "effect_skill_block", "effect_gauge_down"}:
                categories.append("StrongControl")
            if target_type in {"AllAlly", "SingleAlly", "LowestHpAlly", "Self"} and (
                skill_type in {"Heal", "Buff"} or effect_ids & {"effect_shield", "effect_immunity", "effect_invincible", "effect_endure", "effect_regen_10"}
            ):
                categories.append("StrongSupport")

        if strong_effect_count >= 2:
            categories.append("EffectStack")
        unique_categories = []
        for category in categories:
            if category not in unique_categories:
                unique_categories.append(category)
        if unique_categories:
            return ",".join(unique_categories), "保留原作特色机制，进入特例复核，不用全局倍率硬压"
        if has_direct_power:
            return "PurePowerCurve", "无明确特色机制，按纯倍率/等级曲线继续小批量复核"
        if character[IDX_PROFESSION] == "Support":
            return "SupportUtility", "辅助技能 EV 可能低估实战价值，需结合队伍实战复核"
        return "Unclassified", "未识别到可解释机制，优先人工复核"

    def apply_unique_skill_budget_autoscale():
        skill_rows = {row[0]: row for row in sheets["Skill"][1:]}
        skill_owner_counts = Counter()
        eligible_characters = [
            character for character in characters
            if character[IDX_ENABLED] == "true"
            and character[IDX_IS_MONSTER] != "true"
            and character[IDX_PLAYER_OBTAINABLE] == "true"
            and character[IDX_ID] not in SKILL_BUDGET_STARTER_CORE_IDS
        ]
        for character in eligible_characters:
            for skill_id in split_ids(character[IDX_TEMPLATE_SKILL_IDS])[:3]:
                skill_owner_counts[skill_id] += 1

        for _ in range(2):
            raw_rows, targets = collect_character_skill_budget_audit_items()
            rows_by_character = {}
            for item in raw_rows:
                rows_by_character.setdefault(item["character"][IDX_ID], []).append(item)

            for character in eligible_characters:
                character_rows = rows_by_character.get(character[IDX_ID], [])
                ratios = []
                for item in character_rows:
                    target_ev = targets.get(item["key"], item["total_ev"])
                    total_ev = item["total_ev"]
                    if target_ev <= 0 or total_ev <= 0:
                        continue
                    deviation = abs(total_ev - target_ev) / target_ev
                    if deviation <= 0.08:
                        continue
                    ratios.append(target_ev / total_ev)
                if not ratios:
                    continue

                scale = statistics.median(ratios)
                scale = max(0.45, min(1.35, scale))
                if 0.96 <= scale <= 1.04:
                    continue

                for skill_id in split_ids(character[IDX_TEMPLATE_SKILL_IDS])[:3]:
                    if skill_owner_counts.get(skill_id, 0) != 1:
                        continue
                    row = skill_rows.get(skill_id)
                    if not row:
                        continue
                    skill_type = str(row[5] or "")
                    power_source = str(row[20] or "")
                    if not (
                        skill_type == "Damage"
                        or skill_type == "Heal"
                        or skill_type.startswith("Passive")
                        or power_source in {"Attack", "TargetHp", "SelfHp", "Passive"}
                    ):
                        continue
                    for index in (21, 22, 23):
                        try:
                            old_value = float(row[index] or 0)
                        except (TypeError, ValueError):
                            old_value = 0
                        if old_value > 0:
                            row[index] = round(old_value * scale, 4)
                    row[7] = row[20 + skill_display_max_level(skill_id)]

    apply_unique_skill_budget_autoscale()
    apply_priority_fail_skill_strength_tuning()

    def apply_unique_skill_budget_curve_autoscale():
        skill_rows = {row[0]: row for row in sheets["Skill"][1:]}
        skill_owner_counts = Counter()
        eligible_characters = [
            character for character in characters
            if character[IDX_ENABLED] == "true"
            and character[IDX_IS_MONSTER] != "true"
            and character[IDX_PLAYER_OBTAINABLE] == "true"
            and character[IDX_ID] not in SKILL_BUDGET_STARTER_CORE_IDS
        ]
        for character in eligible_characters:
            for skill_id in split_ids(character[IDX_TEMPLATE_SKILL_IDS])[:3]:
                skill_owner_counts[skill_id] += 1

        power_level_index = {1: 21, 2: 22, 3: 23}
        for _ in range(3):
            raw_rows, targets = collect_character_skill_budget_audit_items()
            for item in raw_rows:
                character = item["character"]
                if character not in eligible_characters:
                    continue
                target_ev = targets.get(item["key"], item["total_ev"])
                total_ev = item["total_ev"]
                if target_ev <= 0 or total_ev <= 0:
                    continue
                deviation = abs(total_ev - target_ev) / target_ev
                if deviation <= 0.08:
                    continue
                scale = max(0.60, min(1.45, target_ev / total_ev))
                if 0.96 <= scale <= 1.04:
                    continue

                skill_ids = split_ids(character[IDX_TEMPLATE_SKILL_IDS])[:3]
                skill_levels = skill_levels_for_budget_audit(item["audit_level"])
                for slot_index, skill_id in enumerate(skill_ids):
                    skill_level = skill_levels[slot_index] if slot_index < len(skill_levels) else 0
                    if skill_level <= 0 or skill_owner_counts.get(skill_id, 0) != 1:
                        continue
                    row = skill_rows.get(skill_id)
                    if not row:
                        continue
                    skill_type = str(row[5] or "")
                    power_source = str(row[20] or "")
                    if not (
                        skill_type == "Damage"
                        or skill_type == "Heal"
                        or skill_type.startswith("Passive")
                        or power_source in {"Attack", "TargetHp", "SelfHp", "Passive"}
                    ):
                        continue
                    index = power_level_index.get(min(skill_level, 3))
                    try:
                        old_value = float(row[index] or 0)
                    except (TypeError, ValueError):
                        old_value = 0
                    if old_value <= 0:
                        continue
                    adjusted = round(old_value * scale, 4)
                    row[index] = adjusted
                    row[7] = row[20 + skill_display_max_level(skill_id)]

    def build_character_skill_budget_audit_rows():
        raw_rows, targets = collect_character_skill_budget_audit_items()
        for item in raw_rows:
            character = item["character"]
            skill_ids = split_ids(character[IDX_TEMPLATE_SKILL_IDS])[:3]
            target_ev = targets.get(item["key"], item["total_ev"])
            deviation = 0.0 if target_ev <= 0 else (item["total_ev"] - target_ev) / target_ev
            abs_deviation = abs(deviation)
            is_starter_core = character[IDX_ID] in SKILL_BUDGET_STARTER_CORE_IDS
            exception_category, exception_policy = classify_skill_budget_exception(character, skill_ids)
            if item["audit_level"] < 10 and any(reason == "技能3未解锁" for reason in item["reasons"]):
                exception_category = "UnlockCurveReview" if exception_category in {"PurePowerCurve", "Unclassified"} else f"{exception_category},UnlockCurveReview"
                exception_policy = "3技能未解锁造成早期曲线偏差，优先结合早期实战节奏复核，不用全局倍率硬压"
            if is_starter_core and abs_deviation > 0.08:
                status = "WARN_STARTER"
            elif abs_deviation <= 0.10:
                status = "PASS"
            elif abs_deviation <= 0.18:
                status = "WARN"
            elif exception_category not in {"PurePowerCurve", "Unclassified"}:
                status = "FEATURE_WARN" if abs_deviation <= 0.35 else "FEATURE_REVIEW"
            else:
                status = "FAIL"
            if not item["reasons"]:
                if deviation > 0:
                    item["reasons"].append("高于同品质同等级技能总EV中位数")
                elif deviation < 0:
                    item["reasons"].append("低于同品质同等级技能总EV中位数")
                else:
                    item["reasons"].append("贴近同品质同等级技能总EV中位数")
            sheets["CharacterSkillBudgetAudit"].append([
                character[IDX_ID],
                character[IDX_QUALITY],
                character[IDX_PROFESSION],
                character[IDX_ELEMENT],
                item["audit_level"],
                *item["skill_cells"],
                item["total_ev"],
                target_ev,
                round(deviation * 100.0, 2),
                status,
                "true" if is_starter_core else "false",
                exception_category,
                exception_policy,
                "；".join(item["reasons"]),
                "角色3技能总EV审核；旧单技能EV只作为组件计价器，不自动改动技能数值",
            ])

    build_character_skill_budget_audit_rows()

    chat_lines = {
        "char_sw_dark_ifrit_veromos": ["清掉减益，再往上走。", "塔里的黑暗也会被驯服。"],
        "char_sw_light_fairy_queen_fran": ["别急，我会把队伍拉回来。", "光还够用。"],
        "char_sw_light_inugami": ["我会先撕开防线。", "治疗窗口不会错过。"],
        "char_sw_fire_inugami": ["我闻到弱点了。", "倒下一个，就继续下一个。"],
        "char_sw_wind_griffon": ["速度就是战术。", "先手拿到，局面就稳。"],
    }
    for character in characters:
        char_id = character[IDX_ID]
        if char_id not in chat_lines:
            chat_lines[char_id] = ["继续向上。", "这一层还没结束。"]

    for char_id, lines in chat_lines.items():
        for index, line in enumerate(lines, start=1):
            text_rows.append([f"TXT_CHAT_{char_id.upper()}_{index}", line, "", "角色闲聊"])

    family_battle_chat_keys = sorted({
        character_family_key(character[IDX_ID])
        for character in characters
        if character[IDX_ENABLED] == "true"
    })
    for family_key in family_battle_chat_keys:
        lines = FAMILY_BATTLE_CHAT_LINES.get(family_key, make_generic_family_battle_chat_lines(family_key))
        if len(lines) != FAMILY_BATTLE_CHAT_LINE_COUNT:
            raise ValueError(f"Family battle chat must have {FAMILY_BATTLE_CHAT_LINE_COUNT} lines: {family_key}")
        family_text_key = str(family_key).upper()
        for index, line in enumerate(lines, start=1):
            text_rows.append([
                f"TXT_FAMILY_BATTLE_CHAT_{family_text_key}_{index}",
                line,
                "",
                "家族战斗开场泡泡",
            ])

    UPGRADE_GOLD_COST_MULTIPLIER = 0.2

    def round_upgrade_gold_cost(value):
        if value < 1000:
            step = 10
        elif value < 10000:
            step = 100
        else:
            step = 1000
        return int((value + step / 2) // step * step)

    total_exp = 0
    for level in range(1, MAX_CHARACTER_LEVEL + 1):
        if level == MAX_CHARACTER_LEVEL or (level + 1) % 10 == 0:
            exp_to_next = 0
            exp_comment = "满级" if level == MAX_CHARACTER_LEVEL else "元素材料"
        else:
            gained_attribute_points = LEVEL_ONE_TOTAL_ATTRIBUTE_POINTS * (
                level_growth_multiplier(level + 1) - level_growth_multiplier(level)
            )
            raw_exp_to_next = max(0, int(round(gained_attribute_points * 10 * (level + 9) * UPGRADE_GOLD_COST_MULTIPLIER)))
            exp_to_next = round_upgrade_gold_cost(raw_exp_to_next)
            exp_comment = "升级金币"
        sheets["CharacterExp"].append([level, exp_to_next, total_exp, exp_comment])
        total_exp += exp_to_next

    qualities = [
        ("GREEN", "绿装", "#72DB84", 20),
        ("BLUE", "蓝装", "#4BA3FF", 70),
        ("PURPLE", "紫装", "#B26DFF", 180),
        ("ORANGE", "橙装", "#FF9F2E", 500),
    ]
    for i, (quality_id, name, color, gold) in enumerate(qualities, start=1):
        text_id = f"TXT_inscription_book_QUALITY_{quality_id.upper()}_NAME"
        text_rows.append([text_id, name, "", "装备品质"])
        sheets["InscriptionBookQuality"].append([quality_id, text_id, color, gold, i, "装备品质"])

    stackable_items = [
        ("item_water_dew", "露珠", "Water", "currency_water_dew", 101, "水元素角色升级材料"),
        ("item_fire_seed", "火种", "Fire", "currency_fire_seed", 102, "火元素角色升级材料"),
        ("item_wind_leaf", "绿叶", "Wind", "currency_wind_leaf", 103, "风元素角色升级材料"),
        ("item_light_sunlight", "阳光", "Light", "currency_light_sunlight", 104, "光元素角色升级材料"),
        ("item_dark_energy", "暗能", "Dark", "currency_dark_energy", 105, "暗元素角色升级材料"),
        ("item_blue_equipment_fragment", "蓝装碎片", "", "equipment_fragment_blue", 201, "蓝装覆盖回收与合成材料"),
        ("item_purple_equipment_fragment", "紫装碎片", "", "equipment_fragment_purple", 202, "紫装覆盖回收与合成材料"),
        ("item_orange_equipment_fragment", "橙装碎片", "", "equipment_fragment_orange", 203, "橙装覆盖回收与合成材料"),
        ("item_food", "食物", "", "currency_food", 301, "章节副本挑战和扫荡消耗的体力资源"),
    ]
    for item_id, name, element, icon_id, sort_order, comment in stackable_items:
        text_id = f"TXT_{item_id.upper()}_NAME"
        text_rows.append([text_id, name, "", "可堆叠道具名称"])
        if item_id == "item_food":
            item_type = "Food"
        elif "equipment_fragment" in item_id:
            item_type = "EquipmentFragment"
        else:
            item_type = "Currency"
        sheets["StackableItemDefinition"].append([item_id, text_id, item_type, element, icon_id, sort_order, "true", comment])

    sheets["RedDotRule"].append([
        "reddot_character_equipment_slot_upgrade_available",
        "CharacterEquipmentSlotHasBetterCandidate",
        "CharacterEquipmentSlotHasNoBetterCandidate",
        "CharacterDetailEquipmentSlot",
        "CharacterInstance:SlotIndex",
        "true",
        "非1级玩家角色的对应装备槽存在排序优先级高于当前装备的可穿戴装备时显示；装备穿戴后重新计算并自然消失",
    ])

    chapter_texts = [
        ("TXT_UI_CHAPTER_FOOD", "食物 {0}/{1}", "Food {0}/{1}", "章节地图食物显示"),
        ("TXT_UI_CHAPTER_TASKS", "任务", "Quests", "章节地图任务入口"),
        ("TXT_UI_CHAPTER_TASK_TAB_AVAILABLE", "待接", "New", "章节任务页签"),
        ("TXT_UI_CHAPTER_TASK_TAB_ACTIVE", "进行", "Active", "章节任务页签"),
        ("TXT_UI_CHAPTER_TASK_TAB_COMPLETED", "完成", "Done", "章节任务页签"),
        ("TXT_UI_CHAPTER_TASK_ACTIVE", "进行中", "Active", "章节任务状态"),
        ("TXT_UI_CHAPTER_TASK_AVAILABLE", "待接受", "Available", "章节任务状态"),
        ("TXT_UI_CHAPTER_TASK_COMPLETED", "已完成", "Completed", "章节任务状态"),
        ("TXT_UI_CHAPTER_TASK_LOCKED", "未解锁", "Locked", "章节任务状态"),
        ("TXT_UI_CHAPTER_NODE_LOCKED", "未解锁", "Locked", "章节地图节点锁定"),
        ("TXT_UI_CHAPTER_OPEN_TASKS", "打开任务", "Open Quests", "章节地图按钮"),
        ("TXT_UI_CHAPTER_ACCEPT_TASK", "接受任务", "Accept", "章节任务按钮"),
        ("TXT_UI_CHAPTER_GO_TARGET", "前往目标", "Go", "章节任务按钮"),
        ("TXT_UI_CHAPTER_START_WILD", "挂机", "Idle", "章节野外按钮"),
        ("TXT_UI_CHAPTER_START_DUNGEON", "进入副本", "Enter", "章节副本按钮"),
        ("TXT_UI_CHAPTER_CLOSE", "关闭", "Close", "章节通用按钮"),
        ("TXT_UI_CHAPTER_VILLAGE_DETAIL", "村内", "Village", "章节村庄标题"),
        ("TXT_UI_CHAPTER_WILD_DETAIL", "刷怪点", "Wild Node", "章节野外标题"),
        ("TXT_UI_CHAPTER_DUNGEON_DETAIL", "副本", "Dungeon", "章节副本标题"),
        ("TXT_UI_CHAPTER_ELDER", "村长", "Elder", "章节村庄NPC"),
        ("TXT_UI_CHAPTER_PLAYER", "召唤师", "Summoner", "章节对话玩家称谓"),
        ("TXT_UI_CHAPTER_TALK", "交谈", "Talk", "章节NPC操作"),
        ("TXT_UI_CHAPTER_DIALOG_CONTINUE", "继续", "Continue", "章节对话按钮"),
        ("TXT_UI_CHAPTER_POSSIBLE_ENEMIES", "可能出现", "Enemies", "章节地点信息"),
        ("TXT_UI_CHAPTER_POSSIBLE_DROPS", "可能掉落", "Drops", "章节地点信息"),
        ("TXT_UI_CHAPTER_DROP_RANDOM_GEAR", "随机属性装备？", "Random gear ?", "章节掉落预览"),
        ("TXT_UI_CHAPTER_MONSTER_DETAIL", "怪物详情", "Monster", "章节怪物详情"),
        ("TXT_UI_CHAPTER_RECOMMENDED_LEVEL", "推荐 Lv.{0}-{1}", "Recommended Lv.{0}-{1}", "章节地点信息"),
        ("TXT_UI_CHAPTER_TARGET_SLOT", "偏向装备部位：{0}", "Preferred gear slot: {0}", "章节地点信息"),
        ("TXT_UI_CHAPTER_SLOT_WEAPON", "武器", "Weapon", "章节装备部位"),
        ("TXT_UI_CHAPTER_SLOT_TOP", "上衣", "Chest", "章节装备部位"),
        ("TXT_UI_CHAPTER_SLOT_BOTTOM", "裤子", "Pants", "章节装备部位"),
        ("TXT_UI_CHAPTER_SLOT_SHOES", "鞋子", "Boots", "章节装备部位"),
        ("TXT_UI_CHAPTER_SLOT_HANDS", "手部", "Gloves", "章节装备部位"),
        ("TXT_UI_CHAPTER_SLOT_ACCESSORY", "装饰", "Accessory", "章节装备部位"),
        ("TXT_UI_CHAPTER_FOOD_COST", "食物消耗：{0}", "Food cost: {0}", "章节地点信息"),
        ("TXT_UI_CHAPTER_TASK_EMPTY", "当前没有这类任务。", "No quests here.", "章节任务空状态"),
        ("TXT_UI_CHAPTER_TASK_ACCEPTED", "已接受：{0}", "Accepted: {0}", "章节任务操作反馈"),
        ("TXT_UI_CHAPTER_TASK_ACCEPT_UNAVAILABLE", "这个任务暂时不能接受。", "This quest cannot be accepted yet.", "章节任务操作反馈"),
        ("TXT_UI_CHAPTER_ACTION_VISITED", "已查看：{0}", "Visited: {0}", "章节地图操作反馈"),
        ("TXT_UI_CHAPTER_ACTION_WILD_DONE", "已完成野外目标：{0}", "Wild objective complete: {0}", "章节地图操作反馈"),
        ("TXT_UI_CHAPTER_ACTION_DUNGEON_DONE", "已完成副本目标：{0}", "Dungeon objective complete: {0}", "章节地图操作反馈"),
        ("TXT_UI_CHAPTER_ACTION_LOCKED", "该地点尚未解锁。", "This location is still locked.", "章节地图操作反馈"),
        ("TXT_UI_CHAPTER_ACTION_NO_FOOD", "食物不足。", "Not enough food.", "章节地图操作反馈"),
        ("TXT_UI_CHAPTER_ACTION_UNAVAILABLE", "暂不可操作。", "Unavailable.", "章节地图操作反馈"),
        ("TXT_UI_CHAPTER_WORLD_MAP", "世界地图", "World", "章节世界地图入口"),
        ("TXT_UI_CHAPTER_SWITCHED", "已抵达：{0}", "Arrived: {0}", "章节地图操作反馈"),
        ("TXT_UI_CHAPTER_DUNGEON_PLACEHOLDER", "副本探索暂未开放。", "Dungeon exploration is not open yet.", "章节副本占位反馈"),
        ("TXT_CHAPTER_FOREST_01_NAME", "边境森林", "Frontier Forest", "章节名称"),
        ("TXT_CHAPTER_FOREST_01_DESC", "旧王都边境的森林，野兽和低阶魔物开始靠近村庄。", "A forest on the old capital frontier where beasts and lesser monsters press toward the village.", "章节描述"),
        ("TXT_CHAPTER_FOREST_VILLAGE_NAME", "边境村", "Frontier Village", "章节村庄名称"),
        ("TXT_CHAPTER_FOREST_VILLAGE_DESC", "村民在这里整理求助、悬赏和通往森林深处的线索。", "Villagers gather requests, bounties, and clues into the deeper forest.", "章节村庄描述"),
        ("TXT_WILD_FOREST_HELLHOUND_NAME", "恶犬荒野", "Hound Wastes", "章节野外点名称"),
        ("TXT_WILD_FOREST_HELLHOUND_DESC", "地狱犬频繁出没的荒草地，适合寻找武器。", "A grassland haunted by hellhounds, suited for weapon drops.", "章节野外点描述"),
        ("TXT_WILD_FOREST_WARBEAR_NAME", "野熊树林", "Warbear Woods", "章节野外点名称"),
        ("TXT_WILD_FOREST_WARBEAR_DESC", "战熊留下抓痕的密林，适合寻找上衣。", "Dense woods scarred by warbears, suited for chest gear.", "章节野外点描述"),
        ("TXT_WILD_FOREST_HOWL_NAME", "雾泉河岸", "Mist Spring Bank", "章节野外点名称"),
        ("TXT_WILD_FOREST_HOWL_DESC", "水雾常年不散的河岸，霍尔一族常在这里游荡，适合寻找裤子。", "A misty riverbank where Howls roam, suited for pants.", "章节野外点描述"),
        ("TXT_WILD_FOREST_IMP_NAME", "疾风草径", "Windgrass Trail", "章节野外点名称"),
        ("TXT_WILD_FOREST_IMP_DESC", "小恶魔躲藏在风吹草动之间，适合寻找鞋子。", "A windy trail where imps hide in the grass, suited for boots.", "章节野外点描述"),
        ("TXT_WILD_FOREST_VAGABOND_NAME", "旧猎人营地", "Old Hunter Camp", "章节野外点名称"),
        ("TXT_WILD_FOREST_VAGABOND_DESC", "废弃营地里仍有流浪者和野兽争夺物资，适合寻找手部装备。", "An abandoned camp contested by vagabonds and beasts, suited for gloves.", "章节野外点描述"),
        ("TXT_WILD_FOREST_PIXIE_NAME", "林间圣泉", "Grove Spring", "章节野外点名称"),
        ("TXT_WILD_FOREST_PIXIE_DESC", "林中精灵守护的泉眼，适合寻找装饰。", "A spring watched by forest spirits, suited for accessories.", "章节野外点描述"),
        ("TXT_DUNGEON_FOREST_MINE_NAME", "废弃矿洞", "Abandoned Mine", "章节副本名称"),
        ("TXT_DUNGEON_FOREST_MINE_DESC", "矿洞深处传来兽吼，村长怀疑那里藏着森林异动的源头。", "Beast roars echo from the mine, and the village elder suspects the source of the forest unrest lies within.", "章节副本描述"),
        ("TXT_TASK_FOREST_REPORT_TITLE", "村长的委托", "The Elder's Request", "章节任务标题"),
        ("TXT_TASK_FOREST_REPORT_DESC", "前往边境村，确认森林异动和本章目标。", "Visit the village and confirm the forest threat and chapter goals.", "章节任务描述"),
        ("TXT_TASK_FOREST_HELLHOUND_TITLE", "清理恶犬荒野", "Clear the Hound Wastes", "章节任务标题"),
        ("TXT_TASK_FOREST_HELLHOUND_DESC", "在恶犬荒野击败首领，夺回被地狱犬拖走的武器。", "Defeat the boss in the Hound Wastes and reclaim weapons dragged away by hellhounds.", "章节任务描述"),
        ("TXT_TASK_FOREST_WARBEAR_TITLE", "追查野熊抓痕", "Track the Warbear Scars", "章节任务标题"),
        ("TXT_TASK_FOREST_WARBEAR_DESC", "在野熊树林击败首领，确认战熊为何被塔力激怒。", "Defeat the boss in Warbear Woods and learn why tower residue enraged the warbears.", "章节任务描述"),
        ("TXT_TASK_FOREST_HOWL_TITLE", "雾泉河岸的低语", "Whispers on the Mist Bank", "章节任务标题"),
        ("TXT_TASK_FOREST_HOWL_DESC", "在雾泉河岸击败首领，寻找水雾中残留的旧王都记号。", "Defeat the boss on the Mist Spring Bank and find old-capital marks in the fog.", "章节任务描述"),
        ("TXT_TASK_FOREST_IMP_TITLE", "疾风草径的火星", "Sparks on Windgrass Trail", "章节任务标题"),
        ("TXT_TASK_FOREST_IMP_DESC", "在疾风草径击败首领，阻止小恶魔继续破坏路标。", "Defeat the boss on Windgrass Trail and stop imps from ruining the trail signs.", "章节任务描述"),
        ("TXT_TASK_FOREST_VAGABOND_TITLE", "旧猎人营地", "The Old Hunter Camp", "章节任务标题"),
        ("TXT_TASK_FOREST_VAGABOND_DESC", "在旧猎人营地击败首领，找回猎人留下的手部装备和记录。", "Defeat the boss at the Old Hunter Camp and recover gloves and hunter records.", "章节任务描述"),
        ("TXT_TASK_FOREST_PIXIE_TITLE", "林间圣泉的封印", "Seal at the Grove Spring", "章节任务标题"),
        ("TXT_TASK_FOREST_PIXIE_DESC", "在林间圣泉击败首领，确认泉眼旁的封印已经失效。", "Defeat the boss at Grove Spring and confirm the seal by the spring has failed.", "章节任务描述"),
        ("TXT_TASK_FOREST_TOWER_TRACE_TITLE", "起始之塔的痕迹", "Traces of the First Tower", "章节任务标题"),
        ("TXT_TASK_FOREST_TOWER_TRACE_DESC", "前往废弃矿洞外的塔门，查看残碑、失效封印和被抹去的记录。", "Go to the tower gate outside the mine and inspect the broken stele, failed seal, and erased records.", "章节任务描述"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_01_SPEAKER", "村长", "Elder", "第一章任务对话说话人"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_01_LINE", "你们终于到了。昨晚开始，边境森林里的兽群像听见了同一个命令，全都往村口靠。", "You finally made it. Since last night, every beast in the frontier forest has moved toward the village as if hearing one command.", "第一章任务对话"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_02_SPEAKER", "召唤师", "Summoner", "第一章任务对话说话人"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_02_LINE", "只是兽群骚动吗？村口的路标也被烧焦了，看起来不像普通野兽。", "Is it only a beast panic? The road signs by the gate are scorched. That does not look like ordinary beasts.", "第一章任务对话"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_03_SPEAKER", "村长", "Elder", "第一章任务对话说话人"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_03_LINE", "先去恶犬荒野。地狱犬拖走了巡林人的武器，那里离村子最近，也最危险。", "Start with the Hound Wastes. Hellhounds dragged away the rangers' weapons. It is closest to the village and the most urgent.", "第一章任务对话"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_04_SPEAKER", "召唤师", "Summoner", "第一章任务对话说话人"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_04_LINE", "清理恶犬荒野后，我们再顺着痕迹往森林深处查。", "After clearing the Hound Wastes, we will follow the trail deeper into the forest.", "第一章任务对话"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_05_SPEAKER", "村长", "Elder", "第一章任务对话说话人"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_05_LINE", "还有一件事。老矿洞外的塔门最近又亮过一次，但村里的旧记录被人抹掉了。别急着靠近，先把六处异动查完。", "One more thing. The tower gate outside the old mine lit up again, but the village records were erased. Do not rush there. Check all six disturbances first.", "第一章任务对话"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_06_SPEAKER", "召唤师", "Summoner", "第一章任务对话说话人"),
        ("TXT_CHAPTER_DIALOG_TASK_FOREST_REPORT_06_LINE", "明白。我们先夺回武器，稳住边境村。", "Understood. We reclaim the weapons first and secure the village.", "第一章任务对话"),
        ("TXT_TASK_FOREST_MINE_TITLE", "调查废弃矿洞", "Investigate the Mine", "章节任务标题"),
        ("TXT_TASK_FOREST_MINE_DESC", "进入废弃矿洞，完成副本目标并击败洞穴首领。", "Enter the mine, complete its objective, and defeat the cave boss.", "章节任务描述"),
        ("TXT_DUNGEON_EVENT_MINE_SCOUT_TITLE", "岔路侦查", "Forked Passage", "章节副本事件标题"),
        ("TXT_DUNGEON_EVENT_MINE_SCOUT_DESC", "选择一条安全路线，推进副本进度。", "Choose a safe passage and advance through the dungeon.", "章节副本事件描述"),
        ("TXT_DUNGEON_EVENT_MINE_MONSTER_TITLE", "洞穴伏击", "Cave Ambush", "章节副本事件标题"),
        ("TXT_DUNGEON_EVENT_MINE_MONSTER_DESC", "矿洞中的野兽突然扑出。", "Beasts spring out from the mine shadows.", "章节副本事件描述"),
        ("TXT_DUNGEON_EVENT_MINE_CACHE_TITLE", "废弃补给", "Abandoned Supplies", "章节副本事件标题"),
        ("TXT_DUNGEON_EVENT_MINE_CACHE_DESC", "找到旧矿工留下的补给。", "Recover supplies left by old miners.", "章节副本事件描述"),
        ("TXT_DUNGEON_EVENT_MINE_BOSS_TITLE", "矿洞首领", "Mine Boss", "章节副本事件标题"),
        ("TXT_DUNGEON_EVENT_MINE_BOSS_DESC", "挑战盘踞在矿洞深处的首领。", "Challenge the boss dwelling in the mine depths.", "章节副本事件描述"),
    ]
    text_rows.extend(chapter_texts)

    sheets["ChapterDefinition"].append(["chapter_forest_01", "TXT_CHAPTER_FOREST_01_NAME", "TXT_CHAPTER_FOREST_01_DESC", 1, 9, "Default", "", "", "node_forest_village", "Forest", "worldmap_chapter_forest_01", 1, "true", "第一章森林目标口径样例；章节等级段为1-9"])
    sheets["ChapterTask"].extend([
        ["task_forest_report", "chapter_forest_01", "TXT_TASK_FOREST_REPORT_TITLE", "TXT_TASK_FOREST_REPORT_DESC", "Main", "Auto", "VisitNode", "node_forest_village", 1, "", "task_forest_hellhound", "", 1, "true", "章节起始任务：查看村庄目标"],
        ["task_forest_hellhound", "chapter_forest_01", "TXT_TASK_FOREST_HELLHOUND_TITLE", "TXT_TASK_FOREST_HELLHOUND_DESC", "Main", "AfterTask", "ClearWildBoss", "wild_forest_hellhound_weapon", 1, "", "task_forest_warbear", "task_forest_report", 2, "true", "清理地狱犬区域并补齐武器"],
        ["task_forest_warbear", "chapter_forest_01", "TXT_TASK_FOREST_WARBEAR_TITLE", "TXT_TASK_FOREST_WARBEAR_DESC", "Main", "AfterTask", "ClearWildBoss", "wild_forest_warbear_chest", 1, "", "task_forest_howl", "task_forest_hellhound", 3, "true", "清理战熊区域并补齐上衣"],
        ["task_forest_howl", "chapter_forest_01", "TXT_TASK_FOREST_HOWL_TITLE", "TXT_TASK_FOREST_HOWL_DESC", "Main", "AfterTask", "ClearWildBoss", "wild_forest_howl_pants", 1, "", "task_forest_imp", "task_forest_warbear", 4, "true", "清理霍尔区域并补齐裤子，同时埋旧王都记号线索"],
        ["task_forest_imp", "chapter_forest_01", "TXT_TASK_FOREST_IMP_TITLE", "TXT_TASK_FOREST_IMP_DESC", "Main", "AfterTask", "ClearWildBoss", "wild_forest_imp_shoes", 1, "", "task_forest_vagabond", "task_forest_howl", 5, "true", "清理小恶魔区域并补齐鞋子"],
        ["task_forest_vagabond", "chapter_forest_01", "TXT_TASK_FOREST_VAGABOND_TITLE", "TXT_TASK_FOREST_VAGABOND_DESC", "Main", "AfterTask", "ClearWildBoss", "wild_forest_vagabond_hands", 1, "", "task_forest_pixie", "task_forest_imp", 6, "true", "清理流浪者营地并补齐手部"],
        ["task_forest_pixie", "chapter_forest_01", "TXT_TASK_FOREST_PIXIE_TITLE", "TXT_TASK_FOREST_PIXIE_DESC", "Main", "AfterTask", "ClearWildBoss", "wild_forest_pixie_accessory", 1, "", "task_forest_tower_trace", "task_forest_vagabond", 7, "true", "清理精灵泉并补齐装饰，同时确认封印失效"],
        ["task_forest_tower_trace", "chapter_forest_01", "TXT_TASK_FOREST_TOWER_TRACE_TITLE", "TXT_TASK_FOREST_TOWER_TRACE_DESC", "Main", "AfterTask", "VisitNode", "node_forest_mine", 1, "", "", "task_forest_pixie", 8, "true", "第一章收束任务：把六处异动指向起始之塔残留痕迹"],
    ])

    for node_id, node_type, name_text, desc_text, map_x, map_y, icon_id, unlock_task_id, ref_id, comment in [
        ("node_forest_village", "Village", "TXT_CHAPTER_FOREST_VILLAGE_NAME", "TXT_CHAPTER_FOREST_VILLAGE_DESC", 50, 66, "map_node_village", "", "node_forest_village", "章节村庄入口"),
        ("node_forest_hellhound", "Wild", "TXT_WILD_FOREST_HELLHOUND_NAME", "TXT_WILD_FOREST_HELLHOUND_DESC", 22, 44, "map_node_wild_hound", "task_forest_report", "wild_forest_hellhound_weapon", "武器刷怪点"),
        ("node_forest_warbear", "Wild", "TXT_WILD_FOREST_WARBEAR_NAME", "TXT_WILD_FOREST_WARBEAR_DESC", 36, 37, "map_node_wild_bear", "task_forest_hellhound", "wild_forest_warbear_chest", "上衣刷怪点"),
        ("node_forest_howl", "Wild", "TXT_WILD_FOREST_HOWL_NAME", "TXT_WILD_FOREST_HOWL_DESC", 28, 59, "map_node_wild_river", "task_forest_warbear", "wild_forest_howl_pants", "裤子刷怪点"),
        ("node_forest_imp", "Wild", "TXT_WILD_FOREST_IMP_NAME", "TXT_WILD_FOREST_IMP_DESC", 66, 46, "map_node_wild_grass", "task_forest_howl", "wild_forest_imp_shoes", "鞋子刷怪点"),
        ("node_forest_vagabond", "Wild", "TXT_WILD_FOREST_VAGABOND_NAME", "TXT_WILD_FOREST_VAGABOND_DESC", 58, 28, "map_node_wild_camp", "task_forest_imp", "wild_forest_vagabond_hands", "手部刷怪点"),
        ("node_forest_pixie", "Wild", "TXT_WILD_FOREST_PIXIE_NAME", "TXT_WILD_FOREST_PIXIE_DESC", 73, 61, "map_node_wild_spring", "task_forest_vagabond", "wild_forest_pixie_accessory", "装饰刷怪点"),
        ("node_forest_mine", "Dungeon", "TXT_DUNGEON_FOREST_MINE_NAME", "TXT_DUNGEON_FOREST_MINE_DESC", 80, 38, "map_node_dungeon_mine", "task_forest_pixie", "dungeon_forest_old_mine", "第一章塔入口线索；副本玩法后续开放"),
    ]:
        sheets["ChapterMapNode"].append([node_id, "chapter_forest_01", node_type, name_text, desc_text, map_x, map_y, icon_id, unlock_task_id, ref_id, "true", comment])

    for wild_id, name_text, desc_text, level_min, level_max, slot, primary, ambient, pool_id, boss_group_id, drop_table_id, slot_name in [
        ("wild_forest_hellhound_weapon", "TXT_WILD_FOREST_HELLHOUND_NAME", "TXT_WILD_FOREST_HELLHOUND_DESC", 1, 1, 1, "hellhound", "warbear,imp", "chapter_forest_hellhound_pool", "chapter_forest_hellhound_boss", "drop_chapter_forest_wild_weapon", "武器"),
        ("wild_forest_warbear_chest", "TXT_WILD_FOREST_WARBEAR_NAME", "TXT_WILD_FOREST_WARBEAR_DESC", 2, 3, 2, "warbear", "hellhound,pixie", "chapter_forest_warbear_pool", "chapter_forest_warbear_boss", "drop_chapter_forest_wild_chest", "上衣"),
        ("wild_forest_howl_pants", "TXT_WILD_FOREST_HOWL_NAME", "TXT_WILD_FOREST_HOWL_DESC", 3, 4, 3, "howl", "fairy,garuda", "chapter_forest_howl_pool", "chapter_forest_howl_boss", "drop_chapter_forest_wild_pants", "裤子"),
        ("wild_forest_imp_shoes", "TXT_WILD_FOREST_IMP_NAME", "TXT_WILD_FOREST_IMP_DESC", 5, 6, 4, "imp", "hellhound,pixie", "chapter_forest_imp_pool", "chapter_forest_imp_boss", "drop_chapter_forest_wild_shoes", "鞋子"),
        ("wild_forest_vagabond_hands", "TXT_WILD_FOREST_VAGABOND_NAME", "TXT_WILD_FOREST_VAGABOND_DESC", 7, 8, 5, "vagabond", "warbear,hellhound", "chapter_forest_vagabond_pool", "chapter_forest_vagabond_boss", "drop_chapter_forest_wild_hands", "手部"),
        ("wild_forest_pixie_accessory", "TXT_WILD_FOREST_PIXIE_NAME", "TXT_WILD_FOREST_PIXIE_DESC", 8, 9, 6, "pixie,fairy", "howl,garuda", "chapter_forest_pixie_pool", "chapter_forest_pixie_boss", "drop_chapter_forest_wild_accessory", "装饰"),
    ]:
        sheets["ChapterWildNode"].append([wild_id, "chapter_forest_01", name_text, desc_text, level_min, level_max, slot, primary, ambient, f"stage_set_{wild_id}", pool_id, boss_group_id, drop_table_id, 1.0, "GREEN,BLUE", "true", f"第一章{slot_name}偏向野外点；怪物等级参考推荐等级区间"])

    character_by_family_element = {}
    for character in characters:
        if character[IDX_IS_MONSTER] != "false" or character[IDX_ENABLED] != "true":
            continue
        family = character_family_key(character[IDX_ID])
        character_by_family_element[(family, character[IDX_ELEMENT])] = character

    monster_fillers = [
        character for character in monster_characters
        if character[IDX_ENABLED] == "true" and character[IDX_ELEMENT] in ("Water", "Fire", "Wind")
    ]
    monster_fillers = sorted(monster_fillers, key=lambda character: (character[IDX_ELEMENT], character[IDX_PROFESSION], character[IDX_ID]))

    def pick_primary_wild_family(primary_family_ids):
        candidates = [family.strip() for family in str(primary_family_ids or "").split(",") if family.strip()]
        for family in candidates:
            if all((family, element) in character_by_family_element for element in ("Water", "Fire", "Wind", "Light", "Dark")):
                return family
        raise ValueError(f"Chapter wild primary family lacks Water/Fire/Wind/Light/Dark coverage: {primary_family_ids}")

    def append_chapter_wild_pool_row(pool_id, character, family_id, pool_role, weight, min_level, max_level, min_count, max_count, comment):
        sheets["ChapterWildEnemyPool"].append([
            pool_id,
            character[IDX_ID],
            family_id,
            pool_role,
            weight,
            min_level,
            max_level,
            min_count,
            max_count,
            character[IDX_DEFAULT_ROW],
            comment,
        ])

    for wild_id, _name_text, _desc_text, _level_min, _level_max, _slot, primary, _ambient, pool_id, _boss_group_id, _drop_table_id, slot_name, normal_enemy_count in [
        ("wild_forest_hellhound_weapon", "TXT_WILD_FOREST_HELLHOUND_NAME", "TXT_WILD_FOREST_HELLHOUND_DESC", 1, 1, 1, "hellhound", "warbear,imp", "chapter_forest_hellhound_pool", "chapter_forest_hellhound_boss", "drop_chapter_forest_wild_weapon", "武器", 2),
        ("wild_forest_warbear_chest", "TXT_WILD_FOREST_WARBEAR_NAME", "TXT_WILD_FOREST_WARBEAR_DESC", 2, 3, 2, "warbear", "hellhound,pixie", "chapter_forest_warbear_pool", "chapter_forest_warbear_boss", "drop_chapter_forest_wild_chest", "上衣", 3),
        ("wild_forest_howl_pants", "TXT_WILD_FOREST_HOWL_NAME", "TXT_WILD_FOREST_HOWL_DESC", 3, 4, 3, "howl", "fairy,garuda", "chapter_forest_howl_pool", "chapter_forest_howl_boss", "drop_chapter_forest_wild_pants", "裤子", 4),
        ("wild_forest_imp_shoes", "TXT_WILD_FOREST_IMP_NAME", "TXT_WILD_FOREST_IMP_DESC", 5, 6, 4, "imp", "hellhound,pixie", "chapter_forest_imp_pool", "chapter_forest_imp_boss", "drop_chapter_forest_wild_shoes", "鞋子", 5),
        ("wild_forest_vagabond_hands", "TXT_WILD_FOREST_VAGABOND_NAME", "TXT_WILD_FOREST_VAGABOND_DESC", 7, 8, 5, "vagabond", "warbear,hellhound", "chapter_forest_vagabond_pool", "chapter_forest_vagabond_boss", "drop_chapter_forest_wild_hands", "手部", 5),
        ("wild_forest_pixie_accessory", "TXT_WILD_FOREST_PIXIE_NAME", "TXT_WILD_FOREST_PIXIE_DESC", 8, 9, 6, "pixie,fairy", "howl,garuda", "chapter_forest_pixie_pool", "chapter_forest_pixie_boss", "drop_chapter_forest_wild_accessory", "装饰", 5),
    ]:
        family = pick_primary_wild_family(primary)
        for element in ("Water", "Fire", "Wind"):
            append_chapter_wild_pool_row(
                pool_id,
                character_by_family_element[(family, element)],
                family,
                "FamilyNormal",
                100,
                _level_min,
                _level_max,
                1,
                normal_enemy_count,
                f"第一章{slot_name}野外点：家族普通候选；普通战总数{normal_enemy_count}，运行时从水火风中抽1-3只且不出现光暗",
            )
        for index, character in enumerate(monster_fillers[:6]):
            append_chapter_wild_pool_row(
                pool_id,
                character,
                "monster",
                "MonsterFill",
                60 - index * 5,
                _level_min,
                _level_max,
                1,
                normal_enemy_count,
                f"第一章{slot_name}野外点：专属怪补位候选；普通战总数{normal_enemy_count}且至少出现1只",
            )
        for element in ("Light", "Dark"):
            append_chapter_wild_pool_row(
                pool_id,
                character_by_family_element[(family, element)],
                family,
                "FamilyElite",
                100,
                _level_min,
                _level_max,
                1,
                1,
                f"第一章{slot_name}野外点：精英使用家族光暗属性角色",
            )
            append_chapter_wild_pool_row(
                pool_id,
                character_by_family_element[(family, element)],
                family,
                "FamilyBoss",
                100,
                _level_min,
                _level_max,
                1,
                1,
                f"第一章{slot_name}野外点：首领使用家族光暗属性角色",
            )

    for character in monster_fillers[:6]:
        append_chapter_wild_pool_row(
            "chapter_forest_mine_pool",
            character,
            "monster",
            "MonsterFill",
            60,
            1,
            9,
            1,
            5,
            "第一章副本普通战斗：专属怪候选；等级不超过第一章1-9段",
        )

    sheets["ChapterDungeon"].append(["dungeon_forest_old_mine", "chapter_forest_01", "TXT_DUNGEON_FOREST_MINE_NAME", "TXT_DUNGEON_FOREST_MINE_DESC", 8, 9, 10, 0, 3, "event_forest_mine_boss", "drop_chapter_forest_mine_first", "drop_chapter_forest_mine_repeat", "true", "true", "第一章手动副本样例；首通免费，重复和扫荡消耗食物"])
    sheets["ChapterDungeonEvent"].extend([
        ["event_forest_mine_scout", "dungeon_forest_old_mine", "Story", "TXT_DUNGEON_EVENT_MINE_SCOUT_TITLE", "TXT_DUNGEON_EVENT_MINE_SCOUT_DESC", "choice_forest_mine_default", "", "", 1, "", 40, "true", "推进进度的非战斗事件"],
        ["event_forest_mine_monster", "dungeon_forest_old_mine", "Battle", "TXT_DUNGEON_EVENT_MINE_MONSTER_TITLE", "TXT_DUNGEON_EVENT_MINE_MONSTER_DESC", "choice_forest_mine_default", "chapter_forest_mine_pool", "", 1, "drop_chapter_forest_mine_event", 60, "true", "普通战斗事件"],
        ["event_forest_mine_cache", "dungeon_forest_old_mine", "Treasure", "TXT_DUNGEON_EVENT_MINE_CACHE_TITLE", "TXT_DUNGEON_EVENT_MINE_CACHE_DESC", "choice_forest_mine_default", "", "", 1, "drop_chapter_forest_mine_cache", 25, "true", "补给/宝箱事件"],
        ["event_forest_mine_boss", "dungeon_forest_old_mine", "Boss", "TXT_DUNGEON_EVENT_MINE_BOSS_TITLE", "TXT_DUNGEON_EVENT_MINE_BOSS_DESC", "choice_forest_mine_boss", "", "chapter_forest_mine_boss", 0, "drop_chapter_forest_mine_boss", 0, "true", "进度达标后出现的首领事件"],
    ])

    equipment_slot_infos = [
        (1, "weapon", "武器", "Weapon"),
        (2, "chest", "上衣", "Chest"),
        (3, "pants", "裤子", "Pants"),
        (4, "shoes", "鞋子", "Boots"),
        (5, "hands", "手部", "Gloves"),
        (6, "accessory", "装饰", "Accessory"),
    ]
    recommended_level_offsets = [(0, 1), (2, 3), (3, 4), (5, 6), (7, 8), (8, 9)]
    wild_normal_enemy_counts = [2, 3, 4, 5, 5, 5]
    chapter_map_plans = [
        {
            "chapter_id": "chapter_tide_02",
            "slug": "tide",
            "sort": 2,
            "name": "潮汐遗迹",
            "en_name": "Tide Ruins",
            "desc": "河口与沉船遗迹中的水脉装置开始苏醒，沿岸家族被迫守护失控水路。",
            "en_desc": "River-mouth and shipwreck ruins awaken as water-channel devices force local families into conflict.",
            "theme": "Tide",
            "asset": "worldmap_chapter_tide_02",
            "village": ("渔人村落", "Fisher Hamlet", "渔民在此交换潮汐、沉船和遗迹水位的线索。", "Fishers trade clues about tides, wrecks, and ruin water levels."),
            "tower": ("水脉遗迹", "Water Vein Ruin", "被潮汐机关封住的古代水脉塔入口。", "An ancient water-vein tower entrance sealed by tidal mechanisms."),
            "families": ["fairy", "garuda", "serpent", "undine", "mermaid", "charger_shark"],
            "regions": ["腐水潭", "蚌壳滩", "沉船湾", "藤蔓迷宫", "毒雾谷", "清泉隐地"],
            "en_regions": ["Rotwater Marsh", "Shellstrand", "Wreck Bay", "Vine Maze", "Poison Fog Vale", "Clear Spring Refuge"],
        },
        {
            "chapter_id": "chapter_ember_03",
            "slug": "ember",
            "sort": 3,
            "name": "赤炉荒原",
            "en_name": "Ember Wastes",
            "desc": "火脉荒原上的熔炉遗迹放大战意，多个好战家族被卷入燃烧试炼。",
            "en_desc": "Furnace ruins in the fire-vein wastes amplify conflict and pull martial families into a burning trial.",
            "theme": "Ember",
            "asset": "worldmap_chapter_ember_03",
            "village": ("火山守望站", "Volcano Watch", "守望者记录火山、矿洞和熔炉残响的变化。", "Watchers record changes in the volcano, mines, and furnace echoes."),
            "tower": ("火脉荒原", "Fire Vein Wastes", "熔炉深处的塔门仍在吸收荒原热流。", "A tower gate deep in the furnace still drinks heat from the wastes."),
            "families": ["salamander", "inferno", "harpu", "harpy", "martialcat", "martial_artist"],
            "regions": ["灰烬平原", "熔岩河岸", "烟雾峡谷", "焦炭森林", "火晶矿洞", "炎神祭坛"],
            "en_regions": ["Ash Plain", "Lava Bank", "Smoke Gorge", "Charcoal Woods", "Firecrystal Mine", "Flame Shrine"],
        },
        {
            "chapter_id": "chapter_gale_04",
            "slug": "gale",
            "sort": 4,
            "name": "翠风猎径",
            "en_name": "Gale Huntway",
            "desc": "风暴山林形成猎场，速度、伏击和自然守护的家族冲突浮出水面。",
            "en_desc": "Storm woods turn into a hunting ground where speed, ambush, and guardianship collide.",
            "theme": "Gale",
            "asset": "worldmap_chapter_gale_04",
            "village": ("风语部落", "Windtalker Tribe", "部落守望风向、鹰巢和山谷中的异常回声。", "The tribe watches wind shifts, eyries, and strange echoes in the valleys."),
            "tower": ("风暴山林", "Stormwood Tower", "被风暴包围的塔门不断重排山林路径。", "A storm-ringed tower gate keeps rearranging the forest paths."),
            "families": ["griffon", "sylph", "rakshasa", "ninja", "beast_hunter", "dryad"],
            "regions": ["风蚀荒地", "草原营地", "风铃山谷", "天鹰巢穴", "云雾峰顶", "风神祭坛"],
            "en_regions": ["Windscar Waste", "Grassland Camp", "Windbell Valley", "Skyhawk Eyrie", "Cloudpeak", "Wind Shrine"],
        },
        {
            "chapter_id": "chapter_dawn_05",
            "slug": "dawn",
            "sort": 5,
            "name": "晨光圣庭",
            "en_name": "Dawn Sanctum",
            "desc": "圣庭守护者互相审判，光明秩序被塔系统改写成冷酷裁决。",
            "en_desc": "Sanctum guardians judge one another as tower logic twists order into cold verdicts.",
            "theme": "Dawn",
            "asset": "worldmap_chapter_dawn_05",
            "village": ("圣光修道院", "Dawn Abbey", "修士与避难者保存圣庭判决前后的证词。", "Monks and refugees preserve testimonies from before and after the sanctum trials."),
            "tower": ("圣庭审判", "Sanctum Trial", "审判庭深处的塔门仍在记录正义与服从。", "A tower gate in the trial court still records justice and obedience."),
            "families": ["bearman", "penguin_knight", "epikion_priest", "paladin", "valkyrja", "oracle"],
            "regions": ["晨钟庭院", "圣像回廊", "审判广场", "誓约讲堂", "静默墓园", "光辉圣坛"],
            "en_regions": ["Morning Bell Court", "Icon Cloister", "Judgment Square", "Oath Hall", "Silent Graveyard", "Radiant Altar"],
        },
        {
            "chapter_id": "chapter_grave_06",
            "slug": "grave",
            "sort": 6,
            "name": "暗影墓园",
            "en_name": "Shadow Graveyard",
            "desc": "亡者被失败路线的残影唤醒，旧王都战争记忆开始拼合。",
            "en_desc": "The dead wake under failed-route shadows as memories of the old capital war begin to connect.",
            "theme": "Grave",
            "asset": "worldmap_chapter_grave_06",
            "village": ("矿工避难所", "Miners' Refuge", "幸存矿工守着墓园、矿道和暗河中的旧记录。", "Surviving miners guard old records from graveyards, tunnels, and underground rivers."),
            "tower": ("亡者记忆", "Memory of the Dead", "墓园深处的塔门保存着无法安息的战场记忆。", "A tower gate deep in the graveyard stores battlefield memories that cannot rest."),
            "families": ["grim_reaper", "lich", "mummy", "frankenstein", "vampire", "death_knight"],
            "regions": ["黑铁矿道", "毒气矿井", "水晶洞窟", "废弃营地", "暗河通道", "暗影祭坛"],
            "en_regions": ["Blackiron Tunnel", "Toxic Mine", "Crystal Cavern", "Abandoned Camp", "Darkriver Passage", "Shadow Altar"],
        },
        {
            "chapter_id": "chapter_colossus_07",
            "slug": "colossus",
            "sort": 7,
            "name": "巨像遗庭",
            "en_name": "Colossus Court",
            "desc": "古代守卫庭院测试承压、防守和阵型，暗示旧王都曾守护过更深的核心。",
            "en_desc": "Ancient guardian courts test pressure, defense, and formation, hinting at a deeper old-capital core.",
            "theme": "Colossus",
            "asset": "worldmap_chapter_colossus_07",
            "village": ("巨像观测站", "Colossus Watch", "观测者记录巨像部件、机库和核心厅的复苏迹象。", "Observers track signs of revival in colossus parts, hangars, and core halls."),
            "tower": ("古代守卫", "Ancient Guardian", "巨像庭院中央的塔门仍在执行守卫协议。", "The central court tower gate still executes guardian protocols."),
            "families": ["golem", "living_armor", "minotauros", "battle_mammoth", "high_elemental", "chimera"],
            "regions": ["巨像足迹", "断臂庭院", "石甲回廊", "战鼓广场", "远古机库", "核心守卫厅"],
            "en_regions": ["Colossus Footprint", "Broken Arm Court", "Stoneplate Cloister", "Wardrum Square", "Ancient Hangar", "Core Guard Hall"],
        },
        {
            "chapter_id": "chapter_alchemy_08",
            "slug": "alchemy",
            "sort": 8,
            "name": "炼金熔巢",
            "en_name": "Alchemy Crucible",
            "desc": "炼金巢窟复现爆破、幻术、重生和盗取技术，暴露复制塔心的失败实验。",
            "en_desc": "The crucible repeats demolition, illusion, rebirth, and theft experiments, exposing failed tower-heart copies.",
            "theme": "Alchemy",
            "asset": "worldmap_chapter_alchemy_08",
            "village": ("炼金营地", "Alchemy Camp", "营地学者分析熔炉、幻术剧场和伪塔心的遗留记录。", "Camp scholars study records from furnaces, illusion stages, and false tower hearts."),
            "tower": ("炼金实验", "Alchemy Experiment", "伪塔心室旁的塔门仍在吞吐不稳定能量。", "A tower gate beside the false heart chamber still vents unstable energy."),
            "families": ["dragon", "phoenix", "kobold_bomber", "joker", "pierrette", "phantom_thief"],
            "regions": ["爆破试验场", "幻术剧场", "余烬熔炉", "盗火密室", "重生坩埚", "伪塔心室"],
            "en_regions": ["Blast Range", "Illusion Theater", "Ember Furnace", "Firetheft Chamber", "Rebirth Crucible", "False Heart Room"],
        },
        {
            "chapter_id": "chapter_arena_09",
            "slug": "arena",
            "sort": 9,
            "name": "逐风刑场",
            "en_name": "Gale Execution Ground",
            "desc": "古代竞技刑场筛选可承载塔力的人，速度、技巧和处决被包装成荣耀。",
            "en_desc": "An old arena selected bodies that could bear tower power, dressing speed, skill, and execution as glory.",
            "theme": "Arena",
            "asset": "worldmap_chapter_arena_09",
            "village": ("刑场驿站", "Arena Station", "驿站幸存者保存追猎、赏金和武斗试炼的名单。", "Station survivors keep rosters from hunts, bounties, and combat trials."),
            "tower": ("竞技刑场", "Execution Arena", "刑场中央的塔门仍把战斗结果写成审判记录。", "The arena-center tower gate still writes combat results as trial records."),
            "families": ["amazon", "magical_archer", "bounty_hunter", "kung_fu_girl", "drunken_master", "sky_dancer"],
            "regions": ["追猎跑道", "箭塔废墟", "赏金营地", "武斗擂台", "醉拳酒棚", "天舞高台"],
            "en_regions": ["Hunt Track", "Arrowtower Ruin", "Bounty Camp", "Martial Ring", "Drunken Fist Tavern", "Sky Dance Stage"],
        },
        {
            "chapter_id": "chapter_steel_10",
            "slug": "steel",
            "sort": 10,
            "name": "钢誓堡垒",
            "en_name": "Steel Oath Fortress",
            "desc": "半兽、契约者和工匠家族守着封印堡垒，封印材料指向起始之塔。",
            "en_desc": "Beastkin, contractors, and artisans guard a sealed fortress whose materials point back to the origin tower.",
            "theme": "Steel",
            "asset": "worldmap_chapter_steel_10",
            "village": ("钢誓堡垒前哨", "Steel Oath Outpost", "前哨记录犬舍、哨道、工坊和封印机房的异常。", "The outpost records anomalies from kennels, sentry roads, workshops, and seal engines."),
            "tower": ("封印堡垒", "Seal Fortress", "堡垒核心的塔门维持着濒临崩溃的封印循环。", "A core fortress tower gate maintains a collapsing seal loop."),
            "families": ["inugami", "werewolf", "lizardman", "imp_champion", "brownie_magician", "mysticwitch"],
            "regions": ["契约犬舍", "狼影哨道", "鳞甲水渠", "冠军训练场", "魔法工坊", "封印机房"],
            "en_regions": ["Contract Kennel", "Wolfshadow Road", "Scale Canal", "Champion Yard", "Magic Workshop", "Seal Engine Room"],
        },
        {
            "chapter_id": "chapter_obsidian_11",
            "slug": "obsidian",
            "sort": 11,
            "name": "黑曜死城",
            "en_name": "Obsidian Dead City",
            "desc": "终局前夜的死城汇聚诱惑、王权、精灵意志、剑誓和古代契约。",
            "en_desc": "On the eve of the finale, a dead city gathers temptation, rulership, spirit will, sword oaths, and ancient contracts.",
            "theme": "Obsidian",
            "asset": "worldmap_chapter_obsidian_11",
            "village": ("黑曜避难所", "Obsidian Refuge", "避难所保存死城街巷、王座和祭坛中最后的线索。", "The refuge preserves the last clues from dead streets, thrones, and altars."),
            "tower": ("终局前夜", "Eve of the End", "黑曜城深处的塔门指向真正的发源点。", "The tower gate deep in the obsidian city points toward the true origin."),
            "families": ["succubus", "nine_tailed_fox", "sylphid", "samurai", "fairy_king", "ifrit"],
            "regions": ["魅影街巷", "狐火庭院", "风灵残塔", "血誓王座", "妖精王庭", "伊夫利特祭坛"],
            "en_regions": ["Phantom Alley", "Foxfire Court", "Sylphid Ruin", "Blood Oath Throne", "Fairy King's Court", "Ifrit Altar"],
        },
        {
            "chapter_id": "chapter_origin_12",
            "slug": "origin",
            "sort": 12,
            "name": "回到起点",
            "en_name": "Return to the Origin",
            "desc": "队伍穿越回灾变开始前，在旧起始之塔阻止阴谋发生。",
            "en_desc": "The party returns to before the disaster and stops the conspiracy at the old origin tower.",
            "theme": "Origin",
            "asset": "worldmap_chapter_origin_12",
            "village": ("旧王都临时据点", "Old Capital Camp", "临时据点连接旧塔、实验室和时间回廊。", "A temporary camp links the old tower, laboratory, and time corridor."),
            "tower": ("旧起始之塔", "Old Origin Tower", "一切阴谋开始的旧起始之塔入口。", "The old origin tower entrance where the conspiracy began."),
            "families": ["hellhound", "warbear", "howl", "imp", "vagabond", "pixie"],
            "regions": ["贤者实验室", "契约大厅", "时间回廊", "失败路线残影", "初始封印室", "旧塔心室"],
            "en_regions": ["Sage Laboratory", "Contract Hall", "Time Corridor", "Failed Route Shade", "First Seal Room", "Old Heart Room"],
            "comment": "第十二章复用起始家族作为历史残影，不新增独占家族配置",
        },
    ]

    chapter_node_positions = [(50, 66), (22, 44), (36, 37), (28, 59), (66, 46), (58, 28), (73, 61), (80, 38)]

    def text_key(value):
        return "".join(character if character.isalnum() else "_" for character in value.upper()).strip("_")

    for plan in chapter_map_plans:
        level_min = 1 if plan["sort"] == 1 else (plan["sort"] - 1) * 10
        level_max = 9 if plan["sort"] == 1 else level_min + 9
        slug = plan["slug"]
        sort_order = plan["sort"]
        village_node_id = f"node_{slug}_village"
        chapter_name_text = f"TXT_CHAPTER_{slug.upper()}_{sort_order:02d}_NAME"
        chapter_desc_text = f"TXT_CHAPTER_{slug.upper()}_{sort_order:02d}_DESC"
        village_name_text = f"TXT_CHAPTER_{slug.upper()}_VILLAGE_NAME"
        village_desc_text = f"TXT_CHAPTER_{slug.upper()}_VILLAGE_DESC"
        tower_name_text = f"TXT_DUNGEON_{slug.upper()}_TOWER_NAME"
        tower_desc_text = f"TXT_DUNGEON_{slug.upper()}_TOWER_DESC"
        text_rows.extend([
            [chapter_name_text, plan["name"], plan["en_name"], "章节名称"],
            [chapter_desc_text, plan["desc"], plan["en_desc"], "章节描述"],
            [village_name_text, plan["village"][0], plan["village"][1], "章节落脚点名称"],
            [village_desc_text, plan["village"][2], plan["village"][3], "章节落脚点描述"],
            [tower_name_text, plan["tower"][0], plan["tower"][1], "章节塔副本名称"],
            [tower_desc_text, plan["tower"][2], plan["tower"][3], "章节塔副本描述"],
        ])
        unlock_type = "AfterChapter"
        unlock_chapter = chapter_map_plans[sort_order - 3]["chapter_id"] if sort_order > 2 else "chapter_forest_01"
        sheets["ChapterDefinition"].append([
            plan["chapter_id"],
            chapter_name_text,
            chapter_desc_text,
            level_min,
            level_max,
            unlock_type,
            unlock_chapter,
            "",
            village_node_id,
            plan["theme"],
            plan["asset"],
            sort_order,
            "true",
            plan.get("comment", f"第{sort_order}章地图骨架；章节等级段为{level_min}-{level_max}"),
        ])

        sheets["ChapterMapNode"].append([
            village_node_id,
            plan["chapter_id"],
            "Village",
            village_name_text,
            village_desc_text,
            chapter_node_positions[0][0],
            chapter_node_positions[0][1],
            "map_node_village",
            "",
            village_node_id,
            "true",
            f"第{sort_order}章友好落脚点",
        ])

        for index, family in enumerate(plan["families"]):
            slot, slot_slug, slot_name, _slot_en = equipment_slot_infos[index]
            region_name = plan["regions"][index]
            region_en_name = plan["en_regions"][index]
            region_key = text_key(f"{slug}_{family}_{slot_slug}")
            name_text = f"TXT_WILD_{region_key}_NAME"
            desc_text = f"TXT_WILD_{region_key}_DESC"
            wild_id = f"wild_{slug}_{family}_{slot_slug}"
            node_id = f"node_{slug}_{family}"
            pool_id = f"chapter_{slug}_{family}_pool"
            offset_min, offset_max = recommended_level_offsets[index]
            normal_enemy_count = wild_normal_enemy_counts[index]
            rec_min = min(level_max, level_min + offset_min)
            rec_max = min(level_max, level_min + offset_max)
            text_rows.extend([
                [name_text, region_name, region_en_name, "章节野外点名称"],
                [desc_text, f"{region_name}中{family}家族残留的塔力正在失控，适合寻找{slot_name}。", f"{region_en_name} holds unstable tower residue tied to {family}, suited for {slot_slug} drops.", "章节野外点描述"],
            ])
            x, y = chapter_node_positions[index + 1]
            sheets["ChapterMapNode"].append([
                node_id,
                plan["chapter_id"],
                "Wild",
                name_text,
                desc_text,
                x,
                y,
                f"map_node_wild_{slot_slug}",
                "",
                wild_id,
                "true",
                f"第{sort_order}章{slot_name}刷怪点",
            ])
            ambient = ",".join(other for other in plan["families"] if other != family)[:96]
            sheets["ChapterWildNode"].append([
                wild_id,
                plan["chapter_id"],
                name_text,
                desc_text,
                rec_min,
                rec_max,
                slot,
                family,
                ambient,
                f"stage_set_{wild_id}",
                pool_id,
                "",
                "",
                1.0,
                "GREEN,BLUE",
                "true",
                f"第{sort_order}章{slot_name}偏向野外点；怪物等级参考推荐等级区间",
            ])
            primary_family = pick_primary_wild_family(family)
            for element in ("Water", "Fire", "Wind"):
                append_chapter_wild_pool_row(
                    pool_id,
                    character_by_family_element[(primary_family, element)],
                    primary_family,
                    "FamilyNormal",
                    100,
                    rec_min,
                    rec_max,
                    1,
                    normal_enemy_count,
                    f"第{sort_order}章{slot_name}野外点：家族普通候选；普通战总数{normal_enemy_count}，运行时从水火风中抽1-3只且不出现光暗",
                )
            for filler_index, character in enumerate(monster_fillers[:6]):
                append_chapter_wild_pool_row(
                    pool_id,
                    character,
                    "monster",
                    "MonsterFill",
                    60 - filler_index * 5,
                    rec_min,
                    rec_max,
                    1,
                    normal_enemy_count,
                    f"第{sort_order}章{slot_name}野外点：专属怪补位候选；普通战总数{normal_enemy_count}且至少出现1只",
                )
            for element in ("Light", "Dark"):
                append_chapter_wild_pool_row(
                    pool_id,
                    character_by_family_element[(primary_family, element)],
                    primary_family,
                    "FamilyElite",
                    100,
                    rec_min,
                    rec_max,
                    1,
                    1,
                    f"第{sort_order}章{slot_name}野外点：精英使用家族光暗属性角色",
                )
                append_chapter_wild_pool_row(
                    pool_id,
                    character_by_family_element[(primary_family, element)],
                    primary_family,
                    "FamilyBoss",
                    100,
                    rec_min,
                    rec_max,
                    1,
                    1,
                    f"第{sort_order}章{slot_name}野外点：首领使用家族光暗属性角色",
                )

        dungeon_id = f"dungeon_{slug}_tower"
        sheets["ChapterMapNode"].append([
            f"node_{slug}_tower",
            plan["chapter_id"],
            "Dungeon",
            tower_name_text,
            tower_desc_text,
            chapter_node_positions[7][0],
            chapter_node_positions[7][1],
            "map_node_dungeon_tower",
            "",
            dungeon_id,
            "true",
            f"第{sort_order}章塔副本入口",
        ])
        sheets["ChapterDungeon"].append([
            dungeon_id,
            plan["chapter_id"],
            tower_name_text,
            tower_desc_text,
            max(level_min, level_max - 1),
            level_max,
            10,
            0,
            3,
            "",
            "",
            "",
            "true",
            "true",
            f"第{sort_order}章塔副本入口骨架；具体roguelike事件后续配置",
        ])

    auto_tower_defs = [
        ("tower_origin", "起始之塔", "Origin", "", "Default", "", 0, ORIGIN_TOWER_MAX_STAGE, "team_tower_origin", "OriginRecover", "", "Origin", "stage_set_origin", 50, 54, "auto_tower_origin", "默认开放训练塔"),
        ("tower_water", "水晶潮汐塔", "Element", "Water", "TowerStage", "tower_origin", 20, ELEMENT_TOWER_MAX_STAGE, "team_tower_water", "ElementCounterBuff", "Wind", "Element", "stage_set_element_water", 25, 62, "auto_tower_water", "水元素塔，强化风元素角色"),
        ("tower_fire", "赤炉烽火塔", "Element", "Fire", "TowerStage", "tower_origin", 20, ELEMENT_TOWER_MAX_STAGE, "team_tower_fire", "ElementCounterBuff", "Water", "Element", "stage_set_element_fire", 74, 65, "auto_tower_fire", "火元素塔，强化水元素角色"),
        ("tower_wind", "翠脉风车塔", "Element", "Wind", "TowerStage", "tower_origin", 20, ELEMENT_TOWER_MAX_STAGE, "team_tower_wind", "ElementCounterBuff", "Fire", "Element", "stage_set_element_wind", 42, 78, "auto_tower_wind", "风元素塔，强化火元素角色"),
        ("tower_light", "晨钟圣塔", "Element", "Light", "TowerStage", "tower_origin", 20, ELEMENT_TOWER_MAX_STAGE, "team_tower_light", "ElementCounterBuff", "Dark", "Element", "stage_set_element_light", 63, 82, "auto_tower_light", "光元素塔，强化暗元素角色"),
        ("tower_dark", "黑曜回廊塔", "Element", "Dark", "TowerStage", "tower_origin", 20, ELEMENT_TOWER_MAX_STAGE, "team_tower_dark", "ElementCounterBuff", "Light", "Element", "stage_set_element_dark", 82, 42, "auto_tower_dark", "暗元素塔，强化光元素角色"),
        ("tower_water_giant", "水巨人王座", "Trial", "Water", "TowerStage", "tower_water", 20, 60, "team_tower_water_giant", "None", "", "Trial", "stage_set_trial_water_giant", 18, 33, "auto_tower_water_giant", "水考验塔，产出职业装备"),
        ("tower_fire_dragon", "火龙熔巢", "Trial", "Fire", "TowerStage", "tower_fire", 20, 60, "team_tower_fire_dragon", "None", "", "Trial", "stage_set_trial_fire_dragon", 85, 30, "auto_tower_fire_dragon", "火考验塔，产出职业装备"),
        ("tower_wind_punisher", "风惩罚者尖塔", "Trial", "Wind", "TowerStage", "tower_wind", 20, 60, "team_tower_wind_punisher", "None", "", "Trial", "stage_set_trial_wind_punisher", 35, 24, "auto_tower_wind_punisher", "风考验塔，产出职业装备"),
        ("tower_light_fortress", "光钢铁堡垒", "Trial", "Light", "TowerStage", "tower_light", 20, 60, "team_tower_light_fortress", "None", "", "Trial", "stage_set_trial_light_fortress", 57, 20, "auto_tower_light_fortress", "光考验塔，产出职业装备"),
        ("tower_dark_necropolis", "暗死亡墓园", "Trial", "Dark", "TowerStage", "tower_dark", 20, 60, "team_tower_dark_necropolis", "None", "", "Trial", "stage_set_trial_dark_necropolis", 74, 18, "auto_tower_dark_necropolis", "暗考验塔，产出职业装备"),
    ]
    for tower_id, name, tower_type, element, unlock_type, unlock_tower_id, unlock_stage, max_stage, team_preset_id, rule_type, rule_element, reward_mode, stage_set_id, map_x, map_y, icon_id, comment in auto_tower_defs:
        text_id = f"TXT_{tower_id.upper()}_NAME"
        text_rows.append([text_id, name, "", "自动挂机塔名称"])
        sheets["AutoTowerDefinition"].append([tower_id, text_id, tower_type, element, unlock_type, unlock_tower_id, unlock_stage, max_stage, team_preset_id, rule_type, rule_element, reward_mode, stage_set_id, map_x, map_y, icon_id, "true", comment])

    core_enemy_elements = ["Water", "Fire", "Wind"]
    profession_order = ["Defense", "Attack", "Support"]

    def monsters_by(element, profession):
        return [
            character for character in monster_characters
            if character[IDX_ELEMENT] == element and character[IDX_PROFESSION] == profession
        ]

    def stage_enemy_pool(stage, element_filter=None, secondary_elements=None, monster_bias=True):
        pool = []
        elements = [element_filter] if element_filter else list(core_enemy_elements)
        for extra in secondary_elements or []:
            if extra and extra not in elements:
                elements.append(extra)
        for element in elements:
            for profession in profession_order:
                pool.extend([
                    character for character in normal_enemy_characters
                    if character[IDX_ELEMENT] == element and character[IDX_PROFESSION] == profession
                ])
                pool.extend(monsters_by(element, profession))
        if not monster_bias and element_filter:
            for element in core_enemy_elements:
                if element == element_filter:
                    continue
                for profession in profession_order:
                    pool.extend([
                        character for character in normal_enemy_characters
                        if character[IDX_ELEMENT] == element and character[IDX_PROFESSION] == profession
                    ])
        deduped = []
        seen = set()
        for character in pool:
            if character[IDX_ID] in seen:
                continue
            seen.add(character[IDX_ID])
            deduped.append(character)
        return deduped

    def stage_enemy_pool_has_coverage(pool):
        professions = {character[IDX_PROFESSION] for character in pool}
        elements = {character[IDX_ELEMENT] for character in pool}
        return all(profession in professions for profession in profession_order) and bool(elements)

    def tower_enemy_pool_weight(character, stage):
        if character[IDX_IS_MONSTER] == "true":
            if stage < 10:
                return 1000
            if stage < 30:
                return 800
            if stage < 50:
                return 500
            if stage < 70:
                return 300
            if stage < 90:
                return 150
            return 80

        quality_weight = {
            "R": 100,
            "SR": 60,
            "SSR": 25,
            "UR": 8,
            "LE": 3,
        }.get(character[IDX_QUALITY], 20)

        if stage < 10:
            return max(1, round(quality_weight * 0.01))
        if stage < 30:
            return max(1, round(quality_weight * 0.5))
        if stage < 50:
            return max(1, round(quality_weight * 1.5))
        if stage < 70:
            return max(1, round(quality_weight * 3.0))
        if stage < 90:
            return max(1, round(quality_weight * 5.0))
        return max(1, round(quality_weight * 8.0))

    formation_elements = [
        (character[IDX_ELEMENT], character[IDX_ELEMENT], character[IDX_ID])
        for character in boss_characters
    ]

    stage_boss_plan = []
    for stage_index in range(ELEMENT_TOWER_MAX_STAGE):
        element, _, boss_model_id = formation_elements[stage_index % len(formation_elements)]
        stage_boss_plan.append(("复刻首领", element, boss_model_id, [], [], []))
    stage_boss_plan = stage_boss_plan[:ELEMENT_TOWER_MAX_STAGE]

    early_tower_stage_plan = {
        1: {"count": 2, "levels": main_tower_enemy_levels(1)},
        2: {"count": 2, "levels": main_tower_enemy_levels(2)},
        3: {"count": 2, "levels": main_tower_enemy_levels(3)},
        4: {"count": 2, "levels": main_tower_enemy_levels(4)},
        5: {"count": 3, "levels": main_tower_enemy_levels(5)},
        6: {"count": 3, "levels": main_tower_enemy_levels(6)},
        7: {"count": 3, "levels": main_tower_enemy_levels(7)},
        8: {"count": 3, "levels": main_tower_enemy_levels(8)},
        9: {"count": 3, "levels": main_tower_enemy_levels(9)},
        10: {"count": 4, "levels": main_tower_enemy_levels(10)},
        11: {"count": 4, "levels": main_tower_enemy_levels(11)},
        12: {"count": 4, "levels": main_tower_enemy_levels(12)},
        13: {"count": 4, "levels": main_tower_enemy_levels(13)},
        14: {"count": 4, "levels": main_tower_enemy_levels(14)},
    }

    def tower_substage_count(stage):
        if stage in early_tower_stage_plan:
            return early_tower_stage_plan[stage]["count"]
        return 4

    def tower_substage_type(stage, index):
        count = tower_substage_count(stage)
        if index == count:
            return "Boss"
        if count == 4 and index == 2:
            return "Elite"
        return "Monster"

    def tower_substage_level(stage, index):
        return max(tower_stage_slot_levels(stage))

    def tower_stage_slot_levels(stage):
        if stage in early_tower_stage_plan:
            return early_tower_stage_plan[stage]["levels"]
        return main_tower_enemy_levels(stage)

    def tower_boss_group_stat_multiplier(stage):
        if stage <= 4:
            return 0.65
        if stage <= 7:
            return 0.75
        if stage <= 10:
            return 0.85
        return 1.0

    def fixed_tower_theme(stage, substage, encounter_type):
        if stage < 50:
            return None
        if substage not in {2, 3, 5}:
            return None
        if stage < 100 and stage % 10 not in {0, 5}:
            return None
        if stage >= 100 and stage % 5 != 0:
            return None

        cycle = ((stage - 50) // 5) % 8
        if cycle == 0:
            return ("strategy_speed", "策略先手压力")
        if cycle == 1:
            return ("element_water", "纯水队认知")
        if cycle == 2:
            return ("strategy_control", "策略控制抗性")
        if cycle == 3:
            return ("element_fire", "纯火队认知")
        if cycle == 4:
            return ("strategy_sustain", "策略续航破局")
        if cycle == 5:
            return ("element_wind", "纯风队认知")
        if cycle == 6:
            return ("strategy_burst", "策略后排爆发")
        return ("element_mixed", "纯色轮换验证")

    def pick_fixed_tower_model(element, profession, prefer_monster=False, min_quality=None):
        sources = []
        if prefer_monster:
            sources.extend(monster_characters)
            sources.extend(normal_enemy_characters)
        else:
            sources.extend(normal_enemy_characters)
            sources.extend(monster_characters)
        quality_order = {"R": 1, "SR": 2, "SSR": 3, "UR": 4, "LE": 5, "SP": 6}
        min_rank = quality_order.get(min_quality or "R", 1)
        for character in sources:
            if character[IDX_ELEMENT] == element and character[IDX_PROFESSION] == profession and quality_order.get(character[IDX_QUALITY], 1) >= min_rank:
                return character[IDX_ID]
        for character in sources:
            if character[IDX_ELEMENT] == element and quality_order.get(character[IDX_QUALITY], 1) >= min_rank:
                return character[IDX_ID]
        for character in normal_enemy_characters + monster_characters:
            if character[IDX_ELEMENT] == element and character[IDX_PROFESSION] == profession:
                return character[IDX_ID]
        for character in normal_enemy_characters + monster_characters:
            if character[IDX_ELEMENT] == element:
                return character[IDX_ID]
        return "monster_sw_scenario_water_defense_horned_frog"

    def fixed_tower_group_multiplier(stage):
        if stage < 100:
            return 0.86, 0.84
        if stage < 160:
            return 0.94, 0.92
        if stage < 220:
            return 1.02, 1.00
        if stage < 260:
            return 1.10, 1.08
        return 1.18, 1.16

    def fixed_tower_group_models(theme_key, stage, encounter_type):
        min_quality = "SSR" if stage >= 160 else "SR" if stage >= 90 else "R"
        if theme_key == "strategy_speed":
            return [
                pick_fixed_tower_model("Wind", "Support", False, min_quality),
                pick_fixed_tower_model("Wind", "Attack", False, min_quality),
                pick_fixed_tower_model("Fire", "Attack", False, min_quality),
                pick_fixed_tower_model("Water", "Defense", True, "R"),
                pick_fixed_tower_model("Wind", "Support", True, "R"),
            ]
        if theme_key == "strategy_control":
            return [
                pick_fixed_tower_model("Water", "Support", False, min_quality),
                pick_fixed_tower_model("Water", "Attack", False, min_quality),
                pick_fixed_tower_model("Wind", "Support", False, min_quality),
                pick_fixed_tower_model("Fire", "Defense", True, "R"),
                pick_fixed_tower_model("Water", "Defense", True, "R"),
            ]
        if theme_key == "strategy_sustain":
            return [
                pick_fixed_tower_model("Water", "Support", False, min_quality),
                pick_fixed_tower_model("Wind", "Defense", False, min_quality),
                pick_fixed_tower_model("Fire", "Defense", False, min_quality),
                pick_fixed_tower_model("Water", "Support", True, "R"),
                pick_fixed_tower_model("Wind", "Attack", True, "R"),
            ]
        if theme_key == "strategy_burst":
            return [
                pick_fixed_tower_model("Fire", "Attack", False, min_quality),
                pick_fixed_tower_model("Fire", "Attack", False, min_quality),
                pick_fixed_tower_model("Wind", "Support", False, min_quality),
                pick_fixed_tower_model("Water", "Defense", True, "R"),
                pick_fixed_tower_model("Fire", "Support", True, "R"),
            ]

        element = {
            "element_water": "Water",
            "element_fire": "Fire",
            "element_wind": "Wind",
            "element_mixed": ["Water", "Fire", "Wind"][(stage // 5) % 3],
        }.get(theme_key, "Water")
        return [
            pick_fixed_tower_model(element, "Defense", False, min_quality),
            pick_fixed_tower_model(element, "Attack", False, min_quality),
            pick_fixed_tower_model(element, "Attack", False, min_quality),
            pick_fixed_tower_model(element, "Support", False, min_quality),
            pick_fixed_tower_model(element, "Support", True, "R"),
        ]

    def append_fixed_tower_group(stage, substage, encounter_type, theme_key, theme_label):
        group_id = f"group_tower_fixed_{theme_key}_stage_{stage}_sub_{substage}"
        model_ids = fixed_tower_group_models(theme_key, stage, encounter_type)
        if encounter_type in {"Elite", "Boss"}:
            model_ids = [model_ids[0], model_ids[2], model_ids[3]]
            positions = [("Back", 2), ("Front", 1), ("Front", 3)]
        else:
            positions = [("Front", 1), ("Front", 3), ("Back", 1), ("Back", 2), ("Back", 3)]
        hp_scale, atk_scale = fixed_tower_group_multiplier(stage)
        for slot_index, model_id in enumerate(model_ids[:len(positions)], start=1):
            enemy_type = "首领" if encounter_type == "Boss" and slot_index == 1 else "精英" if encounter_type == "Elite" and slot_index == 1 else "小怪"
            hp_mult = 2.5 if enemy_type == "首领" else 2.0 if enemy_type == "精英" else 1.0
            atk_mult = 1.75 if enemy_type == "首领" else 1.5 if enemy_type == "精英" else 1.0
            row, column = positions[slot_index - 1]
            sheets["FixedEnemyGroup"].append([
                group_id,
                slot_index,
                model_id,
                row,
                column,
                enemy_type,
                round(hp_mult * hp_scale, 4),
                round(atk_mult * atk_scale, 4),
                "",
                "",
                f"主塔固定敌阵：{theme_label}",
            ])
        return group_id

    def continuity_multipliers(total_substages, substage, mode):
        tower_patterns = {
            2: [(0.82, 0.72), (0.92, 0.80)],
            3: [(0.78, 0.68), (0.86, 0.75), (0.92, 0.80)],
            4: [(0.74, 0.64), (0.80, 0.70), (0.86, 0.75), (0.92, 0.80)],
            5: [(0.72, 0.62), (0.78, 0.68), (0.86, 0.75), (0.82, 0.72), (0.92, 0.80)],
        }
        fixed_encounter_patterns = {
            5: [(0.78, 0.68), (0.82, 0.72), (0.90, 0.80), (0.86, 0.76), (1.00, 0.88)],
        }
        patterns = fixed_encounter_patterns if mode == "FixedEncounter" else tower_patterns
        pattern = patterns.get(total_substages) or tower_patterns.get(total_substages) or tower_patterns[5]
        return pattern[max(0, min(substage - 1, len(pattern) - 1))]

    def encounter_unit_count(stage, encounter_type):
        slot_count = len(tower_stage_slot_levels(stage))
        return slot_count if encounter_type == "Monster" else min(3, slot_count)

    def encounter_identity_power_multiplier(stage, encounter_type):
        normal_count = encounter_unit_count(stage, "Monster")
        if encounter_type == "Elite":
            return 2.0 * 1.5 + max(0, encounter_unit_count(stage, encounter_type) - 1)
        if encounter_type == "Boss":
            return 2.5 * 1.75 + max(0, encounter_unit_count(stage, encounter_type) - 1)
        return max(1.0, float(normal_count))

    def tower_encounter_pressure_multiplier(stage, encounter_type, enemy_level):
        expected_team_power = max(
            main_tower_baseline_team_power(stage),
            main_tower_baseline_team_power_for_enemy_level(enemy_level))
        target_power = expected_team_power * tower_target_ratio(stage, encounter_type)
        enemy_unit_power = QUALITY_BASE_RATING_TARGETS["R"] * level_base_power_multiplier(enemy_level) * (
            1 + skill_rating_multiplier_for_level(enemy_level)
        )
        baseline_power = enemy_unit_power * encounter_identity_power_multiplier(stage, encounter_type)
        return math.sqrt(target_power / max(1, baseline_power)) * main_tower_enemy_pressure_scale(stage)

    def tower_substage_power_multipliers(stage, substage, encounter_type, enemy_level):
        base_hp, base_atk = continuity_multipliers(tower_substage_count(stage), substage, "Tower")
        pressure = tower_encounter_pressure_multiplier(stage, encounter_type, enemy_level)
        gate = overlevel_gate_multiplier(enemy_level)
        hp_floor, atk_floor = TOWER_EARLY_ENEMY_POWER_MULTIPLIERS.get(
            stage,
            (TOWER_MIN_ENEMY_POWER_MULTIPLIER, TOWER_MIN_ENEMY_POWER_MULTIPLIER))
        hp_multiplier = max(hp_floor, base_hp * pressure * gate)
        atk_multiplier = max(atk_floor, base_atk * pressure * gate)
        return round(hp_multiplier, 4), round(atk_multiplier, 4)

    trial_boss_models = {
        "stage_set_trial_water_giant": "char_sw_water_giant_warrior",
        "stage_set_trial_fire_dragon": "char_sw_fire_dragon",
        "stage_set_trial_wind_punisher": "char_sw_wind_steel_commander",
        "stage_set_trial_light_fortress": "char_sw_light_steel_commander",
        "stage_set_trial_dark_necropolis": "char_sw_dark_death_knight",
    }

    def stage_set_pool_id(stage_set_id):
        return f"pool_{stage_set_id}"

    def stage_set_boss_group_id(stage_set_id, stage):
        return f"boss_{stage_set_id}_stage_{stage}"

    def stage_set_drop_table_id(stage_set_id, encounter_type, stage, substage):
        return f"drop_{stage_set_id}_{encounter_type.lower()}_stage_{stage}_sub_{substage}"

    def stage_set_fixed_group_id(stage_set_id, group_id):
        return group_id if stage_set_id == "stage_set_origin" else f"{stage_set_id}_{group_id}"

    def resolve_stage_set_boss_model(stage_set_id, stage, default_boss_model_id, element=None):
        if stage_set_id in trial_boss_models:
            return trial_boss_models[stage_set_id]
        if element:
            for character in boss_characters:
                if character[IDX_ELEMENT] == element:
                    return character[IDX_ID]
            for character in normal_enemy_characters:
                if character[IDX_ELEMENT] == element:
                    return character[IDX_ID]
        return default_boss_model_id

    tower_stage_sets = [
        ("stage_set_origin", "", ORIGIN_TOWER_MAX_STAGE, "Origin", None, [], True, 1.0, "起始之塔"),
        ("stage_set_element_water", "Water", ELEMENT_TOWER_MAX_STAGE, "Element", "Water", ["Fire", "Wind"], False, 1.08, "水元素塔"),
        ("stage_set_element_fire", "Fire", ELEMENT_TOWER_MAX_STAGE, "Element", "Fire", ["Water", "Wind"], False, 1.08, "火元素塔"),
        ("stage_set_element_wind", "Wind", ELEMENT_TOWER_MAX_STAGE, "Element", "Wind", ["Water", "Fire"], False, 1.08, "风元素塔"),
        ("stage_set_element_light", "Light", ELEMENT_TOWER_MAX_STAGE, "Element", "Light", ["Water", "Fire", "Wind"], False, 1.10, "光元素塔"),
        ("stage_set_element_dark", "Dark", ELEMENT_TOWER_MAX_STAGE, "Element", "Dark", ["Water", "Fire", "Wind"], False, 1.10, "暗元素塔"),
        ("stage_set_trial_water_giant", "Water", 60, "Trial", "Water", ["Wind"], True, 1.16, "水巨人考验塔"),
        ("stage_set_trial_fire_dragon", "Fire", 60, "Trial", "Fire", ["Water"], True, 1.18, "火龙考验塔"),
        ("stage_set_trial_wind_punisher", "Wind", 60, "Trial", "Wind", ["Fire"], True, 1.17, "风惩罚者考验塔"),
        ("stage_set_trial_light_fortress", "Light", 60, "Trial", "Light", ["Water", "Wind"], True, 1.20, "光钢铁堡垒考验塔"),
        ("stage_set_trial_dark_necropolis", "Dark", 60, "Trial", "Dark", ["Fire", "Water"], True, 1.20, "暗死亡考验塔"),
    ]

    generated_stage_set_pools = set()
    for stage_set_id, stage_element, max_stage, stage_set_type, pool_element, secondary_elements, monster_bias, power_scale, stage_set_label in tower_stage_sets:
        for stage in range(1, max_stage + 1):
            stage_name_text_id = f"TXT_STAGE_{stage}_NAME" if stage_set_id == "stage_set_origin" else f"TXT_{stage_set_id.upper()}_STAGE_{stage}_NAME"
            if stage_set_id == "stage_set_origin":
                text_rows.append([stage_name_text_id, f"第{stage}层", f"Stage {stage}", "塔层名称"])
            else:
                text_rows.append([stage_name_text_id, f"{stage_set_label} 第{stage}层", f"{stage_set_label} Stage {stage}", "塔层名称"])
            difficulty_label, formation_label, boss_model_id, middle_ids, middle_labels, boss_skill_ids = stage_boss_plan[(stage - 1) % len(stage_boss_plan)]
            boss_model_id = resolve_stage_set_boss_model(stage_set_id, stage, boss_model_id, stage_element)
            round_limit = 18 if stage <= 15 else 22 if stage <= 45 else 26
            substage_count = tower_substage_count(stage)
            expected_team_power = expected_player_team_power(stage)
            skill_levels = expected_skill_levels_for_level(stage)
            monster_ratio = tower_target_ratio(stage, "Monster")
            elite_ratio = tower_target_ratio(stage, "Elite")
            boss_ratio = tower_target_ratio(stage, "Boss")
            sheets["TowerPowerTarget"].append([
                stage_set_id,
                stage,
                main_tower_max_enemy_level(stage),
                expected_player_member_count_for_stage(stage),
                skill_levels[0],
                skill_levels[1],
                skill_levels[2],
                round(skill_rating_multiplier_for_level(stage), 4),
                expected_unlocked_inscription_slots(stage),
                expected_inscription_count(stage),
                expected_inscription_quality(stage),
                round(expected_inscription_rating_multiplier(stage), 4),
                expected_family_prestige_level(stage),
                round(expected_family_prestige_rating_multiplier(stage), 4),
                round(expected_player_member_power(stage), 2),
                round(expected_team_power, 2),
                round(monster_ratio, 4),
                round(elite_ratio, 4),
                round(boss_ratio, 4),
                round(expected_team_power * monster_ratio, 2),
                round(expected_team_power * elite_ratio, 2),
                round(expected_team_power * boss_ratio, 2),
                f"{stage_set_label} 敌人强度按玩家预期成长反推",
            ])
            pool_id = stage_set_pool_id(stage_set_id)
            boss_group_id = stage_set_boss_group_id(stage_set_id, stage)
            sheets["TowerStage"].append([stage_set_id, stage, stage_name_text_id, substage_count, pool_id, boss_group_id, round_limit, f"{stage_set_label} {formation_label} {difficulty_label}"])
            max_enemy_level = max(tower_stage_slot_levels(stage))
            if pool_id not in generated_stage_set_pools:
                pool = stage_enemy_pool(stage, pool_element, secondary_elements, monster_bias)
                if not stage_enemy_pool_has_coverage(pool):
                    pool = stage_enemy_pool(stage)
                for character in pool:
                    pool_comment = f"{stage_set_label} 角色型小怪池候选" if character[IDX_IS_MONSTER] == "false" else f"{stage_set_label} 专用小怪池候选"
                    sheets["TowerEnemyPool"].append([pool_id, character[IDX_ID], 1, 60, tower_enemy_pool_weight(character, min(max_stage, 60)), 1, 5, character[IDX_DEFAULT_ROW], pool_comment])
                generated_stage_set_pools.add(pool_id)
            boss_multiplier = tower_boss_group_stat_multiplier(stage) * power_scale
            sheets["BossGroup"].append([boss_group_id, 1, boss_model_id, tower_stage_slot_levels(stage)[0], "Back", 2, round(boss_multiplier, 4), "", f"{stage_set_label} 首领 {formation_label} {difficulty_label}"])
            for substage in range(1, substage_count + 1):
                encounter_type = tower_substage_type(stage, substage)
                level = tower_substage_level(stage, substage)
                drop_table_id = stage_set_drop_table_id(stage_set_id, encounter_type, stage, substage)
                hp_mult, atk_mult = tower_substage_power_multipliers(stage, substage, encounter_type, level)
                hp_mult = round(hp_mult * power_scale, 4)
                atk_mult = round(atk_mult * power_scale, 4)
                fixed_theme = fixed_tower_theme(stage, substage, encounter_type) if stage_set_type == "Origin" else None
                enemy_group_id = ""
                comment = f"{stage_set_label} 连续小关配置"
                if fixed_theme:
                    enemy_group_id = stage_set_fixed_group_id(stage_set_id, append_fixed_tower_group(stage, substage, encounter_type, fixed_theme[0], fixed_theme[1]))
                    comment = f"{stage_set_label} 固定敌阵：{fixed_theme[1]}"
                sheets["TowerSubStage"].append([stage_set_id, stage, substage, encounter_type, level, hp_mult, atk_mult, enemy_group_id, drop_table_id, comment])

    sheets["TowerBossCharacterReward"].extend([
        ["stage_set_origin", 2, "char_sw_water_howl", "第3人：水霍尔，新手引导补充治疗辅助"],
        ["stage_set_origin", 4, "char_sw_fire_warbear", "第4人：火战熊，新手引导补充前排"],
        ["stage_set_origin", 6, "char_sw_wind_imp", "第5人：风小恶魔，新手引导补充输出"],
    ])

    def main_tower_inscription_quality_weights(stage):
        if stage < 10:
            return [("GREEN", 100)]
        if stage < 30:
            return [("GREEN", 85), ("BLUE", 15)]
        if stage < 60:
            return [("GREEN", 65), ("BLUE", 30), ("PURPLE", 5)]
        if stage < 100:
            return [("GREEN", 45), ("BLUE", 35), ("PURPLE", 15), ("ORANGE", 5)]
        return [("GREEN", 30), ("BLUE", 40), ("PURPLE", 22), ("ORANGE", 8)]

    def equipment_tier_for_stage(stage):
        if stage <= 1:
            return 1
        return min(90, max(10, ((stage - 1) // 10 + 1) * 10))

    def main_tower_inscription_books(stage, quality_id):
        result = []
        tier = equipment_tier_for_stage(stage)
        for profession_id, _, _, _ in equipment_professions:
            result.extend(book_ids_by_profession_quality_tier.get((profession_id, quality_id, tier), []))
        return result

    starter_equipment_reward_order_by_stage = {
        1: [("Defense", "Weapon"), ("Defense", "Top"), ("Defense", "Bottom")],
        2: [("Support", "Weapon"), ("Support", "Top"), ("Support", "Bottom")],
        3: [("Attack", "Weapon"), ("Attack", "Top"), ("Attack", "Bottom")],
        4: [("Defense", "Weapon"), ("Defense", "Top"), ("Defense", "Bottom")],
        5: [("Defense", "Shoes"), ("Defense", "Hands"), ("Defense", "Accessory")],
        6: [("Attack", "Weapon"), ("Attack", "Top"), ("Attack", "Bottom")],
        7: [("Support", "Bottom")],
        8: [("Support", "Shoes")],
        9: [("Attack", "Bottom")],
        10: [("Attack", "Shoes")],
        11: [("Defense", "Hands")],
        12: [("Defense", "Accessory")],
        13: [("Support", "Hands")],
        14: [("Support", "Accessory")],
        15: [("Attack", "Hands")],
        16: [("Attack", "Accessory")],
        17: [("Defense", "Bottom")],
        18: [("Attack", "Bottom")],
        19: [("Support", "Bottom")],
        20: [("Defense", "Shoes")],
        21: [("Attack", "Shoes")],
        22: [("Support", "Shoes")],
        23: [("Defense", "Hands")],
        24: [("Attack", "Hands")],
        25: [("Support", "Hands")],
        26: [("Defense", "Accessory")],
        27: [("Attack", "Accessory")],
        28: [("Support", "Accessory")],
        29: [("Defense", "Top")],
        30: [("Attack", "Top")],
    }

    def main_tower_forced_reward_books(stage):
        if stage < 1:
            return []
        if stage >= 10:
            return []
        rewards = []
        available = {row[0] for row in sheets["InscriptionBook"][1:]}
        for profession_id, slot_id in starter_equipment_reward_order_by_stage.get(stage, []):
            book_id = f"book_{profession_id.lower()}_t1_{slot_id.lower()}_green"
            if book_id in available:
                rewards.append(book_id)
        return rewards

    def append_fixed_book_drops(table_id, drop_item_prefix, stage, books, total_weight, comment):
        if not books:
            return
        base_weight = total_weight // len(books)
        remainder = total_weight % len(books)
        for index, book_id in enumerate(books):
            weight = base_weight + (1 if index < remainder else 0)
            sheets["DropTable"].append([
                table_id,
                f"{drop_item_prefix}_{book_id}",
                "InscriptionBook",
                book_id,
                weight,
                1,
                1,
                "N",
                stage,
                stage,
                comment,
            ])

    def append_inscription_drops(table_id, drop_item_prefix, stage, total_weight, comment):
        forced_books = main_tower_forced_reward_books(stage)
        if forced_books:
            append_fixed_book_drops(table_id, drop_item_prefix, stage, forced_books, total_weight, comment)
            return

        quality_weights = main_tower_inscription_quality_weights(stage)
        total_quality_weight = sum(max(0, weight) for _, weight in quality_weights)
        for quality_id, quality_weight in main_tower_inscription_quality_weights(stage):
            books = main_tower_inscription_books(stage, quality_id)
            if not books or quality_weight <= 0 or total_quality_weight <= 0:
                continue
            quality_total_weight = round(total_weight * quality_weight / total_quality_weight)
            base_weight = quality_total_weight // len(books)
            remainder = quality_total_weight % len(books)
            for index, book_id in enumerate(books):
                weight = base_weight + (1 if index < remainder else 0)
                if weight <= 0:
                    continue
                sheets["DropTable"].append([
                    table_id,
                    f"{drop_item_prefix}_{book_id}",
                    "InscriptionBook",
                    book_id,
                    weight,
                    1,
                    1,
                    quality_id,
                    stage,
                    stage,
                    comment,
                ])

    for stage in range(1, ORIGIN_TOWER_MAX_STAGE + 1):
        repeat_ratio = 10 + (stage - 1) * 90 / max(1, ORIGIN_TOWER_MAX_STAGE - 1)
        forced_books = main_tower_forced_reward_books(stage)
        repeat_comment = "前期首通固定 1 级装备；同层不重复，教程层可一次掉落多件" if forced_books else f"重复刷首领关装备按首通约 {repeat_ratio:.1f}:1 衰减"
        for substage in range(1, tower_substage_count(stage) + 1):
            encounter_type = tower_substage_type(stage, substage)
            table_id = stage_set_drop_table_id("stage_set_origin", encounter_type, stage, substage)
            if encounter_type == "Monster":
                sheets["DropTable"].append([table_id, f"monster_stage_{stage}_sub_{substage}_gold", "Currency", "Gold", 1000, 0, 0, "R", stage, stage, "小怪关仅掉落金币；金币数量由主线基础金币结算"])
            elif encounter_type == "Elite":
                sheets["DropTable"].append([table_id, f"elite_stage_{stage}_sub_{substage}_diamond", "Currency", "Diamond", 50, 1, 3, "R", stage, stage, "精英 5% 概率掉落钻石"])
            elif encounter_type == "Boss":
                sheets["DropTable"].append([table_id, f"boss_stage_{stage}_sub_{substage}_diamond", "Currency", "Diamond", 1000, 100, 100, "R", stage, stage, "首领固定掉落钻石"])
                sheets["DropTable"].append([table_id, f"boss_stage_{stage}_sub_{substage}_permanent_reputation_item", "ReputationItem", "PermanentReputation", 1000, 1, 1, "R", stage, stage, "起始之塔每层首次击败最后首领掉落永久声望道具"])
                append_inscription_drops(table_id, f"boss_stage_{stage}_sub_{substage}", stage, 1000, f"首领场首通至少掉 1 件成品装备；{repeat_comment}")

    story_chapters = [
        ("入塔", "塔门后的风带着铁锈味，墙面还留着前人点燃火把的黑痕。", "石阶在脚下合拢，守门人的影子从门缝里站起。", "守门人：第一步已经交给塔了。"),
        ("旧营地", "废弃营火旁散着空药瓶，像有人刚刚离开，又像已经离开很多年。", "营地旗帜无风自动，旗影里传来低沉的脚步声。", "守门人：后来者，总要读完前人的失败。"),
        ("失序层", "楼梯向上延伸，却把队伍带回相同的门牌前。", "门牌同时翻转，露出守门人刻在背面的名字。", "守门人：方向在这里没有意义。"),
        ("守门人", "这一层安静得不像战场，只有盔甲摩擦地面的回音。", "回音停下时，守门人已经站在队伍正前方。", "守门人：想继续，就证明你们不是幻影。"),
        ("断层记忆", "墙里浮出断续画面，像塔把某场灾难切成了碎片。", "碎片拼成一张王座，守门人坐在空缺的位置上。", "守门人：真相从来不会完整出现。"),
        ("伪塔顶", "远处露出天空的颜色，但风里没有一点自由的味道。", "出口忽然坍缩成门，守门人从门后按住塔铃。", "守门人：你们看到的出口，只是塔愿意给的答案。"),
        ("反向爬升", "越往上走，脚下越像深井，头顶反而传来地下水声。", "井声变成鼓点，守门人沿着倒悬的台阶走来。", "守门人：往上或往下，都只是靠近塔心。"),
        ("前代团真相", "墙上出现一排旧徽记，每一个都属于曾经登塔的队伍。", "徽记逐一熄灭，只剩守门人胸前那枚仍在发亮。", "守门人：我们也曾以为自己会抵达终点。"),
        ("塔心外壳", "塔壁开始像活物一样收缩，逼迫队伍踏进更窄的通道。", "通道尽头裂开一只巨眼，守门人从瞳孔中落下。", "守门人：塔已经注意到你们了。"),
        ("结算之门", "第九十九层没有天空，只有一扇等待开启的黑门。", "门缝中传出第一层的风声，最后的守门人拔出钥印。", "守门人：通关不是离开，是被允许看见下一座塔。"),
    ]
    for stage in range(1, ORIGIN_TOWER_MAX_STAGE + 1):
        chapter = story_chapters[min((stage - 1) // 10, len(story_chapters) - 1)]
        text_rows.append([
            f"TXT_TOWER_STORY_STAGE_{stage}_ENTRY",
            f"【{chapter[0]}】第{stage}层。{chapter[1]}",
            "",
            "塔层入层剧情",
        ])
        text_rows.append([
            f"TXT_TOWER_STORY_STAGE_{stage}_BOSS",
            f"进度已满。{chapter[2]}",
            "",
            "BOSS 前剧情",
        ])
        text_rows.append([
            f"TXT_TOWER_STORY_STAGE_{stage}_BOSS_LINE",
            chapter[3],
            "",
            "BOSS 开场短句",
        ])

    text_rows.extend([
        ["TXT_TUTORIAL_EMPTY", "", "", "强制新手引导空文本"],
        ["TXT_TUTORIAL_STEP_001", "我是风小仙子。先看完这场战斗，点小手继续。", "", "强制新手引导第 1 步"],
        ["TXT_TUTORIAL_STEP_002", "一层训练塔里会有多个小关。刚才只是第 1 小关，继续打完本层首领才算真正通关这一层。", "", "强制新手引导第 2 步"],
        ["TXT_TUTORIAL_STEP_003", "击败首领后不会自动进入下一层。这一层掉了三件防御装备，先给前排补起来。", "", "强制新手引导第 3 步"],
        ["TXT_TUTORIAL_STEP_004", "点战场里的风流浪者，我会直接在战斗详情里带你升级和穿装备。", "", "强制新手引导第 4 步"],
        ["TXT_TUTORIAL_STEP_005", "把风流浪者升到5级。前排站稳后更能扛伤。", "", "强制新手引导第 5 步"],
        ["TXT_TUTORIAL_STEP_006", "先点武器栏位，穿上第1层掉落的防御武器。", "", "强制新手引导第 6 步"],
        ["TXT_TUTORIAL_STEP_006_SELECT", "选择这件防御武器。", "", "强制新手引导第 6 步：选择装备"],
        ["TXT_TUTORIAL_STEP_006_CONFIRM", "点穿戴，把防御武器放进栏位。", "", "强制新手引导第 6 步：确认穿戴"],
        ["TXT_TUTORIAL_STEP_007", "再点上衣栏位，把第1层掉落的防御上衣也穿上。", "", "强制新手引导第 7 步"],
        ["TXT_TUTORIAL_STEP_007_SELECT", "选择这件防御上衣。", "", "强制新手引导第 7 步：选择装备"],
        ["TXT_TUTORIAL_STEP_007_CONFIRM", "点穿戴，风流浪者已经有两件基础装备了。", "", "强制新手引导第 7 步：确认穿戴"],
        ["TXT_TUTORIAL_STEP_008", "再点裤子栏位，把第1层掉落的防御裤子也穿上。", "", "强制新手引导第 8 步"],
        ["TXT_TUTORIAL_STEP_008_SELECT", "选择这件防御裤子。", "", "强制新手引导第 8 步：选择装备"],
        ["TXT_TUTORIAL_STEP_008_CONFIRM", "点穿戴，完成这件装备。", "", "强制新手引导第 8 步：确认穿戴"],
        ["TXT_TUTORIAL_STEP_009", "很好。点下一层，进入第2层。", "", "强制新手引导第 9 步"],
        ["TXT_TUTORIAL_STEP_010", "这是防御图标。流浪者是防御职业，负责站前排扛伤，保护后排。", "", "强制新手引导第 10 步：防御职业图标"],
        ["TXT_TUTORIAL_STEP_011", "这是攻击图标。地狱犬是攻击职业，负责尽快击倒敌人。", "", "强制新手引导第 11 步：攻击职业图标"],
        ["TXT_TUTORIAL_STEP_012", "这是辅助图标。辅助负责治疗和推进队友行动。点战场里的水霍尔。", "", "强制新手引导第 12 步：辅助职业图标"],
        ["TXT_TUTORIAL_STEP_013", "把水霍尔升到5级。辅助站得住，队伍会更安全。", "", "强制新手引导第 13 步"],
        ["TXT_TUTORIAL_STEP_014", "点一键装备。它会把排序最靠前的可用装备，自动穿到对应的6个装备槽里。", "", "强制新手引导第 14 步"],
        ["TXT_TUTORIAL_STEP_015", "点下一层，进入第3层。", "", "强制新手引导第 15 步"],
        ["TXT_TUTORIAL_STEP_016", "点战场里的火地狱犬，给他升到5级并用一键装备补上攻击装备。", "", "强制新手引导第 16 步"],
        ["TXT_TUTORIAL_STEP_017", "把火地狱犬升到5级。输出提高后，首领会倒得更快。", "", "强制新手引导第 17 步"],
        ["TXT_TUTORIAL_STEP_018", "点一键装备，把第3层掉落的攻击装备一次穿好。", "", "强制新手引导第 18 步"],
        ["TXT_TUTORIAL_STEP_019", "点下一层，进入第4层。", "", "强制新手引导第 19 步"],
        ["TXT_TUTORIAL_STEP_020", "火战熊加入啦。点战场里的火战熊。", "", "强制新手引导第 20 步"],
        ["TXT_TUTORIAL_STEP_021", "把火战熊升到5级。双前排会让队伍更稳。", "", "强制新手引导第 21 步"],
        ["TXT_TUTORIAL_STEP_022", "点一键装备，把第4层掉落的防御装备一次穿好。", "", "强制新手引导第 22 步"],
        ["TXT_TUTORIAL_STEP_023", "现在去队伍页，把火战熊挪到中路前排。", "", "强制新手引导第 23 步"],
        ["TXT_TUTORIAL_STEP_024", "按小手提示拖动火战熊，放到中路前排。", "", "强制新手引导第 24 步"],
        ["TXT_TUTORIAL_STEP_025", "站位调整好了，点队伍按钮关闭队伍界面，回到主线战斗。", "", "强制新手引导第 25 步"],
        ["TXT_TUTORIAL_STEP_026", "点下一层，进入第5层。", "", "强制新手引导第 26 步"],
        ["TXT_TUTORIAL_STEP_027", "", "", "强制新手引导第 27 步已废弃：战斗固定1.5倍速"],
        ["TXT_TUTORIAL_STEP_028", "再点统计，看输出、承伤和治疗表现。", "", "强制新手引导第 28 步"],
        ["TXT_TUTORIAL_STEP_029", "第5层又掉了三件防御装备。点风流浪者，准备突破。", "", "强制新手引导第 29 步"],
        ["TXT_TUTORIAL_STEP_030", "把风流浪者升到9级。点升级。", "", "强制新手引导第 30 步"],
        ["TXT_TUTORIAL_STEP_031", "点一键装备，把剩下的鞋子、手部和装饰补齐。穿齐6件后才能突破到10级。", "", "强制新手引导第 31 步"],
        ["TXT_TUTORIAL_STEP_032", "现在按钮变成突破了。点突破，让风流浪者从9级突破到10级。", "", "强制新手引导第 32 步"],
        ["TXT_TUTORIAL_STEP_033", "点下一层，进入第6层。", "", "强制新手引导第 33 步"],
        ["TXT_TUTORIAL_STEP_034", "风小恶魔加入啦。点战场里的风小恶魔。", "", "强制新手引导第 34 步"],
        ["TXT_TUTORIAL_STEP_035", "把风小恶魔升到5级。第二个输出也要能立刻上场。", "", "强制新手引导第 35 步"],
        ["TXT_TUTORIAL_STEP_036", "点一键装备，把第6层掉落的攻击装备一次穿好。", "", "强制新手引导第 36 步"],
        ["TXT_TUTORIAL_STEP_037", "点下一层，进入第7层。", "", "强制新手引导第 37 步"],
        ["TXT_TUTORIAL_STEP_038", "这里是冒险日记。主线任务会一直提醒你当前该推进哪一层。", "", "强制新手引导第 38 步"],
        ["TXT_TUTORIAL_STEP_039", "继续按冒险日记的当前目标前进。出发吧。", "", "强制新手引导第 39 步"],
        ["TXT_TUTORIAL_CHAPTER_001", "先去边境村。任务会挂在具体地点上，地图上的队伍头像代表我们现在的位置。", "", "章节地图新手引导：打开村庄"],
        ["TXT_TUTORIAL_CHAPTER_002", "村内可以和NPC或指令互动。先点村长，看看他有什么委托。", "", "章节地图新手引导：打开村长选项"],
        ["TXT_TUTORIAL_CHAPTER_003", "带叹号的是当前主线。点村长的委托，剧情会在上半区演出。", "", "章节地图新手引导：推进村长任务"],
        ["TXT_TUTORIAL_CHAPTER_004", "现在去恶犬荒野。野外区域会显示怪物等级、掉落和挂机入口。", "", "章节地图新手引导：打开恶犬荒野"],
        ["TXT_TUTORIAL_CHAPTER_005", "点挂机，队伍会从地图状态切到战斗状态，开始清理这个地块。", "", "章节地图新手引导：开始野外挂机"],
        ["TXT_BATTLE_STATS", "统计", "Stats", "战斗统计按钮"],
        ["TXT_UI_TOWER_ARCHIVE", "塔志", "Tower Log", "塔志入口"],
        ["TXT_UI_BOSS_ECHO", "守门回响", "Gatekeeper Echo", "BOSS 前剧情标题"],
        ["TXT_UI_SKIP", "跳过", "Skip", "跳过按钮"],
        ["TXT_UI_CHALLENGE_BOSS", "挑战首领", "Challenge Boss", "挑战首领按钮"],
        ["TXT_UI_ENTRY_RECORD", "入层记录", "Entry Record", "塔志分组"],
        ["TXT_UI_BEFORE_BOSS", "挑战首领前", "Before Boss", "塔志分组"],
        ["TXT_UI_BOSS_LINE_LABEL", "开场短句", "Opening Line", "塔志分组"],
        ["TXT_UI_BOSS_BATTLE_START", "首领战开始", "Boss Battle Start", "塔志分组"],
        ["TXT_UI_GATE_READY", "守门已现", "Gatekeeper Revealed", "塔身状态"],
        ["TXT_UI_CLIMBING", "爬塔推进中", "Climbing", "塔身状态"],
        ["TXT_UI_BOSS_GATE_READY", "首领门已开启", "Boss Gate Open", "塔身门状态"],
        ["TXT_UI_BOSS_GATE_LOCKED", "首领门", "Boss Gate", "塔身门状态"],
        ["TXT_UI_AT_GATE", "门前", "At Gate", "队伍位置"],
        ["TXT_UI_CLIMB_STEP", "继续攀登", "Keep Climbing", "爬升过场"],
        ["TXT_UI_NEXT_GATE", "下一战门前", "Next Gate", "爬升过场目标"],
        ["TXT_UI_ASCEND_STAIRS", "沿阶上行", "Ascend Stairs", "BOSS 胜利上楼过场"],
        ["TXT_UI_MONSTER_ENCOUNTER", "遇到新的怪物", "Monster Encountered", "前进后遇敌事件"],
        ["TXT_UI_LOOT_DISCOVERY", "战利品已收入背包", "Loot collected", "掉落发现事件"],
        ["TXT_UI_EVENT", "事件", "Events", "事件入口"],
        ["TXT_UI_EVENT_LIST", "事件列表", "Event List", "事件页签"],
        ["TXT_UI_EVENT_GARRISONS", "驻扎队伍", "Garrisons", "事件页签"],
        ["TXT_UI_EVENT_GARRISON_TAB_COUNT", "驻扎队伍 {0}/{1}", "Garrisons {0}/{1}", "事件页签数量"],
        ["TXT_UI_EVENT_EMPTY", "暂无事件", "No Events", "事件空态"],
        ["TXT_UI_EVENT_EMPTY_HINT", "下一次刷新后会出现新的战斗机会。", "New battle opportunities appear after the next refresh.", "事件空态提示"],
        ["TXT_UI_EVENT_REFRESH_REMAINING", "下次刷新：{0}小时{1}分", "Refresh in {0}h {1}m", "事件刷新剩余"],
        ["TXT_UI_EVENT_EXPLORATION_PROGRESS", "探险 Lv.{0}  经验 {1}/{2}", "Adventure Lv.{0}  EXP {1}/{2}", "事件探险等级进度"],
        ["TXT_UI_EVENT_REQUIRED_MEMBERS", "正好{0}人", "Exactly {0}", "事件人数要求"],
        ["TXT_UI_EVENT_PREVIEW", "预览", "Preview", "事件预览按钮"],
        ["TXT_UI_EVENT_CONDITION_LABEL", "条件", "Conditions", "事件条件标题"],
        ["TXT_UI_EVENT_BOSS_LABEL", "首领", "Boss", "事件首领标题"],
        ["TXT_UI_EVENT_REWARD_LABEL", "胜利掉落", "Victory Drop", "事件胜利掉落标题"],
        ["TXT_UI_EVENT_REWARD_FORMAT", "金币{0} + {1}装备", "{0} gold + {1} gear", "事件胜利掉落格式"],
        ["TXT_UI_EVENT_GARRISON_RATE_LABEL", "驻扎产出", "Garrison Yield", "驻扎产出标题"],
        ["TXT_UI_GOLD_PER_MINUTE", "金币/分", " gold/min", "金币每分钟单位"],
        ["TXT_UI_EVENT_TEAM", "阵容", "Lineup", "事件阵容"],
        ["TXT_UI_EVENT_SELECT_TEAM", "配置队伍", "Set Team", "事件配置队伍按钮"],
        ["TXT_UI_EVENT_TEAM_COUNT", "已选择 {0}/{1}", "Selected {0}/{1}", "事件队伍选择数量"],
        ["TXT_UI_EVENT_CHALLENGE", "进入战斗", "Start", "事件挑战按钮"],
        ["TXT_UI_EVENT_FAILED", "事件失败", "Event Failed", "事件失败"],
        ["TXT_UI_EVENT_START_LOG", "事件开始：{0}", "Event started: {0}", "事件开始日志"],
        ["TXT_UI_EVENT_VICTORY_REWARD", "事件胜利，战利品已获得。", "Event cleared. Loot collected.", "事件胜利战斗提示"],
        ["TXT_UI_EVENT_VICTORY_TITLE", "事件胜利", "Event Cleared", "事件胜利标题"],
        ["TXT_UI_EVENT_VICTORY_BODY", "本次胜利掉落：{0}\n是否让这支队伍原地驻扎，继续产出资源？", "Victory rewards: {0}\nGarrison this team here for ongoing resources?", "事件胜利驻扎选择"],
        ["TXT_UI_EVENT_ABANDON_GARRISON", "不驻扎", "Do Not Garrison", "放弃驻扎按钮"],
        ["TXT_UI_EVENT_GARRISON", "驻扎", "Garrison", "驻扎按钮"],
        ["TXT_UI_EVENT_GARRISON_SUCCESS", "队伍已驻扎", "Team garrisoned", "驻扎成功日志"],
        ["TXT_UI_EVENT_REPLACE_GARRISON", "替换驻扎队伍", "Replace Garrison", "替换驻扎标题"],
        ["TXT_UI_EVENT_REPLACE_HINT", "驻扎名额已满。选择一支旧驻扎队伍替换，旧队未领取资源会自动领取。", "Garrison slots are full. Replacing an old team automatically claims its stored resources.", "替换驻扎说明"],
        ["TXT_UI_EVENT_REPLACE", "替换", "Replace", "替换按钮"],
        ["TXT_UI_EVENT_GARRISON_LIMIT", "驻扎名额 {0}/{1}", "Garrisons {0}/{1}", "驻扎名额"],
        ["TXT_UI_EVENT_NO_GARRISON", "暂无驻扎队伍", "No Garrisons", "驻扎空态"],
        ["TXT_UI_EVENT_NO_GARRISON_HINT", "事件胜利后可以选择驻扎，队伍会持续产出资源。", "After clearing an event, you may garrison the team for ongoing resources.", "驻扎空态提示"],
        ["TXT_UI_EVENT_STORED_GOLD", "累计金币 {0}", "Stored gold {0}", "驻扎累计金币"],
        ["TXT_UI_EVENT_CLAIM", "领取", "Claim", "领取按钮"],
        ["TXT_UI_EVENT_RECALL", "召回", "Recall", "召回按钮"],
        ["TXT_UI_EVENT_CLAIM_LOG", "驻扎领取：金币+{0}，装备+{1}", "Garrison claimed: gold +{0}, gear +{1}", "驻扎领取日志"],
        ["TXT_UI_EVENT_RECALL_LOG", "队伍已召回：金币+{0}，装备+{1}", "Team recalled: gold +{0}, gear +{1}", "驻扎召回日志"],
        ["TXT_UI_EVENT_STATUS_MAIN", "主线", "Main", "角色占用状态"],
        ["TXT_UI_EVENT_STATUS_GARRISON", "驻扎", "Garrisoned", "角色占用状态"],
        ["TXT_UI_EVENT_STATUS_FREE", "空闲", "Free", "角色占用状态"],
        ["TXT_UI_EXPLORATION", "探险", "Adventure", "探险入口"],
        ["TXT_UI_EXPLORATION_CHAPTER_TITLE", "第{0}章", "Chapter {0}", "探险章节标题"],
        ["TXT_UI_EXPLORATION_ROUTE_TITLE", "起始之路 {0}-{1}", "Origin Road {0}-{1}", "探险路线标题"],
        ["TXT_UI_EXPLORATION_CONQUERED", "已征服", "Conquered", "探险地块状态"],
        ["TXT_UI_EXPLORATION_CURRENT", "当前关卡", "Current", "探险地块状态"],
        ["TXT_UI_EXPLORATION_LOCKED", "未解锁", "Locked", "探险地块状态"],
        ["TXT_UI_EXPLORATION_TREASURE", "探险宝箱", "Adventure Chest", "探险宝箱"],
        ["TXT_UI_EXPLORATION_TREASURE_HINT", "已征服的地块会持续产出资源；第一版先展示入口和领取反馈。", "Conquered nodes produce resources over time. This first pass keeps the entry and claim feedback.", "探险宝箱说明"],
        ["TXT_UI_EXPLORATION_CLAIM_SUCCESS", "探险宝箱已领取", "Adventure chest claimed", "探险宝箱领取反馈"],
        ["TXT_UI_EXPLORATION_CHALLENGE", "挑战", "Challenge", "探险挑战按钮"],
        ["TXT_UI_EXPLORATION_STAGE_LIST", "关卡", "Stages", "探险关卡列表标题"],
        ["TXT_UI_EXPLORATION_STAGE_CURRENT", "当前关卡 {0}/10", "Current stage {0}/10", "探险关卡进度"],
        ["TXT_UI_EXPLORATION_REWARD", "奖励", "Rewards", "探险奖励标题"],
        ["TXT_UI_EXPLORATION_LOCK_HINT", "通关上一关后解锁", "Clear the previous stage to unlock", "探险关卡锁定说明"],
        ["TXT_UI_EXPLORATION_MILESTONE", "第{0}关", "Stage {0}", "探险里程碑"],
        ["TXT_UI_EXPLORATION_PASSED", "已通关", "Cleared", "探险关卡通关章"],
        ["TXT_UI_EXPLORATION_OCCUPATION_REWARD", "占领奖励", "Occupation", "探险占领奖励"],
        ["TXT_UI_EXPLORATION_OCCUPY", "占领", "Occupy", "探险占领按钮"],
        ["TXT_UI_EXPLORATION_PREP_TITLE", "探险队伍", "Adventure Team", "探险布阵标题"],
        ["TXT_UI_EXPLORATION_ENEMY_SIDE", "敌方", "Enemies", "探险敌方标题"],
        ["TXT_UI_EXPLORATION_ONE_KEY", "一键上阵", "Auto Deploy", "探险布阵按钮"],
        ["TXT_UI_EXPLORATION_DEPLOY_SAVED", "探险队伍已保存", "Adventure team saved", "探险布阵反馈"],
        ["TXT_UI_EXPLORATION_START", "出战", "Deploy", "探险出战按钮"],
        ["TXT_UI_EXPLORATION_VICTORY_TITLE", "战斗胜利", "Victory", "探险胜利标题"],
        ["TXT_UI_EXPLORATION_DEFEAT_TITLE", "战斗失败", "Defeat", "探险失败标题"],
        ["TXT_UI_EXPLORATION_VICTORY_BODY", "队伍攻下了第{0}关。", "The team cleared stage {0}.", "探险胜利说明"],
        ["TXT_UI_EXPLORATION_DEFEAT_BODY", "队伍需要整备后再次挑战。", "The team needs to regroup before trying again.", "探险失败说明"],
        ["TXT_UI_EXPLORATION_RETURN_MAP", "返回地图", "Map", "探险返回按钮"],
        ["TXT_UI_EXPLORATION_NEXT_STAGE", "下一关", "Next Stage", "探险下一关按钮"],
        ["TXT_UI_EXPLORATION_BATTLE_ROUTE", "起始之路·{0}-{1}", "Origin Road {0}-{1}", "探险战斗路线"],
        ["TXT_UI_EXPLORATION_NO_TEAM", "探险队伍为空，请先上阵仆从。", "Adventure team is empty. Deploy servants first.", "探险无队伍提示"],
        ["TXT_UI_EXPLORATION_LOCK_SHORT", "锁", "Lock", "探险锁定短标"],
        ["TXT_UI_EXPLORATION_NODE_01", "营地", "Camp", "探险地块名"],
        ["TXT_UI_EXPLORATION_NODE_02", "林口", "Forest Gate", "探险地块名"],
        ["TXT_UI_EXPLORATION_NODE_03", "溪桥", "Creek Bridge", "探险地块名"],
        ["TXT_UI_EXPLORATION_NODE_04", "哨站", "Outpost", "探险地块名"],
        ["TXT_UI_EXPLORATION_NODE_05", "旧寨", "Old Fort", "探险地块名"],
        ["TXT_UI_EXPLORATION_NODE_06", "荒丘", "Wasted Hill", "探险地块名"],
        ["TXT_UI_EXPLORATION_NODE_07", "石门", "Stone Gate", "探险地块名"],
        ["TXT_UI_EXPLORATION_NODE_08", "密林", "Deep Woods", "探险地块名"],
        ["TXT_UI_EXPLORATION_NODE_09", "古道", "Old Trail", "探险地块名"],
        ["TXT_UI_EXPLORATION_NODE_10", "起始", "Origin", "探险地块名"],
        ["TXT_UI_FILTER_ALL", "全", "All", "通用筛选"],
        ["TXT_UI_ELEMENT_WATER", "水", "Water", "元素筛选"],
        ["TXT_UI_ELEMENT_FIRE", "火", "Fire", "元素筛选"],
        ["TXT_UI_ELEMENT_WIND", "风", "Wind", "元素筛选"],
        ["TXT_UI_LOGIN_TITLE", "掌上探险团", "Pocket Expedition", "登录标题"],
        ["TXT_UI_LOGIN_SUBTITLE", "起始之路，今日启程", "The origin road begins today", "登录副标题"],
        ["TXT_UI_LOGIN_AGE", "16+", "16+", "登录适龄提示"],
        ["TXT_UI_LOGIN_AGE_HINT", "适龄提示", "Age Notice", "登录适龄提示"],
        ["TXT_UI_LOGIN_CLEAR_CACHE", "清理缓存", "Clear", "登录入口"],
        ["TXT_UI_LOGIN_CUSTOMER_SERVICE", "客服", "Support", "登录入口"],
        ["TXT_UI_LOGIN_NOTICE", "公告", "Notice", "登录入口"],
        ["TXT_UI_LOGIN_AGREEMENT", "协议", "Terms", "登录入口"],
        ["TXT_UI_LOGIN_PRIVACY", "隐私", "Privacy", "登录入口"],
        ["TXT_UI_LOGIN_SERVER_CURRENT", "001服 起始之路", "001 Origin Road", "登录当前服务器"],
        ["TXT_UI_LOGIN_SERVER_LATEST", "最新", "Latest", "登录当前服务器标签"],
        ["TXT_UI_LOGIN_SWITCH_SERVER", "点击换服", "Switch Server", "登录换服按钮"],
        ["TXT_UI_LOGIN_ENTER", "进入游戏", "Enter Game", "登录按钮"],
        ["TXT_UI_LOGIN_TOWER_RECORD", "主塔记录：第{0}层", "Tower record: Floor {0}", "旧登录记录"],
        ["TXT_UI_LOGIN_RESET_ACCOUNT", "重置账号", "Reset Account", "旧登录重置"],
        ["TXT_UI_LOGIN_FOOTER", "抵制不良游戏，拒绝盗版游戏。注意自我保护，谨防受骗上当。", "Play responsibly. Protect your account and avoid scams.", "登录底部提示"],
        ["TXT_UI_LOGIN_PLACEHOLDER", "该入口暂未开放。", "This entry is not available yet.", "登录占位提示"],
        ["TXT_UI_LOGIN_SERVER_LIST", "服务器列表", "Server List", "选服标题"],
        ["TXT_UI_LOGIN_SERVER_RECENT", "最近登录", "Recent", "选服页签"],
        ["TXT_UI_LOGIN_SERVER_RECOMMENDED", "推荐服", "Recommended", "选服页签"],
        ["TXT_UI_LOGIN_SERVER_THEME_01", "起始之路", "Origin Road", "选服页签"],
        ["TXT_UI_LOGIN_SERVER_THEME_02", "边境风雨", "Frontier Rain", "选服页签"],
        ["TXT_UI_LOGIN_SERVER_THEME_03", "远征前夜", "Expedition Eve", "选服页签"],
        ["TXT_UI_LOGIN_SERVER_CARD", "001服 起始之路", "001 Origin Road", "选服服务器卡"],
        ["TXT_UI_LOGIN_SERVER_LEGEND", "新服  火爆  维护", "New  Hot  Maintenance", "选服图例"],
        ["TXT_UI_CAMP_DEFAULT_NAME", "起始之塔", "Origin Tower", "营地默认塔名"],
        ["TXT_UI_CAMP_STAGE_LABEL", "当前据点", "Current Post", "营地阶段标签"],
        ["TXT_UI_CAMP_NAV_HINT", "整理队伍，继续推进", "Prepare the team and move on", "营地导航提示"],
        ["TXT_UI_CAMP_GOLD", "金币", "Gold", "营地金币标签"],
        ["TXT_UI_CAMP_CHAPTER", "章节", "Chapter", "营地章节标签"],
        ["TXT_UI_CAMP_CHARACTERS", "角色", "Characters", "营地角色标签"],
        ["TXT_UI_CAMP_GO_TOWER", "前往高塔", "Go Tower", "营地前往高塔按钮"],
        ["TXT_UI_CAMP_PROGRESS", "进度：第{0}/{1}层", "Progress: Floor {0}/{1}", "营地进度"],
        ["TXT_UI_CAMP_STAGE_SUFFIX", "层", "F", "营地层数后缀"],
        ["TXT_UI_QUEST_TITLE", "冒险日记", "Adventure Diary", "任务入口"],
        ["TXT_UI_QUEST_UNAVAILABLE_TITLE", "冒险日记暂未开放", "Adventure Diary locked", "任务空态标题"],
        ["TXT_UI_QUEST_UNAVAILABLE_BODY", "先完成前几层训练，我会在第7层后把主线目标整理成冒险日记。", "Finish the early training first. Main goals unlock after stage 7.", "任务空态说明"],
        ["TXT_UI_ADVENTURE_DIARY_TITLE", "冒险日记", "Adventure Diary", "冒险日记标题"],
        ["TXT_UI_ADVENTURE_DIARY_LOCKED_TITLE", "冒险日记暂未开放", "Adventure Diary locked", "冒险日记锁定标题"],
        ["TXT_UI_ADVENTURE_DIARY_LOCKED_BODY", "先完成前几层训练，我会在第7层后把主线目标整理成冒险日记。", "Finish the early training first. Main goals unlock after stage 7.", "冒险日记锁定说明"],
        ["TXT_UI_ADVENTURE_DIARY_CURRENT", "当前主线", "Current Quest", "冒险日记当前主线"],
        ["TXT_UI_ADVENTURE_DIARY_STAGE_BODY", "当前目标：通关起始之塔第{0}层", "Current goal: clear Origin Tower stage {0}", "冒险日记当前主线目标"],
        ["TXT_UI_CONFIRM", "确定", "Confirm", "确认按钮"],
        ["TXT_UI_CANCEL", "取消", "Cancel", "取消按钮"],
        ["TXT_UI_BAG_TAB_ALL", "全部", "All", "背包页签"],
        ["TXT_UI_BAG_TAB_EQUIPMENT", "装备", "Gear", "背包页签"],
        ["TXT_UI_BAG_TAB_CURRENCY", "货币", "Currency", "背包页签"],
        ["TXT_UI_BAG_TAB_OTHER", "其他", "Other", "背包页签"],
        ["TXT_UI_BAG_TITLE", "背包", "Bag", "背包标题"],
        ["TXT_UI_BAG_EQUIPMENT_EMPTY", "暂无装备，先看看货币页。", "No gear yet. Check the Currency tab first.", "背包装备页空态"],
        ["TXT_UI_BAG_OTHER_EMPTY", "暂无其他道具", "No other items", "背包其他页空态"],
        ["TXT_UI_BAG_OTHER_EMPTY_HINT", "后续无法归类的道具会放在这里。", "Unclassified future items will appear here.", "背包其他页空态提示"],
        ["TXT_UI_BAG_DETAIL_TYPE_FORMAT", "类型：{0}", "Type: {0}", "背包详情类型"],
        ["TXT_UI_BAG_DETAIL_OWNED_FORMAT", "拥有：{0}", "Owned: {0}", "背包详情拥有数量"],
        ["TXT_UI_BAG_DETAIL_RATING_FORMAT", "评分 {0}", "Rating {0}", "背包装备详情评分"],
        ["TXT_UI_BAG_DETAIL_INTRO", "简介", "Intro", "背包详情分区"],
        ["TXT_UI_BAG_DETAIL_BASIC_STATS", "基础属性", "Base Stats", "背包装备详情分区"],
        ["TXT_UI_BAG_DETAIL_SOURCES", "获取途径", "Sources", "背包详情分区"],
        ["TXT_UI_BAG_DETAIL_GOTO", "前往", "Go", "背包详情来源按钮"],
        ["TXT_UI_BAG_DETAIL_CURRENCY_TYPE", "货币", "Currency", "背包详情道具类型"],
        ["TXT_UI_BAG_DETAIL_MATERIAL_TYPE", "养成材料", "Material", "背包详情道具类型"],
        ["TXT_UI_BAG_DETAIL_EQUIPMENT_TYPE", "角色装备", "Character Gear", "背包装备详情类型"],
        ["TXT_UI_BAG_DETAIL_ITEM_DESC", "可在角色养成、探索或高塔推进中使用。", "Used for character growth, exploration, or tower progress.", "背包道具兜底简介"],
        ["TXT_UI_BAG_DETAIL_CURRENCY_DESC", "通用资源，可用于招募、养成或后续系统消耗。", "A common resource used for recruiting, growth, or later systems.", "背包货币兜底简介"],
        ["TXT_UI_BAG_DETAIL_EQUIPMENT_DESC", "成品装备，可穿戴到匹配栏位，为角色提供基础属性。", "Finished gear that can be equipped in a matching slot to grant base stats.", "背包装备兜底简介"],
        ["TXT_UI_BAG_DETAIL_SOURCE_TOWER", "起始之塔", "Origin Tower", "背包详情来源"],
        ["TXT_UI_BAG_DETAIL_SOURCE_EXPLORATION", "探索", "Exploration", "背包详情来源"],
        ["TXT_UI_BAG_DETAIL_SOURCE_QUEST", "任务", "Quests", "背包详情来源"],
        ["TXT_UI_CHARACTER_LEVEL_CAP", "Lv.{0}", "Lv.{0}", "等级上限"],
        ["TXT_UI_CHARACTER_UPGRADE_COST", "升级 {0}×{1}", "Level up {0} x{1}", "升级材料消耗按钮"],
        ["TXT_UI_CHARACTER_BREAKTHROUGH_COST", "突破 {0}×{1}", "Breakthrough {0} x{1}", "突破材料消耗按钮"],
        ["TXT_UI_CHARACTER_UPGRADE_GOLD_COST", "升级 {0}", "Level up {0}", "升级金币消耗按钮"],
        ["TXT_UI_CHARACTER_UPGRADE_BUTTON", "升级", "Upgrade", "角色详情升级按钮"],
        ["TXT_UI_CHARACTER_BREAKTHROUGH_BUTTON", "突破", "Breakthrough", "角色详情突破按钮"],
        ["TXT_UI_CHARACTER_LEVEL_MAX_BUTTON", "已满级", "Max", "角色详情满级按钮"],
        ["TXT_UI_CHARACTER_AUTO_EQUIP", "一键装备", "Auto Gear", "角色详情一键装备按钮"],
        ["TXT_UI_CHARACTER_AUTO_EQUIP_DONE", "已自动装备{0}件装备", "Equipped {0} gear items", "一键装备成功提示"],
        ["TXT_UI_CHARACTER_AUTO_EQUIP_NONE", "没有可一键装备的装备", "No gear can be auto-equipped", "一键装备无可用装备提示"],
        ["TXT_UI_AUTO_TOWER_MAP_TITLE", "世界地图", "World Map", "自动挂机塔地图标题"],
        ["TXT_UI_AUTO_TOWER_CURRENT", "挂机中", "Active", "自动挂机塔状态"],
        ["TXT_UI_AUTO_TOWER_SWITCH", "切换", "Switch", "自动挂机塔切换按钮"],
        ["TXT_UI_AUTO_TOWER_LOCKED", "未开放", "Locked", "自动挂机塔状态"],
        ["TXT_UI_AUTO_TOWER_PROGRESS", "进度 {0}/{1}层", "Progress {0}/{1}F", "自动挂机塔进度"],
        ["TXT_UI_AUTO_TOWER_RULE_ORIGIN", "小怪和精英胜利后恢复15%生命。", "Recover 15% HP after monster and elite wins.", "起始塔规则"],
        ["TXT_UI_AUTO_TOWER_RULE_ELEMENT", "{0}元素角色生命和攻击+30%。", "{0} allies gain +30% HP and ATK.", "元素塔规则"],
        ["TXT_UI_AUTO_TOWER_RULE_TRIAL", "首领策略模型待补充。", "Boss strategy model pending.", "考验塔规则"],
        ["TXT_UI_AUTO_TOWER_REWARD_ORIGIN", "金币加成，随机元素材料。", "Bonus gold and random element material.", "起始塔奖励"],
        ["TXT_UI_AUTO_TOWER_REWARD_ELEMENT", "对应元素升级材料。", "Matching element upgrade material.", "元素塔奖励"],
        ["TXT_UI_AUTO_TOWER_REWARD_TRIAL", "装备，最高橙装。", "Gear up to orange.", "考验塔奖励"],
        ["TXT_UI_AUTO_TOWER_FIRST_CLEAR_DIAMOND", "首通钻石：50", "First clear diamonds: 50", "自动挂机塔首通奖励"],
        ["TXT_UI_AUTO_TOWER_LOCK_REASON", "通关{0}第{1}层开放", "Clear {0} Floor {1}", "自动挂机塔解锁条件"],
        ["TXT_UI_MATERIAL_COST", "{0}×{1}", "{0} x{1}", "材料消耗"],
        ["TXT_UI_MATERIAL_NOT_ENOUGH", "{0}不足", "Not enough {0}", "材料不足"],
        ["TXT_UI_CURRENCY_GOLD", "金币", "Gold", "货币名称"],
        ["TXT_UI_CURRENCY_DIAMOND", "钻石", "Diamonds", "货币名称"],
        ["TXT_EVENT_ERROR_NOT_FOUND", "事件不存在", "Event not found", "事件错误"],
        ["TXT_EVENT_ERROR_BATTLE_BUSY", "当前战斗进行中，请稍后再试", "Battle is in progress. Try again later.", "事件错误"],
        ["TXT_EVENT_ERROR_TEAM_COUNT", "需要正好{0}名角色", "Requires exactly {0} characters", "事件错误"],
        ["TXT_EVENT_ERROR_NOT_WON", "事件尚未胜利", "Event is not cleared yet", "事件错误"],
        ["TXT_EVENT_ERROR_GARRISON_FULL", "驻扎队伍已满", "Garrison slots are full", "事件错误"],
        ["TXT_EVENT_ERROR_REPLACE_NOT_FOUND", "替换队伍不存在", "Replacement garrison not found", "事件错误"],
        ["TXT_EVENT_ERROR_CHARACTER_OCCUPIED", "角色已被占用", "Character is occupied", "事件错误"],
        ["TXT_EVENT_ERROR_GARRISON_NOT_FOUND", "驻扎队伍不存在", "Garrison not found", "事件错误"],
        ["TXT_EVENT_ERROR_EMPTY_STATE", "玩家状态为空", "Player state is empty", "事件错误"],
        ["TXT_EVENT_ERROR_DUPLICATE_CHARACTER", "队伍角色重复", "Duplicate character in team", "事件错误"],
        ["TXT_EVENT_ERROR_CHARACTER_NOT_FOUND", "角色不存在", "Character not found", "事件错误"],
        ["TXT_EVENT_ERROR_MAIN_CHARACTER", "主线角色不能参与事件", "Main team characters cannot join events", "事件错误"],
        ["TXT_EVENT_ERROR_GARRISON_CHARACTER", "驻扎角色不能参与事件", "Garrisoned characters cannot join events", "事件错误"],
        ["TXT_EVENT_SNAKE_CAVE_NAME", "毒蛇洞窟", "Viper Cave", "事件主题"],
        ["TXT_EVENT_SNAKE_CAVE_SHORT", "村庄附近的洞窟盘踞着蛇妖。", "Serpent demons occupy a cave near the village.", "事件简介"],
        ["TXT_EVENT_SNAKE_CAVE_DETAIL", "村民在洞口发现毒雾和散落的矿石，正在召集队伍清理洞窟。", "Villagers found poison mist and scattered ore at the cave mouth, and are calling for a team to clear it.", "事件详情"],
        ["TXT_EVENT_SNAKE_CAVE_BOSS", "首领是一只盘踞在洞窟深处的剧毒蛇妖。", "The boss is a venomous serpent demon coiled deep in the cave.", "事件首领"],
        ["TXT_EVENT_BANDIT_CAMP_NAME", "荒塔盗营", "Bandit Camp", "事件主题"],
        ["TXT_EVENT_BANDIT_CAMP_SHORT", "盗团占据了旧塔外营地。", "Bandits have seized a camp outside the old tower.", "事件简介"],
        ["TXT_EVENT_BANDIT_CAMP_DETAIL", "旧塔补给线被盗团截断，击败他们可以夺回被抢走的物资。", "The old tower supply route was cut off by bandits. Defeat them to recover stolen supplies.", "事件详情"],
        ["TXT_EVENT_BANDIT_CAMP_BOSS", "首领是擅长伏击的盗团头目。", "The boss is a bandit leader skilled in ambushes.", "事件首领"],
        ["TXT_EVENT_MIST_FOREST_NAME", "雾林异响", "Mistwood Howl", "事件主题"],
        ["TXT_EVENT_MIST_FOREST_SHORT", "雾林里传来不寻常的兽吼。", "Unusual beast howls echo through the mistwood.", "事件简介"],
        ["TXT_EVENT_MIST_FOREST_DETAIL", "巡逻队在雾林失踪，林中怪物正在向道路靠近。", "A patrol vanished in the mistwood, and monsters are moving toward the road.", "事件详情"],
        ["TXT_EVENT_MIST_FOREST_BOSS", "首领是被雾气激怒的异化兽王。", "The boss is a warped beast king enraged by the mist.", "事件首领"],
        ["TXT_EVENT_RUIN_FIRE_NAME", "废墟火光", "Ruin Firelight", "事件主题"],
        ["TXT_EVENT_RUIN_FIRE_SHORT", "旧王都废墟里出现异常火光。", "Strange firelight has appeared in the old capital ruins.", "事件简介"],
        ["TXT_EVENT_RUIN_FIRE_DETAIL", "废墟中有怪物守着旧时代的宝箱，火光整夜不灭。", "Monsters guard an old-era chest in the ruins, and the firelight burns through the night.", "事件详情"],
        ["TXT_EVENT_RUIN_FIRE_BOSS", "首领是守在宝箱旁的火焰怪物。", "The boss is a flame monster guarding the chest.", "事件首领"],
        ["TXT_EVENT_CONDITION_NONE", "无附加条件", "No extra conditions", "事件条件"],
        ["TXT_EVENT_CONDITION_ENEMY_HP", "正好上阵{0}人；敌方获得{1}%生命加成", "Deploy exactly {0}; enemies gain {1}% HP", "事件条件"],
        ["TXT_UI_MAIN_STORY_CHAPTERS", "主线章节", "Main Story Chapters", "主线章节入口"],
        ["TXT_UI_CURRENT_STAGE_VALUE", "当前第{0}层", "Current Stage {0}", "当前主线层数"],
        ["TXT_UI_STAGE_VALUE", "第{0}层", "Stage {0}", "主线层数"],
        ["TXT_UI_TOWER_CHAPTER_LIST_HINT", "主线塔从默认主界面发起；底部事件入口承载随机事件和驻扎队伍。", "Main tower starts from the default home screen. Events contain random encounters and garrison teams.", "主线章节列表提示"],
        ["TXT_UI_RECOMMENDED", "推荐", "Recommended", "推荐角标"],
        ["TXT_UI_AVAILABLE", "可挑战", "Available", "入口状态"],
        ["TXT_UI_CLEARED", "已通过", "Cleared", "入口状态"],
        ["TXT_UI_LOCKED", "未开放", "Locked", "入口状态"],
        ["TXT_UI_CONTINUOUS_SUBSTAGES_VALUE", "{0}个连续小关", "{0} continuous battles", "主线连续小关数量"],
        ["TXT_UI_CONTINUOUS_SUBSTAGES_BOSS_HINT", "{0}个连续关卡，最后一关为首领", "{0} continuous battles. The final battle is the boss.", "主线连续小关说明"],
        ["TXT_UI_PRE_BATTLE", "战前准备", "Battle Prep", "战前准备标题"],
        ["TXT_UI_PLAYER_SIDE", "我方", "Allies", "战前准备我方标题"],
        ["TXT_UI_VERSUS", "对战", "VS", "战前准备对战标识"],
        ["TXT_UI_ENEMY_PREVIEW", "敌方预览", "Enemy Preview", "战前准备敌方预览"],
        ["TXT_UI_DIFFICULTY_DROP_RESERVED", "难度与掉落信息预留；点击开始后从第1小关连续挑战本层，通关首领后退出本次战斗。", "Difficulty and drops are reserved. Start begins continuous battles from the first encounter and exits after the boss.", "主线战前准备说明"],
        ["TXT_UI_PLACEHOLDER_SPECIAL_BUTTON", "特殊按钮", "Special", "战前准备预留按钮"],
        ["TXT_UI_PLACEHOLDER_ASSIST_BUTTON", "辅助按钮", "Assist", "战前准备预留按钮"],
        ["TXT_UI_START_BATTLE", "开始战斗", "Start Battle", "开始战斗按钮"],
        ["TXT_UI_BATTLE_ENTER", "前方气息骤紧，队伍进入战斗。", "The air tightens. Battle begins.", "战斗进入提示"],
        ["TXT_UI_BATTLE_WIN", "敌人倒下，队伍继续向上推进。", "Victory. The team presses onward.", "战斗胜利提示"],
        ["TXT_UI_BATTLE_LOSE", "全队精疲力尽，休整之后重新出发。", "The team is exhausted and regroups.", "战斗失败提示"],
        ["TXT_UI_LEVEL_UP_SUCCESS", "升级成功", "Level Up", "角色升级反馈"],
        ["TXT_UI_BATTLE_CHAT_PLAYER_1", "稳住，下一步就到了。", "Hold steady. The next step is ours.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_PLAYER_2", "别停，节奏还在。", "Do not stop. We still have rhythm.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_PLAYER_3", "这一层能过。", "We can clear this floor.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_ENEMY_1", "闯塔者，止步。", "Climbers, stop here.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_ENEMY_2", "你们走不到上面。", "You will not reach the top.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_ENEMY_3", "这里不是给你们的路。", "This path is not yours.", "战斗泡泡"],
        ["TXT_UI_ACTION_GAUGE", "行动条", "Action gauge", "战斗飘字前缀"],
        ["TXT_UI_BREAKTHROUGH_SUCCESS", "突破成功", "Breakthrough", "角色突破反馈"],
        ["TXT_UI_GOLD_SUFFIX", "金币", " gold", "奖励单位"],
        ["TXT_UI_DIAMOND_SUFFIX", "钻石", " diamonds", "奖励单位"],
        ["TXT_UI_FAMILY_PRESTIGE_SUFFIX", "家族之力", " family power", "奖励单位"],
        ["TXT_UI_CODEX_FAMILY_MODE", "家族模式", "Family Mode", "图鉴家族模式按钮"],
        ["TXT_UI_CODEX_FAMILY_PRESTIGE_VALUE", "家族之力：{0}点", "Family Power: {0}", "图鉴家族之力标题"],
        ["TXT_UI_NAV_CAMP", "营地", "Camp", "底部导航：营地"],
        ["TXT_UI_NAV_SERVANT", "角色", "Servants", "底部导航：角色"],
        ["TXT_UI_NAV_LEADER", "队伍", "Team", "底部导航：队伍"],
        ["TXT_UI_NAV_GUILD", "任务", "Quest", "底部导航：任务"],
        ["TXT_UI_NAV_GAMEPLAY", "背包", "Bag", "底部导航：背包"],
        ["TXT_UI_NAV_RECRUIT", "招募", "Recruit", "底部导航：招募"],
        ["TXT_UI_NAV_EXPLORATION", "探索", "Exploration", "底部导航：探索"],
        ["TXT_UI_SETTINGS", "设置", "Settings", "设置页标题"],
        ["TXT_UI_SETTINGS_ACCOUNT_STATUS", "账号状态", "Account Status", "设置页账号状态标题"],
        ["TXT_UI_SETTINGS_SAVE_ACTIONS", "存档操作", "Save Data", "设置页存档操作分组"],
        ["TXT_UI_SETTINGS_COLLECTION_ACTIONS", "收藏与资料", "Collection", "设置页收藏资料分组"],
        ["TXT_UI_SETTINGS_DANGER_ACTIONS", "危险操作", "Danger Zone", "设置页危险操作分组"],
        ["TXT_UI_REPUTATION_VALUE", "声望：{0}", "Reputation: {0}", "声望数值"],
        ["TXT_UI_PERMANENT_REPUTATION_VALUE", "永久声望：{0}", "Permanent Reputation: {0}", "永久声望数值"],
        ["TXT_UI_REPUTATION_LOCK_REASON", "声望不足", "Not enough reputation", "声望不足提示"],
        ["TXT_UI_SAVE", "保存", "Save", "保存按钮"],
        ["TXT_UI_LOAD", "读取", "Load", "读取按钮"],
        ["TXT_UI_RESET_ACCOUNT", "重置账号", "Reset Account", "重置账号按钮"],
        ["TXT_UI_CODEX", "图鉴", "Codex", "图鉴按钮"],
    ])

    sheets["InitialPlayerData"].extend([
        ["init_char_wind_vagabond", "Character", "char_sw_wind_vagabond", 1, 1, 1, "Front", 1, "原作初始三角色之一：风 R 防御流浪者"],
        ["init_char_fire_hellhound", "Character", "char_sw_fire_hellhound", 1, 1, 2, "Back", 1, "原作初始三角色之一：火 R 攻击地狱犬"],
        ["init_gold", "Gold", "", 2000, "", "", "", "", "初始金币"],
        ["init_diamond", "Diamond", "", 100000, "", "", "", "", "初始钻石"],
        ["init_item_water_dew", "StackableItem", "item_water_dew", 120, "", "", "", "", "初始水元素升级材料"],
        ["init_item_fire_seed", "StackableItem", "item_fire_seed", 120, "", "", "", "", "初始火元素升级材料"],
        ["init_item_wind_leaf", "StackableItem", "item_wind_leaf", 120, "", "", "", "", "初始风元素升级材料"],
        ["init_item_light_sunlight", "StackableItem", "item_light_sunlight", 120, "", "", "", "", "初始光元素升级材料"],
        ["init_item_dark_energy", "StackableItem", "item_dark_energy", 120, "", "", "", "", "初始暗元素升级材料"],
        ["init_item_food", "StackableItem", "item_food", 120, "", "", "", "", "初始食物；章节副本挑战和扫荡消耗"],
        ["init_tower", "Tower", "", 1, "", "", "", "", "初始塔层"],
    ])
    quality_id_migration = {
        "N": "GREEN",
        "R": "GREEN",
        "SR": "BLUE",
        "SSR": "PURPLE",
        "UR": "ORANGE",
    }
    for row in sheets["DropTable"][1:]:
        drop_type = row[2]
        quality_id = row[7]
        if drop_type != "InscriptionBook":
            row[7] = ""
        elif quality_id in quality_id_migration:
            row[7] = quality_id_migration[quality_id]
    sheets["LanguageText"].extend(localize_language_text_rows(text_rows))

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    workbook = Workbook()
    del workbook[workbook.sheetnames[0]]
    for name, rows in sheets.items():
        add_sheet(workbook, name, rows)
    workbook.save(OUT_PATH)
    print(f"生成完成：{OUT_PATH}")


if __name__ == "__main__":
    main()
