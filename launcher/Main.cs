using System;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using System.Windows.Forms;
class Program {
 [STAThread] static int Main(string[] args){
#if TRIAL
    if(args.Length>0 && args[0]=="--local") {
        var test=new Room{Folder=Path.GetFullPath(args[1]),Test=true,CompactTextures=args[2]=="guest",Port=51916,Game=407,Nick="Essai",Status=Console.Error.WriteLine};
        if(args[2]=="host")test.Share=text=>{Console.WriteLine(text);Console.Out.Flush();};
        else test.Invite=Console.ReadLine()??throw new InvalidDataException();
        test.Run().GetAwaiter().GetResult();
        Console.Error.WriteLine($"END {test.Frames} {test.Peak}");
        return 0;
    }
    if(args.Length>0 && args[0]!="--check") return Trial(args).GetAwaiter().GetResult();
#endif
    Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
    Application.EnableVisualStyles();
    if(args.Length>0 && args[0]=="--play"){
        try{return Deck.Play(args);}
        catch(Exception ex){Console.Error.WriteLine(ex.Message);MessageBox.Show(ex.Message,"MP4");return 1;}
    }
    if(args.Length==0 || args[0]=="--deck"){
        try { if(Deck.Run()==0)return 0; }
        catch(Exception ex){MessageBox.Show(ex.Message,"Party Board");}
    }
    using var lobby=new Lobby();
    string launcher=Path.Combine(AppContext.BaseDirectory,"MP4.exe");
    if(File.Exists(launcher))lobby.Icon=System.Drawing.Icon.ExtractAssociatedIcon(launcher);
    if(args.Length==1 && args[0]=="--check"){lobby.Opacity=0;lobby.ShowInTaskbar=false;lobby.Shown+=(_,_)=>{if(!lobby.CheckTurns()) Environment.ExitCode=1;lobby.BeginInvoke(lobby.Close);};}
    Application.Run(lobby);
    return Environment.ExitCode;
 }
#if TRIAL
 static async Task<int> Trial(string[] args){
    var invite=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
    Room[] group=Enumerable.Range(0,int.Parse(args[1])).Select(i=>new Room{
        Folder=Path.GetFullPath(Path.Combine(args[0],i.ToString())),Test=true,CompactTextures=i==1 && Environment.GetEnvironmentVariable("MP_COMPARE")=="1",
        UnlockAll=i==0 && Environment.GetEnvironmentVariable("MP_TEST_UNLOCK_ALL")=="1",
        Rules=Environment.GetEnvironmentVariable("MP_TEST_MODE")??"C",Port=int.Parse(args[2]),Computers=int.Parse(args[1]),Game=int.Parse(args[3]),
        Seats=int.Parse(args[4]),Nick="PC"+i,Share=v=>invite.TrySetResult(v),
        Relay=args.Length>5 && args[5]=="relay" ? "127.0.0.1:"+(int.Parse(args[2])+1) : "",
        Drop=i==1 && args.Length>5 && args[5]=="drop",Corrupt=i==1 && args.Length>5 && args[5]=="corrupt",Status=t=>Console.WriteLine(i+" "+t)
    }).ToArray();
    try{
        var resume=Environment.GetEnvironmentVariable("MP_TEST_TURN");
        if(resume!=null) group[0].ResumeKey=Room.Turns(group[0].Folder).First(x=>BitConverter.ToUInt32(x.Bytes,8)==int.Parse(resume)).Key;
        var host=group[0].Run();
        if(await Task.WhenAny(host,invite.Task)==host) await host;
        var jobs=group.Skip(1).Select(p=>{p.Invite=invite.Task.Result;return p.Run();}).Prepend(host).ToArray();
        try{await Task.WhenAll(jobs);}catch{foreach(var task in jobs) if(task.IsFaulted) Console.WriteLine(task.Exception);throw;}
        return 0;
    } catch(Exception e){Console.WriteLine(e);return 1;}
    finally{foreach(var r in group){r.Stop.Cancel();Console.WriteLine($"END {r.Nick} {r.Frames} {r.Peak} {r.Trace}");}}
 }
#endif
}
