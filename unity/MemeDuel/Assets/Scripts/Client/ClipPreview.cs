using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace MemeDuel
{
    // Own the temporary decoder, not the approved choice. A new file is a
    // draft until the user sees a frame and confirms the exact bytes again.
    internal sealed class ClipPreview : IDisposable
    {
        readonly Transform owner;
        readonly Action<SealSource,bool> report;
        GameObject host;
        VideoPlayer video;
        ClipSound track;
        bool requested,starting;
        public bool HasSound=>Ready&&track?.Available==true;
        public bool Listen{get;private set;}
        internal AudioSource Output=>track?.Output;
        public void ToggleSound()
        {
            if(Probing||!HasSound)return;
            Listen=!Listen;
            if(!Listen)track.Mix(0);
        }
        void Hush()
        {
            requested=starting=false;
            track?.Mix(0);
        }
        bool disposed,prepared,scrubbing,waiting;
        double deadline,destination,asked,retry;
        int serial;
        bool landed;
        ClipStill still;
        Texture2D exact;
        ClipTimes Times=>Source?.Times;
        public bool Variable=>Times!=null;
        public bool Probing{get;private set;}
        public bool Ready=>!disposed&&prepared&&video&&video.isPrepared;
        public bool Playing=>Ready&&(starting||video.isPlaying)&&!scrubbing;
        public bool Stable=>Ready&&!waiting&&!scrubbing&&(landed&&exact||video.frame>=0&&video.texture);
        public long Frame=>!Ready?-1:Times!=null?Times.Closest(Position):video.frame;
        public double Rate=>Ready?video.frameRate:0;
        public double Length=>Ready?(Times?.Duration??video.length):0;
        public double Position=>Ready?(scrubbing||landed?destination:Math.Max(0,video.time)):0;
        public bool AtEnd=>Ready&&(Times!=null?Frame==Times.Count-1:Position>=Length-1.3/Rate);
        public int Mark=>Math.Min(SealSource.MaxMs,(int)Math.Min(int.MaxValue,Math.Round(Position*1000)));
        public bool Usable=>Stable&&!Playing&&Mark>=SealSource.MinMs&&Position<Length&&Position<=SealSource.MaxMs/1000.0;
        public Texture Picture=>landed&&exact?exact:Ready&&video.frame>=0?video.texture:null;
        public string Error{get;private set;}
        public SealSource Source{get;private set;}
        public string Format{get;private set;}
        public ClipPreview(Transform parent,Action<SealSource,bool> report){owner=parent;this.report=report;}

        public async void Load(string file=null,SealSource approved=null)
        {
            if(disposed)return;
            int request=++serial;
            Error=null;Probing=true;
            try{
                // Closing a stale candidate also prevents a bad replacement
                // from showing the previously decoded movie as its preview.
                CloseVideo();
                string root=Application.streamingAssetsPath;
                var source=await Task.Run(()=>approved!=null?(approved.Unchanged()?approved:null):
                    file!=null?SealSource.Read(file):SealSource.FromGame(root,true));
                if(request!=serial||disposed||!owner)return;
                if(source==null){
                    if(approved!=null){
                        report(approved,false);
                        Error="Clip đã đổi hoặc không mở được. Hãy khôi phục tệp gốc rồi thử lại hoặc chọn MP4 khác.";
                    }
                    else if(file!=null)Error="Hãy chọn MP4 có trên máy, tối đa 64 MiB.";
                    Probing=false;
                    return;
                }
                if(!source.Rotation.Valid){
                    Fail(source.Rotation.Degrees==-2
                        ?"Chưa mở được bộ đọc hướng video. Hãy kiểm tra bản game đầy đủ và quyền đọc tệp MP4."
                        :"Không xác định được chiều hình. Giữ bản gốc và xuất bản sao MP4 H.264 có hình đúng chiều, không kèm cờ xoay.");
                    return;
                }
                Source=source;
                host=new GameObject("X1 Preview");
                host.SetActive(false);
                host.transform.SetParent(owner,false);
                track=new ClipSound();
                video=source.Configure(host,track);
                video.prepareCompleted+=OnPrepared;
                video.errorReceived+=OnError;
                video.seekCompleted+=OnSeek;
                video.frameReady+=OnFrame;
                deadline=Time.realtimeSinceStartupAsDouble+10;
                host.SetActive(true);
                video.Prepare();
            }catch(Exception){if(!disposed&&request==serial)Fail();}
        }

        void OnPrepared(VideoPlayer p)
        {
            if(disposed||video!=p)return;
            try{
                if(!SealSource.Supported(p)||!p.canSetTime||p.length<=(SealSource.MinMs/1000.0+1/p.frameRate)){
                    Fail("Cần clip dài hơn 0,3 giây, tối đa 1080p và 120 hình/giây, có thể tua trên máy.");return;
                }
                bool swap=Source.Rotation.Sideways;
                Format=(swap?p.height:p.width)+" × "+(swap?p.width:p.height)+"   /   "+
                    (Times!=null?"Tốc độ thay đổi":p.frameRate.ToString("0.##")+" hình/giây");
                if(p.canSetSkipOnDrop)p.skipOnDrop=false;
                track.Prepared(p);
                Listen=track.Available&&Source.WithSound;
                prepared=true;
                double point=Source.Cue()/1000.0;
                if(point<=0||point>=Length)point=Math.Min(SealSource.MaxLead,Math.Max(.3,Length-.18));
                Seek(point);
            }catch(Exception){Fail();}
        }

        void OnError(VideoPlayer p,string message){if(video==p)Fail();}
        void OnSeek(VideoPlayer p)
        {
            // seekCompleted can arrive several updates before the texture.
            // Issuing another seek immediately would starve the decoder.
            if(video==p)retry=Time.realtimeSinceStartupAsDouble+.2;
        }
        void OnFrame(VideoPlayer p,long frame)
        {
            if(video!=p||disposed||!scrubbing||Times!=null||frame<0)return;
            if(destination!=asked||!NearTarget())return;
            FinishSeek();
        }
        bool NearTarget()=>video.frame>=0&&Math.Abs(video.time-destination)<.65/video.frameRate;
        void FinishSeek()
        {
            video.Pause();
            video.sendFrameReadyEvents=false;
            landed=Times!=null;
            if(Probing)report(Source,true);
            scrubbing=waiting=Probing=false;
        }
        public void Tick(float gain)
        {
            if(disposed||!video)return;
            double now=Time.realtimeSinceStartupAsDouble;
            if(!prepared){
                if(now>deadline)Fail();
                return;
            }
            if(!scrubbing){
                if(starting){
                    // Retain the exact paused sample until the live decoder
                    // actually catches up. A stale texture must not open audio.
                    if(!video.isPlaying||video.frame<0||!video.texture||
                        video.time<asked-.14||video.time>asked+.6){
                        if(now>deadline)Fail("Không phát được từ khung đã chọn. Hãy mở lại clip.");
                        return;
                    }
                    starting=landed=false;
                }
                if(video.isPlaying&&video.length-video.time<=1.5/video.frameRate)Pause();
                track?.Mix(requested&&Listen&&!Probing&&Playing&&Stable?gain:0);
                return;
            }
            if(Times==null&&NearTarget()&&destination==asked){FinishSeek();return;}
            if(now>=deadline){Fail("Đầu đọc bị dừng khi tua. Hãy thử một tệp MP4 H.264 khác.");return;}
            if(Times==null&&(!waiting||now>=retry||destination!=asked&&Math.Abs(video.time-asked)<.65/video.frameRate))SendSeek();
        }
        public void Seek(double seconds)
        {
            if(!Ready||double.IsNaN(seconds))return;
            bool pausing=Playing;
            Hush();
            if(pausing)video.Pause();
            // Quantize buttons and the time ruler to actual frames. While the
            // decoder is catching up we keep only the last requested point.
            double rate=video.frameRate;
            long last=(long)Math.Max(0,Math.Round(video.length*rate)-1);
            double goal=Times!=null?Times.Time(Times.Closest(seconds)):
                Math.Max(0,Math.Min(last,Math.Round(seconds*rate)))/rate;
            if(landed&&goal==destination&&!scrubbing)return;
            destination=goal;
            deadline=Time.realtimeSinceStartupAsDouble+6;
            scrubbing=true;
            if(Times!=null){
                if(!waiting)SeekSample();
                return;
            }
            if(!waiting&&NearTarget()){FinishSeek();return;}
            if(!waiting)SendSeek();
        }
        // VideoPlayer rounds its clock to the average FPS on some Windows
        // machines. Resolve the PTS in the original samples while paused.
        // A long drag schedules at most one worker and one pending point.
        async void SeekSample()
        {
            int request=serial;
            waiting=true;
            try{
                video.Pause();
                video.sendFrameReadyEvents=false;
                int w=(int)video.width,h=(int)video.height;
                var source=Source;
                var staging=still;
                still=null;
                while(!disposed&&request==serial){
                    double point=destination;
                    var picture=await Task.Run(()=>ClipStill.Read(source,w,h,point,staging));
                    if(disposed||request!=serial||!video)return;
                    if(point!=destination){staging=picture;continue;}
                    if(picture==null){
                        Fail("Máy chưa đọc được từng khung. Hãy thử MP4 H.264 tốc độ cố định.");
                        return;
                    }
                    still=picture;
                    exact=picture.Upload(exact);
                    // A VFR still already contains the requested sample. Setting
                    // video.time as well would start another asynchronous seek
                    // even when the very next action is closing the decoder.
                    FinishSeek();
                    return;
                }
            }catch(Exception){if(!disposed&&request==serial)Fail();}
        }

        void SendSeek()
        {
            var p=video;
            bool resume=waiting&&asked==destination;
            waiting=true;asked=destination;
            retry=Time.realtimeSinceStartupAsDouble+.75;
            p.sendFrameReadyEvents=true;
            p.Pause();
            p.time=Math.Min(p.length-.00001,destination+.35/p.frameRate);
            if(resume)p.Play();
        }
        public void Pause()
        {
            bool playing=Playing;
            bool waitingForStart=starting;
            Hush();
            if(!playing)return;
            video.Pause();
            if(Times!=null&&!waitingForStart)Seek(video.time);
        }
        public void Step(int frames)
        {
            if(!Ready)return;
            if(Times!=null){Seek(Times.Time(Times.Closest(Position)+frames));return;}
            if(AtEnd&&frames>0)return;
            if(frames==1&&Stable&&!Playing&&!AtEnd&&video.canStep){
                asked=destination=Position+1/Rate;
                scrubbing=waiting=true;
                deadline=Time.realtimeSinceStartupAsDouble+6;
                retry=Time.realtimeSinceStartupAsDouble+.2;
                video.sendFrameReadyEvents=true;
                video.StepForward();
            }else Seek(Position+frames/Rate);
        }
        public void Toggle()
        {
            if(!Stable)return;
            if(Playing){Pause();return;}
            if(landed){
                asked=AtEnd?0:Times.Inside(destination,video.length);
                deadline=Time.realtimeSinceStartupAsDouble+6;
                starting=true;
                video.time=asked;
            }else if(AtEnd)video.time=0;
            requested=true;
            video.Play();
        }

        public async Task<SealSource> Confirm()
        {
            if(Probing||!Usable)return null;
            var selected=Source.WithImpact(Mark,still,Listen&&HasSound);
            int request=serial;
            Probing=true;
            bool good=await Task.Run(()=>selected.Unchanged());
            if(disposed||request!=serial)return null;
            Probing=false;
            if(!Usable||Source==null||selected.Cue()!=Mark)return null;
            if(good){
                // The selected sample is now immutable, even if the room
                // stays open because motion is reduced or a menu appeared.
                if(selected.Sample!=null)still=null;
                Source=selected;
                return selected;
            }
            Fail("Tệp đã đổi từ lúc mở. Hãy chọn và xem lại trước khi dùng.");
            return null;
        }

        void Fail(string message="Máy chưa đọc được clip này. Hãy thử tệp MP4 H.264 khác.")
        {
            ++serial;
            report(Source,false);
            Error=message;
            Probing=false;
            CloseVideo();
        }
        void CloseVideo()
        {
            Hush();
            Listen=false;track=null;
            prepared=scrubbing=waiting=landed=false;
            if(video){
                video.prepareCompleted-=OnPrepared;
                video.errorReceived-=OnError;
                video.seekCompleted-=OnSeek;
                video.frameReady-=OnFrame;
            }
            if(host)Object.Destroy(host);
            if(exact)Object.Destroy(exact);
            exact=null;still=null;
            host=null;video=null;Source=null;
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            ++serial;
            CloseVideo();
        }
    }
}
