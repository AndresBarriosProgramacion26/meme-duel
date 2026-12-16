using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        int nearStyle,farStyle,trialPet,lastProp;
        static string FieldName(int id)=>DuelStage.FieldName(id);
        void TryField()
        {
            trialPet=stage.studioIndex;
            nearStyle=profile.skin;
            farStyle=nearStyle^1;
            spinPet=false;
            Change(Place.Field);
            stage.ShowFieldPreview();
            ApplyTrial(0);
        }
        void ApplyTrial(int seat)
        {
            StopFieldDrag();audioBus.EndProps();
            lastProp=seat*DuelStage.ObjectsPerSeat+5;
            stage.Dress(nearStyle,trialPet,DuelStage.PackPet(farStyle),profile.reduced,farStyle);
            stage.AimField(stage.FieldYaw,stage.FieldTilt);
        }
        void LeaveField(bool save)
        {
            if(save){profile.skin=nearStyle;SaveProfile();}
            Change(Place.Mascots);
            stage.studioIndex=trialPet;
            Apply();
        }
        void FieldTabs(bool home)
        {
            float top=home?812:16;
            int active=home?nearStyle:farStyle;
            Color accent=home?Mint:Rose;
            Border(R(317,top,966,72),C(0x080f28,.965f),C(0x405179),12);
            Box(R(332,top+18,4,36),accent,2);
            Text(R(347,top+8,163,56),home?"Sân của bạn":"Sân đối thủ",17,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,12);
            for(int i=0;i<DuelStage.FieldCount;i++){
                float x=518+190*i;
                var r=R(x,top+10,182,52);
                bool hot=Hot(r),picked=i==active;
                Color light=DuelStage.Accent(i,home?0:1);
                Box(r,picked?Color.Lerp(Ink,light,.21f):hot?C(0x253457):C(0x121f3e),7);
                if(picked)Box(R(x+11,r.yMax-4,160,3),light,1);
                Diamond(x+15,r.center.y,picked?10:7,light);
                Mid(R(x+25,r.y,150,51),FieldName(i),16,picked||hot?Ivory:Pale,Face.Bold,11);
                if(Hit(r,FieldName(i))&&!picked){
                    if(home)nearStyle=i;else farStyle=i;
                    ApplyTrial(home?0:1);
                }
            }
        }
        int previewHintLanguage=-1;
        string previewHint;
        void FieldPicker()
        {
            if(stage.ViewingItem){ShowcaseControls();return;}
            FieldTabs(false);FieldTabs(true);
            if(Button(R(24,24,236,53),"Quay lại",null,true,18)){LeaveField(false);return;}
            bool regular=Mathf.Abs(stage.FieldYaw)<.05f&&Mathf.Abs(stage.FieldTilt-60)<.05f;
            if(Button(R(1340,24,236,53),regular?"Góc thấp":"Góc mặc định",null,true,17)){
                if(regular)stage.AimField(-19,28);else stage.AimField();
            }
            if(Button(R(1322,819,254,56),"Dùng sân này",Sun,true,19,true)){LeaveField(true);return;}
            if(Button(R(24,819,254,56),"Xem gần",Mint,true,19,true)){OpenItem(lastProp);return;}
            var tag=R(26,777,250,35);
            Box(tag,Fade,8);Mid(tag,stage.SceneryName(lastProp),17,Ivory,Face.Bold,12);
            Box(R(1323,777,252,35),Fade,8);
            Mid(R(1329,777,240,35),"Chỉ lưu nửa sân của bạn.",14,Pale,Face.Plain,11);
            if(!fieldHeld){
                var label=R(546,99,508,36);
                Box(label,C(0x050d27,.84f),8);
                if(previewHintLanguage!=DuelLanguage.Current){
                    previewHintLanguage=DuelLanguage.Current;
                    previewHint=DuelLanguage.Display("Chạm vào đồ trang trí để thử")+"   •   "+DuelLanguage.Display("Kéo để xoay");
                }
                Mid(Inset(label,5),previewHint,15,Pale,Face.Bold,11);
            }
            bool reserved=Mouse.y<91||Mouse.y>=809||
                Mouse.y>=775&&(Mouse.x<284||Mouse.x>1317)||
                R(546,99,508,36).Contains(Mouse);
            PreviewGesture(reserved);
        }
        void OpenItem(int key)
        {
            StopFieldDrag();audioBus.EndProps();lastProp=key;
            stage.ViewProp(key);
        }
        void EndLook()
        {
            StopFieldDrag();audioBus.EndProps();stage.CloseItem();
        }
        void CycleItem(int move)
        {
            int range=nearStyle==farStyle?DuelStage.ObjectsPerSeat:DuelStage.ObjectCount;
            OpenItem((stage.ViewKey+move+range)%range);
        }
        void FieldKeys()
        {
            if(!stage.ViewingItem){
                if(Input.GetKeyDown(KeyCode.Space))OpenItem(lastProp);
                else if(Input.GetKeyDown(KeyCode.Home))stage.AimField();
                else if(Input.GetKey(KeyCode.LeftArrow)||Input.GetKey(KeyCode.RightArrow))
                    stage.AimField(stage.FieldYaw+Time.unscaledDeltaTime*(Input.GetKey(KeyCode.LeftArrow)?-48:48),stage.FieldTilt);
                return;
            }
            if(Input.GetKeyDown(KeyCode.LeftArrow))CycleItem(-1);
            if(Input.GetKeyDown(KeyCode.RightArrow))CycleItem(1);
            if(Input.GetKeyDown(KeyCode.Space))StrikeProp(stage.ViewKey,0);
            if(Input.GetKeyDown(KeyCode.Home))stage.AimItem(-16,34);
        }
        void ShowcaseControls()
        {
            int key=stage.ViewKey,side=key/DuelStage.ObjectsPerSeat;
            int style=side==0?nearStyle:farStyle;
            var accent=DuelStage.Accent(style,side);
            if(Button(R(34,32,232,54),"Trở về sân",null,true,18)){EndLook();return;}
            if(Button(R(1334,32,232,54),"Góc mặc định",null,true,17))stage.AimItem(-16,34);
            Mid(R(385,23,830,37),FieldName(style),20,Color.Lerp(accent,Ivory,.28f),Face.Bold,14);
            Mid(R(343,61,914,68),stage.SceneryName(key),43,Ivory,Face.Smash,23);
            if(Arrow(R(93,402,72,87),-1)){CycleItem(-1);return;}
            if(Arrow(R(1435,402,72,87),1)){CycleItem(1);return;}
            Box(R(561,723,478,76),C(0x070e26,.87f),14);
            int count=nearStyle==farStyle?DuelStage.ObjectsPerSeat:DuelStage.ObjectCount;
            for(int k=0;k<count;k++){
                float x=800+(k-(count-1)*.5f)*29;
                int seat=k/DuelStage.ObjectsPerSeat;
                var r=R(x-14,727,28,34);
                bool active=k==key%count;
                var col=DuelStage.Accent(seat==0?nearStyle:farStyle,seat);
                Diamond(x,744,active?15:Hot(r)?11:8,active?col:Hot(r)?Ivory:Steel);
                if(Hit(r,"gallery/"+k)){OpenItem(k);return;}
            }
            Mid(R(571,756,458,36),"Kéo để xoay góc nhìn",17,Ivory,Face.Bold);
            if(Button(R(657,807,286,60),"Phát lại",accent,true,22))StrikeProp(key,0);
            PreviewGesture(Mouse.y<126||Mouse.y>=726||Mouse.x<183||Mouse.x>1417);
        }
    }
}
