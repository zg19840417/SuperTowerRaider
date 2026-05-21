from __future__ import annotations

import re
import time
import zipfile
from pathlib import Path
from tempfile import NamedTemporaryFile

from openpyxl import load_workbook

import build_game_data_mvp as rules


DEFAULT_INPUT = Path("docs/数据表/templates/GameData_MVP.xlsx")


class SkillOwner:
    def __init__(self, family_name="", profession="", element=""):
        self.family_name = family_name
        self.profession = profession
        self.element = element


def header_map(sheet):
    return {str(cell.value): index + 1 for index, cell in enumerate(sheet[1])}


def cell_text(row, headers, name):
    index = headers.get(name)
    if not index:
        return ""
    return "" if row[index - 1].value is None else str(row[index - 1].value)


def set_cell(row, headers, name, value):
    index = headers.get(name)
    if index:
        row[index - 1].value = value


def split_ids(value):
    return [item.strip() for item in str(value or "").split(",") if item.strip()]


def strip_existing_action_intro(desc):
    text = str(desc or "").strip()
    removed = 0
    while text and removed < 3:
        first, rest = rules.split_first_sentence(text)
        if first and rules.has_action_intro(text):
            text = rest
            removed += 1
            continue
        break
    return text or str(desc or "").strip()


def build_skill_owner_map(character_sheet, language_by_id):
    headers = header_map(character_sheet)
    result = {}
    for row in character_sheet.iter_rows(min_row=2):
        if str(cell_text(row, headers, "Enabled")).lower() != "true":
            continue
        model_id = cell_text(row, headers, "Id")
        family_key = rules.family_key_from_skill_id(model_id.replace("char_", "skill_") + "_1")
        if not family_key:
            family_key = str(model_id).removeprefix("char_sw_")
            for prefix in ("water_", "fire_", "wind_", "light_", "dark_"):
                if family_key.startswith(prefix):
                    family_key = family_key[len(prefix):]
                    break
        family_name = rules.translate_family_key_zh(family_key)
        if not family_name or family_name == "复刻角色":
            family_name = language_by_id.get(cell_text(row, headers, "NameTextId"), "")
        owner = SkillOwner(
            family_name,
            cell_text(row, headers, "Profession"),
            cell_text(row, headers, "Element"),
        )
        for field in ("TemplateSkillIds", "GuaranteedSkillIds"):
            for skill_id in split_ids(cell_text(row, headers, field)):
                result.setdefault(skill_id, owner)
    return result


def family_key_from_character_model_id(model_id):
    family_key = str(model_id or "").removeprefix("char_sw_")
    for prefix in ("water_", "fire_", "wind_", "light_", "dark_"):
        if family_key.startswith(prefix):
            return family_key[len(prefix):]
    return family_key


def refresh_contaminated_character_names(character_sheet, language_by_id, language_rows_by_id, language_headers):
    headers = header_map(character_sheet)
    changed = 0
    for row in character_sheet.iter_rows(min_row=2):
        if str(cell_text(row, headers, "Enabled")).lower() != "true":
            continue
        text_id = cell_text(row, headers, "NameTextId")
        old_name = language_by_id.get(text_id, "")
        if "异界" not in old_name and "复刻角色" not in old_name:
            continue
        new_name = rules.translate_family_key_zh(family_key_from_character_model_id(cell_text(row, headers, "Id")))
        if not new_name or "异界" in new_name or "复刻角色" in new_name:
            continue
        if text_id in language_rows_by_id:
            set_cell(language_rows_by_id[text_id], language_headers, "ZhCN", new_name)
            language_by_id[text_id] = new_name
            changed += 1
    return changed


def skill_slot_index(skill_id):
    match = re.search(r"_([123])$", str(skill_id or ""))
    return int(match.group(1)) if match else 1


def save_workbook_safely(workbook, output_path):
    with NamedTemporaryFile(delete=False, suffix=".xlsx", dir=output_path.parent) as temp_file:
        temp_path = Path(temp_file.name)
    try:
        workbook.save(temp_path)
        if not zipfile.is_zipfile(temp_path):
            raise RuntimeError(f"Saved workbook is not a valid xlsx: {temp_path}")
        with zipfile.ZipFile(temp_path) as archive:
            bad_member = archive.testzip()
            if bad_member:
                raise RuntimeError(f"Saved workbook has a corrupt member: {bad_member}")
        for attempt in range(6):
            try:
                temp_path.replace(output_path)
                break
            except PermissionError:
                if attempt == 5:
                    raise
                time.sleep(0.5 * (attempt + 1))
    finally:
        if temp_path.exists():
            temp_path.unlink()


def main():
    workbook = load_workbook(DEFAULT_INPUT)
    language_sheet = workbook["LanguageText"]
    skill_sheet = workbook["Skill"]
    character_sheet = workbook["CharacterModel"]

    language_headers = header_map(language_sheet)
    skill_headers = header_map(skill_sheet)
    language_by_id = {}
    language_rows_by_id = {}
    for row in language_sheet.iter_rows(min_row=2):
        text_id = cell_text(row, language_headers, "Id")
        language_by_id[text_id] = cell_text(row, language_headers, "ZhCN")
        language_rows_by_id[text_id] = row

    changed_character_names = refresh_contaminated_character_names(
        character_sheet,
        language_by_id,
        language_rows_by_id,
        language_headers,
    )
    owner_by_skill = build_skill_owner_map(character_sheet, language_by_id)
    changed_names = 0
    changed_descs = 0

    for row in skill_sheet.iter_rows(min_row=2):
        skill_id = cell_text(row, skill_headers, "Id")
        if not skill_id:
            continue
        name_text_id = cell_text(row, skill_headers, "NameTextId")
        desc_text_id = cell_text(row, skill_headers, "DescTextId")
        old_name = language_by_id.get(name_text_id, "")
        old_desc = language_by_id.get(desc_text_id, "")
        base_desc = strip_existing_action_intro(old_desc)
        owner = owner_by_skill.get(skill_id) or SkillOwner(
            rules.translate_family_key_zh(rules.family_key_from_skill_id(skill_id)),
            "",
            "",
        )
        legacy_owner = rules.LEGACY_SKILL_OWNER_BY_KEY.get(rules.family_key_from_skill_id(skill_id))
        if (
            skill_id.startswith("skill_sw_")
            and not skill_id.startswith("skill_sw_auto_")
            and not rules.element_from_skill_id(skill_id)
            and legacy_owner
        ):
            owner = SkillOwner(*legacy_owner)
        family_zh = owner.family_name
        new_name = rules.build_evocative_skill_name(
            skill_id,
            old_name,
            family_zh,
            skill_slot_index(skill_id),
            cell_text(row, skill_headers, "SkillCategory"),
            cell_text(row, skill_headers, "SkillType"),
            cell_text(row, skill_headers, "TargetType"),
            cell_text(row, skill_headers, "EffectIds"),
            [],
        )
        if new_name != old_name and name_text_id in language_rows_by_id:
            set_cell(language_rows_by_id[name_text_id], language_headers, "ZhCN", new_name)
            language_by_id[name_text_id] = new_name
            changed_names += 1
        intro = rules.skill_action_sentence(
            skill_id,
            new_name,
            family_zh,
            cell_text(row, skill_headers, "SkillCategory"),
            cell_text(row, skill_headers, "SkillType"),
            cell_text(row, skill_headers, "TargetType"),
            cell_text(row, skill_headers, "EffectIds"),
            cell_text(row, skill_headers, "Mechanics"),
            [],
            owner.profession,
            owner.element,
        )
        new_desc = rules.prepend_skill_action_intro(base_desc, intro)
        if new_desc != old_desc and desc_text_id in language_rows_by_id:
            set_cell(language_rows_by_id[desc_text_id], language_headers, "ZhCN", new_desc)
            language_by_id[desc_text_id] = new_desc
            changed_descs += 1

    save_workbook_safely(workbook, DEFAULT_INPUT)
    print(f"角色名更新：{changed_character_names}")
    print(f"技能名更新：{changed_names}")
    print(f"技能描述更新：{changed_descs}")


if __name__ == "__main__":
    main()
