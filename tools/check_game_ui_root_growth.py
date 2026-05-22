from __future__ import annotations

import re
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
GAME_UI_ROOT = ROOT / "Assets" / "Scripts" / "Runtime" / "UI" / "GameUiRoot.cs"
# Current legacy baseline after the first UI split. Keep this close to the
# existing file size so new work cannot casually grow GameUiRoot.cs again.
MAX_ROOT_LINES = 10100

# Historical page-level panel builders still waiting for later split work.
ALLOWED_ROOT_PANEL_BUILDERS = {
    "BuildTowerPanel",
    "BuildRolePanel",
    "BuildQuestPanel",
}

PANEL_BUILDER_PATTERN = re.compile(
    r"\b(?:private|protected|internal|public)\s+(?:static\s+)?(?:void|RectTransform|GameObject)\s+"
    r"(Build[A-Za-z0-9]+Panel)\s*\("
)


def main() -> int:
    if not GAME_UI_ROOT.exists():
        print(f"Missing UI root file: {GAME_UI_ROOT}", file=sys.stderr)
        return 1

    text = GAME_UI_ROOT.read_text(encoding="utf-8-sig")
    lines = text.splitlines()
    errors: list[str] = []

    if len(lines) > MAX_ROOT_LINES:
        errors.append(
            f"GameUiRoot.cs has {len(lines)} lines, above the {MAX_ROOT_LINES} line budget. "
            "Move page or component code into GameUiXxxPanel.cs / GameUiXxxComponents.cs."
        )

    builders = set(PANEL_BUILDER_PATTERN.findall(text))
    unexpected_builders = sorted(builders - ALLOWED_ROOT_PANEL_BUILDERS)
    if unexpected_builders:
        errors.append(
            "GameUiRoot.cs contains new page-level panel builders: "
            + ", ".join(unexpected_builders)
            + ". Put new UI panels in separate partial files unless this is an approved historical split step."
        )

    if errors:
        print("GameUiRoot growth check failed:")
        for error in errors:
            print(f"- {error}")
        return 1

    print(
        f"GameUiRoot growth check passed: {len(lines)} lines, "
        f"{len(builders)} historical page-level panel builders."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
