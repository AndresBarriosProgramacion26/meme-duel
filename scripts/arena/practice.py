"""Rebuild or check 35 first-turn practice openings with the native Rust engine.

Run after building meme-duel-core in release mode. Place beside showcase.py.
    python scripts/arena/practice.py
    python scripts/arena/practice.py --check
Use --dll PATH for an alternate native build and --output PATH for a scratch file.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path
from typing import NamedTuple

from showcase import DEFAULT_DLL, FEATURED, ROOT, PENDING, Duel, encode, exposed_codes, pending_view

OUTPUT = ROOT / "arena" / "data" / "practice.json"
VERSION = 2
EXCLUDED = PENDING


class Move(NamedTuple):
    """Select one offered move by source, slots and costs. All slots are zero-based."""
    verb: str
    card: str | None
    origin: int
    dest: int
    hint: str
    paid: tuple[str, ...] = ()  # Field in slot order, then hand in position order.
    via: str | None = None
    via_slot: int = -1
    remove: str | None = None  # Returnee banishes this exact grave card.
    guard: bool = False


class Lesson(NamedTuple):
    seed: int
    label: str
    tip: str
    moves: tuple[Move, ...]
    # Actual final units as (slot, code, attack, defense, guarding, shielded, Xyz materials).
    board: tuple[tuple, ...]


LESSONS = {
    "ai-hoi": Lesson(
        70, "Đã xem, giờ mới rep",
        "Đưa Hóng biến xuống mộ trước khi gọi Link 2 để lấy lại phép, rồi dùng hàng sau tăng công.",
        (
            Move("cast", "AH-16", 1, -1,
                 "Dùng Hóng biến để tìm một lá hỗ trợ. Phép vừa dùng sẽ xuống mộ, đúng chỗ Boy and Girl Texting cần."),
            Move("summon", "AH-04", 2, 2,
                 "Gọi thường Hỏi chấm ở giữa. Nó kéo À Ra Thế vào thủ, đủ hai quái ngửa để ghép Link."),
            Move("fuse", "AH-E2", 2, 5,
                 "Ghép cả hai vào ô chung. Boy and Girl Texting lấy lại Hóng biến để dành cho lượt sau.",
                 paid=("PN21", "AH-04")),
            Move("cast", "AH-17", 3, -1,
                 "Bật The Silent Protector để rút 1 lá. Phép ở lại hàng sau giúp Boy and Girl Texting lên 1.900 công."),
        ),
        ((5, "AH-E2", 1900, 0, False, False, 0),),
    ),
    "ca-khia": Lesson(
        840406427, "Hết cái nịt vẫn còn bài",
        "Dùng Còn cái nịt làm nguyên liệu Dung hợp để rút bù, rồi tận dụng lượt gọi thêm của Gét gô.",
        (
            Move("summon", "CK-04", 0, 2,
                 "Gọi thường Gét gô để kéo Còn cái nịt vào thủ. Bạn vẫn còn một lần gọi thường nữa."),
            Move("fuse", "CK-E3", 3, 2,
                 "Dung hợp hai quái ngửa thành Joker Đốt Tiền. Còn cái nịt cho bạn rút bù khi làm nguyên liệu.",
                 paid=("CK-02", "CK-04")),
            Move("summon", "CK-03", 2, 3,
                 "Gọi thêm Ối dồi ôi để rút 1 lá. Có Joker Đốt Tiền cùng chủ đề, nó đạt 1.500 công."),
        ),
        ((2, "CK-E3", 2250, 1500, False, False, 0),
         (3, "CK-03", 1500, 800, False, False, 0)),
    ),
    "toang": Lesson(
        881247716, "Hết tiền vẫn kịp deadline",
        "Dùng Lương về để gọi đủ bốn quái. Đồng bộ Deadline Vô Tận cấp 10 và rút bù nhờ Cuối tháng hết tiền.",
        (
            Move("summon", "TG-08", 3, 1,
                 "Gọi Cứu để tìm hỗ trợ và kéo Cuối tháng hết tiền vào thủ. Hai quái trên sân có tổng 3 cấp."),
            Move("cast", "TG-16", 0, -1,
                 "Bạn đã dùng lần gọi thường cho Cứu. Bật Lương về để rút 1 lá và có thêm một lần gọi thường."),
            Move("special", "TG-07", 2, 3,
                 "Gọi đặc biệt Chết chùm nhờ đồng đội cùng chủ đề. Bạn đã có 7 cấp và vẫn còn lần gọi thường."),
            Move("summon", "TG-10", 3, 4,
                 "Dùng lần gọi thêm cho Ra đê mà ở. Quái cấp 3 này vừa khớp phần còn thiếu để Đồng bộ cấp 10."),
            Move("fuse", "TG-E5", 6, 2,
                 "Ghép Tuner cấp 1 với 2 + 4 + 3 để gọi Deadline Vô Tận. Cuối tháng hết tiền cho bạn rút bù 1 lá.",
                 paid=("TG-06", "TG-08", "TG-07", "TG-10")),
        ),
        ((2, "TG-E5", 3300, 3000, False, False, 0),),
    ),
    "hoi-ae": Lesson(
        1104, "Hội bạn ba sao",
        "Chồng hai quái cấp 3 thành Không Gì Mạnh Hơn Gia Đình, rồi gọi Cheems để tăng công mà vẫn giữ cả hai nguyên liệu.",
        (
            Move("summon", "AE-10", 1, 2,
                 "Gọi AE-10 (Có Gì Hài Hơn 24? 25!) để kéo Tẻn tẻn. Quái gọi kèm giữ cấp 3 và bỏ qua hiệu ứng vào sân."),
            Move("fuse", "AE-E2", 1, 2,
                 "Chồng hai quái cùng cấp thành Xyz hạng 3. Để dành nguyên liệu cho lượt bạn được tấn công.",
                 paid=("AE-05", "AE-10")),
            Move("special", "Q16", 1, 3,
                 "Gọi đặc biệt Cheems cạnh Không Gì Mạnh Hơn Gia Đình. Có bạn cùng chủ đề, lá Xyz tăng từ 1.550 lên 2.050 công."),
        ),
        ((2, "AE-E2", 2050, 2000, False, False, 2),
         (3, "Q16", 800, 800, False, False, 0)),
    ),
    "lat-keo": Lesson(
        668, "Hai thang dựng hàng thủ",
        "Đặt thang 2 và 7 để gọi hai quái ra thủ trong một đợt Pendulum, vẫn giữ được lần gọi thường.",
        (
            Move("scale", "LK-01", 5, 0,
                 "Đặt Quay xe làm thang 2 ở đầu trái hàng sau. Đây là giới hạn dưới của đợt gọi."),
            Move("scale", "LK-05", 3, 4,
                 "Dùng Tới công chuyện làm thang 7 ở đầu phải. Giờ bạn gọi được quái cấp 3 đến 6."),
            Move("pendulum", "LK-07", 1, 1,
                 "Gọi Baton Roue cấp 5 ra thủ. Đối thủ chịu 400 sát thương mỗi lần tấn công nó.",
                 guard=True),
            Move("pendulum", "N7", 2, 3,
                 "Thêm Aura Farming cấp 4 ở thế thủ. Nhờ có thang ở hàng sau, nó được thêm 500 thủ.",
                 guard=True),
            Move("stoppendulum", None, -1, -1,
                 "Dừng đợt Pendulum khi đã có hai quái thủ 2.100 và 1.900. Bạn vẫn còn một lần gọi thường."),
        ),
        ((1, "LK-07", 1800, 2100, True, False, 0),
         (3, "N7", 1400, 1900, True, False, 0)),
    ),
    "brainrot": Lesson(
        3631139821, "Ba nguyên liệu, bảy câu lệnh",
        "Trộn quái trên tay với hai quái ngửa để gọi Italian Brainrot (Bốn Ô), vừa tăng công vừa gây 300 sát thương.",
        (
            Move("cast", "BR-14", 1, -1,
                 "Mở Frigo Camelo (Phép Sân) để tìm quái nhỏ. Phép sân này còn tăng 300 công cho quái cùng chủ đề."),
            Move("summon", "BR-10", 0, 1,
                 "Gọi Frigo Camelo để kéo Brr Brr Patapim từ tay. Giữ Chimpanzini Bananini làm nguyên liệu thứ ba."),
            Move("merge", "BR-E3", 4, 2,
                 "Dùng Bảy Câu Prompt ghép hai quái trên sân với Chimpanzini Bananini từ tay. Chủ lực vào sân với 2.800 công.",
                 paid=("BR-08", "BR-10", "BR-06"), via="BR-15", via_slot=1),
        ),
        ((2, "BR-E3", 2800, 2400, False, False, 0),),
    ),
    "meo": Lesson(
        69117, "Hoàng Thượng gọi đàn",
        "Đồng bộ Hoàng Thượng rồi dùng một nguyên liệu trong mộ để gọi thêm Mèo Chất Lỏng, nhận 600 công.",
        (
            Move("summon", "MM-01", 2, 2,
                 "Gọi thường Mèo “Hả?” ở giữa để rút 1 lá và kéo Mèo Xoay Vòng Vòng từ tay vào thế thủ."),
            Move("fuse", "MM-E1", 0, 2,
                 "Dùng Tuner cấp 2 và quái cấp 4 để Đồng bộ Hoàng Thượng. Nó tăng công cho những con mèo ra sau.",
                 paid=("MM-03", "MM-01")),
            Move("special", "MM-09", 1, 3,
                 "Loại Mèo Xoay Vòng Vòng khỏi mộ để gọi Mèo Chất Lỏng. Hai hiệu ứng của Hoàng Thượng cho nó thêm 600 công.",
                 remove="MM-03"),
        ),
        ((2, "MM-E1", 2300, 1800, False, False, 0),
         (3, "MM-09", 1500, 1600, False, False, 0)),
    ),
    "sinh-vien": Lesson(
        1754748962, "Một mình gánh đồ án",
        "Chồng hai sinh viên cấp 3 lên cùng một ô. Khi đứng một mình, chủ lực được thêm 500 công trước khi nhận khiên.",
        (
            Move("summon", "SV-08", 0, 1,
                 "Gọi Học Nhóm Toàn Buôn Chuyện để kéo Quiz Kid – Chuyền Giấy từ bộ vào thủ. Cả hai đều cấp 3."),
            Move("fuse", "CE1-SV-E1", 0, 2,
                 "Chồng cả hai thành Đồ Án Nhóm Một Người Gánh. Giờ nó là quái ngửa duy nhất của bạn nên có 2.450 công.",
                 paid=("SV-06", "SV-08")),
            Move("cast", "SV-11", 1, 2,
                 "Trang bị Bảo Vệ Đồ Án để chủ lực đạt 2.800 công và có khiên chặn một lần bị phá."),
        ),
        ((2, "CE1-SV-E1", 2800, 1800, False, True, 2),),
    ),
    "doraemon": Lesson(
        1737814621, "Lục túi tìm thêm bạn",
        "Gọi ba người bạn rồi ghép hai thành Link 2. Giữ Hachiware trên sân để tiếp tục tăng công cho đồng đội.",
        (
            Move("summon", "DO1", 0, 1,
                 "Gọi “Doraemon Ơi!” để tìm một quái nhỏ và kéo Doraemon Lục Túi từ tay ra thủ."),
            Move("special", "CW3", 1, 3,
                 "Gọi đặc biệt Hachiware Ôm Đàn Hát khi còn quái Thú cưng trên sân. Hai bạn kia mỗi lá được thêm 300 công."),
            Move("fuse", "TL-E2", 0, 5,
                 "Dùng hai lá Doraemon gọi Bạn bè xã giao. Bạn được rút bù và Hachiware vẫn ở lại tăng công.",
                 paid=("DO2", "DO1")),
        ),
        ((3, "CW3", 1150, 1200, False, False, 0),
         (5, "TL-E2", 2550, 0, False, False, 0)),
    ),
    "trieu-dinh": Lesson(
        126855, "Ngai vàng bằng các-tông",
        "Đồng bộ hai quái cấp 3 rồi cho Hoàng Thượng ngồi vào Hộp Các-tông để tăng công và nhận khiên.",
        (
            Move("summon", "PT3", 2, 2,
                 "Gọi Thần Lĩnh Chỉ để tìm Hộp Các-tông và kéo Mèo Thỉnh Kinh cấp 3 từ tay vào thủ."),
            Move("fuse", "MM-E1", 0, 2,
                 "Mèo Thỉnh Kinh là Tuner. Ghép nó với Thần Lĩnh Chỉ để vừa đủ 6 cấp gọi Hoàng Thượng.",
                 paid=("PT4", "PT3")),
            Move("cast", "MM-15", 4, 2,
                 "Bật phép Sân Hộp Các-tông. Hoàng Thượng nhận khiên chặn một lần bị phá và tăng 300 công, lên 2.600."),
        ),
        ((2, "MM-E1", 2600, 1800, False, True, 0),),
    ),
    "mixi": Lesson(
        2200, "Thả tim rồi lên sóng",
        "Đặt Tổng tài vào ô mà Bạn bè xã giao chỉ tới. Dùng cả Link và Xyz để giữ ba quái cùng tăng công.",
        (
            Move("summon", "MX9", 4, 2,
                 "Gọi Tộc Trưởng Like Mạnh vào giữa. Hiệu ứng của MX9 cho thêm một lần gọi thường."),
            Move("summon", "VT2", 0, 3,
                 "Dùng lượt gọi thêm cho A. Vừa rút một lá vừa kéo Tưởng Thế Là Kinh À vào thủ. Giữ hai quái cấp 4 cho Xyz."),
            Move("special", "CE1-MX1", 1, 4,
                 "Gọi đặc biệt Tộc Trưởng Đội Mũ Bảo Hiểm Hồng bên phải. Giờ có thể ghép hai quái nhỏ thành Link 2."),
            Move("fuse", "TL-E2", 4, 5,
                 "Ghép A và Tộc Trưởng đội mũ hồng thành Bạn bè xã giao ở ô chung bên trái. Nhìn mũi tên chỉ xuống.",
                 paid=("VT2", "CE1-MX1")),
            Move("special", "MX7", 1, 3,
                 "Gọi đặc biệt Tộc Trưởng Say Hi ở ô thứ tư. Nó cộng 300 công cho mỗi quái khác của bạn."),
            Move("fuse", "TL-E3", 4, 1,
                 "Chồng MX4 và MX9 thành Tổng tài ở ô thứ hai. Mũi tên cho thêm 300 công. MX9 giúp rút bù một lá.",
                 paid=("MX4", "MX9")),
        ),
        ((1, "TL-E3", 3150, 2000, False, False, 2),
         (3, "MX7", 1100, 600, False, False, 0),
         (5, "TL-E2", 3750, 0, False, False, 0)),
    ),
    "ckg": Lesson(
        3818, "Sangtraan đứng chắn",
        "Chồng ba quái cấp 4 thành Absolute Sangtraan ở thế thủ. Đứng chắn giúp bảo vệ đồng đội gọi sau.",
        (
            Move("summon", "CKG2", 3, 2,
                 "Gọi Sangtraan Phán Xét Bạn để rút 1 lá và kéo Nếu Mày Nhảy Thì Tao Nhảy cấp 4 ra sân."),
            Move("special", "CKG3", 2, 3,
                 "Gọi đặc biệt Ăng Seng để tìm thêm đồng đội. Bạn đã có ba quái cấp 4, đủ cho một lá Xyz."),
            Move("fuse", "CKG-E3", 1, 2,
                 "Chồng cả ba thành Absolute Sangtraan ở thế thủ. CKG4 cho bạn rút bù khi làm nguyên liệu.",
                 paid=("CKG4", "CKG2", "CKG3"), guard=True),
            Move("special", "CKG5", 4, 1,
                 "Gọi Remind Pikachu để tìm hỗ trợ. Muốn tấn công nó, đối thủ phải vượt qua CKG-E3 có 3.250 thủ."),
        ),
        ((1, "CKG5", 1700, 1400, False, False, 0),
         (2, "CKG-E3", 2300, 3250, True, False, 3)),
    ),
    "ngot": Lesson(
        10439, "Ba giọng hát, một sân khấu",
        "Đưa đủ ba quái Lên sóng ra sân trước khi dùng Feat. để cả nhóm cùng tăng công và bạn rút thêm một lá.",
        (
            Move("summon", "NG1", 4, 2,
                 "Gọi Thắng Ngọt để kéo Miku Trong Fortnite. Miku nhận 500 công nhờ khác hệ cùng chủ đề, thêm 300 từ cổ vũ."),
            Move("special", "NG3", 2, 3,
                 "Gọi đặc biệt Đúng Là Con Nhỏ Kẹo Con để tìm thêm bạn diễn. Cả ba quái đều có chủ đề Lên sóng."),
            Move("cast", "NG21", 1, -1,
                 "Dùng “Feat.” khi cả ba đã có mặt. Bạn rút 1 lá, còn mỗi quái được thêm 350 công đến hết lượt."),
        ),
        ((0, "VC30", 2650, 1700, True, False, 0),
         (2, "NG1", 1950, 1200, False, False, 0),
         (3, "NG3", 1450, 800, False, False, 0)),
    ),
    "f1": Lesson(
        2060302, "Vòng đua thứ hai",
        "Gây 500 sát thương, Đồng bộ hai quái cấp 3, rồi loại Tuner trong mộ để gọi thêm quái từ tay.",
        (
            Move("summon", "BD14", 1, 3,
                 "Gọi Pha Phối Hợp Xứng Đáng Đưa Vào Sách Giáo Khoa. Đối thủ mất 500 LP và bạn có quái cấp 3."),
            Move("special", "F1-11", 0, 1,
                 "Dùng khả năng tiếp sức của Bwoah để gọi Tuner cấp 3 mà không cần thêm lần gọi thường."),
            Move("fuse", "TL-E4", 2, 2,
                 "Đồng bộ Bwoah và BD14 thành Hội người ổn. Ghi nhớ Bwoah trong mộ để dùng cho lần gọi tiếp theo.",
                 paid=("F1-11", "BD14")),
            Move("special", "F1-14", 0, 3,
                 "Loại Bwoah khỏi mộ để gọi Ghế Phơi Nắng Bên Đường Đua. Bạn đã đủ 8.000 LP nên không hồi thêm.",
                 remove="F1-11"),
        ),
        ((2, "TL-E4", 2200, 1800, False, False, 0),
         (3, "F1-14", 1650, 2000, False, False, 0)),
    ),
    "vocaloid": Lesson(
        17, "Miku mở hai đầu sân",
        "Ghép hai thang 1 và 8 để gọi một cặp cấp 4, rồi chồng thành Ngàn Cánh Hoa Miku có khả năng xuyên thủ.",
        (
            Move("scale", "VC1", 0, 0,
                 "Đặt Miku Xoay Hành Lá làm thang 1 ở đầu trái. Vẫn còn chỗ đặt thang cao ở đầu kia."),
            Move("scale", "VC4", 0, 4,
                 "Đặt Rin và Len Trên Xe Lu làm thang 8 bên phải. Cặp thang này cho phép gọi các quái cấp 2 đến 7."),
            Move("pendulum", "VC8", 0, 1,
                 "Gọi KAITO Và Que Kem cấp 4 bằng Pendulum. Bạn vẫn còn lần gọi thường cho một nước khác."),
            Move("pendulum", "VC11", 0, 3,
                 "Gọi tiếp VC11 cấp 4 trong cùng đợt. Có thêm đồng đội, KAITO tăng từ 1.750 lên 2.050 công."),
            Move("stoppendulum", None, -1, -1,
                 "Khép đợt Pendulum để chuyển sang gọi từ bộ phụ. Cả hai quái cấp 4 vẫn ở trên sân."),
            Move("fuse", "VC-E5", 4, 2,
                 "Chồng cặp cấp 4 thành Ngàn Cánh Hoa Miku. Khi đánh thắng quái thủ, nó gây sát thương chênh lệch.",
                 paid=("VC8", "VC11")),
        ),
        ((2, "VC-E5", 2550, 2000, False, False, 2),),
    ),
    "chiikawa": Lesson(
        1789010138, "Đứng đúng mũi tên",
        "Đặt Hachiware Ôm Đàn Hát vào ô được Link chỉ để nhận hai lần tăng công và cổ vũ lại cho chủ lực.",
        (
            Move("summon", "CW4", 4, 1,
                 "Gọi “Usagi – Fūn?” để kéo Momonga Đòi Được Khen vào thủ. Momonga bỏ qua hiệu ứng vào sân nên bạn không mất 400 LP."),
            Move("fuse", "CW-E5", 2, 5,
                 "Ghép cả hai thành Hachiware Hóa Kimera ở ô chung trái. Momonga cho bạn rút bù 1 lá.",
                 paid=("CW6", "CW4")),
            Move("special", "CW3", 2, 1,
                 "Gọi Hachiware Ôm Đàn Hát ngay dưới Kimera. Nó nhận 300 công từ mũi tên và 300 từ hiệu ứng của Kimera."),
        ),
        ((1, "CW3", 1750, 1200, False, False, 0),
         (5, "CW-E5", 2700, 0, False, False, 0)),
    ),
    "sekai": Lesson(
        2254298929, "Ba thành viên lên sân",
        "Dùng lần gọi thường bổ sung của Wonderhoy! để đủ ba nguyên liệu Dung hợp và rút bù nhờ Hachune Miku.",
        (
            Move("summon", "PJ8", 2, 2,
                 "Gọi Wonderhoy! để kéo “Cả Đời Tôi Chỉ Dính Nhờ Băng Keo Da Báo” vào thủ. Bạn còn thêm một lần gọi thường."),
            Move("summon", "VC13", 0, 3,
                 "Dùng lần gọi thêm cho Hachune Miku. Quái cấp 1 này tìm bạn diễn và là nguyên liệu thứ ba."),
            Move("fuse", "VC-E3", 0, 2,
                 "Dung hợp cả ba thành Bộ Ba Ngốc Nghếch. Dùng Hachune Miku từ sân còn cho bạn rút thêm 1 lá.",
                 paid=("PJ4", "PJ8", "VC13")),
        ),
        ((2, "VC-E3", 2600, 2200, False, False, 0),),
    ),
    "dau-do": Lesson(
        359, "Có áp lực, có đồng đội",
        "Đặt hai thang ở hàng sau, gọi hai cấp 4 rồi dùng chính hàng sau để tăng thủ cho quái Xyz.",
        (
            Move("scale", "DD1", 4, 0,
                 "Đặt Gấu Trúc Mặt Người làm thang 2. Cần thêm một thang lớn hơn 4 để gọi cặp quái trên tay."),
            Move("scale", "DD2", 3, 4,
                 "Đặt Kim Quán Trường làm thang 7 bên phải. Cấp 4 nằm giữa hai mức nên đủ điều kiện."),
            Move("pendulum", "DD6", 3, 1,
                 "Gọi “City Không City?” cấp 4 trước. Giữ hai thang trên sân để gọi tiếp trong cùng đợt."),
            Move("pendulum", "DD10", 1, 3,
                 "Thêm Cậu Có Áp Lực, Tôi Có Áp Lực ở ô bên kia. Bạn đã có một cặp quái cùng cấp."),
            Move("stoppendulum", None, -1, -1,
                 "Dừng gọi Pendulum để mở lựa chọn Xyz. Hai thang vẫn chiếm ô ở hàng sau."),
            Move("fuse", "DD-E5", 4, 2,
                 "Chồng hai quái thành “Nhìn Gì? Nhìn Mày Thì Sao?”. Hai thang ở hàng sau giúp nó thêm 500 thủ, lên 2.100.",
                 paid=("DD6", "DD10")),
        ),
        ((2, "DD-E5", 2400, 2100, False, False, 2),),
    ),
    "jojo": Lesson(
        9, "Giấc mơ của Giorno",
        "Dùng nhãn chung để kéo một quái khác chủ đề, rồi ghép Star Platinum mở đường cho Pillar Men cấp 8.",
        (
            Move("summon", "JJ6", 0, 2,
                 "Gọi Giorno. Dù khác chủ đề in trên lá, JJ31 vẫn được kéo theo vì cả hai có nhãn Người dùng."),
            Move("fuse", "JJ-E2", 0, 5,
                 "Ghép hai quái ngửa thành Star Platinum ở ô chung. Nó có thể đánh hai lần khi đến lượt giao tranh.",
                 paid=("JJ31", "JJ6")),
            Move("special", "JJ20", 2, 1,
                 "Có Star Platinum trên sân, Pillar Men Thức Giấc được gọi đặc biệt từ tay và đạt 3.000 công."),
        ),
        ((1, "JJ20", 3000, 2000, False, False, 0),
         (5, "JJ-E2", 2100, 0, False, False, 0)),
    ),
    "500bro": Lesson(
        2051, "Một đấu năm rồi gọi hội",
        "Đổi lợi thế đứng một mình của Clutch lấy hai nguyên liệu cấp 4 để gọi Tổng tài có 2.550 công.",
        (
            Move("summon", "5B7", 0, 1,
                 "Gọi thường Clutch 1 Đánh 5. Là quái ngửa duy nhất của bạn, nó được thêm 500 công."),
            Move("special", "5B5", 1, 3,
                 "Gọi đặc biệt Rush B Không Dừng. Clutch mất phần thưởng đứng một mình nhưng bạn có đủ hai cấp 4."),
            Move("fuse", "TL-E3", 2, 2,
                 "Chồng cả hai thành Tổng tài. Giữ hai nguyên liệu để tăng công vào lượt có thể tấn công.",
                 paid=("5B7", "5B5")),
        ),
        ((2, "TL-E3", 2550, 2000, False, False, 2),),
    ),
    "one-piece": Lesson(
        562, "Sabo đưa Nami trở lại",
        "Dùng Usopp kéo Nami, gọi Sabo để đưa Nami về từ mộ rồi tập hợp đúng ba quái ngửa cho Shanks.",
        (
            Move("summon", "OP5", 0, 2,
                 "Gọi Usopp để kéo một quái nhỏ từ bộ vào thủ. Bạn có ngay hai nguyên liệu cho Link 2."),
            Move("fuse", "OP-E5", 3, 5,
                 "Ghép Usopp và Nami thành Sabo Còn Sống! Sabo gọi lại Nami từ mộ, còn Usopp truyền 300 công.",
                 paid=("OP4", "OP5")),
            Move("special", "OP2", 1, 3,
                 "Gọi đặc biệt “Thịt!!!” nhờ đồng đội ngửa. Đây là quái thứ ba mà Shanks cần trên sân."),
            Move("fuse", "OP-E4", 2, 5,
                 "Dùng Sabo, Nami và “Thịt!!!” gọi Shanks. Lần này Sabo chỉ tính 1 để tổng Link đúng 3.",
                 paid=("OP4", "OP2", "OP-E5")),
        ),
        ((5, "OP-E4", 2500, 0, False, False, 0),),
    ),
    "vtuber": Lesson(
        667370, "Một lần vỗ cánh, hai lần tăng",
        "Truyền 300 công từ Shuba Shuba cho Evil Neuro rồi đặt phép Liên tục để lấy thêm công từ hàng sau.",
        (
            Move("summon", "VT7", 3, 2,
                 "Gọi Shuba Shuba để kéo thêm quái nhỏ từ bộ. Cả hai đều ngửa nên có thể dùng cho Link 2."),
            Move("fuse", "CE1-VT-E1", 0, 5,
                 "Đưa Evil Neuro vào ô chung bằng hai quái. Nhờ Shuba Shuba truyền lực, nó vào sân với 1.850 công.",
                 paid=("NG3", "VT7")),
            Move("cast", "CE1-VT1", 2, 5,
                 "Dùng lá Pekora – Pardun? cho Evil Neuro. Phép tăng 450 công và ở lại hàng sau, giúp Lấy nhịp cộng thêm 250 công."),
        ),
        ((5, "CE1-VT-E1", 2550, 0, False, False, 0),),
    ),
    "bong-da": Lesson(
        129, "Đá cặp với Ronaldo",
        "Dùng Đi Bão Cả Đêm để gọi hai quái cấp 4. Chồng chúng thành Xyz rồi gọi BD14 để cả hai cùng tăng công.",
        (
            Move("cast", "BD17", 3, -1,
                 "Dùng Đi Bão Cả Đêm để rút 1 lá. Bạn được thêm một lần gọi thường, vừa đủ đưa hai cầu thủ ra sân."),
            Move("summon", "BD5", 1, 1,
                 "Gọi Bị Bốn Cầu Thủ Kẹp. Lá này có cấp 4, bằng cấp của Ronaldo đang chờ trên tay."),
            Move("summon", "BD20", 3, 3,
                 "Dùng lần gọi thêm cho Ronaldo. Nhờ đồng đội cùng chủ đề, công của Ronaldo tăng từ 1.600 lên 1.900."),
            Move("fuse", "BD-E1", 0, 2,
                 "Chồng cặp cấp 4 thành BD-E1. Lá Xyz có 2.400 công và nhận thêm 300 công cho mỗi đồng đội ngửa.",
                 paid=("BD5", "BD20")),
            Move("special", "BD14", 2, 3,
                 "Gọi đặc biệt BD14 để đối thủ mất 500 LP. BD-E1 và BD14 cùng tăng 300 công, lần lượt lên 2.700 và 1.300."),
        ),
        ((2, "BD-E1", 2700, 2000, False, False, 2),
         (3, "BD14", 1300, 1200, False, False, 0)),
    ),
    "hoyo": Lesson(
        300, "Một cộng ba cộng bốn",
        "Dùng Bangboo làm Tuner rồi ghép Khai Phá Giả với March 7th để gọi Kafka cấp 8 mà vẫn còn lần gọi thường.",
        (
            Move("summon", "HY14", 5, 1,
                 "Gọi Bangboo cấp 1 để kéo Khai Phá Giả cấp 3. Bạn còn thêm một lần gọi thường."),
            Move("special", "HY5", 3, 3,
                 "Gọi đặc biệt March 7th cấp 4. Cộng với 4 cấp đã có trên sân, bạn vừa đủ 8 cấp."),
            Move("fuse", "HY-E1", 0, 2,
                 "Đồng bộ cả ba với Bangboo là Tuner duy nhất. Kafka có 2.700 công và gây sát thương xuyên thủ.",
                 paid=("HY1", "HY14", "HY5")),
        ),
        ((2, "HY-E1", 2700, 2200, False, False, 0),),
    ),
    "pokemon": Lesson(
        145, "Cá chép hóa rồng",
        "Tìm Magikarp Dùng Splash! để hiến tế từ tay. Gọi Magikarp Hóa Gyarados mà vẫn còn lần gọi thường.",
        (
            Move("cast", "PK9", 5, -1,
                 "Dùng Gotta Catch 'Em All để tìm quái nhỏ. Giữ Tiến Hoá và Magikarp Hóa Gyarados trên tay cho Nghi lễ."),
            Move("ritual", "PK5", 2, 2,
                 "Chọn Tiến Hoá và hiến tế Magikarp Dùng Splash! từ tay. Hàng sau địch trống nên Gyarados gây 300 sát thương.",
                 paid=("PK4",), via="PK13", via_slot=1),
        ),
        ((2, "PK5", 2800, 2050, False, False, 0),),
    ),
    "streamer": Lesson(
        594, "Vỗ tay đón khách",
        "Mở buổi phát sóng với ba quái từ hai nước đi. Giữ Vỗ Tay trên sân để cả hai khách mời cùng tăng công.",
        (
            Move("summon", "GS1", 5, 2,
                 "Gọi Vỗ Tay, Vỗ Tay, Vỗ Tay! để kéo Rap God ra thủ. Hiệu ứng cổ vũ cho khách mời thêm 300 công."),
            Move("special", "GS5", 3, 3,
                 "Gọi đặc biệt Tôi Nói Thật Với Các Bạn. Bạn rút 1 lá và có thêm một khách mời 1.800 công."),
        ),
        ((0, "GS10", 1950, 800, True, False, 0),
         (2, "GS1", 1600, 1200, False, False, 0),
         (3, "GS5", 1800, 1500, False, False, 0)),
    ),
    "naruto": Lesson(
        325, "Hai tiếng gọi, một đội",
        "Đưa Sasuke và Naruto ra cùng lúc để cả hai nhận thêm 500 công và thủ, rồi tăng sức cho Sasuke.",
        (
            Move("summon", "NR9", 3, 2,
                 "Gọi SASUKEEE! để NARUTOOO! vào sân theo. Dù vào thủ, Naruto vẫn giúp cả hai kích hoạt Hợp sóng."),
            Move("cast", "NR15", 1, 2,
                 "Dùng Ta Sẽ Trở Thành Hokage! lên Sasuke. Nó đạt 2.300 công, còn Naruto cũng được thêm 250 thủ."),
        ),
        ((0, "NR10", 1900, 1650, True, False, 0),
         (2, "NR9", 2300, 2100, False, False, 0)),
    ),
    "cs": Lesson(
        13064, "Một quái là đủ cho Link 1",
        "Cho người bạn cầm P90 làm nguyên liệu Link 1 để rút bù, rồi trang bị cho Spinbot trước khi giao tranh.",
        (
            Move("summon", "CS1", 2, 2,
                 "Gọi Rank Bạc Đoàn Kết để kéo CS2 ra thủ. Quái đi kèm bỏ hiệu ứng vào sân nên bạn giữ đủ 8.000 LP."),
            Move("fuse", "CS-E5", 4, 5,
                 "Chọn riêng CS2 cho Spinbot 360 Độ. Một quái cùng chủ đề là đủ cho Link 1 và bạn còn được rút bù.",
                 paid=("CS2",)),
            Move("cast", "CS14", 0, 5,
                 "Trang bị CS14 cho Spinbot. Cộng 450 từ hiệu ứng và 350 khi còn trang bị, nó lên 1.550 công."),
        ),
        ((2, "CS1", 1000, 1000, False, False, 0),
         (5, "CS-E5", 1550, 0, False, False, 0)),
    ),
    "khoi": Lesson(
        1505, "Hai dân làng, một lần rút",
        "Gọi hai Dân Làng trong cùng lượt rồi dùng bốn quái để ghép Link 4. Dựng Nhà Đất Của Noob làm khiên.",
        (
            Move("summon", "MC9", 0, 1,
                 "Gọi Dân Làng để tìm một quái nhỏ cùng chủ đề. Đây là điểm Link đầu tiên cho Server Lâu Đời Nhất."),
            Move("special", "MC2", 5, 2,
                 "Gọi đặc biệt Chicken Jockey! để kéo thêm Dân Làng từ bộ. Bản vào thủ bỏ qua hiệu ứng tìm quái."),
            Move("special", "MC17", 1, 3,
                 "Gọi đặc biệt Noob Vàng. Dù chỉ có 0 công, lá này vẫn góp trọn một điểm Link."),
            Move("fuse", "MN-E4", 2, 5,
                 "Ghép bốn quái thành Server Lâu Đời Nhất. Hai Dân Làng cùng mã nên chỉ cho rút bù 1 lá trong lượt.",
                 paid=("MC9", "MC9", "MC2", "MC17")),
            Move("cast", "MC14", 3, 5,
                 "Trang bị Nhà Đất Của Noob cho Server. Bạn có 3.350 công và khiên chặn một lần bị phá."),
        ),
        ((5, "MN-E4", 3350, 0, False, True, 0),),
    ),
    "truyen-tranh": Lesson(
        1, "Én Quên Não vẫn có việc",
        "Quỳnh Aka gây sát thương ngay khi vào sân rồi kéo Én Quên Não để bạn Dung hợp bộ đôi nhà Đậu.",
        (
            Move("summon", "TB15", 0, 2,
                 "Gọi Quỳnh Aka để đối thủ mất 500 LP. Én Quên Não được kéo vào thủ, sẵn sàng làm nguyên liệu."),
            Move("fuse", "TB-E3", 4, 2,
                 "Dung hợp Chị Đậu Đỏ Và Anh Đậu Xanh. Cặp đôi có thể đánh hai lần mỗi lượt, đòn sau giảm 600 công.",
                 paid=("TB19", "TB15")),
        ),
        ((2, "TB-E3", 2250, 2200, False, False, 0),),
    ),
    "murica": Lesson(
        52871, "Chuối, đại bàng và ly lắc",
        "Ghép Tuner cấp 1 với Đại Bàng Hói cấp 3 để gọi Grimace Shake, rồi dùng lần gọi thêm cho đồng đội.",
        (
            Move("summon", "US5", 2, 1,
                 "Gọi Dùng Chuối Để So Sánh. Đây là Tuner cấp 1 và cũng là đồng đội để Đại Bàng Hói tiếp sức."),
            Move("special", "US3", 4, 3,
                 "Gọi đặc biệt Đại Bàng Hói Kêu Thật cấp 3. Hiệu ứng vào sân cho bạn thêm một lần gọi thường."),
            Move("fuse", "US-E3", 2, 2,
                 "Đồng bộ cấp 1 và 3 thành Grimace Shake. Khi đánh trúng LP đối phương, nó hồi cho bạn 600 LP.",
                 paid=("US5", "US3")),
            Move("summon", "US1", 2, 3,
                 "Dùng lần gọi thêm cho 'MURICA. Nhờ có nhau, 'MURICA lên 1.900 công và Grimace Shake lên 2.100."),
        ),
        ((2, "US-E3", 2100, 800, False, False, 0),
         (3, "US1", 1900, 1000, False, False, 0)),
    ),
    "lol": Lesson(
        10102070, "Teemo gọi đồng đội",
        "Gọi ba quái trong hai nước. Teemo kéo đồng đội từ tay vào thủ, mở đường cho CS4 vào sân tung xúc xắc.",
        (
            Move("summon", "LL2", 0, 2,
                 "Gọi Teemo để kéo Kiss Cam – My Sister vào thủ. Nếu bị tấn công, Teemo gây 400 sát thương trước khi so chỉ số."),
            Move("special", "CS4", 1, 3,
                 "Gọi đặc biệt CS4 nhờ có đồng đội Thi đấu. Lần này xúc xắc ra 6, số chẵn nên công tăng từ 1.500 lên 2.100."),
        ),
        ((0, "LL21", 1700, 900, True, False, 0),
         (2, "LL2", 1000, 800, False, False, 0),
         (3, "CS4", 2100, 1000, False, False, 0)),
    ),
    "genshin": Lesson(
        280687448, "Khiên mới, bạn cũ",
        "Dùng Zhongli làm nguyên liệu Đồng bộ để rút bù rồi đưa một nguyên liệu khác từ mộ về tay bằng Paimon.",
        (
            Move("summon", "GI4", 2, 1,
                 "Gọi Zhongli cấp 4. Khiên che cho nó trên sân, còn dùng nó làm nguyên liệu sẽ cho bạn rút bù."),
            Move("special", "TG-01", 3, 3,
                 "Gọi đặc biệt Toang rồi nhờ có Zhongli. Bạn vừa thêm đúng 2 cấp Tuner cần cho Hội người ổn."),
            Move("fuse", "TL-E4", 3, 2,
                 "Đồng bộ 4 cộng 2 thành Hội người ổn. Dùng Zhongli ngửa làm nguyên liệu để rút 1 lá.",
                 paid=("GI4", "TG-01")),
            Move("cast", "GI2", 4, 2,
                 "Dùng Paimon vừa rút để cấp khiên cho Hội người ổn. Nhờ cùng chủ đề, Toang rồi từ mộ trở về tay."),
        ),
        ((2, "TL-E4", 2200, 1800, False, True, 0),),
    ),
    "reels": Lesson(
        73, "Giữ bốn lá cho tương lai",
        "Gọi thường quái cấp 4, gọi thêm Tuner cấp 3 rồi Đồng bộ. Bốn lá còn trên tay cho chủ lực 800 công.",
        (
            Move("summon", "RL12", 2, 2,
                 "Gọi thường RL12 vào giữa. Trên sân đã có một quái Reels để RL2 tự vào sân."),
            Move("special", "RL2", 4, 1,
                 "Gọi đặc biệt Tuner RL2 ngay bên trái RL12. Hai quái có tổng 7 cấp, bốn lá khác vẫn ở trên tay."),
            Move("fuse", "RL-E1", 0, 2,
                 "Đồng bộ 4 cộng 3 thành “The Future Is Now, Old Man”. Bốn lá trên tay đưa công từ 2.350 lên 3.150.",
                 paid=("RL2", "RL12")),
        ),
        ((2, "RL-E1", 3150, 2000, False, False, 0),),
    ),
    "phong-an": Lesson(
        1347, "Còn thiếu một mảnh",
        "Tìm năm mã Phong Ấn khác nhau trên tay và sân, che chắn một mảnh rồi tự tìm mã cuối để thắng.",
        (
            Move("summon", "X5", 1, 1,
                 "Gọi Chân Trái để tìm một mảnh Phong Ấn từ bộ. Hãy đếm từng mã khác nhau trên tay và ngửa trên sân."),
            Move("cast", "TG-16", 0, -1,
                 "Dùng Lương về để rút 1 lá và nhận thêm lần gọi thường cho mảnh Chân Phải."),
            Move("summon", "X4", 0, 3,
                 "Gọi Chân Phải để tìm thêm mảnh. Đếm cả hai chân trên sân cùng các mã đang giữ trong tay."),
            Move("cast", "TG-17", 1, 3,
                 "Dùng Phòng trọ 8 mét vuông cấp khiên cho Chân Phải. Bạn đã có năm mã và chỉ còn thiếu X6."),
        ),
        ((1, "X5", 500, 1000, False, False, 0),
         (3, "X4", 500, 1000, False, True, 0)),
    ),
}


def require(ok, context, detail):
    if not ok:
        raise ValueError(f"{context}: {detail}")


def pieces(game, action):
    """Decode the validator's material mask against the position before paying."""
    side = game.state["sides"][0]
    ids = [u["id"] for u in side["units"]] + side["hand"]
    mask = action["material"]
    require((mask >> len(ids)) == 0, "material", "outside board and hand")
    return tuple(game.code(idx) for pos, idx in enumerate(ids) if mask & (1 << pos))


def locate(game, move, context):
    """Never construct a move, use a bot or consult a suggested index."""
    candidates = []
    grave = game.state["sides"][0]["grave"]
    for i, action in enumerate(game.state["actions"]):
        if (action["verb"], action["from"], action["to"], action["guard"]) != (
                move.verb, move.origin, move.dest, move.guard):
            continue
        if action["reserve"] or action["side"] != 0 or action["b"] != -1:
            continue
        if game.code(game.packet["source"][i]) != move.card:
            continue
        if (action["via"] != move.via_slot or game.code(game.packet["via"][i]) != move.via
                or pieces(game, action) != move.paid):
            continue
        which = action["a"]
        removed = game.code(grave[which]) if 0 <= which < len(grave) else None
        if removed != move.remove or (move.remove is None and which != -1):
            continue
        candidates.append(i)
    require(len(candidates) == 1, context, f"expected 1 legal choice, found {len(candidates)} for {move}")
    return candidates[0]


def visible_codes(game, state):
    """Include material, overlay and cue art beyond showcase's standard visible zones."""
    ids = []
    for side in state["sides"]:
        # Remote hand identities are redacted by the view. Negative IDs are ignored.
        ids.extend(side["hand"] + side["grave"] + side["out"] + side["high"])
        ids.append(side["ground"])
        for slot in side["units"] + side["supports"]:
            if not slot["hidden"]:
                ids.append(slot["id"])
                ids.extend(slot.get("overlay", ()))
    for cue in state["cues"] + state["chain"]:
        ids.append(cue.get("id", -1))
        ids.extend(p["id"] for p in cue.get("paid", ()))
    return {game.code(idx) for idx in ids if idx >= 0}


def check_frame(game, state, rev, context):
    require((state["rev"], state["turn"], state["actor"], state["active"]) == (rev, 1, 0, 0),
            context, "not the player's first turn at the expected revision")
    require(state["winner"] == -2 and state["phase"] == "main" and not state["chain"],
            context, "winner, reaction or phase transition in an opening")
    blocked = EXCLUDED.intersection(visible_codes(game, state))
    require(not blocked and not pending_view(game, state), context, f"illustration under review {sorted(blocked)}")


def board(game, state):
    return tuple((i, game.code(u["id"]), u["atk"], u["def"], u["guard"], u["shield"], len(u["overlay"]))
                 for i, u in enumerate(state["sides"][0]["units"]) if u["id"] >= 0)


def walk(game, key):
    lesson = LESSONS[key]
    require(2 <= len(lesson.moves) <= 7, key, "wrong number of teaching steps")
    require(0 < len(lesson.label) < 36 and 70 <= len(lesson.tip) <= 115,
            key, f"label {len(lesson.label)}, tip {len(lesson.tip)}")
    away = "ai-hoi" if key == "meo" else "meo"
    game.start(key, lesson.seed, away)
    frames = [game.state]
    check_frame(game, game.state, 0, key)
    credits = {}
    for rev, step in enumerate(lesson.moves):
        context = f"{key}/{rev + 1}"
        require(0 < len(step.hint) < 120 and step.hint == step.hint.strip(),
                context, f"bad hint, {len(step.hint)} characters")
        index = locate(game, step, context)
        for code in (step.via, *step.paid, step.remove, step.card):
            if code:
                credits[code] = None
        game.packet = game.request("play", rev=rev, index=index)
        check_frame(game, game.state, rev + 1, context)
        for cue in game.state["cues"]:
            if cue["kind"] in ("summon", "extra") and cue["side"] == 0 and cue["id"] >= 0:
                credits[game.code(cue["id"])] = None
        frames.append(game.state)
    require(not game.state["pendulum"] and any(a["verb"] == "end" for a in game.state["actions"]),
            key, "no free-play handoff")
    require(board(game, game.state) == lesson.board, key, "final stats, position or materials changed")
    require(1 <= len(credits) <= 7, key, "too many cards on the practice sheet")
    require(not EXCLUDED.intersection(credits), key, "an opening cost or source needs replacement art")
    tape = game.request("save")
    require(tape["version"] == VERSION and tape["first"] == 0 and tape["seed"] == lesson.seed,
            key, "incompatible replay header")
    require(tape["decks"] == [game.decks[key], game.decks[away]], key, "wrong presets")
    require(len(tape["moves"]) == len(lesson.moves), key, "unexpected replay length")
    # Include short-lived effects and draws during the lesson. Only the local
    # player's hand and public information may determine this list.
    shown = set().union(*(exposed_codes(game, frame) for frame in frames))
    require(set(credits) <= shown, key, "starter list includes an unseen face")
    clip = {"key": key, "label": lesson.label, "step": 0, "tape": tape, "shown": sorted(shown),
            "tip": lesson.tip, "hints": [m.hint for m in lesson.moves], "codes": list(credits)}
    return clip, frames


def verify(game, clip, frames):
    """Replay every revision and exercise resume plus the first real handoff separately."""
    key, tape = clip["key"], clip["tape"]
    for rev, expected in enumerate(frames):
        state = game.request("review", tape=tape, step=rev)["state"]
        check_frame(game, state, rev, f"{key}/review/{rev}")
        require(state == expected, key, f"review differs from live position at step {rev}")
    resumed = game.request("resume", tape=tape)["state"]
    require(resumed == frames[-1], key, "resuming changed the ending position")
    end = next(i for i, a in enumerate(resumed["actions"]) if a["verb"] == "end")
    after = game.request("play", rev=resumed["rev"], index=end)["state"]
    require(after["turn"] == 2 and after["active"] == after["actor"] == 1 and after["winner"] == -2,
            key, "cannot yield to the opponent after the lesson")


def build(game, saved=None):
    ids = list(game.decks)
    require(len(ids) == len(LESSONS) == 35 and set(ids) == set(LESSONS),
            "library", "expected 35 matching stock decks")
    if saved is not None:
        require(isinstance(saved, dict) and set(saved) == {"clips"} and isinstance(saved["clips"], list)
                and [clip["key"] for clip in saved["clips"]] == ids, "bundle", "bad keys or deck order")
    clips = []
    for position, key in enumerate(ids):
        clip, frames = walk(game, key)
        if saved is not None:
            stored = saved["clips"][position]
            require(stored == clip, key, "saved moves or teaching text differ from the fixed recipe")
            clip = stored
        verify(game, clip, frames)
        clips.append(clip)
        print(f"{key:14} seed {clip['tape']['seed']:4}  moves {len(clip['hints'])}  {' '.join(clip['codes'])}")
    hints = [line for clip in clips for line in clip["hints"]]
    require(len(set(hints)) == len(hints), "bundle", "a hint was reused")
    require(len({clip["label"] for clip in clips}) == len(clips), "bundle", "duplicate label")
    print(f"Verified {len(clips)} lessons, {len(hints)} moves and {len(hints)+len(clips)} positions")
    matched = [c["key"] for c in clips if set(c["shown"]) <= FEATURED]
    print(f"All artwork matched in {len(matched)} openings · {' '.join(matched)}")
    return {"clips": clips}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dll", type=Path, default=DEFAULT_DLL)
    parser.add_argument("--check", action="store_true", help="Check an existing bundle without writing")
    parser.add_argument("--output", type=Path, default=OUTPUT)
    args = parser.parse_args()
    game = Duel(args.dll)
    require(game.request("library")["version"] == VERSION, "DLL", "requires ruleset 2")
    if args.check:
        saved = json.loads(args.output.read_bytes())
        require(saved is not None, str(args.output), "empty bundle")
        build(game, saved)
    else:
        bundle = build(game)
        args.output.write_bytes(encode(bundle) + b"\n")


if __name__ == "__main__":
    main()
