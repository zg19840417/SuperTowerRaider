from __future__ import annotations

import csv
import json
import re
from collections import Counter
from pathlib import Path


DATA_DIR = Path("Assets/Resources/GameData/MVP")
REFERENCE_PATH = Path("docs/策划/原作最终形态角色档案.csv")
OUT_PATH = Path("docs/策划/技能复刻问题审计.csv")


def load_json(name: str):
    path = DATA_DIR / (name if name.endswith(".json") else f"{name}.json")
    with path.open("r", encoding="utf-8-sig") as handle:
        return json.load(handle)


def split_ids(value: str) -> list[str]:
    return [item.strip() for item in str(value or "").split(",") if item.strip()]


def read_reference_rows() -> list[dict[str, str]]:
    with REFERENCE_PATH.open("r", encoding="utf-8-sig", newline="") as handle:
        return list(csv.DictReader(handle))


def read_skill_slot_text(row: dict[str, str], slot: int) -> str:
    return row.get(f"OriginalSkill{slot}", "") or ""


def local_skill_for_slot(character: dict, skills: dict[str, dict], slot: int) -> dict | None:
    ids = split_ids(character.get("TemplateSkillIds"))
    if slot - 1 >= len(ids):
        return None
    return skills.get(ids[slot - 1])


def has_mechanic(skill: dict | None, mechanic: str) -> bool:
    if not skill:
        return False
    return mechanic in split_ids(skill.get("Mechanics"))


def has_any_mechanic(skill: dict | None, mechanics: set[str]) -> bool:
    if not skill:
        return False
    return bool(set(split_ids(skill.get("Mechanics"))).intersection(mechanics))


def has_skill_type(skill: dict | None, skill_types: set[str]) -> bool:
    return bool(skill and str(skill.get("SkillType") or "") in skill_types)


def has_effect(skill: dict | None, effect_id: str) -> bool:
    if not skill:
        return False
    for token in split_ids(skill.get("EffectIds")):
        base = token.split(":", 1)[-1].split("@", 1)[0]
        if base == effect_id:
            return True
    return False


def has_param(skill: dict | None, key: str) -> bool:
    if not skill:
        return False
    for item in str(skill.get("MechanicParams") or "").split(";"):
        if item.split("=", 1)[0].strip() == key:
            return True
    return False


def hit_count_from_original(text: str) -> int:
    lower = str(text or "").lower()
    ignored_phrases = [
        "threat state",
        "single-target skill",
        "accumulates up to",
        "up to 5 times",
        "each time an enemy gains a turn",
        "whenever an ally's attack bar decreases",
        "every time you use",
        "accumulate 7 hits",
        "supportive fire",
    ]
    if any(phrase in lower for phrase in ignored_phrases):
        return 1

    patterns = [
        r"attacks? [^.|;]*?(\d+)\s*to\s*(\d+)\s*times",
        r"attacks? [^.|;]*?several times[^.|;]*?up to\s*(\d+)\s*times",
        r"attacks? [^.|;]*?up to\s*(\d+)\s*times",
        r"attacks? [^.|;]*?(\d+)\s*times",
        r"summons? [^.|;]*?to attack [^.|;]*?(\d+)\s*to\s*(\d+)\s*times",
        r"hurls? [^.|;]*?to attack [^.|;]*?(\d+)\s*times",
        r"inflicts damage (\d+)\s*times",
        r"number of strikes will increase up to\s*(\d+)\s*hits",
        r"(\d+)\s*hits",
        r"rapidly throws (\d+)",
        r"throws (\d+)",
        r"(\d+) axes",
    ]
    for pattern in patterns:
        match = re.search(pattern, lower)
        if match:
            values = [int(item) for item in match.groups() if item]
            return max(values) if values else 1
    return 1


def mechanic_hit_count(skill: dict | None) -> int:
    if not skill:
        return 1
    params = str(skill.get("MechanicParams") or "")
    if has_mechanic(skill, "MultiHitIndependent"):
        match = re.search(r"(?:^|;)hits=([0-9]+)", params)
        return int(match.group(1)) if match else 1
    if str(skill.get("SkillType") or "") == "PassiveSwWindVagabondWave":
        match = re.search(r"(?:^|;)assist_hits=([0-9]+)", params)
        return int(match.group(1)) if match else 1
    return 1


def add_issue(issues: list[dict], issue: str, severity: str, row: dict, slot: int, skill: dict | None, detail: str):
    issues.append(
        {
            "Severity": severity,
            "Issue": issue,
            "CharacterModelId": row.get("CharacterModelId", ""),
            "OriginalMonsterName": row.get("OriginalMonsterName", ""),
            "QualityId": row.get("QualityId", ""),
            "Profession": row.get("Profession", ""),
            "PlayerObtainable": row.get("PlayerObtainable", ""),
            "EnemyPoolEligible": row.get("EnemyPoolEligible", ""),
            "Slot": slot,
            "OriginalSkill": row.get(f"OriginalSkill{slot}", ""),
            "LocalSkillId": skill.get("Id", "") if skill else "",
            "LocalSkillType": skill.get("SkillType", "") if skill else "",
            "LocalMechanics": skill.get("Mechanics", "") if skill else "",
            "LocalEffectIds": skill.get("EffectIds", "") if skill else "",
            "Detail": detail,
        }
    )


def audit() -> int:
    characters = {row["Id"]: row for row in load_json("character_model")}
    skills = {row["Id"]: row for row in load_json("skill")}
    rows = read_reference_rows()

    issues: list[dict] = []
    for row in rows:
        if row.get("Enabled") != "True" and row.get("Enabled") != "true":
            continue
        if row.get("PlayerObtainable") not in {"True", "true"} and row.get("EnemyPoolEligible") not in {"True", "true"}:
            continue
        character = characters.get(row.get("CharacterModelId", ""))
        if not character or str(character.get("IsMonster")).lower() == "true":
            continue

        for slot in (1, 2, 3):
            original = read_skill_slot_text(row, slot)
            if not original:
                continue
            lower = original.lower()
            skill = local_skill_for_slot(character, skills, slot)
            if not skill:
                add_issue(issues, "LOCAL_SKILL_MISSING", "High", row, slot, None, "本地角色槽位缺技能")
                continue

            if "revive" in lower and not has_skill_type(skill, {"PassiveGhost"}):
                add_issue(issues, "REVIVE_NOT_MODELED", "High", row, slot, skill, "原作包含主动复活/复活相关逻辑，本地没有主动复活 SkillType/Mechanic")

            if "soul protection" in lower:
                add_issue(issues, "SOUL_PROTECTION_NOT_MODELED", "High", row, slot, skill, "原作包含 Soul Protection，本地没有对应机制")

            if "bomb" in lower and not has_effect(skill, "effect_bomb"):
                add_issue(issues, "BOMB_NOT_MODELED", "High", row, slot, skill, "原作包含炸弹，本地没有炸弹效果")

            blocks_counterattack = "cannot counterattack" in lower or "can't counterattack" in lower or "cannot attack together or counterattack" in lower
            only_counterattack_modifier = "when counterattacking" in lower and "counterattacks" not in lower and "counterattack for" not in lower
            if ("counterattack" in lower or "counterattacks" in lower) and not blocks_counterattack and not only_counterattack_modifier and not has_any_mechanic(skill, {"CounterState", "CounterAttack"}):
                add_issue(issues, "COUNTERATTACK_NOT_MODELED", "High", row, slot, skill, "原作包含反击状态/反击行为，本地没有对应可执行机制")

            if "ignoring their defense" in lower or "ignore their defense" in lower or "defense is ignored" in lower:
                if not has_any_mechanic(skill, {"IgnoreDefense", "ChanceIgnoreDefense"}):
                    add_issue(issues, "IGNORE_DEFENSE_NOT_MODELED", "High", row, slot, skill, "原作包含无视防御，本地缺 IgnoreDefense/ChanceIgnoreDefense")

            if "ignores all damage reduction" in lower and not has_mechanic(skill, "IgnoreDamageReduction"):
                add_issue(issues, "IGNORE_DAMAGE_REDUCTION_NOT_MODELED", "Medium", row, slot, skill, "原作包含无视减伤，本地缺 IgnoreDamageReduction")

            original_hits = hit_count_from_original(original)
            local_hits = mechanic_hit_count(skill)
            if original_hits >= 2 and local_hits < original_hits:
                add_issue(issues, "MULTI_HIT_NOT_MODELED", "High" if original_hits >= 3 else "Medium", row, slot, skill, f"原作 {original_hits} 段，本地 {local_hits} 段")

            if ("critical hit" in lower or "critical hits" in lower) and "continuous damage" in lower:
                if not has_mechanic(skill, "CritConditionalEffect"):
                    add_issue(issues, "CRIT_CONDITIONAL_DOT_NOT_MODELED", "Medium", row, slot, skill, "原作暴击触发持续伤害，本地没有暴击条件效果机制")

            if ("recovers hp by" in lower or "recovers your hp by" in lower) and "inflicted damage" in lower:
                if not has_mechanic(skill, "LifestealDamage") and not has_skill_type(skill, {"PassiveLifesteal"}):
                    add_issue(issues, "LIFESTEAL_NOT_MODELED", "Medium", row, slot, skill, "原作按造成伤害恢复，本地缺 LifestealDamage")

            if "ally with the lowest hp" in lower and "heal" in lower:
                if not has_mechanic(skill, "HealLowestHpAllyAfterDamage") and str(skill.get("TargetType") or "") != "LowestHpAlly" and not has_param(skill, "ally_heal"):
                    add_issue(issues, "LOWEST_HP_ALLY_HEAL_NOT_MODELED", "High", row, slot, skill, "原作治疗最低血友方，本地缺对应机制")

            glancing_debuff_text = (
                "increase chance of a glancing hit" in lower
                or "increase chance of landing a glancing hit" in lower
                or "increases the enemy's chance to land a glancing hit" in lower
                or "increases the enemy's chances of landing a glancing hit" in lower
                or "increase the enemy's chance of landing a glancing hit" in lower
                or "increases the chance of other allies receiving a glancing hit" in lower
            )
            if glancing_debuff_text and not has_effect(skill, "effect_glancing_1") and not has_skill_type(skill, {"PassiveSwDarkMagePain", "PassiveSwLightMermaidMists", "PassiveSwLightUnicornDazzle"}):
                add_issue(issues, "GLANCING_NOT_MODELED", "Medium", row, slot, skill, "原作包含偏斜/未命中率提升，本地没有偏斜效果")

    OUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    fieldnames = [
        "Severity",
        "Issue",
        "CharacterModelId",
        "OriginalMonsterName",
        "QualityId",
        "Profession",
        "PlayerObtainable",
        "EnemyPoolEligible",
        "Slot",
        "OriginalSkill",
        "LocalSkillId",
        "LocalSkillType",
        "LocalMechanics",
        "LocalEffectIds",
        "Detail",
    ]
    with OUT_PATH.open("w", encoding="utf-8-sig", newline="") as handle:
        writer = csv.DictWriter(handle, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(issues)

    print(f"Audited characters: {len(rows)}")
    print(f"Issues: {len(issues)}")
    print(f"Output: {OUT_PATH}")
    for (severity, issue), count in Counter((item["Severity"], item["Issue"]) for item in issues).most_common():
        print(f"{severity}\t{issue}\t{count}")
    return 1 if issues else 0


if __name__ == "__main__":
    raise SystemExit(audit())
