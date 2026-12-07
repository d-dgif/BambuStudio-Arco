# -*- coding: utf-8 -*-
"""Build two installer flavours from one source tree.

  standard  -> resources/profiles identical to the "music" flavour but with every
               bare `STAR` line stripped from start/end G-code
  music     -> keeps the user's `STAR` sound triggers

The machine presets are regenerated per flavour so the two installers really
carry different G-code, not just different labels.
"""
import json
import pathlib
import shutil
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
DIST = ROOT / "dist"
BUILD = ROOT / "_build"

# The G-code the user supplied (music flavour == with STAR).
START_GCODE = (ROOT / "dev" / "start_gcode.txt").read_text(encoding="utf-8").replace("\r\n", "\n")
END_GCODE = (ROOT / "dev" / "end_gcode.txt").read_text(encoding="utf-8").replace("\r\n", "\n")


def strip_star(text: str) -> str:
    lines = [ln for ln in text.replace("\r\n", "\n").split("\n") if ln.strip().upper() != "STAR"]
    # drop trailing blank lines, keep internal structure intact
    while lines and lines[-1].strip() == "":
        lines.pop()
    return "\n".join(lines)


def variant_gcode(variant: str):
    if variant == "music":
        return START_GCODE, END_GCODE
    return strip_star(START_GCODE), strip_star(END_GCODE)


def build_profile_tree(variant: str, dest: pathlib.Path):
    """Copy `Phrozen/` + `Phrozen.json` into dest, replacing start/end gcode."""
    src_vendor = ROOT / "Phrozen"
    if dest.exists():
        shutil.rmtree(dest)
    shutil.copytree(src_vendor, dest / "Phrozen")
    shutil.copy2(ROOT / "Phrozen.json", dest / "Phrozen.json")

    start, end = variant_gcode(variant)
    machine_dir = dest / "Phrozen" / "machine"
    for path in machine_dir.glob("* nozzle.json"):
        data = json.loads(path.read_text(encoding="utf-8-sig"))
        data["machine_start_gcode"] = start
        data["machine_end_gcode"] = end
        path.write_text(json.dumps(data, indent=4, ensure_ascii=False) + "\n", encoding="utf-8")


def verify(variant: str, dest: pathlib.Path) -> list[str]:
    problems = []
    for path in (dest / "Phrozen" / "machine").glob("* nozzle.json"):
        data = json.loads(path.read_text(encoding="utf-8-sig"))
        start_lines = data["machine_start_gcode"].split("\n")
        end_lines = data["machine_end_gcode"].split("\n")
        has_star = any(l.strip() == "STAR" for l in start_lines + end_lines)
        if variant == "music":
            if not has_star:
                problems.append(f"{path.name}: music variant lost STAR")
            if start_lines[0].strip() != "STAR":
                problems.append(f"{path.name}: music start should begin with STAR")
            if "STAR" not in end_lines:
                problems.append(f"{path.name}: music end should contain STAR")
        else:
            if has_star:
                problems.append(f"{path.name}: standard variant still contains STAR")
            if "PRINT_END" not in end_lines:
                problems.append(f"{path.name}: standard end lost PRINT_END")
        if "PG28" not in start_lines:
            problems.append(f"{path.name}: start lost PG28")
        if "第一道" not in data["machine_start_gcode"]:
            problems.append(f"{path.name}: start lost purge line #1")
        if "第二道" not in data["machine_start_gcode"]:
            problems.append(f"{path.name}: purge line #2 missing")
    return problems


def main() -> int:
    if len(sys.argv) < 2:
        print("usage: prepare_variants.py music|standard [both]")
        return 2
    wanted = ["music", "standard"] if sys.argv[1] == "both" else [sys.argv[1]]
    BUILD.mkdir(exist_ok=True)
    ok = True
    for variant in wanted:
        dest = BUILD / variant
        build_profile_tree(variant, dest)
        start, end = variant_gcode(variant)
        problems = verify(variant, dest)
        print(f"[{variant}] start lines={len(start.split(chr(10)))} end={end!r}")
        if problems:
            ok = False
            print("  PROBLEMS:")
            for p in problems:
                print("   -", p)
        else:
            print(f"  OK -> {dest}")
    return 0 if ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
