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
        int Board,int Turns,bool Team,int Player,int Character,int Place,int Stars,int Coins,int Seconds);
    int boardFilter;
    BoardTracking boardRun;
    List<BoardScore> boardRows;
    string BoardFile=>Path.Combine(StatsDir,"boards.json");
    List<BoardScore> BoardRows(){
        if(boardRows!=null)return boardRows;
        if(!File.Exists(BoardFile))return boardRows=new();
        var rows=Read(BoardFile)["boards"]?.Deserialize<List<BoardScore>>();
        if(rows==null || rows.Any(r=>r==null || string.IsNullOrEmpty(r.Key) || r.Player is <0 or >3 ||
            !ModesConfig.Valid(r.Rules) || (r.Team && r.Place>2) || r.Character is <0 or >7 || r.Board is <0 or >5 || r.Place is <1 or >4 ||
            r.Stars is <0 or >999 || r.Coins is <0 or >999 || r.Seconds<0 || r.Turns is <5 or >50))
            throw new InvalidDataException(T("Historique des plateaux illisible","Unreadable board history"));
        return boardRows=rows;
    }
    static List<BoardScore> ParseBoard(string line,BoardTracking run,int number,string region,string mode,
        bool online,int offset,int seats,int duration,ref long previous){
        var fields=line.Split(' ');
        if(fields.Length!=29 || fields[0]!=run.Token || !long.TryParse(fields[1],out var stamp) ||
           stamp<previous || stamp>DateTimeOffset.UtcNow.ToUnixTimeSeconds()+60)throw new InvalidDataException();
        int ReadNumber(int index,int max,int min=0){
            if(!int.TryParse(fields[index],out var value) || value<min || value>max)throw new InvalidDataException();
            return value;
        }
        int board=ReadNumber(2,5),turns=ReadNumber(3,50,5);
        bool team=ReadNumber(4,1)==1;
        string key=run.Series+"-"+number;
        var result=new List<BoardScore>();
        var ports=new HashSet<int>();
        for(int i=5;i<29;i+=6){
            int port=ReadNumber(i,3),cpu=ReadNumber(i+1,1),character=ReadNumber(i+2,7);
            int place=ReadNumber(i+3,team?2:4,1),stars=ReadNumber(i+4,999),coins=ReadNumber(i+5,999);
            if(cpu!=0 || port<offset || port>=offset+seats)continue;
            if(!ports.Add(port))throw new InvalidDataException();
            result.Add(new(key,DateTimeOffset.FromUnixTimeSeconds(stamp),region,mode,online,board,turns,team,
                run.Players[port-offset],character,place,stars,coins,online?duration:checked((int)(stamp-previous))));
        }
        previous=stamp;
        return result;
    }
    void FinishBoard(Room network,int exitCode){
        var run=boardRun;boardRun=null;
        if(run==null)return;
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
            long previous=run.Started;int number=0;
            foreach(string line in File.ReadLines(run.Receipt)){
                var result=ParseBoard(line,run,number++,region,network?.Rules??mode,network!=null,
                    network?.LocalOffset??0,network?.Seats??4,network?.BoardSeconds??0,ref previous);
                if(result.Count>0 && !next.Any(r=>r.Key==result[0].Key))next.AddRange(result);
            }
            if(next.Count!=old.Count){
                Write(BoardFile,new JsonObject{["boards"]=JsonSerializer.SerializeToNode(next)});
                boardRows=next;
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
