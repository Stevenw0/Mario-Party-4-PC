using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Diagnostics;

sealed partial class Room {
    internal BoardTracking Tracking;
    internal int LocalOffset=>offset;
    internal int BoardSeconds=>(int)(Math.Max(0L,(long)elapsedFrames+Frames-restoredFrame)/60);
}

// Only a random run key is linked to each locally observed turn. Never send profile IDs.
sealed class BoardTracking {
    internal readonly string Token=Guid.NewGuid().ToString("N");
    internal readonly long Started=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    internal readonly int[] Players;
    internal string Series;
    readonly string dir;
    internal string Receipt=>Path.Combine(dir,"board-"+Token+".txt");
    internal BoardTracking(string directory,int[] players){
        dir=directory;Players=players.ToArray();Series=Token;
    }
    internal void Configure(ProcessStartInfo app){
        try{Directory.CreateDirectory(dir);}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){return;}
        app.Environment["PB_BOARD_STATS"]=Token;
    }
    internal void Checkpoint(string id,bool resume){
        try{
            string folder=Directory.CreateDirectory(Path.Combine(dir,"Checkpoints")).FullName;
            string file=Path.Combine(folder,id+".id");
            if(resume && File.Exists(file)){
                string previous=File.ReadAllText(file);
                if(Guid.TryParseExact(previous,"N",out _))Series=previous;
            }
            File.WriteAllText(file,Series);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }
}

sealed partial class Deck {
    sealed record BoardScore(string Key,DateTimeOffset Date,string Region,string Rules,bool Online,
        int Board,int Turns,bool Team,int Player,int Character,int Place,int Stars,int Coins,int Seconds,int? Handicap=null,int BestStreak=0,
        int[] Games=null,bool LastWin=false,bool Majority=false,int SoloWins=0,bool TrioWin=false,
        int BattlesWon=0,int LargestPot=0,bool ExpertWin=false,bool MiniBonus=false,
        bool? BonusEnabled=null,int MiniCoins=0,bool LedEveryTurn=false,bool LastBeforeFive=false,bool Story=false,bool TripleBonus=false,ActionSummary Actions=null);
    [Flags] enum StoryAward { None=0, Present=1, Castle=2, Finale=4, Hard=8 }
    StoryAward[] storyAwards=new StoryAward[4];
    static void ObserveGift(string line,BoardTracking run,StoryAward[] earned){
        var f=line.Split(' ');
        if(f.Length!=6 || f[0]!=run.Token || f[1]!="gift" ||
            !int.TryParse(f[2],out int port) || port<0 || port>=run.Players.Length ||
            !int.TryParse(f[3],out int board) || board is <0 or >5 ||
            !int.TryParse(f[4],out int cleared) || cleared is <0 or >31 ||
            !int.TryParse(f[5],out int difficulty) || difficulty is <0 or >4)return;
        int player=run.Players[port];
        if(player is <0 or >3)return;
        var flags=StoryAward.Present;
        if(cleared==31)flags|=StoryAward.Castle;
        if(board==5){
            flags|=StoryAward.Finale;
            // Story difficulty is fixed for the campaign. 4 randomizes CPU strength.
            if(cleared==31 && difficulty is 2 or 3)flags|=StoryAward.Hard;
        }
        earned[player]|=flags;
    }
    int boardFilter;
    BoardTracking boardRun;
    List<BoardScore> boardRows;
    string BoardFile=>Path.Combine(StatsDir,"boards.json");
    List<BoardScore> BoardRows(){
        if(boardRows!=null)return boardRows;
        storyAwards=new StoryAward[4];
        if(!File.Exists(BoardFile))return boardRows=new();
        var data=Read(BoardFile);
        var saved=data["storyAwards"]?.Deserialize<StoryAward[]>()??new StoryAward[4];
        if(saved.Length!=4 || saved.Any(f=>(uint)f>15))throw new InvalidDataException();
        storyAwards=saved;
        var rows=data["boards"]?.Deserialize<List<BoardScore>>();
        if(rows==null || rows.Any(r=>r==null || string.IsNullOrEmpty(r.Key) || r.Player is <0 or >3 ||
            !ModesConfig.Valid(r.Rules) || (r.Team && r.Place>2) || r.Character is <0 or >7 || r.Board is <0 or >5 || r.Place is <1 or >4 ||
            (r.Games!=null && (r.Games.Length>r.Turns || r.Games.Any(g=>g is < -443 or >443 || Math.Abs(g)<401))) ||
            r.SoloWins<0 || r.SoloWins>r.Turns || r.BattlesWon<0 || r.BattlesWon>4*r.Turns ||
            r.LargestPot is <0 or >3996 || r.MiniCoins<0 || r.MiniCoins>32767*r.Turns ||
            r.Handicap is <0 or >9 || r.BestStreak<0 || r.BestStreak>r.Turns || r.Stars is <0 or >999 || r.Coins is <0 or >999 || r.Seconds<0 || r.Turns is <5 or >50))
            throw new InvalidDataException(T("Historique des plateaux illisible","Unreadable board history"));
        return boardRows=rows;
    }
    static List<BoardScore> ParseBoard(string line,BoardTracking run,int number,string region,string mode,
        bool online,int offset,int seats,int duration,ref long previous,RoundHistory history=null){
        var fields=line.Split(' ');
        if(fields.Length is not (29 or 33 or 34 or 35) || fields[0]!=run.Token || !long.TryParse(fields[1],out var stamp) ||
           stamp<previous || stamp>DateTimeOffset.UtcNow.ToUnixTimeSeconds()+60)throw new InvalidDataException();
        int ReadNumber(int index,int max,int min=0){
            if(!int.TryParse(fields[index],out var value) || value<min || value>max)throw new InvalidDataException();
            return value;
        }
        int board=ReadNumber(2,5),turns=ReadNumber(3,50,5);
        bool team=ReadNumber(4,1)==1;
        bool story=fields.Length==35 && ReadNumber(34,1)==1;
        if(story && (team || online))return new();
        string key=run.Series+"-"+number;
        var result=new List<BoardScore>();
        var ports=new HashSet<int>();
        for(int i=5;i<29;i+=6){
            int port=ReadNumber(i,3),cpu=ReadNumber(i+1,1),character=ReadNumber(i+2,7);
            int place=ReadNumber(i+3,team?2:4,1),stars=ReadNumber(i+4,999),coins=ReadNumber(i+5,999);
            if(cpu!=0 || port<offset || port>=offset+seats)continue;
            if(!ports.Add(port))throw new InvalidDataException();
            var score=new BoardScore(key,DateTimeOffset.FromUnixTimeSeconds(stamp),region,mode,online,board,turns,team,
                run.Players[port-offset],character,place,stars,coins,online?duration:checked((int)(stamp-previous)),
                fields.Length>=33?ReadNumber(29+(i-5)/6,9):null,history?.Best(board,turns,port)??0,
                BonusEnabled:fields.Length>=34?ReadNumber(33,1)==1:null,Story:story);
            result.Add(history?.Complete(score,port)??score);
        }
        previous=stamp;
        return result;
    }
    StoryAward[] ReadResults(BoardTracking run,Room network,IEnumerable<string> lines,List<BoardScore> next,
        out StoryAward[] gifts,out int? primary){
            primary=null;
            long previous=run.Started;int number=0;
            gifts=new StoryAward[4];
            var history=new RoundHistory();
            foreach(string line in lines){
                if(line.StartsWith(run.Token+" gift ",StringComparison.Ordinal)){
                    if(network==null)ObserveGift(line,run,gifts);
                    continue;
                }
                if(line==run.Token+" begin"){
                    history=new RoundHistory();
                    continue;
                }
                if(line.StartsWith(run.Token+" action ",StringComparison.Ordinal) ||
                   line.StartsWith(run.Token+" round ",StringComparison.Ordinal) ||
                   line.StartsWith(run.Token+" standing ",StringComparison.Ordinal) ||
                   line.StartsWith(run.Token+" battle ",StringComparison.Ordinal) ||
                   line.StartsWith(run.Token+" mgbonus ",StringComparison.Ordinal)){
                    history.Observe(line);
                    continue;
                }
                var result=ParseBoard(line,run,number++,region,network?.Rules??mode,network!=null,
                    network?.LocalOffset??0,network?.Seats??4,network?.BoardSeconds??0,ref previous,history);
                history=new RoundHistory();
                if(result.Count>0 && !next.Any(r=>r.Key==result[0].Key)){
                    primary=PrimaryProfile(run.Players.Where(id=>result.Any(row=>row.Player==id)));
                    next.AddRange(result);
                }
            }
            return storyAwards.Zip(gifts,(a,b)=>a|b).ToArray();
    }
    void FinishBoard(Room network,int exitCode){
        var run=boardRun;boardRun=null;
        if(run==null)return;
        if(network!=null && stats.Enabled && stats.ShareAchievements && exitCode==0)
            Recomp.CheckSession(network.UnlockAll,!string.IsNullOrEmpty(network.ResumeKey));
        if(network!=null && network.Game!=0){
            if(exitCode!=0 || !stats.Enabled || network.Game is <401 or >443)return;
            // Direct online games use character i on port i. The lobby can move this PC's block.
            int first=network.LocalOffset;
            statRun=new(run.Token,run.Token,network.Game,-2,((1<<network.Seats)-1)<<first,
                Enumerable.Range(0,4).Select(i=>run.Players[(i+4-first)%4]).ToArray(),new[]{0,1,2,3},0);
            FinishStats(secondsPlayed:network.Frames/60);
            return;
        }
        if(!File.Exists(run.Receipt))return;
        try{
            if(!stats.Enabled || (network!=null && exitCode!=0))return;
            using var guard=new FileStream(Path.Combine(StatsDir,"write.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            boardRows=null;
            var old=BoardRows();var next=old.ToList();
            var merged=ReadResults(run,network,File.ReadLines(run.Receipt),next,out var gifts,out var primary);
            if(next.Count!=old.Count)lastHuman=primary;
            if(next.Count!=old.Count || !merged.SequenceEqual(storyAwards)){
                Write(BoardFile,new JsonObject{["boards"]=JsonSerializer.SerializeToNode(next),
                    ["storyAwards"]=JsonSerializer.SerializeToNode(merged)});
                boardRows=next;
                var prior=storyAwards;
                storyAwards=merged;
                PublishNewBoards(next.Skip(old.Count).ToArray(),prior);
                foreach(int id in run.Players.Where(id=>id is >=0 and <4 && merged[id]!=prior[id]).Distinct()){
                    lastHuman=id;
                    if(stats.ShareAchievements && Recomp.Active && PrimaryProfile(new[]{id})==id)
                        PublishResults(id,StatRows().Where(r=>r.Player==id).ToArray(),
                            next.Where(b=>b.Player==id).ToArray(),0,0,prior[id],gifts[id]);
                }
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException or OverflowException){
            statWarning=T("Résultats de plateau non enregistrés.","Board results not saved.");
        }finally{
            try{File.Delete(run.Receipt);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        }
    }
    void BoardStatsPage(){
        title=T("Résultats des plateaux","Board results");
        int who=statPlayer;
        var list=BoardRows().Where(r=>r.Player==who).Reverse().ToArray();
        SelectList(T("Profil","Profile"),Enumerable.Range(0,4).Select(StatName).ToArray(),who,n=>{statPlayer=n;index=first=0;});
        SelectList(T("Plateau","Board"),Enumerable.Range(0,Room.Boards.Length).Select(BoardName).Prepend(T("Tous","All")).ToArray(),
            boardFilter,n=>{boardFilter=n;index=1;first=0;});
        if(boardFilter!=0)list=list.Where(r=>r.Board==boardFilter-1).ToArray();
        int wins=list.Count(r=>r.Place==1);
        var duration=TimeSpan.FromSeconds(list.Sum(r=>(long)r.Seconds));
        Add(T("Parties terminées","Completed games"),list.Length.ToString(),
            $"{wins} "+T("victoires","wins")+$" · {list.Length-wins} "+T("défaites","losses")+
            $" · {(int)duration.TotalHours} h {duration.Minutes} min",()=>{});
        Add(T("Taux de victoire","Win rate"),list.Length==0?"—":((double)wins/list.Length).ToString("P0"),
            T("En équipe, la place de l’équipe compte pour chaque partenaire.","In team mode each partner gets the team's place."),()=>{});
        Add(T("Étoiles","Stars"),list.Sum(r=>(long)r.Stars).ToString(),T("Total final, bonus compris. Record","Final total including bonuses. Best")+" · "+list.Select(r=>r.Stars).DefaultIfEmpty().Max(),()=>{});
        Add(T("Pièces finales","Final coins"),list.Sum(r=>(long)r.Coins).ToString(),T("Record en fin de partie","Best final balance")+" · "+list.Select(r=>r.Coins).DefaultIfEmpty().Max(),()=>{});
        foreach(var r in list.Take(50)){
            var place=r.Place==1?T("1er","1st"):"#"+r.Place;
            string kind=r.Online?T("En ligne","Online"):"Local";
            if(r.Team)kind+=T(" · Équipe"," · Team");
            Add(BoardName(r.Board)+" · "+characters[r.Character],place+" · "+r.Stars+" ★",
                $"{r.Date.ToLocalTime():dd/MM/yyyy} · {r.Region} · {kind} · {r.Turns} "+T("tours","turns")+
                $" · {r.Coins} "+T("pièces","coins")+$" · {r.Seconds/60} min · "+Rules(r.Rules),()=>{});
        }
        Add(T("Retour","Back"),"",T("Les 50 dernières parties. Export complet dans Mes résultats.","Latest 50 games. Full export in My results."),Back);
    }
}
