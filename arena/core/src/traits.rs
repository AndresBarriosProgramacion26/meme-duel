use serde::Serialize;

// Bonuses use the same subjects as search filters. A "theme" may span several families.
macro_rules! routes {
    ($($route:ident $name:literal $text:literal;)+)=>{
        #[derive(Clone,Copy,Debug,Serialize,PartialEq,Eq)]
        pub enum Route{$($route),+}
        impl Route{
            pub fn parse(key:&str)->Option<Self>{match key{$(stringify!($route)=>Some(Self::$route),)+_=>None}}
            pub fn label(self)->&'static str{match self{$(Self::$route=>$name),+}}
            pub fn text(self)->&'static str{match self{$(Self::$route=>$text),+}}
        }
    }
}

routes! {
    Base "Độc lập" "";
    Relay "Tiếp sức" "Có quái ngửa cùng chủ đề khác mã, được gọi đặc biệt lá này từ tay. Mỗi mã 1 lần/lượt.";
    Chase "Đuổi kịp" "Nếu chỉ đối thủ có quái, có thể gọi đặc biệt lá này từ tay một lần mỗi lượt theo mã.";
    Returnee "Từ mộ" "Có thể loại 1 quái cùng chủ đề trong mộ để gọi đặc biệt lá này từ tay một lần mỗi lượt theo mã.";
    Pair "Song hành" "Gọi thường hoặc tự lật, gọi từ tay quái đầu tiên cùng chủ đề khác mã cấp 1–4.";
    Memo "Di sản" "Dùng lá ngửa này làm nguyên liệu hoặc hiến tế, rút 1 lá. Mỗi mã 1 lần/lượt.";
    BoostHost "Truyền lực" "Dùng lá này từ sân để gọi từ bộ phụ, quái vừa gọi +300 công đến khi rời sân.";
    Cover "Hậu thuẫn" "Khi có bài ở hàng sau, lá này +500 thủ.";
    Cross "Khách mời" "Nếu có đồng đội ngửa khác hệ nhưng cùng chủ đề, lá này +500 công và thủ.";
    Kin "Đồng hành" "Nếu có quái ngửa khác cùng chủ đề, lá này +300 công.";
    Heritage "Tiếp nối" "Khi bị phá, lấy từ bộ lên tay quái cùng chủ đề khác mã, cấp 1–4. Mỗi mã 1 lần/lượt.";
    Rival "Đối trọng" "Khi đối phương có nhiều quái hơn bạn, lá này +500 công.";
    Finish "Về đích" "Khi đối phương còn tối đa 3.000 LP, lá này +400 công.";
    Salvage "Nhặt lại" "Hạ quái khi đấu, lấy phép/bẫy cùng chủ đề mới nhất từ mộ lên tay. 1 lần/mã/lượt.";
    Leader "Dẫn dắt" "Các đồng đội ngửa cùng chủ đề nhận thêm 300 công.";
    Backbeat "Lấy nhịp" "Lá này +250 công cho mỗi lá ở hàng sau của bạn, tối đa +750.";
    Crowd "Tiếp lửa" "Nếu có quái ngửa cùng chủ đề, tăng 300 công cho các quái ấy đến hết lượt.";
    Sip "Hồi sức" "Nếu có quái ngửa cùng chủ đề, hồi 500 LP.";
    Sting "Châm chọc" "Nếu có quái ngửa cùng chủ đề, đối thủ mất thêm 300 LP.";
    PassOn "Truyền tay" "Có quái ngửa cùng chủ đề, lấy quái cấp 1–3 cùng chủ đề mới nhất ở mộ lên tay.";
    CrossDraw "Giao lưu" "Còn quái ngửa cùng chủ đề khác hệ, rút 1 lá. Giao lưu dùng chung 1 lần/lượt.";
    Hand "Bất ngờ" "Khi không điều khiển quái, còn có thể kích hoạt trực tiếp từ tay trong lượt đối thủ.";
}
