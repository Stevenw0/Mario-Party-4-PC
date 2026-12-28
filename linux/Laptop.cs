using System.Text.Json.Nodes;

// Only the graphics settings below belong to these presets.
internal static class Laptop {
    static readonly string[] Keys={
        "video.windowPreset","video.enableFullscreen","video.lockAspectRatio","video.wideMode","video.msaa4x","video.enableVsync",
        "game.internalResolutionScale","game.shadowResolutionMultiplier","game.enableFpsOverlay"
    };
    public static void Write(string file,JsonObject data){
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(temp,data.ToJsonString());
            File.Move(temp,file,true);
        }finally{File.Delete(temp);}
    }
    static JsonObject Snapshot(JsonObject cfg){
        var result=new JsonObject();
        foreach(var key in Keys)
            if(cfg.ContainsKey(key))result[key]=cfg[key]?.DeepClone();
        return result;
    }
    public static void Backup(string file,JsonObject cfg){
        var backup=Path.Combine(Path.GetDirectoryName(file)!,"video-original.json");
        if(!File.Exists(backup)) Write(backup,new JsonObject {["format"]=1,["values"]=Snapshot(cfg)});
    }
    public static void Apply(string file,JsonObject cfg,string mode){
        var backup=Path.Combine(Path.GetDirectoryName(file)!,"video-original.json");
        if(mode=="restore"){
            if(!File.Exists(backup)){Console.WriteLine("Aucun profil à restaurer.");return;}
            var saved=JsonNode.Parse(File.ReadAllText(backup))!.AsObject();
            if(saved["format"]?.GetValue<int>()!=1 || saved["values"] is not JsonObject values)
                throw new InvalidDataException("Sauvegarde vidéo illisible. Réglages conservés.");
            foreach(var key in Keys){
                if(values.ContainsKey(key))cfg[key]=values[key]?.DeepClone();
                else cfg.Remove(key);
            }
            Write(file,cfg);
            File.Delete(backup);
            Console.WriteLine("Réglages vidéo précédents restaurés.");
            return;
        }
        int preset=mode switch {"toshiba"=>1,"balanced"=>2,_=>throw new ArgumentException("Profil inconnu")};
        Backup(file,cfg);
        cfg["video.windowPreset"]=preset;
        cfg["video.enableFullscreen"]=false;
        cfg["video.lockAspectRatio"]=true;
        cfg["video.wideMode"]=1;
        cfg["video.msaa4x"]=false;
        cfg["game.internalResolutionScale"]=1;
        cfg["game.shadowResolutionMultiplier"]=1;
        cfg["game.enableFpsOverlay"]=true;
        Write(file,cfg);
        Console.WriteLine((preset==1?"Toshiba · 640 × 480":"Équilibré · 960 × 720")+" · rendu 1× · ombres 1× · compteur FPS");
        Console.WriteLine("Réglages conservés. Pour revenir en arrière, utilisez ./Online --restore-video");
    }
    internal static bool LowMemory(IEnumerable<string> lines){
        foreach(var line in lines){
            var parts=line.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
            if(parts.Length!=3 || parts[2]!="kB" || !long.TryParse(parts[1],out var kb) || kb<=0)continue;
            if(parts[0]=="MemTotal:" && kb<=4L*1024*1024 || parts[0]=="MemAvailable:" && kb<1536L*1024)return true;
        }
        return false;
    }
    public static bool SuggestCompact(){
        try{return LowMemory(File.ReadLines("/proc/meminfo"));}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){return false;}
    }
}
