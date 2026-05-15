import csv
import sys
from collections import defaultdict
from pathlib import Path


INT_FIELDS = {
    "level",
    "stage",
    "substage",
    "seed",
    "rounds",
    "player_alive",
    "enemy_alive",
    "player_damage",
    "player_healing",
    "player_damage_taken",
    "control_applications",
    "audit_character_actions",
    "audit_character_damage",
    "audit_character_healing",
    "audit_character_damage_taken",
    "unlocked_inscription_slots",
}

FLOAT_FIELDS = {
    "damage_contribution",
    "healing_contribution",
    "damage_taken_share",
}


def parse_row(row):
    parsed = dict(row)
    for field in INT_FIELDS:
        parsed[field] = int(parsed.get(field) or 0)
    for field in FLOAT_FIELDS:
        parsed[field] = float(parsed.get(field) or 0)
    return parsed


def avg(rows, field):
    return sum(row[field] for row in rows) / max(1, len(rows))


def win_rate(rows):
    return sum(1 for row in rows if row["status"] == "PlayerWin") / max(1, len(rows))


def group_by(rows, fields):
    groups = defaultdict(list)
    for row in rows:
        groups[tuple(row[field] for field in fields)].append(row)
    return groups


def write_summary(rows, output_path):
    groups = group_by(rows, ["character_id", "level"])
    with output_path.open("w", encoding="utf-8-sig", newline="") as f:
        writer = csv.writer(f)
        writer.writerow(
            [
                "character_id",
                "level",
                "battles",
                "win_rate",
                "avg_rounds",
                "avg_player_alive",
                "avg_actions",
                "avg_damage",
                "avg_healing",
                "avg_damage_taken",
                "avg_damage_contribution",
                "avg_healing_contribution",
                "avg_damage_taken_share",
                "avg_control_applications",
                "flags",
            ]
        )
        for key, group in sorted(groups.items(), key=lambda item: (item[0][0], item[0][1])):
            flags = []
            wins = win_rate(group)
            damage_contribution = avg(group, "damage_contribution")
            healing_contribution = avg(group, "healing_contribution")
            damage_taken_share = avg(group, "damage_taken_share")
            if wins < 0.5:
                flags.append("low_win")
            if damage_contribution >= 0.35:
                flags.append("high_damage_share")
            if healing_contribution >= 0.35:
                flags.append("high_healing_share")
            if damage_taken_share >= 0.35:
                flags.append("high_tank_pressure")
            if avg(group, "audit_character_actions") <= 0.1:
                flags.append("no_action_sample")

            writer.writerow(
                [
                    key[0],
                    key[1],
                    len(group),
                    f"{wins:.4f}",
                    f"{avg(group, 'rounds'):.2f}",
                    f"{avg(group, 'player_alive'):.2f}",
                    f"{avg(group, 'audit_character_actions'):.2f}",
                    f"{avg(group, 'audit_character_damage'):.1f}",
                    f"{avg(group, 'audit_character_healing'):.1f}",
                    f"{avg(group, 'audit_character_damage_taken'):.1f}",
                    f"{damage_contribution:.4f}",
                    f"{healing_contribution:.4f}",
                    f"{damage_taken_share:.4f}",
                    f"{avg(group, 'control_applications'):.2f}",
                    "|".join(flags),
                ]
            )


def main():
    if len(sys.argv) < 2:
        print("Usage: python tools/summarize_character_battle_audit.py <character_battle_audit.csv> [summary.csv]")
        return 2

    input_path = Path(sys.argv[1])
    output_path = Path(sys.argv[2]) if len(sys.argv) >= 3 else input_path.with_name(input_path.stem + "_summary.csv")
    with input_path.open("r", encoding="utf-8-sig", newline="") as f:
        rows = [parse_row(row) for row in csv.DictReader(f)]

    write_summary(rows, output_path)
    print(f"rows={len(rows)} summary={output_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
