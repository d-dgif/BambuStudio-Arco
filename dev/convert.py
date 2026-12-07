# -*- coding: utf-8 -*-
"""
Convert the Phrozen Arco profiles shipped with PhrozenOrca (OrcaSlicer fork)
into a Bambu Studio vendor bundle ("Phrozen").

Rules learned from Bambu Studio 02.08:
  * a vendor bundle lives in <Bambu>/resources/profiles/<Vendor>.json + <Vendor>/
  * `inherits` is resolved ONLY inside the same vendor, so every base preset
    (fdm_machine_common / fdm_process_common* / fdm_filament_*) must be copied in
  * list order must be topological: base before child
  * machine_model files use `printer_model` / `machine_tech`, not `printer_technology`
  * unrecognised options are dropped so Bambu does not warn on every load
"""
from __future__ import annotations

import json
import pathlib
import shutil
import sys

BAMBU_PROFILES = pathlib.Path(r"C:\Program Files\Bambu Studio\resources\profiles")
ORCA = pathlib.Path(r"C:\Program Files\PhrozenOrca\resources\profiles\Phrozen")
OUT = pathlib.Path(__file__).resolve().parent.parent

VENDOR = "Phrozen"
MODEL = "Phrozen Arco"
VERSION = "02.08.00.00"

# Options Bambu Studio understands but that no shipped profile happens to set.
EXTRA_ALLOWED = {
    "machine": {
        "print_host", "print_host_webui", "host_type",
        "printhost_apikey", "printhost_cafile", "printhost_port",
    },
    "process": set(),
    "filament": set(),
}

# Orca material base -> (bambu filament_id, setting_id stem)
FILAMENTS = [
    ("fdm_filament_pla", "PLA", "GFL99", "GFSL99"),
    ("fdm_filament_pet", "PETG", "GFG99", "GFSG99"),
    ("fdm_filament_abs", "ABS", "GFB99", "GFSB99"),
    ("fdm_filament_asa", "ASA", "GFB98", "GFSB98"),
    ("fdm_filament_tpu", "TPU", "GFU99", "GFSU99"),
    ("fdm_filament_pc", "PC", "GFC99", "GFSC99"),
    ("fdm_filament_pa", "PA", "GFN99", "GFSN99"),
    ("fdm_filament_pva", "PVA", "GFS99", "GFSS99"),
]

MACHINE_VARIANTS = ["0.2", "0.4", "0.6"]

# Custom start/end G-code live next to this script so they can be edited without
# touching the converter. They replace whatever Phrozen shipped.
GCODE_FILES = {
    "machine_start_gcode": pathlib.Path(__file__).resolve().parent / "start_gcode.txt",
    "machine_end_gcode": pathlib.Path(__file__).resolve().parent / "end_gcode.txt",
}
CUSTOM_GCODE = {}
for _key, _path in GCODE_FILES.items():
    if _path.exists():
        CUSTOM_GCODE[_key] = _path.read_text(encoding="utf-8").replace("\r\n", "\n").strip("\n")

# Local tweaks applied on top of the Phrozen values (kept here so re-running the
# converter does not silently undo them).
#   retract_lift_above = "Z 抬升范围下限": Phrozen ships 0.3, user wants 0 so the
#   z-hop/lift also applies on the first layers.
#   machine_start_gcode / machine_end_gcode: replaced by dev/start_gcode.txt and
#   dev/end_gcode.txt ("STAR" lines there are the user's own sound triggers).
MACHINE_OVERRIDES = {
    "retract_lift_above": ["0"],
}
for _key, _text in CUSTOM_GCODE.items():
    MACHINE_OVERRIDES[_key] = _text


def load(path: pathlib.Path) -> dict:
    with open(path, "r", encoding="utf-8-sig") as fh:
        return json.load(fh)


def dump(path: pathlib.Path, data: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        json.dump(data, fh, indent=4, ensure_ascii=False)
        fh.write("\n")


def bambu_vocabulary() -> dict[str, set[str]]:
    vocab: dict[str, set[str]] = {}
    for path in BAMBU_PROFILES.rglob("*.json"):
        try:
            data = load(path)
        except Exception:
            continue
        kind = data.get("type")
        if isinstance(kind, str):
            vocab.setdefault(kind, set()).update(data.keys())
    return vocab


VOCAB = bambu_vocabulary()


def bambu_types() -> dict[tuple[str, str], set[str]]:
    """JSON type each option has in Bambu Studio's own profiles."""
    def jtype(v):
        if isinstance(v, bool):
            return "bool"
        if isinstance(v, str):
            return "str"
        if isinstance(v, list):
            return "list"
        if isinstance(v, (int, float)):
            return "num"
        return type(v).__name__

    types: dict[tuple[str, str], set[str]] = {}
    for path in BAMBU_PROFILES.rglob("*.json"):
        try:
            data = load(path)
        except Exception:
            continue
        kind = data.get("type")
        if not isinstance(kind, str):
            continue
        for key, value in data.items():
            types.setdefault((kind, key), set()).add(jtype(value))
    return types


TYPES = bambu_types()


def coerce(kind: str, key: str, value):
    """Bambu 2.x made several process options per-extruder vectors.

    Orca still stores them as scalars ("50%"), which Bambu's parser rejects with
    `Failed loading configuration file`, so wrap them into a 1-element vector.
    """
    expected = TYPES.get((kind, key), set())
    if expected == {"list"} and not isinstance(value, list):
        report.append(f"  coerced {key} {value!r} -> [..] (bambu expects a vector)")
        return [value]
    return value

# keys we always author ourselves
META = {
    "type", "name", "from", "instantiation", "setting_id", "inherits", "version",
    "is_custom_defined", "printer_settings_id", "print_settings_id",
    "filament_settings_id", "compatible_printers", "compatible_printers_condition",
    "printer_model", "printer_variant", "default_print_profile",
    "default_filament_profile", "filament_id",
}

report: list[str] = []

# OrcaSlicer supports helper functions in G-code placeholders that Bambu
# Studio's expression evaluator does not know.  `size()` is one of them:
# Bambu aborts slicing with "Failed slicing the model" (-100) when it meets one.
PLACEHOLDER_FIXES = {
    # single extruder: size(filament_diameter) is always 1, so the conditional
    # around T0 always fires -> emit T0 unconditionally.
    "{if size(filament_diameter) == 1}T0{endif}": "T0",
}


def sanitize_gcode(value):
    """Rewrite Orca-only placeholder expressions in G-code strings."""
    if isinstance(value, list):
        return [sanitize_gcode(item) for item in value]
    if not isinstance(value, str) or "(" not in value:
        return value
    for old, new in PLACEHOLDER_FIXES.items():
        if old in value:
            value = value.replace(old, new)
            report.append(f"  patched placeholder {old!r} -> {new!r}")
    if "size(" in value:
        report.append(f"  !! unsupported placeholder function left in: {value[:80]!r}")
    return value


def sanitize_tree(data: dict) -> dict:
    return {key: (sanitize_tree(val) if isinstance(val, dict) else sanitize_gcode(val))
            for key, val in data.items()}


def toposort(items: list[dict]) -> list[dict]:
    """Bambu resolves `inherits` list-order first: a preset must follow its parent."""
    pending = list(items)
    done: set[str] = set()
    ordered: list[dict] = []
    while pending:
        progressed = False
        rest = []
        for item in pending:
            parent = item["inherits"]
            if parent in done or parent not in {p["name"] for p in pending}:
                ordered.append(item)
                done.add(item["name"])
                progressed = True
            else:
                rest.append(item)
        pending = rest
        if not progressed:
            raise SystemExit(f"cyclic inherits chain: {[p['name'] for p in pending]}")
    return ordered


def convert(kind: str, src: dict, *, keep_meta: bool = True) -> dict:
    allowed = VOCAB.get(kind, set()) | EXTRA_ALLOWED.get(kind, set())
    out = {}
    dropped = []
    for key, value in src.items():
        if key in META and keep_meta:
            continue
        if key in allowed:
            out[key] = coerce(kind, key, value)
        else:
            dropped.append(key)
    if dropped:
        report.append(f"    dropped {len(dropped):3d} orca-only keys: {', '.join(sorted(dropped))}")
    return out


# --------------------------------------------------------------------------- machine
def build_machine() -> list[dict]:
    mac_src = ORCA / "machine"
    dst = OUT / VENDOR / "machine"
    entries = []

    common = convert("machine", load(mac_src / "fdm_machine_common.json"), keep_meta=False)
    common_out = {
        "type": "machine",
        "name": "fdm_machine_common",
        "from": "system",
        "instantiation": "false",
        **common,
    }
    dump(dst / "fdm_machine_common.json", common_out)
    entries.append({"name": "fdm_machine_common", "sub_path": "machine/fdm_machine_common.json"})

    model_src = load(mac_src / f"{MODEL}.json")
    model = {
        "type": "machine_model",
        "name": MODEL,
        "model_id": "Phrozen-Arco",
        "nozzle_diameter": model_src["nozzle_diameter"],
        "machine_tech": "FFF",
        "family": VENDOR,
        "bed_model": model_src["bed_model"],
        "bed_texture": model_src["bed_texture"],
        "hotend_model": "",
        "default_materials": ";".join(f"Phrozen {mat} @Arco" for _, mat, _, _ in FILAMENTS),
    }
    dump(dst / f"{MODEL}.json", model)

    default_process = {
        "0.2": "0.10mm Standard @Phrozen Arco 0.2 nozzle",
        "0.4": "0.20mm Standard @Phrozen Arco 0.4 nozzle",
        "0.6": "0.30mm Standard @Phrozen Arco 0.6 nozzle",
    }

    for variant in MACHINE_VARIANTS:
        name = f"{MODEL} {variant} nozzle"
        src = load(mac_src / f"{name}.json")
        body = convert("machine", src)
        body["nozzle_diameter"] = [variant]
        out = {
            "type": "machine",
            "setting_id": f"GM_PHROZEN_{variant.replace('.', '')}",
            "name": name,
            "from": "system",
            "instantiation": "true",
            "inherits": "fdm_machine_common",
            "printer_model": MODEL,
            "printer_variant": variant,
            "printer_settings_id": VENDOR,
            "default_print_profile": default_process[variant],
            "default_filament_profile": ["Phrozen PLA @Arco"],
            "thumbnail_size": ["48x48", "300x300"],
            **body,
        }
        # Bambu renders its own thumbnail set; the Arco's Orca-only key must not leak
        out.pop("thumbnails", None)
        for key, value in MACHINE_OVERRIDES.items():
            if out.get(key) != value:
                report.append(f"  override {key}: {out.get(key)!r} -> {value!r}")
                out[key] = value
        dump(dst / f"{name}.json", out)
        entries.append({"name": name, "sub_path": f"machine/{name}.json"})
        report.append(f"  machine {name}: {len(out)} keys")

    for asset in (model["bed_model"], model["bed_texture"], f"{MODEL}_cover.png"):
        source = mac_src.parent / asset
        # Bambu resolves bed_model / bed_texture / <model>_cover.png relative to
        # the vendor root, not the machine/ subfolder
        if source.exists():
            shutil.copy2(source, OUT / VENDOR / asset)
            report.append(f"  copied asset {asset} ({source.stat().st_size} bytes)")
        else:
            report.append(f"  !! missing asset {asset}")
    return entries


# --------------------------------------------------------------------------- process
def build_process() -> list[dict]:
    src_dir = ORCA / "process"
    dst = OUT / VENDOR / "process"
    entries = []

    bases = ["fdm_process_common"] + [f"fdm_process_common_{v}_nozzle" for v in MACHINE_VARIANTS]
    for base in bases:
        body = convert("process", load(src_dir / f"{base}.json"))
        out = {
            "type": "process",
            "setting_id": f"GP_PHROZEN_{base.replace('fdm_process_common', 'BASE').replace('_nozzle', '').replace('.', '')}",
            "name": base,
            "from": "system",
            "instantiation": "false",
            "compatible_printers": [],
            **body,
        }
        if base != "fdm_process_common":
            out["inherits"] = "fdm_process_common"
        dump(dst / f"{base}.json", out)
        entries.append({"name": base, "sub_path": f"process/{base}.json"})
        report.append(f"  process base {base}: {len(out)} keys")

    presets = sorted(p for p in src_dir.glob("*.json") if not p.name.startswith("fdm_process_common"))
    machine_names = [f"{MODEL} {v} nozzle" for v in MACHINE_VARIANTS]
    stage = []
    for path in presets:
        src = load(path)
        name = src["name"]
        body = convert("process", src)

        # Bambu needs an explicit compatibility list, otherwise the preset shows
        # up for every machine (including Bambu Lab ones).
        compat = [m for m in src.get("compatible_printers") or [] if m in machine_names]
        if not compat:
            compat = [m for v, m in zip(MACHINE_VARIANTS, machine_names) if f"{v} nozzle" in name]
        body["compatible_printers"] = compat
        stage.append({
            "name": name,
            "inherits": src["inherits"],
            "data": {
                "type": "process",
                "setting_id": "",
                "name": name,
                "from": "system",
                "instantiation": "true",
                "inherits": src["inherits"],
                **body,
            },
        })

    for index, item in enumerate(toposort(stage), start=1):
        item["data"]["setting_id"] = f"GP_PHROZEN_{index:03d}"
        dump(dst / f"{item['name']}.json", item["data"])
        entries.append({"name": item["name"], "sub_path": f"process/{item['name']}.json"})
        report.append(f"  process preset {item['name']}: {len(item['data'])} keys (inherits {item['inherits']})")
    return entries


# --------------------------------------------------------------------------- filament
def build_filament() -> list[dict]:
    src_dir = ORCA / "filament"
    dst = OUT / VENDOR / "filament"
    entries = []

    common = convert("filament", load(src_dir / "fdm_filament_common.json"))
    dump(dst / "fdm_filament_common.json", {
        "type": "filament",
        "name": "fdm_filament_common",
        "from": "system",
        "instantiation": "false",
        **common,
    })
    entries.append({"name": "fdm_filament_common", "sub_path": "filament/fdm_filament_common.json"})

    machines = [f"{MODEL} {v} nozzle" for v in MACHINE_VARIANTS]

    for base, material, filament_id, setting_stem in FILAMENTS:
        base_path = src_dir / f"{base}.json"
        if not base_path.exists():
            report.append(f"  !! missing filament base {base}")
            continue
        body = convert("filament", load(base_path))
        dump(dst / f"{base}.json", {
            "type": "filament",
            "name": base,
            "from": "system",
            "instantiation": "false",
            "inherits": "fdm_filament_common",
            **body,
        })
        entries.append({"name": base, "sub_path": f"filament/{base}.json"})

        name = f"Phrozen {material} @Arco"
        preset = {
            "type": "filament",
            "filament_id": filament_id,
            "setting_id": f"{setting_stem}_PHROZEN_00",
            "name": name,
            "from": "system",
            "instantiation": "true",
            "inherits": base,
            "compatible_printers": machines,
        }
        dump(dst / f"{name}.json", preset)
        entries.append({"name": name, "sub_path": f"filament/{name}.json"})
        report.append(f"  filament {name} -> {base} / {filament_id}")
    return entries


# --------------------------------------------------------------------------- vendor json
def build_vendor(machines, processes, filaments) -> None:
    vendor = {
        "name": VENDOR,
        "version": VERSION,
        "force_update": "0",
        "description": "Phrozen Arco profiles converted from Phrozen Orca for Bambu Studio",
        "machine_model_list": [{"name": MODEL, "sub_path": f"machine/{MODEL}.json"}],
        "machine_list": machines,
        "process_list": processes,
        "filament_list": filaments,
    }
    dump(OUT / f"{VENDOR}.json", vendor)


def main() -> int:
    if not ORCA.exists():
        print(f"PhrozenOrca profiles not found: {ORCA}", file=sys.stderr)
        return 2

    target = OUT / VENDOR
    if target.exists():
        shutil.rmtree(target)

    machines = build_machine()
    processes = build_process()
    filaments = build_filament()
    build_vendor(machines, processes, filaments)
    # second pass: normalise Orca-only placeholder expressions in every output file
    for path in (OUT / VENDOR).rglob("*.json"):
        data = load(path)
        fixed = sanitize_tree(data)
        if fixed != data:
            dump(path, fixed)

    print("\n".join(report))
    print(f"\nvendor: {len(machines)} machine files, {len(processes)} process files, {len(filaments)} filament files")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
