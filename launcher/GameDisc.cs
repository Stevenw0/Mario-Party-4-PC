using System;
using System.IO;
using System.Text.Json.Nodes;
using System.Linq;

static class GameDisc {
    public static readonly string[] Languages={"English","Deutsch","Français","Español","Italiano"};
    public static string Region(string path){
        if(!File.Exists(path))return "";
        try{
            using var f=File.OpenRead(path);
            Span<byte> h=stackalloc byte[8];
            f.ReadExactly(h);
            if(h[..4].SequenceEqual("CISO"u8)){
                if(BitConverter.ToUInt32(h[4..])==0 || f.ReadByte()!=1)return "";
                f.Position=32768;f.ReadExactly(h);
            }
            if(h.SequenceEqual("GMPE01\0\0"u8))return "USA";
            return h.SequenceEqual("GMPP01\0\0"u8)?"EUR":"";
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){return "";}
    }
    public static int Language(JsonObject cfg)=>cfg["game.language"] is JsonValue v && v.TryGetValue<int>(out int n) && n>=0 && n<5?n:2;
    public static int PalLanguage(string folder){
        string path=Path.Combine(folder,"profile","config.json");
        if(!File.Exists(path))return -1;
        var cfg=JsonNode.Parse(File.ReadAllText(path)).AsObject();
        if(Region((string)cfg["backend.isoPath"])!="EUR")return -1;
        return cfg.ContainsKey("game.language")?Language(cfg):0;
    }
}

sealed partial class Deck {
    string loadedDisc,region="";
    bool European=>region=="EUR";
    void SelectDisc(string path){
        disc=loadedDisc=path;cachedTitles=null;
        region=GameDisc.Region(path);
        if(European)settings["game.language"]=GameDisc.Language(settings);
        saves=null;
    }
    void ChangeRegion(string target=null){
        target??=European?"USA":"EUR";
        string remembered=(string)Read(preferences)["disc"+target];
        if(GameDisc.Region(remembered)==target){SelectDisc(remembered);return;}
        string dir=Path.GetDirectoryName(disc);
        if(Directory.Exists(dir)){
            string match=Directory.EnumerateFiles(dir).Where(p=>Path.GetExtension(p).ToLowerInvariant() is ".iso" or ".ciso")
                .Where(p=>Path.GetFileName(p).Contains("Party",StringComparison.OrdinalIgnoreCase)).Take(64)
                .FirstOrDefault(p=>GameDisc.Region(p)==target);
            if(match!=null){SelectDisc(match);return;}
        }
        directory=Directory.Exists(dir)?dir:"";Go("files");
    }
}
