# -*- coding: utf-8 -*-
"""Extract payload.zip + machine preset from each exe via .NET reflection (handles compression)."""
import json
import pathlib
import subprocess
import sys
import tempfile
import zipfile

DIST = pathlib.Path(r"C:\Users\20381\Documents\deepseek-harness\default-workspace\phrozen-arco-compat\dist")
EXES = {
    "带启动音乐安装": DIST / "BambuStudioArco-带启动音乐安装.exe",
    "标准安装": DIST / "BambuStudioArco-标准安装.exe",
}
DUMP = pathlib.Path(r"C:\Users\20381\AppData\Local\Temp\dump_payload.ps1")

for label, exe in EXES.items():
    if not exe.exists():
        print(f"{label}: MISSING")
        continue
    out = subprocess.run(
        ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(DUMP), "-ExePath", str(exe)],
        capture_output=True, text=True, encoding="utf-8", errors="replace")
    lines = [l for l in out.stdout.splitlines() if l.strip()]
    tmp_zip = pathlib.Path(lines[-1].strip())
    zf = zipfile.ZipFile(tmp_zip)
    preset = [n for n in zf.namelist() if "0.4 nozzle.json" in n and "Phrozen Arco" in n][0]
    data = json.loads(zf.read(preset).decode("utf-8"))
    zf.close()
    start = data["machine_start_gcode"]
    end = data["machine_end_gcode"]
    sl = start.split("\n")
    print(f"=== {label}   ({exe.name}, {exe.stat().st_size/1024:.0f} KB)")
    print(f"  resources        : {lines[0]}")
    print(f"  start[0]         : {sl[0]!r}")
    print(f"  start lines      : {len(sl)}")
    print(f"  STAR in start    : {'STAR' in [l.strip() for l in sl]}")
    print(f"  end gcode        : {end!r}")
    print(f"  STAR in end      : {'STAR' in end}")
    print(f"  PG28/P28/T0      : {'PG28' in sl}/{'P28' in sl}/{'T0' in sl}")
    print(f"  purge 1 / 2      : {'第一道' in start} / {'第二道' in start}")
    print(f"  retract_lift_abv : {data.get('retract_lift_above')}")
    try: tmp_zip.unlink()
    except Exception: pass
