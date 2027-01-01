#!/usr/bin/env python3
"""Replace the 2026 Senparc copyright year in repository text files."""

from __future__ import annotations

import argparse
import os
from pathlib import Path


OLD = b"Copyright (C) " + b"2026 Senparc"
NEW = b"Copyright (C) " + b"2027 Senparc"
SKIP_DIRS = {
    ".git",
    ".nuget-packages",
    ".playwright-cli",
    ".vs",
    "BuildOutPut",
    "TestResults",
    "bin",
    "node_modules",
    "obj",
}


def repository_root() -> Path:
    for parent in Path(__file__).resolve().parents:
        if (parent / ".git").exists():
            return parent
    raise RuntimeError("Could not find the repository root (.git directory).")


def replace_in_file(path: Path, dry_run: bool) -> int:
    content = path.read_bytes()
    if b"\0" in content:
        return 0

    count = content.count(OLD)
    if count and not dry_run:
        path.write_bytes(content.replace(OLD, NEW))
    return count


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--root",
        type=Path,
        default=None,
        help="Repository root (defaults to the root containing this script).",
    )
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="Report replacements without modifying files.",
    )
    args = parser.parse_args()

    root = (args.root or repository_root()).resolve()
    if not root.is_dir():
        parser.error(f"Repository root is not a directory: {root}")

    changed_files = 0
    replacements = 0
    for current, directories, filenames in os.walk(root):
        directories[:] = sorted(name for name in directories if name not in SKIP_DIRS)
        for filename in filenames:
            path = Path(current) / filename
            if path.is_symlink() or not path.is_file():
                continue
            count = replace_in_file(path, args.dry_run)
            if count:
                changed_files += 1
                replacements += count
                print(f"{path.relative_to(root)}: {count}")

    action = "Would replace" if args.dry_run else "Replaced"
    print(f"{action} {replacements} occurrence(s) in {changed_files} file(s).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
