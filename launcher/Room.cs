using System;
using System.IO;
using System.Net;
using System.Net.Quic;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

sealed partial class Room {
    public string TexturePacks="";
    public string Folder, Address="127.0.0.1", Nick="Joueur", Invite, Relay="";
    public int Port=51904, Seats=1, Computers=2, Game=407, Delay=4;
    internal Func<string,string,string> T=(fr,english)=>fr;
    internal Func<string,string> RuleLabel=ModesConfig.Title;
    internal Func<Turn,string> TurnLabel=t=>t.Label;
    public Action<string> Status=Console.WriteLine, Share;
    public bool UnlockAll;
    public bool CompactTextures,Test=false,Upnp,Drop=false;
    public volatile string NetworkWarning="";
    QuicListener listener;
    X509Certificate2 certificate;
    Task pending;
    QuicClientConnectionOptions remoteOptions;
    public CancellationTokenSource Stop=new();
    CancellationToken Token => Stop.Token;
    int seed,total,offset;
    bool Host => string.IsNullOrEmpty(Invite);
    internal const string Protocol="mp4-online5-room8";
    public string Rules="C";
    int palLanguage=-1;
    string Contract=>palLanguage<0?Simulation+Rules:"GMPP01-00/"+palLanguage+"/"+Simulation["GMPE01-00/".Length..]+Rules;
    static readonly SslApplicationProtocol Alpn=new(Protocol);
#if TRIAL
    static readonly int[] Modes=Mini.Modes.Append(444).ToArray();
#else
    static readonly int[] Modes=Mini.Modes;
#endif
    sealed class Peer {
        public QuicConnection Link;
        public QuicStream Stream;
        public int Count, First, Ping;
        public string Name,Ticket;
        public bool Bot,Chat,Confirmed;
        public readonly List<byte[]> Replay=new();
        public volatile TaskCompletionSource ChooseCpu;
        public readonly System.Threading.Channels.Channel<Peer> Next=System.Threading.Channels.Channel.CreateBounded<Peer>(1);
    }
    readonly List<Peer> peers=new();
    string build;
    // Pin unified builds only after verifying the two native packages.
    // Until then only identical engines are accepted.
    internal const string Windows5="DB87057E82E7E74047766D0469FF4E1254310F39038C9AEA9DB893EF06D1A0CF", Linux5="";
    const string BeforeRumble="3726A40F83925667EF03362E21A0EB9ACFD39A0984CF10CD400F5CF6B249742D";
    const string Chaos1="B35C87B8989A37F8B48C29CA43E8E3A8AD7F268B3B8F90A5BE74F899B117C79C";
    internal const string ClassicWindows="3CDEC0C0687D86A92A0D80F68AD60FE7B83270603C07E2A45FC2ED14273B75B4";
    internal const string ClassicLinux="1EAD84E446B0BEE0384190144717D32C54509D1DA884C05DAB360BF8FD630F05";
    const string Simulation="GMPE01-00/online5/modes1/frame52/turn2/rumble1/";
    internal static bool Compatible(string local,string remote,string rules){
        if(local?.Length!=64 || remote?.Length!=64) return false;
        if(local==BeforeRumble || remote==BeforeRumble || local==Chaos1 || remote==Chaos1 || rules!=Simulation || local==ClassicWindows || local==ClassicLinux ||
           remote==ClassicWindows || remote==ClassicLinux) return false;
        if(local==remote) return true;
        return rules==Simulation && (local==Windows5 && remote==Linux5 || local==Linux5 && remote==Windows5);
    }
    void MixedStatus(string remote){
        if(remote!=build) Status("Salon Windows / Linux expérimental · contrôle de synchronisation actif");
    }
    record Hello(string Key,string Build,int Count,string Name,string Rules,string Code,bool Chat=false);
    record Start(int Seed,int Players,int First,int Game,int Delay,string Ticket,string TurnKey,string Build,string Rules,bool UnlockAll);
    static byte[] Packet<T>(T obj){
        byte[] raw=JsonSerializer.SerializeToUtf8Bytes(obj);
        if(raw.Length>=1024) throw new InvalidDataException("Message trop long");
        Array.Resize(ref raw,1024);
        return raw;
    }
    static async Task<T> Read<T>(Stream stream,CancellationToken cancel){
        byte[] data=new byte[1024];
        await stream.ReadExactlyAsync(data,cancel);
        int n=Array.IndexOf(data,(byte)0);
        if(n<=0) throw new InvalidDataException();
        return JsonSerializer.Deserialize<T>(data.AsSpan(0,n)) ?? throw new InvalidDataException();
    }
    static IPEndPoint Endpoint(string address,int port){
        if(!IPAddress.TryParse(address,out var ip) || ip.AddressFamily is not (AddressFamily.InterNetwork or AddressFamily.InterNetworkV6) || port<1024 || port>65535 || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || ip.IsIPv6Multicast || ip.IsIPv4MappedToIPv6 || ip.IsIPv6LinkLocal || (ip.AddressFamily==AddressFamily.InterNetwork && ip.GetAddressBytes()[0]>=224))
            throw new ArgumentException("Adresse IP ou port incorrect");
        return new(ip,port);
    }
    const byte BuildRejected=25;
    string BuildMismatch()=>T("Versions du jeu différentes · utilisez le même ZIP sur les deux PC","Game builds differ · use the same ZIP on both PCs");
    async Task Listen() {
        var address=Endpoint(Address,Port);
        if(Relay.Length>0 && IPEndPoint.Parse(Relay).AddressFamily!=address.AddressFamily)
            throw new ArgumentException("Choisissez une adresse locale de la même famille que le relais.");
        if(Upnp && address.AddressFamily!=AddressFamily.InterNetwork)throw new ArgumentException("UPnP nécessite une IPv4.");
        if(Computers<2 || Computers>4 || Seats+Computers-1>4 || !Modes.Contains(Game) || (Game!=0 && ResumeKey!="") || Delay<0 || Delay>10) throw new ArgumentException("Vérifiez les places et la partie");
        using var key=ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var req=new CertificateRequest("CN=mp4.local",key,HashAlgorithmName.SHA256);
        using var temp=req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-2),DateTimeOffset.UtcNow.AddHours(12));
        var cert=certificate=X509CertificateLoader.LoadPkcs12(temp.Export(X509ContentType.Pfx),null,X509KeyStorageFlags.UserKeySet);
        var pin=Convert.ToHexString(SHA256.HashData(cert.RawData));
        var secret=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        listener=await QuicListener.ListenAsync(new QuicListenerOptions{
            ListenEndPoint=new IPEndPoint(IPAddress.IsLoopback(address.Address) ? address.Address : address.AddressFamily==AddressFamily.InterNetworkV6?IPAddress.IPv6Any:IPAddress.Any,Port),
            ApplicationProtocols=new(){Alpn},
            ConnectionOptionsCallback=(_,_,_)=>ValueTask.FromResult(new QuicServerConnectionOptions {
                DefaultCloseErrorCode=1,DefaultStreamErrorCode=2,MaxInboundBidirectionalStreams=1,MaxInboundUnidirectionalStreams=0,
                IdleTimeout=TimeSpan.FromSeconds(15),KeepAliveInterval=TimeSpan.FromSeconds(3),
                ServerAuthenticationOptions=new(){ServerCertificate=cert,ApplicationProtocols=new(){Alpn}}
            })
        },Token);
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(Token);
        deadline.CancelAfter(TimeSpan.FromMinutes(10));
        bool relay=Relay.Length>0;
        var dest=relay ? IPEndPoint.Parse(Relay) : address;
        Endpoint(dest.Address.ToString(),dest.Port);
        if(!Listed)Share?.Invoke(string.Join("|",Protocol,relay?"R":"D",dest.Address,dest.Port,pin,secret,Rules));
        string box=Listed?Protect(Passcode,pin,RoomName,Rules,secret):null;
        using var announce=CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
        var beacon=Listed && !IPAddress.IsLoopback(address.Address)?Advertise(Port,announce.Token):Task.CompletedTask;
        try{
        total=Seats;
        Status(Listed?RoomName+" · UDP "+Port+" · 10 min":T("Salon ouvert · partagez l’invitation en privé · 10 minutes","Room open · share the invite privately · 10 minutes"));
        while(peers.Count<Computers-1){
            var c=await listener.AcceptConnectionAsync(deadline.Token);
            bool valid=false;
            try {
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(8));
                var s=await c.AcceptInboundStreamAsync(timeout.Token);
                var h=await Read<Hello>(s,timeout.Token);
                if(Listed && h.Key==BrowseKey){
                    await s.WriteAsync(Packet(new Listing(RoomName,peers.Count+1,Computers,Rules,palLanguage,box)),timeout.Token);
                    s.CompleteWrites();
                    await s.WritesClosed.WaitAsync(timeout.Token);
                    continue;
                }
                if(h.Key!=secret || h.Code!=Passcode || h.Rules!=Contract || !Compatible(build,h.Build,Simulation) || h.Count<1 || h.Count+total+(Computers-2-peers.Count)>4 ||
                   string.IsNullOrWhiteSpace(h.Name) || h.Name.Length>20 || h.Name.Any(char.IsControl)){
                    bool different=h.Key==secret && h.Code==Passcode && h.Rules==Contract && !Compatible(build,h.Build,Simulation);
                    await s.WriteAsync(new byte[]{different?BuildRejected:(byte)0},timeout.Token);
                    if(different)Status(BuildMismatch());
                    else
                    Status(T("Demande refusée · invitation, région, langue, version ou places incompatibles","Request rejected · check invite, region, language, version and seats"));
                    // Wait for delivery before disposing the rejected QUIC connection.
                    s.CompleteWrites();
                    await s.WritesClosed.WaitAsync(timeout.Token);
                    continue;
                }
                peers.Add(new(){Link=c,Stream=s,Count=h.Count,First=total,Name=h.Name,Chat=h.Chat,Ticket=Convert.ToHexString(RandomNumberGenerator.GetBytes(24))});
                MixedStatus(h.Build);
                total+=h.Count;
                valid=true;
                Status(h.Name+T(" connecté · "," connected · ")+total+T(" joueur(s) · "," players · ")+(peers.Count+1)+"/"+Computers+" PC");
            } catch(Exception e) when (e is IOException or JsonException or InvalidDataException or OperationCanceledException) {
                if(deadline.IsCancellationRequested) throw;
            } finally { if(!valid) await c.DisposeAsync(); }
        }
        }finally{announce.Cancel();await beacon;}
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        byte ping=Interactive && AllowChat && peers.All(x=>x.Chat)?(byte)24:(byte)23;
        foreach(var p in peers){
            var timer=Stopwatch.StartNew();
            await p.Stream.WriteAsync(new byte[]{ping},deadline.Token);
            var echo=new byte[1];
            await p.Stream.ReadExactlyAsync(echo,deadline.Token);
            if(echo[0]!=ping) throw new InvalidDataException();
            p.Ping=(int)timer.ElapsedMilliseconds;
            Status(p.Name+" · "+T("J","P")+(p.First+1)+" · "+timer.ElapsedMilliseconds+" ms");
        }
        if(ping==24)await OpenChat(deadline.Token);
        LoadCheckpoint();
        deadline.CancelAfter(TimeSpan.FromMinutes(8));
        await PrepareLobby(deadline.Token);
        deadline.CancelAfter(TimeSpan.FromMinutes(3));
        seed=RandomNumberGenerator.GetInt32(1,int.MaxValue);
#if TRIAL
        if(Test && int.TryParse(Environment.GetEnvironmentVariable("MP_QA_SEED"),out var qaSeed) && qaSeed>0)seed=qaSeed;
#endif
        foreach(var p in peers) await p.Stream.WriteAsync(Packet(new Start(seed,total,p.First,Game,Delay,p.Ticket,ResumeKey,build,Contract,UnlockAll)),Token);
        pending=AcceptResumes();
        await Task.WhenAll(peers.Select(p=>Synchronize(p,deadline.Token)));
        foreach(var p in peers)await p.Stream.WriteAsync(new byte[]{4},deadline.Token);
        livePeers=peers.ToArray();
    }
    async Task Join(){
        var v=Invite.Trim().Split('|');
        if(v.Length!=7 || v[6]!=Rules || v[0]!=Protocol || v[1]!=(Relay.Length>0?"R":"D") || v[4].Length!=64 || v[5].Length!=48)
            throw new ArgumentException("Invitation invalide ou mode direct/relais différent");
        var ep=Endpoint(v[2],int.Parse(v[3]));
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(Token);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        remoteOptions=new QuicClientConnectionOptions {
            RemoteEndPoint=ep,DefaultCloseErrorCode=1,DefaultStreamErrorCode=2,IdleTimeout=TimeSpan.FromSeconds(15),
            KeepAliveInterval=TimeSpan.FromSeconds(3),MaxInboundBidirectionalStreams=1,MaxInboundUnidirectionalStreams=0,
            ClientAuthenticationOptions=new(){TargetHost="mp4.local",ApplicationProtocols=new(){Alpn},
                RemoteCertificateValidationCallback=(_,cert,_,_)=>cert!=null && Convert.ToHexString(SHA256.HashData(cert.GetRawCertData()))==v[4]}
        };
        var c=await QuicConnection.ConnectAsync(remoteOptions,deadline.Token);
        var p=new Peer{Link=c,Name="Hôte"};
        peers.Add(p);
        p.Stream=await c.OpenOutboundStreamAsync(QuicStreamType.Bidirectional,deadline.Token);
        await p.Stream.WriteAsync(Packet(new Hello(v[5],build,Seats,Nick,Contract,Passcode,Interactive)),deadline.Token);
        Status(T("Prêt · attente des autres joueurs","Ready · waiting for players"));
        deadline.CancelAfter(TimeSpan.FromMinutes(10));
        var echo=new byte[1];
        await p.Stream.ReadExactlyAsync(echo,deadline.Token);
        if(echo[0]==BuildRejected)throw new InvalidDataException(BuildMismatch());
        if(echo[0]!=23 && !(Interactive && echo[0]==24)) throw new InvalidDataException("Accès refusé · vérifiez invitation, code, région, langue et places.");
        await p.Stream.WriteAsync(echo,deadline.Token);
        deadline.CancelAfter(TimeSpan.FromMinutes(9));
        if(echo[0]==24)await OpenChat(deadline.Token);
        var st=await Read<Start>(p.Stream,deadline.Token);
        if(!Modes.Contains(st.Game) || (st.Game!=0 && st.TurnKey!="") || st.Delay<0 || st.Delay>10 || st.Seed<=0 || st.First<0 || st.Players<2 || st.First+Seats>st.Players || st.Players>4) throw new InvalidDataException();
        if(st.Rules!=Contract || !Compatible(build,st.Build,Simulation))throw new InvalidDataException("Moteurs ou règles de partie incompatibles");
        UnlockAll=st.UnlockAll;
        MixedStatus(st.Build);
        p.Ticket=st.Ticket;
        ResumeKey=st.TurnKey;
        (total,offset,seed,Game,Delay)=(st.Players,st.First,st.Seed,st.Game,st.Delay);
        deadline.CancelAfter(TimeSpan.FromMinutes(3));
        try {await Synchronize(p,deadline.Token);}
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException){
            try{await p.Stream.WriteAsync(new byte[]{0},deadline.Token);}catch(IOException){}
            throw;
        }
    }
    static string EngineBuild(string folder,bool linux){
        using(var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256)){
            var files=Directory.GetFiles(folder,linux?"*.so":"*.dll").Append(Path.Combine(folder,linux?"partyboard":"partyboard.exe"));
            foreach(var file in files.OrderBy(f=>Path.GetFileName(f),StringComparer.OrdinalIgnoreCase)){
                using var s=File.OpenRead(file);
                hash.AppendData(SHA256.HashData(s));
            }
            if(GameDisc.PalLanguage(folder)>=0)hash.AppendData("GMPP01-00"u8);
            return Convert.ToHexString(hash.GetHashAndReset());
        }
    }
    public Task Run()=>RunCore(OperatingSystem.IsLinux(),Play);
    async Task RunCore(bool linux,Func<Task> play){
        if(!QuicConnection.IsSupported || !QuicListener.IsSupported) throw new NotSupportedException("QUIC indisponible sur ce système");
        if(Listed && (Relay.Length!=0 || !Host || Passcode.Trim().Length<8))throw new ArgumentException(T("Mot de passe de 8 à 16 caractères requis.","Use an 8–16 character password."));
        if(Passcode.Length>16 || Seats<1 || Seats>3 || !NameOK(Nick) || !NameOK(RoomName)) throw new ArgumentException("Pseudo ou nombre de places incorrect");
        if(!Host) Rules=ModesConfig.Invitation(Invite)??throw new ArgumentException("Invitation invalide ou ancienne version.");
        else if(ResumeKey!="") Rules=Turns(Folder).FirstOrDefault(t=>t.Key==ResumeKey)?.Rules
            ??throw new InvalidDataException("Sauvegarde introuvable.");
        if(!ModesConfig.Valid(Rules))throw new InvalidDataException("Mode invalide");
        Status(T("Règles · ","Rules · ")+RuleLabel(Rules));
        palLanguage=GameDisc.PalLanguage(Folder);
        build=EngineBuild(Folder,linux);
        if(build==WinSeries || build==WinRandom || build==Win9 || build==Win8 || build==Win7 || build==BeforeRumble || build==Chaos1 || build==ClassicWindows || build==ClassicLinux)
            throw new InvalidDataException("Ancien moteur détecté. Utilisez le dossier unifié complet.");
        try {
            await using var lease=new Lease();
            if(Host && Upnp && !Test && Relay.Length==0) Address=await lease.Open(Port,Address,Status,Token,Interactive?()=>{
                NetworkWarning=T("Échec UPnP. Pour Internet, redirigez le port UDP ","UPnP failed. For Internet play, forward UDP port ")+Port+".";
            }:null);
            if(Host) await Listen(); else await Join();
            CheckingSeats=false;
            await CloseChat();
            if(ResumeKey!="")RememberSeats(ResumeKey);
            Status(string.Format(T("J{0} · {1} joueurs · lancement","P{0} · {1} players · starting"),offset+1,total));
            await play();
        } finally {
            Waiting=CheckingSeats=false;livePeers=Array.Empty<Peer>();
            Stop.Cancel();
            await CloseChat();
            if(listener!=null) await listener.DisposeAsync();
            if(pending!=null) try{await pending;}catch(OperationCanceledException){}catch(ObjectDisposedException){}catch(QuicException){}
            certificate?.Dispose();
            foreach(var p in peers) {
                while(p.Next.Reader.TryRead(out var waiting)) await waiting.Link.DisposeAsync();
                if(p.Stream!=null) await p.Stream.DisposeAsync();
                await p.Link.DisposeAsync();
            }
        }
    }
}