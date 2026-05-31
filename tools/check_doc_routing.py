from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

LIMITS = {
    "AGENTS.md": 6500,
    "docs/AI_TASK_GATE.md": 2600,
    "docs/AI_DOC_ROUTER.md": 3200,
    "docs/界面设计/UI_TASK_STARTER.md": 4600,
}

PACK_LIMIT = 1400
FORBIDDEN = [
    "必读顺序",
    "无脑读取",
    "全量读取领域文档",
    "先读 docs/AI_CONTEXT.md",
]

REQUIRED = [
    "docs/AI_TASK_GATE.md",
    "docs/AI_DOC_ROUTER.md",
    "docs/DOC_INDEX.json",
    "docs/KEYWORD_ROUTE.json",
    "docs/task-packs/ui.md",
    "docs/rules/README.md",
]


def read(path: str) -> str:
    return (ROOT / path).read_text(encoding="utf-8")


def main() -> int:
    errors: list[str] = []

    for path in REQUIRED:
        if not (ROOT / path).exists():
            errors.append(f"missing required routing file: {path}")

    for path, limit in LIMITS.items():
        p = ROOT / path
        if p.exists():
            size = len(p.read_text(encoding="utf-8"))
            if size > limit:
                errors.append(f"{path} too large: {size} > {limit}")

    pack_dir = ROOT / "docs" / "task-packs"
    if pack_dir.exists():
        for pack in pack_dir.glob("*.md"):
            size = len(pack.read_text(encoding="utf-8"))
            if size > PACK_LIMIT:
                errors.append(f"{pack.relative_to(ROOT)} too large: {size} > {PACK_LIMIT}")

    scan_paths = [
        "AGENTS.md",
        "docs/README.md",
        "docs/AI_TASK_GATE.md",
        "docs/AI_DOC_ROUTER.md",
    ]
    for path in scan_paths:
        p = ROOT / path
        if not p.exists():
            continue
        text = p.read_text(encoding="utf-8")
        for token in FORBIDDEN:
            if token in text:
                errors.append(f"{path} contains forbidden routing phrase: {token}")

    router = ROOT / "docs" / "AI_DOC_ROUTER.md"
    if router.exists():
        text = router.read_text(encoding="utf-8")
        if "docs/task-packs/" not in text:
            errors.append("AI_DOC_ROUTER.md must route through task-packs")
        if "扩展读取" in text and "理由" not in text:
            errors.append("AI_DOC_ROUTER.md mentions expansion without requiring a reason")

    if errors:
        print("doc routing check failed:")
        for error in errors:
            print(f"- {error}")
        return 1

    print("doc routing check passed")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

