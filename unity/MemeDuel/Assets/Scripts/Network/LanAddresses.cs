using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace MemeDuel
{
    // Enumerate this machine only. A normal Ethernet/Wi-Fi address with a gateway is
    // usually the useful choice. A virtual switch remains selectable for a local VM.
    internal sealed class LanAddress
    {
        public readonly string IP,Label;
        public readonly bool Virtual;
        readonly int rank;
        internal LanAddress(string address,string label,int score,bool virtualLink=false)
        {
            IP=address;Label=label;rank=score;Virtual=virtualLink;
        }
        internal static bool IsVirtual(string name,string description)=>
            name.StartsWith("vEthernet",StringComparison.OrdinalIgnoreCase)
            ||description.IndexOf("Virtual",StringComparison.OrdinalIgnoreCase)>=0
            ||description.IndexOf("VMware",StringComparison.OrdinalIgnoreCase)>=0;
        internal static int Compare(LanAddress a,LanAddress b)
        {
            if(a.Virtual!=b.Virtual)return a.Virtual.CompareTo(b.Virtual);
            return a.rank==b.rank?string.CompareOrdinal(a.IP,b.IP):b.rank.CompareTo(a.rank);
        }
        public static bool Private(string ip)
        {
            if(!IPAddress.TryParse(ip,out var value)||value.AddressFamily!=AddressFamily.InterNetwork||
                value.ToString()!=ip)return false;
            var b=value.GetAddressBytes();
            return b[0]==10 || b[0]==172&&b[1]>=16&&b[1]<32 || b[0]==192&&b[1]==168;
        }
        // Give a useful correction before opening a native worker. Rust still
        // owns invitation validation, including the actual room code.
        public static string InviteError(string value)=>InviteError(value,out _);
        // Build the preview from validated fields only. A partial or unrelated
        // paste may contain arbitrary private text, including in the address.
        public static string InviteError(string value,out string preview)
        {
            preview="Đã ẩn nội dung lời mời";
            var invite=value?.Trim()??"";
            int colon=invite.IndexOf(':'),slash=invite.IndexOf('/');
            if(invite.Length>160||colon<1||slash<=colon+1)
                return "Lời mời cần đủ địa chỉ, cổng và mã theo mẫu IPv4:cổng/mã.";
            string ip=invite.Substring(0,colon).Trim();
            if(!Private(ip)&&ip!="127.0.0.1")return "Kiểm tra địa chỉ IPv4 của máy chủ ở đầu lời mời.";
            string port=invite.Substring(colon+1,slash-colon-1).Trim();
            if(!int.TryParse(port,NumberStyles.None,CultureInfo.InvariantCulture,out int n)||n<1024||n>65535)
                return "Kiểm tra số cổng giữa dấu hai chấm và dấu gạch chéo.";
            preview=ip+"   ·   Cổng "+n+"     /     Mã đã ẩn";
            int count=0;
            for(int i=slash+1;i<invite.Length;i++){
                char c=invite[i];
                if(c=='-'||c<128&&char.IsWhiteSpace(c))continue;
                // Crockford permits O, I and L as aliases for 0 and 1.
                if(!(c>='0'&&c<='9'||c>='A'&&c<='Z'||c>='a'&&c<='z')||c=='u'||c=='U')
                    return "Mã mời có ký tự lạ. Hãy kiểm tra nhóm ký tự thứ "+(count/4+1)+".";
                count++;
            }
            preview+="   ·   "+count+"/52 ký tự";
            return count==52?null:"Mã mời đang có "+count+"/52 ký tự. Bấm Hiện và sửa hoặc dán lại cả dòng.";
        }
        public static List<LanAddress> Local()
        {
            var result=new List<LanAddress>();
            void Add(IPAddress address,string name,int score,bool virtualLink=false){
                if(address.AddressFamily!=AddressFamily.InterNetwork)return;
                string ip=address.ToString();
                if(!Private(ip)||result.Exists(x=>x.IP==ip))return;
                result.Add(new LanAddress(ip,name,score,virtualLink));
            }
            try {
                foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
                    try {
                        if(nic.OperationalStatus!=OperationalStatus.Up||nic.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                        var info=nic.GetIPProperties();
                        bool gateway=false;
                        foreach(var g in info.GatewayAddresses)
                            if(g.Address.AddressFamily==AddressFamily.InterNetwork&&!g.Address.Equals(IPAddress.Any))gateway=true;
                        bool wifi=nic.NetworkInterfaceType==NetworkInterfaceType.Wireless80211;
                        bool ethernet=nic.NetworkInterfaceType==NetworkInterfaceType.Ethernet;
                        bool virtualLink=IsVirtual(nic.Name,nic.Description);
                        int score=(gateway?100:0)+(wifi?12:ethernet?10:0);
                        foreach(var addr in info.UnicastAddresses)Add(addr.Address,nic.Name,score,virtualLink);
                    }catch(NetworkInformationException){}catch(NotSupportedException){}
                }
            }catch(NetworkInformationException){}catch(NotSupportedException){}
            if(result.Count==0){
                try { foreach(var a in Dns.GetHostAddresses(Dns.GetHostName()))Add(a,"Mạng nội bộ",0); }
                catch(SocketException){}catch(NotSupportedException){}
            }
            result.Sort(Compare);
            return result;
        }

        public static string Explain(string reason)
        {
            switch(reason){
                case "ip":return "Chọn IPv4 của máy này trên Wi‑Fi hoặc LAN riêng.";
                case "port":return "Cổng trong lời mời không hợp lệ. Hãy sao chép lại.";
                case "code":return "Kiểm tra đủ địa chỉ, cổng và mã. Nếu phòng đã đóng, hãy xin lời mời mới.";
                case "deck":return "Không tìm thấy bộ bài này. Hãy chọn lại bộ mẫu.";
                case "bind":return "Không mở được địa chỉ này. Làm mới danh sách hoặc chọn mạng khác.";
                case "connect":return "Không tới được máy chủ. Kiểm tra cùng mạng, quyền kết nối riêng và thử đổi chủ phòng.";
                case "full":return "Phòng này đã có hai người. Hãy dùng lời mời mới.";
                case "version":return "Hai bản game khác nhau. Cả hai hãy giải nén cùng một bản rồi tạo lại phòng.";
                case "timeout":return "Đã hết thời gian nối lại. Ván đấu đã đóng.";
                case "closed":return "Người kia đã rời phòng.";
                case "offline":return "Kết nối đang gián đoạn. Trận đấu sẽ tự đồng bộ lại.";
                case "rev":case "round":case "index":case "turn":return "Bàn đấu vừa thay đổi. Đang đồng bộ lại lượt.";
                case "over":return "Ván này đã kết thúc.";
                case "playing":return "Cần kết thúc ván này trước khi tái đấu.";
                case "ready":return "Bạn đã sẵn sàng. Đang chờ người kia.";
                case "busy":return "Đang xử lý lệnh trước. Thử lại sau giây lát.";
                default:return "Không thể đồng bộ phòng. Hãy kiểm tra bản game và tạo lại phòng.";
            }
        }
    }
}
