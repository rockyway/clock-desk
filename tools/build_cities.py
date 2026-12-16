"""Builds src/ZoneFloat/Assets/cities.tsv.gz from a GeoNames dump folder.

Usage: python tools/build_cities.py <folder with cities5000.txt, countryInfo.txt, admin1CodesASCII.txt>
Source: https://download.geonames.org/export/dump/ (CC BY 4.0)
"""
import gzip, pathlib, re, sys, unicodedata

src = pathlib.Path(sys.argv[1])
out = pathlib.Path(__file__).resolve().parent.parent / "src/ZoneFloat/Assets/cities.tsv.gz"
SPECIAL = str.maketrans({"ø": "o", "ł": "l", "đ": "d", "ß": "ss", "æ": "ae", "œ": "oe", "ı": "i", "ð": "d", "þ": "th"})


def fold(s):
    s = unicodedata.normalize("NFD", s.lower().translate(SPECIAL))
    return "".join(c for c in s if not unicodedata.combining(c))


def rows(name):
    for line in (src / name).read_text(encoding="utf-8").splitlines():
        if line and not line.startswith("#"):
            yield line.split("\t")


lines = [f"C\t{r[0]}\t{r[1]}\t{r[4]}" for r in rows("countryInfo.txt")]
lines += [f"R\t{r[0]}\t{r[1]}" for r in rows("admin1CodesASCII.txt")]
# PPLX = a district of a city, PPLQ/PPLH/PPLW = abandoned, historical or destroyed places.
cities = [r for r in rows("cities5000.txt") if r[17] and r[7] not in ("PPLX", "PPLQ", "PPLH", "PPLW")]
cities.sort(key=lambda r: -int(r[14] or 0))
for r in cities:
    key, alts = fold(r[2] or r[1]), []
    if int(r[14] or 0) >= 100_000:
        for alt in r[3].split(","):
            a = fold(alt)
            if re.fullmatch(r"[a-z][a-z .'\-]{1,30}", a) and a != key and a not in alts:
                alts.append(a)
    lines.append("\t".join([r[1], "" if key == fold(r[1]) else key, r[8], r[10], r[17], "|".join(alts)]))
out.write_bytes(gzip.compress("\n".join(lines).encode("utf-8"), 9, mtime=0))
print(len(cities), "cities,", out.stat().st_size, "bytes")
