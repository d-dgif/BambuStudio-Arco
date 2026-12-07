# -*- coding: utf-8 -*-
"""Sanity-check the generated Phrozen vendor bundle the way Bambu Studio loads it."""
from __future__ import annotations

import json
import pathlib
import sys

OUT = pathlib.Path(__file__).resolve().parent.parent
VENDOR = "Phrozen"

errors: list[str] = []
warnings: list[str] = []


def load(path: pathlib.Path) -> dict:
    with open(path, "r", encoding="utf-8-sig") as fh:
        return json.load(fh)


vendor = load(OUT / f"{VENDOR}.json")
root = OUT / VENDOR

lists = {
    "machine_model": vendor["machine_model_list"],
    "machine": vendor["machine_list"],
    "process": vendor["process_list"],
    "filament": vendor["filament_list"],
}

# ---- parse every referenced file, in list order -----------------------------
parsed: dict[str, list[tuple[str, dict]]] = {}
for kind, entries in lists.items():
    parsed[kind] = []
    seen = set()
    for entry in entries:
        path = root / entry["sub_path"]
        if not path.exists():
            errors.append(f"{kind}: missing file {entry['sub_path']}")
            continue
        data = load(path)
        if data.get("name") != entry["name"]:
            errors.append(f"{kind}: list name {entry['name']!r} != file name {data.get('name')!r}")
        if entry["name"] in seen:
            errors.append(f"{kind}: duplicate list entry {entry['name']!r}")
        seen.add(entry["name"])
        parsed[kind].append((entry["name"], data))

names = {kind: [n for n, _ in items] for kind, items in parsed.items()}
all_names = {n for kind in names for n in names[kind]}

# ---- ids --------------------------------------------------------------------
setting_ids: dict[str, str] = {}
for kind, items in parsed.items():
    for name, data in items:
        sid = data.get("setting_id")
        if not sid:
            continue
        if sid in setting_ids:
            errors.append(f"duplicate setting_id {sid!r} in {name!r} and {setting_ids[sid]!r}")
        setting_ids[sid] = name

# ---- inheritance (vendor scoped, list ordered) ------------------------------
for kind in ("machine", "process", "filament"):
    order = {n: i for i, n in enumerate(names[kind])}
    for name, data in parsed[kind]:
        parent = data.get("inherits")
        if not parent:
            warnings.append(f"{kind}: {name!r} has no inherits")
            continue
        if parent not in order:
            errors.append(f"{kind}: {name!r} inherits unknown {parent!r}")
        elif order[parent] > order[name]:
            errors.append(f"{kind}: {parent!r} listed after child {name!r}")

# ---- cross references -------------------------------------------------------
models = set(names["machine_model"])
machines = set(names["machine"])
processes = set(names["process"])
filaments = set(names["filament"])

for name, data in parsed["machine"]:
    if data.get("type") != "machine":
        errors.append(f"machine: {name!r} type is {data.get('type')!r}")
    model = data.get("printer_model")
    if model and model not in models:
        errors.append(f"machine: {name!r} references unknown model {model!r}")
    dpp = data.get("default_print_profile")
    if dpp and dpp not in processes:
        errors.append(f"machine: {name!r} default_print_profile {dpp!r} missing")
    dfp = data.get("default_filament_profile") or []
    for f in dfp:
        if f not in filaments:
            errors.append(f"machine: {name!r} default_filament_profile {f!r} missing")
    if not data.get("printable_area"):
        warnings.append(f"machine: {name!r} has no printable_area")

for name, data in parsed["process"]:
    for m in data.get("compatible_printers") or []:
        if m not in machines:
            errors.append(f"process: {name!r} compatible printer {m!r} missing")

for name, data in parsed["filament"]:
    for m in data.get("compatible_printers") or []:
        if m not in machines:
            errors.append(f"filament: {name!r} compatible printer {m!r} missing")

for name, data in parsed["machine_model"]:
    if data.get("type") != "machine_model":
        errors.append(f"machine_model: {name!r} type is {data.get('type')!r}")
    for asset in (data.get("bed_model"), data.get("bed_texture")):
        if asset and not (root / asset).exists():
            errors.append(f"machine_model: {name!r} asset {asset!r} missing (must sit in the vendor root)")
    variants = data.get("nozzle_diameter", "").split(";")
    have = sorted(n for n in machines if n.startswith(name + " "))
    if len(have) != len(variants):
        errors.append(f"machine_model: {name!r} declares {variants} but has {have}")

# ---- summary ----------------------------------------------------------------
print(f"{VENDOR}.json: {len(names['machine_model'])} models, {len(names['machine'])} machine files, "
      f"{len(names['process'])} process files, {len(names['filament'])} filament files")
for kind in lists:
    print(f"  {kind:14s}: " + ", ".join(names[kind]))

if warnings:
    print("\nWARNINGS")
    for w in warnings:
        print("  -", w)
if errors:
    print("\nERRORS")
    for e in errors:
        print("  !", e)
    sys.exit(1)
print("\nOK: all references resolve and order is topological")
