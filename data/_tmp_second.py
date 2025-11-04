import json
from pathlib import Path
products = json.loads(Path("products_seed.json").read_text(encoding="utf-8"))
name = products[1]["name"]
print(name.encode("unicode_escape").decode())
