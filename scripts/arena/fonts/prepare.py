"""Build horizontal static TTFs from a corpus. No system font install or runtime downloads."""
import argparse
import hashlib
from io import BytesIO
from pathlib import Path
import sys

from fetch import CACHE, REPO, WHEEL, verify_sources
from corpus import LANG, inventory

# The file is a hash-pinned pure Python wheel. Zip import avoids a global Python install.
verify_sources()
sys.path.insert(0, str(CACHE / WHEEL))
from fontTools import subset
from fontTools.pens.filterPen import DecomposingFilterPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables._c_m_a_p import CmapSubtable
from fontTools.varLib.instancer import instantiateVariableFont

WEIGHT = 500
FACES = {r: CACHE / f"NotoSans{r}-VF.ttf" for r in LANG}
FACES["EM"] = CACHE / "NotoEmoji[wght].ttf"
LATIN_VI = set(range(0x1EA0, 0x1EFA)) | set(map(ord, "ăĂâÂđĐêÊôÔơƠưƯ"))
COMMON = [(0x20, 0x7e), (0xa0, 0x24f), (0x300, 0x36f), (0x1e00, 0x1eff),
          (0x2000, 0x206f), (0x2190, 0x21ff), (0x25a0, 0x26ff),
          (0x3000, 0x303f), (0xff01, 0xffef)]
EXTRA = {"JP": [(0x3040, 0x30ff), (0x31f0, 0x31ff)],
         "KR": [(0x1100, 0x11ff), (0x3130, 0x318f)]}
PROBE = set(map(ord, "令骨直門一二三四五六七八九十百千万年月日時分秒"))


def points(region, corpus, available):
    extras = {u for lo, hi in COMMON + EXTRA.get(region, []) for u in range(lo, hi + 1)}
    return corpus[region] | LATIN_VI | PROBE | (extras & available)


def plan(corpus):
    available = {}
    for role, path in FACES.items():
        with TTFont(path, lazy=True) as src:
            available[role] = set(src.getBestCmap())
    required = {r: points(r, corpus, available[r]) for r in LANG}
    missing = set().union(*required.values()) - set().union(*available.values())
    if missing:
        raise ValueError("No source glyphs for " + ", ".join(f"U+{u:04X} {chr(u)}" for u in sorted(missing)))
    # Preserve the native character whenever this regional face has one.
    transfers = {r: {u: next(s for s in ("SC", "TC", "JP", "KR", "EM") if u in available[s])
                     for u in sorted(required[r] - available[r])} for r in LANG}
    local = {r: required.get(r, set()) & available[r] for r in FACES}
    for extra in transfers.values():
        for u, src in extra.items():
            local[src].add(u)
    return required, local, transfers


def instance(path, points):
    font = TTFont(path, lazy=True, recalcTimestamp=False)
    if font["OS/2"].fsType != 0 or [a.axisTag for a in font["fvar"].axes] != ["wght"]:
        raise ValueError(f"Unexpected source metadata in {path.name}")
    opts = subset.Options()
    opts.name_IDs = [0, 7, 8, 9, 10, 11, 12, 13, 14]
    opts.drop_tables += ["BASE", "vhea", "vmtx", "VORG", "DSIG"]
    ss = subset.Subsetter(options=opts)
    ss.populate(unicodes=points)
    ss.subset(font)
    instantiateVariableFont(font, {"wght": WEIGHT}, inplace=True, optimize=False)
    for tag in ("STAT", "DSIG"):
        if tag in font:
            del font[tag]
    return font


def transfer(dst, sources, extra):
    mapping = dict(dst.getBestCmap())
    glyphsets = {k: (sources[k].getGlyphSet(), sources[k].getBestCmap()) for k in set(extra.values())}
    order = dst.getGlyphOrder().copy()
    for u, role in extra.items():
        if u in mapping:
            raise ValueError(f"Unexpected duplicate U+{u:04X}")
        group, cmap = glyphsets[role]
        glyph = group[cmap[u]]
        scale = dst["head"].unitsPerEm / sources[role]["head"].unitsPerEm
        pen = TTGlyphPen(None)
        out = TransformPen(pen, (scale, 0, 0, scale, 0, 0))
        glyph.draw(DecomposingFilterPen(out, group, skipMissingComponents=False))
        converted = pen.glyph()
        converted.recalcBounds(dst["glyf"])
        name = f"md{u:05X}"
        mapping[u] = name
        dst["glyf"][name] = converted
        dst["hmtx"][name] = (round(glyph.width * scale), converted.xMin)
        order.append(name)
    dst.setGlyphOrder(order)
    # Legacy IMGUI reads BMP Unicode mappings. Format 12 also carries the two emoji.
    tables = []
    bmp = {u: n for u, n in mapping.items() if u < 0xffff}
    for fmt, platform, encoding in [(4, 0, 3), (4, 3, 1), (12, 0, 4), (12, 3, 10)]:
        tab = CmapSubtable.newSubtable(fmt)
        tab.platformID, tab.platEncID, tab.language = platform, encoding, 0
        tab.cmap = bmp if fmt == 4 else mapping
        tables.append(tab)
    dst["cmap"].tables = tables
    dst["OS/2"].recalcUnicodeRanges(dst)


def identify(face, role, notices):
    family = "Meme Duel Sans " + role
    ps = family.replace(" ", "") + "-Regular"
    keep = face["name"]
    keep.names = [record for record in keep.names if 7 <= record.nameID <= 14]
    values = {0: notices, 1: family, 2: "Regular", 3: "1.000;" + ps,
              4: family, 5: "Version 1.000", 6: ps}
    for index, text in values.items():
        keep.setName(text, index, 3, 1, 0x409)
    face["OS/2"].usWeightClass = WEIGHT
    face["OS/2"].fsSelection = 1 << 6
    face["head"].macStyle = 0
    face["head"].fontRevision = 1.0


def licenses():
    def copyright(role):
        with TTFont(FACES[role], lazy=True) as font:
            return font["name"].getDebugName(0)

    cjk, emoji = copyright("JP"), copyright("EM")
    if not cjk or not emoji:
        raise ValueError("Missing copyright notice")
    notice = (
        "Meme Duel Sans JP, KR, SC, TC\n"
        "SIL Open Font License 1.1. Both original licenses follow.\n"
        "Derived from Noto Sans CJK 2.004 and Noto Emoji. Each regional face\n"
        "was subset, instantiated at weight 500 and renamed. Missing characters\n"
        "come from the companion regional faces or monochrome emoji source.\n"
        "https://github.com/notofonts/noto-cjk/releases/tag/Sans2.004\n"
        "https://github.com/google/fonts/tree/8b0a1d0f5983c89bc2b93f1b5fb55f9e252744b5/ofl/notoemoji\n\n"
        "Noto Sans CJK\n" + cjk + "\n\n" + (CACHE / "LICENSE").read_text("utf-8").rstrip() +
        "\n\nNoto Emoji\n" + (CACHE / "OFL.txt").read_text("utf-8").rstrip() + "\n"
    )
    notice = "\n".join(line.rstrip() for line in notice.splitlines()) + "\n"
    return cjk + "\n" + emoji, notice.encode("utf-8")


def verify(data, role, required, extra):
    with TTFont(BytesIO(data), lazy=True, checkChecksums=2) as face:
        for tag in face.reader.keys():
            face.reader[tag]
        if "glyf" not in face or {"fvar", "gvar", "STAT", "CFF ", "CFF2"} & set(face.keys()):
            raise ValueError(f"{role} is not a static TrueType face")
        if face["OS/2"].fsType or face["OS/2"].usWeightClass != WEIGHT:
            raise ValueError(f"{role} invalid font flags")
        if face["name"].getDebugName(1) != "Meme Duel Sans " + role:
            raise ValueError(f"{role} wrong family")
        cmap = face.getBestCmap()
        for u in required:
            if u not in cmap or face.getGlyphID(cmap[u]) == 0:
                raise ValueError(f"{role} U+{u:04X} missing or mapped to .notdef")
            if u in extra and not face["glyf"][cmap[u]].numberOfContours:
                raise ValueError(f"{role} U+{u:04X} has no contours")
        print(role, len(data), "bytes,", len(cmap), "mapped,", len(extra), "borrowed,",
              hashlib.sha256(data).hexdigest(), flush=True)


def render():
    required, local, transfers = plan(inventory())
    notices, legal = licenses()
    outputs = {"CJK-OFL.txt": legal}
    sources = {r: instance(FACES[r], codes) for r, codes in local.items() if codes}
    try:
        for role in LANG:
            face = sources[role]
            transfer(face, sources, transfers[role])
            identify(face, role, notices)
            output = BytesIO()
            face.save(output)
            data = output.getvalue()
            verify(data, role, required[role], transfers[role])
            outputs[f"MemeDuelSans{role}.ttf"] = data
    finally:
        for face in sources.values():
            face.close()
    return outputs


def build(target, check):
    # Validate all four faces in memory before changing any outputs.
    outputs = render()
    for name, data in outputs.items():
        path = target / name
        if path.is_file():
            old = path.read_bytes()
            if path.suffix == ".txt":
                old = old.replace(b"\r\n", b"\n")
            if data == old:
                continue
        if check:
            raise ValueError(f"{path} is missing or out of date. Run prepare.py.")
        target.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
        print("Wrote", path)
    print("Total TTF bytes", sum(len(d) for name, d in outputs.items() if name.endswith(".ttf")))


if __name__ == "__main__":
    cli = argparse.ArgumentParser()
    cli.add_argument("--out", type=Path, default=REPO / "arena/assets/fonts")
    cli.add_argument("--check", action="store_true", help="Compare the build in memory without writing files.")
    args = cli.parse_args()
    build(args.out, args.check)
