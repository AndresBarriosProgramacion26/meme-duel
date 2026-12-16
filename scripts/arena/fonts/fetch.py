"""Fetch immutable upstream files once. Only this command uses the network."""
from hashlib import sha256
import os
from pathlib import Path
from urllib.parse import quote
from urllib.request import urlopen

REPO = Path(__file__).resolve().parents[3]
CACHE = Path(os.getenv("MD_FONT_WORK", REPO / "arena/out/font-work")).resolve() / "sources"
REV = "523d033d6cb47f4a80c58a35753646f5c3608a78"  # notofonts/noto-cjk Sans2.004
CJK = f"https://raw.githubusercontent.com/notofonts/noto-cjk/{REV}/"
EMOJI = "https://raw.githubusercontent.com/google/fonts/8b0a1d0f5983c89bc2b93f1b5fb55f9e252744b5/ofl/notoemoji/"
PYPI = "https://files.pythonhosted.org/packages/43/ef/3575cacafe63d7d78b639e815bb3637cd0a66c6365efc5aed636a92cdb12/"
WHEEL = "fonttools-4.69.1-py3-none-any.whl"
TTF = CJK + "Sans/Variable/TTF/Subset/"
SOURCES = {
    WHEEL: (PYPI, "20e9dfac71694d9eeae48bb53c877bdf43b914794d69a769940728a1929cc835"),
    "LICENSE": (CJK, "6a73f9541c2de74158c0e7cf6b0a58ef774f5a780bf191f2d7ec9cc53efe2bf2"),
    "NotoSansJP-VF.ttf": (TTF, "f4b373b226668ee33a6e54b02823dcd2d1209f17159f777421ae8c2275160369"),
    "NotoSansKR-VF.ttf": (TTF, "9e1d729e7e2b36f9ef439da102f8c134c10aabe46f1c843bf0aca5c043b86f76"),
    "NotoSansSC-VF.ttf": (TTF, "d68bafcb48a2707749396aa12bbbd833cb70401f3a9a689fd2902c7e0d295964"),
    "NotoSansTC-VF.ttf": (TTF, "ac091cc8cd19e848202afc8fe6d3809b4526c8fdbdb4be82da20c4f785949591"),
    "NotoEmoji[wght].ttf": (EMOJI, "de6c18832938afc99caf132b39d6a30a19bac7f2e812e28db2535b4608d27551"),
    "OFL.txt": (EMOJI, "500bb1ccf43df7bbb522112f9133a52b16e1c35e809632f5d8609b179152de5b"),
}


def verify_sources(download=False):
    for name, (base, expected) in SOURCES.items():
        path = CACHE / name
        cached = path.is_file()
        if cached:
            data = path.read_bytes()
        elif download:
            with urlopen(base + quote(name), timeout=120) as response:
                data = response.read()
        else:
            raise FileNotFoundError(f"Missing {name}. Run scripts/arena/fonts/fetch.py first.")
        if sha256(data).hexdigest() != expected:
            raise ValueError(f"SHA-256 mismatch for {path}")
        if not cached:
            path.write_bytes(data)
        if download:
            print(name, len(data), expected, flush=True)


if __name__ == "__main__":
    CACHE.mkdir(parents=True, exist_ok=True)
    verify_sources(download=True)
