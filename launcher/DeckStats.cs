using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

// Player IDs remain stable when controller ports, teams or display names change.
sealed partial class Deck {
    sealed class StatProfiles {
        public bool Enabled {get;set;}=true;
        // Persist only explicit choices, not the default of the last launch environment.
        [JsonPropertyName("ShareAchievements"),JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
        public bool? SharingPreference {get;set;}
        [JsonIgnore]
        public bool ShareAchievements {
            get=>SharingPreference ?? !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("RL_SESSION"));
            set=>SharingPreference=value;
        }
        public int? Primary {get;set;}
        public string[] Names {get;set;}=new[]{"J1","J2","J3","J4"};
        public int[] Ports {get;set;}=new[]{0,1,2,3};
    }
    sealed record StatRound(string Key,DateTimeOffset Date,string Region,int Mode,int Game,int Player,
        int Character,int Seconds,int? Coins,string Result,bool Champion,int CupLength=0,int CupLimit=0,bool SoloWin=false,bool ExpertWin=false);
    sealed record StatRun(string Key,string Token,int Game,int Mode,int Mask,int[] Players,int[] Cast,long Start,int SoloPort=-1,int ExpertPort=-1);
    StatProfiles stats=new();
    StatRun statRun;
    int statPlayer;
    int? lastHuman;
    int? PrimaryProfile(IEnumerable<int> localHumans){
        if(!stats.Enabled)return null;
        return localHumans.Cast<int?>().FirstOrDefault(id=>stats.Primary==null || id==stats.Primary);
    }
    string statWarning="";
    string StatsDir=>Path.Combine(profile,"Stats");
    string StatsFile=>Path.Combine(StatsDir,"profiles.json");
    string RoundsFile=>Path.Combine(StatsDir,"rounds.json");
    List<StatRound> statRows;
    void LoadStats(){
        if(!File.Exists(StatsFile))return;
        try{
            var saved=JsonSerializer.Deserialize<StatProfiles>(File.ReadAllText(StatsFile));
            if(saved?.Names?.Length!=4 || saved.Names.Any(n=>string.IsNullOrWhiteSpace(n) || n.Length>16) ||
               saved.Ports==null || !saved.Ports.Order().SequenceEqual(new[]{0,1,2,3}))throw new InvalidDataException();
            if(saved.Primary is <0 or >3)saved.Primary=null;
            stats=saved;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException){
            stats.Enabled=false;
            statWarning=T("Profils illisibles. Suivi désactivé.","Unreadable profiles. Tracking off.");
        }
    }
    void SaveStats()=>Write(StatsFile,JsonSerializer.SerializeToNode(stats).AsObject());
    void SwapPort(int port,int delta){
        int next=Cycle(stats.Ports[port],delta,4),other=Array.IndexOf(stats.Ports,next);
        (stats.Ports[port],stats.Ports[other])=(stats.Ports[other],stats.Ports[port]);
        SaveStats();
    }
    List<StatRound> StatRows(){
        if(statRows!=null)return statRows;
        if(!File.Exists(RoundsFile))return statRows=new();
        var rows=Read(RoundsFile)["rounds"]?.Deserialize<List<StatRound>>();
        if(rows==null || rows.Any(r=>r==null || string.IsNullOrEmpty(r.Key) || r.Player is <0 or >3 ||
            r.Character is <0 or >7 || FindMini(r.Game)==null || r.Mode is <-2 or >2 ||
            r.Seconds<0 || r.Coins is <0 or >1998 || r.Result is not ("win" or "loss" or "draw" or "played")))
            throw new InvalidDataException(T("Historique illisible","Unreadable history"));
        return statRows=rows;
    }
    void StartStats(System.Diagnostics.ProcessStartInfo app,Mini m){
        statRun=null;
        if(!stats.Enabled)return;
        if(stats.ShareAchievements)Recomp.Start();
        string token=playingCup?cup.Ticket:Guid.NewGuid().ToString("N");
        int count=Math.Min(humans,m.Slots);
        if(!playingCup && m.Id is >=401 and <=443){
            app.Environment["PB_SERIES"]=token;
            app.Environment["PB_ORDER"]="0123";
            app.Environment["PB_HUMAN_MASK"]=((1<<count)-1).ToString();
        }
        statRun=new(playingCup?cup.SeriesId+"-"+cup.Round:token,token,m.Id,playingCup?cup.Kind:-1,
            playingCup?cup.HumanMask:(1<<count)-1,stats.Ports.ToArray(),(playingCup?cup.Cast:cast).ToArray(),
            System.Diagnostics.Stopwatch.GetTimestamp(),
            m.Type==1 && m.Id!=422?(playingCup?cup.Order[0]:0):-1,
            m.Type==0 && m.Id!=408 && !playingCup && count==1 && difficulty==3?0:-1);
    }
    void FinishStats(int[] points=null,int? secondsPlayed=null){
        var run=statRun;statRun=null;
        if(!stats.Enabled || run==null)return;
        try{
            if(run.Mode<0 && run.Game is >=401 and <=443 && File.Exists(ResultPath))
                points=new Competition{Game=run.Game,Ticket=run.Token}.Parse(File.ReadAllText(ResultPath));
            if(run.Mode==-2){
                if(points==null)return;
                try{File.Delete(ResultPath);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
            }
            // Re-read after the game so replaying a checkpoint cannot count the same round twice.
            using var guard=new FileStream(Path.Combine(StatsDir,"write.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            statRows=null;
            var rows=StatRows();
            if(rows.Any(r=>r.Key==run.Key))return;
            int seconds=secondsPlayed??(int)System.Diagnostics.Stopwatch.GetElapsedTime(run.Start).TotalSeconds;
            lastHuman=PrimaryProfile(Enumerable.Range(0,4).Where(i=>(run.Mask&(1<<i))!=0).Select(i=>run.Players[i]));
            var next=rows.ToList();
            for(int i=0;i<4;i++){
                if((run.Mask&(1<<i))==0)continue;
                string result=points==null?"played":points.Max()==points.Min()?"draw":points[i]==points.Max()?"win":"loss";
                next.Add(new(run.Key,DateTimeOffset.UtcNow,region,run.Mode,run.Game,run.Players[i],run.Cast[i],
                    seconds,points?[i],result,run.Mode>=0 && cup.Done && cup.Winners.Contains(i),
                    run.Mode>=0?cup.Round:0,run.Mode>=0?cup.Limit:0,
                    result=="win" && i==run.SoloPort && points.Count(n=>n==points[i])==1,
                    result=="win" && i==run.ExpertPort && points.Count(n=>n==points[i])==1));
            }
            if(next.Count==rows.Count)return;
            Write(RoundsFile,new JsonObject{["rounds"]=JsonSerializer.SerializeToNode(next)});
            statRows=next;
            var saved=next.ToArray();
            PublishNewRounds(lastHuman,saved);
            try{MiniAwards(lastHuman,rows.ToArray(),saved);}catch(Exception e) when(OverlayError(e)){}
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException){
            statWarning=T("Statistiques non enregistrées.","Statistics not saved.");
        }
    }
    string StatName(int i)=>stats.Names[i]+" · #"+(i+1);
    void ExportStats(int id){
        var list=StatRows().Where(r=>r.Player==id).ToArray();
        string file=Path.Combine(StatsDir,$"export-{id+1}.json");
        var boards=BoardRows().Where(r=>r.Player==id).ToArray();
        Write(file,JsonSerializer.SerializeToNode(new {Name=stats.Names[id],Awards=Awards(list,boards,storyAwards[id]),AwardIds=Achievements(list,boards,storyAwards[id]).Where(a=>a.Earned).Select(a=>a.Id),Rounds=list,Boards=boards}).AsObject());
        message=T("Export enregistré · ","Export saved · ")+"Jeu/profile/Stats/"+Path.GetFileName(file);
    }
    void StatsMenu(){
        title=T("Statistiques locales","Local statistics");
        SwitchList(T("Activer le suivi","Enable tracking"),stats.Enabled,v=>{
            stats.Enabled=v;SaveStats();index=first=0;
        },statWarning!=""?statWarning:L("Local history. Enable RecompLauncher separately under My results > Achievements.","Lokaler Verlauf. RecompLauncher unter Meine Ergebnisse > Erfolge aktivieren.","Historique local. Active RecompLauncher séparément dans Mes résultats > Succès.","Historial local. Activa RecompLauncher en Mis resultados > Logros.","Cronologia locale. Attiva RecompLauncher in I miei risultati > Obiettivi."));
        Add(T("Mes résultats","My results"),"",T("Historique, succès et export par profil.","History, achievements and export per profile."),
            ()=>{statPlayer=stats.Primary??lastHuman??stats.Ports[0];Go("statDetail");});
        Link(T("Plateaux","Boards"),"statBoards",T("Résultats locaux et en salon, étoiles et pièces finales.","Local and online results, stars and final coins."));
        Link(T("Classement local","Local ranking"),"statRank",T("Au choix, victoires en mini-jeu ou sur plateau.","Choose minigame wins or board wins."));
        for(int i=0;i<4;i++){
            int port=i;
            SelectList(T("Manette ","Controller ")+(port+1),Enumerable.Range(0,4).Select(StatName).ToArray(),stats.Ports[i],n=>SwapPort(port,n-stats.Ports[port]),
                T("Échange les profils des deux manettes. Les historiques suivent les profils.","Swap player assignments. History follows each profile."));
        }
        Add(T("Retour","Back"),"",T("Désactiver le suivi conserve les résultats existants.","Turning tracking off keeps existing results."),Back);
    }
    bool rankBoards;
    void StatsPage(){
        if(page=="stats"){StatsMenu();return;}
        List<StatRound> rows;
        List<BoardScore> boards;
        try{
            if(page=="statBoards"){BoardStatsPage();return;}
            rows=StatRows();
            boards=page is "statDetail" or "statRank" or "statAwards"?BoardRows():new();
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException){
            title=T("Historique illisible","Unreadable history");
            Add(T("Retour","Back"),"",T("Le fichier est conservé sans modification.","The file is left untouched."),Back);
            return;
        }
        if(page=="statRank"){
            title=T("Classement local","Local ranking");
            SelectList(T("Catégorie","Category"),new[]{T("Mini-jeux","Minigames"),T("Plateaux","Boards")},rankBoards?1:0,n=>rankBoards=n==1);
            int Wins(int i)=>rankBoards?boards.Count(r=>r.Player==i && r.Place==1):rows.Count(r=>r.Player==i && r.Result=="win");
            foreach(int id in Enumerable.Range(0,4).OrderByDescending(Wins)){
                string count=rankBoards?boards.Count(r=>r.Player==id)+T(" parties"," games"):rows.Count(r=>r.Player==id)+T(" manches"," rounds");
                Add(StatName(id),Wins(id)+T(" vic."," wins"),count,
                    ()=>{statPlayer=id;boardFilter=0;Go(rankBoards?"statBoards":"statDetail");});
            }
            return;
        }
        int who=statPlayer;
        var list=rows.Where(r=>r.Player==who).Reverse().ToArray();
        title=page=="statHistory"?T("Historique","History"):T("Mes résultats","My results");
        SelectList(T("Profil","Profile"),Enumerable.Range(0,4).Select(StatName).ToArray(),who,n=>{statPlayer=n;index=first=0;});
        if(page=="statAwards"){
            ShowAchievements(list,boards.Where(r=>r.Player==who).ToArray(),storyAwards[who]);
            return;
        }
        if(page=="statRecords"){
            title=T("Records par jeu","Minigame records");
            foreach(var group in list.GroupBy(r=>r.Game).OrderBy(g=>MiniTitle(FindMini(g.Key)))){
                var high=group.Where(r=>r.Coins.HasValue).MaxBy(r=>r.Coins);
                Add(MiniTitle(FindMini(group.Key)),high==null?"—":high.Coins+T(" pièces"," coins"),
                    group.Count()+T(" manches · "," rounds · ")+group.Count(r=>r.Result=="win")+T(" victoires"," wins")+
                    (high==null?"":" · "+characters[high.Character]+$" · {high.Date.ToLocalTime():dd/MM/yyyy}"),()=>{});
            }
            Add(T("Retour","Back"),"",T("Meilleur gain de pièces par mini-jeu.","Best coin reward per minigame."),Back);
            return;
        }
        if(page=="statHistory"){
            foreach(var r in list.Take(50)){
                string result=r.Result switch{"win"=>T("Victoire","Win"),"loss"=>T("Défaite","Loss"),"draw"=>T("Égalité","Draw"),_=>T("Joué","Played")};
                string modeName=r.Mode==-2?T("En ligne","Online"):r.Mode<0?T("Mini-jeu","Minigame"):CupName(r.Mode);
                Add(MiniTitle(FindMini(r.Game)),result,$"{r.Date.ToLocalTime():dd/MM/yyyy HH:mm} · {r.Region} · {modeName} · {characters[r.Character]} · {r.Seconds} s · "+(r.Coins?.ToString()??"—")+T(" pièces"," coins"),()=>{});
            }
            Add(T("Retour","Back"),"",T("Les 50 dernières manches figurent ici. L’export contient tout.","Latest 50 rounds here. Export includes all."),Back);
            return;
        }
        Field(T("Nom","Name"),stats.Names[who],16,name=>{
            if(name.Length>0){stats.Names[who]=name;SaveStats();}
        },T("Le nom peut changer sans perdre les résultats.","Rename without losing results."));
        int wins=list.Count(r=>r.Result=="win"),losses=list.Count(r=>r.Result=="loss"),draws=list.Count(r=>r.Result=="draw");
        var time=TimeSpan.FromSeconds(list.Sum(r=>(long)r.Seconds));
        Link(T("Historique","History"),"statHistory",T("Temps de jeu, chargements inclus","Play time including loading")+$" · {(int)time.TotalHours} h {time.Minutes} min {time.Seconds} s",list.Length+T(" manches"," rounds"));
        Add(T("Taux de victoire","Win rate"),wins+losses==0?"—":((double)wins/(wins+losses)).ToString("P0"),
            $"{wins} "+T("victoires","wins")+$" · {losses} "+T("défaites","losses")+$" · {draws} "+T("égalités. Taux hors égalités.","draws. Rate excludes draws."),()=>{});
        var best=list.Where(r=>r.Coins.HasValue).MaxBy(r=>r.Coins);
        Link(T("Pièces et records","Coins and records"),"statRecords",
            best==null?"—":T("Record de manche","Round record")+" · "+best.Coins+" · "+MiniTitle(FindMini(best.Game)),list.Sum(r=>(long)(r.Coins??0)).ToString());
        var favorite=list.GroupBy(r=>r.Character).MaxBy(g=>g.Count());
        Add(T("Personnage favori","Favorite character"),favorite==null?"—":characters[favorite.Key],
            list.Select(r=>r.Game).Distinct().Count()+T(" mini-jeux différents"," different minigames"),()=>{});
        var finals=boards.Where(r=>r.Player==who).ToArray();
        Link(T("Plateaux","Boards"),"statBoards",T("Étoiles, pièces et résultats par plateau.","Stars, coins and results per board."),finals.Length+T(" parties"," games"));
        var awards=Awards(list,finals,storyAwards[who]);
        Link(T("Succès","Achievements"),"statAwards",L("View goals and progress.","Ziele und Fortschritt anzeigen.","Voir les objectifs et la progression.","Ver objetivos y progreso.","Mostra obiettivi e progressi."),awards.Length+"/"+AwardCount);
        Add(T("Exporter ce profil","Export profile"),"JSON",T("Copie locale de vos résultats dans Jeu/profile/Stats.","Local copy of your results in Jeu/profile/Stats."),()=>ExportStats(who));
    }
}
