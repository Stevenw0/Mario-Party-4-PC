using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.Quic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

sealed partial class Room {
    internal bool Interactive;
    internal bool IsHost=>Host;
    internal string RoomName="Party",Passcode="";
    internal volatile string[] LobbyRows=Array.Empty<string>();
    internal volatile string Summary="";
    internal volatile bool Waiting,CheckingSeats;
    internal volatile int ReadyMask;
    internal int LobbyPing=-1;
    internal string DiscLabel=>palLanguage<0?"USA Rev. 0":"EUR · "+GameDisc.Languages[palLanguage];
    internal int PlayerCount=>total;
    internal Dictionary<int,string> LocalTitles;
    string LobbyBoard(int id)=>id==2?T("Maskass","Shy Guy"):Boards[id];
    internal string LobbyGame=>initial.Length>0?$"{LobbyBoard((int)Word(initial,4))} {Word(initial,8)}/{Word(initial,12)}":
        Game==0?T("Plateaux","Boards"):LocalTitles?.GetValueOrDefault(Game)??Mini.All.FirstOrDefault(m=>m.Id==Game)?.Name??"Test";
    internal void ChangeDelay(int step)=>SetDelay(Math.Sign(step),true);
    internal void SetDelay(int value)=>SetDelay(value,false);
    void SetDelay(int value,bool relative){
        lock(rosterLock){
            if(!Host || !Waiting)return;
            Delay=Math.Clamp(relative?Delay+value:value,0,10);
            Summary=MatchSummary();
        }
    }
    void UpdateReady(){
        int mask=0;
        for(int i=0;i<groups.Length;i++)
            if(groups[i].Peer==null || groups[i].Peer.Confirmed)mask|=1<<i;
        ReadyMask=mask;
    }
    readonly object rosterLock=new();
    readonly TaskCompletionSource readyToPlay=new(TaskCreationOptions.RunContinuationsAsynchronously);
    sealed record Group(string Name,int Count,Peer Peer);
    Group[] groups;
    string[] owners=Array.Empty<string>();
    internal static string[] LocalAddresses(){
        try{
            return NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up)
                .SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(a=>a.Address)
                .Where(a=>!IPAddress.IsLoopback(a) && !a.IsIPv6LinkLocal && !a.IsIPv6Multicast &&
                    (a.AddressFamily==AddressFamily.InterNetwork || a.AddressFamily==AddressFamily.InterNetworkV6))
                .OrderBy(a=>a.AddressFamily).Select(a=>a.ToString()).Distinct().ToArray();
        }catch(NetworkInformationException){return Array.Empty<string>();}
    }
    static string RosterPath(string dir,string key)=>Path.Combine(dir,"profile","Seats",key+".json");
    void RememberSeats(string key){
        if(owners.Length!=total)return;
        try{
            var path=RosterPath(Folder,key);
            if(!File.Exists(path))WriteNew(path,JsonSerializer.SerializeToUtf8Bytes(owners));
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }
    string[] PriorOwners(){
        if(ResumeKey=="")return Array.Empty<string>();
        try{
            var file=new FileInfo(RosterPath(Folder,ResumeKey));
            if(file.Exists && file.Length<=1024)
                return JsonSerializer.Deserialize<string[]>(File.ReadAllBytes(file.FullName))??Array.Empty<string>();
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){}
        return Array.Empty<string>();
    }
    internal void MoveGroup(int i,int delta){
        lock(rosterLock){
            if(!Waiting || !Host || i<0 || i>=groups.Length)return;
            int next=(i+groups.Length+delta)%groups.Length;
            (groups[i],groups[next])=(groups[next],groups[i]);
            Assign();
        }
    }
    static readonly string[] rosterCharacters={"Mario","Luigi","Peach","Yoshi","Wario","DK","Daisy","Waluigi"};
    string SeatLabel(int i){
        if(initial.Length==0)return T("J","P")+(i+1);
        for(int p=0;p<4;p++){
            int pos=252+48*p;
            if(initial[pos+4]==i && (initial[pos+1]&32)==0)return T("J","P")+(i+1)+" "+rosterCharacters[(initial[pos+1]>>1)&15];
        }
        return T("J","P")+(i+1);
    }
    void Assign(){
        int start=0;
        var list=new List<string>();
        foreach(var g in groups){
            if(g.Peer==null)offset=start;else g.Peer.First=start;
            list.Add(g.Name+" · "+string.Join(" + ",Enumerable.Range(start,g.Count).Select(SeatLabel))+
                (g.Peer==null?T(" · Hôte"," · Host"):$" · {g.Peer.Ping} ms"));
            start+=g.Count;
        }
        owners=groups.SelectMany(g=>Enumerable.Repeat(g.Name,g.Count)).ToArray();
        LobbyRows=list.ToArray();
    }
    internal void ConfirmLobby(){
        lock(rosterLock){
            if(!Waiting)return;
            if(Host)UpdateReady();
            CheckingSeats=true;
            Waiting=false;
            readyToPlay.TrySetResult();
        }
    }
    async Task PrepareLobby(CancellationToken cancel){
        var old=PriorOwners();
        groups=peers.Select(p=>new Group(p.Name,p.Count,p)).Prepend(new Group(Nick,Seats,null)).ToArray();
        if(old.Length==total && groups.Select(g=>g.Name).Distinct().Count()==groups.Length)
            groups=groups.OrderBy(g=>{int i=Array.IndexOf(old,g.Name);return i>=0?i:10;}).ToArray();
        Assign();
        Summary=MatchSummary();
        if(!Interactive)return;
        Waiting=true;
        Status(Summary+T(" · vérifiez les places"," · check seats"));
        await readyToPlay.Task.WaitAsync(cancel);
    }
    string MatchSummary()=>RoomName+" · "+LobbyGame+" · "+total+" "+T("J","P")+" · "+T("Délai","Input delay")+" "+Delay+" · "+RuleLabel(Rules);
    record Roster(string Title,string[] Names,int Duration,int Ping=-1);
    static bool NameOK(string text)=>!string.IsNullOrWhiteSpace(text) && text.Length<=20 && !text.Any(char.IsControl);
    static async Task<byte> Signal(QuicStream stream,CancellationToken cancel){
        byte[] code=new byte[1];
        await stream.ReadExactlyAsync(code,cancel);
        return code[0];
    }
    async Task Synchronize(Peer p,CancellationToken cancel){
        for(int attempt=0;;attempt++){
            try{
                if(Host)await SendTurn(p,cancel);
                else await ReceiveTurn(p,cancel);
                return;
            }catch(Exception e) when((Lost(e) || e is EndOfStreamException) && attempt<2 && !cancel.IsCancellationRequested){
                Status(T("Transfert interrompu · nouvelle tentative ","Transfer interrupted · retry ")+(attempt+1)+"/2");
                await Replace(p,false,cancel);
            }
        }
    }
    async Task SendTurn(Peer peer,CancellationToken cancel){
        var stream=peer.Stream;
        await stream.WriteAsync(Packet(new Roster(RoomName,owners,elapsedFrames,peer.Ping)),cancel);
        byte response=await Signal(stream,cancel);
        if(response==3 && Valid(initial)){
            Status(peer.Name+T(" · envoi du tour "," · sending turn ")+Word(initial,8));
            await stream.WriteAsync(initial,cancel);
            response=await Signal(stream,cancel);
        }
        if(response!=1)throw new InvalidDataException(peer.Name+" · sauvegarde ou places incompatibles.");
        var proof=new byte[32];
        await stream.ReadExactlyAsync(proof,cancel);
        if(!System.Security.Cryptography.SHA256.HashData(initial).AsSpan().SequenceEqual(proof))
            throw new InvalidDataException("Le tour confirmé ne correspond pas au tour choisi.");
        // Mark this PC ready only after the seat confirmation and checkpoint proof.
        if(Interactive)lock(rosterLock){
            peer.Confirmed=true;
            UpdateReady();
        }
    }
    async Task ReceiveTurn(Peer p,CancellationToken cancel){
        var stream=p.Stream;
        var roster=await Read<Roster>(stream,cancel);
        if(roster.Duration<0 || !NameOK(roster.Title) || roster.Names?.Length!=total || !roster.Names.All(NameOK) ||
            !roster.Names.Skip(offset).Take(Seats).All(name=>name==Nick))throw new InvalidDataException("Places invalides.");
        LobbyPing=roster.Ping is >=0 and <=15000?roster.Ping:-1;
        owners=roster.Names;
        RoomName=roster.Title;
        if(ResumeKey!=""){
            if(ResumeKey==null || ResumeKey.Length!=Rules.Length+65 || !ResumeKey.StartsWith(Rules+"-",StringComparison.Ordinal) ||
                !ResumeKey[(Rules.Length+1)..].All(c=>"0123456789ABCDEF".Contains(c)))throw new InvalidDataException("Clé de tour invalide.");
            try{LoadCheckpoint();}
            catch(InvalidDataException){
                Status(T("Synchronisation du tour de l’hôte","Syncing the host’s turn"));
                await stream.WriteAsync(new byte[]{3},cancel);
                byte[] state=new byte[TurnV2];
                await stream.ReadExactlyAsync(state,cancel);
                if(Word(state,0)==3){
                    Array.Resize(ref state,TurnV3);
                    await stream.ReadExactlyAsync(state.AsMemory(TurnV2),cancel);
                }
                if(!Valid(state) || Word(state,16)!=total || Rules+"-"+Key(state)!=ResumeKey)
                    throw new InvalidDataException("Tour reçu invalide.");
                string file=Path.Combine(Folder,"profile",Bank(Rules),$"sync-{Guid.NewGuid():N}.mp4turn");
                bool backup=Store(file,Encode(state,Rules,build,Policy(Folder).slot,DateTime.Now,roster.Duration));
                initial=state;
                Status(backup?T("Tour reçu et vérifié","Turn received and verified"):T("Tour reçu · secours indisponible","Turn received · backup unavailable"));
            }

        }
        if(ResumeKey!="")elapsedFrames=roster.Duration;
        Summary=MatchSummary();
        LobbyRows=Enumerable.Range(0,total).Select(i=>SeatLabel(i)+" · "+owners[i]+(i>=offset && i<offset+Seats?T(" · Vous"," · You"):"")).ToArray();
        if(Interactive && !readyToPlay.Task.IsCompleted){
            Waiting=true;
            Status(Summary+T(" · confirmez votre place"," · confirm your seat"));
            await readyToPlay.Task.WaitAsync(cancel);
        }
        Status(Summary);
        await stream.WriteAsync(new byte[]{1},cancel);
        await stream.WriteAsync(System.Security.Cryptography.SHA256.HashData(initial),cancel);
        if(await Signal(stream,cancel)!=4)throw new InvalidDataException("Départ non confirmé.");
    }
}

// Optional lobby-only QUIC stream. Never multiplex chat on the turn or input stream.
sealed partial class Room {
    sealed record ChatLine(string Author,string Text);
    sealed class ChatLink {
        internal readonly System.Threading.Channels.Channel<ChatLine> Queue=
            System.Threading.Channels.Channel.CreateBounded<ChatLine>(32);
        internal Task Pump;
    }
    readonly List<ChatLink> chatLinks=new();
    readonly object chatLock=new();
    CancellationTokenSource chatStop;
    internal volatile string[] ChatRows=Array.Empty<string>();
    internal bool AllowChat=true;
    internal volatile bool ChatOpen;
    internal volatile int ChatRevision;
    long nextChat;
    static bool CleanLine(string text)=>!string.IsNullOrWhiteSpace(text) && text.Length<=72 &&
        !text.Any(c=>char.IsControl(c) || char.IsSurrogate(c) || c=='\u2028' || c=='\u2029' ||
            char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format);
    internal bool Say(string text){
        lock(chatLock){
            long now=Environment.TickCount64;
            if(!ChatOpen || !CleanLine(text) || now<nextChat)return false;
            nextChat=now+750;
            if(Host)Publish(new(Nick+" (H)",text.Trim()));
            else return chatLinks[0].Queue.Writer.TryWrite(new("",text.Trim()));
            return true;
        }
    }
    void Publish(ChatLine line){
        lock(chatLock){
            if(chatStop==null || chatStop.IsCancellationRequested)return;
            ChatRows=ChatRows.Append(line.Author+" · "+line.Text).TakeLast(20).ToArray();
            ChatRevision++;
            if(Host)foreach(var link in chatLinks)link.Queue.Writer.TryWrite(line);
        }
    }
    async Task OpenChat(CancellationToken cancel){
        chatStop=CancellationTokenSource.CreateLinkedTokenSource(Token);
        foreach(var peer in peers)chatLinks.Add(new());
        for(int i=0;i<peers.Count;i++){
            var peer=peers[i];
            var stream=Host?await peer.Link.OpenOutboundStreamAsync(QuicStreamType.Bidirectional,cancel)
                           :await peer.Link.AcceptInboundStreamAsync(cancel);
            if(Host)await stream.WriteAsync(new byte[]{24},cancel);
            else if(await Signal(stream,cancel)!=24)throw new InvalidDataException("Chat invalide");
            var link=chatLinks[i];
            link.Pump=ChatPump(link,stream,peer.Name+" (PC "+(i+2)+")",chatStop.Token);
        }
        ChatOpen=!chatStop.IsCancellationRequested;
    }
    async Task ChatPump(ChatLink link,QuicStream stream,string author,CancellationToken cancel){
        using var stop=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        async Task Send(){
            await foreach(var line in link.Queue.Reader.ReadAllAsync(stop.Token))
                await stream.WriteAsync(Packet(line),stop.Token);
        }
        async Task Receive(){
            long next=0;
            while(!stop.IsCancellationRequested){
                var line=await Read<ChatLine>(stream,stop.Token);
                if(!CleanLine(line.Text))continue;
                if(Host){
                    long now=Environment.TickCount64;
                    if(now<next)continue;
                    next=now+500;
                    Publish(new(author,line.Text.Trim()));
                }else if(line.Author?.Length<=32 && CleanLine(line.Author))Publish(line);
            }
        }
        try{
            await using var owned=stream;
            var send=Send();
            var receive=Receive();
            await Task.WhenAny(send,receive);
            stop.Cancel();
            await Task.WhenAll(send,receive);
        }catch(Exception e) when(e is IOException or OperationCanceledException or ObjectDisposedException or JsonException or InvalidDataException or QuicException){}
        finally{ChatOpen=false;chatStop.Cancel();}
    }
    async Task CloseChat(){
        if(chatStop==null)return;
        ChatOpen=false;
        chatStop.Cancel();
        foreach(var link in chatLinks)if(link.Pump!=null)await link.Pump;
        lock(chatLock){
            ChatRows=Array.Empty<string>();
            chatStop.Dispose();
            chatStop=null;
            chatLinks.Clear();
        }
    }
}
