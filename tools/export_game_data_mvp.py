import argparse
import json
import re
import sys
import time
from pathlib import Path

from openpyxl import load_workbook


REQUIRED_SHEETS = [
    "LanguageText",
    "GlobalConfig",
    "CharacterModel",
    "CharacterSkillSlotOverride",
    "CharacterSkillBudgetAudit",
    "CharacterInitRange",
    "CharacterAptitudeRange",
    "CharacterRatingWeight",
    "CharacterExp",
    "Skill",
    "OriginalFinalFormReference",
    "SkillEffect",
    "InscriptionBookQuality",
    "InscriptionBook",
    "StackableItemDefinition",
    "RedDotRule",
    "ChapterDefinition",
    "ChapterTask",
    "ChapterMapNode",
    "ChapterWildNode",
    "ChapterWildEnemyPool",
    "ChapterDungeon",
    "ChapterDungeonEvent",
    "AutoTowerDefinition",
    "TowerStage",
    "TowerPowerTarget",
    "TowerSubStage",
    "TowerBossCharacterReward",
    "TowerEnemyPool",
    "BossGroup",
    "FixedEnemyGroup",
    "DropTable",
    "InitialPlayerData",
]

DEFAULT_INPUT = Path("docs/数据表/templates/GameData_MVP.xlsx")
DEFAULT_OUTPUT = Path("generated/game-data/mvp")

CORE_EFFECT_KEYWORDS = [
    ("effect_spd_down_30", ("降低速度", "速度减少", "减速")),
    ("effect_atk_down_30", ("降低攻击", "攻击减少")),
    ("effect_vulnerable_20", ("烙印", "易伤")),
    ("effect_glancing_1", ("偏斜",)),
    ("effect_guard_15", ("固守", "挑衅")),
    ("effect_heal_block_1", ("阻碍生命恢复", "禁疗", "无法恢复")),
    ("effect_buff_block_2", ("阻止强化", "阻止增益")),
    ("effect_stun_1", ("眩晕", "冻结", "睡眠")),
]


def is_blank(value):
    return value is None or str(value).strip() == ""


def normalize(value):
    if value is None:
        return ""
    if isinstance(value, str):
        text = value.strip()
        lower = text.lower()
        if lower == "true":
            return True
        if lower == "false":
            return False
        return text
    return value


def as_text(value):
    return "" if value is None else str(value).strip()


def split_ids(value):
    if is_blank(value):
        return []
    return [item.strip() for item in str(value).split(",") if item.strip()]


def split_semicolon(value):
    if is_blank(value):
        return []
    return [item.strip() for item in str(value).split(";") if item.strip()]


def split_effect_token(token):
    value = as_text(token)
    if value.startswith("self:"):
        value = value[5:]
    return value.split("@", 1)[0]


def skill_effect_id_set(value):
    return {split_effect_token(item) for item in split_ids(value) if split_effect_token(item)}


SPECIAL_SKILL_TYPE_EFFECT_COVERAGE = {
    "PassiveSwDarkMagePain": {"effect_spd_down_30", "effect_heal_block_1", "effect_glancing_1", "effect_buff_block_2"},
    "PassiveSwLightMermaidMists": {"effect_glancing_1"},
    "PassiveSwLightUnicornDazzle": {"effect_glancing_1"},
}


def read_workbook(path):
    workbook = load_workbook(path, data_only=True)
    data = {}
    errors = []
    for sheet_name in REQUIRED_SHEETS:
        if sheet_name not in workbook.sheetnames:
            errors.append(f"missing sheet: {sheet_name}")
            continue
        sheet = workbook[sheet_name]
        rows = list(sheet.iter_rows(values_only=True))
        if not rows:
            errors.append(f"missing header: {sheet_name}")
            continue
        headers = [as_text(cell) for cell in rows[0]]
        records = []
        for index, row in enumerate(rows[1:], start=2):
            if all(is_blank(cell) for cell in row):
                continue
            record = {}
            for header, cell in zip(headers, row):
                if header:
                    record[header] = normalize(cell)
            record["_Row"] = index
            records.append(record)
        data[sheet_name] = records
    if errors:
        raise ValueError("\n".join(errors))
    return data


def id_set(data, sheet, field="Id"):
    return {as_text(row.get(field)) for row in data[sheet] if not is_blank(row.get(field))}


def validate_unique(errors, data, sheet, fields):
    seen = {}
    for row in data[sheet]:
        key = tuple(as_text(row.get(field)) for field in fields)
        if any(part == "" for part in key):
            errors.append(f"{sheet} row {row['_Row']} missing unique key: {fields}")
            continue
        if key in seen:
            errors.append(f"{sheet} duplicate key {key}: rows {seen[key]} and {row['_Row']}")
        seen[key] = row["_Row"]


def validate_ref(errors, row, sheet, field, target_ids, target_name, allow_empty=False):
    value = as_text(row.get(field))
    if value == "":
        if not allow_empty:
            errors.append(f"{sheet} row {row['_Row']} missing {field}")
        return
    if value not in target_ids:
        errors.append(f"{sheet} row {row['_Row']} invalid {field}: {value} -> {target_name}")


def validate_ref_list(errors, row, sheet, field, target_ids, target_name, allow_empty=False):
    values = split_ids(row.get(field))
    if not values and not allow_empty:
        errors.append(f"{sheet} row {row['_Row']} missing {field}")
        return
    for value in values:
        if value not in target_ids:
            errors.append(f"{sheet} row {row['_Row']} invalid {field}: {value} -> {target_name}")


def normalize_effect_ref(value):
    text = as_text(value)
    if ":" in text:
        text = text.split(":", 1)[1]
    if "@" in text:
        text = text.split("@", 1)[0]
    return text


def validate_effect_ref_list(errors, row, sheet, field, target_ids, allow_empty=False):
    values = split_ids(row.get(field))
    if not values and not allow_empty:
        errors.append(f"{sheet} row {row['_Row']} missing {field}")
        return
    for value in values:
        effect_id = normalize_effect_ref(value)
        if effect_id and effect_id not in target_ids:
            errors.append(f"{sheet} row {row['_Row']} invalid {field}: {value} -> SkillEffect")


def validate_min_max(errors, row, sheet, min_field, max_field):
    if is_blank(row.get(min_field)) or is_blank(row.get(max_field)):
        return
    if float(row.get(min_field)) > float(row.get(max_field)):
        errors.append(f"{sheet} row {row['_Row']} has {min_field} > {max_field}")


def validate_positive(errors, row, sheet, field):
    if is_blank(row.get(field)) or float(row.get(field)) <= 0:
        errors.append(f"{sheet} row {row['_Row']} {field} must be positive")


def validate_all(data):
    errors = []
    unique_specs = {
        "LanguageText": ["Id"],
        "GlobalConfig": ["Id"],
        "CharacterModel": ["Id"],
        "CharacterSkillSlotOverride": ["CharacterModelId"],
        "CharacterSkillBudgetAudit": ["CharacterModelId", "AuditLevel"],
        "CharacterInitRange": ["Id"],
        "CharacterAptitudeRange": ["Id"],
        "CharacterRatingWeight": ["Id"],
        "CharacterExp": ["Level"],
        "Skill": ["Id"],
        "OriginalFinalFormReference": ["CharacterModelId", "SkillSlot"],
        "SkillEffect": ["Id"],
        "InscriptionBookQuality": ["Id"],
        "InscriptionBook": ["Id"],
        "StackableItemDefinition": ["Id"],
        "RedDotRule": ["Id"],
        "ChapterDefinition": ["ChapterId"],
        "ChapterTask": ["TaskId"],
        "ChapterMapNode": ["NodeId"],
        "ChapterWildNode": ["WildNodeId"],
        "ChapterWildEnemyPool": ["PoolId", "PoolRole", "CharacterModelId"],
        "ChapterDungeon": ["DungeonId"],
        "ChapterDungeonEvent": ["EventId"],
        "AutoTowerDefinition": ["Id"],
        "TowerStage": ["StageSetId", "StageId"],
        "TowerPowerTarget": ["StageSetId", "StageId"],
        "TowerSubStage": ["StageSetId", "StageId", "SubStageIndex"],
        "TowerBossCharacterReward": ["StageSetId", "StageId"],
        "TowerEnemyPool": ["PoolId", "CharacterModelId"],
        "BossGroup": ["GroupId", "SlotIndex"],
        "FixedEnemyGroup": ["GroupId", "SlotIndex"],
        "DropTable": ["DropTableId", "DropItemId"],
        "InitialPlayerData": ["Id"],
    }
    for sheet, fields in unique_specs.items():
        validate_unique(errors, data, sheet, fields)

    language_ids = id_set(data, "LanguageText")
    language_by_id = {as_text(row.get("Id")): row for row in data["LanguageText"]}
    character_ids = {
        as_text(row.get("Id"))
        for row in data["CharacterModel"]
        if row.get("Enabled") is True and not is_blank(row.get("Id"))
    }
    character_by_id = {as_text(row.get("Id")): row for row in data["CharacterModel"]}
    init_range_ids = id_set(data, "CharacterInitRange")
    aptitude_range_ids = id_set(data, "CharacterAptitudeRange")
    rating_weight_ids = id_set(data, "CharacterRatingWeight")
    skill_ids = id_set(data, "Skill")
    skill_by_id = {as_text(row.get("Id")): row for row in data["Skill"]}
    skill_effect_ids = id_set(data, "SkillEffect")
    inscription_book_quality_ids = id_set(data, "InscriptionBookQuality")
    inscription_book_ids = id_set(data, "InscriptionBook")
    stackable_item_ids = id_set(data, "StackableItemDefinition")
    chapter_ids = id_set(data, "ChapterDefinition", "ChapterId")
    chapter_task_ids = id_set(data, "ChapterTask", "TaskId")
    chapter_node_ids = id_set(data, "ChapterMapNode", "NodeId")
    chapter_wild_ids = id_set(data, "ChapterWildNode", "WildNodeId")
    chapter_wild_pool_ids = id_set(data, "ChapterWildEnemyPool", "PoolId")
    chapter_dungeon_ids = id_set(data, "ChapterDungeon", "DungeonId")
    chapter_dungeon_event_ids = id_set(data, "ChapterDungeonEvent", "EventId")
    auto_tower_ids = id_set(data, "AutoTowerDefinition")
    drop_table_ids = id_set(data, "DropTable", "DropTableId")
    stage_set_ids = {
        as_text(row.get("StageSetId"))
        for row in data["TowerStage"]
        if not is_blank(row.get("StageSetId"))
    }
    tower_stage_keys = {
        (as_text(row.get("StageSetId")), int(row.get("StageId") or 0))
        for row in data["TowerStage"]
    }
    fixed_enemy_group_ids = id_set(data, "FixedEnemyGroup", "GroupId")

    for row in data["AutoTowerDefinition"]:
        validate_ref(errors, row, "AutoTowerDefinition", "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, "AutoTowerDefinition", "StageSetId", stage_set_ids, "TowerStage.StageSetId")
        if as_text(row.get("TowerType")) not in {"Origin", "Element", "Trial"}:
            errors.append(f"AutoTowerDefinition row {row['_Row']} invalid TowerType")
        if as_text(row.get("RewardMode")) not in {"Origin", "Element", "Trial"}:
            errors.append(f"AutoTowerDefinition row {row['_Row']} invalid RewardMode")

    for row in data["CharacterModel"]:
        sheet = "CharacterModel"
        validate_ref(errors, row, sheet, "PrefixTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "DescTextId", language_ids, "LanguageText")
        if as_text(row.get("IsMonster")).lower() not in {"true", "false"} and not isinstance(row.get("IsMonster"), bool):
            errors.append(f"{sheet} row {row['_Row']} IsMonster must be true/false")
        if as_text(row.get("PlayerObtainable")).lower() not in {"true", "false"} and not isinstance(row.get("PlayerObtainable"), bool):
            errors.append(f"{sheet} row {row['_Row']} PlayerObtainable must be true/false")
        if as_text(row.get("EnemyPoolEligible")).lower() not in {"true", "false"} and not isinstance(row.get("EnemyPoolEligible"), bool):
            errors.append(f"{sheet} row {row['_Row']} EnemyPoolEligible must be true/false")
        if row.get("PlayerObtainable") is True and (row.get("Enabled") is not True or row.get("IsMonster") is True):
            errors.append(f"{sheet} row {row['_Row']} PlayerObtainable requires enabled non-monster model")
        if row.get("EnemyPoolEligible") is True and row.get("Enabled") is not True:
            errors.append(f"{sheet} row {row['_Row']} EnemyPoolEligible requires Enabled=true")
        if as_text(row.get("Profession")) not in {"Defense", "Attack", "Support"}:
            errors.append(f"{sheet} row {row['_Row']} invalid Profession")
        if as_text(row.get("Element")) not in {"Water", "Fire", "Wind", "Light", "Dark"}:
            errors.append(f"{sheet} row {row['_Row']} invalid Element")
        if as_text(row.get("QualityId")) not in {"N", "R", "SR", "SSR", "UR", "LE", "SP"}:
            errors.append(f"{sheet} row {row['_Row']} invalid QualityId")
        validate_ref_list(errors, row, sheet, "TemplateSkillIds", skill_ids, "Skill")
        validate_ref_list(errors, row, sheet, "GuaranteedSkillIds", skill_ids, "Skill", allow_empty=True)
        validate_ref(errors, row, sheet, "WeightId", rating_weight_ids, "CharacterRatingWeight")
        validate_ref(errors, row, sheet, "InitRangeId", init_range_ids, "CharacterInitRange")
        validate_ref(errors, row, sheet, "AptitudeRangeId", aptitude_range_ids, "CharacterAptitudeRange")
        template_ids = split_ids(row.get("TemplateSkillIds"))
        if len(template_ids) != 3:
            errors.append(f"{sheet} row {row['_Row']} TemplateSkillIds must contain exactly 3 skills")
        if len(set(template_ids)) != len(template_ids):
            errors.append(f"{sheet} row {row['_Row']} TemplateSkillIds has duplicates")
        for guaranteed in split_ids(row.get("GuaranteedSkillIds")):
            if guaranteed not in template_ids:
                errors.append(f"{sheet} row {row['_Row']} GuaranteedSkillIds not in TemplateSkillIds: {guaranteed}")
        if row.get("Enabled") is True:
            character_id = as_text(row.get("Id")).upper()
            for index in (1, 2):
                chat_id = f"TXT_CHAT_{character_id}_{index}"
                if chat_id not in language_ids:
                    errors.append(f"{sheet} row {row['_Row']} missing idle chat text: {chat_id}")
        first_skill = skill_by_id.get(template_ids[0]) if template_ids else None
        if template_ids and first_skill and first_skill.get("SkillCategory") != "Active":
            errors.append(f"{sheet} row {row['_Row']} first skill should be active")

    for row in data["CharacterSkillSlotOverride"]:
        sheet = "CharacterSkillSlotOverride"
        validate_ref(errors, row, sheet, "CharacterModelId", character_ids, "CharacterModel")
        if as_text(row.get("Enabled")).lower() not in {"true", "false"} and not isinstance(row.get("Enabled"), bool):
            errors.append(f"{sheet} row {row['_Row']} Enabled must be true/false")
        skill_slots = [
            as_text(row.get("Slot1SkillId")),
            as_text(row.get("Slot2SkillId")),
            as_text(row.get("Slot3SkillId")),
        ]
        for field in ["Slot1SkillId", "Slot2SkillId", "Slot3SkillId"]:
            validate_ref(errors, row, sheet, field, skill_ids, "Skill")
        if len(set(skill_slots)) != 3:
            errors.append(f"{sheet} row {row['_Row']} skill slots must contain exactly 3 unique skills")

    for row in data["CharacterSkillBudgetAudit"]:
        sheet = "CharacterSkillBudgetAudit"
        validate_ref(errors, row, sheet, "CharacterModelId", character_ids, "CharacterModel")
        for field in ["Skill1Id", "Skill2Id", "Skill3Id"]:
            validate_ref(errors, row, sheet, field, skill_ids, "Skill")
        if as_text(row.get("AuditStatus")) not in {"PASS", "WARN", "WARN_STARTER", "FAIL", "FEATURE_WARN", "FEATURE_REVIEW"}:
            errors.append(f"{sheet} row {row['_Row']} invalid AuditStatus")
        if as_text(row.get("IsStarterCore")).lower() not in {"true", "false"} and not isinstance(row.get("IsStarterCore"), bool):
            errors.append(f"{sheet} row {row['_Row']} IsStarterCore must be true/false")
        if not as_text(row.get("ExceptionCategory")):
            errors.append(f"{sheet} row {row['_Row']} missing ExceptionCategory")
        if as_text(row.get("AuditStatus")) in {"FEATURE_WARN", "FEATURE_REVIEW"} and not as_text(row.get("ExceptionPolicy")):
            errors.append(f"{sheet} row {row['_Row']} feature exception missing ExceptionPolicy")

    for row in data["CharacterInitRange"]:
        for min_field, max_field in [("HpMin", "HpMax"), ("AtkMin", "AtkMax"), ("SpdMin", "SpdMax")]:
            validate_min_max(errors, row, "CharacterInitRange", min_field, max_field)
            validate_positive(errors, row, "CharacterInitRange", max_field)

    for row in data["CharacterAptitudeRange"]:
        for min_field, max_field in [("HpAptMin", "HpAptMax"), ("AtkAptMin", "AtkAptMax"), ("SpdAptMin", "SpdAptMax")]:
            validate_min_max(errors, row, "CharacterAptitudeRange", min_field, max_field)
            validate_positive(errors, row, "CharacterAptitudeRange", max_field)

    for row in data["CharacterRatingWeight"]:
        total = float(row.get("HpWeight", 0)) + float(row.get("AtkWeight", 0)) + float(row.get("SpdWeight", 0))
        if abs(total - 1.0) > 0.0001:
            errors.append(f"CharacterRatingWeight row {row['_Row']} weights must sum to 1")

    for row in data["Skill"]:
        sheet = "Skill"
        validate_ref(errors, row, sheet, "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "DescTextId", language_ids, "LanguageText")
        for text_field in ["NameTextId", "DescTextId"]:
            text_row = language_by_id.get(as_text(row.get(text_field)), {})
            zh = as_text(text_row.get("ZhCN"))
            if any(token in zh for token in ["复刻角色", "异界"]):
                errors.append(f"{sheet} row {row['_Row']} {text_field} contains generated placeholder text: {row.get(text_field)}")
        validate_effect_ref_list(errors, row, sheet, "EffectIds", skill_effect_ids, allow_empty=True)
        if as_text(row.get("SkillTier")) not in {"Basic", "Advanced", "InscriptionBook"}:
            errors.append(f"{sheet} row {row['_Row']} invalid SkillTier")
        if as_text(row.get("SkillCategory")) not in {"Active", "Passive"}:
            errors.append(f"{sheet} row {row['_Row']} invalid SkillCategory")
        if as_text(row.get("AcquireType")) not in {"Common", "Exclusive", "BossOnly", "InscriptionBook"}:
            errors.append(f"{sheet} row {row['_Row']} invalid AcquireType")
        if as_text(row.get("PowerSource")) not in {"Attack", "TargetHp", "SelfHp", "Effect", "Passive", "None"}:
            errors.append(f"{sheet} row {row['_Row']} invalid PowerSource")
        if as_text(row.get("SkillVfxMotionTag")) not in {"MeleeDashSingle", "CastProjectileSingle", "CastDropSingle", "CastImpactSingle", "CastProjectileAoE", "CastDropAoE", "CastImpactAoE"}:
            errors.append(f"{sheet} row {row['_Row']} invalid SkillVfxMotionTag")
        if as_text(row.get("SkillVfxThemeTag")) not in {"ElementOrb", "BladeWave", "MagicBolt", "Beam", "RockFall", "IceShard", "Meteor", "AuraBurst", "ClawMark", "HeavyImpact"}:
            errors.append(f"{sheet} row {row['_Row']} invalid SkillVfxThemeTag")
        if as_text(row.get("SkillVfxImpactTag")) not in {"SlashHit", "ElementBurst", "MagicBurst", "HeavyHit", "HealGlow", "BuffGlow", "DebuffMark", "CleanseGlow"}:
            errors.append(f"{sheet} row {row['_Row']} invalid SkillVfxImpactTag")
        for mechanic in split_ids(row.get("Mechanics")):
            if not re.match(r"^[A-Za-z][A-Za-z0-9_]*$", mechanic):
                errors.append(f"{sheet} row {row['_Row']} invalid mechanic: {mechanic}")
        for param in split_semicolon(row.get("MechanicParams")):
            if "=" not in param:
                errors.append(f"{sheet} row {row['_Row']} invalid mechanic param: {param}")
        if as_text(row.get("Comment")) == "原作导入技能":
            desc_row = language_by_id.get(as_text(row.get("DescTextId")), {})
            desc = as_text(desc_row.get("ZhCN"))
            effects = skill_effect_id_set(row.get("EffectIds"))
            effects.update(SPECIAL_SKILL_TYPE_EFFECT_COVERAGE.get(as_text(row.get("SkillType")), set()))
            for effect_id, keywords in CORE_EFFECT_KEYWORDS:
                if effect_id not in effects and any(keyword in desc for keyword in keywords):
                    errors.append(f"{sheet} row {row['_Row']} imported skill desc mentions {effect_id} but EffectIds is missing it")

    for row in data["SkillEffect"]:
        if as_text(row.get("NameTextId")):
            validate_ref(errors, row, "SkillEffect", "NameTextId", language_ids, "LanguageText")
        if as_text(row.get("EffectKind")) not in {"Buff", "Debuff", "Effect"}:
            errors.append(f"SkillEffect row {row['_Row']} invalid EffectKind")

    for row in data["TowerSubStage"]:
        if as_text(row.get("EncounterType")) not in {"Monster", "Elite", "Boss"}:
            errors.append(f"TowerSubStage row {row['_Row']} invalid EncounterType")
        if (as_text(row.get("StageSetId")), int(row.get("StageId") or 0)) not in tower_stage_keys:
            errors.append(f"TowerSubStage row {row['_Row']} missing TowerStage parent")
        enemy_group_id = as_text(row.get("EnemyGroupId"))
        if enemy_group_id:
            validate_ref(errors, row, "TowerSubStage", "EnemyGroupId", fixed_enemy_group_ids, "FixedEnemyGroup", allow_empty=True)

    for row in data["TowerBossCharacterReward"]:
        validate_ref(errors, row, "TowerBossCharacterReward", "StageSetId", stage_set_ids, "TowerStage.StageSetId")
        validate_positive(errors, row, "TowerBossCharacterReward", "StageId")
        validate_ref(errors, row, "TowerBossCharacterReward", "CharacterModelId", character_ids, "CharacterModel")
        model = character_by_id.get(as_text(row.get("CharacterModelId")))
        if model is not None and model.get("IsMonster") is True:
            errors.append(f"TowerBossCharacterReward row {row['_Row']} cannot reward monster model")
        if model is not None and model.get("PlayerObtainable") is not True:
            errors.append(f"TowerBossCharacterReward row {row['_Row']} must reward PlayerObtainable model")

    pool_counts = {}
    pool_professions = {}
    pool_elements = {}
    pool_stage_sets = {}
    for row in data["TowerStage"]:
        pool_id = as_text(row.get("EnemyPoolId"))
        if not is_blank(pool_id):
            pool_stage_sets.setdefault(pool_id, set()).add(as_text(row.get("StageSetId")))
    for row in data["TowerEnemyPool"]:
        validate_ref(errors, row, "TowerEnemyPool", "CharacterModelId", character_ids, "CharacterModel")
        pool_id = as_text(row.get("PoolId"))
        model = character_by_id.get(as_text(row.get("CharacterModelId")))
        if model is None:
            continue
        if model.get("EnemyPoolEligible") is not True:
            errors.append(f"TowerEnemyPool row {row['_Row']} must use EnemyPoolEligible model")
        pool_counts[pool_id] = pool_counts.get(pool_id, 0) + 1
        pool_professions.setdefault(pool_id, set()).add(as_text(model.get("Profession")))
        pool_elements.setdefault(pool_id, set()).add(as_text(model.get("Element")))
        if as_text(model.get("Element")) in {"Light", "Dark"}:
            errors.append(f"TowerEnemyPool {pool_id} cannot use Light/Dark normal candidates")
    for pool_id, count in pool_counts.items():
        if count <= 0:
            errors.append(f"TowerEnemyPool {pool_id} has no candidates")
        for profession in ["Defense", "Attack", "Support"]:
            if profession not in pool_professions.get(pool_id, set()):
                errors.append(f"TowerEnemyPool {pool_id} missing profession {profession}")
        elements = pool_elements.get(pool_id, set())
        stage_sets = pool_stage_sets.get(pool_id, set())
        if "stage_set_origin" in stage_sets:
            for element in ["Water", "Fire", "Wind"]:
                if element not in elements:
                    errors.append(f"TowerEnemyPool {pool_id} missing element {element}")
        elif not elements:
            errors.append(f"TowerEnemyPool {pool_id} missing element candidates")

    boss_groups = {}
    boss_slots = set()
    boss_group_stage_sets = {
        as_text(row.get("BossGroupId")): as_text(row.get("StageSetId"))
        for row in data["TowerStage"]
    }
    for row in data["BossGroup"]:
        validate_ref(errors, row, "BossGroup", "CharacterModelId", character_ids, "CharacterModel")
        group_id = as_text(row.get("GroupId"))
        slot = (group_id, as_text(row.get("Row")), int(row.get("Column", 0)))
        if slot in boss_slots:
            errors.append(f"BossGroup duplicate position: {slot}")
        boss_slots.add(slot)
        model = character_by_id.get(as_text(row.get("CharacterModelId")))
        stage_set_id = boss_group_stage_sets.get(group_id, "")
        if stage_set_id == "stage_set_origin" and model is not None and as_text(model.get("Element")) not in {"Light", "Dark"}:
            errors.append(f"BossGroup row {row['_Row']} must use Light/Dark boss template")
        boss_groups[group_id] = boss_groups.get(group_id, 0) + 1
    for group_id, count in boss_groups.items():
        if count <= 0:
            errors.append(f"BossGroup {group_id} needs at least one unit")

    for row in data["FixedEnemyGroup"]:
        validate_ref(errors, row, "FixedEnemyGroup", "CharacterModelId", character_ids, "CharacterModel")
        if as_text(row.get("Row")) not in {"Front", "Back"}:
            errors.append(f"FixedEnemyGroup row {row['_Row']} invalid Row")
        column = int(row.get("Column") or 0)
        if column < 1 or column > 3:
            errors.append(f"FixedEnemyGroup row {row['_Row']} invalid Column")

    for row in data["DropTable"]:
        if as_text(row.get("RefId")):
            drop_type = as_text(row.get("DropType"))
            if drop_type == "Character":
                validate_ref(errors, row, "DropTable", "RefId", character_ids, "CharacterModel", allow_empty=True)
                model = character_by_id.get(as_text(row.get("RefId")))
                if model is not None and model.get("IsMonster") is True:
                    errors.append(f"DropTable row {row['_Row']} cannot drop monster model")
                if model is not None and model.get("PlayerObtainable") is not True:
                    errors.append(f"DropTable row {row['_Row']} character drop must use PlayerObtainable model")
            elif drop_type == "InscriptionBook" and as_text(row.get("RefId")) not in {"", "InscriptionBook"}:
                validate_ref(errors, row, "DropTable", "RefId", inscription_book_ids, "InscriptionBook", allow_empty=True)
        if as_text(row.get("QualityId")):
            validate_ref(errors, row, "DropTable", "QualityId", inscription_book_quality_ids, "InscriptionBookQuality", allow_empty=True)

    for row in data["InscriptionBook"]:
        validate_ref(errors, row, "InscriptionBook", "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, "InscriptionBook", "DescTextId", language_ids, "LanguageText")
        validate_ref(errors, row, "InscriptionBook", "QualityId", inscription_book_quality_ids, "InscriptionBookQuality")

    for row in data["StackableItemDefinition"]:
        validate_ref(errors, row, "StackableItemDefinition", "NameTextId", language_ids, "LanguageText")
        if as_text(row.get("ItemType")) not in {"Currency", "EquipmentFragment", "Food", "Other"}:
            errors.append(f"StackableItemDefinition row {row['_Row']} invalid ItemType")
        if as_text(row.get("Element")) and as_text(row.get("Element")) not in {"Water", "Fire", "Wind", "Light", "Dark"}:
            errors.append(f"StackableItemDefinition row {row['_Row']} invalid Element")
        if row.get("Enabled") is not True and row.get("Enabled") is not False:
            errors.append(f"StackableItemDefinition row {row['_Row']} Enabled must be true/false")

    for row in data["ChapterDefinition"]:
        sheet = "ChapterDefinition"
        validate_ref(errors, row, sheet, "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "DescTextId", language_ids, "LanguageText")
        if as_text(row.get("UnlockType")) not in {"Default", "AfterChapter", "AfterTask"}:
            errors.append(f"{sheet} row {row['_Row']} invalid UnlockType")
        validate_ref(errors, row, sheet, "UnlockChapterId", chapter_ids, "ChapterDefinition", allow_empty=True)
        validate_ref(errors, row, sheet, "UnlockTaskId", chapter_task_ids, "ChapterTask", allow_empty=True)
        validate_ref(errors, row, sheet, "VillageNodeId", chapter_node_ids, "ChapterMapNode", allow_empty=True)
        if row.get("Enabled") is not True and row.get("Enabled") is not False:
            errors.append(f"{sheet} row {row['_Row']} Enabled must be true/false")

    for row in data["ChapterTask"]:
        sheet = "ChapterTask"
        validate_ref(errors, row, sheet, "ChapterId", chapter_ids, "ChapterDefinition")
        validate_ref(errors, row, sheet, "TitleTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "DescTextId", language_ids, "LanguageText")
        if as_text(row.get("TaskType")) not in {"Main", "Side"}:
            errors.append(f"{sheet} row {row['_Row']} invalid TaskType")
        if as_text(row.get("AcceptMode")) not in {"Auto", "Manual", "AfterTask"}:
            errors.append(f"{sheet} row {row['_Row']} invalid AcceptMode")
        objective_type = as_text(row.get("ObjectiveType"))
        if objective_type not in {"VisitNode", "ClearWildBoss", "ClearDungeon"}:
            errors.append(f"{sheet} row {row['_Row']} invalid ObjectiveType")
        elif objective_type == "VisitNode":
            validate_ref(errors, row, sheet, "ObjectiveRefId", chapter_node_ids, "ChapterMapNode")
        elif objective_type == "ClearWildBoss":
            validate_ref(errors, row, sheet, "ObjectiveRefId", chapter_wild_ids, "ChapterWildNode")
        elif objective_type == "ClearDungeon":
            validate_ref(errors, row, sheet, "ObjectiveRefId", chapter_dungeon_ids, "ChapterDungeon")
        validate_ref(errors, row, sheet, "RewardDropTableId", drop_table_ids, "DropTable", allow_empty=True)
        validate_ref(errors, row, sheet, "NextTaskId", chapter_task_ids, "ChapterTask", allow_empty=True)
        for task_id in split_ids(row.get("RequiredTaskIds")):
            if task_id not in chapter_task_ids:
                errors.append(f"{sheet} row {row['_Row']} invalid RequiredTaskIds: {task_id}")
        if row.get("Enabled") is not True and row.get("Enabled") is not False:
            errors.append(f"{sheet} row {row['_Row']} Enabled must be true/false")

    for row in data["ChapterMapNode"]:
        sheet = "ChapterMapNode"
        validate_ref(errors, row, sheet, "ChapterId", chapter_ids, "ChapterDefinition")
        validate_ref(errors, row, sheet, "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "DescTextId", language_ids, "LanguageText")
        node_type = as_text(row.get("NodeType"))
        if node_type not in {"Village", "Wild", "Dungeon"}:
            errors.append(f"{sheet} row {row['_Row']} invalid NodeType")
        validate_ref(errors, row, sheet, "UnlockTaskId", chapter_task_ids, "ChapterTask", allow_empty=True)
        if node_type == "Wild":
            validate_ref(errors, row, sheet, "RefId", chapter_wild_ids, "ChapterWildNode")
        elif node_type == "Dungeon":
            validate_ref(errors, row, sheet, "RefId", chapter_dungeon_ids, "ChapterDungeon")
        if row.get("Enabled") is not True and row.get("Enabled") is not False:
            errors.append(f"{sheet} row {row['_Row']} Enabled must be true/false")

    for row in data["ChapterWildNode"]:
        sheet = "ChapterWildNode"
        validate_ref(errors, row, sheet, "ChapterId", chapter_ids, "ChapterDefinition")
        validate_ref(errors, row, sheet, "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "DescTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "EnemyPoolId", chapter_wild_pool_ids, "ChapterWildEnemyPool")
        if int(row.get("TargetEquipmentSlot") or 0) not in {1, 2, 3, 4, 5, 6}:
            errors.append(f"{sheet} row {row['_Row']} invalid TargetEquipmentSlot")
        if row.get("Enabled") is not True and row.get("Enabled") is not False:
            errors.append(f"{sheet} row {row['_Row']} Enabled must be true/false")

    for row in data["ChapterWildEnemyPool"]:
        sheet = "ChapterWildEnemyPool"
        validate_ref(errors, row, sheet, "CharacterModelId", character_ids, "CharacterModel")
        pool_role = as_text(row.get("PoolRole"))
        if pool_role not in {"FamilyNormal", "MonsterFill", "FamilyElite", "FamilyBoss"}:
            errors.append(f"{sheet} row {row['_Row']} invalid PoolRole")
        if as_text(row.get("RowPreference")) not in {"Front", "Back"}:
            errors.append(f"{sheet} row {row['_Row']} invalid RowPreference")
        model = character_by_id.get(as_text(row.get("CharacterModelId")))
        if model:
            is_monster = model.get("IsMonster") is True
            element = as_text(model.get("Element"))
            if pool_role == "FamilyNormal":
                if is_monster:
                    errors.append(f"{sheet} row {row['_Row']} FamilyNormal must use non-monster family character")
                if element not in {"Water", "Fire", "Wind"}:
                    errors.append(f"{sheet} row {row['_Row']} FamilyNormal must use Water/Fire/Wind character")
            elif pool_role == "MonsterFill":
                if not is_monster:
                    errors.append(f"{sheet} row {row['_Row']} MonsterFill must use monster-only character")
            elif pool_role == "FamilyElite":
                if is_monster or element not in {"Light", "Dark"}:
                    errors.append(f"{sheet} row {row['_Row']} FamilyElite must use non-monster Light/Dark family character")
            elif pool_role == "FamilyBoss":
                if is_monster or element not in {"Light", "Dark"}:
                    errors.append(f"{sheet} row {row['_Row']} FamilyBoss must use non-monster Light/Dark family character")

    for row in data["ChapterDungeon"]:
        sheet = "ChapterDungeon"
        validate_ref(errors, row, sheet, "ChapterId", chapter_ids, "ChapterDefinition")
        validate_ref(errors, row, sheet, "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "DescTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "BossEventId", chapter_dungeon_event_ids, "ChapterDungeonEvent", allow_empty=True)
        if row.get("SweepEnabled") is not True and row.get("SweepEnabled") is not False:
            errors.append(f"{sheet} row {row['_Row']} SweepEnabled must be true/false")
        if row.get("Enabled") is not True and row.get("Enabled") is not False:
            errors.append(f"{sheet} row {row['_Row']} Enabled must be true/false")

    for row in data["ChapterDungeonEvent"]:
        sheet = "ChapterDungeonEvent"
        validate_ref(errors, row, sheet, "DungeonId", chapter_dungeon_ids, "ChapterDungeon")
        validate_ref(errors, row, sheet, "TitleTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "DescTextId", language_ids, "LanguageText")
        if as_text(row.get("EventType")) not in {"Story", "Battle", "Treasure", "Rest", "Trap", "Boss"}:
            errors.append(f"{sheet} row {row['_Row']} invalid EventType")
        validate_ref(errors, row, sheet, "EnemyPoolId", chapter_wild_pool_ids, "ChapterWildEnemyPool", allow_empty=True)
        if row.get("Enabled") is not True and row.get("Enabled") is not False:
            errors.append(f"{sheet} row {row['_Row']} Enabled must be true/false")

    for row in data["AutoTowerDefinition"]:
        validate_ref(errors, row, "AutoTowerDefinition", "NameTextId", language_ids, "LanguageText")
        tower_type = as_text(row.get("TowerType"))
        if tower_type not in {"Origin", "Element", "Trial"}:
            errors.append(f"AutoTowerDefinition row {row['_Row']} invalid TowerType")
        element = as_text(row.get("Element"))
        if element and element not in {"Water", "Fire", "Wind", "Light", "Dark"}:
            errors.append(f"AutoTowerDefinition row {row['_Row']} invalid Element")
        unlock_type = as_text(row.get("UnlockType"))
        if unlock_type not in {"Default", "TowerStage"}:
            errors.append(f"AutoTowerDefinition row {row['_Row']} invalid UnlockType")
        unlock_tower_id = as_text(row.get("UnlockTowerId"))
        if unlock_type == "TowerStage" and unlock_tower_id not in auto_tower_ids:
            errors.append(f"AutoTowerDefinition row {row['_Row']} invalid UnlockTowerId: {unlock_tower_id}")
        rule_type = as_text(row.get("RuleType"))
        if rule_type not in {"None", "OriginRecover", "ElementCounterBuff"}:
            errors.append(f"AutoTowerDefinition row {row['_Row']} invalid RuleType")
        if as_text(row.get("RuleElement")) and as_text(row.get("RuleElement")) not in {"Water", "Fire", "Wind", "Light", "Dark"}:
            errors.append(f"AutoTowerDefinition row {row['_Row']} invalid RuleElement")
        if as_text(row.get("RewardMode")) not in {"Origin", "Element", "Trial"}:
            errors.append(f"AutoTowerDefinition row {row['_Row']} invalid RewardMode")
        if row.get("Enabled") is not True and row.get("Enabled") is not False:
            errors.append(f"AutoTowerDefinition row {row['_Row']} Enabled must be true/false")

    for row in data["InitialPlayerData"]:
        data_type = as_text(row.get("DataType"))
        ref_id = as_text(row.get("RefId"))
        if data_type == "Character":
            validate_ref(errors, row, "InitialPlayerData", "RefId", character_ids, "CharacterModel")
            model = character_by_id.get(ref_id)
            if model is not None and model.get("IsMonster") is True:
                errors.append(f"InitialPlayerData row {row['_Row']} cannot grant monster model")
            if model is not None and model.get("PlayerObtainable") is not True:
                errors.append(f"InitialPlayerData row {row['_Row']} must grant PlayerObtainable model")
        if data_type == "RandomCharacter":
            for model_id in split_ids(ref_id):
                validate_ref(errors, row, "InitialPlayerData", "RefId", character_ids, "CharacterModel")
                model = character_by_id.get(model_id)
                if model is not None and model.get("IsMonster") is True:
                    errors.append(f"InitialPlayerData row {row['_Row']} random grant cannot include monster model")
                if model is not None and model.get("PlayerObtainable") is not True:
                    errors.append(f"InitialPlayerData row {row['_Row']} random grant must use PlayerObtainable model")
        if data_type == "StackableItem":
            validate_ref(errors, row, "InitialPlayerData", "RefId", stackable_item_ids, "StackableItemDefinition")

    exp_levels = {int(row.get("Level")) for row in data["CharacterExp"] if not is_blank(row.get("Level"))}
    tower_stages = {int(row.get("StageId")) for row in data["TowerStage"] if not is_blank(row.get("StageId"))}
    max_character_level = 60
    for row in data["GlobalConfig"]:
        if as_text(row.get("Id")) == "MaxCharacterLevel" and not is_blank(row.get("Value")):
            max_character_level = int(row.get("Value"))
            break
    if exp_levels != set(range(1, max_character_level + 1)):
        errors.append(f"CharacterExp must cover levels 1-{max_character_level}")
    if tower_stages != set(range(1, 301)):
        errors.append("TowerStage must cover stages 1-300")

    origin_boss_equipment_qualities = {
        as_text(row.get("QualityId"))
        for row in data["DropTable"]
        if as_text(row.get("DropType")) == "InscriptionBook"
        and as_text(row.get("DropTableId")).startswith("drop_stage_set_origin_boss_")
    }
    for quality_id in {"GREEN", "BLUE", "PURPLE", "ORANGE"}:
        if quality_id not in origin_boss_equipment_qualities:
            errors.append(f"Origin tower boss equipment drops must include {quality_id}")

    return errors


def normalize_export_row(sheet_name, row):
    if sheet_name == "InitialPlayerData":
        for field in ["Level", "TeamSlot", "Column"]:
            if row.get(field) == "":
                row[field] = 0


def export_json(data, output_dir):
    output_dir.mkdir(parents=True, exist_ok=True)
    manifest = []
    for sheet_name in REQUIRED_SHEETS:
        rows = []
        for row in get_export_rows(data, sheet_name):
            clean = {key: value for key, value in row.items() if key not in {"_Row", "Comment"}}
            normalize_export_row(sheet_name, clean)
            rows.append(clean)
        file_name = re.sub(r"(?<!^)([A-Z])", r"_\1", sheet_name).lower() + ".json"
        out_path = output_dir / file_name
        write_json_with_retry(out_path, rows)
        manifest.append({"sheet": sheet_name, "file": file_name, "rows": len(rows)})
    write_json_with_retry(output_dir / "manifest.json", manifest)


def write_json_with_retry(out_path, rows):
    content = json.dumps(rows, ensure_ascii=False, indent=2) + "\n"
    last_error = None
    for attempt in range(5):
        try:
            with out_path.open("w", encoding="utf-8", newline="\n") as handle:
                handle.write(content)
            return
        except OSError as error:
            last_error = error
            time.sleep(0.2 * (attempt + 1))
    raise last_error


def get_export_rows(data, sheet_name):
    if sheet_name == "CharacterModel":
        return [row for row in data[sheet_name] if row.get("Enabled") is True]
    if sheet_name == "CharacterInitRange":
        enabled_ids = {
            "init_" + as_text(row.get("Id"))
            for row in data["CharacterModel"]
            if row.get("Enabled") is True and not is_blank(row.get("Id"))
        }
        return [row for row in data[sheet_name] if as_text(row.get("Id")) in enabled_ids]
    if sheet_name == "CharacterAptitudeRange":
        enabled_ids = {
            "apt_" + as_text(row.get("Id"))
            for row in data["CharacterModel"]
            if row.get("Enabled") is True and not is_blank(row.get("Id"))
        }
        return [row for row in data[sheet_name] if as_text(row.get("Id")) in enabled_ids]
    return data[sheet_name]


def main():
    parser = argparse.ArgumentParser(description="Export and validate MVP game data.")
    parser.add_argument("--input", default=str(DEFAULT_INPUT), help="Input xlsx path")
    parser.add_argument("--output", default=str(DEFAULT_OUTPUT), help="JSON output directory")
    parser.add_argument("--unity-output", default="", help="Extra output directory for Unity Resources")
    parser.add_argument("--validate-only", action="store_true", help="Validate only")
    args = parser.parse_args()

    input_path = Path(args.input)
    if not input_path.exists():
        print(f"input file does not exist: {input_path}", file=sys.stderr)
        return 1

    data = read_workbook(input_path)
    errors = validate_all(data)
    if errors:
        print("validation failed:", file=sys.stderr)
        for error in errors:
            print("- " + error, file=sys.stderr)
        return 1

    if args.validate_only:
        print("validation passed")
        return 0

    export_json(data, Path(args.output))
    print(f"exported: {args.output}")
    if args.unity_output:
        export_json(data, Path(args.unity_output))
        print(f"exported Unity Resources: {args.unity_output}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

