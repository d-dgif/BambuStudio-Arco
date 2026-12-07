# -*- coding: utf-8 -*-
"""Flag values whose JSON type differs from what Bambu Studio's own profiles use."""
import json
import pathlib
import collections

BAMBU = pathlib.Path(r"C:\Program Files\Bambu Studio\resources\profiles")
OUT = pathlib.Path(__file__).resolve().parent.parent


def load(p):
    return json.loads(p.read_text(encoding="utf-8-sig"))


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


types = collections.defaultdict(lambda: collections.defaultdict(int))
for p in BAMBU.rglob("*.json"):
    try:
        d = load(p)
    except Exception:
        continue
    kind = d.get("type")
    if not isinstance(kind, str):
        continue
    for k, v in d.items():
        types[(kind, k)][jtype(v)] += 1

problems = 0
for path in sorted(OUT.joinpath("Phrozen").rglob("*.json")):
    data = load(path)
    kind = data.get("type")
    for k, v in data.items():
        expected = types.get((kind, k))
        if not expected or k in {"type", "name", "from", "instantiation", "setting_id", "inherits"}:
            continue
        mine = jtype(v)
        if mine not in expected:
            problems += 1
            print(f"{path.parent.name}/{path.name}: {k} = {mine} {v!r}  (bambu uses {dict(expected)})")
print(f"\n{misplaced if False else problems} type mismatches")
