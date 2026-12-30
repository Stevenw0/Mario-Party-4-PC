using System;
using System.IO;
using System.Net.Quic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

sealed partial class Room {
    internal volatile int LastTurn,LastSaved;
    volatile Peer[] livePeers=Array.Empty<Peer>();
    internal string[] Absent=>livePeers.Where(p=>p.ChooseCpu!=null).Select(p=>$"J{p.First+1} · {p.Name}").ToArray();
    internal void UseCpu(string name)=>livePeers.FirstOrDefault(p=>$"J{p.First+1} · {p.Name}"==name && p.ChooseCpu!=null)?.ChooseCpu?.TrySetResult();
    record Resume(string Ticket);
    async Task AcceptResumes(){
        while(!Token.IsCancellationRequested){
            QuicConnection c=null;
            try {
                c=await listener.AcceptConnectionAsync(Token);
                using var wait=CancellationTokenSource.CreateLinkedTokenSource(Token);
                wait.CancelAfter(TimeSpan.FromSeconds(4));
                var stream=await c.AcceptInboundStreamAsync(wait.Token);
                var request=await Read<Resume>(stream,wait.Token);
                var owner=peers.FirstOrDefault(p=>p.Ticket==request.Ticket);
                if(owner!=null && owner.Next.Writer.TryWrite(new Peer{Link=c,Stream=stream})) c=null;
            }catch(Exception e) when(e is IOException or OperationCanceledException or JsonException or InvalidDataException){
                if(Token.IsCancellationRequested) return;
            }finally{if(c!=null) await c.DisposeAsync();}
        }
    }
    static bool Lost(Exception e) => e is QuicException q && q.ApplicationErrorCode!=1 && q.ApplicationErrorCode!=2;
    async Task Replace(Peer p,bool offer=false,CancellationToken deadline=default){
        Interlocked.Increment(ref reconnecting);
        try{await ReplaceConnection(p,offer,deadline);}
        finally{Interlocked.Decrement(ref reconnecting);}
    }
    int reconnecting;
    internal bool NetworkPaused=>Volatile.Read(ref reconnecting)>0 || livePeers.Any(p=>p.ChooseCpu!=null);
    async Task ReplaceConnection(Peer p,bool offer,CancellationToken deadline){
        var cancel=deadline.CanBeCanceled?deadline:Token;
        Status(Host?p.Name+T(" · connexion interrompue, partie en pause"," · disconnected, game paused"):
            T("Hôte absent · pause. Si le salon a fermé, quittez et hébergez le dernier tour.","Host absent · paused. If the room closed, exit and host the last turn."));
        // Release both directions before disposing. A graceful drain can wait
        // for the absent peer and keep the CPU prompt from appearing.
        try { p.Stream.Abort(QuicAbortDirection.Both,2); } catch(IOException){} catch(ObjectDisposedException){}
        try { await p.Stream.DisposeAsync(); } catch(IOException){}
        await p.Link.DisposeAsync();
        if(Host){
            if(offer && Game==0 && LastTurn>0){
                var choice=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                p.ChooseCpu=choice;
                Status(p.Name+T(" · pause, attendre ou choisir le CPU"," · paused, wait or choose CPU"));
                try{
                    var back=p.Next.Reader.WaitToReadAsync(cancel).AsTask();
                    if(await Task.WhenAny(back,choice.Task)==choice.Task && !back.IsCompletedSuccessfully){
                        p.Bot=true;
                        if(previous!=null)p.Replay.Add(previous);
                        Status(p.Name+T(" · CPU jusqu’au prochain tour après reconnexion"," · CPU until next turn after reconnecting"));
                        return;
                    }
                }finally{p.ChooseCpu=null;}
            }
            var next=await p.Next.Reader.ReadAsync(cancel);
            p.Stream=next.Stream;p.Link=next.Link;
        }else{
            while(true){
                cancel.ThrowIfCancellationRequested();
                try{
                    p.Link=await QuicConnection.ConnectAsync(remoteOptions,cancel);
                    p.Stream=await p.Link.OpenOutboundStreamAsync(QuicStreamType.Bidirectional,cancel);
                    await p.Stream.WriteAsync(Packet(new Resume(p.Ticket)),cancel);
                    break;
                }catch(IOException){
                    await p.Link.DisposeAsync();
                    await Task.Delay(750,cancel);
                }
            }
        }
        Interlocked.Increment(ref recoveries);
        Status(p.Name+T(" · connexion rétablie"," · reconnected"));
    }
    // A disconnected process is still waiting for its last request. Replay only
    // authoritative inputs at a turn boundary, checking every simulated frame.
    async Task CatchUp(Peer p,Peer next,byte[] remote,byte[] frame){
        p.Stream=next.Stream;p.Link=next.Link;
        Status(p.Name+T(" · pause pour resynchronisation"," · paused to resync"));
        uint first=p.Replay.Count==0?Word(frame,0):Word(p.Replay[0],0);
        uint? expectedTick=null;
        while(true){
            await p.Stream.ReadExactlyAsync(remote,Token);
            uint tick=Word(remote,0);
            if(expectedTick!=null && tick!=expectedTick)throw new InvalidDataException("Rejeu hors séquence");
            if(expectedTick==null && tick>first+1)throw new InvalidDataException("Reprise trop avancée");
            expectedTick=tick+1;
            if(tick%300==0)Status(p.Name+T(" · rattrapage · "," · catching up · ")+(Word(frame,0)-tick)+T(" images restantes"," frames left"));
            if(tick==Word(frame,0)){
                Check(frame,remote);
                p.Replay.Clear();p.Bot=false;
                Interlocked.Increment(ref recoveries);
                Status(p.Name+T(" · tour vérifié, commandes rendues"," · turn verified, controls restored"));
                return;
            }
            if(p.Replay.Count==0 || tick<Word(p.Replay[0],0) || tick>=Word(frame,0))throw new InvalidDataException("Reprise hors historique");
            uint at=tick-Word(p.Replay[0],0);
            if(at>=p.Replay.Count)throw new InvalidDataException("Historique incomplet");
            var confirmed=p.Replay[(int)at];
            Check(confirmed,remote);
            if((confirmed[19]&MotorSeats(15,p.First,p.Count))==0 &&
                !remote.AsSpan(20,p.Count*8).SequenceEqual(confirmed.AsSpan(20+p.First*8,p.Count*8)))
                throw new InvalidDataException("Commandes différentes à la reprise");
            await p.Stream.WriteAsync(confirmed,Token);
        }
    }
    async Task Receive(Peer p,byte[] remote,byte[] frame){
        while(true){
            try{
                if(p.Bot){
                    if(frame[16]!=2 || !p.Next.Reader.TryRead(out var next))return;
                    try{await CatchUp(p,next,remote,frame);}
                    catch(Exception ex) when(ex is InvalidDataException or IOException){
                        try{await p.Link.CloseAsync(2,Token);}catch(IOException){}
                        Status(T("Reprise impossible · pause. Continuer avec CPU ou quitter","Cannot resume · paused. Continue with CPU or quit"));
                        p.ChooseCpu=new(TaskCreationOptions.RunContinuationsAsynchronously);
                        try{await p.ChooseCpu.Task.WaitAsync(Token);}
                        finally{p.ChooseCpu=null;}
                    }
                    return;
                }
                await p.Stream.ReadExactlyAsync(remote,Token);
                if(previous!=null && Word(remote,0)==Word(previous,0)){
                    Check(previous,remote);
                    if(!remote.AsSpan(20,p.Count*8).SequenceEqual(previous.AsSpan(20+p.First*8,p.Count*8)))
                        throw new InvalidDataException("Commandes différentes à la reprise");
                    await p.Stream.WriteAsync(previous,Token);
                    continue;
                }
                return;
            }catch(Exception e) when(Lost(e) || e is EndOfStreamException || (Game==0 && LastTurn>0 && e is QuicException)){await Replace(p,true);}
        }
    }
    async Task Deliver(Peer p,byte[] packet){
        if(p.Bot){
            if(p.Replay.Count<216000)p.Replay.Add(packet);
            else if(p.Replay.Count==216000){p.Replay.Clear();p.Replay.Add(packet);Status(T("Historique CPU dépassé · reprise par sauvegarde","CPU history full · resume from save"));}
            return;
        }
        try{await p.Stream.WriteAsync(packet,Token);}
        catch(Exception e) when(Lost(e) || (Game==0 && LastTurn>0 && e is QuicException)){
            // The client repeats its last unanswered request on the new stream.
            await Replace(p,packet[16]!=1);
        }
    }
    async Task Request(Peer peer,byte[] frame,byte[] packet){
#if TRIAL
        bool simulated=false;
#endif
        while(true){
            try {
                await peer.Stream.WriteAsync(frame,Token);
#if TRIAL
                if(Test && Drop && !simulated && (Word(frame,0)==700 || (Game==0 && (Word(frame,0)==12000 || Word(frame,0)==42000)))){
                    simulated=true;
                    Status($"Coupure simulée à l’image {Word(frame,0)}");
                    await peer.Link.CloseAsync(73,Token);
                    await Replace(peer);
                    continue;
                }
#endif
                await peer.Stream.ReadExactlyAsync(packet,Token);
                return;
            }catch(Exception e) when(Lost(e)){await Replace(peer);}
        }
    }
}