import json
from pathlib import Path

def fix_text(value: str) -> str:
    if not isinstance(value, str) or not value:
        return value
    try:
        step = value.encode("cp1251", errors="strict").decode("cp1252", errors="strict")
        repaired = step.encode("cp1252", errors="strict").decode("utf-8", errors="strict")
    except UnicodeError:
        return value
    return repaired

products = json.loads(Path("products_seed.json").read_text(encoding="utf-8"))
name = products[1]["name"]
print(name.encode("unicode_escape").decode())
fixed = fix_text(name)
print(fixed.encode("unicode_escape").decode())
