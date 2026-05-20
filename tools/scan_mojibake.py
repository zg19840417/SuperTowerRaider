#!/usr/bin/env python3
from __future__ import annotations

import argparse
import sys
from pathlib import Path


DEFAULT_ROOTS = [
    Path("Assets/Scripts/Runtime/UI"),
    Path("Assets/Scripts/Runtime/Recruit"),
    Path("Assets/Scripts/Runtime/Rewards"),
    Path("Assets/Resources/GameData/MVP"),
    Path("tools/build_game_data_mvp.py"),
    Path("tools/export_game_data_mvp.py"),
    Path("docs"),
]

TEXT_SUFFIXES = {".cs", ".py", ".md", ".json", ".txt", ".csv"}

MOJIBAKE_TOKENS = [
    "鑷",
    "鐐",
    "涓",
    "浼",
    "寰",
    "鍙",
    "鍚",
    "鍓",
    "鍏",
    "鏁",
    "闄",
    "鏇",
    "濞",
    "姣",
    "鐧",
    "惧",
    "崰",
    "浣",
    "閫",
    "€",
    "�",
]


def iter_files(paths: list[Path]) -> list[Path]:
    result: list[Path] = []
    for path in paths:
        if path.is_file() and path.suffix.lower() in TEXT_SUFFIXES:
            result.append(path)
            continue
        if path.is_dir():
            result.extend(
                item
                for item in path.rglob("*")
                if item.is_file() and item.suffix.lower() in TEXT_SUFFIXES
            )
    return sorted(set(result))


def scan_file(path: Path) -> list[tuple[int, str, str]]:
    try:
        text = path.read_text(encoding="utf-8")
    except UnicodeDecodeError as exc:
        return [(0, "decode-error", str(exc))]

    findings: list[tuple[int, str, str]] = []
    for line_no, line in enumerate(text.splitlines(), 1):
        for token in MOJIBAKE_TOKENS:
            if token in line:
                findings.append((line_no, token, line.strip()))
                break
    return findings


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="backslashreplace")

    parser = argparse.ArgumentParser(description="Scan text files for common UTF-8/GBK mojibake.")
    parser.add_argument("paths", nargs="*", type=Path, help="Files or directories to scan.")
    args = parser.parse_args()

    files = iter_files(args.paths or DEFAULT_ROOTS)
    findings: list[tuple[Path, int, str, str]] = []
    for path in files:
        for line_no, token, line in scan_file(path):
            findings.append((path, line_no, token, line))

    if findings:
        for path, line_no, token, line in findings:
            print(f"{path}:{line_no}: token={token}: {line}")
        print(f"\nmojibake scan failed: {len(findings)} finding(s)")
        return 1

    print(f"mojibake scan passed: {len(files)} file(s)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
