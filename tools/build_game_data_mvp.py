from pathlib import Path

import json
import math
import re
import statistics

from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill


OUT_DIR = Path("docs/数据表/templates")
OUT_PATH = OUT_DIR / "GameData_MVP.xlsx"
HP_ATK_GLOBAL_SCALE = 0.2
HP_ATK_RATIO_LEVEL_1 = 2.0
HP_ATK_RATIO_LEVEL_99 = 6.0
ORIGINAL_SELF_MAX_HP_DAMAGE_HP_ATK_RATIO = 15.0
SELF_MAX_HP_DAMAGE_RATIO_SCALE = ORIGINAL_SELF_MAX_HP_DAMAGE_HP_ATK_RATIO / HP_ATK_RATIO_LEVEL_99
SELF_MAX_HP_DAMAGE_RATIO_2 = 0.02 * SELF_MAX_HP_DAMAGE_RATIO_SCALE
SELF_MAX_HP_DAMAGE_RATIO_3 = 0.03 * SELF_MAX_HP_DAMAGE_RATIO_SCALE
SELF_MAX_HP_DAMAGE_RATIO_4 = 0.04 * SELF_MAX_HP_DAMAGE_RATIO_SCALE
ATTACK_LEVEL_99_MULTIPLIER = 6.0
SPEED_LEVEL_99_MULTIPLIER = 1.15
CARD_POWER_DISPLAY_SCALE = 0.0001
ATK_PANEL_SCALE = 3
ATTACK_POWER_SCALE = 1 / ATK_PANEL_SCALE
SKILL_DAMAGE_NORMALIZATION_SCALE = 1.291
RATING_SCORE_SCALE = 0.02
CODEX_DISPLAY_LEVEL = 99
CODEX_DISPLAY_SKILL_LEVEL = 2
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
ATTRIBUTE_BALANCE = {
    "hp_atk_ratio_level_99": HP_ATK_RATIO_LEVEL_99,
    "median_total_points": 1800,
}
QUALITY_BASE_RATING_TARGETS = {
    "R": 200,
    "SR": 250,
    "SSR": 300,
    "UR": 350,
    "LE": 400,
}
R_QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIER = 49.18
QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIERS = {
    quality_id: R_QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIER * math.sqrt(QUALITY_BASE_RATING_TARGETS["R"] / target)
    for quality_id, target in QUALITY_BASE_RATING_TARGETS.items()
}
PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS = {
    "Defense": {
        "R": (220, 45),
        "SR": (242, 52),
        "SSR": (264, 57),
        "UR": (286, 61),
        "LE": (308, 66),
    },
    "Support": {
        "R": (165, 61),
        "SR": (182, 69),
        "SSR": (198, 76),
        "UR": (215, 82),
        "LE": (231, 90),
    },
    "Attack": {
        "R": (130, 77),
        "SR": (143, 87),
        "SSR": (156, 96),
        "UR": (169, 104),
        "LE": (182, 114),
    },
}
FIRST_RELEASE_ORDER_MAX = 19300
SWARFARM_MONSTERS_PATH = Path("generated/audit/original_vs_current/swarfarm_monsters.json")
ORIGINAL_EFFECT_NAME_BY_EFFECT_ID = {
    "effect_atk_up_30": "Increase ATK",
    "effect_crit_rate_up_30": "暴击",
    "effect_atk_down_30": "Decrease ATK",
    "effect_spd_up_30": "Increase ATK SPD",
    "effect_spd_down_30": "Decrease ATK SPD",
    "effect_vulnerable_30": "Vulnerable",
    "effect_shield_wall_30": "Shield",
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
    "effect_atk_up_3": "Increase ATK",
    "effect_shield_wall_3": "Shield",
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
    "R": 200,
    "SR": 250,
    "SSR": 300,
    "UR": 350,
    "LE": 400,
}
PLAYER_FULL_BUILD_RATING_TARGET = 12000
PLAYER_LEVEL_99_BASE_RATING_TARGET = round(QUALITY_BASE_RATING_TARGETS["R"] * R_QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIER ** 2)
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
    "char_sw_fire_living_armor": "skill_sw_fire_living_armor_1,skill_sw_fire_living_armor_2,skill_sw_fire_living_armor_3",
    "char_sw_water_magical_archer": "skill_sw_water_magical_archer_1,skill_sw_water_magical_archer_2,skill_sw_water_magical_archer_3",
    "char_sw_water_howl": "skill_sw_howl_1,skill_sw_howl_2,skill_sw_howl_3",
    "char_sw_fire_vampire": "skill_sw_verdehile_1,skill_sw_verdehile_2,skill_sw_verdehile_3",
    "char_sw_wind_garuda": "skill_sw_lindermen_1,skill_sw_lindermen_2,skill_sw_lindermen_3",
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
    # 自身生命追加伤害按原作血攻比 15 / 本作 99 级血攻比折算。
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
        "replace_params": f"self_max_hp_unlock_level=4;self_max_hp_level4=0.08;effect_unlock_effect_vulnerable_30=1;effect_unlock_effect_skill_block_1=2;effect_chance_level_effect_skill_block_1=1:10,3:20",
    },
    "skill_sw_auto_water_vagabond_2": {
        "replace_params": f"self_max_hp_level1={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_level2=0.08;effect_unlock_effect_skill_block_1=1",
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
        "replace_params": f"self_max_hp_level1={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_level2=0.08;effect_unlock_effect_spd_down_30=1",
    },
    "skill_sw_auto_fire_yeti_3": {
        "replace_params": f"self_max_hp_level1={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_level2=0.08;effect_unlock_effect_shield_wall_30=1",
    },
    "skill_sw_auto_water_elemental_3": {
        "replace_params": f"self_max_hp_level1={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_level2=0.08;effect_unlock_effect_shield_wall_30=1",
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
        "desc": "连续射击目标2次，每击有25%概率无视防御。",
        "replace_mechanics": "MultiHitIndependent,ChanceIgnoreDefense",
        "replace_params": "hits=2;ignore_defense_chance=0.25",
    },
    "skill_sw_auto_fire_bounty_hunter_1": {
        "desc": "连续射击目标2次，每击有25%概率无视防御。",
        "replace_mechanics": "MultiHitIndependent,ChanceIgnoreDefense",
        "replace_params": "hits=2;ignore_defense_chance=0.25",
    },
    "skill_sw_auto_wind_bounty_hunter_1": {
        "desc": "连续射击目标2次，每击有25%概率无视防御。",
        "replace_mechanics": "MultiHitIndependent,ChanceIgnoreDefense",
        "replace_params": "hits=2;ignore_defense_chance=0.25",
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
        "effect_vulnerable_30": 24,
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
        "effect_shield_wall_3": 18,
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


def calculate_effect_ev(effect_ids, target_type, mechanics="", mechanic_params="", unlock_rate=1.0):
    if not effect_ids:
        return 0.0
    total = 0.0
    target_coverage = skill_target_coverage(target_type)
    for raw in str(effect_ids or "").split(","):
        token = raw.strip()
        if not token:
            continue
        prefix, effect_id, chance = parse_ev_effect_token(token)
        chance = 1.0 if chance is None else max(0.0, min(1.0, chance))
        is_debuff = not prefix.startswith("self")
        hit_rate = 0.85 if is_debuff else 1.0
        condition = condition_coverage_from_mechanics(effect_id, mechanics, mechanic_params)
        duration = 2 if effect_id.endswith("_2") else 1
        total += base_effect_ev(effect_id) * chance * hit_rate * condition * target_coverage * effect_duration_factor(duration)
    return total * max(0.0, min(1.0, unlock_rate))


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


def calculate_skill_ev_power_levels(skill_id, skill_type, target_type, power_source, effect_ids, mechanics, mechanic_params):
    slot_index = skill_slot_index(skill_id)
    target_coverage = skill_target_coverage(target_type)
    levels = []
    for level in range(1, 5):
        unlock_rate = SKILL_EV_EFFECT_UNLOCK_RATES.get(slot_index, SKILL_EV_EFFECT_UNLOCK_RATES[1])[level - 1]
        target_ev = skill_ev_target(slot_index, level)
        effect_ev = calculate_effect_ev(effect_ids, target_type, mechanics, mechanic_params, unlock_rate)
        remaining_ev = max(target_ev * 0.35, target_ev - effect_ev)
        if skill_type == "Damage":
            power = remaining_ev * SKILL_EV_DAMAGE_SCALE / max(0.1, target_coverage)
        elif skill_type == "Heal":
            power = remaining_ev * SKILL_EV_DAMAGE_SCALE / max(0.1, target_coverage * (0.75 if power_source == "Attack" else 1.5))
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


def build_cooldown_levels(skill_category, max_level_cooldown):
    level2 = max(0, int(max_level_cooldown or 0))
    if skill_category != "Active" or level2 <= 0:
        return 0, 0

    return level2 + 1, level2


def skill_display_max_level(skill_id):
    return 4


def build_cooldown_level_values(skill_id, skill_category, max_level_cooldown):
    final_cooldown = max(0, int(max_level_cooldown or 0))
    if skill_category != "Active" or final_cooldown <= 0:
        return 0, 0, 0, 0

    # 有冷却的 4 级主动技能固定在 Lv2 和 Lv4 各降低 1 回合。
    return final_cooldown + 2, final_cooldown + 1, final_cooldown + 1, final_cooldown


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


def apply_global_skill_level_decomposition(skill_id, skill_category, skill_type, effect_ids, params, cooldown_levels):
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

    # Lv1 至少保留一段非基础逻辑；其余效果按等级逐步开放。
    for index, effect_id in enumerate(effect_ids_ordered):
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
        if effect_token_chance(token) is not None:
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
    hp_atk_ratio = HP_ATK_RATIO_LEVEL_99
    total_points = 528
    ATTRIBUTE_BALANCE["hp_atk_ratio_level_99"] = hp_atk_ratio
    ATTRIBUTE_BALANCE["median_total_points"] = total_points


def target_attribute_rating(quality_id, level):
    if level <= 1:
        return PLAYER_QUALITY_LEVEL_ONE_RATING_FLOOR.get(quality_id, PLAYER_QUALITY_LEVEL_ONE_RATING_FLOOR["R"])
    return PLAYER_LEVEL_99_BASE_RATING_TARGET


def base_rating_score_from_points(hp_point, atk_point, spd):
    return hp_point * atk_point * max(0.25, spd / 100) * RATING_SCORE_SCALE


def apply_original_level_one_shape_to_standard_points(
        original_base_hp,
        original_base_atk,
        original_base_spd,
        profession,
        quality_id,
        median_points_by_profession_quality):
    standard_hp_point, standard_atk_point = PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS.get(
        profession,
        PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS["Attack"]).get(
            quality_id,
            PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS.get(profession, PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS["Attack"])["R"])
    original_median_hp_point, original_median_atk_point = median_points_by_profession_quality.get(
        (profession, quality_id),
        (standard_hp_point, standard_atk_point))
    hp_shape = (original_base_hp / HP_ATK_RATIO_LEVEL_1) / max(1, original_median_hp_point)
    atk_shape = original_base_atk / max(1, original_median_atk_point)
    hp_point = standard_hp_point * hp_shape
    atk_point = standard_atk_point * atk_shape
    target = QUALITY_BASE_RATING_TARGETS.get(quality_id, QUALITY_BASE_RATING_TARGETS["R"])
    current = base_rating_score_from_points(hp_point, atk_point, original_base_spd)
    point_scale = math.sqrt(target / max(0.01, current))
    hp_point *= point_scale
    atk_point *= point_scale
    return (
        max(1, round(hp_point * HP_ATK_RATIO_LEVEL_1)),
        max(1, round(atk_point)),
    )


def calculate_original_level_one_medians_by_profession_quality(original_shape_rows):
    grouped = {}
    for profession, quality_id, original_base_hp, original_base_atk in original_shape_rows:
        if profession not in PROFESSION_QUALITY_LEVEL_ONE_STANDARD_POINTS or quality_id not in QUALITY_BASE_RATING_TARGETS:
            continue
        grouped.setdefault((profession, quality_id), {"hp": [], "atk": []})
        grouped[(profession, quality_id)]["hp"].append(max(1, original_base_hp) / HP_ATK_RATIO_LEVEL_1)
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


def derive_level_99_hp_atk_from_level_one(base_hp, base_atk, quality_id):
    multiplier = QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIERS.get(
        quality_id,
        QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIERS["R"])
    return (
        max(1, round((base_hp / HP_ATK_RATIO_LEVEL_1) * multiplier * HP_ATK_RATIO_LEVEL_99)),
        max(1, round(base_atk * multiplier)),
    )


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


def scale_hp_atk_to_rating(
        hp,
        atk,
        spd,
        level,
        target,
        skill_multiplier,
        crit_rate=15,
        crit_damage=130,
        accuracy=0,
        resistance=15):
    current = calculate_rating_score(
        hp,
        atk,
        spd,
        level,
        skill_multiplier,
        crit_rate,
        crit_damage,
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
            crit_rate,
            crit_damage,
            accuracy,
            resistance) < target and guard < 1000:
        hp += max(1, round(calculate_hp_to_atk_ratio(level)))
        atk += 1
        guard += 1

    return hp, atk


def calculate_hp_to_atk_ratio(level):
    t = max(0, min(1, (max(1, level) - 1) / 98))
    return HP_ATK_RATIO_LEVEL_1 + (HP_ATK_RATIO_LEVEL_99 - HP_ATK_RATIO_LEVEL_1) * t


def calculate_rating_score(
        hp,
        atk,
        spd,
        level,
        skill_multiplier=1.0,
        crit_rate=15,
        crit_damage=130,
        accuracy=0,
        resistance=15):
    hp_value = max(1, hp) / max(0.01, calculate_hp_to_atk_ratio(level))
    atk_value = max(1, atk)
    speed_multiplier = max(0.25, max(1, spd) / 100)
    base_power = hp_value * atk_value * speed_multiplier
    crit_multiplier = 1 + max(0, min(100, crit_rate)) / 100 * max(0, crit_damage / 100 - 1)
    effect_multiplier = 1 + max(0, accuracy) * 0.0015 + max(0, resistance - 15) * 0.0015
    attribute_score = (
        base_power
        * crit_multiplier
        * effect_multiplier
        * RATING_SCORE_SCALE
    )
    skill_score_multiplier = 1 + max(0, skill_multiplier)
    return attribute_score * skill_score_multiplier


def level_growth_multiplier(level):
    multiplier = 1.0
    for current_level in range(1, max(1, min(99, level))):
        growth_rate = 0.02 + (current_level - 1) * 0.0005 if current_level <= 60 else 0.05
        multiplier *= 1 + growth_rate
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
        4 if level >= 80 else 3 if level >= 50 else 2 if level >= 20 else 1,
        4 if level >= 90 else 3 if level >= 60 else 2 if level >= 30 else 1,
        4 if level >= 99 else 3 if level >= 70 else 2 if level >= 40 else 1 if level >= 10 else 0,
    ]


def expected_player_member_count_for_stage(stage):
    if stage <= 1:
        return 2
    if stage == 2:
        return 3
    if stage == 3:
        return 4
    return 5


def expected_unlocked_inscription_slots(stage):
    return sum(1 for level in (5, 15, 25, 35, 45, 55, 65, 75, 85) if stage >= level)


def expected_inscription_count(stage):
    if stage < 5:
        return 0
    return min(expected_unlocked_inscription_slots(stage), 1 + (stage - 5) // 10)


def expected_inscription_quality(stage):
    if stage < 5:
        return "None"
    if stage < 30:
        return "Blue"
    if stage < 50:
        return "Purple"
    return "Orange"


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
    level = max(1, min(99, stage))
    base_power = QUALITY_BASE_RATING_TARGETS["R"] * level_base_power_multiplier(level)
    return base_power * (
        1
        + skill_rating_multiplier_for_level(level)
        + expected_inscription_rating_multiplier(stage)
        + expected_family_prestige_rating_multiplier(stage)
    )


def expected_player_team_power(stage):
    return expected_player_member_power(stage) * expected_player_member_count_for_stage(stage)


def expected_player_team_power_for_enemy_level(enemy_level):
    gate_level = max(1, min(99, enemy_level - MAX_PLAYER_ENEMY_LEVEL_GAP))
    return expected_player_member_power(gate_level) * expected_player_member_count_for_stage(gate_level)


def overlevel_gate_multiplier(enemy_level):
    overlevel = max(0, enemy_level - (1 + MAX_PLAYER_ENEMY_LEVEL_GAP))
    return 1 + min(TOWER_ENEMY_OVERLEVEL_GATE_CAP, overlevel * TOWER_ENEMY_OVERLEVEL_GATE_STEP)


def tower_target_ratio(stage, encounter_type):
    progress = max(0.0, min(1.0, (stage - 1) / 98.0))
    if encounter_type == "Monster":
        return 0.48 + progress * 0.17
    if encounter_type == "Elite":
        return 0.66 + progress * 0.24
    return 0.82 + progress * 0.28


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
    power_level4 = float(skill_row[24] or 0)
    if level <= 1:
        return power
    if level >= 4:
        return power_level4 or power_level2 or power
    if level == 2:
        return (power + (power_level4 or power_level2)) / 3 if (power_level3 or power_level4) else (power_level2 or power)
    return power_level3 or (power + (power_level4 or power_level2) * 2) / 3


def resolve_rating_skill_cooldown(skill_row, level):
    cooldown = int(skill_row[25] or 0)
    cooldown_level2 = int(skill_row[26] or 0)
    cooldown_level3 = int(skill_row[27] or 0)
    cooldown_level4 = int(skill_row[28] or 0)
    if level <= 1:
        return cooldown
    if level >= 4:
        return cooldown_level4 or cooldown_level2 or cooldown
    if level == 2:
        return round((cooldown + (cooldown_level4 or cooldown_level2)) / 3) if (cooldown_level3 or cooldown_level4) else (cooldown_level2 or cooldown)
    return cooldown_level3 or round((cooldown + (cooldown_level4 or cooldown_level2) * 2) / 3)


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
        crit_rate=15,
        crit_damage=130,
        accuracy=0,
        resistance=15):
    target = PLAYER_QUALITY_LEVEL_ONE_RATING_FLOOR.get(quality_id)
    if target:
        base_hp, base_atk = scale_hp_atk_to_rating(
            base_hp,
            base_atk,
            base_spd,
            1,
            target,
            estimate_skill_rating_multiplier(template_skills, skill_rows_by_id, [1, 0, 0]),
            crit_rate,
            crit_damage,
            accuracy,
            resistance)

    hp_max, atk_max = scale_hp_atk_to_rating(
        hp_max,
        atk_max,
        spd_max,
        99,
        PLAYER_LEVEL_99_BASE_RATING_TARGET,
        estimate_skill_rating_multiplier(template_skills, skill_rows_by_id, [4, 3, 3]),
        crit_rate,
        crit_damage,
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
    "dragon": "巨龙",
    "fairyqueen": "仙灵女王",
    "garuda": "迦楼罗",
    "hellhound": "地狱犬",
    "kai": "凯影",
    "joker": "小丑",
    "martialcat": "武斗猫",
    "mysticwitch": "神秘女巫",
    "paladin": "圣骑士",
    "ryu": "隆拳",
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
    "Beneficial Effects Blocked": "禁强",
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


def has_hanzi(value):
    return bool(re.search(r"[\u4e00-\u9fff]", str(value or "")))


def has_latin(value):
    return bool(re.search(r"[A-Za-z]", str(value or "")))


def translate_family_key_zh(family_key):
    family_key = sanitize_id(family_key)
    if family_key in FAMILY_NAME_ZH_OVERRIDES:
        return FAMILY_NAME_ZH_OVERRIDES[family_key]
    if family_key in FAMILY_TOKEN_ZH:
        return FAMILY_TOKEN_ZH[family_key]
    if family_key in PROPER_NAME_ZH:
        return PROPER_NAME_ZH[family_key]
    words = [word for word in family_key.split("_") if word and word != "dr"]
    translated = [FAMILY_TOKEN_ZH.get(word) or PROPER_NAME_ZH.get(word) or word for word in words]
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
        return value
    passive = bool(re.search(r"\(\s*Passive\s*\)", value, flags=re.IGNORECASE))
    clean = re.sub(r"\(\s*Passive\s*\)", "", value, flags=re.IGNORECASE).strip()
    if clean in SKILL_NAME_PHRASE_ZH:
        translated = SKILL_NAME_PHRASE_ZH[clean]
    else:
        readable = re.sub(r"([a-z])([A-Z])", r"\1 \2", clean)
        readable = re.sub(r"'s\b", "", readable, flags=re.IGNORECASE)
        readable = readable.replace("'", " ")
        parts = re.findall(r"[A-Za-z]+|\d+", readable)
        translated_parts = [
            part if part.isdigit() else SKILL_NAME_TOKEN_ZH.get(part.lower(), "秘术")
            for part in parts
        ]
        translated = "".join(translated_parts) if translated_parts else "秘术"
    if translated != clean and has_latin(translated):
        translated_parts = [
            part if part.isdigit() else SKILL_NAME_TOKEN_ZH.get(part.lower(), part)
            for part in re.findall(r"[A-Za-z]+|\d+", translated)
        ]
        translated = "".join(translated_parts) if translated_parts else translated
    if passive and "被动" not in translated:
        translated = f"{translated}（被动）"
    return translated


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
        ("降低其攻击和防御", "降低其攻击并施加易伤"),
        ("降低攻击和防御", "降低攻击并施加易伤"),
        ("降低目标防御", "施加易伤"),
        ("降低防御", "施加易伤"),
        ("降低其防御", "施加易伤"),
        ("防御减少", "易伤"),
        ("破防", "易伤"),
        ("防御提升", "免伤"),
        ("防御增加", "免伤"),
        ("增加防御", "获得免伤"),
        ("提升防御", "获得免伤"),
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
        ("阻止强化", "禁强"),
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
    coeffs = [float(item) for item in re.findall(r"([0-9]+(?:\.[0-9]+)?)\s*\*\s*\{(?:ATK|DEF|MAX HP|Target MAX HP)\}", formula)]
    if coeffs:
        return min(9.0, max(0.5, sum(coeffs)))
    if int((skill_record or {}).get("hits") or 0) > 0:
        return 3.4
    return 0


def effect_token(effect_id, chance=None, self_target=False):
    prefix = "self:" if self_target else ""
    if chance is not None and 0 < chance < 100:
        return f"{prefix}{effect_id}@{int(round(chance))}"
    return f"{prefix}{effect_id}"


POSITIVE_EFFECT_IDS = {
    "effect_atk_up_30", "effect_spd_up_30", "effect_shield_wall_30", "effect_shield_wall_3",
    "effect_regen_10", "effect_cleanse_1", "effect_gauge_up_10", "effect_gauge_up_15",
    "effect_gauge_up_20", "effect_gauge_up_25", "effect_gauge_up_30", "effect_gauge_up_35",
    "effect_gauge_up_50", "effect_gauge_up_100", "effect_immunity_2", "effect_invincible_1",
    "effect_reduce_cooldown_1", "effect_team_up_1",
}

ENEMY_EFFECT_IDS = {
    "effect_atk_down_30", "effect_spd_down_30", "effect_vulnerable_30", "effect_poison_10",
    "effect_stun_1", "effect_skill_block_1", "effect_heal_block_1", "effect_buff_block_2",
    "effect_gauge_down_10", "effect_gauge_down_15", "effect_gauge_down_20", "effect_gauge_down_25",
    "effect_gauge_down_30", "effect_gauge_down_50", "effect_gauge_down_75", "effect_dispel_buff_1",
}

EFFECT_LABELS = {
    "effect_atk_up_30": "强攻", "effect_atk_down_30": "弱攻",
    "effect_spd_up_30": "加速", "effect_spd_down_30": "减速",
    "effect_vulnerable_30": "易伤", "effect_shield_wall_30": "减伤", "effect_shield_wall_3": "减伤",
    "effect_regen_10": "愈合", "effect_poison_10": "中毒", "effect_cleanse_1": "净化",
    "effect_stun_1": "眩晕", "effect_skill_block_1": "禁技", "effect_heal_block_1": "禁疗",
    "effect_buff_block_2": "禁强", "effect_immunity_2": "免疫", "effect_invincible_1": "无敌",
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
    "阻止强化": "禁强",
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
    ("effect_vulnerable_30", ("decrease its defense", "decrease the enemy's defense", "decrease def", "brand")),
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
    elif name in {"provoke", "silence", "oblivion"}:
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
    elif name in {"decrease def", "brand", "increase damage"}:
        tokens.append(effect_token("effect_vulnerable_30", chance, self_target)); labels.append("易伤")
    elif name in {"remove beneficial effect", "remove buff", "steal beneficial effect", "steal buff", "strip"}:
        tokens.append(effect_token("effect_dispel_buff_1", chance, self_target)); labels.append("驱散")
    elif name == "increase atk":
        tokens.append(effect_token("effect_atk_up_30", chance, self_target)); labels.append("攻击增加")
    elif name in {"increase spd", "increase atk spd"}:
        tokens.append(effect_token("effect_spd_up_30", chance, self_target)); labels.append("速度增加")
    elif name in {"increase def", "shield"}:
        tokens.append(effect_token("effect_shield_wall_30", chance, self_target)); labels.append("减伤")
    elif name == "immunity":
        tokens.append(effect_token("effect_immunity_2", chance, self_target)); labels.append("免疫")
    elif name in {"invincibility", "invincible", "endure", "soul protection"}:
        tokens.append(effect_token("effect_invincible_1", chance, self_target)); labels.append("无敌")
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
        "effect_skill_block_1": ["禁技", "挑衅", "沉默"],
        "effect_heal_block_1": ["禁疗", "无法恢复"],
        "effect_buff_block_2": ["阻止强化", "阻止目标获得新的增益"],
        "effect_atk_down_30": ["降低攻击", "攻击减少", "偏斜"],
        "effect_spd_down_30": ["降低速度", "速度减少", "减速"],
        "effect_vulnerable_30": ["破防", "降低防御", "烙印", "易伤"],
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
        if "命中要害" in clause:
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
        suffix = "秘术" if slot_index < 3 else "仪式"
    elif slot_index == 1:
        suffix = "打击"
    elif slot_index == 2:
        suffix = "连击"
    else:
        suffix = "奥义"
    family_part = normalize_short_hanzi_name(family_zh, max_len=max(1, 6 - len(suffix)), filler="术")
    return normalize_short_hanzi_name(f"{family_part}{suffix}", max_len=6, filler="技")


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
    if cooldown > 0:
        parts.append("冷却{Cooldown}回合")
    return "，".join(parts) + "。"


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
        "ignore_defense_chance": {"ChanceIgnoreDefense"},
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


def infer_mechanics_from_text(text, hits=0):
    value = str(text or "").lower()
    if not hits:
        hit_match = re.search(r"(?:连续攻击目标|攻击目标|攻击)([2-5])次|连续([2-5])次(?:攻击|打击)目标|([2-5])\s*hits?", value)
        if hit_match:
            hits = int(next(item for item in hit_match.groups() if item))
    mechanics = []
    params = {}

    def add(mechanic):
        if mechanic not in mechanics:
            mechanics.append(mechanic)

    if hits and hits > 1 and any(word in value for word in ["each hit", "each attack", "每击", "每次攻击", "每段"]):
        add("MultiHitIndependent")
        params["hits"] = int(min(5, max(2, hits)))
    if "ignore def" in value or "无视防御" in value:
        add("IgnoreDefense")
    if "ignore damage reduction" in value or "ignores all damage reduction" in value or "无视减伤" in value:
        add("IgnoreDamageReduction")
    if "guaranteed critical hit" in value or "critical rate increases to 100%" in value or "必定暴击" in value or "暴击率提高至100%" in value:
        add("GuaranteedCrit")
    if "recovers hp by" in value or "inflicted damage" in value or "恢复本次伤害" in value or "恢复造成伤害" in value or "伤害一定比例的生命" in value:
        add("LifestealDamage")
        params.setdefault("lifesteal", 0.30)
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
    return ",".join(mechanics), format_mechanic_params(params)


def infer_mechanics_from_original(skill_record):
    if not skill_record:
        return "", ""
    hits = int(skill_record.get("hits") or 0)
    text = f"{skill_record.get('name') or ''} {skill_record.get('description') or ''}"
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
    kept = [
        item
        for item in str(mechanics or "").split(",")
        if item in {"IgnoreResistance"}
    ]
    return ",".join(kept), mechanic_params
    return "", ""


def profession_zh(profession):
    return {"Defense": "防御", "Attack": "攻击", "Support": "辅助"}.get(profession, "通用")


def main():
    sheets = {
        "LanguageText": [["Id", "ZhCN", "EnUS", "Comment"]],
        "GlobalConfig": [
            ["Id", "Value", "ValueType", "Comment"],
            ["MaxTeamSize", "5", "int", "出战人数上限"],
            ["MaxCharacterBag", "100", "int", "小人背包上限"],
            ["MaxInscriptionBookBag", "300", "int", "印记书背包堆叠上限"],
            ["MaxCharacterLevel", "99", "int", "小人等级上限"],
            ["TowerMaxStage", "99", "int", "爬塔最大层数"],
            ["StageProgressRequired", "5", "int", "每层最多 5 个连续小关"],
            ["TowerStaminaMax", "100", "int", "体力上限，爬塔不消耗"],
            ["TowerStaminaRecoverSeconds", "300", "int", "体力恢复间隔秒数，爬塔不消耗"],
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
            ["RatingLevelOneR", str(QUALITY_BASE_RATING_TARGETS["R"]), "int", "R 1级基础实力评分"],
            ["RatingLevelOneSR", str(QUALITY_BASE_RATING_TARGETS["SR"]), "int", "SR 1级基础实力评分"],
            ["RatingLevelOneSSR", str(QUALITY_BASE_RATING_TARGETS["SSR"]), "int", "SSR 1级基础实力评分"],
            ["RatingLevelOneUR", str(QUALITY_BASE_RATING_TARGETS["UR"]), "int", "UR 1级基础实力评分"],
            ["RatingLevelOneLE", str(QUALITY_BASE_RATING_TARGETS["LE"]), "int", "LE 1级基础实力评分"],
            ["RatingLevel99Base", str(PLAYER_LEVEL_99_BASE_RATING_TARGET), "int", "99级满技能裸属性统一基础评分"],
            ["RatingFullBuild", str(PLAYER_FULL_BUILD_RATING_TARGET), "int", "99级满培养参考评分"],
            ["RatingScoreScale", str(RATING_SCORE_SCALE), "float", "评分显示缩放系数"],
            ["HpAtkRatioLevel1", str(HP_ATK_RATIO_LEVEL_1), "float", "1级血攻比目标"],
            ["HpAtkRatioLevel99", str(HP_ATK_RATIO_LEVEL_99), "float", "99级血攻比目标"],
            ["RLevel99HpAtkPointMultiplier", f"{R_QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIER:.2f}", "float", "R 1级到99级生命/攻击等价点成长倍率"],
            ["SRLevel99HpAtkPointMultiplier", f"{QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIERS['SR']:.4f}", "float", "SR 1级到99级生命/攻击等价点成长倍率"],
            ["SSRLevel99HpAtkPointMultiplier", f"{QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIERS['SSR']:.4f}", "float", "SSR 1级到99级生命/攻击等价点成长倍率"],
            ["URLevel99HpAtkPointMultiplier", f"{QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIERS['UR']:.4f}", "float", "UR 1级到99级生命/攻击等价点成长倍率"],
            ["LELevel99HpAtkPointMultiplier", f"{QUALITY_LEVEL_99_HP_ATK_POINT_MULTIPLIERS['LE']:.4f}", "float", "LE 1级到99级生命/攻击等价点成长倍率"],
            ["SkillDamageNormalizationScale", str(SKILL_DAMAGE_NORMALIZATION_SCALE), "float", "技能伤害倍率标准化系数"],
            ["LevelSuppressionDamageBonusCsv", "0,0,0,0,0,0", "csv_float", "等级压制暂时关闭"],
            ["LevelSuppressionDamageReductionCsv", "0,0,0,0,0,0", "csv_float", "等级压制暂时关闭"],
            ["FamilyPrestigeDuplicateR", "10", "int", "重复 R 角色获得家族声望"],
            ["FamilyPrestigeDuplicateSR", "40", "int", "重复 SR 角色获得家族声望"],
            ["FamilyPrestigeDuplicateSSR", "200", "int", "重复 SSR 角色获得家族声望"],
            ["FamilyPrestigeDuplicateUR", "1600", "int", "重复 UR 角色获得家族声望"],
            ["FamilyPrestigeDuplicateLE", "6400", "int", "重复 LE 角色获得家族声望"],
            ["InscriptionTierRateCPermille", "500", "int", "印记词条 C 档出现率千分比"],
            ["InscriptionTierRateBPermille", "300", "int", "印记词条 B 档出现率千分比"],
            ["InscriptionTierRateAPermille", "150", "int", "印记词条 A 档出现率千分比"],
            ["InscriptionTierRateSPermille", "50", "int", "印记词条 S 档出现率千分比"],
            ["CharacterStatMaxCritRate", "100", "int", "暴击几率显示上限"],
            ["CharacterStatMaxCritDamage", "999", "int", "暴击伤害显示上限"],
            ["CharacterStatMaxAccuracy", "100", "int", "效果命中显示上限"],
            ["CharacterStatMaxResistance", "100", "int", "效果抵抗显示上限"],
        ],
        "CharacterModel": [["Id", "PrefixTextId", "NameTextId", "DescTextId", "IsMonster", "RoleType", "Profession", "Element", "QualityId", "SpriteId", "DefaultRow", "TemplateSkillIds", "GuaranteedSkillIds", "SkillRollChances", "WeightId", "InitRangeId", "AptitudeRangeId", "CodexLevel", "CodexSkillLevel", "CodexMaxHp", "CodexMaxAtk", "CodexMaxSpd", "ShadowAnchorY", "ReleaseOrderId", "IsCollabFamily", "Enabled", "Comment"]],
        "CharacterInitRange": [["Id", "HpMin", "HpMax", "AtkMin", "AtkMax", "SpdMin", "SpdMax", "CritRateMin", "CritRateMax", "CritDamageMin", "CritDamageMax", "AccuracyMin", "AccuracyMax", "ResistanceMin", "ResistanceMax", "Comment"]],
        "CharacterAptitudeRange": [["Id", "HpAptMin", "HpAptMax", "AtkAptMin", "AtkAptMax", "SpdAptMin", "SpdAptMax", "CritRateAptMin", "CritRateAptMax", "CritDamageAptMin", "CritDamageAptMax", "AccuracyAptMin", "AccuracyAptMax", "ResistanceAptMin", "ResistanceAptMax", "Comment"]],
        "CharacterRatingWeight": [
            ["Id", "RoleType", "HpWeight", "AtkWeight", "SpdWeight", "Comment"],
            ["weight_tank", "Tank", 0.55, 0.15, 0.30, "防御评分权重"],
            ["weight_damage", "Damage", 0.20, 0.55, 0.25, "攻击评分权重"],
            ["weight_support", "Support", 0.35, 0.20, 0.45, "辅助评分权重"],
            ["weight_balance", "Balance", 0.34, 0.33, 0.33, "均衡评分权重"],
        ],
        "CharacterExp": [["Level", "ExpToNext", "TotalExp", "Comment"]],
        "Skill": [["Id", "NameTextId", "DescTextId", "SkillTier", "SkillCategory", "SkillType", "TargetType", "Power", "FlatValue", "Cooldown", "Duration", "BuffStat", "ReleaseChance", "EffectIds", "IconId", "EffectId", "Enabled", "Tags", "ExclusiveGroup", "AcquireType", "PowerSource", "PowerLevel1", "PowerLevel2", "PowerLevel3", "PowerLevel4", "CooldownLevel1", "CooldownLevel2", "CooldownLevel3", "CooldownLevel4", "Mechanics", "MechanicParams", "Comment"]],
        "OriginalFinalFormReference": [["CharacterModelId", "FamilyKey", "Element", "OriginalMonsterId", "OriginalMonsterName", "OriginalBestiarySlug", "SkillSlot", "OriginalSkillId", "OriginalSkillName", "OriginalMultiplierFormula", "OriginalCooldown", "OriginalMaxLevel", "OriginalLevelProgress", "OriginalDescription", "Comment"]],
        "SkillEffect": [["Id", "NameTextId", "EffectKind", "EffectType", "Value", "Duration", "Enabled", "DispelType", "IsMechanic", "Comment"]],
        "InscriptionBookQuality": [["Id", "NameTextId", "Color", "ResonancePoint", "SellGoldBase", "SortOrder", "Comment"]],
        "InscriptionBook": [["Id", "FamilyId", "Tier", "InscriptionType", "ResonanceId", "NameTextId", "DescTextId", "QualityId", "MainStat", "MainMin", "MainMax", "SubStatPool", "SubStatCount", "SellGold", "IconId", "Enabled", "Comment"]],
        "InscriptionResonance": [["Id", "InscriptionType", "NameTextId", "DescTextId", "Effect3", "Value3", "Effect6", "Value6", "Enabled", "Comment"]],
        "TowerStage": [["StageId", "NameTextId", "ProgressRequired", "EnemyPoolId", "BossGroupId", "MonsterExp", "BossExp", "MonsterGoldMin", "MonsterGoldMax", "BossGoldMin", "BossGoldMax", "MonsterDropTableId", "BossDropTableId", "RoundLimit", "Comment"]],
        "TowerPowerTarget": [[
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
        "TowerSubStage": [["StageId", "SubStageIndex", "EncounterType", "EnemyLevel", "EnemyHpMultiplier", "EnemyAtkMultiplier", "DropTableId", "Comment"]],
        "EnemyLevelStatMultiplier": [["Level", "HpMultiplier", "AtkMultiplier", "Comment"]],
        "TowerBossCharacterReward": [["StageId", "CharacterModelId", "Comment"]],
        "TowerEnemyPool": [["PoolId", "CharacterModelId", "MinLevel", "MaxLevel", "Weight", "MinCount", "MaxCount", "RowPreference", "Comment"]],
        "BossGroup": [["GroupId", "SlotIndex", "CharacterModelId", "Level", "Row", "Column", "StatMultiplier", "SkillOverride", "Comment"]],
        "DungeonDefinition": [["Id", "NameTextId", "DungeonType", "UnlockAccountLevel", "MaxStage", "TeamPresetId", "BackgroundId", "BossSpriteId", "ElementRule", "RewardMode", "Comment"]],
        "DungeonStage": [["DungeonId", "StageIndex", "DisplayLevel", "StaminaCost", "RequiredAccountLevel", "DropTableId", "FirstClearDiamond", "FirstClearGoldFormula", "Comment"]],
        "DungeonEncounter": [["DungeonId", "StageIndex", "SubStageIndex", "EncounterType", "EnemyLevel", "EnemyHpMultiplier", "EnemyAtkMultiplier", "EnemyGroupId", "Comment"]],
        "DungeonEnemyGroup": [["GroupId", "SlotIndex", "CharacterModelId", "Row", "Column", "EnemyType", "HpMultiplier", "AtkMultiplier", "SkillOverride", "MechanicIconIds", "Comment"]],
        "DropTable": [["DropTableId", "DropItemId", "DropType", "RefId", "Weight", "MinCount", "MaxCount", "QualityId", "StageMin", "StageMax", "Comment"]],
        "InitialPlayerData": [["Id", "DataType", "RefId", "Count", "Level", "TeamSlot", "Row", "Column", "Comment"]],
    }
    text_rows = [["TXT_STAGE_NAME", "第{0}层", "Stage {0}", "塔层名称模板"]]

    skill_effects = [
        ("effect_atk_up_30", "强攻", "Buff", "AtkPercent", 0.30, 2, "攻击+30%"),
        ("effect_crit_rate_up_30", "暴击", "Buff", "CritRate", 0.30, 3, "暴击率+30%"),
        ("effect_atk_down_30", "弱攻", "Debuff", "AtkPercent", -0.30, 2, "攻击-30%"),
        ("effect_spd_up_30", "加速", "Buff", "SpdPercent", 0.30, 2, "速度+30%"),
        ("effect_spd_down_30", "减速", "Debuff", "SpdPercent", -0.30, 2, "速度-30%"),
        ("effect_vulnerable_30", "易伤", "Debuff", "FinalDamageTakenPercent", 0.20, 2, "受到最终伤害+20%"),
        ("effect_shield_wall_30", "减伤", "Buff", "FinalDamageTakenPercent", -0.20, 2, "受到最终伤害-20%"),
        ("effect_regen_10", "愈合", "Buff", "RegenPercent", 0.10, 2, "每次行动恢复10%生命"),
        ("effect_poison_10", "中毒", "Debuff", "PoisonPercent", 0.10, 1, "每层每次行动损失10%生命，最多9层"),
        ("effect_cleanse_1", "净化", "Effect", "Cleanse", 1, 1, "清除1个减益"),
        ("effect_stun_1", "眩晕", "Debuff", "Stun", 1, 1, "无法行动"),
        ("effect_skill_block_1", "禁技", "Debuff", "SkillBlock", 1, 1, "无法释放主动技能"),
        ("effect_heal_block_1", "禁疗", "Debuff", "HealBlock", 1, 2, "受到治疗降低"),
        ("effect_buff_block_2", "禁强", "Debuff", "BuffBlock", 1, 2, "无法获得新的增益"),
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
        ("effect_atk_up_3", "强攻", "Buff", "AtkPercent", 0.30, 3, "攻击+30%"),
        ("effect_shield_wall_3", "减伤", "Buff", "FinalDamageTakenPercent", -0.20, 3, "受到最终伤害-20%"),
        ("effect_dispel_buff_1", "驱散", "Effect", "DispelBuff", 1, 1, "移除1个增益"),
        ("effect_reduce_cooldown_1", "冷却缩短", "Effect", "ReduceCooldown", 1, 1, "技能冷却-1回合"),
        ("effect_team_up_1", "协同攻击", "Effect", "TeamUp", 1, 1, "触发1名友方协同攻击"),
    ]
    for effect_id, name, kind, effect_type, value, duration, comment in skill_effects:
        text_id = f"TXT_{effect_id.upper()}_NAME"
        original_name = ORIGINAL_EFFECT_NAME_BY_EFFECT_ID.get(effect_id, name)
        text_rows.append([text_id, original_name, original_name, "原作技能效果名称"])
        dispel_type = "Undispellable" if effect_type in {"Stun", "SkillBlock", "HealBlock"} else "Dispellable"
        sheets["SkillEffect"].append([effect_id, text_id, kind, effect_type, value, duration, "true", dispel_type, "false", comment])

    boss_mechanic_effects = [
        ("effect_boss_summon_count", "召唤", "Debuff", "BossSummonCountdown", 1, 3, "首领机制：倒计时召唤压力"),
        ("effect_boss_layer_guard", "重甲", "Buff", "BossLayerGuard", 1, 4, "首领机制：多层免伤压力"),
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
        ["skill_sw_belladeon_1", "撕裂", "攻击目标，必定破防2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 0, 0, "None", 100, "effect_vulnerable_30,effect_gauge_down_15", "icon_skill_sw_belladeon_1", "fx_skill_sw_belladeon_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_belladeon_2", "夺取", "攻击目标并移除其所有增益。", "Advanced", "Active", "Damage", "SingleEnemy", 6.50, 0, 3, 0, "None", 100, "effect_dispel_buff_1,self:effect_gauge_up_30", "icon_skill_sw_belladeon_2", "fx_skill_sw_belladeon_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_belladeon_3", "动员", "全队恢复生命。", "Advanced", "Active", "Heal", "AllAlly", 0.30, 0, 4, 0, "None", 100, "effect_gauge_up_35", "icon_skill_sw_belladeon_3", "fx_skill_sw_belladeon_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_bernard_1", "掠夺", "按自身速度提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 0, 0, "None", 100, "effect_gauge_down_15", "icon_skill_sw_bernard_1", "fx_skill_sw_bernard_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_bernard_2", "身体冲撞", "按自身速度提高伤害攻击目标，并降低其攻击和防御2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 2, 0, "None", 100, "effect_atk_down_30,effect_vulnerable_30", "icon_skill_sw_bernard_2", "fx_skill_sw_bernard_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_bernard_3", "顺风", "全队获得速度增加2回合。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 3, 0, "None", 100, "effect_gauge_up_30,effect_spd_up_30", "icon_skill_sw_bernard_3", "fx_skill_sw_bernard_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_shannon_1", "灵气球", "攻击目标，75%概率使其偏斜。", "Advanced", "Active", "Damage", "SingleEnemy", 4.40, 0, 0, 0, "None", 100, "effect_atk_down_30,effect_gauge_down_15,self:effect_gauge_up_15", "icon_skill_sw_shannon_1", "fx_skill_sw_shannon_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_shannon_2", "减速", "攻击全体敌人并降低速度2回合。", "Advanced", "Active", "Damage", "AllEnemy", 2.50, 0, 3, 0, "None", 100, "effect_spd_down_30,effect_gauge_down_20,self:effect_gauge_up_20", "icon_skill_sw_shannon_2", "fx_skill_sw_shannon_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_shannon_3", "激励", "全队获得攻击增加和减伤3回合。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_3,effect_shield_wall_3", "icon_skill_sw_shannon_3", "fx_skill_sw_shannon_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_darion_1", "碎岩斩", "按自身最大生命提高伤害攻击目标，并破防2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 2.10, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_darion_1", "fx_skill_sw_darion_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_darion_2", "波浪斩", "攻击目标2次，每击70%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 1.90, 0, 3, 0, "None", 100, "effect_atk_down_30,effect_gauge_down_10,self:effect_gauge_up_10", "icon_skill_sw_darion_2", "fx_skill_sw_darion_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_darion_3", "骑士精神", "被动：其他队友受到伤害降低，自身受到伤害提高。", "Advanced", "Passive", "PassiveSwDarion", "Self", 0.30, 15, 0, 0, "None", 0, "", "icon_skill_sw_darion_3", "fx_skill_sw_darion_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_kro_1", "撕裂", "攻击目标，80%概率破防2回合并附加1层中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 0, 0, "None", 100, "effect_vulnerable_30,effect_poison_10", "icon_skill_sw_kro_1", "fx_skill_sw_kro_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_kro_2", "协同攻击", "与1名队友一同攻击，目标每有1个减益，双方伤害提高。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 3, 0, "None", 100, "", "icon_skill_sw_kro_2", "fx_skill_sw_kro_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_kro_3", "伤口撕裂", "攻击目标并附加烙印；目标每有1个减益，伤害大幅提高。", "Advanced", "Active", "Damage", "SingleEnemy", 7.20, 0, 3, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_kro_3", "fx_skill_sw_kro_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_naomi_1", "能量拳", "攻击目标，50%概率眩晕1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 4.45, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_naomi_1", "fx_skill_sw_naomi_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_naomi_2", "连锁攻击", "攻击目标2次，50%概率烙印2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.90, 0, 3, 0, "None", 100, "effect_vulnerable_30,effect_gauge_down_25", "icon_skill_sw_naomi_2", "fx_skill_sw_naomi_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_naomi_3", "虎之姿态", "被动：攻击带减益目标时必定暴击，且目标每有1个减益，伤害提高。", "Advanced", "Passive", "PassiveSwNaomi", "Self", 0.20, 0, 0, 0, "None", 0, "", "icon_skill_sw_naomi_3", "fx_skill_sw_naomi_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_sigmarus_1", "神秘爆破", "攻击目标，18%概率眩晕1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 4.20, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_sigmarus_1", "fx_skill_sw_sigmarus_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_sigmarus_2", "冰冻宝珠", "按目标最大生命提高伤害攻击目标，并冻结1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 5.50, 0, 3, 0, "None", 100, "effect_stun_1", "icon_skill_sw_sigmarus_2", "fx_skill_sw_sigmarus_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_sigmarus_3", "冰火山", "按目标最大生命提高伤害攻击全体敌人，降低攻击2回合并冻结1回合。", "Advanced", "Active", "Damage", "AllEnemy", 1.45, 0, 5, 0, "None", 100, "effect_atk_down_30,effect_stun_1", "icon_skill_sw_sigmarus_3", "fx_skill_sw_sigmarus_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_verdehile_1", "吸血蝙蝠", "攻击目标2次，并恢复本次伤害一定比例的生命。", "Advanced", "Active", "Damage", "SingleEnemy", 2.00, 0, 0, 0, "None", 100, "", "icon_skill_sw_verdehile_1", "fx_skill_sw_verdehile_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_verdehile_2", "贵族协定", "攻击目标2次，本次攻击暴击率提高。", "Advanced", "Active", "Damage", "SingleEnemy", 3.00, 0, 3, 0, "None", 100, "", "icon_skill_sw_verdehile_2", "fx_skill_sw_verdehile_2", "true", "魔灵复刻固定技能", "SkillCritRateBonus", "crit_rate_bonus=0.30"],
        ["skill_sw_verdehile_3", "沸腾之血", "被动：自身暴击时，全队行动条增加{desc_param_1}。", "Advanced", "Passive", "PassiveSwVerdehile", "Self", 0.20, 0, 0, 0, "None", 0, "", "icon_skill_sw_verdehile_3", "fx_skill_sw_verdehile_3", "true", "魔灵复刻固定技能", "", "desc_param_1=12%;desc_param_1_level2=15%;desc_param_1_level3=18%;desc_param_1_level4=20%"],
        ["skill_sw_megan_1", "乌鸦召唤", "召唤乌鸦攻击目标，并附加1层中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 4.40, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_megan_1", "fx_skill_sw_megan_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_megan_2", "蟾蜍毒液", "攻击目标，移除1个增益，并阻止目标获得新的增益。", "Advanced", "Active", "Damage", "SingleEnemy", 6.20, 0, 3, 0, "None", 100, "effect_dispel_buff_1,effect_buff_block_2", "icon_skill_sw_megan_2", "fx_skill_sw_megan_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_megan_3", "强化咒文", "全队获得攻击增加和减伤2回合。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_gauge_up_20,effect_atk_up_30,effect_shield_wall_30", "icon_skill_sw_megan_3", "fx_skill_sw_megan_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_spectra_1", "掠夺", "按自身速度提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 0, 0, "None", 100, "", "icon_skill_sw_spectra_1", "fx_skill_sw_spectra_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_spectra_2", "特攻", "按目标最大生命提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 5.30, 0, 3, 0, "None", 100, "", "icon_skill_sw_spectra_2", "fx_skill_sw_spectra_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_spectra_3", "逆流", "降低全体敌人攻击和速度2回合。", "Advanced", "Active", "Debuff", "AllEnemy", 0.00, 0, 3, 0, "None", 100, "effect_gauge_down_30,effect_atk_down_30,effect_spd_down_30", "icon_skill_sw_spectra_3", "fx_skill_sw_spectra_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_raoq_1", "撕裂", "攻击目标，70%概率破防2回合，并有30%概率追加攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_raoq_1", "fx_skill_sw_raoq_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_raoq_2", "协同攻击", "与2名其他队友一同攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 3, 0, "None", 100, "", "icon_skill_sw_raoq_2", "fx_skill_sw_raoq_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_raoq_3", "歼灭", "被动：击杀敌人时立即获得额外回合，并使自身技能冷却减少1回合。", "Advanced", "Passive", "PassiveSwRaoq", "Self", 1.00, 1, 0, 0, "None", 0, "", "icon_skill_sw_raoq_3", "fx_skill_sw_raoq_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_colleen_1", "断光踢", "攻击目标2次，每击70%概率降低攻击2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 2.20, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_colleen_1", "fx_skill_sw_colleen_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_colleen_2", "致命飞镖", "攻击目标3次，施加禁疗，并有30%概率附加烙印。", "Advanced", "Active", "Damage", "SingleEnemy", 2.25, 0, 3, 0, "None", 100, "effect_heal_block_1,effect_vulnerable_30", "icon_skill_sw_colleen_2", "fx_skill_sw_colleen_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_colleen_3", "火之舞", "全队恢复生命并获得攻击增加3回合。", "Advanced", "Active", "Heal", "AllAlly", 0.20, 0, 3, 0, "None", 100, "effect_atk_up_3,effect_gauge_up_15", "icon_skill_sw_colleen_3", "fx_skill_sw_colleen_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_mav_1", "名誉攻击", "攻击目标，20%概率眩晕1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_mav_1", "fx_skill_sw_mav_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_mav_2", "宣战", "恢复自身生命，并有75%概率挑衅目标1回合。", "Advanced", "Active", "Debuff", "SingleEnemy", 0.00, 0, 3, 0, "None", 100, "effect_skill_block_1,self:effect_regen_10", "icon_skill_sw_mav_2", "fx_skill_sw_mav_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_mav_3", "风之翼", "减少技能冷却，并获得速度增加2回合。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_cleanse_1,effect_spd_up_30,effect_gauge_up_20", "icon_skill_sw_mav_3", "fx_skill_sw_mav_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_tyron_1", "精灵投掷", "攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, -20, 0, 0, "None", 100, "effect_gauge_down_30", "icon_skill_sw_tyron_1", "fx_skill_sw_tyron_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_tyron_2", "旋风", "攻击全体敌人2次，每击40%概率造成偏斜。", "Advanced", "Active", "Damage", "AllEnemy", 1.30, 0, 4, 0, "None", 100, "effect_atk_down_30,effect_gauge_down_75", "icon_skill_sw_tyron_2", "fx_skill_sw_tyron_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_tyron_3", "冰雹", "攻击全体敌人，降低速度2回合并冻结1回合。", "Advanced", "Active", "Damage", "AllEnemy", 3.00, 0, 5, 0, "None", 100, "effect_spd_down_30,effect_stun_1", "icon_skill_sw_tyron_3", "fx_skill_sw_tyron_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_jeanne_1", "正义打击", "按自身最大生命提高伤害攻击目标，15%概率眩晕，并治疗最低血友方。", "Advanced", "Active", "Damage", "SingleEnemy", 2.10, 0, 0, 0, "None", 100, "effect_stun_1,self:effect_regen_10", "icon_skill_sw_jeanne_1", "fx_skill_sw_jeanne_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_jeanne_2", "守护祈祷", "赋予目标友方无敌；若目标没有减益，无敌时间更长。", "Advanced", "Active", "Buff", "SingleAlly", 0.00, 0, 5, 0, "None", 100, "effect_cleanse_1,effect_invincible_1", "icon_skill_sw_jeanne_2", "fx_skill_sw_jeanne_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_jeanne_3", "挑衅呐喊", "挑衅全体敌人2回合，并立即获得额外回合。", "Advanced", "Active", "Debuff", "AllEnemy", 0.00, 0, 6, 0, "None", 100, "effect_skill_block_1,self:effect_gauge_up_100", "icon_skill_sw_jeanne_3", "fx_skill_sw_jeanne_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_hwa_1", "挥舞", "按自身速度提高伤害攻击目标，50%概率降低速度2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 0, 0, "None", 100, "effect_spd_down_30", "icon_skill_sw_hwa_1", "fx_skill_sw_hwa_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_hwa_2", "燃烧挥舞", "按自身速度提高伤害攻击目标，附加1层中毒，目标每有1个减益伤害提高。", "Advanced", "Active", "Damage", "SingleEnemy", 4.60, 0, 4, 0, "None", 100, "effect_poison_10", "icon_skill_sw_hwa_2", "fx_skill_sw_hwa_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_hwa_3", "燃烧之鞭", "被动：每次攻击击退目标25%行动条，并有25%概率追加攻击；对风系必定追加，每次行动最多触发1次追击。", "Advanced", "Passive", "PassiveSwHwa", "Self", 0.25, 25, 0, 0, "None", 0, "", "icon_skill_sw_hwa_3", "fx_skill_sw_hwa_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_sabrina_1", "回旋镖回击", "攻击目标，50%概率破防1回合；队内有环刃舞女时触发协同攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_sabrina_1", "fx_skill_sw_sabrina_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_sabrina_2", "三重打击", "攻击目标3次，每击50%概率破防和降攻，并施加禁疗。", "Advanced", "Active", "Damage", "SingleEnemy", 1.80, 0, 3, 0, "None", 100, "effect_vulnerable_30,effect_atk_down_30,effect_heal_block_1", "icon_skill_sw_sabrina_2", "fx_skill_sw_sabrina_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_sabrina_3", "女战士", "被动：攻击无增益敌人时伤害提高，受到有增益敌人的伤害降低，并强化双子协同。", "Advanced", "Passive", "PassiveSwSabrina", "Self", 0.20, 0, 0, 0, "None", 0, "", "icon_skill_sw_sabrina_3", "fx_skill_sw_sabrina_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_talia_1", "月牙斩", "攻击目标2次，目标生命越低伤害越高；队内有回旋镖战士时触发协同攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 2.40, 0, 0, 0, "None", 100, "", "icon_skill_sw_talia_1", "fx_skill_sw_talia_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_talia_2", "精神集中", "自身获得攻击增加，并立即获得额外回合。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 5, 0, "None", 100, "effect_cleanse_1,effect_atk_up_30,self:effect_gauge_up_100", "icon_skill_sw_talia_2", "fx_skill_sw_talia_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_talia_3", "致命之舞", "攻击目标2次；目标生命不高于一半时伤害提高，并强化双子协同伤害。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 5, 0, "None", 100, "", "icon_skill_sw_talia_3", "fx_skill_sw_talia_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_shaina_1", "月牙斩", "攻击目标2次，目标生命越低伤害越高；队内有回旋镖战士时触发协同攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 2.40, 0, 0, 0, "None", 100, "", "icon_skill_sw_shaina_1", "fx_skill_sw_shaina_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_shaina_2", "环刃粉碎", "攻击全体敌人2次，每击30%概率眩晕。", "Advanced", "Active", "Damage", "AllEnemy", 1.70, 0, 4, 0, "None", 100, "effect_stun_1", "icon_skill_sw_shaina_2", "fx_skill_sw_shaina_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_shaina_3", "精准", "被动：每次攻击破防1回合，并强化双子体系命中表现。", "Advanced", "Passive", "PassiveSwShaina", "Self", 1.00, 0, 0, 0, "None", 0, "", "icon_skill_sw_shaina_3", "fx_skill_sw_shaina_3", "true", "魔灵复刻固定技能"],
        ["skill_sw_lushen_1", "飞牌", "攻击目标，75%概率施加禁疗2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_heal_block_1", "icon_skill_sw_lushen_1", "fx_skill_sw_lushen_1", "true", "魔灵复刻固定技能"],
        ["skill_sw_lushen_2", "惊喜盒子", "攻击全体敌人，并随机附加眩晕、偏斜或减速中的一种。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 4, 0, "None", 100, "effect_stun_1,effect_atk_down_30,effect_spd_down_30", "icon_skill_sw_lushen_2", "fx_skill_sw_lushen_2", "true", "魔灵复刻固定技能"],
        ["skill_sw_lushen_3", "切断魔法", "无视防御攻击全体敌人3次。", "Advanced", "Active", "Damage", "AllEnemy", 1.35, 0, 5, 0, "None", 100, "", "icon_skill_sw_lushen_3", "fx_skill_sw_lushen_3", "true", "魔灵复刻固定技能"],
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
        ["skill_sw_monster_bite", "撕咬", "撕咬目标，50%概率降低目标防御1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_monster_bite", "fx_skill_sw_monster_bite", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_gust_of_sand", "沙尘突风", "用沙尘攻击目标，30%概率使目标睡眠1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_monster_gust_of_sand", "fx_skill_sw_monster_gust_of_sand", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_claw_attack", "爪击", "用利爪连续攻击目标，50%概率附加1层中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_monster_claw_attack", "fx_skill_sw_monster_claw_attack", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_body_bump", "身体冲撞", "用身体撞击目标，必定降低目标防御1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_monster_body_bump", "fx_skill_sw_monster_body_bump", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_ultrasonic_wave", "超音波", "用超音波攻击全体敌人。", "Advanced", "Active", "Damage", "AllEnemy", 3.20, 0, 4, 0, "None", 100, "effect_gauge_down_30", "icon_skill_sw_monster_ultrasonic_wave", "fx_skill_sw_monster_ultrasonic_wave", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_splinter_attack", "风刺攻击", "投掷尖锐风刃攻击目标，15%概率眩晕目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_monster_splinter_attack", "fx_skill_sw_monster_splinter_attack", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_spore_shoot", "吸血孢子", "投掷吸血孢子攻击目标，并恢复造成伤害30%的生命。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 0, 0, "None", 100, "", "icon_skill_sw_monster_spore_shoot", "fx_skill_sw_monster_spore_shoot", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_spore_throw", "毒孢子", "投掷毒孢子攻击目标，并附加1层中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 3.00, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_monster_spore_throw", "fx_skill_sw_monster_spore_throw", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_sacred_water", "元素凝云", "投掷凝聚的元素云攻击目标2次，每击20%概率降低攻击2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_monster_sacred_water", "fx_skill_sw_monster_sacred_water", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_crushing_rocks", "岩石粉碎", "连续4次打击目标，每击30%概率降低防御2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 5.20, 0, 3, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_monster_crushing_rocks", "fx_skill_sw_monster_crushing_rocks", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_bully", "欺压", "附身攻击目标，50%概率使目标偏斜1回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_monster_bully", "fx_skill_sw_monster_bully", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_slashing_air", "劈空斩", "用钝刃攻击目标，50%概率降低攻击2回合。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_monster_slashing_air", "fx_skill_sw_monster_slashing_air", "true", "魔灵主线怪物固定技能"],
        ["skill_sw_monster_spinning_slash", "旋转斩", "旋转攻击全体敌人，命中要害时使目标无法恢复生命。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 4, 0, "None", 100, "effect_heal_block_1", "icon_skill_sw_monster_spinning_slash", "fx_skill_sw_monster_spinning_slash", "true", "魔灵主线怪物固定技能"],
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
        ["skill_sw_low_elemental_2", "岩石粉碎", "连续4次攻击目标，每击30%概率降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 5.20, 0, 3, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_low_elemental_2", "fx_skill_sw_low_elemental_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_low_elemental_3", "元素回流", "全队获得减伤，最低血友方恢复生命。", "Advanced", "Active", "Heal", "SingleAlly", 0.18, 0, 4, 0, "None", 100, "effect_shield_wall_30", "icon_skill_sw_low_elemental_3", "fx_skill_sw_low_elemental_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mimick_1", "撕咬", "撕咬目标，50%概率降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_mimick_1", "fx_skill_sw_mimick_1", "true", "魔灵低星复刻固定技能"],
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
        ["skill_sw_battle_scorpion_3", "甲壳伏击", "按目标减益数量提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 5.60, 0, 4, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_battle_scorpion_3", "fx_skill_sw_battle_scorpion_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_elemental_1", "元素冲击", "攻击目标，按自身速度提高伤害。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "", "icon_skill_sw_elemental_1", "fx_skill_sw_elemental_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_elemental_2", "元素爆发", "攻击全体敌人，降低攻击。", "Advanced", "Active", "Damage", "AllEnemy", 2.55, 0, 3, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_elemental_2", "fx_skill_sw_elemental_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_elemental_3", "元素专注", "自身获得攻击增加。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_30,self:effect_gauge_up_30", "icon_skill_sw_elemental_3", "fx_skill_sw_elemental_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_fairy_1", "光之柱", "攻击目标，20%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_fairy_1", "fx_skill_sw_fairy_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_fairy_2", "净化之手", "恢复目标友方生命。", "Advanced", "Active", "Heal", "SingleAlly", 0.20, 0, 3, 0, "None", 100, "effect_cleanse_1", "icon_skill_sw_fairy_2", "fx_skill_sw_fairy_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_fairy_3", "仙灵祝福", "全队获得免疫和攻击增加。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 5, 0, "None", 100, "effect_immunity_2,effect_atk_up_30", "icon_skill_sw_fairy_3", "fx_skill_sw_fairy_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_hellhound_1", "咬碎", "攻击目标，50%概率降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_hellhound_1", "fx_skill_sw_hellhound_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_hellhound_2", "二连撕咬", "连续攻击目标2次，每击有概率降低速度。", "Advanced", "Active", "Damage", "SingleEnemy", 2.70, 0, 3, 0, "None", 100, "effect_spd_down_30", "icon_skill_sw_hellhound_2", "fx_skill_sw_hellhound_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_hellhound_3", "狩猎号令", "全队获得攻击增加。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_30,effect_gauge_up_20", "icon_skill_sw_hellhound_3", "fx_skill_sw_hellhound_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_wind_vagabond_1", "碎岩斩", "攻击目标，并降低其防御。", "Advanced", "Active", "Damage", "SingleEnemy", 2.10, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_wind_vagabond_1", "fx_skill_sw_wind_vagabond_1", "true", "初始角色专项复刻", "SelfMaxHpDamage", f"self_max_hp={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_unlock_level=3;effect_chance_level_effect_vulnerable_30=1:70,2:100"],
        ["skill_sw_wind_vagabond_2", "波浪斩", "被动：自己回合攻击已破防目标后追加攻击；追加攻击按自身最大生命提高伤害。", "Advanced", "Passive", "PassiveSwWindVagabondWave", "Self", 0.82, 0, 0, 0, "None", 0, "", "icon_skill_sw_wind_vagabond_2", "fx_skill_sw_wind_vagabond_2", "true", "初始角色专项复刻"],
        ["skill_sw_wind_vagabond_3", "疾风斩", "被动：自己回合攻击未破防目标后追加攻击；追加攻击可清空目标行动条，并施加无法抵抗的挑衅。", "Advanced", "Passive", "PassiveSwWindVagabondGale", "Self", 0.88, 0, 0, 0, "None", 0, "", "icon_skill_sw_wind_vagabond_3", "fx_skill_sw_wind_vagabond_3", "true", "初始角色专项复刻"],
        ["skill_sw_fire_hellhound_1", "撕咬", "攻击目标，并降低其速度。", "Advanced", "Active", "Damage", "SingleEnemy", 4.50, 0, 0, 0, "None", 100, "effect_spd_down_30", "icon_skill_sw_fire_hellhound_1", "fx_skill_sw_fire_hellhound_1", "true", "初始角色专项复刻", "LifestealDamage", "lifesteal_unlock_level=3;lifesteal_level3=0.30;effect_chance_level_effect_spd_down_30=1:70,2:100"],
        ["skill_sw_fire_hellhound_2", "二连击", "连续攻击目标2次，每击阻止其恢复生命。", "Advanced", "Active", "Damage", "SingleEnemy", 2.00, 0, 2, 0, "None", 100, "effect_heal_block_1", "icon_skill_sw_fire_hellhound_2", "fx_skill_sw_fire_hellhound_2", "true", "初始角色专项复刻", "MultiHitIndependent", "hits=2;effect_chance_level_effect_heal_block_1=1:70,2:100"],
        ["skill_sw_fire_hellhound_3", "狩猎开始", "全队获得攻击增加和暴击率增加。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 3, 0, "None", 100, "effect_atk_up_3,effect_crit_rate_up_30", "icon_skill_sw_fire_hellhound_3", "fx_skill_sw_fire_hellhound_3", "true", "初始角色专项复刻"],
        ["skill_sw_water_fairy_1", "水之飓风", "连续攻击目标3次，并冻结目标。", "Advanced", "Active", "Damage", "SingleEnemy", 1.20, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_water_fairy_1", "fx_skill_sw_water_fairy_1", "true", "前3层奖励角色专项复刻", "MultiHitIndependent", "hits=3;effect_chance_level_effect_stun_1=1:60,2:80,3:100"],
        ["skill_sw_water_fairy_2", "净化", "按自身攻击恢复目标友方生命。", "Advanced", "Active", "Heal", "SingleAlly", 2.80, 0, 2, 0, "None", 100, "effect_cleanse_1,effect_gauge_up_25", "icon_skill_sw_water_fairy_2", "fx_skill_sw_water_fairy_2", "true", "前3层奖励角色专项复刻", "", "effect_unlock_effect_gauge_up_25=2"],
        ["skill_sw_water_fairy_3", "睡眠咒语", "使目标陷入无法抵抗的睡眠。", "Advanced", "Active", "Debuff", "SingleEnemy", 0.00, 0, 3, 0, "None", 100, "effect_stun_1", "icon_skill_sw_water_fairy_3", "fx_skill_sw_water_fairy_3", "true", "前3层奖励角色专项复刻", "IgnoreResistance", "effect_chance_level_effect_stun_1=1:60,2:100"],
        ["skill_sw_fire_living_armor_1", "粉碎", "攻击目标；目标免疫控制时追加伤害；眩晕目标；按自身最大生命追加伤害；命中带减益目标时降低速度。", "Advanced", "Active", "Damage", "SingleEnemy", 2.80, 0, 0, 0, "None", 100, "effect_stun_1,effect_spd_down_30", "icon_skill_sw_fire_living_armor_1", "fx_skill_sw_fire_living_armor_1", "true", "前3层奖励角色专项复刻", "SelfMaxHpDamage,ConditionalEffect,ControlImmuneBonusDamage", f"self_max_hp={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_unlock_level=3;control_immune_bonus=0.50;effect_unlock_effect_stun_1=2;effect_chance_level_effect_stun_1=2:50;effect_condition_effect_spd_down_30=TargetHasDebuff;effect_unlock_effect_spd_down_30=4"],
        ["skill_sw_fire_living_armor_2", "强力粉碎", "攻击目标，按自身最大生命追加伤害，并施加易伤。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 3, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_fire_living_armor_2", "fx_skill_sw_fire_living_armor_2", "true", "前3层奖励角色专项复刻", "SelfMaxHpDamage", f"self_max_hp={SELF_MAX_HP_DAMAGE_RATIO_3:g};self_max_hp_unlock_level=2;effect_unlock_effect_vulnerable_30=1"],
        ["skill_sw_fire_living_armor_3", "熔岩铠甲", "被动：开战时按自身最大生命提高生命上限，攻击时无视所有减伤效果。", "Advanced", "Passive", "PassiveLivingArmorLava", "Self", 0.00, 0, 0, 0, "None", 0, "", "icon_skill_sw_fire_living_armor_3", "fx_skill_sw_fire_living_armor_3", "true", "前3层奖励角色专项复刻", "IgnoreDamageReduction", "max_hp_to_hp_level1=0.10;max_hp_to_hp_level2=0.20;max_hp_to_hp_level3=0.30"],
        ["skill_sw_water_magical_archer_1", "魔法箭", "攻击目标；克制时降低防御，无克制关系时降低攻击，被克制时眩晕；目标每有1个减益时追加伤害。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "effect_vulnerable_30,effect_atk_down_30,effect_stun_1", "icon_skill_sw_water_magical_archer_1", "fx_skill_sw_water_magical_archer_1", "true", "前3层奖励角色专项复刻", "DebuffBonusDamage,ConditionalEffect", "debuff_bonus=0.15;effect_condition_effect_vulnerable_30=ElementAdvantage;effect_condition_effect_atk_down_30=ElementNeutral;effect_condition_effect_stun_1=ElementDisadvantage"],
        ["skill_sw_water_magical_archer_2", "楔形箭", "攻击全体敌人，75%概率降低速度。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 3, 0, "None", 100, "effect_spd_down_30@75", "icon_skill_sw_water_magical_archer_2", "fx_skill_sw_water_magical_archer_2", "true", "前3层奖励角色专项复刻", "", "effect_chance_level_effect_spd_down_30=1:55,2:75"],
        ["skill_sw_water_magical_archer_3", "水之箭", "连续攻击目标3次，每击有概率眩晕；目标无法行动时追加伤害。", "Advanced", "Active", "Damage", "SingleEnemy", 1.40, 0, 4, 0, "None", 100, "effect_stun_1@45", "icon_skill_sw_water_magical_archer_3", "fx_skill_sw_water_magical_archer_3", "true", "前3层奖励角色专项复刻", "MultiHitIndependent,TargetStunBonusDamage", "hits=3;target_stun_bonus=0.50;effect_chance_level_effect_stun_1=1:25,2:45"],
        ["skill_sw_howl_1", "轻咬", "攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 3.20, 0, 0, 0, "None", 100, "", "icon_skill_sw_howl_1", "fx_skill_sw_howl_1", "true", "魔灵低星复刻固定技能", "HealLowestHpAllyAfterDamage", "ally_heal_level1=0.14"],
        ["skill_sw_howl_2", "治愈叫声", "恢复最低血友方生命。", "Advanced", "Active", "Heal", "SingleAlly", 0.22, 0, 3, 0, "None", 100, "effect_cleanse_1", "icon_skill_sw_howl_2", "fx_skill_sw_howl_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_howl_3", "守护叫声", "全队恢复生命并获得减伤。", "Advanced", "Active", "Heal", "AllAlly", 0.16, 0, 4, 0, "None", 100, "effect_shield_wall_30", "icon_skill_sw_howl_3", "fx_skill_sw_howl_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_imp_1", "长枪突刺", "攻击目标，30%概率眩晕。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "effect_stun_1", "icon_skill_sw_imp_1", "fx_skill_sw_imp_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_imp_2", "穿刺", "攻击目标并降低防御，若目标带减益则伤害提高。", "Advanced", "Active", "Damage", "SingleEnemy", 4.60, 0, 3, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_imp_2", "fx_skill_sw_imp_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_imp_3", "突击姿态", "自身获得攻击增加。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_30,self:effect_gauge_up_30", "icon_skill_sw_imp_3", "fx_skill_sw_imp_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_maned_boar_1", "猛烈冲撞", "攻击目标，降低其攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_maned_boar_1", "fx_skill_sw_maned_boar_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_maned_boar_2", "厚鬃防御", "自身获得减伤并恢复生命。", "Advanced", "Active", "Heal", "Self", 0.22, 0, 3, 0, "None", 100, "effect_shield_wall_30", "icon_skill_sw_maned_boar_2", "fx_skill_sw_maned_boar_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_maned_boar_3", "野性突进", "攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 5.10, 0, 4, 0, "None", 100, "effect_gauge_down_50", "icon_skill_sw_maned_boar_3", "fx_skill_sw_maned_boar_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mischievous_bat_1", "身体冲撞", "用身体撞击目标，降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 3.60, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_mischievous_bat_1", "fx_skill_sw_mischievous_bat_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mischievous_bat_2", "超音波", "攻击全体敌人。", "Advanced", "Active", "Damage", "AllEnemy", 3.20, 0, 4, 0, "None", 100, "effect_gauge_down_30", "icon_skill_sw_mischievous_bat_2", "fx_skill_sw_mischievous_bat_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_mischievous_bat_3", "暗影飞行", "自身获得速度增加。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 3, 0, "None", 100, "effect_spd_up_30,self:effect_gauge_up_30", "icon_skill_sw_mischievous_bat_3", "fx_skill_sw_mischievous_bat_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_monster_flower_1", "吸血孢子", "攻击目标，并恢复造成伤害的一部分生命。", "Advanced", "Active", "Damage", "SingleEnemy", 3.50, 0, 0, 0, "None", 100, "self:effect_regen_10", "icon_skill_sw_monster_flower_1", "fx_skill_sw_monster_flower_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_monster_flower_2", "藤蔓抽击", "攻击目标并降低速度。", "Advanced", "Active", "Damage", "SingleEnemy", 4.20, 0, 3, 0, "None", 100, "effect_spd_down_30,effect_gauge_down_20", "icon_skill_sw_monster_flower_2", "fx_skill_sw_monster_flower_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_monster_flower_3", "花粉爆发", "攻击全体敌人并附加中毒。", "Advanced", "Active", "Damage", "AllEnemy", 2.60, 0, 4, 0, "None", 100, "effect_poison_10", "icon_skill_sw_monster_flower_3", "fx_skill_sw_monster_flower_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_salamander_1", "火舌", "攻击目标，附加中毒。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 0, 0, 0, "None", 100, "effect_poison_10", "icon_skill_sw_salamander_1", "fx_skill_sw_salamander_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_salamander_2", "岩鳞守护", "自身获得减伤。", "Advanced", "Active", "Buff", "Self", 0.00, 0, 3, 0, "None", 100, "effect_shield_wall_30,effect_cleanse_1", "icon_skill_sw_salamander_2", "fx_skill_sw_salamander_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_salamander_3", "元素吐息", "攻击全体敌人，降低攻击和防御。", "Advanced", "Active", "Damage", "AllEnemy", 2.45, 0, 4, 0, "None", 100, "effect_atk_down_30,effect_vulnerable_30", "icon_skill_sw_salamander_3", "fx_skill_sw_salamander_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_skull_soldier_1", "劈空斩", "用钝刃攻击目标，50%概率降低攻击。", "Advanced", "Active", "Damage", "SingleEnemy", 3.80, 0, 0, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_skull_soldier_1", "fx_skill_sw_skull_soldier_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_skull_soldier_2", "旋转斩", "旋转攻击全体敌人，并施加禁疗。", "Advanced", "Active", "Damage", "AllEnemy", 2.40, 0, 4, 0, "None", 100, "effect_heal_block_1", "icon_skill_sw_skull_soldier_2", "fx_skill_sw_skull_soldier_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_skull_soldier_3", "亡者意志", "被动：攻击带减益目标时伤害提高。", "Advanced", "Passive", "PassiveElementMastery", "Self", 0.12, 0, 0, 0, "None", 0, "", "icon_skill_sw_skull_soldier_3", "fx_skill_sw_skull_soldier_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_surprise_box_1", "惊吓盒子", "攻击目标，随机附加眩晕或减速。", "Advanced", "Active", "Damage", "SingleEnemy", 3.40, 0, 0, 0, "None", 100, "effect_stun_1,effect_spd_down_30", "icon_skill_sw_surprise_box_1", "fx_skill_sw_surprise_box_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_surprise_box_2", "爆裂礼物", "攻击全体敌人，降低攻击。", "Advanced", "Active", "Damage", "AllEnemy", 2.20, 0, 3, 0, "None", 100, "effect_atk_down_30", "icon_skill_sw_surprise_box_2", "fx_skill_sw_surprise_box_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_surprise_box_3", "诡计机关", "阻止全体敌人获得强化。", "Advanced", "Active", "Debuff", "AllEnemy", 0.00, 0, 4, 0, "None", 100, "effect_buff_block_2,effect_gauge_down_30", "icon_skill_sw_surprise_box_3", "fx_skill_sw_surprise_box_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_viking_1", "斧击", "攻击目标，降低防御。", "Advanced", "Active", "Damage", "SingleEnemy", 3.70, 0, 0, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_viking_1", "fx_skill_sw_viking_1", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_viking_2", "掠夺号令", "攻击目标并驱散1个增益。", "Advanced", "Active", "Damage", "SingleEnemy", 4.70, 0, 3, 0, "None", 100, "effect_dispel_buff_1", "icon_skill_sw_viking_2", "fx_skill_sw_viking_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_viking_3", "战吼", "全队获得攻击增加和速度增加。", "Advanced", "Active", "Buff", "AllAlly", 0.00, 0, 4, 0, "None", 100, "effect_atk_up_30,effect_spd_up_30", "icon_skill_sw_viking_3", "fx_skill_sw_viking_3", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_warbear_1", "重击", "攻击目标，按自身最大生命追加伤害，恢复造成伤害的生命。", "Advanced", "Active", "Damage", "SingleEnemy", 2.40, 0, 0, 0, "None", 100, "effect_gauge_down_25@85", "icon_skill_sw_warbear_1", "fx_skill_sw_warbear_1", "true", "魔灵低星复刻固定技能", "SelfMaxHpDamage,LifestealDamage", "self_max_hp_level1=0.05625;self_max_hp_level4=0.08;lifesteal_level1=0.30;lifesteal_level3=0.45;effect_chance_level_effect_gauge_down_25=1:42,2:85"],
        ["skill_sw_warbear_2", "咆哮", "挑衅目标并恢复自身生命。", "Advanced", "Active", "Debuff", "SingleEnemy", 0.00, 0, 3, 0, "None", 100, "effect_skill_block_1,self:effect_regen_10", "icon_skill_sw_warbear_2", "fx_skill_sw_warbear_2", "true", "魔灵低星复刻固定技能"],
        ["skill_sw_warbear_3", "会心一击", "按自身已损失生命提高伤害攻击目标。", "Advanced", "Active", "Damage", "SingleEnemy", 5.20, 0, 4, 0, "None", 100, "effect_vulnerable_30", "icon_skill_sw_warbear_3", "fx_skill_sw_warbear_3", "true", "魔灵低星复刻固定技能"],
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
                return "effect_vulnerable_30"
            if profession == "Defense":
                return "effect_atk_down_30"
            return "effect_gauge_down_15"
        if slot == 2:
            if profession == "Attack":
                return "effect_spd_down_30,effect_gauge_down_20"
            if profession == "Defense":
                return "effect_skill_block_1,self:effect_shield_wall_30"
            return "effect_cleanse_1,effect_gauge_up_20"
        element_effects = {
            "Water": "effect_spd_down_30,effect_stun_1",
            "Fire": "effect_poison_10,effect_atk_down_30",
            "Wind": "effect_gauge_down_30,effect_spd_down_30",
            "Light": "effect_immunity_2,effect_atk_up_30",
            "Dark": "effect_buff_block_2,effect_vulnerable_30",
        }
        if profession == "Support":
            return "effect_cleanse_1,effect_immunity_2"
        if profession == "Defense":
            return "effect_shield_wall_30,effect_atk_down_30"
        return element_effects.get(element, "effect_vulnerable_30")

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
                name = build_auto_skill_name(family_zh, index, skill_type, labels)
                desc = build_auto_skill_desc(skill_type, target_type, power, cooldown, labels)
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
                "effect_atk_down_30", "effect_spd_down_30", "effect_vulnerable_30", "effect_poison_10",
                "effect_gauge_down_10", "effect_gauge_down_15", "effect_gauge_down_20", "effect_gauge_down_25",
                "effect_gauge_down_30", "effect_gauge_down_50", "effect_gauge_down_75",
            } for token in effect_ids)
            has_ally_effect = any(token.startswith("self:") or token.split(":", 1)[-1].split("@", 1)[0] in {
                "effect_atk_up_30", "effect_spd_up_30", "effect_shield_wall_30", "effect_shield_wall_3",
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

            if skill_category == "Active":
                effect_ids, labels = normalize_effect_tokens_for_skill(effect_ids, skill_type, target_type)

            name = original_skill_display_name(skill_record, build_auto_skill_name(family_zh, index, skill_type, labels))
            desc = build_auto_skill_desc(skill_type, target_type, power, cooldown, labels)
            mechanics, mechanic_params = infer_mechanics_from_original(skill_record)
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
        mechanics = row[18] if len(row) > 18 else ""
        mechanic_params = row[19] if len(row) > 19 else ""
        power_level1, power_level2_mid, power_level3, power_level4 = calculate_skill_ev_power_levels(
            row[0],
            skill_type,
            row[6],
            power_source,
            row[13],
            mechanics,
            mechanic_params,
        )
        row[7] = power_level4
        if power_source == "Effect":
            row[7] = original_power
            power_level1 = power_level2_mid = power_level3 = power_level4 = original_power
        cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2 = build_cooldown_level_values(row[0], row[4], row[9])

        upper = row[0].upper()
        override = MANUAL_IMPORTED_SKILL_OVERRIDES.get(row[0], {})
        if override:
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
            params["self_max_hp_level3"] = "0.06"
            params["self_max_hp_unlock_level"] = "1"
            params["assist_hits_unlock_level"] = "2"
            params["atk_down_chance"] = "0.70"
            params["atk_down_unlock_level"] = "4"
            power_level1 = power_level2_mid = power_level3 = power_level4 = 0.82
        elif row[5] == "PassiveSwWindVagabondGale":
            mechanics = "SelfMaxHpDamage"
            params["assist_power"] = "0.88"
            params.pop("self_max_hp", None)
            params["self_max_hp_level1"] = f"{SELF_MAX_HP_DAMAGE_RATIO_4:g}"
            params["self_max_hp_level4"] = "0.12"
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
        if row[0] == "skill_sw_water_magical_archer_1":
            params["debuff_bonus"] = "0.15"
        params = apply_global_skill_level_decomposition(
            row[0],
            row[4],
            row[5],
            row[13],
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
        row[7] = power_level4
        mechanic_params = format_mechanic_params(params)
        text_rows.append([f"TXT_{upper}_DESC", desc, "", "技能描述"])
        acquire_type = "Exclusive" if comment == "出生必带技能" else "BossOnly" if comment == "首领机制技能" else "Common"
        tags = infer_skill_tags(row)
        exclusive_group = infer_exclusive_group(row[0])
        sheets["Skill"].append([row[0], f"TXT_{upper}_NAME", f"TXT_{upper}_DESC", *row[3:17], tags, exclusive_group, acquire_type, power_source, power_level1, power_level2_mid, power_level3, power_level4, cooldown_level1, cooldown_level2_mid, cooldown_level3, cooldown_level2, mechanics, mechanic_params, comment])

    skill_rows_by_id = {row[0]: row for row in sheets["Skill"][1:]}

    inscription_book_families = [
        ("fatal", "猛攻", "Attack", "AtkPercent", "AtkPercent,CritRate,CritDamage,Accuracy", "造成伤害提高"),
        ("blade", "刀刃", "Attack", "CritRate", "AtkPercent,CritDamage,Accuracy", "暴击能力提高"),
        ("vampire", "吸血", "Attack", "AtkPercent", "AtkPercent,CritRate,CritDamage", "造成伤害时恢复生命"),
        ("energy", "守护", "Defense", "HpPercent", "HpPercent,Resistance,CritDamage", "受到伤害降低"),
        ("endure", "忍耐", "Defense", "Resistance", "HpPercent,Resistance", "抵抗成功时获得护盾"),
        ("revenge", "反击", "Defense", "HpPercent", "HpPercent,Resistance,AtkPercent", "受到伤害后概率反击"),
        ("swift", "迅速", "Support", "SpdFlat", "SpdFlat,Accuracy,HpPercent", "速度提高"),
        ("focus", "集中", "Support", "Accuracy", "Accuracy,SpdFlat,HpPercent", "施加减益成功时恢复生命"),
        ("despair", "绝望", "Support", "Accuracy", "Accuracy,SpdFlat,AtkPercent", "攻击时概率附加眩晕"),
    ]
    inscription_book_tiers = [
        ("basic", "初级", "blue", 100, 0),
        ("middle", "中级", "purple", 500, 1),
        ("advanced", "高级", "orange", 2000, 2),
    ]
    resonance_values = {
        "fatal": ("FinalDamageDealtPercent", 0.05, "FinalDamageDealtPercent", 0.10),
        "blade": ("CritRate", 0.05, "CritDamage", 0.15),
        "vampire": ("LifestealPercent", 0.08, "LifestealPercent", 0.16),
        "energy": ("FinalDamageTakenPercent", -0.04, "FinalDamageTakenPercent", -0.08),
        "endure": ("Resistance", 0.08, "ResistShield", 0.08),
        "revenge": ("CounterChance", 0.10, "CounterChance", 0.18),
        "swift": ("SpdFlat", 5, "OpeningActionGauge", 0.10),
        "focus": ("Accuracy", 0.08, "DebuffSuccessHeal", 0.05),
        "despair": ("StunChance", 0.08, "StunChance", 0.12),
    }
    for family_id, family_name, inscription_type, main_stat, sub_pool, desc in inscription_book_families:
        resonance_id = f"resonance_{family_id}"
        effect3, value3, effect6, value6 = resonance_values[family_id]
        resonance_text_id = f"TXT_RESONANCE_{family_id.upper()}_NAME"
        resonance_desc_id = f"TXT_RESONANCE_{family_id.upper()}_DESC"
        text_rows.append([resonance_text_id, f"{family_name}共鸣", "", "印记共鸣名称"])
        text_rows.append([resonance_desc_id, desc, "", "印记共鸣描述"])
        sheets["InscriptionResonance"].append([resonance_id, inscription_type, resonance_text_id, resonance_desc_id, effect3, value3, effect6, value6, "true", "印记共鸣"])
        for tier_id, tier_name, quality_id, sell_gold, index in inscription_book_tiers:
            book_id = f"book_{family_id}_{tier_id}"
            upper = book_id.upper()
            main_min, main_max = (2, 10) if main_stat == "SpdFlat" else (0.021, 0.10)
            sub_count = index
            text_rows.append([f"TXT_{upper}_NAME", f"{tier_name}{family_name}印记", "", "印记书名称"])
            text_rows.append([f"TXT_{upper}_DESC", f"铭刻后获得{family_name}印记，主词条固定，副词条在同类池中随机。", "", "印记书描述"])
            sheets["InscriptionBook"].append([
                book_id, family_id, tier_id, inscription_type, resonance_id, f"TXT_{upper}_NAME", f"TXT_{upper}_DESC", quality_id,
                main_stat, main_min, main_max, sub_pool, sub_count, sell_gold, f"icon_{book_id}", "true", "印记书道具",
            ])
    skill_category_by_id = {row[0]: row[4] for row in skills}

    def reorder_fixed_skill_slots(skill_list):
        return skill_list

    characters = []
    monster_characters = []
    all_characters = characters
    IDX_ID = 0
    IDX_IS_MONSTER = 4
    IDX_PROFESSION = 6
    IDX_ELEMENT = 7
    IDX_QUALITY = 8
    IDX_DEFAULT_ROW = 10
    IDX_ENABLED = 25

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
        return quality_id == "R" or character_release_order_id(model_id, is_monster) <= FIRST_RELEASE_ORDER_MAX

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

    def original_level_one_shape_stats_for_model(model_id, is_monster, base_hp, base_atk, base_spd):
        if is_monster:
            return base_hp, base_atk, base_spd
        family = character_family_key(model_id)
        element = character_element_key(model_id)
        manual_model = sw_character_by_family_element.get((family, element))
        if manual_model and manual_model[0] in sw_original_stats:
            original_base_hp, original_base_atk, original_base_spd, *_ = sw_original_stats[manual_model[0]]
            return original_base_hp, original_base_atk, original_base_spd
        monster = swarfarm_monster_by_family_element.get((family, element))
        if monster:
            return (
                monster.get("base_hp") or base_hp,
                monster.get("base_attack") or base_atk,
                monster.get("speed") or base_spd,
            )
        return base_hp, base_atk, base_spd

    used_player_aptitudes_by_profession = {}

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
        skill_roll_chances,
        weight,
        hp_max,
        atk_max,
        spd_max,
        comment,
        base_hp=None,
        base_atk=None,
        base_spd=None,
        crit_rate=15,
        accuracy=0,
        resistance=15):
        template_skills = reorder_fixed_skill_slots(template_skills)
        guaranteed_skills = reorder_fixed_skill_slots(guaranteed_skills)
        quality_id = infer_birth_quality(char_id, is_monster, element)
        stat_quality_id = SPECIAL_CHARACTER_STAT_QUALITY_OVERRIDES.get(char_id, quality_id)
        display_quality_id = SPECIAL_CHARACTER_QUALITY_OVERRIDES.get(char_id, quality_id)
        base_hp = hp_max if base_hp is None else base_hp
        base_atk = atk_max if base_atk is None else base_atk
        base_spd = spd_max if base_spd is None else base_spd

        original_base_hp, original_base_atk, original_base_spd = original_level_one_shape_stats_for_model(
            char_id,
            is_monster,
            base_hp,
            base_atk,
            base_spd)
        base_spd = max(1, round(original_base_spd))
        spd_max = base_spd
        base_hp, base_atk = apply_original_level_one_shape_to_standard_points(
            original_base_hp,
            original_base_atk,
            base_spd,
            profession,
            stat_quality_id,
            original_level_one_medians_by_profession_quality)
        hp_max, atk_max = derive_level_99_hp_atk_from_level_one(base_hp, base_atk, stat_quality_id)
        base_hp, base_atk, hp_max, atk_max = apply_player_quality_stat_value_multiplier(
            base_hp,
            base_atk,
            hp_max,
            atk_max,
            stat_quality_id)
        enabled = is_first_release_available(char_id, is_monster, stat_quality_id)
        if char_id in DISABLED_INCOMPLETE_PLAYER_CHARACTER_IDS:
            enabled = False
        if not is_monster:
            used_keys = used_player_aptitudes_by_profession.setdefault(profession, set())
            step = 0
            while (hp_max, atk_max, spd_max) in used_keys:
                step += 1
                hp_max += 1
            used_keys.add((hp_max, atk_max, spd_max))
        crit_rate = int(crit_rate if crit_rate is not None else 15)
        crit_damage = 130
        accuracy = int(accuracy if accuracy is not None else 0)
        resistance = int(resistance if resistance is not None else 15)
        sheets["CharacterInitRange"].append([f"init_{char_id}", base_hp, base_hp, base_atk, base_atk, base_spd, base_spd, crit_rate, crit_rate, crit_damage, crit_damage, accuracy, accuracy, resistance, resistance, "1级基础属性"])
        sheets["CharacterAptitudeRange"].append([f"apt_{char_id}", round(hp_max * 0.6), hp_max, round(atk_max * 0.6), atk_max, round(spd_max * 0.6), spd_max, crit_rate, crit_rate, crit_damage, crit_damage, accuracy, accuracy, resistance, resistance, "满级目标属性"])
        codex_max_hp = max(1, round_away_from_zero(hp_max))
        codex_max_atk = max(1, round_away_from_zero(atk_max))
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
            skill_roll_chances,
            weight,
            f"init_{char_id}",
            f"apt_{char_id}",
            CODEX_DISPLAY_LEVEL,
            CODEX_DISPLAY_SKILL_LEVEL,
            codex_max_hp,
            codex_max_atk,
            codex_max_spd,
            battle_shadow_anchor_y(char_id),
            character_release_order_id(char_id, is_monster),
            "true" if is_collab_family(char_id, is_monster) else "false",
            "true" if enabled else "false",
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
            base_hp = calculate_player_level_one_stat(original_hp_max)
            base_atk = calculate_player_level_one_stat(original_atk_max)
            base_spd = original_spd_max
            hp_max = original_hp_max
            atk_max = original_atk_max
            spd_max = original_spd_max
            role = "Tank" if profession == "Defense" else ("Damage" if profession == "Attack" else "Support")
            default_row = "Front" if profession == "Defense" else "Back"
            weight = "weight_tank" if profession == "Defense" else ("weight_damage" if profession == "Attack" else "weight_support")
            variant_id = make_element_variant_id(char_id, element_key)
            if (auto_family_key, model_element) in complete_auto_skill_keys:
                skill_base_id = f"skill_sw_auto_{element_key}_{auto_family_key}"
                template_skills = f"{skill_base_id}_1,{skill_base_id}_2,{skill_base_id}_3"
            template_skills = SPECIAL_PLAYER_TEMPLATE_SKILLS.get(variant_id, template_skills)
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
                "100,100,100",
                weight,
                hp_max,
                atk_max,
                spd_max,
                f"魔灵复刻五属性固定三常规技能：{comment}",
                base_hp,
                base_atk,
                base_spd))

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
                hp_max = (monster.get("max_lvl_hp") or monster.get("base_hp") or 1) + original_id % 97
                atk_max = (monster.get("max_lvl_attack") or monster.get("base_attack") or 1) + original_id % 29
                spd_max = (monster.get("speed") or 100) + original_id % 7
                base_hp = calculate_player_level_one_stat(hp_max)
                base_atk = calculate_player_level_one_stat(atk_max)
                base_spd = spd_max
                skill_base_id = f"skill_sw_auto_{element_key}_{family_key}"
                template_skills = reorder_fixed_skill_slots(f"{skill_base_id}_1,{skill_base_id}_2,{skill_base_id}_3")
                if special_template_skills:
                    template_skills = special_template_skills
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
                    "100,100,100",
                    weight,
                    hp_max,
                    atk_max,
                    spd_max,
                    f"魔灵自动导入：family_id={family.get('family_id')}，最终形态={final_monster.get('id') or original_id}，技能={original_skill_ids or '未知'}",
                    base_hp,
                    base_atk,
                    base_spd,
                    monster.get("crit_rate", 15),
                    monster.get("accuracy", 0),
                    monster.get("resistance", 15)))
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
        base_hp = calculate_player_level_one_stat(hp_max)
        base_atk = calculate_player_level_one_stat(atk_max)
        base_spd = spd_max
        role = "Tank" if profession == "Defense" else ("Damage" if profession == "Attack" else "Support")
        default_row = "Front" if profession == "Defense" else "Back"
        weight = "weight_tank" if profession == "Defense" else ("weight_damage" if profession == "Attack" else "weight_support")
        name_id = f"TXT_{monster_id.upper()}_NAME"
        desc_id = f"TXT_{monster_id.upper()}_DESC"
        template_skills = make_fixed_sw_monster_skills(template_skills)
        guaranteed_skills = template_skills
        skill_roll_chances = "100,100,100"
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
            skill_roll_chances,
            weight,
            hp_max,
            atk_max,
            spd_max,
            comment,
            base_hp,
            base_atk,
            base_spd))

    characters = sw_character_rows + scenario_monster_rows
    monster_characters = [
        character for character in characters
        if character[IDX_IS_MONSTER] == "true" and character[IDX_ENABLED] == "true" and character[IDX_ELEMENT] in ("Water", "Fire", "Wind")
    ]
    normal_enemy_characters = [
        character for character in characters
        if character[IDX_IS_MONSTER] == "false" and character[IDX_ENABLED] == "true" and character[IDX_ELEMENT] in ("Water", "Fire", "Wind")
    ]
    boss_characters = [
        character for character in characters
        if character[IDX_IS_MONSTER] == "false" and character[IDX_ENABLED] == "true" and character[IDX_ELEMENT] in ("Light", "Dark")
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
                match = re.search(r"_level([2-4])$", str(key))
                if match:
                    level = int(match.group(1))
                    if level <= max_level:
                        result.add(level)

            cooldowns = [row_float(row[index]) for index in range(25, 29)]
            for index in range(1, min(max_level, len(cooldowns))):
                if cooldowns[index - 1] > cooldowns[index]:
                    result.add(index + 1)
            return result

        def row_has_level_change(row, params, level):
            powers = [row_float(row[index]) for index in range(21, 25)]
            cooldowns = [row_float(row[index]) for index in range(25, 29)]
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

            effect_id = effect_ids[0]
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

            powers = [row_float(row[index]) for index in range(21, 25)]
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

        for skill_id, professions in owner_professions.items():
            row = skill_rows[skill_id]
            skill_type = row[5]
            skill_category = row[4]
            mechanics = str(row[29] or "")
            params = parse_mechanic_params(row[30])

            if skill_category == "Active" and int(row[9] or 0) > 0:
                final_cooldown = int(row[9] or 0)
                row[25] = final_cooldown + 2
                row[26] = final_cooldown + 1
                row[27] = final_cooldown + 1
                row[28] = final_cooldown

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
                row[21] = row[22] = row[23] = row[24]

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
                row[29] = mechanics
            for level in range(2, skill_display_max_level(skill_id) + 1):
                if not row_has_level_change(row, params, level):
                    ensure_effect_chance_growth(row, params, level)
            ensure_r_sr_ssr_skill_levels_change(row, params)
            row[30] = format_mechanic_params(params)

    normalize_r_sr_skill_decomposition()
    verdehile_skill = skill_rows_by_id.get("skill_sw_verdehile_3")
    if verdehile_skill:
        verdehile_skill[7] = 0.20
        verdehile_skill[21] = 0.12
        verdehile_skill[22] = 0.15
        verdehile_skill[23] = 0.18
        verdehile_skill[24] = 0.20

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

    total_exp = 0
    for level in range(1, 100):
        exp_to_next = 0 if level == 99 else 10 * level * min(level, 10)
        sheets["CharacterExp"].append([level, exp_to_next, total_exp, "满级" if level == 99 else "升级金币"])
        total_exp += exp_to_next

    qualities = [("blue", "初级", "#4BA3FF", 1, 100), ("purple", "中级", "#B26DFF", 2, 500), ("orange", "高级", "#FF9F2E", 3, 2000)]
    for i, (quality_id, name, color, resonance_point, gold) in enumerate(qualities, start=1):
        text_id = f"TXT_inscription_book_QUALITY_{quality_id.upper()}_NAME"
        text_rows.append([text_id, name, "", "印记书品质"])
        sheets["InscriptionBookQuality"].append([quality_id, text_id, color, resonance_point, gold, i, "印记书品质"])

    core_enemy_elements = ["Water", "Fire", "Wind"]
    profession_order = ["Defense", "Attack", "Support"]

    def monsters_by(element, profession):
        return [
            character for character in monster_characters
            if character[IDX_ELEMENT] == element and character[IDX_PROFESSION] == profession
        ]

    def stage_enemy_pool(stage):
        pool = []
        for element in core_enemy_elements:
            for profession in profession_order:
                pool.extend([
                    character for character in normal_enemy_characters
                    if character[IDX_ELEMENT] == element and character[IDX_PROFESSION] == profession
                ])
                pool.extend(monsters_by(element, profession))
        return pool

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
    for stage_index in range(99):
        element, _, boss_model_id = formation_elements[stage_index % len(formation_elements)]
        stage_boss_plan.append(("复刻首领", element, boss_model_id, [], [], []))
    stage_boss_plan = stage_boss_plan[:99]

    def tower_substage_count(stage):
        if stage <= 2:
            return 2
        if stage <= 4:
            return 3
        if stage <= 9:
            return 4
        return 5

    def tower_substage_type(stage, index):
        count = tower_substage_count(stage)
        if index == count:
            return "Boss"
        if (5 <= stage <= 9 and index == 2) or (stage >= 10 and index == 3):
            return "Elite"
        return "Monster"

    def tower_substage_level(stage, index):
        if stage <= 1:
            return 1
        if stage == 2:
            return 1 if index == 1 else 2
        if stage <= 4:
            return stage - 2 if index == 1 else stage - 1 if index == 2 else stage
        if stage <= 9:
            if index == 1:
                return stage - 3
            if index == 2:
                return stage - 1
            return stage - 2 if index == 3 else stage
        if index == 1:
            return stage - 4
        if index == 2:
            return stage - 3
        if index == 3:
            return stage - 1
        return stage - 2 if index == 4 else stage

    def continuity_multipliers(total_substages, substage, mode):
        tower_patterns = {
            2: [(0.82, 0.72), (0.92, 0.80)],
            3: [(0.78, 0.68), (0.86, 0.75), (0.92, 0.80)],
            4: [(0.74, 0.64), (0.80, 0.70), (0.86, 0.75), (0.92, 0.80)],
            5: [(0.72, 0.62), (0.78, 0.68), (0.86, 0.75), (0.82, 0.72), (0.92, 0.80)],
        }
        dungeon_patterns = {
            5: [(0.78, 0.68), (0.82, 0.72), (0.90, 0.80), (0.86, 0.76), (1.00, 0.88)],
        }
        patterns = dungeon_patterns if mode == "Dungeon" else tower_patterns
        pattern = patterns.get(total_substages) or tower_patterns.get(total_substages) or tower_patterns[5]
        return pattern[max(0, min(substage - 1, len(pattern) - 1))]

    def encounter_unit_count(encounter_type):
        return 5 if encounter_type == "Monster" else 3

    def encounter_identity_power_multiplier(encounter_type):
        if encounter_type == "Elite":
            return 2.0 * 1.5 + 2.0
        if encounter_type == "Boss":
            return 2.5 * 1.75 + 2.0
        return 5.0

    def tower_encounter_pressure_multiplier(stage, encounter_type, enemy_level):
        expected_team_power = max(
            expected_player_team_power(stage),
            expected_player_team_power_for_enemy_level(enemy_level))
        target_power = expected_team_power * tower_target_ratio(stage, encounter_type)
        enemy_unit_power = QUALITY_BASE_RATING_TARGETS["R"] * level_base_power_multiplier(enemy_level) * (
            1 + skill_rating_multiplier_for_level(enemy_level)
        )
        baseline_power = enemy_unit_power * encounter_identity_power_multiplier(encounter_type)
        return math.sqrt(target_power / max(1, baseline_power))

    def tower_substage_power_multipliers(stage, substage, encounter_type, enemy_level):
        base_hp, base_atk = continuity_multipliers(tower_substage_count(stage), substage, "Tower")
        pressure = tower_encounter_pressure_multiplier(stage, encounter_type, enemy_level)
        gate = overlevel_gate_multiplier(enemy_level)
        return round(base_hp * pressure * gate, 4), round(base_atk * pressure * gate, 4)

    for stage in range(1, 100):
        text_rows.append([f"TXT_STAGE_{stage}_NAME", f"第{stage}层", f"Stage {stage}", "塔层名称"])
        gold_min = stage * 10
        gold_max = stage * 10
        difficulty_label, formation_label, boss_model_id, middle_ids, middle_labels, boss_skill_ids = stage_boss_plan[stage - 1]
        round_limit = 18 if stage <= 15 else 22 if stage <= 45 else 26
        substage_count = tower_substage_count(stage)
        expected_team_power = expected_player_team_power(stage)
        skill_levels = expected_skill_levels_for_level(stage)
        monster_ratio = tower_target_ratio(stage, "Monster")
        elite_ratio = tower_target_ratio(stage, "Elite")
        boss_ratio = tower_target_ratio(stage, "Boss")
        sheets["TowerPowerTarget"].append([
            stage,
            min(99, stage),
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
            "敌人强度按玩家预期成长反推",
        ])
        sheets["TowerStage"].append([stage, f"TXT_STAGE_{stage}_NAME", substage_count, f"pool_stage_{stage}", f"boss_stage_{stage}", 0, 0, gold_min, gold_max, 0, 0, f"drop_monster_stage_{stage}", f"drop_boss_stage_{stage}", round_limit, f"{formation_label} {difficulty_label}"])
        for character in stage_enemy_pool(stage):
            pool_comment = "三系己方角色小怪池候选" if character[IDX_IS_MONSTER] == "false" else "三系专用小怪池候选"
            sheets["TowerEnemyPool"].append([f"pool_stage_{stage}", character[IDX_ID], stage, stage, tower_enemy_pool_weight(character, stage), 1, 5, character[IDX_DEFAULT_ROW], pool_comment])
        sheets["BossGroup"].append([f"boss_stage_{stage}", 1, boss_model_id, stage, "Back", 2, 1.0, "", f"光暗复刻角色首领 {formation_label} {difficulty_label}"])
        for substage in range(1, substage_count + 1):
            encounter_type = tower_substage_type(stage, substage)
            level = tower_substage_level(stage, substage)
            drop_table_id = f"drop_{encounter_type.lower()}_stage_{stage}_sub_{substage}"
            hp_mult, atk_mult = tower_substage_power_multipliers(stage, substage, encounter_type, level)
            sheets["TowerSubStage"].append([stage, substage, encounter_type, level, hp_mult, atk_mult, drop_table_id, "连续小关配置"])

    for level in range(1, 100):
        sheets["EnemyLevelStatMultiplier"].append([
            level,
            1.0,
            1.0,
            "敌方不使用额外等级修正，等级强度只来自角色属性成长",
        ])

    sheets["TowerBossCharacterReward"].extend([
        [1, "char_sw_water_howl", "第3人：水 R 辅助霍尔，补齐治疗辅助"],
        [2, "char_sw_fire_warbear", "第4人：火 R 防御战熊，补齐第二前排"],
        [3, "char_sw_water_viking", "第5人：水 R 攻击维京，补齐后排输出"],
    ])

    dungeon_texts = {
        "dungeon_ancient_rock_throne": "古岩王座",
        "dungeon_crimson_abyss": "赤焰深渊",
        "dungeon_soul_sanctum": "冥魂圣所",
        "dungeon_element_tower": "属性塔",
        "dungeon_element_water_tower": "水之塔",
        "dungeon_element_fire_tower": "火之塔",
        "dungeon_element_wind_tower": "风之塔",
    }
    for dungeon_id, name in dungeon_texts.items():
        text_rows.append([f"TXT_{dungeon_id.upper()}_NAME", name, "", "副本名称"])

    dungeon_defs = [
        ("dungeon_ancient_rock_throne", "Inscription", 10, 11, "team_dungeon_rock", "dungeon_bg_ancient_rock_throne", "boss_ancient_rock_king", "", "Repeat", "古岩王座，产出猛攻/守护/迅速"),
        ("dungeon_crimson_abyss", "Inscription", 30, 11, "team_dungeon_crimson", "dungeon_bg_crimson_abyss", "boss_crimson_tyrant", "", "Repeat", "赤焰深渊，产出刀刃/忍耐/集中"),
        ("dungeon_soul_sanctum", "Inscription", 50, 11, "team_dungeon_soul", "dungeon_bg_soul_sanctum", "boss_soul_judicator", "", "Repeat", "冥魂圣所，产出吸血/反击/绝望"),
        ("dungeon_element_tower", "ElementHub", 20, 0, "", "dungeon_bg_element_tower", "", "", "Hub", "属性塔入口"),
        ("dungeon_element_water_tower", "ElementTower", 20, 99, "team_tower_water", "dungeon_bg_element_tower", "", "RequireWind3;EnemyWater3PlusWindLightDark2", "Progress", "水之塔"),
        ("dungeon_element_fire_tower", "ElementTower", 20, 99, "team_tower_fire", "dungeon_bg_element_tower", "", "RequireWater3;EnemyFire3PlusWaterLightDark2", "Progress", "火之塔"),
        ("dungeon_element_wind_tower", "ElementTower", 20, 99, "team_tower_wind", "dungeon_bg_element_tower", "", "RequireFire3;EnemyWind3PlusFireLightDark2", "Progress", "风之塔"),
    ]
    for dungeon_id, dungeon_type, unlock_level, max_stage, team_id, background_id, boss_sprite_id, element_rule, reward_mode, comment in dungeon_defs:
        sheets["DungeonDefinition"].append([
            dungeon_id,
            f"TXT_{dungeon_id.upper()}_NAME",
            dungeon_type,
            unlock_level,
            max_stage,
            team_id,
            background_id,
            boss_sprite_id,
            element_rule,
            reward_mode,
            comment,
        ])

    dungeon_stage_levels = [5, 15, 25, 35, 45, 55, 65, 75, 85, 95, 99]
    dungeon_quality_chances = [
        (1000, 0, 0),
        (950, 50, 0),
        (900, 100, 0),
        (800, 200, 0),
        (700, 280, 20),
        (600, 360, 40),
        (500, 440, 60),
        (400, 500, 100),
        (300, 560, 140),
        (200, 640, 160),
        (100, 700, 200),
    ]
    dungeon_book_families = {
        "dungeon_ancient_rock_throne": ["fatal", "energy", "swift"],
        "dungeon_crimson_abyss": ["blade", "endure", "focus"],
        "dungeon_soul_sanctum": ["vampire", "revenge", "despair"],
    }
    dungeon_group_templates = {
        "dungeon_ancient_rock_throne": {
            "Monster": ["monster_sw_scenario_wind_defense_forest_keeper", "monster_sw_scenario_wind_attack_monster_flower", "monster_sw_scenario_wind_support_mushroom", "monster_sw_scenario_light_defense_low_elemental", "monster_sw_scenario_dark_support_mimick"],
            "Elite": ["char_sw_wind_warbear", "monster_sw_scenario_wind_defense_forest_keeper", "monster_sw_scenario_wind_attack_monster_flower"],
            "Boss": ["char_sw_light_warbear", "monster_sw_scenario_light_defense_low_elemental", "monster_sw_scenario_dark_support_mimick"],
        },
        "dungeon_crimson_abyss": {
            "Monster": ["monster_sw_scenario_fire_defense_sandman", "monster_sw_scenario_fire_attack_battle_scorpion", "monster_sw_scenario_fire_support_mischievous_bat", "monster_sw_scenario_light_support_ghost", "monster_sw_scenario_dark_attack_skull_soldier"],
            "Elite": ["char_sw_fire_imp", "monster_sw_scenario_fire_defense_sandman", "monster_sw_scenario_fire_attack_battle_scorpion"],
            "Boss": ["char_sw_fire_yeti", "monster_sw_scenario_fire_support_mischievous_bat", "monster_sw_scenario_dark_attack_skull_soldier"],
        },
        "dungeon_soul_sanctum": {
            "Monster": ["monster_sw_scenario_dark_attack_skull_soldier", "monster_sw_scenario_dark_support_mimick", "monster_sw_scenario_light_support_ghost", "monster_sw_scenario_wind_support_mushroom", "monster_sw_scenario_water_support_mimick"],
            "Elite": ["char_sw_dark_imp", "monster_sw_scenario_dark_attack_skull_soldier", "monster_sw_scenario_dark_support_mimick"],
            "Boss": ["char_sw_dark_vagabond", "monster_sw_scenario_dark_attack_skull_soldier", "monster_sw_scenario_light_support_ghost"],
        },
    }

    def dungeon_stamina_cost(stage_index):
        if stage_index <= 3:
            return 5
        if stage_index <= 6:
            return 6
        if stage_index <= 9:
            return 7
        return 8

    def five_substage_level(base_level, substage):
        offsets = {1: -4, 2: -3, 3: -1, 4: -2, 5: 0}
        return max(1, min(99, base_level + offsets.get(substage, 0)))

    def append_dungeon_group(dungeon_id, stage_index, substage, encounter_type, model_ids, mechanic_icons=""):
        group_id = f"group_{dungeon_id}_{stage_index}_{substage}"
        positions = [("Back", 1), ("Back", 2), ("Back", 3)] if encounter_type in {"Elite", "Boss"} else [
            ("Front", 1), ("Front", 2), ("Front", 3), ("Back", 1), ("Back", 3)
        ]
        for slot_index, model_id in enumerate(model_ids[:5], start=1):
            row, column = positions[min(slot_index - 1, len(positions) - 1)]
            enemy_type = "首领" if encounter_type == "Boss" and slot_index == 1 else "精英" if encounter_type == "Elite" and slot_index == 1 else "小怪"
            hp_mult = 2.5 if enemy_type == "首领" else 2.0 if enemy_type == "精英" else 1.0
            atk_mult = 1.75 if enemy_type == "首领" else 1.5 if enemy_type == "精英" else 1.0
            sheets["DungeonEnemyGroup"].append([
                group_id,
                slot_index,
                model_id,
                row,
                column,
                enemy_type,
                hp_mult,
                atk_mult,
                "",
                mechanic_icons if enemy_type == "首领" else "",
                f"{dungeon_texts.get(dungeon_id, dungeon_id)} {stage_index}-{substage}",
            ])
        return group_id

    for dungeon_id, families in dungeon_book_families.items():
        templates = dungeon_group_templates[dungeon_id]
        for stage_index, base_level in enumerate(dungeon_stage_levels, start=1):
            drop_table_id = f"drop_{dungeon_id}_{stage_index}"
            sheets["DungeonStage"].append([dungeon_id, stage_index, base_level, dungeon_stamina_cost(stage_index), 0, drop_table_id, 0, "", "印记副本层配置"])
            basic_weight, middle_weight, advanced_weight = dungeon_quality_chances[stage_index - 1]
            for family in families:
                for tier_id, weight, quality_id in [("basic", basic_weight, "blue"), ("middle", middle_weight, "purple"), ("advanced", advanced_weight, "orange")]:
                    if weight <= 0:
                        continue
                    book_id = f"book_{family}_{tier_id}"
                    sheets["DropTable"].append([
                        drop_table_id,
                        f"{dungeon_id}_{stage_index}_{book_id}",
                        "InscriptionBook",
                        book_id,
                        weight,
                        1,
                        1,
                        quality_id,
                        stage_index,
                        stage_index,
                        "印记副本胜利固定掉落 1 本，品质和家族按权重",
                    ])
            for substage in range(1, 6):
                encounter_type = "Boss" if substage == 5 else "Elite" if substage == 3 else "Monster"
                group_id = append_dungeon_group(
                    dungeon_id,
                    stage_index,
                    substage,
                    encounter_type,
                    templates[encounter_type],
                    "boss_mechanic_core,boss_mechanic_cycle")
                hp_mult, atk_mult = continuity_multipliers(5, substage, "Dungeon")
                sheets["DungeonEncounter"].append([
                    dungeon_id,
                    stage_index,
                    substage,
                    encounter_type,
                    five_substage_level(base_level, substage),
                    hp_mult,
                    atk_mult,
                    group_id,
                    "副本连续小关配置",
                ])

    element_tower_rules = {
        "dungeon_element_water_tower": ("Water", ["Wind", "Light", "Dark"]),
        "dungeon_element_fire_tower": ("Fire", ["Water", "Light", "Dark"]),
        "dungeon_element_wind_tower": ("Wind", ["Fire", "Light", "Dark"]),
    }

    def pick_model_by_element(element, profession):
        for character in normal_enemy_characters + monster_characters:
            if character[IDX_ELEMENT] == element and character[IDX_PROFESSION] == profession:
                return character[IDX_ID]
        for character in normal_enemy_characters + monster_characters:
            if character[IDX_ELEMENT] == element:
                return character[IDX_ID]
        return "monster_sw_scenario_water_defense_horned_frog"

    for dungeon_id, (main_element, side_elements) in element_tower_rules.items():
        for stage_index in range(1, 100):
            gold_formula = f"({stage_index}+9)*20"
            first_clear_diamond = 200 if stage_index % 5 == 0 else 50
            sheets["DungeonStage"].append([dungeon_id, stage_index, stage_index, 0, 0, "", first_clear_diamond, gold_formula, "属性塔层配置"])
            for substage in range(1, 6):
                encounter_type = "Boss" if substage == 5 else "Elite" if substage == 3 else "Monster"
                model_ids = [
                    pick_model_by_element(main_element, "Defense"),
                    pick_model_by_element(main_element, "Attack"),
                    pick_model_by_element(main_element, "Support"),
                    pick_model_by_element(side_elements[(stage_index + substage) % len(side_elements)], "Attack"),
                    pick_model_by_element(side_elements[(stage_index + substage + 1) % len(side_elements)], "Support"),
                ]
                if encounter_type in {"Elite", "Boss"}:
                    model_ids = [pick_model_by_element(main_element, "Defense"), model_ids[3], model_ids[4]]
                group_id = append_dungeon_group(dungeon_id, stage_index, substage, encounter_type, model_ids)
                hp_mult, atk_mult = continuity_multipliers(5, substage, "Tower")
                sheets["DungeonEncounter"].append([dungeon_id, stage_index, substage, encounter_type, five_substage_level(stage_index, substage), hp_mult, atk_mult, group_id, "属性塔连续小关配置"])

    def inscription_drop_books(stage):
        if stage < 5:
            return []
        if stage < 30:
            return ["book_fatal_basic", "book_energy_basic", "book_swift_basic"]
        if stage < 50:
            return ["book_blade_basic", "book_endure_basic", "book_focus_basic"]
        return [
            "book_fatal_basic",
            "book_blade_basic",
            "book_vampire_basic",
            "book_energy_basic",
            "book_endure_basic",
            "book_revenge_basic",
            "book_swift_basic",
            "book_focus_basic",
            "book_despair_basic",
        ]

    def append_inscription_drops(table_id, drop_item_prefix, stage, total_weight, comment):
        books = inscription_drop_books(stage)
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
                "blue",
                stage,
                stage,
                comment,
            ])

    for stage in range(1, 100):
        sheets["DropTable"].append([f"drop_monster_stage_{stage}", f"monster_stage_{stage}_diamond", "Currency", "Diamond", 50, 1, 3, "blue", stage, stage, "小怪 5% 概率掉落钻石"])
        sheets["DropTable"].append([f"drop_boss_stage_{stage}", f"boss_stage_{stage}_diamond", "Currency", "Diamond", 1000, 100, 100, "blue", stage, stage, "首领固定掉落钻石"])
        for substage in range(1, tower_substage_count(stage) + 1):
            encounter_type = tower_substage_type(stage, substage)
            table_id = f"drop_{encounter_type.lower()}_stage_{stage}_sub_{substage}"
            if encounter_type == "Monster" or encounter_type == "Elite":
                sheets["DropTable"].append([table_id, f"{encounter_type.lower()}_stage_{stage}_sub_{substage}_diamond", "Currency", "Diamond", 50, 1, 3, "blue", stage, stage, "小怪和精英 5% 概率掉落钻石"])
                if encounter_type == "Monster":
                    append_inscription_drops(table_id, f"monster_stage_{stage}_sub_{substage}", stage, 50, "小怪场 5% 概率掉落 1 本初级印记书")
            elif encounter_type == "Boss":
                sheets["DropTable"].append([table_id, f"boss_stage_{stage}_sub_{substage}_diamond", "Currency", "Diamond", 1000, 100, 100, "blue", stage, stage, "首领固定掉落钻石"])
                append_inscription_drops(table_id, f"boss_stage_{stage}_sub_{substage}", stage, 1000, "首领场 100% 掉落 1 本初级印记书")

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
    for stage in range(1, 100):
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
        ["TXT_UI_ADVENTURE", "探险", "Adventure", "探险页标题"],
        ["TXT_UI_MAIN_STORY_CHAPTERS", "主线章节", "Main Story Chapters", "主线章节入口"],
        ["TXT_UI_CURRENT_STAGE_VALUE", "当前第{0}层", "Current Stage {0}", "当前主线层数"],
        ["TXT_UI_STAGE_VALUE", "第{0}层", "Stage {0}", "主线层数"],
        ["TXT_UI_TOWER_CHAPTER_LIST_HINT", "主线章节与副本玩法同级；第一版使用列表承载章节入口。", "Main story chapters sit beside other modes. This first version uses a list.", "主线章节列表提示"],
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
        ["TXT_UI_BATTLE_CHAT_PLAYER_1", "稳住，下一步就到了。", "Hold steady. The next step is ours.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_PLAYER_2", "别停，节奏还在。", "Do not stop. We still have rhythm.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_PLAYER_3", "这一层能过。", "We can clear this floor.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_ENEMY_1", "闯塔者，止步。", "Climbers, stop here.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_ENEMY_2", "你们走不到上面。", "You will not reach the top.", "战斗泡泡"],
        ["TXT_UI_BATTLE_CHAT_ENEMY_3", "这里不是给你们的路。", "This path is not yours.", "战斗泡泡"],
        ["TXT_UI_ACTION_GAUGE", "行动条", "Action gauge", "战斗飘字前缀"],
        ["TXT_UI_STAMINA_SUFFIX", "体力", " stamina", "体力单位"],
        ["TXT_LOG_STAMINA_EMPTY", "体力不足", "Not enough stamina", "体力不足日志"],
        ["TXT_UI_GOLD_SUFFIX", "金币", " gold", "奖励单位"],
        ["TXT_UI_DIAMOND_SUFFIX", "钻石", " diamonds", "奖励单位"],
        ["TXT_UI_FAMILY_PRESTIGE_SUFFIX", "家族声望", " family prestige", "奖励单位"],
        ["TXT_UI_CODEX_FAMILY_MODE", "家族模式", "Family Mode", "图鉴家族模式按钮"],
        ["TXT_UI_CODEX_FAMILY_PRESTIGE_VALUE", "家族声望：{0}点", "Family Prestige: {0}", "图鉴家族声望标题"],
    ])

    sheets["InitialPlayerData"].extend([
        ["init_char_wind_vagabond", "Character", "char_sw_wind_vagabond", 1, 1, 1, "Front", 1, "原作初始三角色之一：风 R 防御流浪者"],
        ["init_char_fire_hellhound", "Character", "char_sw_fire_hellhound", 1, 1, 2, "Back", 1, "原作初始三角色之一：火 R 攻击地狱犬"],
        ["init_gold", "Gold", "", 100000, "", "", "", "", "初始金币"],
        ["init_diamond", "Diamond", "", 100000, "", "", "", "", "初始钻石"],
        ["init_tower", "Tower", "", 1, "", "", "", "", "初始塔层"],
    ])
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



