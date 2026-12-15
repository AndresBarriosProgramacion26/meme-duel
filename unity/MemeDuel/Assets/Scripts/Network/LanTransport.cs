using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace MemeDuel
{
    // The native worker owns sockets, credentials, timers and the authoritative match.
    // Neither a room key nor its replay is part of a Unity save or a log message.
    internal sealed class LanTransport : IDisposable
    {
        const string Dll="meme_duel_lan";
        const CallingConvention Abi=CallingConvention.Cdecl;
        [DllImport(Dll,CallingConvention=Abi)] static extern long lan_local_version([In] byte[] library,int length);
        [DllImport(Dll,CallingConvention=Abi)] static extern uint lan_open([In] byte[] message);
        [DllImport(Dll,CallingConvention=Abi)] static extern int lan_send(uint handle,[In] byte[] message);
        [DllImport(Dll,CallingConvention=Abi)] static extern IntPtr lan_poll(uint handle);
        [DllImport(Dll,CallingConvention=Abi)] static extern void lan_release(IntPtr message);
        [DllImport(Dll,CallingConvention=Abi)] static extern void lan_close(uint handle);
        [DllImport(Dll,CallingConvention=Abi)] internal static extern uint lan_running();

        [Serializable] class Host
        {
            public string op="host", ip, deck;
            public int port,skin,familiar;
        }
        [Serializable] sealed class HostWithOrder : Host { public int first; }
        [Serializable] sealed class Join
        {
            public string op="join",invite,deck;
            public int skin,familiar;
        }
        [Serializable] sealed class Again
        {
            public string op="rematch",deck;
            public int round;
        }
#pragma warning disable CS0649
        [Serializable] internal sealed class Event
        {
            public string kind,error,invite,ip,code,home,away;
            public int port,seat,round,first,ms,seconds,remainingMs,rev,winner;
            public int homeSkin,awaySkin,homeFamiliar,awayFamiliar;
            public bool resumed,fatal,homeReady,awayReady;
            public Packet packet;
        }
#pragma warning restore CS0649

        // Only check on entering LAN. Offline play and deck previews must still
        // work if LAN is absent. The core catalogue is immutable for this process.
        internal static string VersionLabel {get;private set;}
        internal static string CheckInstallation()
        {
            if(VersionLabel!=null)return null;
            const string fix="Đóng game và giải nén lại toàn bộ gói Windows vào thư mục mới.";
            try {
                // Hash the exact core response, never a Unity reserialization.
                var library=Encoding.UTF8.GetBytes(Engine.LibraryJson());
                long tag=lan_local_version(library,library.Length);
                if(tag<0||tag>uint.MaxValue)return "Dữ liệu bài và thư viện LAN trên máy này khác bản. "+fix;
                VersionLabel=tag.ToString("X8",System.Globalization.CultureInfo.InvariantCulture);
                return null;
            }
            catch(DllNotFoundException){return "Máy này thiếu thư viện LAN. "+fix;}
            catch(EntryPointNotFoundException){return "Thư viện LAN trên máy này đã cũ. "+fix;}
            catch(Exception){return "Chưa kiểm tra được bản LAN trên máy này. "+fix;}
        }

        uint handle;
        LanTransport(string json)
        {
            if(VersionLabel==null)throw new InvalidOperationException("Cần kiểm tra bản LAN trước khi ghép phòng.");
            var bytes=Encode(json);
            try { handle=lan_open(bytes); }
            finally { Array.Clear(bytes,0,bytes.Length); }
            if(handle==0)throw new InvalidOperationException("Không mở được phòng. Hãy kiểm tra lời mời và thử lại.");
        }
        static byte[] Encode(string text)
        {
            if(string.IsNullOrEmpty(text)||text.IndexOf('\0')>=0||Encoding.UTF8.GetByteCount(text)>4096)
                throw new InvalidDataException("Dữ liệu phòng không hợp lệ.");
            return Encoding.UTF8.GetBytes(text+'\0');
        }
        public static LanTransport Listen(string ip,int port,string deck,int first,int skin,int familiar)
        {
            Host config=first==2?new Host():new HostWithOrder{first=first};
            config.ip=ip;config.port=port;config.deck=deck;config.skin=skin;config.familiar=familiar;
            return new LanTransport(JsonUtility.ToJson(config));
        }
        public static LanTransport Connect(string invite,string deck,int skin,int familiar)
        {
            if(string.IsNullOrWhiteSpace(invite)||invite.Length>160)
                throw new InvalidDataException("Dán trọn lời mời do chủ phòng gửi.");
            return new LanTransport(JsonUtility.ToJson(new Join{
                invite=invite.Trim(),deck=deck,skin=skin,familiar=familiar
            }));
        }
        public Event Poll()
        {
            if(handle==0)return null;
            var p=lan_poll(handle);
            if(p==IntPtr.Zero)return null;
            try {
                var data=Marshal.PtrToStringUTF8(p);
                if(data==null)throw new InvalidDataException("Gói mạng trống.");
                return JsonUtility.FromJson<Event>(data)??throw new InvalidDataException("Gói mạng không hợp lệ.");
            }
            finally { lan_release(p); }
        }
        bool Send(string json)=>handle!=0&&lan_send(handle,Encode(json))==1;
        public bool Play(int round,int revision,int index)=>
            Send("{\"op\":\"play\",\"round\":"+round+",\"rev\":"+revision+",\"index\":"+index+"}");
        public bool Surrender(int round,int revision)=>
            Send("{\"op\":\"surrender\",\"round\":"+round+",\"rev\":"+revision+"}");
        public bool Rematch(int round,string deck)=>Send(JsonUtility.ToJson(new Again{round=round,deck=deck}));
        public bool Sync()=>Send("{\"op\":\"sync\"}");
        internal bool SimulateDrop()=>Send("{\"op\":\"drop\"}");
        public void Dispose()
        {
            uint old=handle;handle=0;
            if(old!=0)lan_close(old);
        }
    }
}
