using System.Text.Json.Nodes;
using System.Net.Quic;
using System.Diagnostics;
using System.IO.Pipes;
var folder=Path.Combine(AppContext.BaseDirectory,"Jeu");
string Ask(string label) {
    if(label.Length>0) Console.Write(label+" ");
    return Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();
}
bool ChooseCache(){
    bool compact=Laptop.SuggestCompact();
    Console.WriteLine(compact?"Mémoire limitée détectée. Essayez 16 Mio. En cas de saccades, répondez n.":"Cache normal 128 Mio · réduit 16 Mio");
    var answer=Ask(compact?"Cache réduit ? (O/n)":"Cache réduit ? (o/N)").ToLowerInvariant();
    return answer==""?compact:answer is "o" or "oui" or "y";
}
try {
    if(args.Contains("--deck") || (args.Length==0 && (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")) ||
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"))))){
        try { if(Deck.Run()==0)return 0; }
        catch(Exception ex){ Console.Error.WriteLine(ex.Message); }
        var previous=Path.Combine(AppContext.BaseDirectory,"Launcher.py");
        if(File.Exists(previous)){
            using var process=Process.Start(new ProcessStartInfo("python3"){UseShellExecute=false,ArgumentList={previous}});
            await process.WaitForExitAsync();
            return process.ExitCode;
        }
    }
    if(args.Contains("--check")){
        using var probe=new NamedPipeServerStream(Path.Combine(Path.GetTempPath(),"mp4-"+Guid.NewGuid().ToString("N")),PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
        if(!File.Exists(Path.Combine(folder,"partyboard")) || !Directory.GetFiles(folder,"*.so").Any())return 1;
        Console.WriteLine("Classique + Chaos · Linux x64 · QUIC disponible : "+QuicConnection.IsSupported);
        return 0;
    }
    if(args.Contains("--info")){
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new {
            Quic=QuicConnection.IsSupported, Compact=Laptop.SuggestCompact(),
            Labels=ModesConfig.Labels,Last=ModesConfig.Last(folder),
            Turns=Room.Turns(folder).DistinctBy(t=>t.Key).Select(t=>new {t.Key,Label=t.ToString()})
        }));
        return 0;
    }
    var profile=Directory.CreateDirectory(Path.Combine(folder,"profile")).FullName;
    using var guard=new FileStream(Path.Combine(profile,"online.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
    var file=Path.Combine(profile,"config.json");
    var cfg=File.Exists(file)?JsonNode.Parse(File.ReadAllText(file)).AsObject():new JsonObject();
    if(args.Contains("--restore-video")){
        Laptop.Apply(file,cfg,"restore");
        return 0;
    }
    string preset=args.Contains("--toshiba")?"toshiba":args.Contains("--balanced")?"balanced":"";
    void ChooseVideo(){
        string choice=Ask("1 Toshiba 640×480 · 2 Équilibré 960×720 · 3 Restaurer · Entrée pour annuler");
        if(choice!="") Laptop.Apply(file,cfg,choice switch{"1"=>"toshiba","2"=>"balanced","3"=>"restore",_=>throw new ArgumentException("Choix inconnu")});
    }
    if(args.Contains("--video")){
        ChooseVideo();
        return 0;
    }
    var gui=args.Contains("--gui")?GuiRequest.Read():null;
    var disc=gui?.Disc??(string)cfg["backend.isoPath"];
    if(gui?.Mode=="save" && string.IsNullOrEmpty(disc)){gui.Save(file,cfg);return 0;}
    if(gui!=null && !File.Exists(disc))throw new InvalidDataException("Choisissez votre disque USA ou Europe Rev. 0.");
    if(!File.Exists(disc) || args.Contains("--disc"))disc=Path.GetFullPath(Ask("Chemin de l’ISO ou du CISO USA ou Europe Rev. 0").Trim('"'));
    var region=GameDisc.Region(disc);
    if(region=="")throw new InvalidDataException("Disque USA ou Europe Rev. 0 requis");
    if(region=="EUR")cfg["game.language"]=GameDisc.Language(cfg);
    if(disc!=(string)cfg["backend.isoPath"])cfg["backend.isoVerification"]=0;
    cfg["backend.isoPath"]=disc;
    cfg["backend.skipBootSequence"]=true;
    cfg["backend.skipPreLaunchUI"]=true;
    cfg["backend.wasPresetChosen"]=true;
    cfg["game.pauseOnFocusLost"]=false;
    if(gui!=null){
        gui.Save(file,cfg);
        if(gui.Mode=="save")return 0;
    }
    else if(preset!="") Laptop.Apply(file,cfg,preset);
    else Laptop.Write(file,cfg);
    Console.WriteLine("Classique + Chaos · "+region+" Rev. 0");
    const string menu="1 Local · 2 Héberger · 3 Rejoindre";
    string mode=gui?.Mode switch{
        "local"=>"1","host"=>"2","join"=>"3",_=>Ask(preset==""?menu+" · 4 Profils vidéo":menu)
    };
    if(mode=="4" && preset==""){
        ChooseVideo();
        mode=Ask(menu);
    }
    var rules=gui?.Rules??ModesConfig.Last(folder);
    if(gui==null && mode!="3"){
        string selection=Ask($"1 Classique · 2 Chaos · 3 Personnalisé (Entrée pour {ModesConfig.Title(rules)})");
        if(selection=="3"){
            int bits=0;
            for(int i=0;i<ModesConfig.Labels.Length;i++)
                if(Ask(ModesConfig.Labels[i]+" (o/N)").ToLowerInvariant()=="o")bits|=1<<i;
            rules="P"+bits.ToString("X6");
        }else if(selection!="") rules=selection=="2"?"H":"C";
    }
    if(mode=="2" && !string.IsNullOrEmpty(gui?.Resume))
        rules=Room.Turns(folder).FirstOrDefault(t=>t.Key==gui.Resume)?.Rules??throw new InvalidDataException("Sauvegarde introuvable");
    if(mode is "1" or "2")ModesConfig.Remember(folder,rules);
    if(mode=="1"){
        var start=new ProcessStartInfo(Path.Combine(folder,"partyboard")){WorkingDirectory=folder,UseShellExecute=false};
        start.Environment["PB_MODE"]=rules;
        start.Environment["PB_RULES"]=ModesConfig.Mask(rules);
        start.Environment.Remove("PB_ONLINE_PIPE");
        start.Environment.Remove("PB_MATCH");
        using var p=Process.Start(start);
        await p.WaitForExitAsync();
        return p.ExitCode;
    }
    if(mode!="2" && mode!="3")return 1;
    var room=gui?.Create(folder)??new Room{Folder=folder,Nick=Ask("Pseudo"),Game=0,Seats=int.Parse(Ask("Joueurs sur ce PC (1 à 3)")),CompactTextures=ChooseCache()};
    room.Rules=rules;
    if(gui==null && mode=="2"){
        room.Address=Ask("IPv4 à partager (UDP 51904)");
        room.Computers=int.Parse(Ask("Nombre de PC (2 à 4)"));
        room.Game=int.Parse(Ask("Menus et plateaux (0) ou mini-jeu (401–443)"));
        room.Share=invite=>Console.WriteLine("Invitation privée\n"+invite);
    }else if(gui==null){
        Console.WriteLine("Collez l’invitation privée sur la ligne suivante, puis appuyez sur Entrée.");
        room.Invite=Ask("");
        var offered=ModesConfig.Invitation(room.Invite)??throw new InvalidDataException("Invitation invalide");
        Console.WriteLine(ModesConfig.Describe(offered));
        if(Ask("Rejoindre ? (o/N)").ToLowerInvariant()!="o")return 1;
    }
    Console.CancelKeyPress+=(_,e)=>{e.Cancel=true;room.Stop.Cancel();};
    if(gui!=null){
        // Keep the command pipe open while waiting for a peer.
        _=Task.Run(()=>{
            if(Console.ReadLine() is null or "cancel")room.Stop.Cancel();
        });
    }
    await room.Run();
    return 0;
} catch(OperationCanceledException){Console.Error.WriteLine("Salon fermé ou délai dépassé.");return 1;}
catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
