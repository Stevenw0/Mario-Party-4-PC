using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

sealed partial class Room {
    static void Require(bool ok,string name){if(!ok)throw new Exception(name);}
    static async Task Pair(string folder,string ip,int port,bool cpu,bool mismatch=false,bool leave=false){
        var invite=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var limit=new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var host=new Room{Folder=folder,Port=port,Test=true,Corrupt=false,Game=0,Address=ip,Nick="One",Share=s=>invite.TrySetResult(s)};
        var guest=new Room{Folder=folder,Test=true,Game=0,Drop=!leave,Nick="Two"};
        using var cancel=limit.Token.Register(()=>{host.Stop.Cancel();guest.Stop.Cancel();});
        bool cut=false,failed=false,handed=false,substituted=false;
        host.Status=s=>{
            if(s.Contains("pause, attendre")){Require(host.NetworkPaused,"Pause not visible");cut=true;if(cpu)host.UseCpu(host.Absent.Single());}
            if(s.Contains("commandes rendues"))handed=true;
            if(s.Contains("Reprise impossible"))failed=true;
        };
        guest.Status=_=>{};
        async Task Sim(Room r){
            r.LastTurn=1;
            var network=r.Transport();
            for(int i=0;i<1100;i++){
                if(leave && r==guest && i==700){
                    // End the client like a player closing the session, without reconnecting.
                    r.Stop.Cancel();
                    try{await network;}catch(OperationCanceledException){}
                    return;
                }
                if(i==875 && r==host)await Task.Delay(250,r.Token);
                if(i==430 && r==guest)await Task.Delay(70,r.Token);
                var frame=new byte[52];
                BitConverter.GetBytes(i).CopyTo(frame,0);
                BitConverter.GetBytes(r.seed+i).CopyTo(frame,12);
                frame[16]=(byte)(i==1099?1:i==900?2:0);
                frame[20]=(byte)(i+r.offset);
                if(mismatch && r==guest && i==801)frame[12]^=1;
                await r.outgoing.Writer.WriteAsync(frame,r.Token);
                var read=r.ready.Reader.ReadAsync(r.Token).AsTask();
                if(await Task.WhenAny(read,network)==network)await network;
                var packet=await read;
                Require(packet[20]==(byte)i,"Host input");
                if(packet[19]==2){
                    Require(cpu && i>=699 && (leave || i<900) && packet[28]==0,"Invalid CPU control");
                    substituted=true;
                }else Require(packet[19]==0 && packet[28]==(byte)(i+1),"Guest input");
            }
            await network;
        }
        var a=host.RunCore(false,()=>Sim(host));
        if(await Task.WhenAny(a,invite.Task)==a)await a;
        guest.Invite=await invite.Task;
        var b=guest.RunCore(false,()=>Sim(guest));
        if(leave){
            await Task.WhenAll(a,b).WaitAsync(limit.Token);
            Require(cut && substituted && !handed && !host.NetworkPaused && host.recoveries==0,"Permanent exit left host blocked");
            Console.WriteLine("PASS permanent guest exit, host finished with CPU across next turn");
            return;
        }
        if(mismatch){
            for(int i=0;i<350 && !failed && !a.IsCompleted;i++)await Task.Delay(20);
            host.Stop.Cancel();guest.Stop.Cancel();
            try{await Task.WhenAll(a,b);}catch(Exception) when(failed){}
            Require(failed && !handed && substituted,"Divergence must block handover");
        }else{
            await Task.WhenAll(a,b);
            Require(cut && host.recoveries==1 && guest.recoveries==1 && handed==cpu && substituted==cpu,"Recovery counts");
        }
        Require(!host.NetworkPaused && !guest.NetworkPaused,"Pause stuck after recovery");
        Console.WriteLine($"PASS {ip} pause, delay, repeated request, CPU={cpu} divergence={mismatch}");
    }
    static async Task Main(){
        Require(CanRead(PalReturn,PalPublic020,Simulation) && CanRead(WinReturn,WinPublic020,Simulation),"Read previous online turns");
        Require(!CanRead(PalReturn,WinPublic020,Simulation) && !CanRead(PalPublic020,PalReturn,Simulation),"No cross-region or backward migration");
        Require(!Compatible(PalReturn,PalPublic020,Simulation),"Do not mix online result transitions");
        var eof=new EndOfStreamException("private;data");
        Require(new Room().FailureDetail("pipe",eof,-1073741819)=="host pipe EndOfStreamException game=0xC0000005","Native exit code");
        Require(new Room{Invite="private"}.FailureDetail("network",eof,null)=="guest network EndOfStreamException game=running","Guest network EOF");
        byte[] seats=new byte[444];
        for(int i=0;i<4;i++){
            seats[256+48*i]=(byte)(3-i);
            seats[253+48*i]=(byte)(i%2*32);
        }
        Require(TemporaryCpu(15,seats)==10 && TemporaryCpu(3,seats)==2 && TemporaryCpu(15,null)==0,"Permanent CPU ports");
        string folder=Path.GetFullPath("stub");
        await Pair(folder,"127.0.0.1",39401,false);
        await Pair(folder,"127.0.0.1",39402,true);
        await Pair(folder,"127.0.0.1",39403,true,true);
        await Pair(folder,"127.0.0.1",39405,true,leave:true);
        if(System.Net.Sockets.Socket.OSSupportsIPv6)await Pair(folder,"::1",39404,false);
    }
}
