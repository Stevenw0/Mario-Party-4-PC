using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json.Nodes;

sealed partial class Deck {
    readonly HashSet<int> favorites=new();
    readonly List<int> recent=new(),playlist=new();
    readonly Queue<int> series=new();
    readonly int[] cast={0,1,2,3};
    static readonly string[] characters={"Mario","Luigi","Peach","Yoshi","Wario","DK","Daisy","Waluigi"};
    int filter,humans=1,difficulty=2;
    Mini picked,activeMini;
    string LibraryPath=>Path.Combine(profile,"minigames.json");
    static Mini FindMini(int id)=>Mini.All.FirstOrDefault(m=>m.Id==id);
    void LoadLibrary(){
        try{
            var data=Read(LibraryPath);
            IEnumerable<int> Ids(string key){
                if(data[key] is JsonArray list)
                    foreach(var node in list)
                        if(node is JsonValue v && v.TryGetValue<int>(out int id) && FindMini(id)!=null)yield return id;
            }
            favorites.UnionWith(Ids("favorites"));
            recent.AddRange(Ids("recent").Take(30));
            playlist.AddRange(Ids("playlist").Take(30));
        }catch(System.Text.Json.JsonException){message=T("Liste illisible.","Unreadable list.");}
    }
    void SaveLibrary(){
        JsonArray ArrayOf(IEnumerable<int> ids)=>new(ids.Select(id=>(JsonNode)JsonValue.Create(id)).ToArray());
        Write(LibraryPath,new JsonObject {["favorites"]=ArrayOf(favorites),["recent"]=ArrayOf(recent),["playlist"]=ArrayOf(playlist)});
    }
    string Category(int n)=>new[]{T("Chacun pour soi","Free for all"),"1 vs 3","2 vs 2","Bowser",T("Bataille","Battle"),"",T("Histoire","Story"),"Extra",T("Duel","Duel")}[n];
    string Players(Mini m)=>m.Slots==1?"Solo":"1–"+m.Slots+" "+T("joueurs","players");
    string FormatMini(Mini m)=>m.Category switch{
        1=>T("J1 contre J2, J3 et J4","P1 vs P2, P3 and P4"),
        2=>T("J1 et J2 contre J3 et J4","P1 and P2 vs P3 and P4"),
        _=>Category(m.Category)};
    string Guide(Mini m)=>m.Type<5?T("Aperçu et commandes sur l’écran d’instructions du jeu.","See the in-game instructions for the preview and controls."):
        m.Id switch {
            433=>T("Placez-vous sous le ballon et renvoyez-le dans le camp adverse.","Move under the ball and return it across the net."),
            442=>T("Cherchez le pétrole et forez le plus de puits possible.","Find oil and drill as many wells as possible."),
            445=>T("Frappez les cibles de Bowser avec votre marteau.","Hit Bowser targets with your hammer."),
            446=>T("Retrouvez les paires avant votre adversaire.","Find matching pairs before your opponent."),
            447=>T("Repérez la statue différente des autres.","Identify the statue that differs from the rest."),
            448=>T("Choisissez une case et retournez les jetons.","Choose a space and flip chips."),
            449=>T("Poussez les carapaces vers les emplacements de même couleur.","Push shells to the matching colored spots."),
            450=>T("Évitez les attaques de Bowser et franchissez les épreuves.","Dodge Bowser’s attacks and clear the challenges."),
            451=>T("Stick pour déplacer la pièce, L/R pour tourner, A pour poser.","Move with the stick, rotate with L/R and place with A."),
            457=>T("Alternez L et R pour pousser votre adversaire.","Alternate L and R to push your opponent."),
            458=>T("Choisissez un panneau et évitez celui désigné par le dé.","Choose a panel and avoid the number rolled."),
            459=>T("Observez les réactions des patients et trouvez le malade.","Watch the patients and identify the sick one."),
            460=>T("Appuyez sur L ou R pour choisir une porte.","Press L or R to choose a door."),
            461=>T("Utilisez le stick pour esquiver les bombes.","Use the stick to dodge bombs."),
            453=>T("Guidez votre personnage sous les ouvertures avec le stick.","Use the stick to move under the openings."),
            462=>T("Sautez sur les Goombas et gardez votre équilibre.","Jump on Goombas and keep your balance."),
            463=>T("Déplacez-vous avec le stick et validez avec A.","Move with the stick and confirm with A."),
            _=>T("Entrée directe sans écran d’instructions.","Starts directly without instructions.")
        };
    static readonly int[] categories={0,1,2,3,4,6,7,8};
    Mini[] VisibleGames()=>filter switch {
        0=>Mini.All,1=>Mini.All.Where(m=>favorites.Contains(m.Id)).ToArray(),
        2=>recent.Select(FindMini).ToArray(),3=>playlist.Select(FindMini).ToArray(),
        4=>Mini.Online,_=>Mini.All.Where(m=>m.Category==categories[filter-5]).ToArray()
    };
    Mini Preview(){
        if(page=="mini")return picked;
        if(page!="catalog")return null;
        var list=VisibleGames();
        int i=index-(rows.Count-list.Length);
        return i>=0 && i<list.Length?list[i]:null;
    }
    string StartGameLabel=>T("Lancer le jeu","Start game");
    void StartSingleMini(Mini m){
        series.Clear();
        LaunchMini(m);
    }
    void Pick(Mini m){picked=m;Go("mini");}
    void Catalog(){
        title=T("Mini-jeux","Minigames");
        var list=VisibleGames();
        var labels=new[]{T("Tous","All"),T("Favoris","Favorites"),T("Historique","Recent"),T("Ma liste","Playlist"),T("En ligne","Online")}
            .Concat(categories.Select(Category)).ToArray();
        SelectList(T("Filtre","Filter")+"  ·  "+list.Length,labels,filter,n=>filter=n,
            T("Gauche et droite pour parcourir les catégories.","Left and right to browse categories."));
        if(playlist.Count>0){
            Add(T("Jouer la liste","Play playlist"),playlist.Count.ToString(),T("Les manches locales s’enchaînent. Fermez la fenêtre du jeu pour arrêter.","Local rounds play in order. Close the game window to stop."),()=>{
                series.Clear();
                foreach(int id in playlist.Skip(1))series.Enqueue(id);
                LaunchMini(FindMini(playlist[0]));
            });
            if(filter==3)Add(T("Vider la liste","Clear playlist"),"", "",()=>Ask(T("Vider la liste ?","Clear playlist?"),()=>{playlist.Clear();SaveLibrary();}));
        }
        if(list.Length==0){Add(T("Liste vide","Empty list"),"",T("Sélectionnez un jeu dans Tous.","Pick a game from All."),()=>filter=0);return;}
        Add(T("Au hasard","Random"),"",T("Tirage dans la sélection actuelle.","Pick from this selection."),()=>Pick(list[Random.Shared.Next(list.Length)]));
        foreach(var m in list)
            Add((favorites.Contains(m.Id)?"♥  ":"")+MiniTitle(m),Category(m.Category),Players(m)+" · "+FormatMini(m)+". "+Guide(m),()=>Pick(m));
    }
    void MiniSetup(){
        var m=picked;
        title=MiniTitle(m);
        int n=Math.Min(humans,m.Slots);
        Add(T("Jouer en local","Play locally"),Players(m),FormatMini(m)+". "+Guide(m),()=>StartSingleMini(m));
        if(m.Network)Add(T("Créer un salon","Host a room"),"2–4",T("Personnages et équipes prédéfinis en réseau.","Online uses fixed characters and teams."),()=>{
            turn=null;game=Array.IndexOf(ids,m.Id);Go("host");
        });
        if(m.Slots>1)Number(T("Joueurs sur ce PC","Players here"),n,1,m.Slots,v=>humans=v);
        if(n<m.Slots)SelectList("CPU",new[]{T("Facile","Easy"),T("Normal","Normal"),T("Difficile","Hard"),T("Expert","Expert")},difficulty,n=>difficulty=n);
        for(int i=0;i<m.Slots;i++){
            int seat=i;
            string label=(i<n?T("Joueur ","Player "):"CPU ")+(i+1);
            SelectList(label,characters,cast[i],next=>{
                int other=Array.IndexOf(cast,next);
                if(other>=0)cast[other]=cast[seat];
                cast[seat]=next;
            },FormatMini(m));
        }
        SwitchList(T("Favori","Favorite"),favorites.Contains(m.Id),v=>{if(v)favorites.Add(m.Id);else favorites.Remove(m.Id);SaveLibrary();});
        Add(T("Ajouter à ma liste","Add to playlist"),playlist.Count+"/30","",()=>{
            if(playlist.Count<30){playlist.Add(m.Id);SaveLibrary();}
        });
        if(playlist.Contains(m.Id))Add(T("Retirer de ma liste","Remove from playlist"),"","",()=>{playlist.Remove(m.Id);SaveLibrary();});
    }
    void LaunchMini(Mini m){
        try{Start(false,false,m);}
        finally{if(activeMini==null)series.Clear();}
    }
    void ConfigureMini(ProcessStartInfo app,Mini m){
        app.Environment["PB_ARCADE"]="1";
        app.Environment["PB_MATCH"]=m.Id.ToString();
        app.Environment["PB_SEATS"]=Math.Min(humans,m.Slots).ToString();
        app.Environment["PB_CAST"]=string.Concat(cast);
        app.Environment["PB_LEVEL"]=difficulty.ToString();
        app.Environment.Remove("PB_SERIES");
        if(playingCup)ConfigureCup(app);
        StartStats(app,m);
    }
    async System.Threading.Tasks.Task<int> MonitorMini(Process process,Mini m){
        using(process){
            long peak=0;
            var timer=Stopwatch.StartNew();
            var exited=process.WaitForExitAsync();
            while(!exited.IsCompleted){
                try{process.Refresh();peak=Math.Max(peak,process.PeakWorkingSet64);}
                catch(Exception e) when(e is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException){}
                await System.Threading.Tasks.Task.WhenAny(exited,System.Threading.Tasks.Task.Delay(500));
            }
            await exited;
            int code=process.ExitCode;
            try{
                Write(Path.Combine(profile,"Diagnostics","selector.json"),new JsonObject{
                    ["game"]=m.Id,["players"]=playingCup?cup.Humans:Math.Min(humans,m.Slots),["cast"]=string.Concat(playingCup?cup.Cast:cast),
                    ["level"]=playingCup?cup.Level:difficulty,["seconds"]=(int)timer.Elapsed.TotalSeconds,["exit"]=code,
                    ["peakMiB"]=peak/(1024*1024)});
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
            return code;
        }
    }
    string FinishMini(int code){
        var m=activeMini;activeMini=null;
        if(playingCup)return FinishCup(code);
        if(code!=46){
            series.Clear();
            return MiniTitle(m)+(code==0?T(" · interrompu"," · interrupted"):" · "+code);
        }
        FinishStats();
        recent.Insert(0,m.Id);
        if(recent.Count>30)recent.RemoveAt(30);
        SaveLibrary();
        if(series.TryDequeue(out int next)){LaunchMini(FindMini(next));return "";}
        return MiniTitle(m)+T(" · retour au menu"," · back to menu");
    }
}
