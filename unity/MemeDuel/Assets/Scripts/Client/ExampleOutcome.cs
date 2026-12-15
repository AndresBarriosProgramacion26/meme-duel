using System;
using System.Collections.Generic;
using System.Globalization;

namespace MemeDuel
{
    // A caption describes a single reviewed move. Before uses only the opening packet.
    // Public links identify the card in a chain, even when its hand slot stays private.
    internal static class ExampleOutcome
    {
        static bool Valid(Library db,int id,Packet start,int n) =>
            db?.cards!=null && id>=0 && id<db.cards.Length && start?.state?.actions!=null &&
            n>=0 && n<start.state.actions.Length && start.state.actor==0;

        internal static string Heading(Library db,int id,Packet start,int moveIndex,string verbLabel)
        {
            if(!Valid(db,id,start,moveIndex))return verbLabel;
            var card=db.cards[id];
            var a=start.state.actions[moveIndex];
            if(a.verb=="summon"&&a.material!=0)return "Triệu hồi hiến tế";
            if(card.kind=="monster")return verbLabel;
            string label=(a.verb=="hand"?"Bẫy từ tay":card.Kind)+" · "+card.title;
            return label.Length<=26?label:verbLabel;
        }

        internal static string Before(Library db,int id,Packet start,int moveIndex,string targetText)
        {
            // TargetText may be a repeated card name or a concealed slot. Reconstruct the
            // public objective here, without consulting a future frame or trusting that label.
            if(!Valid(db,id,start,moveIndex))return "Chọn nước minh họa để xem mục tiêu.";
            return new Scene(db,id,start,moveIndex).Plan();
        }

        internal static string After(Library db,int id,Packet start,Packet finish,int moveIndex)
        {
            if(!Valid(db,id,start,moveIndex)||finish?.state?.sides==null||
               finish.state.rev<=start.state.rev)return "Đang chờ kết quả của nước đi.";
            return new Scene(db,id,start,moveIndex).Result(finish.state);
        }

        sealed class Scene
        {
            readonly Library db;
            readonly int id,host;
            readonly Entry card;
            readonly Move move;
            readonly Side us,them;
            readonly ChainLink link;
            Board end;
            Side home,away;
            int draws,damage,heal,cost,nameRoom;

            public Scene(Library library,int index,Packet start,int n)
            {
                db=library;
                id=index;
                card=db.cards[id];
                move=start.state.actions[n];
                host=start.source[n];
                us=start.state.sides[0];
                them=start.state.sides[1];
                var chain=start.state.chain;
                if(chain!=null&&chain.Length>0)link=chain[chain.Length-1];
            }

            static string Num(int n)=>n.ToString("N0",CultureInfo.InvariantCulture).Replace(',','.');
            static string Fit(string text,string shorter)=>text.Length<=60?text:shorter;
            static bool Visible(Fighter unit)=>unit.id>=0&&!unit.hidden;
            static string Position(int j)=>j>=5?"ô chung "+(j==5?"trái":"phải"):"ô "+(j+1);
            static int Count(Side s)
            {
                int n=0;
                foreach(var u in s.units)if(Visible(u))n++;
                return n;
            }
            string Name(int index,int budget=22)
            {
                if(index<0||index>=db.cards.Length)return "lá bài";
                var c=db.cards[index];
                string text=c.Name;
                budget+=nameRoom;
                // Several names have a second translation after the Vietnamese name.
                for(int i=1;i<text.Length;i++){
                    if(text[i]>=0x3000&&char.IsWhiteSpace(text[i-1])){
                        text=text.Substring(0,i).TrimEnd();
                        break;
                    }
                }
                // Prefer an intact short name. Long meme quotes keep their opening words
                // in quotation marks. The stable code is a last resort for an unbroken word.
                if(text.Length>budget){
                    int cut=text.LastIndexOf(' ',budget-3);
                    if(cut<5)return c.original.code;
                    text=text.Substring(0,cut).Replace("\"","").TrimEnd(',',':','.','…','!','?')+"…";
                }
                if(text.Length<3||text.EndsWith(".")||text.EndsWith("?")||text.EndsWith("!")||text.EndsWith("…"))
                    return "“"+text+"”";
                return text;
            }
            string Unit(Fighter u)=>Visible(u)?Name(u.id):"quái úp";
            bool Related(int index)=>index>=0&&card.Connection(db.cards[index])!=null;
            Fighter Strongest(bool weakest=false,bool skipLink=false)
            {
                Fighter best=new Fighter{id=-2};
                foreach(var u in them.units){
                    if(!Visible(u)||skipLink&&db.cards[u.id].style=="link")continue;
                    if(best.id<0||(weakest?u.atk<best.atk:u.atk>=best.atk))best=u;
                }
                return best;
            }

            // Keep complete meme titles when the surrounding sentence leaves room.
            string Caption(Func<string> render)
            {
                string shortText=render();
                if(!shortText.Contains("…"))return shortText;
                nameRoom=16;
                string longer=render();
                return longer.Length<=58&&longer.Length>shortText.Length?longer:shortText;
            }

            public string Plan()=>Caption(Objective);

            string Objective()
            {
                if(card.kind=="trap")return Reaction();
                if(card.kind=="monster"||move.verb=="ritual"||move.verb=="merge")return Summoning();
                return Casting();
            }

            string Reaction()
            {
                string target=Name(link.id);
                bool attack=link.verb=="attack";
                if(attack){
                    var u=link.from>=0&&link.from<them.units.Length?them.units[link.from]:default;
                    if(card.skill=="Reflect"&&Visible(u))
                        return "Phản đòn của "+target+" ("+Num(u.atk)+" công).";
                    if(card.skill=="Ambush"&&Visible(u)&&u.atk<=2100)
                        return "Chặn và phá "+target+" vì công không quá 2.100.";
                    if(card.skill=="Kick")return "Chặn đòn và đẩy "+target+" khỏi sân.";
                    if(card.skill=="Snare")return "Chặn đòn và khóa lượt đánh tới của "+target+".";
                    if(card.skill=="Troll")return "Chặn "+target+" để kết thúc pha giao tranh.";
                    return (link.to<0?"Chặn đòn đánh trực tiếp của ":"Chặn đòn của ")+target+".";
                }
                switch(card.skill){
                    case "Surprise":return "Gây sát thương khi địch gọi "+target+".";
                    case "Clap":return "Hồi LP khi địch gọi "+target+".";
                    case "Shrink":return "Làm yếu "+target+" ngay khi nó vào sân.";
                }
                switch(link.verb){
                    case "ritual":return "Chặn phép Nghi lễ "+target+" trước khi hiến tế.";
                    case "merge":return "Chặn phép Dung hợp "+target+" trước khi ghép quái.";
                    case "cast":case "open":return "Vô hiệu phép "+target+" vừa được kích hoạt.";
                    case "special":return "Chặn địch gọi đặc biệt "+target+".";
                    case "summon":return "Ngăn địch triệu hồi "+target+".";
                    default:return "Vô hiệu "+target+" trong chuỗi đáp trả.";
                }
            }

            // Material bits 0..6 describe field slots. All later bits refer only to
            // the acting player's hand in the frame before any costs were paid.
            string Materials(out int count)
            {
                var parts=new List<string>();
                int field=0;
                for(int i=0;i<64;i++){
                    if((move.material&(1UL<<i))==0)continue;
                    if(i<7){
                        parts.Add(Unit(us.units[i]));
                        field++;
                    }else parts.Add(Name(us.hand[i-7]));
                }
                count=parts.Count;
                string names=string.Join(" và ",parts);
                if(count==2&&parts[0]==parts[1]&&!parts[0].Contains("…"))return "2 bản "+parts[0];
                if(count<=2&&names.Length<=34)return names;
                if(count==2&&field==2){
                    var slots=new List<string>();
                    for(int i=0;i<7;i++)if((move.material&(1UL<<i))!=0)slots.Add(Position(i));
                    return "quái ở "+string.Join(" và ",slots);
                }
                return count+" quái "+(field==0?"trên tay":field==count?"trên sân":"từ tay và sân");
            }

            string Summoning()
            {
                string materials=Materials(out int count);
                if(move.verb=="pendulum"){
                    int a=db.cards[us.supports[0].id].scale,b=db.cards[us.supports[4].id].scale;
                    return "Cấp "+card.level+" nằm giữa hai thang "+Math.Min(a,b)+" và "+Math.Max(a,b)+".";
                }
                if(move.verb=="ritual"||move.verb=="merge"){
                    string method=move.verb=="ritual"?"Hiến tế ":"Ghép ";
                    string destination=id==host?Position(move.to):Name(host);
                    if(id==host)return method+materials+" để gọi quái vào "+destination+".";
                    return Fit(method+materials+" để gọi "+destination+".",
                        method+count+" quái để gọi "+destination+".");
                }
                if(move.verb=="fuse"){
                    if(card.style=="xyz")return "Xếp "+materials+" làm nguyên liệu Xyz.";
                    if(card.style=="synchro")return "Đồng bộ "+materials+" để gọi quái cấp "+card.level+".";
                    if(card.style=="link")return "Dùng "+materials+" để gọi Link.";
                    return "Dung hợp "+materials+" trên sân.";
                }
                if(count>0)return "Hiến tế "+materials+" để gọi quái cấp "+card.level+".";
                if(move.verb=="special"){
                    if(card.route=="Returnee"&&move.a>=0)
                        return "Loại "+Name(us.grave[move.a])+" khỏi mộ để gọi đặc biệt.";
                    if(card.route=="Chase")return "Chỉ địch có quái, bạn được gọi đặc biệt từ tay.";
                    if(card.route=="Relay"){
                        foreach(var u in us.units)if(Visible(u)&&u.id!=id&&Related(u.id))
                            return "Gọi đặc biệt nhờ "+Name(u.id)+" cùng chủ đề.";
                    }
                }
                if(card.route=="Pair"){
                    if(card.skill=="Reveal")return "Xem bài úp của địch rồi gọi thêm quái từ tay.";
                    return "Gọi thường để đưa thêm một đồng đội từ tay vào thủ.";
                }
                var strongest=Strongest();
                switch(card.skill){
                    case "Chill":return "Khóa lượt đánh tới của "+Unit(strongest)+".";
                    case "Copy":return "So công với "+Unit(strongest)+" ("+Num(strongest.atk)+").";
                    case "Drain":return "Hạ công quái mạnh nhất bên địch là "+Unit(strongest)+".";
                    case "Swerve":return "Đẩy "+Unit(Strongest(true))+" khỏi sân địch.";
                    case "Pivot":return "Đảo thế của "+Unit(Strongest(false,true))+" bên địch.";
                    case "Boast":return "Đổi 400 LP lấy thêm 800 công khi vào sân.";
                    case "Comeback":return "So "+Num(us.lp)+" LP của bạn với "+Num(them.lp)+" LP của địch.";
                    case "Recruit":return "Tìm quái cấp 1–4 cùng chủ đề, khác mã.";
                    case "Archive":return "Gọi một mảnh để tìm thêm mảnh Phong Ấn.";
                    case "Scout":return "Tìm một phép hoặc bẫy trong bộ chính.";
                    case "Heal":return "Bạn còn "+Num(us.lp)+" LP. Gọi quái để hồi tối đa 900 LP.";
                    case "Swarm":return "Gọi kèm một quái có công gốc tối đa 1.200 từ bộ.";
                    case "Phoenix":return "Gọi lại một quái yếu từ mộ vào thế thủ.";
                    case "Pop":return "Phá lá đầu tiên ở hàng sau của địch.";
                    case "Reveal":return "Xem hàng sau đang úp của địch rồi rút bài.";
                    case "Mute":return "Khóa các bẫy của đối phương trong lượt này.";
                    case "Signal":return "Đưa quái ra sân để được thêm một lần gọi thường.";
                    case "Draw":return "Gọi quái rồi rút thêm một lá.";
                    case "Backup":return "Lấy lại quái mới nhất trong mộ của bạn.";
                    case "Cache":return "Lấy lại phép hoặc bẫy mới nhất trong mộ.";
                    case "Burn":return "Gây sát thương ngay khi vào sân, chưa cần đánh.";
                    case "Highroll":return "Tung xúc xắc để rút bài hoặc nhận thêm công.";
                    case "Rally":return "Tăng công cho những đồng đội đang ngửa.";
                    case "Solo":return "Gọi quái khi bạn chưa có quái ngửa khác.";
                    case "Pact":return "Cùng chủ đề với đồng đội sẽ tăng cả công và thủ.";
                    case "Squad":return "Tăng công theo số đồng đội đang ngửa.";
                    case "Trend":return "Giữ lại bài trên tay để tăng công.";
                    case "Guard":return "Dựng quái chắn để bảo vệ các đồng đội.";
                    case "Thorns":return "Buộc đối thủ mất LP nếu đánh vào quái này.";
                    case "Ghost":return "Gọi quái tránh được phép chọn mục tiêu.";
                    case "Pierce":return "Chuẩn bị đánh xuyên qua quái ở thế thủ.";
                    case "Focus":return "Giữ quái trên sân để tích công qua từng lượt.";
                    case "Leech":return "Gọi quái có thể hồi LP khi đánh trúng đối thủ.";
                    case "Double":return "Đặt quái có thể đánh hai lần vào "+Position(move.to)+".";
                    case "Ward":return "Chiếm "+Position(move.to)+" bằng quái có khiên bảo vệ.";
                    case "Triple":return "Chuẩn bị đánh bằng quái tăng công nhờ đồng xu.";
                    default:return "Gọi quái cấp "+card.level+" vào "+Position(move.to)+" ở thế công.";
                }
            }

            string Casting()
            {
                int j=move.to;
                if(card.aim=="Trap"){
                    if(j<0)return "Giữ phép ngửa để ngăn đối thủ dùng bẫy liên quan.";
                    if(j==5)return "Phá phép sân của địch rồi rút bài.";
                    var back=them.supports[j];
                    return "Phá "+(back.hidden?"lá úp":Name(back.id))+" ở ô "+(j+1)+" hàng sau của địch.";
                }
                if(card.aim=="Discard")return "Bỏ "+Name(us.hand[j])+" từ tay để rút bài.";
                if(card.aim=="Small"||card.aim=="Fallen"||card.aim=="Support")
                    return (card.skill=="Raise"?"Hồi sinh ":"Lấy lại ")+Name(us.grave[j])+" từ mộ của bạn.";
                if(j>=0){
                    var u=(move.side==0?us:them).units[j];
                    string name=Unit(u);
                    switch(card.skill){
                        case "Boost":return "Tăng công cho "+name+" đến hết lượt.";
                        case "Charge":return "Tăng chỉ số của "+name+" đến khi rời sân.";
                        case "Block":return "Giảm công và khóa hiệu ứng của "+name+".";
                        case "Eclipse":return "Úp "+name+" về thế thủ.";
                        case "Swap":return "Đảo công và thủ gốc của "+name+".";
                        case "Return":return "Trả "+name+" về cho đối thủ.";
                        case "Wind":return "Thu hồi "+name+" và rút bài.";
                        case "Exile":return "Trả 800 LP để loại "+name+" khỏi ván.";
                        case "Jam":return "Khóa lượt đánh tới của "+name+".";
                        case "Weak":return "Hạ công và thủ của "+name+".";
                        case "Shell":return "Tạo khiên chặn một lần bị phá cho "+name+".";
                        case "Crash":return "Nhắm vào "+name+" và quái địch mạnh nhất.";
                        case "Erase":return "Phá "+name+" vì chỉ có "+Num(u.atk)+" công.";
                        case "Revenge":return "Trả 600 LP để "+name+" đánh xuyên thủ.";
                    }
                }
                switch(card.skill){
                    case "Gather":return "Tìm quái cấp 1–4 trong bộ chính.";
                    case "Collect":return "Tìm phép hoặc bẫy trong bộ chính.";
                    case "HealUp":return "Hồi LP khi bạn còn "+Num(us.lp)+" trên 8.000.";
                    case "Team":return "Tăng công cho cả "+Count(us)+" quái ngửa bên bạn.";
                    case "Quiet":return "Khóa bẫy bên địch rồi rút bài.";
                    case "Reload":return "Rút bài và thêm một lần gọi thường trong lượt.";
                    case "Fresh":return "Đưa "+(us.hand.Length-1)+" lá còn lại xuống đáy bộ để đổi tay.";
                    case "Gamble":return "Tung đồng xu để rút bài. Mặt sấp mất 300 LP.";
                    case "Hype":return "Rút bài và tăng công cho quái cùng chủ đề.";
                    case "RevealAll":return "Xem các lá úp ở hàng sau của địch.";
                    case "Payback":return "So LP hai bên để tính sát thương lên địch.";
                    case "DrainLife":return "Hút LP từ đối thủ để hồi LP cho bạn.";
                    case "Ping":return "Gây sát thương trực tiếp khi địch còn "+Num(them.lp)+" LP.";
                    default:return "Dùng phép trong pha chính của bạn.";
                }
            }

            Cue? Event(string kind,int side)
            {
                foreach(var e in end.cues)if(e.side==side&&e.kind==kind)return e;
                return null;
            }
            int Events(string kind,int side,bool sum=false)
            {
                int n=0;
                foreach(var e in end.cues)if(e.side==side&&e.kind==kind)n+=sum?e.n:1;
                return n;
            }
            string Returned(Cue c)
            {
                string place=c.id>=0&&db.cards[c.id].extra?"bộ phụ":"tay";
                return Name(c.id)+" đã về "+place+(c.side==0?" bạn.":" địch.");
            }
            // Show an extra result when it fits. A triggered draw or recovery can
            // change the total even when the printed text mentions just one card.
            string Plus(string message,bool includeDraw=true)
            {
                string second=null;
                if(includeDraw&&draws>0)second="Rút "+draws+" lá.";
                else if(damage>0)second="Địch mất "+Num(damage)+" LP.";
                else if(heal>0)second="Hồi "+Num(heal)+" LP.";
                else if(card.aim!="Fallen"&&card.aim!="Support"&&Event("return",0) is Cue back&&back.slot<0&&back.id>=0)
                    second="Lấy lại "+Name(back.id)+".";
                return second==null?message:Fit(message+" "+second,message);
            }

            public string Result(Board finish)
            {
                end=finish;
                home=end.sides[0];away=end.sides[1];
                draws=Events("draw",0);
                damage=Events("damage",1,true);
                heal=Events("heal",0,true);
                cost=Events("damage",0,true);
                if(end.winner==0&&card.skill=="Archive")
                    return "Đã đủ 6 mảnh Phong Ấn trên tay và sân. Bạn thắng!";
                if(card.kind=="trap")return Caption(TrapResult);
                if(card.kind=="monster")return Caption(MonsterResult);
                return Caption(SpellResult);
            }

            string TrapResult()
            {
                var stop=Event("cancel",1);
                string name=Name(stop?.id??link.id);
                string cancelled=link.verb=="attack"?"Đã chặn đòn của "+name+".":"Đã chặn "+name+".";
                switch(card.skill){
                    case "Clap":return "Hồi "+Num(heal)+" LP, rút "+draws+" lá. Địch vẫn gọi được quái.";
                    case "Surprise":return "Địch mất "+Num(damage)+" LP, vẫn gọi được quái. Bạn rút "+draws+" lá.";
                    case "Shrink":
                        foreach(var e in end.cues)if(e.side==1&&(e.kind=="summon"||e.kind=="extra")){
                            var unit=away.units[e.slot];
                            if(unit.muted)return Name(e.id,16)+" bị khóa hiệu ứng, còn "+Num(unit.atk)+" công.";
                        }
                        break;
                }
                if(!stop.HasValue)return "Bẫy đã kích hoạt. Đối thủ vẫn thực hiện được nước đi.";
                if(link.verb=="ritual"||link.verb=="merge")
                    return Fit("Đã chặn "+name+". Địch giữ lại nguyên liệu.",
                        "Đã chặn "+name+" trước khi dùng nguyên liệu.");
                switch(card.skill){
                    case "Reflect":return "Chặn đòn của "+name+" và phản "+Num(damage)+" sát thương.";
                    case "Ambush":
                        if(Event("break",1) is Cue defeated)
                            return Plus("Chặn đòn và phá "+Name(defeated.id)+".");
                        break;
                    case "Kick":
                        if(Event("return",1) is Cue back)return "Đã chặn đòn. "+Returned(back);
                        break;
                    case "Rescue":
                        if(Event("summon",0) is Cue rescue)return "Chặn đòn và hồi sinh "+Name(rescue.id)+" ở thế thủ.";
                        break;
                    case "Troll":return Plus("Đã chặn đòn. Địch chuyển sang pha Chính 2.");
                    case "Snare":return "Đã chặn đòn. "+name+" không thể đánh ở lượt tới.";
                    case "Deny":case "Silence":
                        return "Trả "+Num(cost)+" LP. "+name+" bị chặn và vào mộ.";
                    case "Intercept":return "Đã chặn "+name+". Quái đó vào mộ địch.";
                }
                return Plus(cancelled);
            }

            string SpellResult()
            {
                if(move.verb=="ritual"||move.verb=="merge"){
                    var u=home.units[move.to];
                    string result=Name(u.id)+" vào sân với "+Num(u.atk)+" công.";
                    if(Companion() is Cue ally)return "Đã gọi "+Name(u.id,18)+" cùng "+Name(ally.id,18)+".";
                    return Plus(result);
                }
                int j=move.to;
                switch(card.skill){
                    case "Clean":
                        if(Event("clean",1) is Cue clean){
                            string cleared="Phá "+Name(clean.id)+" và rút "+draws+" lá.";
                            foreach(var b in home.supports)if(b.id==id&&!b.hidden)
                                return Fit(cleared+" Phép vẫn ngửa.",cleared);
                            return cleared;
                        }
                        return "Phép ở lại trên sân. Không phá lá nào nên không rút.";
                    case "Collect":case "Gather":return Searched();
                    case "Raise":
                        if(Event("summon",0) is Cue raised)return Plus(Name(raised.id)+" trở lại sân ở thế thủ.");
                        break;
                    case "Recover":case "Replay":return Plus(ReturnedTarget(us.grave[j],0));
                    case "Wind":case "Return":return Plus(ReturnedTarget((move.side==0?us:them).units[j].id,move.side));
                    case "Crash":
                        bool ourShield=Event("shield",0).HasValue,foeShield=Event("shield",1).HasValue;
                        if(ourShield)return foeShield?"Khiên của cả hai quái vỡ. Không quái nào bị phá.":"Khiên giữ quái bạn trên sân. Quái địch bị phá.";
                        if(foeShield)return "Quái bạn bị phá. Khiên giữ quái địch trên sân.";
                        return Plus("Cả hai bên đều mất một quái.");
                    case "Erase":
                        if(Event("break",1) is Cue broken)return Plus("Đã phá "+Name(broken.id)+".");
                        return "Quái địch mất khiên nhưng vẫn còn trên sân.";
                    case "Exile":return "Đã loại "+Unit(them.units[j])+" khỏi ván, mất "+Num(cost)+" LP.";
                    case "Eclipse":return Plus("Quái địch ở "+Position(j)+" đã úp xuống thế thủ.");
                    case "Quiet":return Plus("Đã khóa bẫy địch đến hết lượt.");
                    case "RevealAll":return Revealed(null);
                    case "HealUp":return "Hồi "+Num(heal)+" LP. Bạn hiện có "+Num(home.lp)+" LP.";
                    case "DrainLife":return "Địch mất "+Num(damage)+" LP, bạn hồi "+Num(heal)+" LP.";
                    case "Ping":case "Payback":return "Địch mất "+Num(damage)+" LP, còn "+Num(away.lp)+" LP.";
                    case "Gamble":
                        string face=Event("roll",0)?.text;
                        if(cost>0&&heal>0)return face+". Rút "+draws+" lá, mất "+Num(cost)+" rồi hồi "+Num(heal)+" LP.";
                        return face+". Rút "+draws+" lá"+(cost>0?" và mất "+Num(cost)+" LP.":".");
                    case "Filter":return Plus("Đã bỏ 1 lá và rút "+draws+" lá.",false);
                    case "Fresh":return Plus("Đổi tay thành "+draws+" lá mới.",false);
                    case "Reload":
                        return "Rút "+draws+" lá. Bạn còn "+home.normal+" lần gọi thường.";
                    case "Team":case "Hype":return TeamResult();
                }
                if(j>=0){
                    var old=(move.side==0?us:them).units[j];
                    var u=(move.side==0?home:away).units[j];
                    string name=Name(u.id,18);
                    string stats=Num(u.atk)+" công và "+Num(u.def)+" thủ";
                    switch(card.skill){
                        case "Shell":return Plus(name+" có khiên chặn một lần bị phá.");
                        case "Block":return name+" bị khóa hiệu ứng, còn "+Num(u.atk)+" công.";
                        case "Jam":return Plus(name+" không thể đánh ở lượt tới.");
                        case "Swap":return "Đã đổi sang thế "+(u.guard?"thủ":"công")+" với "+stats+".";
                        case "Revenge":return name+" có "+Num(u.atk)+" công và đánh xuyên thủ.";
                        case "Weak":case "Charge":
                            if(db.cards[u.id].style!="link")return Plus(Unit(u)+" hiện có "+stats+".");
                            goto case "Boost";
                        case "Boost":return Plus(name+" từ "+Num(old.atk)+" lên "+Num(u.atk)+" công.");
                    }
                }
                return Plus("Phép đã có hiệu lực.");
            }

            string ReturnedTarget(int index,int side) =>
                Returned(new Cue{id=index,side=side});

            Cue? Companion()
            {
                foreach(var e in end.cues)if(e.kind=="summon"&&e.side==0&&e.id>=0&&string.IsNullOrEmpty(e.entry))
                    return e;
                return null;
            }

            string Revealed(Cue? partner)
            {
                int n=0;
                for(int i=0;i<away.supports.Length;i++)
                    if(away.supports[i].exposed&&!them.supports[i].exposed)n++;
                string result="Xem "+n+" lá úp, rút "+draws+" lá.";
                if(partner is Cue ally)return result+" Gọi thêm "+Name(ally.id)+".";
                return result+" Bài địch vẫn úp.";
            }

            string Searched()
            {
                // Search appends to our own hand. A paired summon can spend the found
                // card immediately, so inspect multiplicities rather than assuming a slot.
                if(draws==1&&home.hand.Length>0){
                    int last=home.hand[home.hand.Length-1];
                    int before=0,after=0;
                    foreach(int i in us.hand)if(i==last)before++;
                    foreach(int i in home.hand)if(i==last)after++;
                    if(after>before){
                        string text="Lấy "+Name(last)+" từ bộ lên tay.";
                        if(Companion() is Cue ally)
                            return Fit(text+" Gọi thêm "+Name(ally.id)+".",text);
                        return Plus(text,false);
                    }
                }
                if(Companion() is Cue friend)return "Tìm thêm 1 lá và gọi "+Name(friend.id)+" ở thế thủ.";
                return "Tìm được "+draws+" lá từ bộ chính.";
            }

            // Compare the same slots only. Material slots may have been vacated or
            // reused. An old aura disappearing can offset a newly arriving bonus.
            string TeamResult()
            {
                int count=0,lo=int.MaxValue,hi=0,best=-1;
                for(int i=0;i<home.units.Length;i++){
                    var current=home.units[i];
                    var old=us.units[i];
                    if(!Visible(current)||!Visible(old)||current.id!=old.id)continue;
                    if(card.kind=="monster"&&i==move.to)continue;
                    int gain=current.atk-old.atk;
                    if(gain<=0)continue;
                    count++;
                    lo=Math.Min(lo,gain);
                    if(gain>hi){hi=gain;best=i;}
                }
                if(count==0)
                    return Plus("Quái mới bù lại 300 công từ đồng đội đã dùng để gọi.");
                if(count>1&&lo==hi)return Plus(count+" quái của bạn cùng tăng "+Num(hi)+" công.");
                var boosted=home.units[best];
                string name=Name(boosted.id,15);
                if(card.skill=="Rally"&&card.route=="Leader"&&hi==600&&Related(boosted.id))
                    return name+" từ "+Num(us.units[best].atk)+" lên "+Num(boosted.atk)+" công, 300 nhờ cùng chủ đề.";
                if(count>1)return Plus(count+" quái tăng từ "+Num(lo)+" đến "+Num(hi)+" công.");
                return Plus(name+" tăng "+Num(hi)+" công, lên "+Num(boosted.atk)+".");
            }

            string MonsterResult()
            {
                var u=home.units[move.to];
                string power=Num(u.atk)+" công";
                string strength=power+(card.style=="link"?"":", "+Num(u.def)+" thủ");
                var extra=Companion();
                if(card.skill=="Reveal")return Revealed(extra);
                if(card.skill=="Scout"||card.skill=="Recruit"||card.skill=="Archive")return Searched();
                if(extra is Cue partner){
                    string name=Name(partner.id);
                    if(card.skill=="Swarm")return "Gọi thêm "+name+" từ bộ, đặt ở thế thủ.";
                    if(card.skill=="Phoenix")return "Hồi sinh "+name+" từ mộ vào thế thủ.";
                    if(card.route=="Pair"){
                        string pair="Gọi thêm "+name+" ở thế thủ.";
                        if(card.skill=="Signal")return Fit(pair+" Còn "+home.normal+" lần gọi thường.",pair);
                        if(card.skill=="Rally")return "Gọi "+name+" vào thủ và tăng 300 công cho nó.";
                        return Plus(pair);
                    }
                }
                switch(card.skill){
                    case "Highroll":
                        var roll=Event("roll",0);
                        if(roll.HasValue){
                            string die=roll.Value.text.Replace(" • "," ra ");
                            return die+(draws>0?", rút "+draws+" lá.":", thêm 600 công, lên "+Num(u.atk)+".");
                        }
                        break;
                    case "Rally":return TeamResult();
                    case "Signal":return "Đã vào sân. Bạn còn "+home.normal+" lần gọi thường hoặc úp quái.";
                    case "Ward":return Plus("Có "+power+" và khiên chặn một lần bị phá.");
                    case "Draw":return "Đã vào sân với "+power+". Rút "+draws+" lá.";
                    case "Boast":return "Mất "+Num(cost)+" LP, cộng 800 công. Hiện có "+power+".";
                    case "Copy":
                        return u.atk==Strongest().atk?"Công tăng từ "+Num(card.atk)+" lên "+Num(u.atk)+", bằng quái mạnh nhất bên địch.":
                            "Đã có "+power+", cao hơn địch nên không cần sao chép.";
                    case "Burn":return "Địch mất "+Num(damage)+" LP, còn "+Num(away.lp)+" LP.";
                    case "Heal":return "Bạn hồi "+Num(heal)+" LP, hiện có "+Num(home.lp)+" LP.";
                    case "Mute":return "Địch không thể dùng bẫy đến hết lượt này.";
                    case "Pop":
                        if(Event("clean",1) is Cue clean)return Plus("Đã phá "+Name(clean.id)+" ở hàng sau bên địch.");
                        return "Địch mất "+Num(damage)+" LP vì hàng sau trống.";
                    case "Swerve":
                        if(Event("return",1) is Cue bounce)return Returned(bounce);
                        break;
                    case "Backup":case "Cache":
                        if(Event("return",0) is Cue back)return Returned(back);
                        break;
                    case "Chill":case "Drain":case "Pivot":
                        for(int i=0;i<away.units.Length;i++){
                            var a=them.units[i];var b=away.units[i];
                            if(!Visible(a)||!Visible(b)||a.id!=b.id)continue;
                            if(card.skill=="Chill"&&b.frozen&&!a.frozen)
                                return Unit(b)+" không thể đánh ở lượt tới.";
                            if(card.skill=="Pivot"&&a.guard!=b.guard)
                                return Unit(b)+" chuyển sang thế "+(b.guard?"thủ.":"công.");
                            if(card.skill=="Drain"&&a.atk>b.atk)
                                return Unit(b)+" từ "+Num(a.atk)+" xuống "+Num(b.atk)+" công.";
                        }
                        break;
                    case "Squad":return (Count(home)-1)+" đồng đội giúp quái này đạt "+power+".";
                    case "Trend":return "Còn "+home.hand.Length+" lá trên tay. Quái này có "+power+".";
                    case "Comeback":return "Ít LP hơn địch nên tăng 700 công, đạt "+Num(u.atk)+".";
                    case "Solo":return Plus("Đứng một mình nên tăng 500 công, đạt "+Num(u.atk)+".");
                    case "Pact":return "Nhờ đồng đội cùng chủ đề, quái có "+strength+".";
                    case "Guard":
                        if(card.route=="Cover"&&Array.Exists(home.supports,b=>b.id!=-2)&&u.def>=card.def+500)
                            return "Nhờ hàng sau, thủ tăng thêm 500, đạt "+Num(u.def)+".";
                        return "Đứng chắn với "+power+". Địch phải đánh quái chắn trước.";
                    case "Double":return "Được đánh hai lần. Đòn thứ hai giảm 600 công.";
                    case "Plain":return "Vào sân với "+strength+". Không có hiệu ứng.";
                    case "Viral":return "Đang có "+power+". Hạ quái trong giao tranh sẽ thêm 500.";
                    case "Leech":return "Vào sân với "+power+". Gây sát thương LP sẽ hồi 600 LP.";
                    case "Last":return "Có "+power+". Nếu bị phá, địch mất 700 LP.";
                    case "Legacy":return "Có "+power+". Nếu bị phá, bạn rút một lá.";
                    case "Focus":return "Có "+power+". Đầu lượt sau của bạn tăng thêm 250 công.";
                    case "Repost":return "Có "+power+". Bị phá lần đầu sẽ về "+(card.extra?"bộ phụ.":"tay.");
                    case "Ghost":return "Có "+power+". Phép của địch không thể chọn quái này.";
                    case "Thorns":return "Có "+power+". Khi bị tấn công, gây 400 sát thương trước.";
                    case "Trade":return "Có "+power+". Khi bị phá, có thể phá một quái địch yếu.";
                    case "Pierce":return "Có "+power+". Đánh thắng quái thủ sẽ gây sát thương LP.";
                    case "Triple":return "Có "+power+". Khi đánh, tung 3 xu để tăng công.";
                }
                return Plus("Vào sân với "+strength+".");
            }
        }
    }
}
