"""Collect runtime text separately for each regional typeface."""
import json
from unicodedata import normalize

from fetch import REPO

LANG = {"JP": "ja", "KR": "ko", "SC": "zh-Hans", "TC": "zh-Hant"}
DATA = REPO / "arena/data"
I18N = DATA / "i18n"


def read_json(path):
    return json.loads(path.read_text("utf-8-sig"))


def characters(text):
    # Keep accents in both the original and normalized forms. IMGUI also shows
    # uppercase titles and separate words composed from several messages.
    text = text + normalize("NFC", text)
    return {ord(c) for c in text + text.upper() if c.isprintable() or c in "\u00a0\u3000"}


def read(path):
    if path.suffix == ".json":
        return characters(json.dumps(read_json(path), ensure_ascii=False))
    return characters(path.read_text("utf-8-sig"))


def inventory():
    # Titles and evidence retain their original spelling in every language.
    shared = characters("日本語 한국어 简体中文 繁體中文 Tiếng Việt • LP ★ × → … 「」『』（）［］／、，。！：？・")
    files = sorted((REPO / "unity/MemeDuel/Assets/Scripts").rglob("*.cs"))
    if not files:
        raise ValueError("Unity scripts missing")
    files.extend(DATA / name for name in (
        "source.json", "art-inbox.json", "print-aliases.json",
        "academy.json", "practice.json", "showcase.json", "tutorials.json",
        "presets.json", "rules.tsv", "strategy.tsv", "tags.json",
    ))
    for path in files:
        shared.update(read(path))
    # MemeSource.Draw shows the notes and names. Full URLs and individual
    # photographer credits live in the separately rendered HTML guide.
    for review in read_json(DATA / "meme-review.json").values():
        shared.update(characters(review["meme"] + " " + review["note"]))

    # Match the messages tables and per-locale Academy files in languages.mjs.
    regional = {r: read(I18N / lang / "academy.json") for r, lang in LANG.items()}
    columns = read_json(I18N / "common.json")["locales"]
    for path in sorted(I18N.glob("*.json")):
        table = read_json(path)
        if table["locales"] != columns:
            raise ValueError(f"Unexpected column order in {path.name}")
        for key, row in table["messages"].items():
            if path.name == "cards.json" and key == "recipe.0" and row == [""] * len(columns):
                continue  # Cards with no material requirement.
            if len(row) != len(columns) or any(not isinstance(v, str) or not v.strip() for v in row):
                raise ValueError(f"Incomplete translation in {path.name} / {key}")
            shared.update(characters(row[columns.index("vi")]))
            for role, language in LANG.items():
                regional[role].update(characters(row[columns.index(language)]))
    return {role: shared | chars for role, chars in regional.items()}
