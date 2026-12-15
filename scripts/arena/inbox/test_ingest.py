"""Offline validation tests. Fixtures are existing files, never re-encoded."""
import binascii
import copy
import hashlib
import io
import json
import stat
import sys
import tempfile
import unicodedata
import unittest
import warnings
import zipfile
from contextlib import redirect_stdout
from pathlib import Path
from unittest.mock import patch

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import ingest

ROOT = ingest.ROOT
PNG = (ROOT / "arena/assets/mark.png").read_bytes()
OTHER = (ROOT / "arena/assets/award-8.png").read_bytes()
JPEG = (ROOT / "tests/visual/evidence/card-qa-frames-mobile-before-after.jpg").read_bytes()
WEBP = (ROOT / "public/cards/server-lau-doi-nhat.webp").read_bytes()


class Intake(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.base = Path(directory.name)
        self.archive = self.base / "archive.zip"
        self.local = self.base / "review"
        local = patch.object(ingest, "LOCAL", self.local)
        local.start()
        self.addCleanup(local.stop)
        self.batch, self.cards, self.reserved, self.titles = ingest.read_catalog()

    def pack(self, entries, method=zipfile.ZIP_DEFLATED):
        with warnings.catch_warnings():
            warnings.filterwarnings("ignore", message="Duplicate name.*", category=UserWarning)
            with zipfile.ZipFile(self.archive, "w", compression=method) as z:
                for name, data in entries:
                    z.writestr(name, data)

    def assert_rejected(self, entries, message=None, **kwargs):
        self.pack(entries, **kwargs)
        report = ingest.inspect_zip(self.archive, save=True)
        self.assertFalse(report["ok"], report)
        self.assertTrue(report["errors"])
        self.assertFalse(self.local.exists())
        if message:
            self.assertIn(message, " ".join(report["errors"]))

    def photo_row(self, no="01", data=PNG):
        w, h, _ = ingest.decode(data, ".png")
        return {"no": no, "code": self.cards[no], "file": no + ".png", "bytes": len(data),
                "crc32": f"{binascii.crc32(data):08x}", "width": w, "height": h}

    def test_default_is_dry_and_sparse_manual_zip_round_trips(self):
        self.pack([("ảnh/1_ten.JPEG", JPEG), ("ảnh/03/tuỳ ý.WeBP", WEBP), ("ảnh/04/", b""),
                   ("ảnh/07.PNG", PNG), ("ảnh/HUONG-DAN.txt", b"Instructions"),
                   ("ảnh/.DS_Store", b"x"), ("__MACOSX/._1_ten.JPEG", b"metadata")])
        report = ingest.inspect_zip(self.archive)
        self.assertTrue(report["ok"], report)
        self.assertFalse(self.local.exists())
        self.assertFalse(report["manifest"])
        self.assertEqual(report["ignored"], 3)
        self.assertEqual([r["no"] for r in report["rows"]], ["01", "03", "07"])
        self.assertTrue(report["rows"][1]["warnings"])
        self.assertNotIn("tuỳ ý", json.dumps(report, ensure_ascii=False))
        result = ingest.inspect_zip(self.archive, save=True)
        self.assertTrue(result["ok"], result)
        staged = self.local / "anh-den" / Path(result["staged"]).name
        self.assertEqual(sorted(p.name for p in staged.iterdir()), ["01.jpg", "03.webp", "07.png", "bao-cao.json"])
        for name, data in (("01.jpg", JPEG), ("03.webp", WEBP), ("07.png", PNG)):
            self.assertEqual((staged / name).read_bytes(), data)
        self.assertEqual(json.loads((staged / "bao-cao.json").read_text(encoding="utf-8")), result)
        (staged / "01.jpg").write_bytes(b"reviewed")
        again = ingest.inspect_zip(self.archive, save=True)
        self.assertFalse(again["ok"])
        self.assertIn("Không ghi đè", " ".join(again["errors"]))
        self.assertEqual((staged / "01.jpg").read_bytes(), b"reviewed")

    def test_cannot_sneak_partial_stage_through_validation(self):
        self.assert_rejected([("01.png", PNG), ("03.jpg", b"missing")])
        self.pack([("01.png", PNG), ("02.png", OTHER)])
        with patch.object(ingest, "member", side_effect=[PNG, OTHER, PNG, PNG]):
            result = ingest.inspect_zip(self.archive, save=True)
        self.assertFalse(result["ok"])
        self.assertFalse(list((self.local / "anh-den").iterdir()))

    def test_bad_names_and_ambiguous_numbers(self):
        for path in ("../01.png", "album/../01.png", "/01.png", "a//01.png", "C:/01.png",
                     "a./01.png", "a /01.png", "01.png:extra", "NUL/01.png",
                     "01_\u202ex.png", "01/./01.png", "01.png.", "01.png ", "01/CON.png"):
            with self.subTest(path=path):
                self.assert_rejected([(path, PNG)], "đường dẫn")
        # ZipFile.writestr normalizes backslashes on Windows. Check raw names too.
        self.pack([("a/01.png", PNG)])
        data = self.archive.read_bytes()
        for unsafe in (rb"a\01.png", b"a\0" + b"01.png"):
            self.archive.write_bytes(data.replace(b"a/01.png", unsafe))
            self.assertFalse(ingest.inspect_zip(self.archive, save=True)["ok"])
            self.assertFalse(self.local.exists())
        for path in ("00.png", "1000.png", "0/01.png", "999/01.png"):
            with self.subTest(path=path):
                self.assert_rejected([(path, PNG)], "ngoài danh sách")
        self.assert_rejected([("01.png", PNG), ("987/", b"")], "ngoài danh sách")
        self.assert_rejected([("01/02.png", PNG)], "không khớp")
        self.assert_rejected([("01/02/a.png", PNG)], "không khớp")
        self.assert_rejected([("image.png", PNG)], "Thiếu số")
        self.assert_rejected([("01_a.png", PNG), ("1/a.png", OTHER)], "Trùng số")
        self.assert_rejected([("01.png", PNG), ("01.PNG", OTHER)], "trùng đường dẫn")
        self.assert_rejected([("01.png", PNG), ("01.png", OTHER)], "trùng đường dẫn")
        self.assert_rejected([("01.png", PNG), ("02.png", PNG)], "trùng nội dung")
        self.assert_rejected([("01.png", PNG), ("01.png/02.png", OTHER)], "Trùng tên")

    def test_card_codes_and_title_numbers_cannot_silently_change_a_slot(self):
        for name, expected in (("80 Chữ Ký, 35 Sinh Viên.png", "SV-04"),
                               ("80 Chữ Ký, 35 Sinh Viên_bản gốc.png", "SV-04"),
                               ("01_80-chu-ky-35-sinh-vien-ban-goc.png", "SV-04"),
                               ("100-nguoi-dau-1-khi-dot.png", "N19"),
                               ("100 Người Đấu 1 Khỉ Đột (1).png", "N19"),
                               ("100 Người Đấu 1 Khỉ Đột - Copy.png", "N19"),
                               ("100/100-nguoi-dau-1-khi-dot_2.png", "N19"),
                               ("01_HY8(2).png", "HY8"),
                               ("01_hy8.png", "HY8"), ("02-TG-13_meme.png", "TG-13"),
                               ("01/BD12.png", "BD12"), ("01/001.BD12.png", "BD12"),
                               ("PK12.png", "PK12")):
            with self.subTest(name=name):
                self.assert_rejected([(name, PNG)], expected)
        for name in ("01.png", "01 (1).png", "1/anh.png", "001_AH-14_meme.png", "01_n19a.png",
                     "01/ah-14.png", "01/01-ah-14.png", "01/1_ten.png"):
            with self.subTest(name=name):
                self.pack([(name, PNG)])
                report = ingest.inspect_zip(self.archive)
                self.assertTrue(report["ok"], report)
                self.assertEqual(report["rows"][0]["no"], "01")
        self.pack([("29/80 Chữ Ký, 35 Sinh Viên.png", PNG), ("108_100 Người Đấu 1 Khỉ Đột.png", OTHER)])
        report = ingest.inspect_zip(self.archive)
        self.assertTrue(report["ok"], report)
        self.assertEqual([r["code"] for r in report["rows"]], ["SV-04", "N19"])

    def test_numbered_titles_with_suffixes_keep_explicit_matching_slots(self):
        self.pack([(unicodedata.normalize("NFD", "29/80 Chữ Ký, 35 Sinh Viên_bản gốc.png"), PNG),
                   ("108_100 Người Đấu 1 Khỉ Đột - Copy.png", OTHER),
                   ("100_nguoi_dau_1_khi_dotx.webp", WEBP), ("80_TN13 - Copy.jpg", JPEG)])
        report = ingest.inspect_zip(self.archive)
        self.assertTrue(report["ok"], report)
        self.assertEqual([(r["no"], r["code"]) for r in report["rows"]],
                         [("29", "SV-04"), ("80", "TN13"), ("100", "MM-13"), ("108", "N19")])

    def test_hidden_thumbnails_are_not_contributions(self):
        for path in ("05/.thumbnails/preview.png", ".album/02.png", "06/.photo.png",
                     "__MACOSX/04.png", ".backup/X1.mp4"):
            with self.subTest(name=path):
                self.assert_rejected([(path, PNG), ("01.png", OTHER)], "thư mục ẩn")
                self.assertNotIn(path, json.dumps(ingest.inspect_zip(self.archive)))

    def test_non_image_and_truncated_bytes(self):
        for file, data in (("01.png", b""), ("01.png", WEBP), ("01.jpg", PNG), ("01.webp", JPEG),
                           ("01.jpg", JPEG[:-2]), ("01.jpg", b"\xff\xd8\xffoops\xff\xd9"),
                           ("01.png", PNG[:80] + PNG[-12:]), ("01.webp", WEBP + b"x"),
                           ("01.exe", PNG), ("01.zip", PNG), ("01.txt", b"test"), ("01.gif", b"GIF89a")):
            with self.subTest(file=file, size=len(data)):
                self.assert_rejected([(file, data)])
        self.assert_rejected([("HUONG-DAN.txt", b"empty"), ("01/", b"")], "Chưa tìm thấy ảnh")

    def test_links_bombs_and_invalid_zip(self):
        link = zipfile.ZipInfo("01.png")
        link.create_system = 3
        link.external_attr = (stat.S_IFLNK | 0o777) << 16
        self.assert_rejected([(link, PNG)], "liên kết")
        self.assert_rejected([("01.png", PNG)], "kiểu nén", method=zipfile.ZIP_BZIP2)
        self.assert_rejected([("01.png", bytes(ingest.MIB + 1))], "tỷ lệ nén")
        self.assert_rejected([("01.png", PNG), ("Thumbs.db", bytes(ingest.META_LIMIT + 1))],
                             "2 MiB", method=zipfile.ZIP_STORED)
        with patch.object(ingest, "FILE_LIMIT", len(PNG) - 1):
            self.assert_rejected([("01.png", PNG)], "20 MiB")
        with patch.object(ingest, "TOTAL_LIMIT", len(PNG)):
            self.assert_rejected([("01.png", PNG), ("02.png", OTHER)], "256 MiB")
        with patch.object(ingest, "MAX_PIXELS", 64):
            self.assert_rejected([("01.png", PNG)], "điểm ảnh")
        with patch.object(ingest, "MAX_ENTRIES", 1):
            self.assert_rejected([("01.png", PNG), ("02.png", OTHER)], "400 mục")
        self.pack([("01.png", PNG)], zipfile.ZIP_STORED)
        raw = self.archive.read_bytes()
        for invalid in (b"", raw[:-4], raw + b"extra", b"prefix" + raw, raw.replace(PNG, b"x" + PNG[1:])):
            self.archive.write_bytes(invalid)
            self.assertFalse(ingest.inspect_zip(self.archive, save=True)["ok"])
            self.assertFalse(self.local.exists())

    def test_optional_x1_movie_is_detached_from_the_numbered_photos(self):
        # Container-only test. This is intentionally not decodable footage.
        sample = b"\0\0\0\x10ftypisom0000\0\0\0\x09moovz\0\0\0\x09mdatk"
        video = {"file": "X1.mp4", "bytes": len(sample), "crc32": f"{binascii.crc32(sample):08x}"}
        receipt = {"version": 1, "batch": self.batch, "rows": [], "film": video}
        self.pack([("Folder/X1.MP4", sample), ("manifest.json", json.dumps(receipt))])
        result = ingest.inspect_zip(self.archive)
        self.assertTrue(result["ok"] and result["manifest"], result)
        self.assertFalse(result["rows"])
        self.assertFalse(self.local.exists())
        self.pack([("Folder/01.png", PNG), ("Folder/X1.mp4", sample)])
        result = ingest.inspect_zip(self.archive, save=True)
        self.assertTrue(result["ok"], result)
        self.assertEqual(result["film"]["sha256"], hashlib.sha256(sample).hexdigest())
        dest = self.local / "anh-den" / Path(result["staged"]).name
        self.assertEqual((dest / "X1.mp4").read_bytes(), sample)
        self.assertEqual((dest / "01.png").read_bytes(), PNG)
        another = sample[:-1] + b"X"
        self.pack([("01.png", PNG), ("X1.mp4", another)])
        updated = ingest.inspect_zip(self.archive, save=True)
        self.assertTrue(updated["ok"] and updated["staged"] != result["staged"])

    def test_original_video_and_impact_cue_are_bound_in_separate_files(self):
        sample = b"\0\0\0\x10ftypisom0000\0\0\0\x09moovz\0\0\0\x09mdatk"
        video = {"file": "X1.mp4", "bytes": len(sample), "crc32": f"{binascii.crc32(sample):08x}"}
        receipt = {"version": 1, "batch": self.batch, "rows": [], "film": video}
        for ms in (False, 299, -1, 86_400_001, "8200", 8.2, {}, None):
            video["impactMs"] = ms
            self.assert_rejected([("X1.mp4", sample), ("manifest.json", json.dumps(receipt))], "manifest")
        names = set()
        for ms in (300, 8200, 3100):
            video["impactMs"] = ms
            self.pack([("X1.mp4", sample), ("manifest.json", json.dumps(receipt))])
            result = ingest.inspect_zip(self.archive, save=True)
            self.assertTrue(result["ok"], result)
            dest = self.local / "anh-den" / Path(result["staged"]).name
            self.assertEqual((dest / "X1.mp4").read_bytes(), sample)
            self.assertEqual(json.loads((dest / "X1.json").read_text(encoding="utf-8")),
                             {"version": 1, "sha256": hashlib.sha256(sample).hexdigest(), "impactMs": ms})
            names.add(dest)
        self.assertEqual(len(names), 3)

    def test_invalid_or_mislabeled_movies_do_not_get_staged(self):
        sample = b"\0\0\0\x10ftypisom0000\0\0\0\x09moovz\0\0\0\x09mdatk"
        for name in ("01.mp4", "X2.mp4", "X1.avi", "01/X1.mp4", "02/X1.MP4"):
            self.assert_rejected([(name, sample)])
        for broken in (PNG, b"", b"1234ftyp", sample[:-1], sample + b"x", sample.replace(b"isom", b"avif")):
            self.assert_rejected([("X1.mp4", broken), ("01.png", PNG)])
        self.assert_rejected([("a/X1.mp4", sample), ("b/x1.mp4", sample)], "một clip")
        with patch.object(ingest, "FILM_LIMIT", 28):
            self.assert_rejected([("X1.mp4", sample)], "64 MiB")
        receipt = {"version": 1, "batch": self.batch, "rows": []}
        for variant in (receipt, dict(receipt, film={}), dict(receipt, film={"file": "X1.mp4",
                        "crc32": "ffffffff", "bytes": len(sample)})):
            self.assert_rejected([("X1.mp4", sample), ("manifest.json", json.dumps(variant))], "manifest")

    def test_manifest_must_match_every_field_and_every_image(self):
        receipt = {"version": 1, "batch": self.batch, "rows": [self.photo_row()]}
        self.pack([("01.png", PNG), ("manifest.json", json.dumps(receipt))], zipfile.ZIP_STORED)
        report = ingest.inspect_zip(self.archive)
        self.assertTrue(report["ok"], report)
        self.assertTrue(report["manifest"])
        self.assertEqual(report["rows"][0]["sha256"], hashlib.sha256(PNG).hexdigest())
        for key, value in (("batch", "wrong"), ("rows", []), ("version", True), ("rows", [1, 2])):
            self.assert_rejected([("01.png", PNG), ("manifest.json", json.dumps(dict(receipt, **{key: value})))])
        for key in receipt["rows"][0]:
            invalid = copy.deepcopy(receipt)
            invalid["rows"][0][key] = "unexpected"
            with self.subTest(key=key):
                self.assert_rejected([("01.png", PNG), ("manifest.json", json.dumps(invalid))])
        self.assert_rejected([("01.png", PNG), ("manifest.json", json.dumps(receipt)), ("02.png", OTHER)])
        self.assert_rejected([("01_replaced.png", PNG), ("manifest.json", json.dumps(receipt))])
        self.assert_rejected([("01.png", PNG), ("manifest.json", b'{"version":1,"version":1}')])
        self.assert_rejected([("01.png", PNG), ("manifest.json", b"{}"), ("a/manifest.json", b"{}")])

    def test_v2_credits_by_photo_in_folders_and_explicit_json_only(self):
        source = "Tác giả “Tú” 📷 O’Neil (https://example.org/@clip?v=abc&t=301s)"
        row = self.photo_row()
        row["credit"] = {"source": " \ufeff" + unicodedata.normalize("NFD", source) + "  ", "atMs": 0}
        record = {"version": 2, "batch": self.batch, "rows": [self.photo_row("07", OTHER), row]}
        self.pack([("Album/07/07.png", OTHER), ("Album/01/01.png", PNG),
                   ("Album/manifest.json", json.dumps(record))], zipfile.ZIP_STORED)
        report = ingest.inspect_zip(self.archive)
        self.assertTrue(report["ok"] and report["manifest"], report)
        self.assertEqual(report["rows"][0]["credit"], {"source": source, "atMs": 0})
        self.assertNotIn("credit", report["rows"][1])
        for option in ([], ["--json"]):
            text = io.StringIO()
            with patch.object(sys, "argv", ["ingest.py", str(self.archive), *option]), redirect_stdout(text):
                self.assertEqual(ingest.main(), 0)
            if option:
                self.assertEqual(json.loads(text.getvalue()), report)
            else:
                self.assertIn("1 ảnh có nguồn", text.getvalue())
                self.assertNotIn("example.org", text.getvalue())
                self.assertNotIn("Tác giả", text.getvalue())
        self.assertFalse(self.local.exists())

    def test_v2_credits_and_original_bytes_survive_separate_stages(self):
        row = self.photo_row()
        record = {"version": 2, "batch": self.batch, "rows": [row]}
        self.pack([("01.png", PNG), ("manifest.json", json.dumps(dict(record, version=1)))])
        first = ingest.inspect_zip(self.archive, save=True)
        self.assertTrue(first["ok"], first)
        original = self.local / "anh-den" / Path(first["staged"]).name
        v1 = f"01:{row['code']}:{hashlib.sha256(PNG).hexdigest()}"
        self.assertEqual(original.name, self.batch + "-" + hashlib.sha256(v1.encode()).hexdigest()[:20])
        self.assertNotIn("credit", first["rows"][0])
        names = {original}
        for credit in ({"source": "A"}, {"source": "B"}, {"source": "B", "atMs": 0},
                       {"source": "B", "atMs": 1}, {"atMs": 359_999_999}, {"source": "📷" * 128}):
            row["credit"] = credit
            self.pack([("manifest.json", json.dumps(record)), ("01.png", PNG)])
            result = ingest.inspect_zip(self.archive, save=True)
            self.assertTrue(result["ok"], result)
            folder = self.local / "anh-den" / Path(result["staged"]).name
            self.assertNotIn(folder, names)
            names.add(folder)
            self.assertEqual((folder / "01.png").read_bytes(), PNG)
            receipt = json.loads((folder / "bao-cao.json").read_text(encoding="utf-8"))
            self.assertEqual(receipt, result)
            self.assertEqual(receipt["rows"][0]["credit"], credit)
        # JSON field order and surrounding whitespace must not create duplicate receipts.
        row["credit"] = {"atMs": 1, "source": "  B  "}
        self.pack([("01.png", PNG), ("manifest.json", json.dumps(record))])
        duplicate = ingest.inspect_zip(self.archive, save=True)
        self.assertFalse(duplicate["ok"])
        self.assertIn("đã có", " ".join(duplicate["errors"]))
        self.assertEqual(set((self.local / "anh-den").iterdir()), names)

    def test_reject_invalid_credits_and_version_confusion(self):
        base = self.photo_row()
        data = {"version": 2, "batch": self.batch, "rows": [base]}
        invalid = [None, False, "", [], {}, 2, {"author": "A"}, {"source": "A", "extra": 1}]
        invalid += [{"source": value} for value in (
            None, True, 0, [], {}, "", "  ", "\u00a0\ufeff ", "📷" * 128 + "x", "a" * 513,
            "E:/Images/photo.png", r"Ảnh C:\Images\test.png", r"\\share\test", "file:///test", "data:image/png",
            r'"D:\Anh\anh-01.jpg"', "Ảnh “D:/Anh/anh-01.jpg”", r"Nguồn:«\\share\01.png»",
            "(file:///temp/01.jpg)", r"Nguồn:'E:\Anh\02.webp'", "[C:/Anh/03.png]",
            "javascript:void(0)", "https://demo@example.org/image", "https://example.org/?access_token=example",
            "https://example.org/?a=1&api_key=x", "HTTPS://example.org/?AUTH=example",
            "\ud800", "\udfff", "X\ud901Y", "a\n", "\tA", "a\u0000b", "\u007f", "\u0085", "\u009f",
            "X\u2028Y", "X\u2029Y", "\u202a", "\u202e", "\u2066", "\u2069")]
        invalid += [{"source": "A", "atMs": value} for value in
                    (None, True, False, -1, 360_000_000, 0.0, 1.5, "123", [], {})]
        for credit in invalid:
            with self.subTest(credit=credit):
                item = dict(data, rows=[dict(base, credit=credit)])
                self.assert_rejected([("01.png", PNG), ("manifest.json", json.dumps(item))], "manifest")
        self.assert_rejected([("01.png", PNG), ("manifest.json", json.dumps(data))], "manifest")
        for version in (1, 3, 2.0, "2", True):
            item = dict(data, version=version, rows=[dict(base, credit={"atMs": 0})])
            with self.subTest(version=version):
                self.assert_rejected([("01.png", PNG), ("manifest.json", json.dumps(item))], "manifest")
        duplicate = json.dumps(dict(data, rows=[dict(base, credit={"atMs": 1})])).replace(
            '"atMs": 1', '"atMs": 1, "atMs": 2')
        self.assert_rejected([("01.png", PNG), ("manifest.json", duplicate)], "manifest")

    def test_credit_is_not_attached_before_all_rows_match(self):
        row = dict(self.photo_row(), credit={"source": "Tác giả thử nghiệm"})
        second = dict(self.photo_row("07", OTHER), code=row["code"])
        data = {"version": 2, "batch": self.batch, "rows": [row, second]}
        self.pack([("01.png", PNG), ("07.png", OTHER), ("manifest.json", json.dumps(data))])
        result = ingest.inspect_zip(self.archive, save=True)
        self.assertFalse(result["ok"] or result["manifest"])
        self.assertNotIn("Tác giả thử nghiệm", json.dumps(result, ensure_ascii=False))
        self.assertFalse(self.local.exists())

    def test_credit_signature_tracks_the_photo_not_the_order_of_entries(self):
        folders = set()
        for no in ("01", "07"):
            rows = [self.photo_row(), self.photo_row("07", OTHER)]
            next(r for r in rows if r["no"] == no)["credit"] = {"source": "e\u0301" * 256}
            record = {"version": 2, "batch": self.batch, "rows": rows}
            self.pack([("01.png", PNG), ("07.png", OTHER), ("manifest.json", json.dumps(record))])
            result = ingest.inspect_zip(self.archive, save=True)
            self.assertTrue(result["ok"], result)
            self.assertNotIn(result["staged"], folders)
            folders.add(result["staged"])
            self.assertEqual([(r["no"], r["credit"]) for r in result["rows"] if "credit" in r],
                             [(no, {"source": "é" * 256})])
            rows.reverse()
            next(r for r in rows if r["no"] == no)["credit"] = {"source": "é" * 256}
            self.pack([("07.png", OTHER), ("manifest.json", json.dumps(record)), ("01.png", PNG)])
            duplicate = ingest.inspect_zip(self.archive, save=True)
            self.assertFalse(duplicate["ok"])
            self.assertIn("đã có", " ".join(duplicate["errors"]))

    def test_v2_photo_credits_do_not_change_movie_contract(self):
        film = b"\0\0\0\x10ftypisom0000\0\0\0\x09moovz\0\0\0\x09mdatk"
        video = {"file": "X1.mp4", "bytes": len(film), "crc32": f"{binascii.crc32(film):08x}", "impactMs": 300}
        item = {"version": 2, "batch": self.batch, "rows": [dict(self.photo_row(), credit={"atMs": 0})],
                "film": video}
        files = [("01.png", PNG), ("X1.mp4", film)]
        self.pack([*files, ("manifest.json", json.dumps(item))])
        report = ingest.inspect_zip(self.archive)
        self.assertTrue(report["ok"], report)
        self.assertEqual(report["film"]["impactMs"], 300)
        self.assertNotIn("credit", report["film"])
        self.assert_rejected([("X1.mp4", film), ("manifest.json", json.dumps(dict(item, rows=[])))], "manifest")
        video["credit"] = {"source": "X"}
        self.assert_rejected([*files, ("manifest.json", json.dumps(item))], "manifest")


if __name__ == "__main__":
    unittest.main(verbosity=2)
