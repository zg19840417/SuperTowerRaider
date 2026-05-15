from __future__ import annotations

import argparse
import csv
import json
from pathlib import Path


DATA_DIR = Path("Assets/Resources/GameData/MVP")
DEFAULT_OUT = Path("docs/策划/原作最终形态角色档案.csv")
ELEMENTS = {"water": "Water", "fire": "Fire", "wind": "Wind", "light": "Light", "dark": "Dark"}
FAMILY_SLUG_ALIASES = {
    "martialcat": "martial-cat",
    "mysticwitch": "mystic-witch",
}


def load_table(name: str):
    with (DATA_DIR / f"{name}.json").open("r", encoding="utf-8-sig") as handle:
        return json.load(handle)


def load_swarfarm_monsters(path: Path) -> dict[int, dict]:
    if not path.exists():
        return {}
    with path.open("r", encoding="utf-8") as handle:
        rows = json.load(handle)
    return {int(row.get("id") or 0): row for row in rows if row.get("id")}


def load_swarfarm_monster_rows(path: Path) -> list[dict]:
    if not path.exists():
        return []
    with path.open("r", encoding="utf-8") as handle:
        return json.load(handle)


def load_swarfarm_skills(path: Path) -> dict[int, dict]:
    if not path.exists():
        return {}
    with path.open("r", encoding="utf-8") as handle:
        rows = json.load(handle)
    return {int(row.get("id") or 0): row for row in rows if row.get("id")}


def load_swarfarm_families(path: Path) -> dict[str, dict]:
    if not path.exists():
        return {}
    with path.open("r", encoding="utf-8") as handle:
        rows = json.load(handle)
    return {str(row.get("family_key") or ""): row for row in rows if row.get("family_key")}


def text(value) -> str:
    if value is None:
        return ""
    if isinstance(value, bool):
        return "true" if value else "false"
    return str(value)


def skill_summary(skill: dict | None) -> str:
    if not skill:
        return ""
    parts = [
        text(skill.get("OriginalSkillName")),
        f"CD={text(skill.get('OriginalCooldown')) or '0'}",
    ]
    multiplier = text(skill.get("OriginalMultiplierFormula"))
    if multiplier:
        parts.append(f"倍率={multiplier}")
    max_level = text(skill.get("OriginalMaxLevel"))
    if max_level:
        parts.append(f"满级={max_level}")
    level_progress = text(skill.get("OriginalLevelProgress"))
    if level_progress:
        parts.append(f"成长={level_progress}")
    description = text(skill.get("OriginalDescription"))
    if description:
        parts.append(f"效果={description}")
    return " | ".join(parts)


def family_key_from_character_id(character_id: str) -> tuple[str, str]:
    prefix = "char_sw_"
    if not character_id.startswith(prefix):
        return "", ""
    rest = character_id[len(prefix) :]
    for element_key, element_value in ELEMENTS.items():
        element_prefix = f"{element_key}_"
        if rest.startswith(element_prefix):
            family_key = rest[len(element_prefix) :]
            return element_value, family_key
    return "", ""


def skill_ref_from_swarfarm(monster: dict, skill: dict, slot: int) -> dict:
    return {
        "CharacterModelId": "",
        "FamilyKey": str(monster.get("family_key") or ""),
        "Element": str(monster.get("element") or ""),
        "OriginalMonsterId": int(monster.get("id") or 0),
        "OriginalMonsterName": monster.get("name") or "",
        "OriginalBestiarySlug": monster.get("bestiary_slug") or "",
        "SkillSlot": slot,
        "OriginalSkillId": int(skill.get("id") or 0),
        "OriginalSkillName": skill.get("name") or "",
        "OriginalMultiplierFormula": skill.get("multiplier_formula") or "",
        "OriginalCooldown": "" if skill.get("cooltime") is None else int(skill.get("cooltime") or 0),
        "OriginalMaxLevel": int(skill.get("max_level") or 0),
        "OriginalLevelProgress": "|".join(str(item) for item in (skill.get("level_progress_description") or [])),
        "OriginalDescription": skill.get("description") or "",
    }


def fallback_refs_from_swarfarm(character: dict, families: dict[str, dict], skills: dict[int, dict]) -> dict[int, dict]:
    _, family_key = family_key_from_character_id(character.get("Id", ""))
    family = families.get(family_key)
    if not family:
        return {}
    monster = (family.get("elements") or {}).get(character.get("Element"))
    if not monster:
        return {}
    monster["family_key"] = family_key
    selected = {}
    for raw_skill_id in monster.get("skills") or []:
        skill = skills.get(int(raw_skill_id or 0))
        if not skill:
            continue
        slot = int(skill.get("slot") or 0)
        if 1 <= slot <= 3 and slot not in selected:
            selected[slot] = skill_ref_from_swarfarm(monster, skill, slot)
        if len(selected) >= 3:
            break
    return selected


def fallback_refs_from_monster_rows(character: dict, monsters: list[dict], skills: dict[int, dict]) -> dict[int, dict]:
    element, family_key = family_key_from_character_id(character.get("Id", ""))
    if not element or not family_key:
        return {}
    slug_family = FAMILY_SLUG_ALIASES.get(family_key, family_key.replace("_", "-"))
    slug_part = f"-{slug_family}-"
    candidates = [
        monster
        for monster in monsters
        if monster.get("element") == element and slug_part in str(monster.get("bestiary_slug") or "")
    ]
    if not candidates:
        return {}
    terminal = [monster for monster in candidates if not monster.get("awakens_to")]
    final_monster = max(terminal or candidates, key=lambda item: int(item.get("awaken_level") or 0))
    final_monster["family_key"] = family_key
    selected = {}
    for raw_skill_id in final_monster.get("skills") or []:
        skill = skills.get(int(raw_skill_id or 0))
        if not skill:
            continue
        slot = int(skill.get("slot") or 0)
        if 1 <= slot <= 3 and slot not in selected:
            selected[slot] = skill_ref_from_swarfarm(final_monster, skill, slot)
        if len(selected) >= 3:
            break
    return selected


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Export a reusable original-final-form character reference archive."
    )
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT)
    parser.add_argument(
        "--swarfarm-monsters",
        type=Path,
        default=Path("generated/audit/original_vs_current/swarfarm_monsters.json"),
    )
    parser.add_argument(
        "--swarfarm-skills",
        type=Path,
        default=Path("generated/audit/original_vs_current/swarfarm_skills.json"),
    )
    parser.add_argument(
        "--swarfarm-families",
        type=Path,
        default=Path("generated/audit/original_vs_current/swarfarm_family_imports.json"),
    )
    args = parser.parse_args()

    characters = load_table("character_model")
    init_ranges = {row["Id"]: row for row in load_table("character_init_range")}
    apt_ranges = {row["Id"]: row for row in load_table("character_aptitude_range")}
    references = load_table("original_final_form_reference")
    swarfarm_monster_rows = load_swarfarm_monster_rows(args.swarfarm_monsters)
    swarfarm_monsters = {int(row.get("id") or 0): row for row in swarfarm_monster_rows if row.get("id")}
    swarfarm_skills = load_swarfarm_skills(args.swarfarm_skills)
    swarfarm_families = load_swarfarm_families(args.swarfarm_families)

    refs_by_character: dict[str, dict[int, dict]] = {}
    for row in references:
        refs_by_character.setdefault(row["CharacterModelId"], {})[int(row["SkillSlot"])] = row

    fieldnames = [
        "CharacterModelId",
        "Enabled",
        "PlayerObtainable",
        "EnemyPoolEligible",
        "FamilyKey",
        "Element",
        "QualityId",
        "Profession",
        "RoleType",
        "RecommendedInscriptionStats",
        "OriginalMonsterId",
        "OriginalMonsterName",
        "OriginalBestiarySlug",
        "OriginalReferenceSource",
        "OriginalAwakenLevel",
        "OriginalCanAwaken",
        "OriginalNaturalStars",
        "OriginalBaseStars",
        "OriginalArchetype",
        "OriginalBaseHp",
        "OriginalBaseAtk",
        "OriginalBaseDef",
        "OriginalSpeed",
        "OriginalCritRate",
        "OriginalCritDamage",
        "OriginalAccuracy",
        "OriginalResistance",
        "OriginalMaxHp",
        "OriginalMaxAtk",
        "OriginalMaxDef",
        "LocalLevel1Hp",
        "LocalLevel1Atk",
        "LocalSpeed",
        "LocalCritRate",
        "LocalCritDamage",
        "LocalAccuracy",
        "LocalResistance",
        "LocalLevel60Hp",
        "LocalLevel60Atk",
        "LocalLevel60Speed",
        "OriginalSkill1",
        "OriginalSkill2",
        "OriginalSkill3",
        "LocalSkillIds",
    ]

    rows = []
    for character in sorted(characters, key=lambda item: item["Id"]):
        refs = refs_by_character.get(character["Id"], {})
        reference_source = "OriginalFinalFormReference" if refs else ""
        if not refs:
            refs = fallback_refs_from_swarfarm(character, swarfarm_families, swarfarm_skills)
            if refs:
                reference_source = "SwarfarmFamilyImportFallback"
        if not refs:
            refs = fallback_refs_from_monster_rows(character, swarfarm_monster_rows, swarfarm_skills)
            if refs:
                reference_source = "SwarfarmMonsterSlugFallback"
        first_ref = refs.get(1) or refs.get(2) or refs.get(3) or {}
        monster = swarfarm_monsters.get(int(first_ref.get("OriginalMonsterId") or 0), {})
        init = init_ranges.get(character.get("InitRangeId"), {})
        apt = apt_ranges.get(character.get("AptitudeRangeId"), {})
        rows.append(
            {
                "CharacterModelId": character.get("Id", ""),
                "Enabled": character.get("Enabled", ""),
                "PlayerObtainable": character.get("PlayerObtainable", ""),
                "EnemyPoolEligible": character.get("EnemyPoolEligible", ""),
                "FamilyKey": first_ref.get("FamilyKey", ""),
                "Element": character.get("Element", ""),
                "QualityId": character.get("QualityId", ""),
                "Profession": character.get("Profession", ""),
                "RoleType": character.get("RoleType", ""),
                "RecommendedInscriptionStats": character.get("RecommendedInscriptionStats", ""),
                "OriginalMonsterId": first_ref.get("OriginalMonsterId", ""),
                "OriginalMonsterName": first_ref.get("OriginalMonsterName", ""),
                "OriginalBestiarySlug": first_ref.get("OriginalBestiarySlug", ""),
                "OriginalReferenceSource": reference_source,
                "OriginalAwakenLevel": monster.get("awaken_level", ""),
                "OriginalCanAwaken": monster.get("can_awaken", ""),
                "OriginalNaturalStars": monster.get("natural_stars", ""),
                "OriginalBaseStars": monster.get("base_stars", ""),
                "OriginalArchetype": monster.get("archetype", ""),
                "OriginalBaseHp": monster.get("base_hp", ""),
                "OriginalBaseAtk": monster.get("base_attack", ""),
                "OriginalBaseDef": monster.get("base_defense", ""),
                "OriginalSpeed": monster.get("speed", ""),
                "OriginalCritRate": monster.get("crit_rate", ""),
                "OriginalCritDamage": monster.get("crit_damage", ""),
                "OriginalAccuracy": monster.get("accuracy", ""),
                "OriginalResistance": monster.get("resistance", ""),
                "OriginalMaxHp": monster.get("max_lvl_hp", ""),
                "OriginalMaxAtk": monster.get("max_lvl_attack", ""),
                "OriginalMaxDef": monster.get("max_lvl_defense", ""),
                "LocalLevel1Hp": init.get("HpMax", ""),
                "LocalLevel1Atk": init.get("AtkMax", ""),
                "LocalSpeed": init.get("SpdMax", ""),
                "LocalCritRate": init.get("CritRateMax", ""),
                "LocalCritDamage": init.get("CritDamageMax", ""),
                "LocalAccuracy": init.get("AccuracyMax", ""),
                "LocalResistance": init.get("ResistanceMax", ""),
                "LocalLevel60Hp": apt.get("HpAptMax", ""),
                "LocalLevel60Atk": apt.get("AtkAptMax", ""),
                "LocalLevel60Speed": character.get("CodexMaxSpd", ""),
                "OriginalSkill1": skill_summary(refs.get(1)),
                "OriginalSkill2": skill_summary(refs.get(2)),
                "OriginalSkill3": skill_summary(refs.get(3)),
                "LocalSkillIds": character.get("TemplateSkillIds", ""),
            }
        )

    args.out.parent.mkdir(parents=True, exist_ok=True)
    with args.out.open("w", encoding="utf-8-sig", newline="") as handle:
        writer = csv.DictWriter(handle, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(rows)

    print(f"Wrote {len(rows)} rows to {args.out}")
    print(f"Rows with original references: {sum(1 for row in rows if row['OriginalMonsterId'])}")
    print(f"Rows without original references: {sum(1 for row in rows if not row['OriginalMonsterId'])}")
    print(
        "Rows filled by fallback: "
        f"{sum(1 for row in rows if row['OriginalReferenceSource'].endswith('Fallback'))}"
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
