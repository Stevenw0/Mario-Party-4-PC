using System;
using System.IO;
using System.Collections.Generic;

sealed partial class Deck {
    internal static Dictionary<string,string> PlayOptions(string[] args){
        var options=new Dictionary<string,string>();
        for(int i=1;i<args.Length;i++){
            string[] parts=args[i].Split('=',2);
            string key=parts[0];
            string value=parts.Length==2?parts[1]:key=="--game" && i+1<args.Length?args[++i]:"";
            bool valid=key switch{
                "--game"=>!string.IsNullOrWhiteSpace(value),
                "--menu" or "--direct"=>parts.Length==1,
                "--rules"=>value is "classic" or "chaos" or "ultimate",
                "--fullscreen" or "--fxaa" or "--vsync"=>value is "on" or "off",
                "--scale"=>value is "0" or "1" or "2" or "3" or "4",
                "--language"=>Array.IndexOf(GameDisc.Languages,value)>=0,
                _=>false
            };
            // Older profiles may append --menu to the new default launch arguments.
            if(valid && key=="--menu" && options.ContainsKey(key))continue;
            if(!valid || !options.TryAdd(key,value))throw new ArgumentException("Invalid or repeated MP4 option: "+key);
        }
        return options;
    }

    internal static bool OpenMenu(Dictionary<string,string> options)=>
        options.ContainsKey("--menu") && !options.ContainsKey("--direct");

    internal static int Play(string[] args){
        var options=PlayOptions(args);
        string dir=Path.Combine(AppContext.BaseDirectory,"Jeu");
        string path=options.TryGetValue("--game",out var input)
            ?Path.GetFullPath(input,Environment.GetEnvironmentVariable("MP4_CALLER_DIR")??Environment.CurrentDirectory)
            :(string)Read(Path.Combine(dir,"profile","config.json"))["backend.isoPath"];
        if(OpenMenu(options) && !options.ContainsKey("--game") && !ValidDisc(path))return Run();
        if(!ValidDisc(path))throw new InvalidDataException("Select a Mario Party 4 USA or Europe Rev. 0 ISO or CISO.");
        var deck=new Deck(dir);
        deck.SelectDisc(path);
        foreach(var (key,value) in options){
            switch(key){
                case "--fullscreen":deck.settings["video.enableFullscreen"]=value=="on";break;
                case "--vsync":deck.settings["video.enableVsync"]=value=="on";break;
                case "--fxaa":deck.settings["video.fxaa"]=value=="on";break;
                case "--scale":deck.settings["game.internalResolutionScale"]=int.Parse(value);break;
                case "--language":
                    if(deck.European)deck.settings["game.language"]=Array.IndexOf(GameDisc.Languages,value);
                    break;
                case "--rules":
                    deck.mode=value switch{
                        "classic"=>deck.classicId,
                        "chaos"=>deck.chaosId,
                        _=>deck.ultimateId??UltimateId(deck.mixSeed)
                    };
                    break;
            }
        }
        if(OpenMenu(options)){
            deck.Save(false);
            if(options.ContainsKey("--rules"))ModesConfig.Remember(dir,deck.mode);
            return Run(new Deck(dir));
        }
        try{
            deck.Start(false,false);
            while(!deck.job.IsCompleted){deck.PollOverlay();Recomp.Tick();System.Threading.Thread.Sleep(16);}
            int code=deck.job.GetAwaiter().GetResult();
            deck.FinishBoard(null,code);
            return code;
        }finally{deck.EndOverlay();deck.guard?.Dispose();}
    }
}
