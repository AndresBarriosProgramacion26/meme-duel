using System;
using System.Collections.Generic;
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
        readonly int rank;
        LanAddress(string address,string label,int score){IP=address;Label=label;rank=score;}
        public static bool Private(string ip)
        {
            if(!IPAddress.TryParse(ip,out var value)||value.AddressFamily!=AddressFamily.InterNetwork||
                value.ToString()!=ip)return false;
            var b=value.GetAddressBytes();
            return b[0]==10 || b[0]==172&&b[1]>=16&&b[1]<32 || b[0]==192&&b[1]==168;
        }
        public static List<LanAddress> Local()
        {
            var result=new List<LanAddress>();
            void Add(IPAddress address,string name,int score){
                if(address.AddressFamily!=AddressFamily.InterNetwork)return;
                string ip=address.ToString();
                if(!Private(ip)||result.Exists(x=>x.IP==ip))return;
                result.Add(new LanAddress(ip,name,score));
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
                        bool virtualLink=nic.Name.StartsWith("vEthernet",StringComparison.OrdinalIgnoreCase)
                            ||nic.Description.IndexOf("Virtual",StringComparison.OrdinalIgnoreCase)>=0;
                        int score=(gateway?100:0)+(wifi?12:ethernet?10:0)-(virtualLink?8:0);
                        foreach(var addr in info.UnicastAddresses)Add(addr.Address,nic.Name,score);
                    }catch(NetworkInformationException){}catch(NotSupportedException){}
                }
            }catch(NetworkInformationException){}catch(NotSupportedException){}
            if(result.Count==0){
                try { foreach(var a in Dns.GetHostAddresses(Dns.GetHostName()))Add(a,"Mạng nội bộ",0); }
                catch(SocketException){}catch(NotSupportedException){}
            }
            result.Sort((a,b)=>a.rank==b.rank?string.CompareOrdinal(a.IP,b.IP):b.rank.CompareTo(a.rank));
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
