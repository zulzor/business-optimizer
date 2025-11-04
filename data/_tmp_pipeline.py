import json
from pathlib import Path
value = json.loads(Path("products_seed.json").read_text(encoding="utf-8"))[0]["name"]
step1 = value.encode("cp1251").decode("latin1")
fixed = step1.encode("latin1").decode("utf-8")
print(fixed.encode("unicode_escape").decode())
