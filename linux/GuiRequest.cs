using System.Text.Json;
using System.Text.Json.Nodes;

// The invitation is sent through stdin, never as an argument or a saved setting.
internal sealed class GuiRequest {
    public string Rules {get;set;}="C";
    public string Mode {get;set;}="";
    public string Disc {get;set;}="";
    public string Nick {get;set;}="";
    public string Address {get;set;}="";
    public string Invite {get;set;}="";
    public string Resume {get;set;}="";
    public int Seats {get;set;}=1;
    public int Computers {get;set;}=2;
    public int Port {get;set;}=51904;
    public int Game {get;set;}
    public int Delay {get;set;}=4;
    public bool Compact {get;set;}
    public JsonObject Settings {get;set;}=new();
    public static GuiRequest Read(){
        var g=JsonSerializer.Deserialize<GuiRequest>(Console.ReadLine()??"")??throw new InvalidDataException();
        if(!ModesConfig.Valid(g.Rules))throw new InvalidDataException("Mode de jeu invalide");
        if(g.Mode is not ("local" or "join" or "host" or "save"))throw new InvalidDataException("Mode invalide");
        if(g.Mode=="join" && string.IsNullOrWhiteSpace(g.Invite))throw new InvalidDataException("Invitation manquante");
        if(g.Mode is "host" or "join" && (g.Nick.Length is <1 or >20 || g.Nick.Any(char.IsControl) || g.Seats is <1 or >3))
            throw new InvalidDataException("Pseudo ou nombre de joueurs invalide");
        if(g.Mode=="host" && (g.Port is <1024 or >65535 || g.Computers is <2 or >4 || g.Seats+g.Computers>5 || g.Delay is <0 or >10))
            throw new InvalidDataException("Vérifiez les places, le port et le délai.");
        return g;
    }
    public void Save(string file,JsonObject cfg){
        foreach(var (key,val) in Settings){
            bool valid=key switch{
                "video.windowPreset"=>val.GetValue<int>() is >=0 and <=8,
                "video.wideMode"=>val.GetValue<int>() is >=0 and <=2,
                "game.internalResolutionScale"=>val.GetValue<int>() is >=0 and <=12,
                "game.shadowResolutionMultiplier"=>val.GetValue<int>() is >=1 and <=8,
                "audio.masterVolume"=>val.GetValue<int>() is >=0 and <=100,
                "video.msaa4x" or "video.lockAspectRatio" or "video.enableFullscreen" or "video.enableVsync" or "game.enableFpsOverlay"=>val.GetValueKind() is JsonValueKind.True or JsonValueKind.False,
                _=>false
            };
            if(!valid)throw new InvalidDataException("Réglage invalide : "+key);
        }
        if(Settings.Any(pair=>pair.Key!="audio.masterVolume" && !JsonNode.DeepEquals(cfg[pair.Key],pair.Value)))
            Laptop.Backup(file,cfg);
        foreach(var (key,val) in Settings)cfg[key]=val.DeepClone();
        Laptop.Write(file,cfg);
    }
    public Room Create(string folder){
        bool host=Mode=="host";
        return new Room{
            Rules=Rules,Folder=folder,Nick=Nick,Seats=Seats,CompactTextures=Compact,
            Address=Address,Computers=Computers,Game=Game,Port=Port,Delay=Delay,
            ResumeKey=host?Resume:"",Invite=host?null:Invite.Trim(),
            Share=s=>Console.WriteLine("INVITE "+s)
        };
    }
}
