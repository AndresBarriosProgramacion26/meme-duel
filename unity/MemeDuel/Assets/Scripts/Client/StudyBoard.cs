using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        static ulong StudyBit(Zone zone,int index)
        {
            int bit=zone==Zone.Unit?index:zone==Zone.Hand?index+7:-1;
            return bit>=0&&bit<64?1UL<<bit:0;
        }
        bool StudyWants(Zone zone,int side,int index)
        {
            var m=Intended;
            switch(studyPart){
                case StudyPart.Card:return side==0&&Source(m)==zone&&m.from==index;
                case StudyPart.Spell:return side==0&&zone==(m.reserve?Zone.Back:Zone.Hand)&&m.via==index;
                case StudyPart.Material:return side==0&&(m.material&~studyPaid&StudyBit(zone,index))!=0;
                case StudyPart.Destination:
                    var aim=Aim(studyAction);
                    if(aim==Target.Direct)return zone==Zone.None&&side==1;
                    if(m.to!=index)return false;
                    if(aim==Target.Empty)return zone==Zone.Unit&&(side==0||index>=5);
                    if(aim==Target.Support)return zone==Zone.Back&&side==m.side;
                    if(aim==Target.Unit)return zone==Zone.Unit&&side==m.side;
                    return false;
                default:return false;
            }
        }
        void StudyTap(Zone zone,int side,int index)
        {
            if(!StudyWants(zone,side,index)){
                studyMistake=studyPart switch{
                    StudyPart.Method=>"Hãy chọn thao tác ở bảng bên phải trước.",
                    StudyPart.Spell=>"Chọn lá phép Nghi lễ trên tay để thực hiện cách gọi này.",
                    StudyPart.Material=>(StudyBit(zone,index)&studyPaid)!=0?"Đã chọn lá này. Chọn tiếp các nguyên liệu còn lại.":
                        "Hãy đối chiếu các quái đang ngửa với điều kiện ghi trên lá cần gọi.",
                    StudyPart.Destination=>Aim(studyAction)==Target.Direct?"Đòn này nhắm vào linh thú bên dưới LP đối thủ.":
                        "Bài tập cần đúng ô để khớp nước tiếp theo. Bật gợi ý để xem ô cần chọn.",
                    _=>Source(Intended)==Zone.Extra?"Lá cần gọi nằm trong Bộ phụ. Hãy mở Bộ phụ ở bên phải.":
                        "Hãy tìm đúng lá và vị trí trong mục tiêu. Bấm chuột phải vào lá để đọc thêm."
                };
                return;
            }
            studyMistake=null;studyExtra=false;
            switch(studyPart){
                case StudyPart.Card:studyPart=StudyPart.Method;break;
                case StudyPart.Spell:StudyMaterials();break;
                case StudyPart.Material:studyPaid|=StudyBit(zone,index);StudyMaterials();break;
                case StudyPart.Destination:ResolveStudy();break;
            }
        }
        static string StudyTag(Zone zone,int index)=>zone==Zone.Unit&&index>=5?index==5?"CHUNG TRÁI":"CHUNG PHẢI":
            zone==Zone.Back?"HỖ TRỢ "+(index+1):"Ô "+(index+1);
        string StudyPrompt()
        {
            var m=Intended;
            switch(studyPart){
                case StudyPart.Card:
                    return Source(m) switch{
                        Zone.Extra=>studyExtra?"Chọn lá trong bộ phụ":"Mở bộ phụ để chọn lá",
                        Zone.Unit=>"Chọn quái trên sân",Zone.Back=>"Chọn lá đã úp",
                        _=>"Chọn lá trên tay"};
                case StudyPart.Method:return "Chọn thao tác";
                case StudyPart.Material:return "Chọn từng nguyên liệu";
                case StudyPart.Spell:return "Chọn phép Nghi lễ";
                case StudyPart.Destination:return Aim(studyAction) switch{
                    Target.Direct=>"Bấm vào linh thú đối thủ",Target.Unit=>m.side==1?"Chọn quái đối thủ":"Chọn quái của bạn",
                    Target.Support=>"Chọn ô hỗ trợ",_=>"Chọn ô đặt quái"};
                default:return "Hoàn tất bước "+(studyStep+1);
            }
        }
        void StudyBoard()
        {
            if(stage.Busy||waitingForSeal){
                stage.DrawPrints();
                if(!stage.FullOverlay&&!stage.Spotlight){Life(0);Life(1);}
                if(Button(R(1353,830,220,45),"Bỏ qua hiệu ứng",null,true,16))SkipStudyAnimation();
                return;
            }
            stage.DrawPrints();
            Life(0);Life(1);
            if(Button(R(22,24,170,47),"Danh sách bài",null,true,16)){StudyBack();return;}
            if(Button(R(202,24,110,47),"Tập lại",null,true,16)){StartStudy(0);return;}
            var l=CurrentStudy;
            var tone=StudyColor;
            bool result=studyPart==StudyPart.Result;
            Border(R(22,86,290,402),Panel,Thin,12);
            Text(R(42,102,242,28),"BÀI "+(studyPick+1).ToString("00")+"    /    BƯỚC "+(studyStep+1)+" TRÊN "+l.turns.Length,15,tone,Face.Bold);
            Text(R(42,138,250,40),l.title,23,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,14);
            for(int i=0;i<l.turns.Length;i++){
                float span=249f/l.turns.Length;
                Box(R(42+span*i,192,span-5,5),i<studyStep||result&&i==studyStep?tone:i==studyStep?Sun:Card,2);
            }
            Text(R(42,215,252,30),result?"KẾT QUẢ":"MỤC TIÊU",15,result?Mint:Sun,Face.Bold);
            Para(R(42,251,249,154),result?Exercise.result:Exercise.goal,20,Ivory,Face.Bold,16);
            if(result){
                if(Button(R(41,416,250,52),studyStep+1==l.turns.Length?"XEM TỔNG KẾT":"BƯỚC TIẾP THEO",tone,true,17,true)){
                    AdvanceStudy();return;
                }
            }else if(Button(R(41,416,250,52),studyHint?"Ẩn gợi ý  [H]":"Hiện gợi ý  [H]",null,true,17)){
                studyHint=!studyHint;studyMistake=null;
            }
            Border(R(525,21,552,51),Fade,Thin,11);
            Mid(R(538,24,526,44),"Lượt "+Board.turn+"    /    "+(Board.active==0?"Bạn":"Đối thủ")+"    /    "+Phase(Board.phase),19,Ivory);
            if(!result&&StudyTools())return;
            if(StudyCards(result))return;
            StudyField(result);
        }
        bool StudyTools()
        {
            var m=Intended;
            var src=Source(m);
            bool extra=studyPart==StudyPart.Card&&src==Zone.Extra;
            bool method=studyPart==StudyPart.Method;
            Border(R(1294,399,286,475),Panel,Thin,12);
            Text(R(1313,415,250,27),"THAO TÁC",15,StudyColor,Face.Bold);
            Text(R(1312,446,250,36),StudyPrompt(),21,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,14);
            if(extra){
                if(Button(R(1312,496,250,52),studyExtra?"Xem bài trên tay":"Mở bộ phụ",Sky,true,17)){
                    studyExtra=!studyExtra;studyMistake=null;return true;
                }
            }else if(method){
                var action=R(1312,496,250,52);
                if(src!=Zone.None&&HoldCard(action,src,0,m.from,packet.source[studyAction],false,true))return true;
                if(Button(action,VerbLabel(studyAction),StudyColor,true,17)){PickStudyMethod();return true;}
            }else{
                string detail=src==Zone.None?"":db.Name(packet.source[studyAction]);
                if(studyPart==StudyPart.Spell)detail=db.Name(Board.sides[0].hand[m.via]);
                if(studyPart==StudyPart.Material)detail=studyHint?Cost(studyAction):"Chọn từng lá trên sân";
                if(studyPart==StudyPart.Card&&(!extra||studyExtra))detail+="\nBấm lá hoặc kéo đến đích";
                if(studyPart==StudyPart.Destination&&studyHint)
                    detail=Aim(studyAction)==Target.Direct?"Ngay dưới LP đối thủ":StudyTag(Aim(studyAction)==Target.Support?Zone.Back:Zone.Unit,m.to);
                Para(R(1313,495,246,67),detail,18,Sky,Face.Bold,14);
            }
            Box(R(1313,573,245,1),Thin);
            Text(R(1313,589,246,27),studyMistake!=null?"THỬ LẠI":studyHint?"GỢI Ý":"TỰ THỰC HÀNH",15,Sun,Face.Bold);
            string message=studyMistake??(studyHint?Exercise.hint:
                "Bật gợi ý để đánh dấu lá và ô cần chọn. Bấm chuột phải để xem chi tiết lá.");
            Para(R(1313,622,246,159),message,18,Pale,Face.Plain,15);
            if(Button(R(1312,802,250,48),"Chọn lại bước này",null,true,16)){ResetStudyChoice();return true;}
            return false;
        }
        bool StudyCards(bool result)
        {
            var zone=studyExtra?Zone.Extra:Zone.Hand;
            var ids=studyExtra?Board.sides[0].extra:Board.sides[0].hand;
            if(ids.Length==0)return false;
            float pitch=Math.Min(90f,906f/ids.Length);
            float w=Math.Min(79,pitch-7),h=w*Prints.FaceH/Prints.FaceW;
            float x=800-ids.Length*pitch*.5f;
            for(int i=0;i<ids.Length;i++){
                if(zone==Zone.Hand&&HiddenByDrag(i))continue;
                bool wanted=StudyWants(zone,0,i);
                bool lit=wanted&&studyHint;
                var r=R(x+i*pitch+(pitch-w)/2,886-h,w,h);
                if(lit&&!profile.reduced)r.y-=1;
                bool over=Hot(r);
                if(lit||over)Border(Inset(r,-4),Ink,lit?Mint:Sky,9,2.5f);
                prints.DrawFace(r,ids[i],6);
                if(studyExtra||over||lit){
                    var tag=R(r.center.x-Math.Min(50,pitch*.49f),r.yMax-26,Math.Min(100,pitch-2),24);
                    Box(tag,lit?Mint:Panel,5);
                    Mid(tag,db.cards[ids[i]].original.code,15,lit?Ink:Ivory,Face.Bold,10);
                }
                if(!result&&HoldCard(r,zone,0,i,ids[i]))return true;
                if(Hit(r,null,false,1)){Inspect(ids[i]);return true;}
                if(!result&&Hit(r,"Chọn "+zone+" "+i)){StudyTap(zone,0,i);return true;}
            }
            Border(R(168,837,142,40),Panel,Thin,8);
            Mid(R(168,837,142,40),studyExtra?"BỘ PHỤ":"TRÊN TAY",16,Pale);
            return false;
        }
        void StudyField(bool result)
        {
            bool direct=StudyWants(Zone.None,1,-1);
            if(direct){
                var pet=R(1290,145,246,232);
                if(studyHint||Hot(pet)){
                    Border(R(pet.x,pet.yMax-36,pet.width,36),Panel,Sun,6);
                    Mid(R(pet.x,pet.yMax-36,pet.width,36),"ĐÁNH TRỰC TIẾP",16,Sun);
                }
                if(Hit(pet,"Chọn linh thú")){StudyTap(Zone.None,1,-1);return;}
            }
            foreach(var s in stage.slots){
                if(s.zone!=Zone.Unit&&s.zone!=Zone.Back&&s.zone!=Zone.Extra)continue;
                var r=stage.Bounds(s);
                bool openPile=!result&&s.zone==Zone.Extra&&s.side==0&&Source(Intended)==Zone.Extra&&studyPart==StudyPart.Card;
                bool wanted=s.zone==Zone.Extra?openPile:StudyWants(s.zone,s.side,s.index);
                bool paid=!result&&s.side==0&&(studyPaid&StudyBit(s.zone,s.index))!=0;
                bool lit=studyHint&&wanted;
                bool over=Hot(r)&&!result;
                stage.Light(s,lit||paid,over);
                if(lit||over||paid){
                    var c=paid?Sun:lit?Mint:Sky;
                    Box(R(r.x,r.y,4,r.height),c,2);Box(R(r.xMax-4,r.y,4,r.height),c,2);
                    Box(R(r.x,r.y,r.width,4),c,2);Box(R(r.x,r.yMax-4,r.width,4),c,2);
                    var tag=R(r.center.x-55,r.y-14,110,25);
                    Box(tag,c,5);
                    Mid(tag,paid?"ĐÃ CHỌN":s.zone==Zone.Extra?"BỘ PHỤ":StudyTag(s.zone,s.index),14,Ink);
                }
                if(s.zone==Zone.Unit&&s.occupied){
                    var u=Board.sides[s.side].units[s.index];
                    var stat=R(r.center.x-52,r.yMax-19,104,24);
                    Box(stat,Ink,5);
                    string power=u.hidden?"THỦ ÚP":u.atk+" / "+(db.cards[u.id].style=="link"?"L"+db.cards[u.id].level:u.def.ToString());
                    Mid(stat,power,16,u.hidden?Pale:u.guard?Sky:Sun,Face.Count,11);
                }
                if(s.occupied&&s.id>=0&&s.zone!=Zone.Extra&&(s.side==0||!s.concealed)&&Hit(r,null,false,1)){Inspect(s.id);return;}
                if(!result&&s.occupied&&s.zone!=Zone.Extra&&HoldCard(r,s.zone,s.side,s.index,s.id))return;
                if(!result&&Hit(r,"Ô "+s.zone+" "+s.side+" "+s.index)){
                    if(openPile){studyExtra=true;studyMistake=null;}
                    else StudyTap(s.zone,s.side,s.index);
                    return;
                }
            }
        }
    }
}
