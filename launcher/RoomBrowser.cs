using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Quic;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

sealed partial class Room {
    internal bool Listed;
    const string BrowseKey="mp4-list-v1";
    const int DiscoveryPort=51905;
    internal sealed record Listing(string Name,int Joined,int Capacity,string Rules,int Language,string Box);
    internal sealed record Found(IPEndPoint Address,Listing Info,string Pin);
    internal static IPEndPoint Friend(string address){
        string s=address.Trim();
        if(IPAddress.TryParse(s,out var ip))return Endpoint(ip.ToString(),51904);
        if(!IPEndPoint.TryParse(s,out var ep))throw new FormatException();
        return Endpoint(ep.Address.ToString(),ep.Port);
    }
    // Only the public listing is fetched over a first-contact connection.
    // The password unlocks the ticket locally and binds it to the observed
    // certificate. The game still uses its normal pinned QUIC connection.
    static byte[] RoomKey(string password,byte[] salt)=>
        Rfc2898DeriveBytes.Pbkdf2(password,salt,600000,HashAlgorithmName.SHA256,32);
    static byte[] Context(string pin,string name,string rules)=>Encoding.UTF8.GetBytes(BrowseKey+"|"+pin+"|"+rules+"|"+name);
    static string Protect(string password,string pin,string name,string rules,string secret){
        byte[] salt=RandomNumberGenerator.GetBytes(16),nonce=RandomNumberGenerator.GetBytes(12);
        byte[] text=Convert.FromHexString(secret),cipher=new byte[text.Length],tag=new byte[16];
        using var aes=new AesGcm(RoomKey(password,salt),16);
        aes.Encrypt(nonce,text,cipher,tag,Context(pin,name,rules));
        return Convert.ToBase64String(salt.Concat(nonce).Concat(cipher).Concat(tag).ToArray());
    }
    internal static string Unlock(Found found,string password){
        var info=found.Info;
        byte[] box=Convert.FromBase64String(info.Box),secret=new byte[24];
        if(box.Length!=68)throw new InvalidDataException();
        using var aes=new AesGcm(RoomKey(password,box[..16]),16);
        aes.Decrypt(box.AsSpan(16,12),box.AsSpan(28,24),box.AsSpan(52,16),secret,Context(found.Pin,info.Name,info.Rules));
        return string.Join("|",Protocol,"D",found.Address.Address,found.Address.Port,found.Pin,Convert.ToHexString(secret),info.Rules);
    }
    internal static async Task<Found> Probe(IPEndPoint ep,CancellationToken cancel){
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(4));
        string pin=null;
        try{
            var options=new QuicClientConnectionOptions{
                RemoteEndPoint=ep,DefaultCloseErrorCode=1,DefaultStreamErrorCode=2,
                ClientAuthenticationOptions=new(){TargetHost="mp4.local",ApplicationProtocols=new(){Alpn},
                    RemoteCertificateValidationCallback=(_,cert,_,errors)=>{
                        if(cert==null || (errors & ~SslPolicyErrors.RemoteCertificateChainErrors)!=0)return false;
                        pin=Convert.ToHexString(SHA256.HashData(cert.GetRawCertData()));
                        return true;
                    }}
            };
            await using var link=await QuicConnection.ConnectAsync(options,limit.Token);
            await using var stream=await link.OpenOutboundStreamAsync(QuicStreamType.Bidirectional,limit.Token);
            await stream.WriteAsync(Packet(new Hello(BrowseKey,"",0,"","","")),limit.Token);
            var info=await Read<Listing>(stream,limit.Token);
            if(pin==null || !NameOK(info.Name) || info.Capacity is <2 or >4 || info.Joined<1 || info.Joined>=info.Capacity ||
               info.Language is < -1 or >4 || info.Rules==null || !ModesConfig.Valid(info.Rules) ||
               info.Box?.Length!=92 || Convert.FromBase64String(info.Box).Length!=68)return null;
            return new(ep,info,pin);
        }catch(Exception e) when(e is IOException or SocketException or OperationCanceledException or System.Security.Authentication.AuthenticationException
            or System.Text.Json.JsonException or FormatException or InvalidDataException or PlatformNotSupportedException){return null;}
    }
    static IEnumerable<(uint ip,uint mask)> Adapters(){
        foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){
            if(n.OperationalStatus!=OperationalStatus.Up || n.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
            foreach(var a in n.GetIPProperties().UnicastAddresses){
                if(a.Address.AddressFamily!=AddressFamily.InterNetwork || a.PrefixLength is <1 or >30)continue;
                yield return (Number(a.Address),Number(a.IPv4Mask));
            }
        }
    }
    static uint Number(IPAddress a)=>System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(a.GetAddressBytes());
    static readonly byte[] Prefix=Encoding.ASCII.GetBytes("MP4-LAN1");
    static async Task Advertise(int port,CancellationToken stop){
        try{
            using var socket=new UdpClient(DiscoveryPort);
            var local=Adapters().ToArray();
            while(!stop.IsCancellationRequested){
                var r=await socket.ReceiveAsync(stop);
                byte[] b=r.Buffer;
                if(b.Length!=26 || !b.AsSpan(0,8).SequenceEqual(Prefix) || b[24]!=0 || b[25]!=0)continue;
                uint ip=Number(r.RemoteEndPoint.Address);
                if(!local.Any(a=>(a.ip&a.mask)==(ip&a.mask)))continue;
                b[24]=(byte)(port>>8);b[25]=(byte)port;
                await socket.SendAsync(b,r.RemoteEndPoint,stop);
            }
        }catch(Exception e) when(e is SocketException or OperationCanceledException or NetworkInformationException){}
    }
    static async Task<HashSet<IPEndPoint>> Nearby(CancellationToken cancel){
        var result=new HashSet<IPEndPoint>();
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(850);
        try{
            using var socket=new UdpClient(0){EnableBroadcast=true};
            var local=Adapters().ToArray();
            byte[] query=Prefix.Concat(RandomNumberGenerator.GetBytes(16)).Concat(new byte[2]).ToArray();
            foreach(uint target in local.Select(a=>a.ip|~a.mask).Distinct()){
                byte[] bytes=new byte[4];
                System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes,target);
                try{await socket.SendAsync(query,new IPEndPoint(new IPAddress(bytes),DiscoveryPort),limit.Token);}
                catch(SocketException){}
            }
            while(result.Count<16){
                var r=await socket.ReceiveAsync(limit.Token);
                if(r.RemoteEndPoint.Port!=DiscoveryPort || r.Buffer.Length!=26 || !r.Buffer.AsSpan(0,24).SequenceEqual(query.AsSpan(0,24)))continue;
                uint ip=Number(r.RemoteEndPoint.Address);
                int port=r.Buffer[24]*256+r.Buffer[25];
                if(port>=1024 && local.Any(a=>(a.ip&a.mask)==(ip&a.mask)))result.Add(new(r.RemoteEndPoint.Address,port));
            }
        }catch(Exception e) when(e is SocketException or OperationCanceledException or NetworkInformationException){}
        return result;
    }
    internal static async Task<Found[]> Browse(IPEndPoint[] friends,CancellationToken cancel){
        var targets=await Nearby(cancel);
        cancel.ThrowIfCancellationRequested();
        targets.UnionWith(friends);
        var results=await Task.WhenAll(targets.Select(ep=>Probe(ep,cancel)));
        return results.Where(r=>r!=null).DistinctBy(r=>r.Pin).OrderBy(r=>r.Info.Name).ToArray();
    }
}
