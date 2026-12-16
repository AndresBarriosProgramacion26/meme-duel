using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        const int SettingsVersion=1;
        const float PreviewSeconds=15;
        static readonly int[] windowSizes={0,960,1120,1280,1440,1600,1920,2240,2560,3200,3840};
        static readonly int[] frameLimits={30,60,90,120,144,0};
        static readonly string[] qualityNames={"Tiết kiệm","Cân bằng","Cao"};
        static readonly string[] readerLabels={"Thường","Lớn","Rất lớn"};
        static int ReaderPointSize(int index)=>18+3*Mathf.Clamp(index,0,2);
        int settingsTab,volumeDrag=-1;
        int SettingsRows=>settingsTab==2?6:5;
        bool resetPending,displayPreview,previewFullscreen,restoreFullscreen;
        int previewWidth;
        Vector2Int restorePixels,shortcutWindow;
        float previewDeadline;

        static void ValidateSettings(Profile data,bool currentFullscreen)
        {
            // A missing master gain in a pre-settings save can deserialize as
            // zero. Do not conflate that case with a deliberate zero volume.
            if(data.settingsVersion!=SettingsVersion){
                data.master=1;
                data.windowWidth=data.fpsLimit=0;
                data.graphicsQuality=2;
                data.fullscreen=currentFullscreen;
                data.settingsVersion=SettingsVersion;
            }
            data.master=float.IsFinite(data.master)?Mathf.Clamp01(data.master):1;
            data.music=float.IsFinite(data.music)?Mathf.Clamp01(data.music):.38f;
            data.effects=float.IsFinite(data.effects)?Mathf.Clamp01(data.effects):.68f;
            if(Array.IndexOf(windowSizes,data.windowWidth)<0)data.windowWidth=0;
            if(Array.IndexOf(frameLimits,data.fpsLimit)<0)data.fpsLimit=0;
            if(data.graphicsQuality<0||data.graphicsQuality>=qualityNames.Length)data.graphicsQuality=2;
            if(data.readerScale<0||data.readerScale>=readerLabels.Length)data.readerScale=0;
            data.shake=Mathf.Clamp(data.shake,0,2);
            data.skin=Mathf.Clamp(data.skin,0,DuelStage.FieldCount-1);
        }

        bool LiveDisplay=>!isAudit&&!Application.isEditor&&!Application.isBatchMode;
        bool CurrentFullscreen=>LiveDisplay?Screen.fullScreen:profile.fullscreen;
        void InitializePlayerSettings()
        {
            bool explicitSize=Option("-screen-width")!=null||Option("-screen-height")!=null||
                Option("-screen-fullscreen")!=null||Array.IndexOf(args,"-popupwindow")>=0;
            ValidateSettings(profile,LiveDisplay&&!explicitSize&&Screen.fullScreen);
            ApplyGraphics();
            if(LiveDisplay&&!explicitSize)SetPlayerWindow(profile.fullscreen,DisplayPixels(profile.fullscreen,profile.windowWidth));
        }

        void OpenPlayerSettings()
        {
            settingsTab=page==Place.Arena||page==Place.ClipRoom?2:0;
            resetPending=false;
        }
        bool ClosePlayerSettings()
        {
            if(displayPreview){RevertDisplay();return false;}
            if(resetPending){resetPending=false;return false;}
            EndVolumeDrag();
            if(profileDirty)SaveProfile();
            return true;
        }
        void TickPlayerSettings()
        {
            if(volumeDrag>=0&&(overlay!=Overlay.Options||!Application.isFocused||
                (!Input.GetMouseButton(0)&&!Input.GetMouseButtonUp(0))))EndVolumeDrag();
            if(overlay!=Overlay.Options)resetPending=false;
            if(displayPreview&&(overlay!=Overlay.Options||Time.unscaledTime>=previewDeadline))RevertDisplay();
        }

        void ApplyAudioSettings()
        {
            float gain=profile.muted?0:profile.master;
            audioBus.SetVolume(gain*profile.music,gain*profile.effects);
        }
        static int VolumePercent(Rect track,float x)=>Mathf.RoundToInt(100*Mathf.Clamp01((x-track.x)/track.width));
        void AdjustVolume(ref float value,int percent,bool commit)
        {
            float next=Mathf.Clamp(percent,0,100)/100f;
            if(value==next)return;
            value=next;profileDirty=true;
            ApplyAudioSettings();
            if(commit)SaveProfile();
        }
        void EndVolumeDrag()
        {
            if(volumeDrag<0)return;
            volumeDrag=-1;
            if(profileDirty)SaveProfile();
        }

        static (int samples,AnisotropicFiltering filter) GraphicsPreset(int level)
        {
            if(level==0)return (0,AnisotropicFiltering.Disable);
            if(level==1)return (2,AnisotropicFiltering.Enable);
            return (4,AnisotropicFiltering.ForceEnable);
        }
        static (int vsync,int target) FramePacing(int limit)=>limit==0?(1,-1):(0,limit);
        void ApplyGraphics()
        {
            stage?.SetPropDetail(profile.graphicsQuality);
            if(!LiveDisplay)return;
            // On desktop VSync takes precedence over targetFrameRate.
            var fps=FramePacing(profile.fpsLimit);
            QualitySettings.vSyncCount=fps.vsync;
            Application.targetFrameRate=fps.target;
            var preset=GraphicsPreset(profile.graphicsQuality);
            QualitySettings.antiAliasing=preset.samples;
            QualitySettings.anisotropicFiltering=preset.filter;
        }

        // Leave space for the title bar and borders, even if the taskbar
        // is on a side. Re-evaluate after moving between different monitors.
        static int WindowLimit(int workWidth,int workHeight)
        {
            int limit=Math.Min(workWidth-36,(workHeight-64)*16/9);
            return Math.Max(320,limit/16*16);
        }
        int AvailableWidth()
        {
            if(!LiveDisplay)return WindowLimit(1920,1032);
            var work=Screen.mainWindowDisplayInfo.workArea;
            if(work.width>0&&work.height>0)return WindowLimit(work.width,work.height);
            var screen=Screen.currentResolution;
            return screen.width>0&&screen.height>0?WindowLimit(screen.width,screen.height-48):1280;
        }
        Vector2Int DisplayPixels(bool full,int preferred)
        {
            if(full){
                if(!LiveDisplay)return new Vector2Int(1920,1080);
                var info=Screen.mainWindowDisplayInfo;
                if(info.width>0&&info.height>0)return new Vector2Int(info.width,info.height);
                var desktop=Screen.currentResolution;
                return new Vector2Int(desktop.width,desktop.height);
            }
            int width=Math.Min(preferred==0?1600:preferred,AvailableWidth());
            return new Vector2Int(width,width*9/16);
        }
        void SetPlayerWindow(bool full,Vector2Int size)
        {
            if(!LiveDisplay||size.x<=0||size.y<=0)return;
            var mode=full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
            if(Screen.fullScreenMode!=mode||Screen.width!=size.x||Screen.height!=size.y)
                Screen.SetResolution(size.x,size.y,mode);
        }
        Vector2Int RestoreWindowSize(Vector2Int prior)
        {
            // An F11 round trip should also preserve a manually resized window.
            // A monitor swap can make that exact size unusable.
            int limit=AvailableWidth();
            if(prior.x>=640&&prior.y>=360&&prior.x<=limit&&prior.y<=limit*9/16)return prior;
            return DisplayPixels(false,profile.windowWidth);
        }
        void TogglePlayerFullscreen()
        {
            FinishDrag();
            EndVolumeDrag();
            resetPending=false;
            if(displayPreview){RevertDisplay();return;}
            bool full=!CurrentFullscreen;
            if(full)shortcutWindow=new Vector2Int(Screen.width,Screen.height);
            SetPlayerWindow(full,full?DisplayPixels(true,0):RestoreWindowSize(shortcutWindow));
            profile.fullscreen=full;
            SaveProfile();
        }
        // Preview is deliberately separate from the profile. Autosaves, an
        // interrupted session or switching languages cannot commit an untested mode.
        void PreviewDisplay(bool full,int width)
        {
            if(!displayPreview){
                restoreFullscreen=CurrentFullscreen;
                restorePixels=new Vector2Int(Screen.width,Screen.height);
            }
            resetPending=false;
            displayPreview=true;
            previewWidth=width;
            previewFullscreen=full;
            previewDeadline=Time.unscaledTime+PreviewSeconds;
            FinishDrag();
            SetPlayerWindow(full,DisplayPixels(full,width));
        }
        void KeepDisplay()
        {
            displayPreview=false;
            shortcutWindow=previewFullscreen&&!restoreFullscreen&&profile.windowWidth==previewWidth?restorePixels:default;
            profile.fullscreen=previewFullscreen;
            profile.windowWidth=previewWidth;
            SaveProfile();
        }
        void RevertDisplay()
        {
            if(!displayPreview)return;
            displayPreview=false;
            SetPlayerWindow(restoreFullscreen,restoreFullscreen?DisplayPixels(true,0):RestoreWindowSize(restorePixels));
        }
        void ResetSettingsTab()
        {
            resetPending=false;
            var defaults=new Profile();
            if(settingsTab==0){
                profile.master=defaults.master;profile.music=defaults.music;
                profile.effects=defaults.effects;profile.muted=defaults.muted;
                ApplyAudioSettings();
            }else if(settingsTab==1){
                profile.fpsLimit=defaults.fpsLimit;profile.graphicsQuality=defaults.graphicsQuality;
                ApplyGraphics();
                shortcutWindow=default;
                profile.fullscreen=defaults.fullscreen;profile.windowWidth=defaults.windowWidth;
                SetPlayerWindow(profile.fullscreen,DisplayPixels(profile.fullscreen,profile.windowWidth));
            }else{
                profile.reduced=defaults.reduced;profile.shortEffects=defaults.shortEffects;
                profile.shake=defaults.shake;profile.coach=defaults.coach;
                profile.readerScale=defaults.readerScale;
                if(!RoomLocked)profile.skin=defaults.skin;
                Apply();
            }
            SaveProfile();
        }

        void SettingsTab(int index,string name)
        {
            Rect r=R(320+324*index,159,312,58);
            if(Hit(r,name)&&index!=settingsTab){
                RevertDisplay();
                EndVolumeDrag();
                resetPending=false;
                settingsTab=index;
            }
            if(Event.current.type!=EventType.Repaint)return;
            bool selected=index==settingsTab;
            var ink=selected?Ink:Hot(r)?Ivory:Pale;
            Border(r,selected?Mint:Hot(r)?C(0x213966):Card,selected?Mint:Hot(r)?Ivory:Thin,10);
            float x=r.center.x-Mathf.Min(220,Width(name,20,Face.Bold))*.5f-20,y=r.center.y;
            if(index==0){
                for(int i=0;i<5;i++){
                    int height=i==1?22:i==3?16:i==2?11:7;
                    Box(R(x+5*i,y-height*.5f,3,height),ink,1);
                }
            }else if(index==1){
                Border(R(x,y-11,24,17),selected?Mint:Card,ink,3,2);
                Box(R(x+11,y+5,2,5),ink);
                Box(R(x+5,y+9,14,2),ink);
            }else{
                Border(R(x,y-11,16,20),selected?Mint:Card,ink,3,2);
                Border(R(x+7,y-7,16,20),selected?Mint:Card,ink,3,2);
                Diamond(x+15,y+3,5,ink);
            }
            Text(R(x+36,r.y,Mathf.Min(227,r.xMax-x-41),r.height),name,20,ink,Face.Bold,TextAnchor.MiddleLeft,false,15);
        }
        Rect SettingsRow(int row,string label,float labelWidth=284)
        {
            int step=390/SettingsRows;
            float y=236+step*row+(step-50)/2;
            Text(R(346,y,labelWidth,50),label,19,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,14);
            return R(650,y,604,50);
        }
        static bool SettingsChoice(Rect area,int index,int count,string label,bool selected,bool enabled=true,int sampleSize=0)
        {
            // Give the 24 px sample room for longer localized labels without
            // shrinking the preview below the size used by the effect reader.
            float extra=sampleSize>0?48:0;
            float step=(area.width+10-extra)/count;
            var r=R(area.x+index*step,area.y,step-10+(index==count-1?extra:0),area.height);
            bool hot=enabled&&Hot(r);
            Color ink=selected?(enabled?Mint:Mute):hot?Ivory:enabled?Pale:Steel;
            Border(r,selected?C(0x12394c):hot?C(0x243b68):C(0x0b1735),selected?ink:hot?Pale:Thin,8,selected?2:1);
            if(sampleSize>0){
                Mid(R(r.x+6,r.y,34,r.height),sampleSize.ToString(),16,ink);
                Box(R(r.x+42,r.y+13,1,r.height-26),Thin);
                Mid(R(r.x+47,r.y,r.width-52,r.height),label,sampleSize,ink,Face.Plain,16);
                return enabled&&Hit(r,label);
            }
            if(selected&&r.width>=155){
                Line(r.x+15,r.y+25,r.x+20,r.y+30,ink,2.5f);
                Line(r.x+20,r.y+30,r.x+29,r.y+20,ink,2.5f);
            }
            Mid(R(r.x+5+(r.width>=155?24:0),r.y,r.width-10-(r.width>=155?48:0),r.height),label,17,ink,Face.Bold,13);
            return enabled&&Hit(r,label);
        }
        string SoundOptions()
        {
            Volume(0,"Âm lượng tổng",ref profile.master);
            Volume(1,"Âm nhạc",ref profile.music);
            Volume(2,"Hiệu ứng âm thanh",ref profile.effects);
            if(Toggle(3,"Âm thanh","Nghe","Tắt tiếng",ref profile.muted)){ApplyAudioSettings();SaveProfile();}
            var area=SettingsRow(4,"Nghe thử hiệu ứng");
            bool audible=!profile.muted&&profile.master>0&&profile.effects>0;
            if(Button(R(area.x,area.y,297,50),"Lật bài",null,audible))audioBus.Cue("flip");
            if(Button(R(area.x+307,area.y,297,50),"Triệu hồi",null,audible))audioBus.Cue("summon");
            if(profile.muted)return "Đang tắt tiếng. Chọn Nghe để dùng lại các mức âm lượng trên.";
            if(!audible)return "Tăng âm lượng tổng và hiệu ứng để nghe thử.";
            return "Kéo thanh âm lượng để chỉnh từng mức. Dùng hai nút mũi tên để thay đổi mỗi lần 5%.";
        }
        string DisplayOptions()
        {
            bool full=displayPreview?previewFullscreen:CurrentFullscreen;
            int width=displayPreview?previewWidth:profile.windowWidth;
            var area=SettingsRow(0,"Chế độ hiển thị",198);
            Border(R(553,area.y+9,68,32),Ink,Thin,6);
            Mid(R(553,area.y+9,68,32),"F11",15,Sky);
            if(SettingsChoice(area,0,2,"Cửa sổ",!full)&&full)PreviewDisplay(false,width);
            if(SettingsChoice(area,1,2,"Toàn màn hình",full)&&!full)PreviewDisplay(true,width);
            area=SettingsRow(1,"Độ phân giải");
            var size=DisplayPixels(full,width);
            string dimensions=size.x+" × "+size.y;
            if(full){
                Mid(area,DuelLanguage.Exact("Độ phân giải gốc")+"   •   "+dimensions,18,Mint,Face.Bold,14);
            }else{
                int index=Array.IndexOf(windowSizes,width);
                int last=windowSizes.Length-1,limit=AvailableWidth();
                while(last>0&&windowSizes[last]>limit)last--;
                if(Arrow(R(area.x,area.y,50,50),-1,index>0))PreviewDisplay(false,windowSizes[Math.Min(last,index-1)]);
                if(Arrow(R(area.xMax-50,area.y,50,50),1,index<last))PreviewDisplay(false,windowSizes[index+1]);
                Mid(R(area.x+60,area.y,area.width-120,area.height),width==0?DuelLanguage.Exact("Tự động")+"   •   "+dimensions:dimensions,18,Ivory,Face.Bold,14);
            }
            bool changed=false;
            area=SettingsRow(2,"Giới hạn FPS");
            for(int i=0;i<frameLimits.Length;i++){
                int target=frameLimits[i];
                if(SettingsChoice(area,i,frameLimits.Length,target==0?"VSync":target.ToString(),target==profile.fpsLimit)&&target!=profile.fpsLimit){
                    profile.fpsLimit=target;changed=true;
                }
            }
            area=SettingsRow(3,"Chất lượng đồ họa");
            for(int i=0;i<qualityNames.Length;i++){
                if(SettingsChoice(area,i,qualityNames.Length,qualityNames[i],profile.graphicsQuality==i)&&i!=profile.graphicsQuality){
                    profile.graphicsQuality=i;changed=true;
                }
            }
            if(changed){ApplyGraphics();SaveProfile();}
            area=SettingsRow(4,"Thông số hiện tại");
            int msaa=GraphicsPreset(profile.graphicsQuality).samples;
            string current=Screen.width+" × "+Screen.height;
            string quality=msaa==0?DuelLanguage.Exact("Tắt khử răng cưa"):"MSAA "+msaa+"×";
            Mid(area,current+"    /    "+quality,18,Sky,Face.Bold,14);
            return profile.fpsLimit==0?"VSync đồng bộ khung hình với màn hình. Chọn một mức FPS để tự đặt giới hạn.":
                "VSync đang tắt. Chọn Tiết kiệm để giảm tải đồ họa hoặc Cao để làm mịn cạnh lá bài.";
        }
        string DuelOptions()
        {
            bool changed=Toggle(0,"Chuyển động","Đầy đủ","Giảm",ref profile.reduced);
            var area=SettingsRow(1,"Triệu hồi 2D");
            if(SettingsChoice(area,0,2,"Đầy đủ",!profile.shortEffects&&!profile.reduced,!profile.reduced)&&profile.shortEffects){
                profile.shortEffects=false;changed=true;
            }
            if(SettingsChoice(area,1,2,"Rút gọn",profile.shortEffects||profile.reduced,!profile.reduced)&&!profile.shortEffects){
                profile.shortEffects=true;changed=true;
            }
            area=SettingsRow(2,"Rung bàn");
            for(int i=0;i<3;i++){
                if(SettingsChoice(area,i,3,i==0?"Đầy đủ":i==1?"Nhẹ":"Tắt",i==(profile.reduced?2:profile.shake),!profile.reduced)&&profile.shake!=i){
                    profile.shake=i;changed=true;
                }
            }
            changed|=Toggle(3,"Gợi ý trên bàn","Tắt","Bật",ref profile.coach);
            area=SettingsRow(4,"Cỡ chữ hiệu ứng");
            bool readerChanged=false;
            for(int i=0;i<readerLabels.Length;i++){
                if(SettingsChoice(area,i,readerLabels.Length,readerLabels[i],profile.readerScale==i,sampleSize:ReaderPointSize(i))&&profile.readerScale!=i){
                    profile.readerScale=i;readerChanged=true;
                }
            }
            area=SettingsRow(5,"Nửa sân của bạn");
            if(RoomLocked)Mid(area,"Đổi nửa sân trước khi mở phòng",16,Pale,Face.Plain,13);
            else{
                for(int i=0;i<DuelStage.FieldCount;i++){
                    if(SettingsChoice(area,i,DuelStage.FieldCount,FieldName(i),profile.skin==i)&&profile.skin!=i){
                        profile.skin=i;changed=true;
                    }
                }
            }
            if(changed)Apply();
            if(changed||readerChanged)SaveProfile();
            return "Giảm chuyển động sẽ tắt rung bàn và rút gọn hiệu ứng. Tắt rung riêng vẫn giữ phần trình diễn 2D.";
        }

        void SettingsFooter(string hint)
        {
            if(Consumed)resetPending=false;
            if(displayPreview)hint="Màn hình sẽ trở về như cũ nếu bạn không xác nhận.";
            else if(resetPending)hint="Khôi phục cài đặt mặc định cho riêng mục này?";
            bool confirm=displayPreview||resetPending;
            Border(R(320,644,960,74),confirm?C(0x332f31):C(0x102a47),confirm?Sun:Thin,10);
            Diamond(352,681,10,confirm?Sun:Sky);
            Text(R(377,650,880,62),hint,17,confirm?Sun:Pale,Face.Plain,TextAnchor.MiddleLeft,true,14);
            Box(R(320,738,960,1),Thin);
            if(confirm){
                if(Button(R(320,763,282,56),displayPreview?"Hoàn tác":"Hủy",null,true,18)){
                    RevertDisplay();resetPending=false;return;
                }
                if(displayPreview)Mid(R(608,763,384,56),Mathf.Max(0,Mathf.CeilToInt(previewDeadline-Time.unscaledTime))+" s",24,Sun);
                if(Button(R(998,763,282,56),displayPreview?"Giữ thay đổi":"Đặt lại",Sun,true,19)){
                    if(displayPreview)KeepDisplay();else ResetSettingsTab();
                }
                return;
            }
            if(Button(R(320,763,282,56),"Đặt lại mục này",null,true,18))resetPending=true;
            if(profileDirty&&volumeDrag<0){
                if(Button(R(646,763,308,56),"Thử lưu lại",Sun,true,17))SaveProfile();
            }else Mid(R(617,763,366,56),"Tự động lưu",16,Mute,Face.Plain,13);
            if(Button(R(998,763,282,56),"Đã xong",Mint,true,20))ClosePopup();
        }
    }
}
