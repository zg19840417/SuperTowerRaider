import argparse
import json
import re
import sys
from pathlib import Path

from openpyxl import load_workbook


REQUIRED_SHEETS = [
    "LanguageText",
    "GlobalConfig",
    "CharacterModel",
    "CharacterInitRange",
    "CharacterAptitudeRange",
    "CharacterRatingWeight",
    "CharacterExp",
    "Skill",
    "OriginalFinalFormReference",
    "SkillEffect",
    "InscriptionBookQuality",
    "InscriptionBook",
    "InscriptionResonance",
    "TowerStage",
    "TowerPowerTarget",
    "TowerSubStage",
    "EnemyLevelStatMultiplier",
    "TowerBossCharacterReward",
    "TowerEnemyPool",
    "BossGroup",
    "DungeonDefinition",
    "DungeonStage",
    "DungeonEncounter",
    "DungeonEnemyGroup",
    "DropTable",
    "InitialPlayerData",
]

DEFAULT_INPUT = Path("docs/数据表/templates/GameData_MVP.xlsx")
DEFAULT_OUTPUT = Path("generated/game-data/mvp")

CORE_EFFECT_KEYWORDS = [
    ("effect_spd_down_30", ("降低速度", "速度减少", "减速")),
    ("effect_atk_down_30", ("降低攻击", "攻击减少")),
    ("effect_vulnerable_30", ("降低防御", "破防", "易伤", "烙印")),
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
        "CharacterInitRange": ["Id"],
        "CharacterAptitudeRange": ["Id"],
        "CharacterRatingWeight": ["Id"],
        "CharacterExp": ["Level"],
        "Skill": ["Id"],
        "OriginalFinalFormReference": ["CharacterModelId", "SkillSlot"],
        "SkillEffect": ["Id"],
        "InscriptionBookQuality": ["Id"],
        "InscriptionBook": ["Id"],
        "InscriptionResonance": ["Id"],
        "TowerStage": ["StageId"],
        "TowerPowerTarget": ["StageId"],
        "TowerSubStage": ["StageId", "SubStageIndex"],
        "EnemyLevelStatMultiplier": ["Level"],
        "TowerBossCharacterReward": ["StageId"],
        "TowerEnemyPool": ["PoolId", "CharacterModelId"],
        "BossGroup": ["GroupId", "SlotIndex"],
        "DungeonDefinition": ["Id"],
        "DungeonStage": ["DungeonId", "StageIndex"],
        "DungeonEncounter": ["DungeonId", "StageIndex", "SubStageIndex"],
        "DungeonEnemyGroup": ["GroupId", "SlotIndex"],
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
    inscription_resonance_ids = id_set(data, "InscriptionResonance")
    drop_table_ids = id_set(data, "DropTable", "DropTableId")
    dungeon_ids = id_set(data, "DungeonDefinition")
    dungeon_stage_keys = {
        (as_text(row.get("DungeonId")), int(row.get("StageIndex") or 0))
        for row in data["DungeonStage"]
    }
    dungeon_group_ids = id_set(data, "DungeonEnemyGroup", "GroupId")

    for row in data["CharacterModel"]:
        sheet = "CharacterModel"
        validate_ref(errors, row, sheet, "PrefixTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, sheet, "DescTextId", language_ids, "LanguageText")
        if as_text(row.get("IsMonster")).lower() not in {"true", "false"} and not isinstance(row.get("IsMonster"), bool):
            errors.append(f"{sheet} row {row['_Row']} IsMonster must be true/false")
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
        chances = split_ids(row.get("SkillRollChances"))
        if chances and len(chances) != len(template_ids):
            errors.append(f"{sheet} row {row['_Row']} SkillRollChances count mismatch")
        for chance in chances:
            try:
                value = int(chance)
                if value != 100:
                    errors.append(f"{sheet} row {row['_Row']} SkillRollChances must be 100")
            except ValueError:
                errors.append(f"{sheet} row {row['_Row']} invalid SkillRollChance: {chance}")
        first_skill = skill_by_id.get(template_ids[0]) if template_ids else None
        if template_ids and first_skill and first_skill.get("SkillCategory") != "Active":
            errors.append(f"{sheet} row {row['_Row']} first skill should be active")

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
        validate_effect_ref_list(errors, row, sheet, "EffectIds", skill_effect_ids, allow_empty=True)
        if as_text(row.get("SkillTier")) not in {"Basic", "Advanced", "InscriptionBook"}:
            errors.append(f"{sheet} row {row['_Row']} invalid SkillTier")
        if as_text(row.get("SkillCategory")) not in {"Active", "Passive"}:
            errors.append(f"{sheet} row {row['_Row']} invalid SkillCategory")
        if as_text(row.get("AcquireType")) not in {"Common", "Exclusive", "BossOnly", "InscriptionBook"}:
            errors.append(f"{sheet} row {row['_Row']} invalid AcquireType")
        if as_text(row.get("PowerSource")) not in {"Attack", "TargetHp", "Effect", "Passive", "None"}:
            errors.append(f"{sheet} row {row['_Row']} invalid PowerSource")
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
            for effect_id, keywords in CORE_EFFECT_KEYWORDS:
                if effect_id not in effects and any(keyword in desc for keyword in keywords):
                    errors.append(f"{sheet} row {row['_Row']} imported skill desc mentions {effect_id} but EffectIds is missing it")

    for row in data["SkillEffect"]:
        if as_text(row.get("NameTextId")):
            validate_ref(errors, row, "SkillEffect", "NameTextId", language_ids, "LanguageText")
        if as_text(row.get("EffectKind")) not in {"Buff", "Debuff", "Effect"}:
            errors.append(f"SkillEffect row {row['_Row']} invalid EffectKind")

    for row in data["TowerStage"]:
        validate_ref(errors, row, "TowerStage", "MonsterDropTableId", drop_table_ids, "DropTable")
        validate_ref(errors, row, "TowerStage", "BossDropTableId", drop_table_ids, "DropTable")

    for row in data["EnemyLevelStatMultiplier"]:
        validate_positive(errors, row, "EnemyLevelStatMultiplier", "Level")
        validate_positive(errors, row, "EnemyLevelStatMultiplier", "HpMultiplier")
        validate_positive(errors, row, "EnemyLevelStatMultiplier", "AtkMultiplier")

    for row in data["TowerBossCharacterReward"]:
        validate_positive(errors, row, "TowerBossCharacterReward", "StageId")
        validate_ref(errors, row, "TowerBossCharacterReward", "CharacterModelId", character_ids, "CharacterModel")
        model = character_by_id.get(as_text(row.get("CharacterModelId")))
        if model is not None and model.get("IsMonster") is True:
            errors.append(f"TowerBossCharacterReward row {row['_Row']} cannot reward monster model")

    pool_counts = {}
    pool_professions = {}
    pool_elements = {}
    for row in data["TowerEnemyPool"]:
        validate_ref(errors, row, "TowerEnemyPool", "CharacterModelId", character_ids, "CharacterModel")
        pool_id = as_text(row.get("PoolId"))
        model = character_by_id.get(as_text(row.get("CharacterModelId")))
        if model is None:
            continue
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
        for element in ["Water", "Fire", "Wind"]:
            if element not in pool_elements.get(pool_id, set()):
                errors.append(f"TowerEnemyPool {pool_id} missing element {element}")

    boss_groups = {}
    boss_slots = set()
    for row in data["BossGroup"]:
        validate_ref(errors, row, "BossGroup", "CharacterModelId", character_ids, "CharacterModel")
        group_id = as_text(row.get("GroupId"))
        slot = (group_id, as_text(row.get("Row")), int(row.get("Column", 0)))
        if slot in boss_slots:
            errors.append(f"BossGroup duplicate position: {slot}")
        boss_slots.add(slot)
        model = character_by_id.get(as_text(row.get("CharacterModelId")))
        if model is not None and as_text(model.get("Element")) not in {"Light", "Dark"}:
            errors.append(f"BossGroup row {row['_Row']} must use Light/Dark boss template")
        boss_groups[group_id] = boss_groups.get(group_id, 0) + 1
    for group_id, count in boss_groups.items():
        if count <= 0:
            errors.append(f"BossGroup {group_id} needs at least one unit")

    for row in data["DungeonDefinition"]:
        validate_ref(errors, row, "DungeonDefinition", "NameTextId", language_ids, "LanguageText")
        if as_text(row.get("DungeonType")) not in {"Inscription", "ElementHub", "ElementTower"}:
            errors.append(f"DungeonDefinition row {row['_Row']} invalid DungeonType")
        if as_text(row.get("RewardMode")) not in {"Repeat", "Progress", "Hub"}:
            errors.append(f"DungeonDefinition row {row['_Row']} invalid RewardMode")

    for row in data["DungeonStage"]:
        validate_ref(errors, row, "DungeonStage", "DungeonId", dungeon_ids, "DungeonDefinition")
        drop_table_id = as_text(row.get("DropTableId"))
        if drop_table_id:
            validate_ref(errors, row, "DungeonStage", "DropTableId", drop_table_ids, "DropTable", allow_empty=True)

    for row in data["DungeonEnemyGroup"]:
        validate_ref(errors, row, "DungeonEnemyGroup", "CharacterModelId", character_ids, "CharacterModel")
        if as_text(row.get("Row")) not in {"Front", "Back"}:
            errors.append(f"DungeonEnemyGroup row {row['_Row']} invalid Row")
        column = int(row.get("Column") or 0)
        if column < 1 or column > 3:
            errors.append(f"DungeonEnemyGroup row {row['_Row']} invalid Column")

    for row in data["DungeonEncounter"]:
        key = (as_text(row.get("DungeonId")), int(row.get("StageIndex") or 0))
        if key not in dungeon_stage_keys:
            errors.append(f"DungeonEncounter row {row['_Row']} missing DungeonStage {key}")
        if as_text(row.get("EncounterType")) not in {"Monster", "Elite", "Boss"}:
            errors.append(f"DungeonEncounter row {row['_Row']} invalid EncounterType")
        validate_ref(errors, row, "DungeonEncounter", "EnemyGroupId", dungeon_group_ids, "DungeonEnemyGroup")

    for row in data["DropTable"]:
        if as_text(row.get("RefId")):
            drop_type = as_text(row.get("DropType"))
            if drop_type == "Character":
                validate_ref(errors, row, "DropTable", "RefId", character_ids, "CharacterModel", allow_empty=True)
                model = character_by_id.get(as_text(row.get("RefId")))
                if model is not None and model.get("IsMonster") is True:
                    errors.append(f"DropTable row {row['_Row']} cannot drop monster model")
            elif drop_type == "InscriptionBook" and as_text(row.get("RefId")) not in {"", "InscriptionBook"}:
                validate_ref(errors, row, "DropTable", "RefId", inscription_book_ids, "InscriptionBook", allow_empty=True)
        if as_text(row.get("QualityId")):
            validate_ref(errors, row, "DropTable", "QualityId", inscription_book_quality_ids, "InscriptionBookQuality", allow_empty=True)

    for row in data["InscriptionBook"]:
        validate_ref(errors, row, "InscriptionBook", "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, "InscriptionBook", "DescTextId", language_ids, "LanguageText")
        validate_ref(errors, row, "InscriptionBook", "QualityId", inscription_book_quality_ids, "InscriptionBookQuality")
        validate_ref(errors, row, "InscriptionBook", "ResonanceId", inscription_resonance_ids, "InscriptionResonance")

    for row in data["InscriptionResonance"]:
        validate_ref(errors, row, "InscriptionResonance", "NameTextId", language_ids, "LanguageText")
        validate_ref(errors, row, "InscriptionResonance", "DescTextId", language_ids, "LanguageText")

    for row in data["InitialPlayerData"]:
        data_type = as_text(row.get("DataType"))
        ref_id = as_text(row.get("RefId"))
        if data_type == "Character":
            validate_ref(errors, row, "InitialPlayerData", "RefId", character_ids, "CharacterModel")
            model = character_by_id.get(ref_id)
            if model is not None and model.get("IsMonster") is True:
                errors.append(f"InitialPlayerData row {row['_Row']} cannot grant monster model")
        if data_type == "RandomCharacter":
            for model_id in split_ids(ref_id):
                validate_ref(errors, row, "InitialPlayerData", "RefId", character_ids, "CharacterModel")
                model = character_by_id.get(model_id)
                if model is not None and model.get("IsMonster") is True:
                    errors.append(f"InitialPlayerData row {row['_Row']} random grant cannot include monster model")

    exp_levels = {int(row.get("Level")) for row in data["CharacterExp"] if not is_blank(row.get("Level"))}
    enemy_multiplier_levels = {int(row.get("Level")) for row in data["EnemyLevelStatMultiplier"] if not is_blank(row.get("Level"))}
    tower_stages = {int(row.get("StageId")) for row in data["TowerStage"] if not is_blank(row.get("StageId"))}
    if exp_levels != set(range(1, 100)):
        errors.append("CharacterExp must cover levels 1-99")
    if enemy_multiplier_levels != set(range(1, 100)):
        errors.append("EnemyLevelStatMultiplier must cover levels 1-99")
    if tower_stages != set(range(1, 100)):
        errors.append("TowerStage must cover stages 1-99")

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
        out_path.write_text(json.dumps(rows, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        manifest.append({"sheet": sheet_name, "file": file_name, "rows": len(rows)})
    (output_dir / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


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

