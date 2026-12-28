// End-to-end QUIC transport with synthetic frames. No game or disc required.
sealed partial class Room {
    static void Require(bool ok,string msg){if(!ok)throw new Exception(msg);}
    async Task Script(){
        var transport=Transport();
        const int count=2000;
        async Task SendFrames(){
        for(int i=0;i<count;i++){
            byte[] frame=new byte[52];
            BitConverter.GetBytes(i).CopyTo(frame,0);
            BitConverter.GetBytes((i/100+1)<<16|90).CopyTo(frame,4);
            BitConverter.GetBytes(seed^i).CopyTo(frame,8);
            BitConverter.GetBytes(seed+i).CopyTo(frame,12);
            frame[20]=(byte)(i+offset);
            if(i==count-1)frame[16]=1;
            await outgoing.Writer.WriteAsync(frame,Token);
        }
        outgoing.Writer.TryComplete();
        }
        var sending=SendFrames();
        for(int i=0;i<count;i++){
            var received=ready.Reader.ReadAsync(Token).AsTask();
            if(await Task.WhenAny(transport,received)==transport)await transport;
            var packet=await received;
            Require(packet[20]==(byte)i && packet[28]==(byte)(i+1),"Inputs");
        }
        await Task.WhenAll(sending,transport);
        Require(recoveries==1,"Expected one reconnection");
    }
    static async Task Pair(string win,string lin,bool firstLinux,int port){
        var invite=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var host=new Room{Folder=firstLinux?lin:win,Test=true,Game=0,Port=port,Share=v=>invite.TrySetResult(v)};
        var client=new Room{Folder=firstLinux?win:lin,Test=true,Game=0,Port=port,Drop=true};
        host.Stop.CancelAfter(TimeSpan.FromSeconds(50));
        client.Stop.CancelAfter(TimeSpan.FromSeconds(50));
        var server=host.RunCore(firstLinux,host.Script);
        if(await Task.WhenAny(server,invite.Task)==server)await server;
        client.Invite=await invite.Task;
        await Task.WhenAll(server,client.RunCore(!firstLinux,client.Script));
        Require(host.seed==client.seed && host.total==2 && client.offset==1,"Handshake");
        Console.WriteLine("PASS 2000 frames + reconnect, host "+(firstLinux?"Linux":"Windows"));
    }
    public static async Task Main(string[] args){
        Require(EngineBuild(args[0],false)==Windows5 && EngineBuild(args[1],true)==Linux5,"Release fingerprints");
        Require(Compatible(Windows5,Windows5,Simulation) && Compatible(Linux5,Linux5,Simulation),"Same platform");
        Require(!Compatible(Windows5,Linux5,null) && !Compatible(Windows5,Linux5,"other") &&
                !Compatible(Windows5,new string('0',64),Simulation),"Mismatches");
        var bad=new byte[52];
        bad[12]=1;
        try{Check(new byte[52],bad);throw new Exception("Divergence missed");}catch(InvalidDataException){}
        await Pair(args[0],args[1],false,41391);
        await Pair(args[0],args[1],true,41392);
    }
}
