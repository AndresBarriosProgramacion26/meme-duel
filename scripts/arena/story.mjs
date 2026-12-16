// All encounters use legal presets. Nothing here creates a card or changes LP.
import {readFileSync,writeFileSync} from 'node:fs';
import {reviews} from './review.mjs';
import {fileURLToPath} from 'node:url';
const path=x=>fileURLToPath(new URL('../../'+x,import.meta.url));
const episodes=[
  {
    title:'Ai mời cả Internet?',away:'ai-hoi',card:'AH-02',seed:1031345540,
    scene:'Phòng khách', prize:'Vé vòng trong', motif:'MM-10',
    pitch:'Hôm nay Bit tròn một tuổi. Nó đang bị chặn ngoài tiệc sinh nhật của chính mình.',
    intro:[
      'Mướp|Bánh đủ. Nến đủ. Bốn đứa… Ủa, thiếu ai?',
      'Bit|Chủ tiệc.',
      'Cổng|Để vào phòng, hãy xác nhận bạn không phải rô-bốt.',
      'Bit|Tớ mới tròn một tuổi mà đã phải nói dối rồi à?',
      'Quạc|Ai vừa đổi “bốn khách” thành “giải mở rộng toàn thế giới”?!',
      'Mướp|Tớ ngồi lên phím một tí. Ghế lạnh.',
      'Cổng|Nhà vô địch được mời một khách đi cùng. Miễn xác minh. Tám trận tới cúp.',
      'Yuzu|Mình đánh. Bit, cậu giữ máy nhé. Tới lượt cậu thổi nến bọn tớ gọi.'
    ],
    a:'Nhắn ban tổ chức', ar:'Cổng|Đã xem. 9 giờ trước.', b:'Hỏi xem Bit có buồn',br:'Bit|Tớ đang buồn 12%. Máy tính đang tính tiếp.',
    win:['Mướp|Ban tổ chức trả lời rồi!','Cổng|Ai hỏi?','Bit|Tớ. Lần đầu tiên có người hỏi tớ muốn gì vào sinh nhật.','Bit|Tớ muốn được ngồi giữa các cậu.'],
    lose:'Mướp|Tớ nhắn “cho đấu lại” rồi. Họ đang soạn tin. Từ hôm qua.'
  },
  {
    title:'Một ghế, bốn cổ đông',away:'hoi-ae',card:'Q18',seed:35648806,
    scene:'Chợ vé',prize:'Bản đồ đường đua',motif:'Q16',
    pitch:'Bốn người cùng cầm vé ghế của Bit. Trên ghế còn có người thứ năm.',
    intro:['Quạc|Người ta bán ghế của Bit. Mỗi vé mua được một phần tư cái ghế.','Yuzu|Tức là mỗi người một chân?','Mướp|Cheems vừa bán thêm chân thứ năm.','Bit|Biểu đồ đi lên rồi. Làm ơn giữ lại cho tớ phần có tựa.'],
    a:'Tính tiền bằng hạt',ar:'Mướp|Không được. Tớ vừa ăn mất vốn.',b:'Xin xem báo cáo',br:'Yuzu|Trang một có mũi tên đi lên. Trang hai cũng là trang một.',
    win:['Quạc|Đã lấy lại ghế! Tớ ôm cho chắc.','Yuzu|Cậu đang ngồi trên nó.','Bit|Cứ ngồi đi. Cái ghế đang chạy 220 cây một giờ đấy.'],
    lose:'Yuzu|Giá ghế lại tăng. Tin tốt là ta còn nguyên cả bốn chân.'
  },
  {
    title:'Đua ghế văn phòng',away:'f1',card:'F1-14',seed:898689520,
    scene:'Đường vành đai',prize:'Hộp bánh',motif:'F1-15',
    pitch:'Bánh xe ghế vừa chạm đường đua. Quạc có bốn lốp nhỏ xíu và chẳng biết phanh ở đâu.',
    intro:['Quạc|Họ bảo “Box, box!”. Tớ vào thay lốp hả?','Bit|Tớ phóng to ảnh cho rồi. Họ chỉ vào cái hộp.','Yuzu|Hộp gì mà có bốn cái bánh xe?','Mướp|Bánh sinh nhật! Tớ chọn giao hỏa tốc.'],
    a:'Ra hiệu tấp vào',ar:'Quạc|Vừa tấp. Vào thẳng vòng phân hạng.',b:'Bật chỉ đường',br:'Bit|Sau 300 mét, tại vòng xoay, tiếp tục xoay.',
    win:['Quạc|Bắt được hộp rồi. Bánh còn nguyên hình tròn!','Yuzu|Cậu vừa bắt cái lốp.','Bit|Hộp kia kìa. Nó đang được bốn người mặc vest khiêng rất nhịp nhàng.'],
    lose:'Quạc|Tớ về nhất. Ngược chiều.'
  },
  {
    title:'Nhạc vào hơi sớm',away:'toang',card:'Q12',seed:1471553477,
    scene:'Sảnh giao hàng',prize:'Nến số 1',motif:'Q11',
    pitch:'Đội giao bánh thuê nhầm ban nhạc. Càng đến gần cửa, hộp bánh càng nảy cao.',
    intro:['Yuzu|Cho hỏi sao mọi người đeo kính đen khi giao bánh trong nhà thế ạ?','Quạc|Tớ lỡ ghi chú “bánh này mà đổ thì coi như xong”.','Mướp|Đếm ngược bắt đầu rồi. Bit, cậu tắt nhạc được không?','Bit|Có. Họ chuyển sang ngân bằng miệng rồi.'],
    a:'Nhảy cùng cho đều',ar:'Quạc|Đỡ bên trái! Bên trái của cái bánh ấy!',b:'Mua gói giao êm',br:'Yuzu|Phí dịch vụ bằng tiền bánh. Ta được tặng thêm một cái kính đen.',
    win:['Yuzu|Bánh an toàn. Nến cắm giữa. Viết lên mặt bánh dòng gì đây?','Bit|Viết chữ B thật to nhé.','Mướp|Còn i với t?','Bit|Từ ngoài này tớ chẳng nhìn thấy hai chữ ấy.'],
    lose:'Yuzu|Tầng hai đã nhập vào tầng một. Bánh vẫn đủ cân.'
  },
  {
    title:'Sinh nhật ở 144p',away:'reels',card:'RL28',seed:1433869200,
    scene:'Phòng chiếu dọc',prize:'Một đường truyền riêng',motif:'RL23',
    pitch:'Bit chỉ nhìn thấy tiệc qua màn hình chờ. Cả thế giới đang xem cùng một luồng video.',
    intro:['Bit|Cảm ơn các cậu đã mua cho tớ cái bánh hình vuông.','Mướp|Bánh tròn mà.','Bit|Ừm. Cho tớ hỏi cái ô màu vàng bên trái còn đó không?','Quạc|Ô nào?','Bit|Nó nói chuyện được.'],
    a:'Bảo Quạc vẫy cánh',ar:'Bit|Có rồi. Hai ô vàng.',b:'Phóng to khuôn mặt',br:'Yuzu|Bây giờ cả màn hình là một cái mỏ.',
    win:['Bit|À… Quạc. Tớ cứ tưởng cậu là nến.','Quạc|Mở đường truyền riêng rồi. Bấm vào dòng “Vào phòng” vừa gửi ấy!','Bit|Nó hỏi sao tớ lại chưa bật loa.'],
    lose:'Mướp|Mạng yếu quá. Tớ đã đứng yên cho nó đỡ phải tải.'
  },
  {
    title:'Đường dẫn rất uy tín',away:'lat-keo',card:'Q6',seed:2174742,
    scene:'Phòng chờ VIP',prize:'Chìa khóa phòng thật',motif:'LK-03',
    pitch:'Nút vào phòng mở ra một sân khấu. Người gửi cam đoan đây là lần cuối.',
    intro:['Quạc|Tớ thề là kiểm tra đường dẫn kỹ rồi.','Bit|Kiểm tra bằng cách nào?','Quạc|Tớ bấm thử.','Yuzu|Rồi?','Quạc|Hay mà. Tớ nghe hết bài.'],
    a:'Tắt loa',ar:'Bit|Họ có phụ đề. Tớ đang hát trong đầu.',b:'Hỏi ai gửi đường dẫn',br:'Mướp|Quạc. Cả bảy lần đều là Quạc.',
    win:['Bit|Tớ tìm thấy đường dẫn thật trong phần mô tả. Có hình một cái ghế ở cuối.','Mướp|Thấy rồi. Nhưng ghế đó… có người ngồi.','Yuzu|Nhìn quen ghê. Áo vàng. Tai nghe. Ngồi lên bàn phím.'],
    lose:'Quạc|Nút “Thử lại” này chắc chắn là thật. Chắc chắn. Chắc…'
  },
  {
    title:'Đối thủ trên bàn phím',away:'meo',card:'MM-E1',seed:918296523,
    scene:'Phòng chủ giải',prize:'Quyền vào chung kết',motif:'MM-10',
    pitch:'Hệ thống lưu lại khoảnh khắc Mướp ngồi nhầm phím. Bản sao của cậu ấy chưa từng đứng dậy.',
    intro:['Mướp|Tớ để con trỏ ở nút “Riêng tư”. Tại sao lại thành công khai?','Bit|Tớ tua lại nhé. Cậu ngồi xuống. Bàn phím gõ một chuỗi dài.','Yuzu|Mật khẩu à?','Bit|Không. Tên tớ. Cậu gõ tên tớ 86 lần trong ô mời bạn.','Mướp|Tại… tớ bấm mời mà cậu mãi không vào.'],
    a:'Bảo Mướp đứng lên',ar:'Mướp|Được. Nhưng bản sao kia thì vẫn đang ấm.',b:'Dụ bản sao bằng hộp',br:'Yuzu|Nó nhân đôi luôn cái hộp rồi.',
    win:['Mướp|Tớ xin lỗi. Lẽ ra tớ nên hỏi cậu muốn sinh nhật thế nào.','Bit|Thì cậu hỏi đi.','Mướp|Cậu muốn gì?','Bit|Các cậu nói tiếp được không? Đừng tắt mic lúc vào chung kết.'],
    lose:'Mướp|Hóa ra tớ đánh hay đến thế nếu được ngủ đủ.'
  },
  {
    title:'Đang chờ một người',away:'phong-an',card:'X1',seed:2575338,
    scene:'Chung kết thế giới',prize:'Một khách đi cùng',motif:'X6',
    pitch:'Sáu mảnh ghép đang trở về tay nhà vô địch. Nếu điệu nhảy hoàn tất trước, chiếc vé sẽ thuộc về họ.',
    intro:['Cổng|Chung kết. Phần thưởng duy nhất là một khách đi cùng.','Quạc|Ghế sẵn sàng.','Yuzu|Bánh sẵn sàng.','Mướp|Bit?','Bit|Tớ vẫn nghe đây.','Bit|À mà, Mướp này. Bỏ miếng bánh xuống. Tớ nghe tiếng cậu nhai.'],
    a:'Mở mic cả đội',ar:'Quạc|Rõ! Tớ bỏ kính ra cho nghe rõ hơn.',b:'Nhường Bit chỉ huy',br:'Bit|Lệnh đầu tiên. Không ai được ngồi lên máy tính.',
    win:['Cổng|Đã nhận cúp. Nhập tên một khách đi cùng.','Mướp|Bit. Một lần thôi.','Cổng|Bit đã vào phòng.','Quạc|Ơ. Lại hiện “Đang chờ một người”. Ai nữa đây?','Bit|Cổng. Cậu ấy cũng không qua nổi ô “Tôi không phải rô-bốt”.','Quạc|Hết vé rồi!','Bit|Thế mình bưng bánh ra cửa.','Mướp|Bánh đủ. Nến đủ. Năm đứa đủ rồi.','Yuzu|Nhưng chỉ có bốn cái ghế. Mướp, cậu ngồi đâu?','Quạc|BỎ CÁI LAPTOP XUỐNG.'],
    lose:'Bit|Nếu các cậu thấy khó quá thì cứ quay lại đây. Tớ đã dọn sẵn chỗ bên ngoài cho cả bốn rồi.'
  }
];
// A small delayed payoff to the player's answer. The exact choices are kept in
// the local save, never in the rules engine. Skipping dialogue gives a neutral scene.
const callbacks = [
  ['Cổng|Đơn của bạn đã chuyển đến bộ phận sinh nhật. Thời gian xử lý dự kiến một năm.', 'Bit|Báo cáo mới nhất. Buồn còn 8%. Tớ tính lại từ lúc cậu hỏi.'],
  ['Yuzu|Còn hai hạt trong khe ghế. Ta vừa nhận cổ tức à?', 'Quạc|Tớ tìm được trang ba rồi! Mặt sau cái ghế.'],
  ['Quạc|Tớ giơ tay xin tấp lần nữa. Cả đoàn giơ lại. Lịch sự ghê.', 'Bit|Còn 300 mét. Tớ nghĩ cái vòng xoay đang đi theo cậu.'],
  ['Mướp|Ai vừa vỗ tay thêm một nhịp thế? May mà bánh biết dừng.', 'Quạc|Gói giao êm vừa hết hạn. Tớ vẫn nghe tiếng nhạc trong kính.'],
  ['Quạc|Thấy tớ rồi à? Tốt quá. Tớ mỏi cánh lắm rồi.', 'Bit|Mình thu nhỏ Quạc lại được chưa? Tớ muốn thấy cả ba cậu.'],
  ['Bit|Mọi người bật loa lại đi. Nhạc trong đầu tớ hết rồi.', 'Quạc|Tớ vừa tìm được đường dẫn thứ tám. Yuzu, trả điện thoại đây.'],
  ['Mướp|Tớ đứng đây nhé. Để dành chỗ giữa cho cậu.', 'Mướp|Có hai cái hộp. Giữ lại một cái cho Bit để đựng quà.'],
  ['Bit|Nghe rõ hết. Cả tiếng ai đó lén mở hộp bánh nữa.', 'Bit|Lệnh cuối cùng. Đừng ai tắt mic nhé. Tớ sắp được vào rồi.']
];
for(const [n,ep] of episodes.entries())ep.echo=callbacks[n];
const db=JSON.parse(readFileSync(path('arena/out/guide/library.json'),'utf8'));
for(const [n,ep] of episodes.entries()){
  if(reviews[ep.card]?.status!=='confirmed'||reviews[ep.card].art!=='match')
    throw Error('Cần đối chiếu ảnh bìa tập '+(n+1)+' · '+ep.card);
  const d=db.decks.find(x=>x.id===ep.away), c=db.cards.find(x=>x.original.code===ep.card);
  if(!c||![...d.main,...d.extra].includes(c.original.id)||!db.cards.some(x=>x.original.code===ep.motif))throw Error('Invalid episode '+n);
  for(const line of [...ep.intro,ep.ar,ep.br,...ep.win,...ep.echo,ep.lose])if(!/^(Bit|Mướp|Quạc|Yuzu|Cổng)\|.+$/.test(line)||line.length>150)throw Error(line);
}
writeFileSync(path('unity/MemeDuel/Assets/Resources/Season.json'),JSON.stringify({episodes},null,2)+'\n');
console.log('Season 01 • '+episodes.length+' legal opponents • '+episodes.reduce((n,e)=>n+e.intro.length+e.win.length+e.echo.length+3,0)+' lines');
