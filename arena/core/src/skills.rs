//! A single source for all Arena effect descriptions, triggers and targeting.
//! The action resolver matches these skills exhaustively. No rules are read back from UI strings.
use serde::{Deserialize, Serialize};

#[derive(Clone, Copy, PartialEq, Eq, Debug, Serialize, Deserialize)]
#[serde(rename_all = "lowercase")]
pub enum Kind {
    Monster,
    Spell,
    Trap,
}

#[derive(Clone, Copy, PartialEq, Eq, Debug, Serialize)]
pub enum Aim {
    None,
    Friend,
    Foe,
    WeakFoe,
    Trap,
    Discard,
    Fallen,
    Support,
    Small,
    AllyCost,
    Change,
}

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Window {
    None,
    Attack,
    Cast,
    Entry,
    Card,
    Reply,
    Any,
}

macro_rules! skills {
    ($($id:ident $kind:ident $target:ident $window:ident $label:literal $description:literal;)+) => {
        #[derive(Clone, Copy, PartialEq, Eq, Debug, Serialize, Deserialize, Hash)]
        pub enum Skill { $($id),+ }
        impl Skill {
            pub const ALL: &'static [Skill] = &[$(Self::$id),+];
            pub fn key(self) -> &'static str { match self { $(Self::$id => stringify!($id)),+ } }
            pub fn parse(name:&str)->Option<Self> { match name { $(stringify!($id) => Some(Self::$id),)+ _ => None } }
            pub fn kind(self) -> Kind { match self { $(Self::$id => Kind::$kind),+ } }
            pub fn aim(self) -> Aim { match self { $(Self::$id => Aim::$target),+ } }
            pub fn window(self) -> Window { match self { $(Self::$id => Window::$window),+ } }
            pub fn label(self) -> &'static str { match self { $(Self::$id => $label),+ } }
            pub fn text(self) -> &'static str { match self { $(Self::$id => $description),+ } }
        }
    }
}

impl Skill {
    // LP must stay positive after paying. Effect damage (e.g. Boast) is not an activation cost.
    pub(super) fn activation_cost(self) -> i32 {
        match self {
            Self::Deny | Self::Revenge => 600,
            Self::Silence | Self::Exile => 800,
            _ => 0,
        }
    }
}

skills! {
    Plain Monster None None "Vô tri" "Không có hiệu ứng. Có thể dùng làm nguyên liệu triệu hồi.";
    Draw Monster None None "Tin mới" "Khi vào sân, rút 1 lá.";
    Recruit Monster None None "Gọi hội" "Khi vào sân, lấy từ bộ lên tay quái đầu tiên cùng chủ đề, khác mã, cấp 1–4.";
    Scout Monster None None "Hóng biến" "Khi vào sân, lấy phép hoặc bẫy đầu tiên trong bộ lên tay.";
    Backup Monster None None "Gọi lại" "Khi vào sân, lấy quái mới nhất của bạn từ mộ về tay hoặc bộ phụ.";
    Cache Monster None None "Lưu nháp" "Khi vào sân, lấy phép hoặc bẫy mới nhất từ mộ của bạn lên tay.";
    Signal Monster None None "Tăng sóng" "Vào sân, thêm 1 lần gọi thường/úp quái. Tăng sóng và Tăng tốc chung 1 lần/lượt.";
    Rally Monster None None "Cổ vũ" "Khi ngửa trên sân, các quái ngửa khác của bạn được +300 công.";
    Squad Monster None None "Hội đông" "Lá này +300 công cho mỗi đồng đội ngửa khác trên sân của bạn.";
    Viral Monster None None "Lan truyền" "Khi hạ quái trong giao tranh, lá này +500 công đến lúc rời sân.";
    Guard Monster None None "Đứng chắn" "Khi lá này ngửa, đối thủ phải đánh quái Đứng chắn trước các quái khác.";
    Ward Monster None None "Bảo hiểm" "Khi vào sân, chặn lần bị phá đầu tiên. Vẫn nhận sát thương chênh lệch.";
    Ghost Monster None None "Ẩn danh" "Không thể bị chọn làm mục tiêu của phép đối thủ.";
    Leech Monster None None "Hút tương tác" "Hồi 600 LP sau mỗi đòn đánh gây sát thương LP cho đối phương.";
    Last Monster None None "Lời cuối" "Khi bị phá, đối thủ mất 700 LP.";
    Legacy Monster None None "Để lại gì" "Khi bị phá, rút 1 lá.";
    Repost Monster None None "Đăng lại" "Lần đầu bản này bị phá trong ván, đưa nó về tay hoặc bộ phụ.";
    Chill Monster None None "Đơ máy" "Khi vào sân, quái địch ngửa có công cao nhất không thể đánh ở lượt tới của nó.";
    Burn Monster None None "Cà khịa" "Khi vào sân, đối thủ mất 500 LP.";
    Heal Monster None None "Chữa lành" "Khi vào sân, hồi 900 LP, tối đa 8.000.";
    Thorns Monster None None "Nghiệp quật" "Mỗi lần bị tấn công, gây 400 sát thương cho người đánh trước khi so chỉ số.";
    Double Monster None None "Nhấn đúp" "Có thể tấn công hai lần trong mỗi lượt. Đòn thứ hai giảm 600 công.";
    Comeback Monster None None "Lật kèo" "Khi LP của bạn thấp hơn đối thủ, lá này +700 công.";
    Triple Monster None None "Ba tiếng gõ" "Mỗi lần tấn công, tung 3 đồng xu. Mỗi mặt ngửa +250 công cho đòn ấy.";
    Highroll Monster None None "Đỏ đen" "Khi vào sân, tung xúc xắc. Số lẻ rút 1 lá. Số chẵn +600 công.";
    Mute Monster None None "Chặn tiếng" "Khi vào sân, khóa bẫy của đối thủ cho hết lượt này.";
    Reveal Monster None None "Soi bài" "Vào sân, xem bài úp ở hàng sau đối thủ rồi rút 1 lá. Bài đã xem vẫn úp.";
    Pop Monster None None "Bóc phốt" "Khi vào sân, phá lá đầu tiên ở hàng sau đối thủ. Nếu hàng trống, đối thủ mất 300 LP.";
    Copy Monster None None "Bắt chước" "Khi vào sân, nếu công thấp hơn quái địch ngửa có công cao nhất, tăng cho bằng nó.";
    Pivot Monster None None "Quay xe" "Khi vào sân, đảo thế quái ngửa có công cao nhất bên địch, bỏ qua Link.";
    Focus Monster None None "Lấy đà" "Đầu mỗi lượt của bạn, lá này +250 công, cộng dồn tối đa 1.000.";
    Swarm Monster None None "Kéo theo" "Vào sân, gọi quái đầu tiên từ bộ có công gốc tối đa 1.200, trừ Nghi lễ.";
    Drain Monster None None "Xuống tinh thần" "Khi vào sân, quái địch ngửa có công cao nhất mất 500 công đến khi rời sân.";
    Pierce Monster None None "Xuyên thủ" "Gây sát thương chênh lệch khi đánh thắng quái ở thế thủ.";
    Solo Monster None None "Đơn độc" "Khi là quái ngửa duy nhất của bạn, lá này +500 công.";
    Pact Monster None None "Hợp sóng" "Khi có đồng đội ngửa cùng chủ đề, lá này +500 công và +500 thủ.";
    Phoenix Monster None None "Tái xuất" "Vào sân, gọi từ mộ quái bộ chính mới nhất có công gốc tối đa 1.400, trừ Nghi lễ. Ra thủ, bỏ hiệu ứng vào sân.";
    Trade Monster None None "Chết chùm" "Khi bị phá, phá quái có công cao nhất trong số quái địch ngửa có công tối đa 1.800.";
    Trend Monster None None "Bắt trend" "Lá này +200 công với mỗi lá còn trên tay bạn, tối đa +1.000.";
    Swerve Monster None None "Cho ra rìa" "Khi vào sân, trả quái ngửa có công thấp nhất bên địch về tay hoặc bộ phụ.";
    Boast Monster None None "Báo thủ" "Khi vào sân, bạn chịu 400 sát thương. Lá này +800 công đến khi rời sân.";
    Archive Monster None None "Phong ấn" "Vào sân, lấy quái Phong Ấn đầu tiên từ bộ lên tay, kể cả trùng mã. Thắng khi đủ 6 mã Phong Ấn trên tay và ngửa trên sân cộng lại.";

    Rite Spell None None "Nghi lễ" "Chọn quái Nghi lễ trên tay. Hiến tế quái trên tay hoặc sân theo yêu cầu để gọi quái đó.";
    Merge Spell None None "Dung hợp" "Dùng nguyên liệu trên tay hoặc ngửa trên sân để gọi một quái Dung hợp từ bộ phụ.";
    Eclipse Spell Foe None "Úp mặt" "Úp 1 quái ngửa của đối thủ về thế thủ, trừ Link.";
    Exile Spell Foe None "Biến mất" "Chọn 1 quái ngửa của đối thủ. Trả 800 LP và loại bỏ quái đó khỏi ván.";
    Boost Spell Friend None "Buff bẩn" "1 quái ngửa của bạn +900 công đến hết lượt.";
    Charge Spell Friend None "Lên đồ" "1 quái ngửa của bạn +450 công và thủ đến khi rời sân. Link chỉ tăng công.";
    Team Spell None None "Đồng loạt" "Mọi quái ngửa hiện có của bạn được +400 công đến hết lượt.";
    Shell Spell Friend None "Bất tử tạm" "1 quái ngửa của bạn nhận khiên chặn 1 lần bị phá, không cộng dồn.";
    HealUp Spell None None "Nạp lại" "Chỉ dùng khi bạn còn dưới 8.000 LP. Hồi 1.400 LP, tối đa 8.000.";
    Ping Spell None None "Sát thương" "Đối phương mất 700 LP.";
    Payback Spell None None "Phản công" "Nếu bạn ít LP hơn đối phương, họ mất 1.000 LP. Nếu không, họ mất 400 LP.";
    Filter Spell Discard None "Đổi bài" "Bỏ 1 lá khác trên tay làm phí kích hoạt. Nếu phép có hiệu lực, rút 2 lá.";
    Gather Spell None None "Đi tìm" "Lấy từ bộ lên tay quái đầu tiên cùng chủ đề, cấp 1–4. Không có thì rút 1 lá.";
    Collect Spell None None "Chạy tin" "Lấy phép hoặc bẫy đầu tiên của bộ chính lên tay. Không có thì rút 1 lá.";
    Recover Spell Fallen None "Hồi tưởng" "Chọn quái trong mộ của bạn, đưa về tay hoặc bộ phụ.";
    Replay Spell Support None "Phát lại" "Chọn 1 phép hoặc bẫy trong mộ của bạn để lấy lên tay.";
    Raise Spell Small None "Trở lại" "Chọn 1 quái bộ chính có công gốc tối đa 1.700 trong mộ của bạn, trừ quái Nghi lễ. Gọi ở thế thủ và bỏ qua hiệu ứng vào sân.";
    Return Spell Foe None "Mời về" "Trả 1 quái địch ngửa về tay hoặc bộ phụ.";
    Erase Spell WeakFoe None "Bay màu" "Phá 1 quái địch ngửa có công hiện tại không quá 2.000.";
    Crash Spell AllyCost None "Cùng xuống" "Phá 1 quái ngửa của bạn rồi phá quái địch ngửa có công cao nhất, kể cả khi quái bạn có khiên.";
    Block Spell Foe None "Chặn" "Đến hết lượt, 1 quái địch ngửa mất 500 công và bị khóa hiệu ứng.";
    Jam Spell Foe None "Đứng hình" "Ép 1 quái địch ngửa về thủ, trừ Link. Cấm đánh cả lượt tới của nó.";
    Swap Spell Change None "Đảo chiều" "Đổi công và thủ gốc của 1 quái ngửa, trừ Link, đồng thời đổi thế của nó.";
    Clean Spell Trap None "Gỡ bẫy" "Chọn 1 lá ở hàng sau hoặc phép sân của đối thủ. Nếu phá được, rút 1 lá.";
    Quiet Spell None None "Tắt tiếng" "Khóa bẫy của đối phương đến hết lượt và rút 1 lá.";
    RevealAll Spell None None "Công khai" "Xem bài úp ở hàng sau đối thủ rồi rút 1 lá. Bài đã xem vẫn úp.";
    Reload Spell None None "Tăng tốc" "Rút 1 lá. Thêm 1 lần gọi thường/úp quái. Tăng sóng và Tăng tốc chung 1 lần/lượt.";
    Gamble Spell None None "May rủi" "Tung 1 đồng xu. Ngửa rút 2 lá. Sấp rút 1 lá và mất 300 LP.";
    Revenge Spell Friend None "Chơi tất tay" "Trả 600 LP. Một quái ngửa của bạn +1.200 công và xuyên thủ đến hết lượt.";
    Weak Spell Foe None "Đuối sức" "1 quái địch ngửa mất 700 công và thủ tới khi rời sân. Link chỉ mất công.";
    DrainLife Spell None None "Rút tương tác" "Đối thủ mất 450 LP. Bạn hồi 450 LP.";
    Wind Spell Friend None "Rút lui" "Trả 1 quái ngửa của bạn về tay hoặc bộ phụ rồi rút 1 lá.";
    Fresh Spell None None "Làm mới" "Đưa tay bài còn lại xuống đáy bộ rồi rút lại cùng số lá cộng 1, tối đa 5.";
    Hype Spell None None "Bắt sóng" "Rút 1 lá. Quái ngửa của bạn cùng chủ đề với phép này +350 công đến hết lượt.";

    Intercept Trap None Entry "Cắt ngang" "Chặn 1 lần gọi đặc biệt trực tiếp của địch. Đưa quái được gọi xuống mộ.";
    Nope Trap None Cast "Từ chối" "Khi đối thủ dùng phép, vô hiệu phép đó và rút 1 lá.";
    Deny Trap None Entry "Từ chối vào sân" "Khi địch gọi trực tiếp, trả 600 LP để hủy lần gọi và đưa quái đó xuống mộ.";
    Parry Trap None Attack "Né đòn" "Chặn một đòn tấn công của đối thủ rồi rút 1 lá.";
    Reflect Trap None Attack "Phản dame" "Chặn đòn và trả một nửa công của quái tấn công thành sát thương, tối đa 1.200.";
    Snare Trap None Attack "Úp sọt" "Chặn đòn. Quái đang đánh không thể đánh ở lượt kế của chủ nó và chuyển sang thủ nếu không phải Link.";
    Kick Trap None Attack "Đuổi về" "Chặn đòn và trả quái đang đánh về tay hoặc bộ phụ.";
    Ambush Trap None Attack "Phục kích" "Chặn đòn. Nếu quái đang đánh có công không quá 2.100, phá nó.";
    Rescue Trap None Attack "Cứu nguy" "Chặn đòn. Còn ô thì gọi từ mộ quái bộ chính mới nhất có công gốc tối đa 1.700, trừ Nghi lễ. Ra thủ, bỏ hiệu ứng vào sân.";
    Counter Trap None Reply "Đáp trả" "Vô hiệu phép hoặc bẫy vừa đánh của đối phương, kể cả trong chuỗi phản ứng.";
    Surprise Trap None Card "Bẻ lái" "Khi địch dùng phép hoặc gọi trực tiếp, họ mất 600 LP. Bạn rút 1 lá. Không chặn nước đó.";
    Clap Trap None Any "Thả cảm xúc" "Khi địch gọi trực tiếp, dùng phép hoặc đánh, bạn hồi 700 LP và rút 1 lá. Không chặn nước đó.";
    Silence Trap None Any "Cắt sóng" "Trả 800 LP để chặn địch gọi trực tiếp, dùng phép, tấn công hoặc đáp trả.";
    Shrink Trap None Entry "Mất hào quang" "Khi địch gọi trực tiếp, quái đó mất 500 công đến khi rời sân, bị khóa hiệu ứng hết lượt và vào thủ nếu không phải Link.";
    Troll Trap None Attack "Kéo thời gian" "Chặn đòn và kết thúc pha đánh của đối thủ ngay lập tức.";
}
