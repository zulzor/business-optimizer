import json
from pathlib import Path
text = Path("products_seed.json").read_text(encoding="utf-8-sig")
products = json.loads(text)
name = products[0]["name"]
fixed = name.encode("cp1251").decode("cp1252").encode("cp1252").decode("utf-8")
print(name)
print(fixed)
print([hex(ord(ch)) for ch in fixed])
