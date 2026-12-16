"""Validate a Meme Duel art ZIP. Only --stage can create a review directory."""
from __future__ import annotations

import argparse
import binascii
import hashlib
import io
import json
import re
import stat
import struct
import sys
import unicodedata
import warnings
import zipfile
import zlib
from pathlib import Path

try:
    from PIL import Image, ImageFile
except ImportError:
    raise SystemExit("Cần Python 3 và Pillow có hỗ trợ JPEG, PNG, WebP để kiểm tra ảnh.")

ROOT = Path(__file__).resolve().parents[2]
CATALOG = ROOT / "arena" / "data" / "art-inbox.json"
LOCAL = ROOT / "arena" / "local"
MIB = 1024 * 1024
FILE_LIMIT, TOTAL_LIMIT = 20 * MIB, 256 * MIB
META_LIMIT = 2 * MIB
FILM_LIMIT = 64 * MIB
FILM = "X1.mp4"
MAX_ENTRIES = 400
MAX_PIXELS = 32_000_000
FORMATS = {".jpg": "JPEG", ".jpeg": "JPEG", ".png": "PNG", ".webp": "WEBP"}
UNSAFE = re.compile(r'[\x00-\x1f\x7f\\:*?"<>|\u202a-\u202e\u2066-\u2069]')
DEVICE = re.compile(r"^(?:con|prn|aux|nul|conin\$|conout\$|(?:com|lpt)[0-9¹²³])(?:\.|$)", re.I)
# Mirror inbox/credit.mjs. A source is untrusted text, never a path or URL to open.
CREDIT_UNSAFE = re.compile(r"[\x00-\x1f\x7f-\x9f\u2028-\u202e\u2066-\u2069\ud800-\udfff]")
CREDIT_PRIVATE = re.compile(
    r"""(?:^|[\s\ufeff"'‘’“”«»(\[<{:=])(?:[a-z]:[\\/]|\\\\|file:|data:|javascript:)|https?://[^/?#\s\ufeff]+@"""
    r"|[?&](?:access_token|token|auth|password|signature|api_key)=")
# JS trim characters that remain after rejecting forbidden controls.
CREDIT_EDGES = (" \u00a0\u1680\u2000\u2001\u2002\u2003\u2004\u2005\u2006\u2007\u2008"
                "\u2009\u200a\u202f\u205f\u3000\ufeff")


class Reject(ValueError):
    """Messages must not expose local paths or private metadata."""


def require(condition, reason):
    if not condition:
        raise Reject(reason)


def unique_keys(pairs):
    result = {}
    for key, value in pairs:
        require(key not in result, "JSON lặp tên trường.")
        result[key] = value
    return result


def title_key(text):
    text = unicodedata.normalize("NFD", text).lower().replace("đ", "d")
    return re.sub(r"[^a-z0-9]+", " ", re.sub(r"[\u0300-\u036f]", "", text)).strip()


def title_hint(stem, titles):
    # A complete numeric title can precede a note or a filename suffix such as “- Copy”.
    if titles:
        key = title_key(stem)
        for title in sorted(titles, key=len, reverse=True):
            if key == title or key.startswith(title + " "):
                return titles[title]
    return None


def read_catalog():
    data = json.loads(CATALOG.read_text(encoding="utf-8-sig"), object_pairs_hook=unique_keys)
    require(data["version"] == 1 and re.fullmatch(r"[A-Z0-9-]{1,20}", data["batch"]),
            "Đợt nhận ảnh không hợp lệ.")
    cards = {}
    for index, row in enumerate(data["rows"], 1):
        no, code = row["no"], row["code"]
        require(no == f"{index:02}" and re.fullmatch(r"[A-Z0-9-]+", code) and code not in cards.values(),
                "Danh sách số hoặc mã lá không hợp lệ.")
        cards[no] = code
    require(0 < len(cards) <= 999, "Cần kiểm tra danh sách nhận ảnh.")
    reserved = {r["no"] for r in data["rows"] if r["category"] == "reserved"}
    titles = {title_key(r["title"]): r["no"] for r in data["rows"]
              if re.match(r"^[0-9]+[ ._\t-]", r["title"])}
    return data["batch"], cards, reserved, titles


def check_envelope(stream):
    # Bound the directory before zipfile builds its list of ZipInfo objects.
    stream.seek(0, 2)
    size = stream.tell()
    require(22 <= size <= TOTAL_LIMIT + 4 * MIB, "ZIP quá lớn hoặc không đầy đủ.")
    stream.seek(0)
    require(stream.read(4) == b"PK\x03\x04", "Cần tệp ZIP thông thường có ảnh bên trong.")
    stream.seek(max(0, size - 65557))
    tail = stream.read()
    pos = tail.rfind(b"PK\x05\x06")
    require(pos >= 0 and pos + 22 <= len(tail), "Không tìm thấy phần kết ZIP.")
    disk, start, count_here, count, length, offset, comment = struct.unpack_from("<4H2IH", tail, pos + 4)
    require(disk == start == 0 and 0 < count_here == count <= MAX_ENTRIES,
            "ZIP chia nhỏ hoặc có quá 400 mục.")
    require(pos + 22 + comment == len(tail) and length <= META_LIMIT and
            offset + length == size - len(tail) + pos and tail[max(0, pos - 20):pos - 16] != b"PK\x06\x07",
            "Chỉ nhận ZIP tiêu chuẩn, không nhận ZIP64 hoặc dữ liệu nối thêm.")
    stream.seek(0)
    return count


def safe_paths(infos):
    names, files = set(), set()
    total = 0
    for index, info in enumerate(infos, 1):
        original = info.orig_filename
        name = original[:-1] if info.is_dir() else original
        parts = name.split("/")
        require(original == info.filename and len(original) <= 1024 and len(parts) <= 32 and
                not UNSAFE.search(original) and all(
                    p and len(p) <= 255 and p not in {".", ".."} and p == p.strip()
                    and not p.endswith(".") and not DEVICE.match(p) for p in parts
                ), f"Mục {index} có đường dẫn không an toàn.")
        key = unicodedata.normalize("NFC", name).casefold()
        require(key not in names, f"Mục {index} trùng đường dẫn.")
        names.add(key)
        if not info.is_dir():
            files.add(key)
        mode = stat.S_IFMT(info.external_attr >> 16)
        require(mode in {0, stat.S_IFDIR if info.is_dir() else stat.S_IFREG}
                and not info.external_attr & 0x400, f"Mục {index} là liên kết hoặc tệp đặc biệt.")
        require(info.compress_type in {zipfile.ZIP_DEFLATED, zipfile.ZIP_STORED} and
                not info.flag_bits & (1 | 0x20 | 0x40), f"Mục {index} mã hóa hoặc dùng kiểu nén không hỗ trợ.")
        movie = parts[-1].casefold() == FILM.casefold()
        limit = FILM_LIMIT if movie else FILE_LIMIT
        require(0 <= info.file_size <= limit and (not info.is_dir() or info.file_size == 0),
                f"Mục {index} quá {64 if movie else 20} MiB hoặc khai sai thư mục.")
        require(info.file_size <= max(MIB, info.compress_size * 200),
                f"Mục {index} có tỷ lệ nén bất thường.")
        total += info.file_size
        require(total <= TOTAL_LIMIT + META_LIMIT, "Dữ liệu sau giải nén quá lớn.")
    for name in names:
        parts = name.split("/")
        require(not any("/".join(parts[:i]) in files for i in range(1, len(parts))),
                "Trùng tên giữa thư mục và tệp.")


def position(parts, cards, is_dir=False, titles=None):
    dirs = parts if is_dir else parts[:-1]
    labels = [p for p in dirs if re.fullmatch(r"[0-9]+", p)]
    hint = None
    if not is_dir:
        # Keep this in sync with inbox/files.mjs. Never turn a title into
        # the serial of another card, or infer a slot from a card code alone.
        stem = re.sub(r"\s*\([0-9]+\)$", "", Path(parts[-1]).stem)
        hint = title_hint(stem, titles)
        prefix = not hint and re.match(r"^([0-9]+)(?=$|[ ._\t-])", stem)
        if prefix:
            labels.append(prefix[1])
            stem = stem[prefix.end():].lstrip(" ._\t-")
        name = stem.upper()
        hint = hint or title_hint(name, titles)
        if name and not hint:
            for no, code in sorted(cards.items(), key=lambda pair: -len(pair[1])):
                if name == code or (name.startswith(code) and name[len(code)] in " ._\t-"):
                    hint = no
                    break
    choices = {f"{int(n):02}" for n in labels}
    require(choices <= cards.keys(), "Số nằm ngoài danh sách đợt này.")
    require(len(choices) <= 1, "Số ở thư mục và tên tệp không khớp.")
    if hint and hint not in choices:
        raise Reject(f"Tên tệp nhắc đến {cards[hint]} ở số {hint}. Hãy kiểm tra và đặt lại tên theo số.")
    require(is_dir or choices, "Thiếu số ở tên tệp hoặc tên thư mục.")
    return next(iter(choices), None)


def member(archive, info):
    # Reading to EOF also checks the local header, overlap and the ZIP CRC.
    with archive.open(info) as f:
        data = f.read(info.file_size + 1)
    require(len(data) == info.file_size and binascii.crc32(data) == info.CRC,
            "Kích thước hoặc CRC trong ZIP không khớp.")
    return data


def decode(data, ext):
    kind = FORMATS[ext]
    valid = {
        "JPEG": data.startswith(b"\xff\xd8\xff") and data.endswith(b"\xff\xd9"),
        "PNG": data.startswith(b"\x89PNG\r\n\x1a\n") and data.endswith(b"\0\0\0\0IEND\xaeB\x60\x82"),
        "WEBP": data[:4] == b"RIFF" and data[8:12] == b"WEBP" and
        int.from_bytes(data[4:8], "little") + 8 == len(data),
    }
    require(valid[kind], "Ảnh hỏng, có dữ liệu thừa hoặc tên không đúng định dạng.")
    require(not ImageFile.LOAD_TRUNCATED_IMAGES, "Cần tắt chế độ đọc ảnh cắt cụt.")
    try:
        with warnings.catch_warnings():
            warnings.simplefilter("error", Image.DecompressionBombWarning)
            with Image.open(io.BytesIO(data), formats=[kind]) as img:
                w, h = img.size
                require(img.format == kind and w > 0 and h > 0, "Định dạng ảnh không hợp lệ.")
                require(w * h <= MAX_PIXELS and max(w, h) <= 12000,
                        "Vượt 32 triệu điểm ảnh hoặc 12.000 px mỗi chiều.")
                img.verify()
            # verify() alone does not force JPEG or WebP pixel decoding.
            with Image.open(io.BytesIO(data), formats=[kind]) as img:
                animated = (getattr(img, "n_frames", 1) != 1 or getattr(img, "is_animated", False)
                            or (kind == "PNG" and "loop" in img.info)
                            or (kind == "WEBP" and data[12:16] == b"VP8X" and data[20] & 2))
                require(not animated, "Chỉ nhận ảnh tĩnh.")
                img.load()
                exif = bool(img.info.get("exif"))
    except Reject:
        raise
    except (Image.DecompressionBombError, Image.DecompressionBombWarning):
        raise Reject("Tệp khai báo quá nhiều điểm ảnh.") from None
    except Exception:
        raise Reject("Không giải mã được ảnh. Kiểm tra tệp gốc và phần mở rộng.") from None
    notes = []
    if min(w, h) < 600:
        notes.append("Cạnh ngắn dưới 600 px.")
    if max(w, h) > 1.8 * min(w, h):
        notes.append("Khung rất dài, dễ mất chi tiết.")
    if exif:
        notes.append("Có EXIF. Kiểm tra vị trí và hướng ảnh trước khi chia sẻ.")
    return w, h, notes


def check_movie(data):
    """Check the container only. Never follow URLs, launch a decoder or install the clip."""
    pos = count = 0
    found = set()
    error = "X1.mp4 thiếu dữ liệu. Cần tệp MP4 nguyên bản."
    while pos < len(data):
        require(pos + 8 <= len(data) and count < 4096, error)
        size, kind = struct.unpack_from(">I4s", data, pos)
        header = 8
        if size == 1:
            require(pos + 16 <= len(data), error)
            size = struct.unpack_from(">Q", data, pos + 8)[0]
            header = 16
        elif size == 0:
            size = len(data) - pos
        require(header <= size <= len(data) - pos, error)
        if count == 0:
            require(kind == b"ftyp" and size >= header + 8, error)
            require(data[pos + header:pos + header + 4] in
                    {b"isom", b"iso2", b"iso4", b"iso5", b"iso6", b"avc1", b"mp41", b"mp42", b"M4V ", b"MSNV", b"dash"},
                    "Cần MP4. Kiểm tra định dạng gốc của clip X1.")
        if kind in (b"moov", b"mdat"):
            require(size > header, error)
            found.add(kind)
        pos += size
        count += 1
    require(found == {b"moov", b"mdat"}, error)


def photo_credit(value, no):
    label = f"Ảnh {no} trong manifest.json"
    require(type(value) is dict and value and value.keys() <= {"source", "atMs"},
            f"{label} cần nguồn hoặc mốc thời gian hợp lệ.")
    credit = {}
    if "source" in value:
        text = value["source"]
        require(type(text) is str and not CREDIT_UNSAFE.search(text), f"{label} cần nguồn viết trên một dòng.")
        text = unicodedata.normalize("NFC", text.strip(CREDIT_EDGES))
        require(text and len(text.encode("utf-8")) <= 512, f"{label} cần nguồn dài từ 1 đến 512 byte UTF-8.")
        # JS /iu matches long s but keeps dotless ı and dotted İ distinct from ASCII i.
        folded = text.lower().replace("\u017f", "s")
        require(not CREDIT_PRIVATE.search(folded), f"{label} có đường dẫn máy hoặc thông tin riêng cần gỡ.")
        credit["source"] = text
    if "atMs" in value:
        ms = value["atMs"]
        require(type(ms) is int and 0 <= ms <= 359_999_999, f"{label} có mốc thời gian không hợp lệ.")
        credit["atMs"] = ms
    return credit


def match_manifest(payload, batch, rows, selected, film):
    try:
        data = json.loads(payload.decode("utf-8-sig"), object_pairs_hook=unique_keys)
    except (ValueError, RecursionError):
        raise Reject("manifest.json không phải JSON hợp lệ.") from None
    required = {"version", "batch", "rows"}
    require(type(data) is dict and set(data) in (required, required | {"film"})
            and type(data["version"]) is int and data["version"] in (1, 2) and data["batch"] == batch,
            "manifest.json sai đợt hoặc phiên bản.")
    require(("film" in data) == (film is not None), "Thông tin clip X1 khác manifest.json.")
    if "film" in data:
        record = data["film"]
        required_fields = {"file", "bytes", "crc32"}
        require(film is not None and type(record) is dict and
                set(record) in (required_fields, required_fields | {"impactMs"}) and
                all(type(record[k]) is type(film[k]) and record[k] == film[k] for k in required_fields),
                "Clip X1 khác thông tin trong manifest.json.")
        if "impactMs" in record:
            ms = record["impactMs"]
            require(type(ms) is int and 300 <= ms <= 86_400_000,
                    "Mốc căn nhịp X1 trong manifest.json không hợp lệ.")
            film["impactMs"] = ms
    records = data["rows"]
    require(type(records) is list and len(records) == len(rows), "Số ảnh khác manifest.json.")
    expected = {r["no"]: r for r in rows}
    fields = {"no", "code", "file", "bytes", "crc32", "width", "height"}
    allowed = (fields, fields | {"credit"}) if data["version"] == 2 else (fields,)
    credits = {}
    for entry in records:
        require(type(entry) is dict and set(entry) in allowed and type(entry["no"]) is str
                and entry["no"] in expected, "manifest.json sai trường, thiếu số hoặc trùng số.")
        no = entry["no"]
        row = expected.pop(no)
        require(all(type(entry[k]) is type(row[k]) and entry[k] == row[k] for k in fields)
                and selected[no].filename.split("/")[-1] == row["file"],
                f"Ảnh {no} khác tên, mã, kích thước hoặc CRC trong manifest.json.")
        if "credit" in entry:
            credits[no] = photo_credit(entry["credit"], no)
    require(data["version"] == 1 or credits, "manifest.json bản 2 cần ít nhất một ảnh có nguồn hoặc mốc thời gian.")
    # Only attach notes after the whole manifest matches, independently of ZIP or row order.
    for row in rows:
        if row["no"] in credits:
            row["credit"] = credits[row["no"]]


def scan(archive, report, cards, reserved, titles):
    manifests = []
    selected = {}
    hashes = {}
    meta_bytes = image_bytes = 0
    for index, info in enumerate(archive.infolist(), 1):
        parts = info.filename.rstrip("/").split("/")
        filename = parts[-1].casefold()
        try:
            position(parts if info.is_dir() else parts[:-1], cards, is_dir=True)
            if info.is_dir():
                member(archive, info)
                continue
            mac_meta = "__MACOSX" in parts[:-1] and filename.startswith("._")
            if filename in {"manifest.json", "huong-dan.txt", ".ds_store", "thumbs.db", "desktop.ini"} or mac_meta:
                meta_bytes += info.file_size
                require(meta_bytes <= META_LIMIT, "Tệp phụ vượt 2 MiB.")
                data = member(archive, info)
                if filename == "manifest.json":
                    require(len(data) <= 256 * 1024, "manifest.json quá lớn.")
                    manifests.append(data)
                else:
                    report["ignored"] += 1
                continue
            require(not any(p.startswith(".") or p.upper() == "__MACOSX" for p in parts),
                    "Có tệp hoặc thư mục ẩn. Chỉ gửi tệp gốc đã chọn.")
            if filename == FILM.casefold():
                require(position(parts[:-1], cards, is_dir=True) is None,
                        "Đặt X1.mp4 ngoài các thư mục ảnh đánh số.")
                require("X1" not in selected, "Chỉ nhận một clip X1.mp4.")
                image_bytes += info.file_size
                require(image_bytes <= TOTAL_LIMIT, "Tổng ảnh và clip vượt 256 MiB.")
                data = member(archive, info)
                check_movie(data)
                selected["X1"] = info
                report["film"] = {
                    "no": "X1", "code": "X1", "file": FILM, "bytes": len(data),
                    "crc32": f"{info.CRC:08x}", "sha256": hashlib.sha256(data).hexdigest(),
                }
                continue
            ext = Path(filename).suffix
            require(ext in FORMATS, "Chỉ nhận ảnh JPG, PNG, WebP và clip X1.mp4. Không nhận ZIP lồng nhau.")
            no = position(parts, cards, titles=titles)
            require(no not in selected, f"Trùng số {no}. Mỗi số chỉ nhận một ảnh.")
            image_bytes += info.file_size
            require(image_bytes <= TOTAL_LIMIT, "Tổng ảnh và clip vượt 256 MiB.")
            require(info.file_size > 0, "Ảnh trống.")
            data = member(archive, info)
            w, h, notes = decode(data, ext)
            if no in reserved:
                notes.append('Số giữ chỗ từ đợt trước, chỉ lưu riêng.')
            fingerprint = hashlib.sha256(data).hexdigest()
            if fingerprint in hashes:
                raise Reject(f"Ảnh {no} trùng nội dung với số {hashes[fingerprint]}.")
            hashes[fingerprint] = no
            selected[no] = info
            report["rows"].append({
                "no": no, "code": cards[no], "file": no + (".jpg" if ext == ".jpeg" else ext),
                "bytes": len(data), "crc32": f"{info.CRC:08x}", "sha256": fingerprint,
                "width": w, "height": h, "warnings": notes,
            })
        except Reject as exc:
            report["errors"].append(f"Mục {index}. {exc}")
    report["rows"].sort(key=lambda row: int(row["no"]))
    require(selected, "Chưa tìm thấy ảnh hoặc clip hợp lệ. Có thể để trống số chưa có ảnh.")
    require(len(manifests) <= 1, "Chỉ được có một manifest.json.")
    if manifests:
        match_manifest(manifests[0], report["batch"], report["rows"], selected, report["film"])
        report["manifest"] = True
    return selected


def stage(archive, selected, report):
    # Never extract member paths. Use a deterministic folder keyed by mappings
    # and content, an exclusive mkdir, and exclusive creates for every file.
    files = report["rows"] + ([report["film"]] if report["film"] else [])
    signature = "|".join(r["no"] + ":" + r["code"] + ":" + r["sha256"] for r in files)
    film = report["film"]
    if film and "impactMs" in film:
        signature += "|impactMs=" + str(film["impactMs"])
    credits = {r["no"]: r["credit"] for r in report["rows"] if "credit" in r}
    if credits:
        # Canonical keys bind each credit to its photo without changing v1 signatures.
        signature += "|credits=" + json.dumps(credits, sort_keys=True, ensure_ascii=False, separators=(",", ":"))
    name = report["batch"] + "-" + hashlib.sha256(signature.encode()).hexdigest()[:20]
    base = LOCAL / "anh-den"
    require(base.resolve() == base.absolute(), "Thư mục nhận ảnh không được là liên kết.")
    base.mkdir(exist_ok=True, parents=True)
    require(base.resolve() == base.absolute(), "Thư mục nhận ảnh đã thay đổi.")
    target = base / name
    try:
        target.mkdir()
    except FileExistsError:
        raise Reject("Gói này đã có trong khu duyệt. Không ghi đè.") from None
    paths = []
    try:
        for row in files:
            data = member(archive, selected[row["no"]])
            require(hashlib.sha256(data).hexdigest() == row["sha256"], "ZIP đã thay đổi sau khi kiểm tra.")
            path = target / row["file"]
            with path.open("xb") as stream:
                paths.append(path)
                stream.write(data)
        if film and "impactMs" in film:
            path = target / "X1.json"
            with path.open("x", encoding="utf-8", newline="\n") as stream:
                paths.append(path)
                json.dump({"version": 1, "sha256": film["sha256"], "impactMs": film["impactMs"]}, stream)
                stream.write("\n")
        relative = "arena/local/anh-den/" + name
        receipt = dict(report, ok=True, staged=relative)
        path = target / "bao-cao.json"
        with path.open("x", encoding="utf-8", newline="\n") as stream:
            paths.append(path)
            json.dump(receipt, stream, indent=2, ensure_ascii=False)
            stream.write("\n")
        return relative
    except BaseException:
        for path in paths:
            path.unlink(missing_ok=True)
        target.rmdir()
        raise


def inspect_zip(path, *, save=False):
    report = {"ok": False, "batch": None, "manifest": False, "rows": [],
              "ignored": 0, "errors": [], "staged": None, "film": None}
    try:
        report["batch"], cards, reserved, titles = read_catalog()
        with Path(path).open("rb") as stream:
            count = check_envelope(stream)
            with zipfile.ZipFile(stream) as archive:
                require(len(archive.infolist()) == count, "Số mục trong ZIP không khớp.")
                safe_paths(archive.infolist())
                selected = scan(archive, report, cards, reserved, titles)
                if not report["errors"] and save:
                    report["staged"] = stage(archive, selected, report)
                report["ok"] = not report["errors"]
    except Reject as exc:
        report["errors"].append(str(exc))
    except (zipfile.BadZipFile, zipfile.LargeZipFile, RuntimeError, zlib.error, EOFError, struct.error):
        report["errors"].append("ZIP hỏng, mã hóa, trùng vùng dữ liệu hoặc sai CRC.")
    except (ValueError, KeyError, TypeError, OverflowError, OSError):
        report["errors"].append("Không đọc được ZIP, danh sách nhận ảnh hoặc thư mục duyệt.")
    return report


def main():
    parser = argparse.ArgumentParser(description="Kiểm tra ZIP ảnh Meme Duel. Mặc định không ghi tệp.")
    parser.add_argument("zip", type=Path, help="Một tệp ZIP từ trang Gom ảnh hoặc tự nén theo số")
    parser.add_argument("--stage", action="store_true",
                        help="Lưu gói hợp lệ vào arena/local/anh-den để duyệt riêng")
    parser.add_argument("--json", action="store_true", help="In báo cáo JSON, không in đường dẫn gốc")
    options = parser.parse_args()
    report = inspect_zip(options.zip, save=options.stage)
    if options.json:
        print(json.dumps(report, ensure_ascii=False, indent=2))
    else:
        origin = "đã đối chiếu manifest" if report["manifest"] else "kiểm theo số"
        print(f"Meme Duel · {report['batch'] or '?'} · {len(report['rows'])} ảnh đọc được · {origin}")
        count = sum("credit" in row for row in report["rows"])
        if count:
            print(f"{count} ảnh có nguồn hoặc mốc thời gian.")
        for row in report["rows"]:
            print(f"{row['no']}  {row['code']:12} {row['width']} × {row['height']} px"
                  f"  · CRC32 {row['crc32']}  " + " ".join(row["warnings"]))
        if report["film"]:
            print(f"X1.mp4 · {report['film']['bytes']:,} byte · Đã kiểm tra vỏ MP4. Chưa xem nội dung.")
            if "impactMs" in report["film"]:
                print(f"Mốc ra đòn X1 ở {report['film']['impactMs']} ms. Cần đối chiếu khi phát.")
        if report["ignored"]:
            print(f"Đã bỏ qua {report['ignored']} tệp hướng dẫn hoặc tệp hệ thống.")
        for error in report["errors"]:
            print("Lỗi · " + error)
        if report["staged"]:
            print("Đã lưu để duyệt tại " + report["staged"] + ". Chưa đưa tệp vào game.")
        elif report["ok"]:
            print("Kiểm tra đạt. Chưa ghi tệp. Thêm --stage để lưu tệp riêng cho đội duyệt.")
        else:
            print("Không nhận gói này. Chưa đưa tệp vào game.")
    return 0 if report["ok"] else 2


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    raise SystemExit(main())
