using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

// Only MP4 owns the SDK. No profile names, lobby data or filesystem paths are sent.
sealed partial class Deck {
    static class Recomp {
        const string Lib="mp4_achievements.dll";
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory),DllImport(Lib)] static extern int mp4_init();
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory),DllImport(Lib)] static extern void mp4_tick();
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory),DllImport(Lib)] static extern void mp4_load();
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory),DllImport(Lib)] static extern void mp4_casual();
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory),DllImport(Lib)] static extern void mp4_event([MarshalAs(UnmanagedType.LPUTF8Str)] string id,int prior);
        [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory),DllImport(Lib)] static extern void mp4_stop();
        static bool started,failed;
        internal static bool Active=>started && !failed;
        static void Call(Action action){
            if(failed)return;
            try{action();}
            catch(Exception e) when(e is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException){
                failed=true;
            }
        }
        internal static void Start(){
            if(started || failed || !OperatingSystem.IsWindows() ||
                (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RL_SESSION")) &&
                 string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RL_ACH_TEST"))) ||
                !File.Exists(Path.Combine(AppContext.BaseDirectory,Lib)))return;
            Call(()=>{
                mp4_init(); // Zero is also returned in offline test mode.
                started=true;
#if TRIAL
                mp4_casual();
#endif
                AppDomain.CurrentDomain.ProcessExit+=(_,_)=>Call(mp4_stop);
            });
        }
        internal static void Tick(){if(Active)Call(mp4_tick);}
        internal static void CheckSession(bool unlockAll,bool resumeTurn,bool loadCard=false){
            if(!Active)return;
            if(resumeTurn || loadCard)Loaded();
            if(unlockAll || resumeTurn)Call(mp4_casual);
        }
        internal static void Loaded(){if(Active)Call(mp4_load);}
        // One SDK session per launcher process. A prior unlock may be earned live once.
        static readonly Dictionary<string,bool> sentAsEarlier=new(StringComparer.Ordinal);
        internal static void Send(string id,bool earlier){
            if(!Active)return;
            lock(sentAsEarlier){
                if(sentAsEarlier.TryGetValue(id,out bool prior) && (!prior || earlier))return;
                Call(()=>{
                    mp4_event(id,earlier?1:0);
                    sentAsEarlier[id]=earlier;
                });
            }
        }
    }

    void PublishResults(int? primary,StatRound[] rounds,BoardScore[] boards,int newRounds,int newBoards,StoryAward? previous=null,StoryAward gifts=StoryAward.None){
        if(!stats.Enabled || !stats.ShareAchievements || primary==null || !Recomp.Active)return;
        var saved=previous??storyAwards[primary.Value];
        var before=Achievements(rounds.SkipLast(newRounds).ToArray(),boards.SkipLast(newBoards).ToArray(),saved)
            .Where(a=>a.Earned).Select(a=>a.Id).ToHashSet();
        var live=Achievements(rounds.TakeLast(newRounds).ToArray(),boards.TakeLast(newBoards).ToArray(),gifts)
            .Where(a=>a.Earned).Select(a=>a.Id).ToHashSet();
        foreach(var a in Achievements(rounds,boards,saved|gifts).Where(a=>a.Earned))
            Recomp.Send(a.Id,before.Contains(a.Id) && !live.Contains(a.Id));
        Recomp.Tick();
    }
    void PublishNewRounds(int? who,StatRound[] rows){
        if(!stats.ShareAchievements || !Recomp.Active || who==null)return;
        var mine=rows.Where(r=>r.Player==who).ToArray();
        PublishResults(who,mine,BoardRows().Where(b=>b.Player==who).ToArray(),1,0);
    }
    void PublishNewBoards(BoardScore[] added,StoryAward[] prior){
        if(!stats.ShareAchievements || !Recomp.Active)return;
        foreach(var group in added.GroupBy(b=>b.Key)){
            int? who=PrimaryProfile(stats.Ports.Where(id=>group.Any(b=>b.Player==id)));
            if(who==null)continue;
            var mine=BoardRows().Where(b=>b.Player==who).TakeWhile(b=>b.Key!=group.Key).Append(group.Single(b=>b.Player==who)).ToArray();
            PublishResults(who,StatRows().Where(r=>r.Player==who).ToArray(),mine,0,1,prior[who.Value]);
        }
    }
}