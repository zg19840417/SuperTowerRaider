import json
import re
import sys
from pathlib import Path


LOGIC_START_MARKERS = (
    "攻击",
    "恢复",
    "强化",
    "干扰",
    "被动",
    "获得",
    "施加",
    "附加",
    "降低",
    "驱散",
    "清除",
    "连续",
    "按",
    "造成",
    "触发",
    "全队",
    "有",
    "影响",
    "用",
    "投掷",
    "召唤",
    "强力攻击",
    "赋予",
    "自身",
    "为",
)

ELEMENT_WORDS = {
    "water": {"水光", "水色祝福", "寒流"},
    "fire": {"火光", "火色祝福", "烈焰"},
    "wind": {"清风", "风之祝福", "风息"},
    "light": {"圣光", "圣光祝福", "光辉"},
    "dark": {"暗影", "暗影祝福", "暗潮"},
}


def load_json(path):
    return json.loads(Path(path).read_text(encoding="utf-8"))


def first_sentence(text):
    value = str(text or "").strip()
    if not value:
        return ""
    return re.split(r"[。！？!?]", value, maxsplit=1)[0].strip()


def main():
    root = Path(__file__).resolve().parents[1]
    language_rows = load_json(root / "Assets/Resources/GameData/MVP/language_text.json")
    skill_rows = load_json(root / "Assets/Resources/GameData/MVP/skill.json")
    text_by_id = {str(row.get("Id") or ""): str(row.get("ZhCN") or "") for row in language_rows}

    problems = []
    element_word_problems = []
    all_element_words = set().union(*ELEMENT_WORDS.values())
    for skill in skill_rows:
        skill_id = str(skill.get("Id") or "")
        if not skill_id.startswith("skill_sw_") or not skill.get("Enabled", True):
            continue

        desc = text_by_id.get(str(skill.get("DescTextId") or ""), "").strip()
        first = first_sentence(desc)
        if not first or len(first) < 4 or first.startswith(LOGIC_START_MARKERS):
            problems.append((skill_id, first, desc))

        match = re.match(r"skill_sw_(?:auto_)?(water|fire|wind|light|dark)_", skill_id)
        if match:
            element = match.group(1)
            skill_name = text_by_id.get(str(skill.get("NameTextId") or ""), "")
            wrong_words = sorted(
                word
                for word in (all_element_words - ELEMENT_WORDS[element])
                if word in desc and word not in skill_name
            )
            if wrong_words:
                element_word_problems.append((skill_id, ",".join(wrong_words), desc))

    if problems:
        print(f"missing_action_intro_count={len(problems)}")
        for skill_id, first, desc in problems:
            print(f"{skill_id}\t{first}\t{desc}")
        return 1

    if element_word_problems:
        print(f"element_word_mismatch_count={len(element_word_problems)}")
        for skill_id, wrong_words, desc in element_word_problems:
            print(f"{skill_id}\t{wrong_words}\t{desc}")
        return 1

    print("skill action intro audit passed")
    return 0


if __name__ == "__main__":
    sys.exit(main())
