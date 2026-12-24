"""Create a local Thunderstore/r2modman package from the compiled client DLL."""
from pathlib import Path
import json
import re
import struct
import zlib
import zipfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent
REPO = ROOT
manifest = json.loads((ROOT / "manifest.json").read_text(encoding="utf-8"))
palette = {"surface-1":"171611","surface-2":"25211B","line-strong":"88704A","line-control":"5A4934","accent":"E5BC78"}
def rgb(key):
    return tuple(bytes.fromhex(palette[key]))
version = ET.parse(ROOT / "src/ValheimModCore.csproj").findtext(".//Version")
assert version == manifest["version_number"], "Manifest and assembly versions differ"
assert re.fullmatch(r"[A-Za-z0-9_]{1,128}", manifest["name"])
assert re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version)
assert 0 < len(manifest["description"]) <= 250
assert manifest["dependencies"] == ["denikson-BepInExPack_Valheim-5.4.2360"]
dll = ROOT / "src" / "bin" / "Release" / "net462" / "ValheimModCore.dll"
assert dll.is_file() and dll.stat().st_size>0, "Build Core first"

# Original, procedurally drawn package icon. PNG 256 x 256, no external assets.
def png_chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

def icon():
    # Core's own visual identity: three adjustable controls on a dark,
    # brass-framed panel, rather than FarmChunk's sector/compass icon.
    rows = bytearray()
    for y in range(256):
        rows.append(0)
        for x in range(256):
            color = rgb("surface-1")
            if 12 <= x <= 243 and 12 <= y <= 243:
                edge = min(x - 12, 243 - x, y - 12, 243 - y)
                if edge < 3 or 6 <= edge < 8:
                    color = rgb("line-strong")
                elif edge >= 9:
                    color = rgb("surface-2")
            if 38 <= x <= 217 and 38 <= y <= 217:
                for center, handle in ((76, 91), (128, 164), (180, 119)):
                    if abs(y - center) <= 6 and 44 <= x <= 211:
                        color = rgb("line-control")
                        if x <= handle:
                            color = rgb("accent")
                    if abs(x - handle) <= 11 and abs(y - center) <= 18:
                        color = rgb("surface-1")
                        if abs(x - handle) >= 8 or abs(y - center) >= 15:
                            color = rgb("accent")
            rows.extend(color)
    return (b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", struct.pack(">IIBBBBB", 256, 256, 8, 2, 0, 0, 0))
            + png_chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + png_chunk(b"IEND", b""))

dist = ROOT / "dist"
dist.mkdir(exist_ok=True)
target = dist / f"asboldyrev-ValheimModCore-{version}.zip"
with zipfile.ZipFile(target, "w", compression=zipfile.ZIP_DEFLATED) as z:
    z.write(ROOT / "manifest.json", "manifest.json")
    z.write(ROOT / "README.md", "README.md")
    z.write(ROOT / "CHANGELOG.md", "CHANGELOG.md")
    z.write(REPO / "LICENSE", "LICENSE")
    z.writestr("icon.png", icon())
    z.write(dll, "plugins/ValheimModCore.dll")
with zipfile.ZipFile(target) as z:
    assert z.testzip() is None
    expected = {"manifest.json", "README.md", "CHANGELOG.md", "LICENSE", "icon.png", "plugins/ValheimModCore.dll"}
    assert set(z.namelist()) == expected
    assert json.loads(z.read("manifest.json")) == manifest
    assert z.read("plugins/ValheimModCore.dll") == dll.read_bytes()
    for name in ("README.md", "CHANGELOG.md", "LICENSE"):
        assert z.read(name).decode("utf-8").strip()
    assert struct.unpack(">II", z.read("icon.png")[16:24]) == (256, 256)
print(f"Verified package: {target}")
