import json
from pathlib import Path

encodings = ["cp1251", "cp1252", "latin1", "utf-8", "utf-16", "utf-16le", "utf-16be", "cp866", "koi8-r", "mac_cyrillic"]
value = json.loads(Path("products_seed.json").read_text(encoding="utf-8"))[1]["name"]

results = {}

for enc1 in encodings:
    try:
        b = value.encode(enc1)
    except Exception:
        continue
    for dec1 in encodings:
        try:
            s1 = b.decode(dec1)
        except Exception:
            continue
        for enc2 in encodings:
            try:
                b2 = s1.encode(enc2)
            except Exception:
                continue
            for dec2 in encodings:
                try:
                    s2 = b2.decode(dec2)
                except Exception:
                    continue
                score = sum(0x0400 <= ord(ch) <= 0x04FF for ch in s2) / max(1, len(s2))
                if score > 0.7:
                    results.setdefault((enc1, dec1, enc2, dec2), s2)

for combo, text in results.items():
    print(combo, "->", text)
