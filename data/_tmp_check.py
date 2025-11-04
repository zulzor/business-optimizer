from pathlib import Path
text = Path("products_seed.json").read_text(encoding="utf-8")
print(text.encode("unicode_escape").decode())
