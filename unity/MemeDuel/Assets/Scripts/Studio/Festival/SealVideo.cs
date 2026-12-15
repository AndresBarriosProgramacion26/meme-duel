using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace MemeDuel
{
    // Optional, silent, local footage. The normal six cards are always available
    // while the OS decoder starts, seeks or fails. This object owns no card art.
    internal sealed class SealVideo : IDisposable
    {
        public const float Earliest=2.8f;
        const double Hit=8, MaxLead=5.2, Tail=.14;
        [Serializable] sealed class Marker
        {
            public int version=0,impactMs=0;
            public string sha256="";
        }
        sealed class Source
        {
            public string uri,json,hash;
        }
        const long MaxBytes=64L*1024*1024;
        readonly Transform owner;
        GameObject host;
        VideoPlayer player;
        bool started,disposed,primed,seeking;
        int tick=-1;
        float previous=-1;
        double offset,end,tolerance,seekDeadline;
        int cue;

        public SealVideo(Transform owner){this.owner=owner;}
        public float SceneStart{get;private set;}=Earliest;
        public float Length=>(float)end;
        public double SourceTime=>Ready?player.time:-1;
        public long FrameIndex=>Ready?player.frame:-1;
        public bool Ready=>!disposed&&primed&&player&&player.isPrepared;

        // Only a regular file at the reserved name. In particular, do not pass
        // web addresses, network shares, links, playlists or empty files to Unity.
        static Source LocalFile(string root)
        {
            if(string.IsNullOrEmpty(root)||!Path.IsPathRooted(root)||root.StartsWith(@"\\",StringComparison.Ordinal)
                ||root.StartsWith("//",StringComparison.Ordinal))return null;
            string file=Path.GetFullPath(Path.Combine(root,"Local","X1.mp4"));
            var uri=new Uri(file,UriKind.Absolute);
            if(!uri.IsFile||uri.IsUnc||!string.IsNullOrEmpty(uri.Host))return null;
            if(Path.DirectorySeparatorChar=='\\'&&new DriveInfo(Path.GetPathRoot(file)).DriveType==DriveType.Network)return null;
            var info=new FileInfo(file);
            const FileAttributes skip=FileAttributes.ReparsePoint|FileAttributes.Offline;
            if(!info.Directory.Exists||(info.Directory.Attributes&skip)!=0||!info.Exists
                ||(info.Attributes&skip)!=0||info.Length<16||info.Length>MaxBytes)return null;
            using(var stream=info.OpenRead()){
                stream.Position=4;
                if(stream.ReadByte()!='f'||stream.ReadByte()!='t'||stream.ReadByte()!='y'||stream.ReadByte()!='p')return null;
            }
            var result=new Source{uri=uri.AbsoluteUri};
            // An optional edit decision is valid only for these exact bytes.
            // Hash the movie in the worker, only when a small sidecar exists.
            try{
                var marker=new FileInfo(Path.ChangeExtension(file,"json"));
                if(marker.Exists&&marker.Length>0&&marker.Length<=1024&&(marker.Attributes&skip)==0){
                    result.json=File.ReadAllText(marker.FullName);
                    using(var hash=SHA256.Create())
                    using(var input=info.OpenRead()){
                        result.hash=BitConverter.ToString(hash.ComputeHash(input)).Replace("-","");
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return result;
        }

        public async void Prepare()
        {
            if(started||disposed||!owner)return;
            started=true;
            try{
                string root=Application.streamingAssetsPath;
                var file=await Task.Run(()=>LocalFile(root));
                // Await resumes on the Unity thread. A skip or scene change may
                // have disposed the celebration while the file was being probed.
                if(disposed||!owner||file==null)return;
                if(file.hash!=null&&!string.IsNullOrEmpty(file.json)){
                    try{
                        var marker=JsonUtility.FromJson<Marker>(file.json);
                        if(marker!=null&&marker.version==1&&marker.impactMs>=300&&marker.impactMs<=86400000&&
                            string.Equals(marker.sha256,file.hash,StringComparison.OrdinalIgnoreCase))cue=marker.impactMs;
                    }catch(ArgumentException){} // A bad marker never disables a playable clip.
                }
                host=new GameObject("X1");
                host.SetActive(false);
                host.transform.SetParent(owner,false);
                player=host.AddComponent<VideoPlayer>();
                player.playOnAwake=false;
                player.source=VideoSource.Url;
                player.renderMode=VideoRenderMode.APIOnly;
                // Also keeps offline recording in lockstep with captureFramerate.
                player.timeUpdateMode=VideoTimeUpdateMode.GameTime;
                player.audioOutputMode=VideoAudioOutputMode.None;
                player.controlledAudioTrackCount=0;
                player.isLooping=false;
                player.prepareCompleted+=Prepared;
                player.errorReceived+=Failed;
                player.seekCompleted+=Sought;
                player.frameReady+=FirstFrame;
                player.sendFrameReadyEvents=true;
                player.url=file.uri;
                host.SetActive(true);
                player.Prepare();
            }catch(Exception){Dispose();}
        }

        void Prepared(VideoPlayer p)
        {
            if(disposed||p!=player)return;
            try{
                if(p.width==0||p.height==0||Math.Max(p.width,p.height)>1920||(ulong)p.width*p.height>1920*1080
                    ||!(p.length>0)||double.IsInfinity(p.length)||!(p.frameRate>0&&p.frameRate<=120)){
                    Dispose();return;
                }
                // For short lead-ins, hold the real X1 print until the video
                // starts. For long lead-ins, decode from a later source frame.
                // Both reach the marked instant at the same 8 s score beat.
                double impact=cue/1000.0;
                if(impact<=0||impact>=p.length||(impact>MaxLead&&!p.canSetTime))impact=MaxLead;
                double lead=Math.Min(impact,MaxLead);
                offset=impact-lead;
                SceneStart=(float)(Hit-lead);
                end=Math.Min(lead+Tail,p.length-offset);
                tolerance=Math.Max(.13,1.5/p.frameRate);
                if(p.canSetSkipOnDrop)p.skipOnDrop=Time.captureFramerate==0;
                // Seek inside the target frame. Some MP4 decoders round an
                // exact boundary down to the preceding sample.
                if(offset>0)Seek(p,offset+.5/p.frameRate);
                p.Play(); // Prime the first selected frame during the opening cards.
            }catch(Exception){Dispose();}
        }
        void Seek(VideoPlayer p,double target)
        {
            seeking=true;
            seekDeadline=Time.realtimeSinceStartupAsDouble+.65;
            p.time=target;
        }
        void FirstFrame(VideoPlayer p,long index)
        {
            if(disposed||p!=player||index<0||primed)return;
            try{
                // Some backends dispatch the zero frame before completing the
                // initial seek. Ignore that frame; the source may be minutes long.
                if(offset>0&&Math.Abs(p.time-offset)>tolerance)return;
                p.sendFrameReadyEvents=false;
                p.Pause();
                primed=true;
            }catch(Exception){Dispose();}
        }
        void Sought(VideoPlayer p){if(p==player)seeking=false;}
        void Failed(VideoPlayer p,string error){if(p==player)Dispose();}

        // The caller fits the native texture inside its rect without cropping.
        // Several IMGUI passes can request the same time in a single update.
        public Texture Frame(float elapsedSinceClipStart,float speed)
        {
            if(!Ready)return null;
            try{
                // Fixed 30 Hz accumulation can land a few microseconds short
                // of the score beat. Starting next update loses a whole frame.
                float t=elapsedSinceClipStart;
                if(t<0&&t>-.00005f)t=0;
                if(!(t>=0&&t<end)){
                    if(player.isPlaying)player.Pause();
                    previous=-1;
                    return null;
                }
                double target=offset+t;
                if(tick!=Time.frameCount||previous!=t){
                    bool hold=t==previous;
                    previous=t;
                    tick=Time.frameCount;
                    if(player.canSetPlaybackSpeed&&Mathf.Abs(player.playbackSpeed-speed)>.001f)player.playbackSpeed=speed;
                    if(hold){if(player.isPlaying)player.Pause();}
                    else if(!player.isPlaying)player.Play();
                    // Only seek on a discontinuity. A continuous queue of seeks
                    // would starve the decoder, especially during fast replay.
                    double now=Time.realtimeSinceStartupAsDouble;
                    if(seeking&&now>=seekDeadline)seeking=false;
                    if(!seeking&&player.canSetTime&&Math.Abs(player.time-target)>tolerance)Seek(player,target);
                }
                if(seeking||player.frame<0||!(Math.Abs(player.time-target)<=tolerance))return null;
                return player.texture;
            }catch(Exception){Dispose();return null;}
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            if(player){
                player.prepareCompleted-=Prepared;
                player.errorReceived-=Failed;
                player.seekCompleted-=Sought;
                player.frameReady-=FirstFrame;
                // Destruction is deferred, so this is also safe in callbacks.
            }
            if(host)Object.Destroy(host);
            player=null;host=null;
        }
    }
}
