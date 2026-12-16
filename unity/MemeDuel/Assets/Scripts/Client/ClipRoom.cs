using System;
using System.Collections;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        ClipPreview clipDraft;
        bool dragCue,fromClipRoom,clipFromLibrary;
        void OpenClipRoom()
        {
            // Returning from the six-piece replay keeps the original card and any deck draft.
            if(page==Place.Library)clipFromLibrary=true;
            Change(Place.ClipRoom);
            clipDraft=new ClipPreview(transform,stage.CheckSelectedClip);
            if(!stage.PrintsOnly)clipDraft.Load(approved:stage.Selection);
        }
        void CloseClipRoom()
        {
            clipDraft?.Dispose();
            clipDraft=null;
            dragCue=false;
        }
        IEnumerator PickClip()
        {
            picking=true;
            var draft=clipDraft;
            yield return null;
            try{
                if(clipDraft==draft&&draft!=null&&!isAudit){
                    string file=ImageFile.Choose("X1",true);
                    if(!string.IsNullOrEmpty(file))draft.Load(file);
                }
            }catch(Exception){Tell("Dùng Dán đường dẫn để mở MP4 trên máy.");}
            finally{picking=false;}
        }
        void PasteClip(string path)
        {
            if(string.IsNullOrWhiteSpace(path)||path.Length>32767){Tell("Hãy sao chép đường dẫn của một tệp MP4.");return;}
            clipDraft.Load(path.Trim().Trim('"'));
        }
        async void UseClip()
        {
            var draft=clipDraft;
            var choice=await draft.Confirm();
            if(page!=Place.ClipRoom||clipDraft!=draft||choice==null)return;
            stage.Selection=choice;stage.PrintsOnly=false;
            if(profile.reduced){Tell("Đã áp dụng. Tắt Giảm chuyển động trong Tùy chọn khi muốn xem cả cảnh.",6);return;}
            if(overlay!=Overlay.None){Tell("Đã áp dụng clip X1 cho lần mở game này.");return;}
            try{TrySealReplay();}
            catch(Exception){Tell("Chưa phát được cảnh Phá Phong Ấn.");}
        }
        void TrySealReplay()
        {
            int index=Array.FindIndex(reel.clips,c=>c?.key=="seal");
            if(index<0){Tell("Bản này thiếu cảnh Phá Phong Ấn.");return;}
            bool returnToClip=page==Place.ClipRoom;
            PlayClip(index);
            fromClipRoom=returnToClip&&page==Place.Arena;
        }
        void ClipKeys()
        {
            var view=clipDraft;
            if(picking||view==null||view.Probing||dragCue||!view.Ready)return;
            if(Input.GetKeyDown(KeyCode.Space))view.Toggle();
            if(Input.GetKeyDown(KeyCode.LeftArrow))view.Step(-1);
            if(Input.GetKeyDown(KeyCode.RightArrow))view.Step(1);
            if(Input.GetKeyDown(KeyCode.Home))view.Seek(0);
            if(Input.GetKeyDown(KeyCode.End))view.Seek(view.Length);
        }
        static string ClockLabel(double seconds)
        {
            int ms=(int)Math.Min(int.MaxValue,Math.Round(seconds*1000));
            return (ms/60000).ToString("00")+":"+(ms/1000%60).ToString("00")+","+(ms%1000).ToString("000");
        }

        void ClipRoom()
        {
            var v=clipDraft;
            Header("CĂN CLIP X1");
            if(v==null||v!=clipDraft)return;
            bool busy=picking||v.Probing;
            bool loaded=v.Ready,playing=v.Playing;
            string state=stage.ClipUnavailable?"Clip không khả dụng · Dùng sáu lá":
                stage.Selection!=null?"Đã chọn mốc "+ClockLabel(stage.Selection.Cue()/1000.0):
                stage.PrintsOnly?"Đang dùng sáu lá":"Chỉ trên máy này";
            Right(R(780,43,433,45),state,17,stage.ClipUnavailable?Sun:Mint);
            var canvas=R(49,142,968,545);
            Border(canvas,C(0x060d24),Thin,13);
            var tex=v.Picture;
            if(tex&&tex.width>0&&tex.height>0){
                var rotation=v.Source.Rotation;
                rotation.Draw(rotation.Fit(Inset(canvas,3),tex),tex,null,9);
                if(!busy&&v.Stable&&Hit(canvas,"Phát hoặc dừng",true))v.Toggle();
            }else{
                bool privateArt=false;
                for(int i=0;i<6;i++){
                    int id=MemeSource.FragmentId(db,i);
                    float u=i-2.5f;
                    var rect=R(533+134*u-83,224+u*u*10,166,267);
                    var save=GUI.matrix;
                    G.Rotate(7*u,rect.center);
                    Box(Inset(rect,-3),Ink,13);
                    Picture(rect,prints.Get(id),null,10);
                    privateArt|=prints.PrivateArt(id);
                    GUI.matrix=save;
                }
                Mid(R(103,558,865,56),busy?"Đang mở clip…":"Sáu mảnh của Kẻ Nhảy Múa",29,Ivory,Face.Smash);
                Mid(R(99,609,873,38),privateArt?"Có ảnh riêng. Vào Gốc meme để xem bản đi kèm.":"Chọn MP4 để xem và căn nhịp cú đánh.",19,privateArt?Sun:Pale);
            }
            if(loaded)ClipRuler(v,busy);
            else{
                Border(R(49,707,968,144),Panel,Thin,12);
                Text(R(81,727,900,43),"Cảnh Phá Phong Ấn",25,Sun,Face.Smash);
                Para(R(81,777,872,61),"Sáu lá tụ lại trước. Khi có clip, đoạn phim xuất hiện ở giữa, rồi đến đòn kết thúc ở giây thứ 8. Bạn có thể thử ngay với sáu lá trong kho.",17,Pale,Face.Bold);
            }
            Border(R(1040,142,510,710),Panel,Thin,14);
            Racing(1075,185,15,Sun);
            Text(R(1119,161,395,44),"PHONG ẤN    /    X1 – X6",16,Sun,Face.Bold);
            Text(R(1073,204,452,58),"Vũ Công Người Brazil",30,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,20);
            Para(R(1074,270,438,72),loaded?
                "Dừng đúng lúc ra đòn. Dùng hai phím mũi tên để chỉnh từng khung hình.":
                "Chọn clip gốc có đúng nhân vật trên lá X1. Sáu ảnh bài vẫn được giữ nguyên.",18,Pale,Face.Plain,16);
            if(Button(R(1074,352,203,54),loaded?"Đổi MP4":"Chọn MP4",loaded?(Color?)null:Mint,!busy,19)){
                v.Pause();StartCoroutine(PickClip());
            }
            if(Button(R(1290,352,224,54),"Dán đường dẫn",null,!busy,17)){
                v.Pause();if(!isAudit)PasteClip(GUIUtility.systemCopyBuffer);
            }
            Text(R(1074,419,442,36),loaded?v.Format:"MP4 H.264   /   Tối đa 1080p và 64 MiB",16,Mute,Face.Plain,TextAnchor.MiddleLeft,false,13);
            Box(R(1074,473,440,2),Thin);
            if(!string.IsNullOrEmpty(v.Error)){
                Para(R(1074,498,445,99),v.Error,18,C(0xffac99),Face.Bold,15);
            }else if(loaded){
                Text(R(1074,489,250,40),"Cú đánh trong clip",18,Pale,Face.Bold);
                Right(R(1312,481,201,56),ClockLabel(v.Position),29,Sun,Face.Count);
                bool early=v.Mark<SealSource.MinMs;
                string info=early?"Chọn từ giây 0,30 để thấy đủ nhịp lấy đà.":playing?"Bấm phím cách để dừng ở khoảnh khắc muốn dùng.":
                    "Dùng từ "+ClockLabel(Math.Max(0,v.Position-SealSource.MaxLead))+" đến "+ClockLabel(Math.Min(v.Length,v.Position+SealSource.Tail))+".";
                Para(R(1074,545,444,54),info,17,early?Sun:Pale,Face.Plain,15);
            }else{
                Text(R(1074,492,446,34),"Bạn có thể thử với bản in",19,Ivory,Face.Bold);
                Para(R(1074,537,443,60),"Bỏ qua bước chọn clip để xem cả sáu mảnh trong một ván đã đấu.",17,Pale);
            }
            if(stage.Selection!=null&&!loaded&&!busy){
                string reopen=stage.ClipUnavailable?"Thử lại clip đã chọn":"Mở lại clip đang dùng";
                if(Button(R(1074,615,440,58),reopen,Sun,true,19,true))v.Load(approved:stage.Selection);
            }else if(loaded){
                if(Button(R(1074,615,440,58),playing?"Dừng để chọn cú đánh":profile.reduced?"Áp dụng clip":"Áp dụng và xem",Sun,!busy&&(playing||v.Usable),21,!playing)){
                    if(playing)v.Pause();else UseClip();
                    return;
                }
            }else if(Button(R(1074,615,440,58),profile.reduced?"Tùy chọn chuyển động":"Xem Phá Phong Ấn",Sun,!busy,20,true)){
                if(profile.reduced){Pop(Overlay.Options);return;}
                TrySealReplay();return;
            }
            if(Button(R(1074,689,440,46),loaded||stage.Selection!=null?"Chỉ dùng sáu lá":clipFromLibrary?"Về gốc meme":"Về sân khấu",null,!busy,16)){
                if(loaded||stage.Selection!=null){
                    stage.Selection=null;stage.PrintsOnly=true;
                    CloseClipRoom();OpenClipRoom();
                }else Back();
                return;
            }
            if(loaded&&v.HasSound){
                if(Button(R(1074,751,211,50),v.Listen?"Tắt tiếng clip":"Bật tiếng clip",v.Listen?Mint:(Color?)null,!busy,17))v.ToggleSound();
                string info=audioBus.ClipGain<=0?"Hiệu ứng âm thanh đang tắt.":v.Listen?"Theo âm lượng hiệu ứng.":"Chỉ nghe âm của game.";
                Para(R(1302,749,216,56),info,16,Pale,Face.Plain,14);
                Text(R(1074,807,443,31),profile.reduced?"Đang giảm chuyển động.":"Chỉ áp dụng trên máy này đến khi thoát.",15,Mute);
            }else{
                string hint=profile.reduced?"Giảm chuyển động đang bật. Hãy tắt trong Tùy chọn nếu bạn muốn xem cảnh thắng.":
                    loaded?"Không có tiếng clip khả dụng. Game vẫn phát nhạc và hiệu ứng.":"Mặc định tắt tiếng clip. Lựa chọn chỉ có hiệu lực trên máy này đến khi thoát.";
                Para(R(1074,762,440,70),hint,16,Mute,Face.Plain,14);
            }
        }

        void ClipRuler(ClipPreview v,bool busy)
        {
            double t=v.Position;
            Text(R(53,699,264,46),ClockLabel(t)+"   /   "+ClockLabel(v.Length),24,Ivory,Face.Count);
            Right(R(463,700,549,45),v.Stable?"Vùng xanh là đoạn sẽ phát":"Đang tìm khung hình…",16,Mute);
            var r=R(58,745,950,43);
            float Portion(double s)=>Mathf.Clamp01((float)(s/v.Length))*r.width;
            float x=r.x+Portion(t),from=r.x+Portion(t-SealSource.MaxLead),to=r.x+Portion(t+SealSource.Tail);
            float mid=r.center.y;
            Box(R(r.x,mid-5,r.width,10),Card,6);
            Box(R(from,mid-5,to-from,10),Mint,4);
            for(int i=0;i<=20;i++)Box(R(r.x+i*r.width/20-1,mid-6,2,12),C(0x050e25,.46f));
            Box(R(x-3,mid-14,6,28),Sun,2);
            Diamond(x,mid,Hot(r)||dragCue?12:10,Sun);
            var e=Event.current;
            if(busy||Block||e.type==EventType.Ignore)dragCue=false;
            else if(Hit(r,"Căn thời điểm",true)){
                dragCue=!Probe.HasValue;
                v.Seek((Mouse.x-r.x)/r.width*v.Length);
            }else if(dragCue&&(e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){
                v.Seek((Mouse.x-r.x)/r.width*v.Length);
                if(e.type==EventType.MouseUp)dragCue=false;
                e.Use();
            }
            if(Button(R(50,798,175,52),v.Playing?"Tạm dừng":"Phát",Mint,!busy&&v.Stable,18))v.Toggle();
            if(Button(R(237,798,180,52),"Lùi 1 khung",null,!busy&&t>0,16))v.Step(-1);
            if(Button(R(429,798,185,52),"Tới 1 khung",null,!busy&&!v.AtEnd,16))v.Step(1);
            if(Button(R(627,798,187,52),"Lùi 1 giây",null,!busy&&t>0,16))v.Seek(t-1);
            if(Button(R(826,798,188,52),"Tới 1 giây",null,!busy&&!v.AtEnd,16))v.Seek(t+1);
        }
    }
}
