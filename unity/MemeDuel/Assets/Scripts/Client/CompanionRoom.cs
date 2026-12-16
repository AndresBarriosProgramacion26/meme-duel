using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using static MemeDuel.DuelStage;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        bool mateHeld,mateDragged;
        Vector2 mateStart,mateAngles;

        void CycleMate(int direction)
        {
            int offset=stage.GroupStart;
            TryMate(offset+(stage.studioIndex-offset+direction+4)%4);
        }
        void TryMate(int i)
        {
            spinPet=mateHeld=false;
            stage.spin=0;stage.studioIndex=i;
            CueMate(i,"tap");
        }
        void CueMate(int i,string cue)
        {
            if(stage.Outfit)return;
            stage.Preview(i,cue);
            float x=stage.CloseMate?0:(stage.StudioPos(i).x-800)/800;
            if(cue=="damage")audioBus.Cue("companion",i);
            else if(cue=="summon"||cue=="win"||cue=="tap")audioBus.MateCue(i,x);
            else audioBus.StandCue(stage.SampleStyle(i),x);
        }
        void Equip(int i,bool full)
        {
            if(full)profile.skin=i-DuelFamiliar.Originals;
            if(stage.CloseMate&&i>=DuelFamiliar.Originals)stage.MatchStand(!full);
            profile.familiar=i;
            CueMate(i,"win");
            Apply();if(!SaveProfile())return;
            Tell(full?"Đã trang bị cả sân và linh thú.":"Đã chọn "+Names[i]+".",2.25f);
        }
        void TryStand(int i)
        {
            stage.TapSample(i);
            audioBus.StandCue(stage.SampleStyle(i),stage.CloseMate?0:(stage.StudioPos(i).x-800)/800);
        }
        void DragMate(Vector2 cursor)
        {
            var offset=cursor-mateStart;
            if(!mateDragged&&offset.sqrMagnitude<DragThresholdSq)return;
            mateDragged=true;spinPet=false;
            stage.AimMate(mateAngles.x+offset.x*.46f,mateAngles.y-offset.y*.21f);
        }
        void CloseGesture(int which)
        {
            var rect=R(405,123,790,560);
            var ev=Event.current;
            bool available=Hot(rect)&&!Consumed;
            if(Probe.HasValue){
                if(available&&Hit(rect,"Thử "+Names[which],true)){
                    if(stage.OnSampleStand(which,Mouse))TryStand(which);
                    else CueMate(which,"tap");
                }
                return;
            }
            if(!Inside||Block||ev.type==EventType.Ignore||ev.type==EventType.MouseLeaveWindow)mateHeld=false;
            if(mateHeld&&ev.type==EventType.MouseDrag&&ev.button==0){
                DragMate(Mouse);ev.Use();ConsumePointer();
            }else if(mateHeld&&ev.rawType==EventType.MouseUp&&ev.button==0){
                DragMate(Mouse);
                if(!mateDragged&&available){
                    if(stage.OnSampleStand(which,Mouse))TryStand(which);
                    else CueMate(which,"tap");
                }
                mateHeld=false;
                if(ev.type!=EventType.Used)ev.Use();
                ConsumePointer();
            }else if(ev.type==EventType.MouseDown&&ev.button==0&&available){
                mateStart=Mouse;mateAngles=new Vector2(stage.spin,stage.MateElevation);
                mateHeld=true;mateDragged=false;ev.Use();ConsumePointer();
            }
        }

        static bool MateAction(Rect target,string label,string sub,Color color,bool chosen)
        {
            var r=target;
            if(Hot(target)&&!chosen)r.y-=2;
            var ink=chosen?color:Ink;
            Border(r,chosen?Color.Lerp(Ink,color,.075f):color,Hot(target)?Ivory:color,9);
            float x=r.x+21,w=r.width-66;
            Text(R(x,r.y+4,w,29),label,20,ink,Face.Smash,TextAnchor.MiddleLeft,false,13);
            Text(R(x,r.y+32,w,23),sub,15,chosen?Ivory:Ink,Face.Bold,TextAnchor.MiddleLeft,false,11);
            if(chosen)Diamond(r.xMax-27,r.center.y,12,ink);
            else Chevron(new Vector2(r.xMax-27,r.center.y),1,ink,10);
            return !chosen&&Hit(target,label);
        }
        void Wardrobe()
        {
            Header("LINH THÚ",true);
            if(page!=Place.Mascots)return;
            int which=stage.studioIndex;
            bool pack=which>=DuelFamiliar.Originals;
            bool single=stage.CloseMate;
            int style=stage.SampleStyle(which);
            if(Tab(R(50,147,161,48),"Ban đầu",!pack)&&pack){
                TryMate(profile.familiar<DuelFamiliar.Originals?profile.familiar:0);return;
            }
            if(Tab(R(221,147,161,48),"Bộ sân",pack)&&!pack){
                TryMate(profile.familiar>=DuelFamiliar.Originals?profile.familiar:PackPet(profile.skin));return;
            }
            if(!stage.Outfit&&Button(R(1303,146,244,49),single?"Về danh sách":"Xem gần",null,true,17,true)){
                mateHeld=spinPet=false;stage.InspectMate(!single);return;
            }
            if(single){
                CloseGesture(which);
                var badge=Pet(which);
                Border(R(1210,225,335,435),C(0x0a1734,.95f),C(0x344e78),15);
                Box(R(1240,249,48,5),badge,2);
                Text(R(1240,265,275,63),Names[which].ToUpperInvariant(),39,badge,Face.Smash,TextAnchor.MiddleLeft,false,22);
                Text(R(1240,335,275,85),PetNotes[which],18,Ivory,Face.Plain,TextAnchor.UpperLeft,true,13);
                Box(R(1240,425,275,2),Thin);
                if(pack){
                    if(Tab(R(1227,442,143,41),"Theo bộ",!stage.FieldStand))stage.MatchStand(false);
                    if(Tab(R(1379,442,148,41),"Sân của bạn",stage.FieldStand))stage.MatchStand(true);
                }else Text(R(1239,442,276,41),"Bệ trưng bày",17,Pale,Face.Bold);
                Text(R(1240,492,276,36),FieldName(style),20,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,13);
                Text(R(1240,529,276,35),StandName(style),17,Pale,Face.Plain,TextAnchor.MiddleLeft,false,13);
                if(Button(R(1236,586,283,48),"Thử bệ",null,true,17))TryStand(which);
                if(Button(R(50,577,332,46),stage.MateElevation<34?"Góc trên sân":"Góc mặc định",null,true,16)){
                    spinPet=false;stage.AimMate(0,stage.MateElevation<34?60:14.3f);
                }
                Mid(R(50,625,332,48),"Kéo để xoay góc nhìn",16,Pale,Face.Bold,12);
                Mid(R(511,139,578,48),"Bấm vào linh thú hoặc bệ để thử",17,Pale,Face.Bold,12);
            }else{
                Mid(R(410,123,780,61),(stage.Outfit?HeroNames[which]:Names[which]).ToUpperInvariant(),41,Pet(which),Face.Smash);
                Mid(R(388,181,824,36),stage.Outfit?"Mẫu trưng bày 3D của "+Names[which]:PetNotes[which],18,Ivory,Face.Plain,12);
                if(!stage.Outfit)Mid(R(1192,198,355,43),"Bấm vào linh thú hoặc bệ để thử",15,Pale,Face.Bold,12);
            }
            for(int slot=0;slot<4;slot++){
                int i=slot+stage.GroupStart;
                float x=single?216:stage.Outfit?344+slot*304:stage.StudioPos(i).x;
                if(!single&&!stage.Outfit&&Hit(R(x-164,239,328,363),"Thử "+Names[i],true)){
                    if(stage.OnSampleStand(i,Mouse))TryStand(i);
                    else TryMate(i);
                    return;
                }
                Rect chip=single?R(50,246+slot*79,332,61):R(x-127,613,254,43);
                string label=Names[i]+(i==profile.familiar?"   • Đang dùng":"");
                if(Tab(chip,label,which==i)){TryMate(i);return;}
                if(!single&&!stage.Outfit)
                    Mid(R(x-158,656,316,31),pack?FieldName(i-DuelFamiliar.Originals):StandName(style),15,
                        which==i?Pet(i):Pale,Face.Bold,12);
            }
            Box(R(48,691,1500,2),Thin);
            if(!stage.Outfit){
                if(Arrow(R(50,710,50,49),-1))petCue=(petCue+Motions.Length-1)%Motions.Length;
                if(Button(R(108,710,211,49),CueNames[petCue],null,true,17))CueMate(which,Motions[petCue]);
                if(Arrow(R(327,710,50,49),1))petCue=(petCue+1)%Motions.Length;
            }else Mid(R(50,710,327,49),"TRANG PHỤC 3D",19,Pale);
            if(Button(R(391,710,172,49),spinPet?"Dừng xoay":"Xoay 360°",null,!profile.reduced))spinPet=!spinPet;
            if(pack){
                int ownStyle=which-DuelFamiliar.Originals;
                bool equipped=profile.familiar==which&&profile.skin==ownStyle;
                string setName=Names[which]+"   ·   "+DuelLanguage.Display(FieldName(ownStyle));
                if(MateAction(R(577,706,454,59),equipped?"Đang dùng trọn bộ":"Dùng trọn bộ",setName,Sun,equipped)){
                    Equip(which,true);return;
                }
            }else if(Button(R(577,707,454,55),stage.Outfit?"Bốn linh thú":"Xem trang phục 3D")){
                mateHeld=spinPet=false;stage.ShowOutfit(!stage.Outfit);
            }
            bool chosen=which==profile.familiar;
            string sole=chosen?DuelLanguage.Display(FieldName(profile.skin))+"   ·   "+DuelLanguage.Display(StandName(profile.skin)):"Dùng riêng linh thú";
            if(MateAction(R(1045,706,502,59),chosen?"ĐANG ĐỒNG HÀNH":"CHỌN "+Names[which].ToUpperInvariant(),sole,Mint,chosen))
                Equip(which,false);
            Text(R(52,798,182,46),"NỬA SÂN BẠN",17,Pale,Face.Bold,TextAnchor.MiddleLeft,false,12);
            for(int i=0;i<DuelStage.FieldCount;i++){
                if(Tab(R(231+i*185,795,178,49),FieldName(i),profile.skin==i)){
                    profile.skin=i;Apply();
                    if(single&&pack)stage.MatchStand(true);
                    SaveProfile();
                }
            }
            if(Button(R(983,793,256,53),"Xem thử sân",Sky,true,18)){TryField();return;}
            if(Button(R(1252,793,295,53),"Đấu tự do",null,true,18,true))GoSetup(wardrobeFromSetup?curatedMatch:OpenVerified);
        }
    }
}
