# -*- coding: utf-8 -*-
"""Per-printer machine presets: each saved printer becomes its own model in Bambu.

Layout produced inside the vendor folder:
  machine/Phrozen Arco.json                 <- the shared base model (hidden, no host)
  machine/Phrozen Arco 0.4 nozzle.json      <- shared nozzle preset (no host)
  machine/Printer-<slug>.json               <- per-printer model (bed art shared)
  machine/Printer-<slug> 0.4 nozzle.json    <- per-printer machine preset + print_host
Vendor json lists every printer model + its nozzle presets, so Bambu shows
"Phrozen Arco-左机" / "Phrozen Arco-右机" in the printer picker.
"""
import json
import pathlib
import re
import shutil
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent


def slugify(name: str) -> str:
    """ASCII-safe folder/file token (Bambu handles unicode but keep filenames boring)."""
    s = name.strip()
    s = re.sub(r'[\\/:*?"<>|\r\n]+', "", s)
    s = re.sub(r"\s+", " ", s).strip()
    return s or "printer"


def build_for_printers(printers, variant="music", vendor_dir=None, vendor_json=None):
    """printers: list of dicts {name, host, apikey}. Returns the new vendor json dict."""
    vendor_dir = pathlib.Path(vendor_dir or ROOT / "Phrozen")
    vendor_json = pathlib.Path(vendor_json or ROOT / "Phrozen.json")

    vj = json.loads(vendor_json.read_text(encoding="utf-8-sig"))
    base_model_file = vendor_dir / "machine" / "Phrozen Arco.json"
    base_model = json.loads(base_model_file.read_text(encoding="utf-8-sig"))

    base_nozzles = {}
    for n in ("0.2", "0.4", "0.6"):
        p = vendor_dir / "machine" / f"Phrozen Arco {n} nozzle.json"
        if p.exists():
            base_nozzles[n] = json.loads(p.read_text(encoding="utf-8-sig"))

    # remove previously generated per-printer files so re-running is idempotent
    for f in (vendor_dir / "machine").glob(f"{base_model['model_id']}-*"):
        f.unlink()
    vj["machine_model_list"] = [m for m in vj["machine_model_list"]
                                if m["name"] == base_model["name"]]
    vj["machine_list"] = [m for m in vj["machine_list"]
                          if not m["name"].startswith(base_model["model_id"] + "-")]

    created = []
    for pr in printers:
        display = pr["name"].strip()
        host = (pr.get("host") or "").strip()
        key = (pr.get("apikey") or "").strip()
        token = slugify(display)
        model_name = f"{base_model['name']}-{display}"
        model_id = f"{base_model['model_id']}-{token}"

        # ---- model file (shares the same bed artwork as the base model)
        model = dict(base_model)
        model["name"] = model_name
        model["model_id"] = model_id
        model["nozzle_diameter"] = base_model["nozzle_diameter"]
        (vendor_dir / "machine" / f"{model_name}.json").write_text(
            json.dumps(model, indent=4, ensure_ascii=False) + "\n", encoding="utf-8")
        vj["machine_model_list"].append({"name": model_name,
                                         "sub_path": f"machine/{model_name}.json"})

        # ---- one nozzle variant per size
        for n, base in base_nozzles.items():
            preset = dict(base)
            preset["name"] = f"{model_name} {n} nozzle"
            preset["printer_model"] = model_name
            preset["printer_variant"] = n
            preset["inherits"] = base["name"]
            preset["setting_id"] = f"GM_PHROZEN_{token}_{n.replace('.', '')}"
            preset["default_filament_profile"] = ["Phrozen PLA @Arco"]
            preset["default_print_profile"] = base["default_print_profile"]
            if host:
                url = host if host.startswith("http") else "http://" + host
                if not re.search(r":\d+$", url.split("//", 1)[-1]):
                    url += ":80" if False else ""     # Moonraker probe handles the port
                preset["print_host"] = url
                preset["print_host_webui"] = url
                preset["host_type"] = "octoprint"
                if key:
                    preset["printhost_apikey"] = key
            (vendor_dir / "machine" / f"{preset['name']}.json").write_text(
                json.dumps(preset, indent=4, ensure_ascii=False) + "\n", encoding="utf-8")
            vj["machine_list"].append({"name": preset["name"],
                                       "sub_path": f"machine/{preset['name']}.json"})
            created.append(preset["name"])

    vendor_json.write_text(json.dumps(vj, indent=4, ensure_ascii=False) + "\n", encoding="utf-8")
    return vj, created


if __name__ == "__main__":
    # quick self-test with two fake printers
    printers = [
        {"name": "左机", "host": "192.168.137.125", "apikey": ""},
        {"name": "右机", "host": "192.168.1.60:7125", "apikey": "abc123"},
    ]
    vj, names = build_for_printers(printers, vendor_dir=ROOT / "_build" / "multi" / "Phrozen",
                                   vendor_json=ROOT / "_build" / "multi" / "Phrozen.json")
    print("models:", [m["name"] for m in vj["machine_model_list"]])
    print("nozzle presets created:", names)
