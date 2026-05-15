from __future__ import annotations

import argparse
import json
import re
import time
from pathlib import Path
from urllib.parse import urlencode

import requests


API_ROOT = "https://swarfarm.com/api/v2"
OUT_DIR = Path("generated/audit/original_vs_current")
ELEMENTS = {"Water", "Fire", "Wind", "Light", "Dark"}
COLLAB_FAMILY_KEYS = {
    "chun_li",
    "ryu",
    "ken",
    "m_bison",
    "dhalsim",
    "slayer",
    "bayek",
    "eivor",
    "ezio",
    "kassandra",
    "hollyberry_cookie",
    "pure_vanilla_cookie",
    "geralt",
    "ciri",
    "yennefer",
    "triss",
    "yuji_itadori",
    "satoru_gojo",
    "megumi_fushiguro",
    "nobara_kugisaki",
    "tanjiro_kamado",
    "nezuko_kamado",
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
MANUAL_PLAYER_FAMILY_KEYS = {
    "boomerang",
    "boomerang_warrior",
    "chakram",
    "chakram_dancer",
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
    "martial_cat",
    "martialcat",
    "mystic_witch",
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


def sanitize_id(value: object) -> str:
    result = re.sub(r"[^a-z0-9_]+", "_", str(value or "").lower())
    result = re.sub(r"_+", "_", result).strip("_")
    return result or "unknown"


def fetch_collection(endpoint: str, page_size: int, delay: float, cache_dir: Path, retries: int) -> list[dict]:
    items: list[dict] = []
    cache_dir.mkdir(parents=True, exist_ok=True)
    url = f"{API_ROOT}/{endpoint}/?{urlencode({'page_size': page_size})}"
    page = 1
    with requests.Session() as session:
        while url:
            cache_path = cache_dir / f"{endpoint}_{page:04d}.json"
            if cache_path.exists():
                payload = json.loads(cache_path.read_text(encoding="utf-8"))
            else:
                for attempt in range(1, retries + 1):
                    try:
                        response = session.get(url, timeout=90)
                        response.raise_for_status()
                        payload = response.json()
                        cache_path.write_text(json.dumps(payload, ensure_ascii=False), encoding="utf-8")
                        break
                    except requests.RequestException:
                        if attempt >= retries:
                            raise
                        time.sleep(min(20, attempt * 2))
            page_items = payload.get("results") or []
            items.extend(page_items)
            print(f"{endpoint}: fetched {len(items)} / {payload.get('count')}")
            url = payload.get("next")
            page += 1
            if url and delay > 0:
                time.sleep(delay)
    return items


def final_awakened(monster: dict, monsters_by_id: dict[int, dict]) -> dict:
    current = monster
    seen: set[int] = set()
    while current:
        current_id = int(current.get("id") or 0)
        if current_id in seen:
            break
        seen.add(current_id)
        awakened_id = int(current.get("awakens_to") or 0)
        awakened = monsters_by_id.get(awakened_id)
        if not awakened:
            break
        current = awakened
    return current or monster


def is_yellow_star_player_template(monster: dict) -> bool:
    if not bool(monster.get("obtainable")):
        return False
    if bool(monster.get("homunculus")):
        return False
    if str(monster.get("archetype") or "") == "Material":
        return False
    if int(monster.get("awaken_level") or 0) != 0:
        return False
    if not bool(monster.get("can_awaken")):
        return False
    natural_stars = int(monster.get("natural_stars") or 0)
    return natural_stars in {1, 2, 3, 4, 5}


def build_family_imports(monsters: list[dict]) -> list[dict]:
    monsters_by_id = {
        int(monster.get("id")): monster
        for monster in monsters
        if monster.get("id") is not None
    }
    families: dict[int, dict] = {}
    for monster in monsters:
        if not is_yellow_star_player_template(monster):
            continue
        family_id = int(monster.get("family_id") or 0)
        if family_id <= 0:
            continue
        element = str(monster.get("element") or "")
        if element not in ELEMENTS:
            continue
        family_key = sanitize_id(monster.get("name") or f"family_{family_id}")
        if family_key in COLLAB_FAMILY_KEYS or family_key in MANUAL_PLAYER_FAMILY_KEYS or "pure" in family_key:
            continue
        family = families.setdefault(
            family_id,
            {
                "family_id": family_id,
                "family_key": family_key,
                "family_name_en": str(monster.get("name") or family_key),
                "elements": {},
            },
        )
        family["elements"][element] = final_awakened(monster, monsters_by_id)

    return sorted(
        families.values(),
        key=lambda family: (int(family.get("family_id") or 0), str(family.get("family_key") or "")),
    )


def write_json(path: Path, payload: object) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def main() -> None:
    parser = argparse.ArgumentParser(description="Fetch Swarfarm sources for MVP data generation.")
    parser.add_argument("--out-dir", default=str(OUT_DIR))
    parser.add_argument("--page-size", type=int, default=500)
    parser.add_argument("--delay", type=float, default=0.1)
    parser.add_argument("--retries", type=int, default=5)
    parser.add_argument("--skip-fetch", action="store_true", help="Reuse existing monsters/skills JSON and rebuild family imports.")
    args = parser.parse_args()

    out_dir = Path(args.out_dir)
    monsters_path = out_dir / "swarfarm_monsters.json"
    skills_path = out_dir / "swarfarm_skills.json"
    family_imports_path = out_dir / "swarfarm_family_imports.json"

    if args.skip_fetch:
        monsters = json.loads(monsters_path.read_text(encoding="utf-8"))
        skills = json.loads(skills_path.read_text(encoding="utf-8"))
    else:
        cache_dir = out_dir / ".fetch_cache"
        monsters = fetch_collection("monsters", args.page_size, args.delay, cache_dir, args.retries)
        write_json(monsters_path, monsters)
        skills = fetch_collection("skills", args.page_size, args.delay, cache_dir, args.retries)
        write_json(skills_path, skills)

    family_imports = build_family_imports(monsters)
    write_json(family_imports_path, family_imports)

    print(f"wrote {monsters_path} ({len(monsters)} rows)")
    print(f"wrote {skills_path} ({len(skills)} rows)")
    print(f"wrote {family_imports_path} ({len(family_imports)} families)")


if __name__ == "__main__":
    main()
