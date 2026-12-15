using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Video;

namespace MemeDuel
{
    // Windows VideoPlayer and our paused NV12 sample both expose the original
    // coded pixels. Rotate only at presentation, once, around the fitted center.
    internal readonly struct ClipRotation
    {
        public readonly int Degrees;
        public ClipRotation(int degrees){Degrees=degrees;}
        public bool Valid=>Degrees==0||Degrees==90||Degrees==180||Degrees==270;
        public bool Sideways=>Degrees==90||Degrees==270;

        public Rect Fit(Rect bounds,Texture picture)
        {
            float w=Sideways?picture.height:picture.width,h=Sideways?picture.width:picture.height;
            float fit=Mathf.Min(bounds.width/w,bounds.height/h);
            var at=bounds.center;
            return G.R(at.x-w*fit*.5f,at.y-h*fit*.5f,w*fit,h*fit);
        }

        public void Draw(Rect frame,Texture picture,Color? tint,float radius)
        {
            if(Event.current.type!=EventType.Repaint||!Valid)return;
            if(Degrees==0){G.Picture(frame,picture,tint,radius);return;}
            var restore=GUI.matrix;
            try{
                var at=frame.center;
                // A positive metadata angle is counter-clockwise. GUI Y grows downwards.
                G.Rotate(-Degrees,at);
                if(Sideways)frame=G.R(at.x-frame.height*.5f,at.y-frame.width*.5f,frame.height,frame.width);
                G.Picture(frame,picture,tint,radius);
            }finally{GUI.matrix=restore;}
        }
    }

    // A choice belongs to this player's stage only. No URI on the wire, in
    // preferences, the campaign, a deck, a match recording or the sidecar.
    internal sealed class SealSource
    {
        [Serializable] sealed class Marker
        {
            public int version=0,impactMs=0;
            public string sha256="";
        }
        public const double Hit=8,MaxLead=5.2,Tail=.14;
        public const int MinMs=300,MaxMs=86400000;
        const long MaxBytes=64L*1024*1024;
        const FileAttributes Skip=FileAttributes.ReparsePoint|FileAttributes.Offline;
        public readonly string FileName,UriText,Hash;
        public readonly ClipTimes Times;
        public readonly ClipRotation Rotation;
        public readonly ClipStill Sample;
        // Session only. An installed file or cue sheet can never enable sound.
        public readonly bool WithSound;
        readonly string marker;
        readonly int selectedMs;

        SealSource(string file,string uri,string hash,string json,ClipTimes times,ClipRotation rotation,int impactMs=0,ClipStill sample=null,bool withSound=false)
        {
            FileName=file;UriText=uri;Hash=hash;marker=json;Times=times;Rotation=rotation;selectedMs=impactMs;Sample=sample;WithSound=withSound;
        }

        public SealSource WithImpact(int ms,ClipStill sample=null,bool withSound=false)
        {
            if(ms<MinMs||ms>MaxMs||Hash==null)throw new ArgumentOutOfRangeException(nameof(ms));
            return new SealSource(FileName,UriText,Hash,null,Times,Rotation,ms,sample,withSound);
        }

        public int Cue()
        {
            if(selectedMs>0)return selectedMs;
            if(Hash!=null&&!string.IsNullOrEmpty(marker)){
                try{
                    var m=JsonUtility.FromJson<Marker>(marker);
                    if(m!=null&&m.version==1&&m.impactMs>=MinMs&&m.impactMs<=MaxMs&&
                        string.Equals(m.sha256,Hash,StringComparison.OrdinalIgnoreCase))return m.impactMs;
                }catch(ArgumentException){}
            }
            return 0;
        }

        public bool Unchanged()
        {
            var other=Read(FileName,index:false);
            return other!=null&&other.Hash==Hash;
        }

        public static SealSource FromGame(string root,bool preview=false)
        {
            if(string.IsNullOrEmpty(root)||!Path.IsPathRooted(root))return null;
            return Read(Path.Combine(root,"Local","X1.mp4"),true,preview);
        }

        // Probe outside the render loop. Never resolve a URL, share, symlink,
        // reparse point or an alternate stream as a movie supplied by the user.
        // A saved marker is read only at the game's dedicated X1 location.
        public static SealSource Read(string path,bool installed=false,bool preview=true,bool index=true,Action<FileStream> inspect=null)
        {
            try{
                if(string.IsNullOrWhiteSpace(path)||!Path.IsPathRooted(path)
                    ||path.StartsWith(@"\\",StringComparison.Ordinal)||path.StartsWith("//",StringComparison.Ordinal)
                    ||!string.Equals(Path.GetExtension(path),".mp4",StringComparison.OrdinalIgnoreCase))return null;
                bool windows=Path.DirectorySeparatorChar=='\\';
                if(windows&&(path.Length<4||path[1]!=':'||path[2]!='\\'&&path[2]!='/'||path.IndexOf(':',2)>=0))return null;
                string file=Path.GetFullPath(path);
                var uri=new Uri(file,UriKind.Absolute);
                if(!uri.IsFile||uri.IsUnc||!string.IsNullOrEmpty(uri.Host)
                    ||!string.Equals(uri.LocalPath,file,windows?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal))return null;
                if(windows&&new DriveInfo(Path.GetPathRoot(file)).DriveType==DriveType.Network)return null;
                var info=new FileInfo(file);
                for(var parent=info.Directory;parent!=null;parent=parent.Parent){
                    if(!parent.Exists||(parent.Attributes&Skip)!=0)return null;
                }
                if(!info.Exists||(info.Attributes&Skip)!=0||info.Length<16||info.Length>MaxBytes)return null;
                string json=null,digest=null;
                ClipTimes times=null;
                int rotation=-1;
                if(installed){
                    try{
                        var sidecar=new FileInfo(Path.ChangeExtension(file,"json"));
                        if(sidecar.Exists&&sidecar.Length>0&&sidecar.Length<=1024&&(sidecar.Attributes&Skip)==0)
                            json=File.ReadAllText(sidecar.FullName);
                    }catch(IOException){}catch(UnauthorizedAccessException){}
                }
                using(var stream=info.OpenRead()){
                    if(stream.Length<16||stream.Length>MaxBytes)return null;
                    stream.Position=4;
                    if(stream.ReadByte()!='f'||stream.ReadByte()!='t'||stream.ReadByte()!='y'||stream.ReadByte()!='p')return null;
                    if(index)times=ClipTimes.Probe(stream,out rotation);
                    inspect?.Invoke(stream);
                    if(preview||json!=null){
                        stream.Position=0;
                        using(var sha=SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
                    }
                }
                return new SealSource(file,uri.AbsoluteUri,digest,json,times,new ClipRotation(rotation));
            }catch(Exception){return null;}
        }

        public static bool Supported(VideoPlayer p)
        {
            return p.width>0&&p.height>0&&Math.Max(p.width,p.height)<=1920&&(ulong)p.width*p.height<=1920*1080
                &&p.length>0&&!double.IsInfinity(p.length)&&p.frameRate>0&&p.frameRate<=120.0005;
        }

        public VideoPlayer Configure(GameObject host,ClipSound track=null)
        {
            var p=host.AddComponent<VideoPlayer>();
            p.playOnAwake=false;
            p.source=VideoSource.Url;
            p.renderMode=VideoRenderMode.APIOnly;
            p.timeUpdateMode=VideoTimeUpdateMode.GameTime;
            p.audioOutputMode=VideoAudioOutputMode.None;
            p.controlledAudioTrackCount=0;
            p.isLooping=false;
            p.sendFrameReadyEvents=true;
            p.url=UriText;
            track?.Connect(p);
            return p;
        }
    }
}
