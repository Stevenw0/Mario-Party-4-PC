using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

sealed partial class Room {
    internal string OverlayToken;
}

sealed partial class Deck {
    // Only the child process sees this temporary, read-only view. No SDK or save writes.
    string overlayToken,overlayPath;
    int overlayPlayer;
    long overlayNext,overlayLength;
    string overlayState;
    static int OverlayTab(string id)=>id switch {
        "mp4_first_present" or "mp4_castle_gates" or "mp4_happy_birthday" or "mp4_hard_mode_hero" or
        "mp4_park_champion" or "mp4_place_your_bets" or "mp4_heart_of_the_jungle" or "mp4_fearless" or
        "mp4_beach_champion" or "mp4_triple_bonus"=>1,
        "mp4_first_win" or "mp4_five_games" or "mp4_hundred_coins" or "mp4_perfect_party" or
        "mp4_all_rounder" or "mp4_one_against_all" or "mp4_versatile_winner" or "mp4_high_stakes" or
        "mp4_party_regular" or "mp4_majority_rules" or "mp4_team_spirit" or "mp4_free_for_all" or
        "mp4_both_sides" or "mp4_last_word" or "mp4_battle_veteran" or "mp4_outsmarted" or
        "mp4_grand_tour" or "mp4_crowd_favorite" or "mp4_series_champion" or "mp4_going_the_distance" or
        "mp4_straight_through" or "mp4_first_strike" or "mp4_triple_crown"=>2,
        "mp4_trust_the_dice" or "mp4_karma" or "mp4_wrong_target" or "mp4_fortunes_favorite" or
        "mp4_chaos_king" or "mp4_against_all_odds" or "mp4_rough_start" or "mp4_chaos_explorer"=>3,
        "mp4_from_nothing" or "mp4_no_safety_net" or "mp4_bowsers_playground" or "mp4_escape_from_hell" or
        "mp4_unpredictable" or "mp4_master_of_chaos" or "mp4_run_it_back" or "mp4_mushroom_jackpot" or
        "mp4_triple_trouble" or "mp4_no_shopping_required" or "mp4_minefield" or "mp4_bankruptcy_simulator"=>4,
        _=>0
    };
    static bool OverlayError(Exception ex)=>ex is IOException or UnauthorizedAccessException or JsonException
        or InvalidDataException or InvalidOperationException or OverflowException or FormatException;
    string miniAwardNotice;
    void MiniAwards(int? player,StatRound[] before,StatRound[] after){
        if(player is not int id)return;
        var boards=BoardRows().Where(b=>b.Player==id).ToArray();
        var prior=Achievements(before.Where(r=>r.Player==id).ToArray(),boards,storyAwards[id])
            .Where(a=>a.Earned).Select(a=>a.Id).ToHashSet();
        var added=Achievements(after.Where(r=>r.Player==id).ToArray(),boards,storyAwards[id])
            .Where(a=>a.Earned && !prior.Contains(a.Id)).ToArray();
        if(added.Length>0)miniAwardNotice=T("Succès","Achievements")+" · "+added[0].Label+
            (added.Length>1?" +"+(added.Length-1):"");
    }
    void BeginOverlay(){
        EndOverlay();
        overlayToken=Guid.NewGuid().ToString("N");
        overlayPath=Path.Combine(StatsDir,"view-"+overlayToken+".json");
        overlayPlayer=stats.Primary??stats.Ports[0];
        overlayNext=overlayLength=0;
        try{
            var boards=stats.Enabled?BoardRows().ToArray():Array.Empty<BoardScore>();
            WriteOverlay(boards,storyAwards);
        }catch(Exception e) when(OverlayError(e)){EndOverlay();}
    }
    void WriteOverlay(BoardScore[] boards,StoryAward[] gifts){
        int who=overlayPlayer;
        var goals=stats.Enabled?Achievements(StatRows().Where(r=>r.Player==who).ToArray(),
            boards.Where(b=>b.Player==who).ToArray(),gifts[who]):Array.Empty<Achievement>();
        string state=who+"|"+string.Join(",",goals.Select(a=>a.Value));
        if(state==overlayState)return;
        var view=new {
            profile=stats.Enabled?StatName(who):"",
            disabled=L("Enable Local statistics in MP4.exe to track achievements.","Aktiviere lokale Statistiken in MP4.exe.",
                "Active les statistiques locales dans MP4.exe pour suivre tes succès.","Activa las estadísticas locales en MP4.exe.","Attiva le statistiche locali in MP4.exe."),
            title=T("Succès","Achievements"),
            earned=L("Earned","Erreicht","Obtenu","Logrado","Ottenuto"),
            pending=L("Not earned","Nicht erreicht","Non obtenu","No obtenido","Non ottenuto"),
            progressing=L("In progress","In Arbeit","En cours","En curso","In corso"),
            toast=L("Achievement unlocked!","Erfolg freigeschaltet!","Succès débloqué !","¡Logro desbloqueado!","Obiettivo sbloccato!"),
            tabs=new[]{T("Plateaux","Boards"),L("Story","Story","Histoire","Historia","Storia"),T("Mini-jeux","Minigames"),"Chaos","Ultimate Chaos"},
            rows=goals.Select(a=>new {id=a.Id,name=a.Label,desc=a.Goal,tab=OverlayTab(a.Id),target=a.Target,value=Math.Clamp(a.Value,0,a.Target)})
        };
        Write(overlayPath,JsonSerializer.SerializeToNode(view).AsObject());
        overlayState=state;
    }
    void PollOverlay(){
        if(overlayPath==null || !stats.Enabled || boardRun==null || Environment.TickCount64<overlayNext)return;
        overlayNext=Environment.TickCount64+400;
        try{
            var file=new FileInfo(boardRun.Receipt);
            if(!file.Exists || file.Length==overlayLength || file.Length>4*1024*1024)return;
            var text=File.ReadAllText(file.FullName);
            if(!text.EndsWith('\n'))return;
            var next=BoardRows().ToList();
            var gifts=ReadResults(boardRun,room,text.Replace("\r","").Split('\n',StringSplitOptions.RemoveEmptyEntries),
                next,out var fresh,out var primary);
            if(stats.Primary==null){
                int gift=Array.FindIndex(fresh,v=>v!=StoryAward.None);
                overlayPlayer=primary??(gift>=0?gift:stats.Ports[0]);
            }
            WriteOverlay(next.ToArray(),gifts);
            overlayLength=file.Length;
        }catch(Exception e) when(OverlayError(e)){} // transient write or incomplete result
    }
    void EndOverlay(){
        if(overlayPath!=null)try{File.Delete(overlayPath);}catch(Exception e) when(OverlayError(e)){}
        overlayPath=overlayState=overlayToken=null;
    }
}
