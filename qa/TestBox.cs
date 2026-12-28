using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;

class TestBox:HttpMessageHandler {
    public string mode,tag;
    public int adds,deletes;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel){
        if(req.Method==HttpMethod.Get) return new HttpResponseMessage{Content=new StringContent(
            "<root xmlns='urn:schemas-upnp-org:device-1-0'><service><serviceType>urn:schemas-upnp-org:service:WANIPConnection:1</serviceType><controlURL>/control</controlURL></service></root>")};
        var a=XDocument.Parse(await req.Content.ReadAsStringAsync()).Root.Elements().Single().Elements().Single();
        string result="";
        int error=0;
        switch(a.Name.LocalName){
            case "GetExternalIPAddress":result="<NewExternalIPAddress>203.0.113.1</NewExternalIPAddress>";break;
            case "GetSpecificPortMappingEntry":
                if(tag==null && mode!="busy") error=714;
                else result=$"<NewInternalClient>192.168.1.2</NewInternalClient><NewInternalPort>51904</NewInternalPort><NewPortMappingDescription>{(mode=="changed"?"other":tag)}</NewPortMappingDescription>";
                break;
            case "AddPortMapping":
                if(a.Element("NewLeaseDuration").Value!="600" || a.Element("NewProtocol").Value!="UDP") throw new Exception("wrong lease");
                adds++;
                if(mode=="refused") error=725;
                tag=a.Element("NewPortMappingDescription").Value;
                break;
            case "DeletePortMapping":deletes++;break;
            default:throw new Exception();
        }
        var name=a.Name.LocalName+"Response";
        return new HttpResponseMessage(error==0?HttpStatusCode.OK:HttpStatusCode.InternalServerError){
            Content=new StringContent(error==0?$"<body><{name}>{result}</{name}></body>":$"<fault><errorCode>{error}</errorCode></fault>")};
    }
    public static async Task Main(){
        var gw=IPAddress.Parse("192.168.1.1");
        foreach(var mode in new[]{"ok","busy","refused","changed"}){
            var box=new TestBox{mode=mode};
            await using(var lease=new Lease(box)){
                try{
                    var addr=await lease.Map(IPAddress.Parse("192.168.1.2"),gw,new Uri("http://192.168.1.1/root"),51904,default);
                    if(addr!="203.0.113.1" || mode=="busy" || mode=="refused") throw new Exception(mode);
                }catch(InvalidOperationException e) when(mode=="busy" && e.Message.Contains("réservé") || mode=="refused" && e.Message.Contains("permanente")){}
            }
            if(box.adds!=(mode=="busy"?0:1) || box.deletes!=(mode=="ok"?1:0)) throw new Exception(mode);
            Console.WriteLine("PASS "+mode);
        }
        try{Lease.Check(new Uri("http://192.168.1.3/control"),gw);throw new Exception();}catch(InvalidDataException){}
        Console.WriteLine("PASS gateway restriction");
        var room=new Room{Rules="P800405",Folder="stub",Upnp=true,Port=51947};
        bool manual=false;
        var shared=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ready=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int count=0;
        Task Start(){
            if(Interlocked.Increment(ref count)==2) ready.TrySetResult();
            return ready.Task.WaitAsync(TimeSpan.FromSeconds(8));
        }
        room.Status=s=>manual|=s.Contains("Mode manuel");
        room.Share=s=>shared.SetResult(s);
        room.Stop.CancelAfter(15000);
        var host=room.ConnectOnly(Start);
        var code=await shared.Task.WaitAsync(TimeSpan.FromSeconds(8));
        if(!manual || !code.Contains("|127.0.0.1|51947|")) throw new Exception("missing fallback");
        Room.TestRules();
        if(ModesConfig.Invitation(code)!="P800405" || ModesConfig.Invitation(code+"A")!=null)
            throw new Exception("Invalid invitation parsing");
        try {
            await new Room{Folder="stub",Invite=code.Replace("mp4-online5-room8","mp4-online5-v2")}.ConnectOnly(Start);
            throw new Exception("Classic invitation accepted");
        } catch(ArgumentException) { Console.WriteLine("PASS classic invitation rejected"); }
        try{
            await new Room{Folder="stub",Invite=code,Passcode="mismatch"}.ConnectOnly(Start);
            throw new Exception("Wrong passcode accepted");
        }catch(Exception e) when(e is IOException or InvalidDataException){Console.WriteLine("PASS wrong passcode rejected");}
        var guest=new Room{Folder="stub",Invite=code};
        await Task.WhenAll(host,guest.ConnectOnly(Start));
        if(guest.Rules!=room.Rules)throw new Exception("Guest rules mismatch");
        Console.WriteLine("PASS NotImplementedException -> QUIC invitation and guest connected on loopback");
    }
}
sealed partial class Room {
    internal static void TestRules(){
        if(ModesConfig.Mask("C")!="000000" || ModesConfig.Mask("H")!="FFFFFF" ||
           ModesConfig.Valid("PFFZZZZ") || ModesConfig.Labels.Length!=24)throw new Exception("Presets");
        for(int start=0;start<4;start++)
            for(int count=1;count<=4-start;count++)
                for(byte mask=0;mask<16;mask++){
                    int expected=0;
                    for(int i=0;i<count;i++)if((mask&(1<<i))!=0)expected|=1<<(start+i);
                    if(MotorSeats(mask,start,count)!=expected)throw new Exception("Rumble seat mask");
                }
        Console.WriteLine("PASS 160 controller capability masks");
        string a=new string('A',64), b=new string('B',64);
        if(!Compatible(a,a,Simulation) || Compatible(a,b,Simulation) ||
           Compatible(a,a,null) || Compatible(a,a,Simulation+"x") ||
           Compatible(BeforeRumble,BeforeRumble,Simulation) || Compatible(ClassicLinux,ClassicLinux,Simulation) || Compatible(ClassicWindows,ClassicWindows,Simulation))
            throw new Exception("Chaos rules check");
    }
    internal Task ConnectOnly(Func<Task> start)=>RunCore(false,start);
}
