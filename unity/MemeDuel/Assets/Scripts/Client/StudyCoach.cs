using System;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        bool StudyOpensExtra=>studyPart==StudyPart.Card&&!studyExtra&&Source(Intended)==Zone.Extra;
        bool StudyCommand=>studyPart==StudyPart.Method;
        // Teach the click path with Swole Doge, then the drag path with
        // Cheems. Both inputs stay available throughout the opening.
        bool StudyDragLesson=>studyPart==StudyPart.Card&&!StudyFinding&&Exercise.code=="Q16"&&CurrentStudy.Token=="duo-0";
        bool StudyPhaseCommand=>StudyCommand&&Source(Intended)==Zone.None;
        static ulong StudyBit(Zone zone,int index)
        {
            int bit=zone==Zone.Unit?index:zone==Zone.Hand?index+7:-1;
            return bit>=0&&bit<64?1UL<<bit:0;
        }
        static int StudyCount(ulong mask)
        {
            int n=0;
            while(mask!=0){mask&=mask-1;n++;}
            return n;
        }
        // Point to one specific physical card, even in a hand with duplicates.
        // Other valid materials from this same replay move still work in any order.
        (Zone zone,int side,int index) StudyFocus()
        {
            var m=Intended;
            switch(studyPart){
                case StudyPart.Spell:return (m.reserve?Zone.Back:Zone.Hand,0,m.via);
                case StudyPart.Material:
                    ulong remaining=m.material&~studyPaid;
                    for(int i=0;i<64;i++)if((remaining&(1UL<<i))!=0)
                        return i<7?(Zone.Unit,0,i):(Zone.Hand,0,i-7);
                    throw new InvalidOperationException("Missing lesson material");
                case StudyPart.Destination:
                    return Aim(studyAction) switch{
                        Target.Direct=>(Zone.None,1,-1),
                        Target.Support=>(Zone.Back,m.side,m.to),
                        _=>(Zone.Unit,m.side,m.to)
                    };
                // The pinned reader still needs the owner when the card has
                // no unit slot (e.g. a Pendulum monster placed as a scale).
                case StudyPart.Result:return (Zone.None,0,-1);
                default:return (Source(m),0,StudyOpensExtra?0:m.from);
            }
        }
        bool StudyWants(Zone zone,int side,int index)
        {
            if(StudyCommand||studyPart==StudyPart.Result||StudyOpensExtra)return false;
            if(studyPart==StudyPart.Material)
                return side==0&&(Intended.material&~studyPaid&StudyBit(zone,index))!=0;
            return StudyFocus()==(zone,side,index);
        }
        int StudyPreview()
        {
            if(studyPart==StudyPart.Result||StudyCommand||StudyOpensExtra)return studySource;
            var p=StudyFocus();
            if(p.zone==Zone.None||studyPart==StudyPart.Destination&&Aim(studyAction)!=Target.Unit)return studySource;
            return At(p.zone,p.side,p.index);
        }
        void StudyTap(Zone zone,int side,int index)
        {
            if(!StudyWants(zone,side,index)){
                studySolo=false;
                studyMistake=studyPart switch{
                    StudyPart.Method=>StudyLocation(),
                    StudyPart.Material=>side==0&&(StudyBit(zone,index)&studyPaid)!=0?
                        "Đã chọn lá này. Chọn tiếp các nguyên liệu còn lại.":"Chọn lá có mũi tên vàng để ghép.",
                    StudyPart.Destination=>Aim(studyAction)==Target.Unit?"Chọn lá có mũi tên vàng. Bàn vẫn giữ nguyên.":StudyLocation(),
                    _=>StudyOpensExtra?"Bấm nút vàng trên chồng bài bên trái.":"Chọn lá có mũi tên vàng. Bàn vẫn giữ nguyên."
                };
                return;
            }
            studyMistake=null;
            switch(studyPart){
                case StudyPart.Card:studyPart=StudyPart.Method;break;
                case StudyPart.Spell:StudyMaterials();break;
                case StudyPart.Material:studyPaid|=StudyBit(zone,index);StudyMaterials();break;
                case StudyPart.Destination:ResolveStudy();break;
            }
        }

        string StudyInstruction()
        {
            if(StudyOpensExtra)return "Mở bộ phụ để chọn lá";
            if(StudyCommand||pendingDrop!=null)return "Bấm nút «"+VerbLabel(studyAction)+"»";
            if(StudyDragLesson)return "Kéo "+db.Name(studySource)+" vào ô sáng";
            if(studyPart==StudyPart.Destination){
                if(Aim(studyAction)==Target.Direct)return "Bấm vào linh thú đối thủ";
                if(Aim(studyAction)==Target.Support)return Intended.to==0?"Bấm ô sáng ở đầu bên trái":"Bấm ô sáng ở đầu bên phải";
                if(Aim(studyAction)==Target.Empty)return "Bấm ô chung bên trái";
                return Intended.side==0?"Bấm vào "+db.Name(StudyPreview())+" để cấp khiên":"Bấm vào "+db.Name(StudyPreview())+" để tấn công";
            }
            string name=db.Name(StudyPreview());
            if(studyPart==StudyPart.Material)return "Chọn "+name+" làm nguyên liệu";
            if(studyPart==StudyPart.Spell)return "Chọn phép "+name+" để làm Nghi lễ";
            return "Bấm lá "+name;
        }
        string StudyLocation()
        {
            if(pendingDrop!=null)return Placement(studyAction)?"Chọn lệnh cạnh lá":LifeCost(studyAction);
            if(StudyDragLesson)return "Giữ chuột trái để kéo lá. Thả chuột rồi bấm lệnh hiện ra.";
            if(StudyOpensExtra)return "Bấm nút vàng trên chồng bài bên trái.";
            if(StudyPhaseCommand)return "Bấm nút vàng trong bảng bên phải.";
            if(StudyCommand){
                if(Source(Intended)==Zone.Unit&&Intended.from==2)return "Chọn lệnh cạnh lá";
                return !StudyNeedsTarget&&Aim(studyAction)==Target.Empty?
                    "Nút vàng ở ngay trên lá. Quái sẽ tự vào sân.":"Bấm nút vàng ngay trên lá đã chọn.";
            }
            if(studyPart==StudyPart.Material)return "Nguyên liệu "+(StudyCount(studyPaid)+1)+" / "+StudyCount(Intended.material);
            if(studyPart==StudyPart.Destination){
                return Aim(studyAction) switch{
                    Target.Direct=>"Ngay dưới LP đối thủ",
                    Target.Support=>"Chọn ô hỗ trợ",
                    Target.Empty=>"Giữa hai nửa sân, theo mũi tên vàng.",
                    _=>Intended.side==0?"Chọn quái của bạn":"Chọn quái đối thủ"
                };
            }
            var p=StudyFocus();
            return p.zone switch{
                Zone.Hand=>"Lá thứ "+(p.index+1)+" từ trái, ở mép dưới bàn.",
                Zone.Extra=>"Lá thứ "+(p.index+1)+" từ trái trong bộ phụ.",
                Zone.Unit=>"Chọn quái trên sân",
                _=>"Chọn lá đã úp"
            };
        }
        string StudyDropTip()=>carry?.command!=true&&Placement(studyAction)?
            "Thả vào ô rồi chọn cách ra bài.":Aim(studyAction) switch{
            Target.Direct=>"Đòn này nhắm vào linh thú bên dưới LP đối thủ.",
            Target.Unit=>Intended.side==0?"Chọn quái của bạn":"Chọn quái đối thủ",
            Target.None=>"THẢ ĐỂ KÍCH HOẠT",
            _=>"Thả vào vùng sáng để ra bài. Thả ra ngoài để hủy."
        };

        // The original recording hints describe the old button positions and
        // mandatory slot numbers. Teach why the move matters separately from
        // the current input, using the stable card code and actual replay move.
        string StudyReason()
        {
            if(studyStep==0)return StudyIntroduction;
            switch(Exercise.code){
                case "Q16":return "Bạn đã dùng lần gọi thường. Swole Doge cùng chủ đề với Cheems nên bạn có thể gọi đặc biệt thêm Cheems.";
                case "MM-E1":
                    if(Exercise.verb=="attack")return "Đối thủ hết quái chắn đòn. Toàn bộ sức tấn công sẽ trừ vào LP đối thủ.";
                    return CurrentStudy.key=="trieu-dinh"?CurrentStudy.summary:
                        "Đồng bộ cần một Tuner. Hai mèo cấp 2 và 4 ghép lại vừa đủ cấp 6 của Hoàng Thượng.";
                case "MM-15":return "Hộp Các-tông tăng 300 công và cho Hoàng Thượng một khiên để chịu được một lần bị phá.";
                case "MM-10":return "Dùng mèo 2.200 công để hạ quái 800 công. Giữ mèo 3.200 công cho đòn đánh thẳng.";
                case "MM-09":return Exercise.verb=="attack"?
                    "Chỉ 900 công cũng đủ hạ X6 có 500 công. Đối thủ sẽ mất một mảnh Phong Ấn.":CurrentStudy.summary;
                case "PT20":case "CE1-SV-E1":return "Muốn gọi Xyz hạng 3, hãy chồng hai quái ngửa cùng cấp 3 lên nhau.";
                case "AH-E2":return "Chưa có Link nào chỉ vào ô chính. Gọi Link ở ô chung để mở đường cho đồng đội.";
                case "PK5":return StudyIntroduction;
                case "DD4":return "Thang 1 và 8 cho phép bạn gọi quái cấp 2 đến 7 trong cùng một đợt.";
                case "DD5":case "DD21":return "Gọi từng quái trong khoảng giữa hai thang. Bạn vẫn giữ được lần gọi thường.";
                case "CE1-MM-E1":return "Đòn đầu làm vỡ khiên của Cứu. Đối thủ vẫn mất LP bằng số công chênh lệch.";
                case "MM-E4":return "Cứu đã mất khiên. Đòn thứ hai vừa hạ quái vừa gây thêm sát thương.";
                case "TG-16":return "Bạn vừa gọi thường X4. Dùng phép này để rút một lá và có thêm một lần gọi thường.";
                case "X3":return "Bạn còn thiếu X6. Khi vào sân, X3 có thể lấy mảnh cuối từ bộ bài.";
            }
            if(Exercise.verb=="end"&&Board.turn==1)return "Lượt đầu chưa được tấn công. Bạn đã có quái và khiên để đón lượt đối thủ.";
            if(Exercise.verb=="battle")return "Cần hai đòn để hạ Cứu có khiên. Hãy giữ đòn yếu nhất cho X6.";
            return Exercise.goal;
        }
    }
}
