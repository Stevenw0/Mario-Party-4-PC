using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

sealed partial class Deck {
    readonly string folder,profile,config,preferences;
    readonly Stack<(string,int)> history=new();
    sealed record Row(string Label,string Value,string Hint,Action Run,Action<int> Adjust=null);
    readonly List<Row> rows=new();
    string page="home",message="",editing,buffer="",nick="Player",ip="127.0.0.1",relay="",invite="",disc="",mode="C";
    bool showCode,slow,unlockAll;
    string title="",question="",shared="",status="";
    int index,first,keyboard,game,delay=4,seats=1,computers=2,port=51904,network=1,limit;
    bool light,compact,exit,legacy,dirty=true,upper=true;
    Action confirm;
    Action<string> accept;
    Room.Turn turn;
    Room room;
    Task<int> job;
    FileStream guard;
    readonly object gate=new();
    JsonObject settings=new();
    string On(bool v)=>v?T("Oui","On"):T("Non","Off");
    string Rules(string v)=>BoardRules.FromId(v).Family switch{
        GameFamily.Classic=>T("Classique","Classic"),GameFamily.Chaos=>"Chaos",_=>"Ultimate Chaos"
    };
    string classicId="C",chaosId="H";
    static readonly int[] ids=Mini.Modes;
    static readonly string[] englishRules={"Boo orb target","Boo house target","Boo theft type","Hammer target","Hammer size","Swap card","Warp pipe","Warp space","Mushroom box","Item bag","Goomba roulette","Goomba bonus","Ghost train","Big Boo theft","Tea cups","Rocket route","Statue wish","Banana slip","Dolphin dock","Bowser fire","Bridges","Battle minigame","Fortune","Last five turns"};
    Deck(string dir){
        folder=dir;profile=Path.Combine(dir,"profile");config=Path.Combine(profile,"config.json");
        preferences=Path.Combine(profile,"launcher.json");
        var pref=Read(preferences);
        LoadMaps();
        LoadFriends(pref);
        titleOverrideFor=(int?)pref["titleOverrideFor"];
        unlockAll=(bool?)pref["unlockAll"]??false;
        slow=(bool?)pref["slow"]??false;
        uiLanguage=pref["uiLanguage"] is JsonValue lang && lang.TryGetValue<int>(out int id) && Array.IndexOf(languageOrder,id)>=0
            ? id : pref["english"] is JsonValue legacy && legacy.TryGetValue<bool>(out bool english) && !english ? 2 : 0;
        light=(bool?)pref["light"]??false;
        compact=(bool?)pref["compact"]??false;
        nick=(string)pref["nick"]??nick;
        mode=ModesConfig.Last(dir);
        MigrateUltimate();
        var initial=BoardRules.FromId(mode);
        if(initial.Turns.HasValue){quickTurns=initial.Turns.Value;quickPace=initial.Pace;}
        switch(initial.Family){
            case GameFamily.Classic:
                classicId=mode;

                break;
            case GameFamily.Chaos:
                chaosId=mode;plusBits=initial.Interactions;
                every=initial.Interval;percent=initial.Chance;seed=initial.Seed??seed;
                break;
            case GameFamily.Ultimate:
                mixFlags=initial.Mix;mixSeed=initial.Seed.Value;ultimateId=mode;
                break;
        }
        ReadSeeds();
        LoadStats();
        LoadPacks();
        LoadLibrary();
        Reload();
        Rebuild();
    }
    static JsonObject Read(string path)=>File.Exists(path)?(JsonNode.Parse(File.ReadAllText(path))??throw new System.Text.Json.JsonException()).AsObject():new();
    static void Write(string path,JsonObject data){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(tmp,data.ToJsonString());File.Move(tmp,path,true);}
        finally{File.Delete(tmp);}
    }
    void Reload(){
        settings=Read(config);
        var launchPrefs=Read(preferences);
        openingZoom=savedOpeningZoom=ReadDisplayInt("video.movieMode", (bool?)launchPrefs["openingZoom"]==true?1:0)==1;
        maximizeGame=savedMaximize=(bool?)launchPrefs["maximizeGame"]??((int?)settings["video.windowPreset"]??0)==0;
        SelectDisc((string)settings["backend.isoPath"]??"");
    }
    void Preferences(){
        var data=Read(preferences);
        if(titleOverrideFor.HasValue)data["titleOverrideFor"]=titleOverrideFor.Value;
        data["unlockAll"]=unlockAll;
        data["slow"]=slow;data["english"]=uiLanguage==0;data["uiLanguage"]=uiLanguage;data["light"]=light;data["compact"]=compact;data["nick"]=nick;
        if(region!="" && disc==(string)settings["backend.isoPath"])data["disc"+region]=disc;
        Write(preferences,data);
    }
    static bool ValidDisc(string path)=>GameDisc.Region(path)!="";
    void Save(bool launching){
        if(disc!=loadedDisc || GameDisc.Region(disc)!=region)SelectDisc(disc);
        if((launching || (disc.Length>0 && disc!=(string)settings["backend.isoPath"])) && !ValidDisc(disc))
            throw new InvalidDataException(T("Choisissez un disque USA ou Europe Rev. 0.","Select a USA or Europe Rev. 0 disc."));
        if(disc=="" && !string.IsNullOrEmpty((string)settings["backend.isoPath"])){
            settings["backend.isoPath"]="";settings["backend.isoVerification"]=0;
        }
        if(disc!=(string)settings["backend.isoPath"] && disc.Length>0){
            settings["backend.isoPath"]=disc;settings["backend.isoVerification"]=0;
        }
        if(launching){
            foreach(var k in new[]{"backend.skipBootSequence","backend.skipPreLaunchUI","backend.wasPresetChosen"})settings[k]=true;
            settings["game.pauseOnFocusLost"]=false;
        }
        if(File.Exists(config) && !JsonNode.DeepEquals(settings,Read(config)) && (!launching || !File.Exists(config+".deck-backup")))
            File.Copy(config,config+".deck-backup",true);
        if(openingZoom && !settings.ContainsKey("video.movieMode"))settings["video.movieMode"]=1;
        openingZoom=MovieMode==1;
        Write(config,settings);
        var prefs=Read(preferences);prefs["maximizeGame"]=maximizeGame;prefs["openingZoom"]=openingZoom;Write(preferences,prefs);
        savedMaximize=maximizeGame;savedOpeningZoom=openingZoom;Preferences();
    }
    void Go(string next){
        drop=null;
        if(page=="browser")StopSearch();
        if(next=="browser"){found=Array.Empty<Room.Found>();SearchRooms();}
        if(next is "rules" or "review")ultimateSection=-1;
        if(next=="host"){advanced=showNetwork=false;hostPass="";if(network==2)network=1;}
        if(next=="turns")RefreshSaves();
        history.Push((page,index));page=next;index=first=0;message="";Rebuild();
    }
    void Back(){
        if(confirm!=null){confirm=null;dirty=true;return;}
        if(editing!=null){editing=null;buffer="";accept=null;dirty=true;return;}
        if(page=="settings" && section!=""){section="";index=sectionIndex;Rebuild();return;}
        if(job!=null && page!="chat"){Stop();return;}
        if(page=="settings" && (maximizeGame!=savedMaximize || openingZoom!=savedOpeningZoom || !JsonNode.DeepEquals(settings,Read(config)) || disc!=((string)settings["backend.isoPath"]??"") || compact!=((bool?)Read(preferences)["compact"]??false))){
            Ask(T("Enregistrer avant de revenir ?","Save before leaving?"),()=>{Save(false);Back();});return;
        }
        if(history.Count==0){RequestExit();return;}
        if(page=="browser")StopSearch();
        if(page=="host")hostPass="";
        if(page=="password"){guestPass=invite=buffer="";selectedRoom=null;}
        bool fromChat=page=="chat";
        (page,index)=history.Pop();
        if(page=="browser")SearchRooms();
        if(fromChat){
            buffer="";accept=null;
            if(room?.Waiting==true || room?.ChatOpen!=true)index=0;
        }
        first=0;message="";Rebuild();
    }
    void Ask(string q,Action yes){question=q;confirm=yes;dirty=true;}
    void RequestExit(){
        if(job!=null){Stop();return;}
        Ask(T("Quitter le lanceur ?","Quit launcher?"),()=>exit=true);
    }
    void Error(string msg){message=msg;dirty=true;}
    void Add(string name,string value,string hint,Action run,Action<int> change=null)=>rows.Add(new(name,value,hint,run,change));
    void Link(string name,string next,string hint,string value="")=>Add(name,value,hint,()=>Go(next));

    static int Cycle(int i,int delta,int n)=>(i+delta+n)%n;
    void Field(string name,string value,int max,Action<string> apply,string hint=""){
        Add(name,value,hint,()=>{editing=name;buffer=value;limit=max;accept=apply;keyboard=0;upper=true;});
    }
    void Number(string name,int value,int min,int max,Action<int> apply){
        if(max>100){Field(name,value.ToString(),5,s=>{if(!int.TryParse(s,out int n)||n<min||n>max)throw new ArgumentException($"{min} - {max}");apply(n);},max==65535?Tip("seed"):"");return;}
        string help=name==T("Joueurs sur ce PC","Players here")
            ? L("Local seats used by this PC.","Lokale Plätze auf diesem PC.","Places occupées sur ce PC.","Plazas en este PC.","Posti su questo PC.")
            :name==T("Nombre de PC","Computers")?L("Total PCs including the host.","Anzahl PCs mit Host.","Nombre de PC, hôte compris.","Total de equipos, incluido el anfitrión.","PC totali, host incluso."):name;
        SelectList(name,Enumerable.Range(min,max-min+1).Select(n=>n.ToString()).ToArray(),value-min,n=>apply(min+n),help);
    }
    void Append(string s){
        if(editing==null || buffer.Length>=limit)return;
        buffer+=new string(s.Where(c=>!char.IsControl(c)).Take(limit-buffer.Length).ToArray());dirty=true;
    }
    void FinishEdit(){
        accept(buffer.Trim());editing=null;buffer="";accept=null;message="";Rebuild();
    }
    int plusBits=0xffffff,every=1,percent=100,seed=Random.Shared.Next(65536);
    string Plus(){
        string id=ModesConfig.Plus(plusBits,every,percent,seed);
        return mode[0]=='K'?"K"+id[1..]+mode[14..]:id;
    }
    void PlusOptions(string rules,bool review){
        string frequency=T("Un tour sur","Every N turns"),chance=T("Probabilité par événement","Chance per event"),key=T("Graine","Seed");
        string hint=T("Dès le tour 1. Le résultat reste fixe pendant le tour.","Starts on turn 1. Each result holds for the entire turn.");
        if(review){
            Add(frequency,ModesConfig.Every(rules).ToString(),hint,()=>{});
            Add(chance,ModesConfig.Percent(rules)+" %",hint,()=>{});
            Add(key,ModesConfig.Seed(rules).ToString(),"",()=>{});
            return;
        }
        SelectList(frequency,new[]{"1","2","3","4","5"},every-1,n=>{every=n+1;mode=Plus();},hint);
        SelectList(chance,Enumerable.Range(0,21).Select(n=>n*5+" %").ToArray(),percent/5,n=>{percent=n*5;mode=Plus();},hint);
        Number(key,seed,0,65535,n=>{seed=n;mode=Plus();});
        Add(T("Nouvelle graine","New seed"),"",T("Change la séquence des activations.","Changes the activation sequence."),()=>{seed=(seed+Random.Shared.Next(1,65536))%65536;mode=Plus();});
    }
    int mixFlags=31,mixSeed=Random.Shared.Next(65536);
    string Mix()=>mode[0]=='U'?mode[..10]+$"{mixSeed:X4}{mixFlags:X2}"+mode[16..]:ModesConfig.Mix(mixFlags,mixSeed);
    void MixOptions(string rules,bool review){
        int bits=ModesConfig.MixFlags(rules);
        string[] labels={"Shop prices","Shop stock","Star locations","Blue space rewards","Mushrooms and battles","Minigame categories"};
        string[] hints={
            T("De 5 à 30 pièces, avec au moins une offre à 5.","5 to 30 coins, with at least one 5-coin offer."),
            T("Cinq objets distincts par tour.","Five distinct items per turn."),
            T("Les restrictions de chaque plateau sont conservées.","Each board keeps its restrictions."),
            T("De 1 à 6 pièces avant le bonus des derniers tours.","1 to 6 coins before the last-turn bonus."),
            T("Type de champignon et choix entre deux mini-jeux de bataille.","Mushroom type and choice between two battle minigames."),
            T("Liste complète uniquement. Les équipes restent ensemble.","Full list only. Existing teams stay together.")};
        if(rules.Length>=ModesConfig.EconomyLength){
            string Range(int pos)=>Convert.ToInt32(rules.Substring(pos,2),16)+"–"+Convert.ToInt32(rules.Substring(pos+2,2),16);
            string priority=L("Economy overrides this setting.","Wirtschaft hat Vorrang.","La section Économie est prioritaire.","Economía tiene prioridad.","Economia ha la precedenza.");
            if(rules.Substring(72,4)!="0000")hints[0]=Range(72)+" · "+priority;
            if(rules.Substring(76,4)!="0000")hints[3]=Range(76)+" · "+priority;
        }
        if(review && rules[0]!='U')Add(T("Graine","Seed"),ModesConfig.MixSeed(rules).ToString(),"",()=>{});
        else if(rules[0]!='U'){
            Number(T("Graine","Seed"),mixSeed,0,65535,n=>{mixSeed=n;mode=Mix();});
            Add(T("Nouvelle graine","New seed"),"",T("Change les tirages des options activées.","Reroll enabled options."),()=>{mixSeed=(mixSeed+Random.Shared.Next(1,65536))%65536;mode=Mix();});
        }
        for(int i=0;i<labels.Length;i++){
            int bit=1<<i;
            SwitchList(T(ModesConfig.MixLabels[i],labels[i]),(bits&bit)!=0,v=>{mixFlags=bits^bit;mode=Mix();},hints[i],review);
        }
    }
    int quickTurns=5,quickPace=1;
    string Quick(){
        string q=ModesConfig.Quick(quickTurns,quickPace);
        return ModesConfig.Extended(mode)?mode[..16]+q[1..4]+mode[19..]:q;
    }
    void QuickOptions(string rules,bool review){
        string name=T("Nombre de tours","Turns"),speed=T("Rythme du plateau","Board pace");
        string[] labels=Paces();
        string turnsHint=T("De 5 à 50 tours. À cinq tours, la roulette finale a lieu dès le départ.","5 to 50 turns. At five turns the last-five event starts immediately.");
        string paceHint=T("Rapide réduit les attentes des CPU. Express affiche les dialogues immédiatement. Les mini-jeux gardent leur vitesse.","Fast shortens CPU waits. Express shows dialogue instantly. Minigames keep their normal speed.");
        if(review){
            Add(name,ModesConfig.QuickTurns(rules).ToString(),turnsHint,()=>{});
            Add(speed,labels[ModesConfig.QuickPace(rules)],paceHint,()=>{});
        }else{
            SelectList(name,Enumerable.Range(5,46).Select(n=>n.ToString()).ToArray(),quickTurns-5,n=>{quickTurns=5+n;mode=Quick();},turnsHint);
            SelectList(speed,labels,quickPace,n=>{quickPace=n;mode=Quick();},paceHint);
        }
    }
    void PickRules(){
        var family=BoardRules.FromId(mode).Family;
        if(BoardRules.FromId(mode) is {Turns:int duration} active){
            quickTurns=duration;
            quickPace=active.Pace;
        }
        if(family==GameFamily.Classic)classicId=mode;
        if(family==GameFamily.Chaos)chaosId=mode;
        if(family==GameFamily.Ultimate)ultimateId=mode;
        ultimateId??=UltimateId(mixSeed);
        string[] values={classicId,chaosId,ultimateId};
        string Help(int i)=>RuleHelp(new[]{"C","H","U"}[i]);
        SelectList(T("Règles","Rules"),values.Select(Rules).ToArray(),(int)family,n=>mode=values[n],Help((int)family),describe:Help);
        if(family==GameFamily.Classic){
            SwitchList(T("Partie rapide","Quick party"),mode[0]=='Q',enabled=>mode=enabled?Quick():"C",RuleHelp("Q"));
            if(mode[0]=='Q')Link(T("Régler la partie rapide","Quick party settings"),"rules",RuleHelp("Q"),quickTurns+T(" tours"," turns"));
        }else if(family==GameFamily.Ultimate){
            Link(T("Modifier les règles","Edit rules"),"rules",RuleHelp(mode),"#"+mixSeed);
        }else{
            Link(T("Modifier les règles","Edit rules"),"rules",RuleHelp("X"),percent+" %");
        }
        if(family!=GameFamily.Classic){
            bool timed=BoardRules.FromId(mode).Turns.HasValue;
            SwitchList(T("Partie rapide","Quick party"),timed,SetTimed,RuleHelp("Q"));
            if(timed)QuickOptions(mode,false);
        }
    }
    bool editingCustom;
    void ChaosPreset(){
        int current=editingCustom || every!=1 || plusBits!=0xffffff?3:percent switch{25=>0,50=>1,100=>2,_=>3};
        SelectList(T("Préréglage","Preset"),new[]{T("Léger · 25 %","Light · 25 %"),T("Équilibré · 50 %","Balanced · 50 %"),T("Total · 100 %","Full · 100 %"),T("Personnalisé","Custom")},current,n=>{
            editingCustom=n==3;
            if(editingCustom){index=1;return;}
            every=1;plusBits=0xffffff;percent=new[]{25,50,100}[n];
            mode=n==2 && mode[0]!='K'?"H":Plus();
        },T("Active les 24 interactions à chaque tour avec la probabilité choisie.","Enable all 24 events each turn with the selected chance."));
    }
    void Network(bool host){
        Field(T("Pseudo","Name"),nick,20,s=>nick=s);
        Number(T("Joueurs sur ce PC","Players here"),seats,1,3,n=>seats=n);
        if(host)Field(T("Nom du salon","Room name"),roomTitle,20,s=>roomTitle=s);
        CodeField(host);
        if(!host)return;
        Number(T("Nombre de PC","Computers"),computers,2,4,n=>computers=n);
        if(turn==null)SelectList(T("Partie","Game"),Mini.Online.Select(MiniTitle).Prepend(T("Plateaux","Boards")).ToArray(),game,n=>game=n,L("Play a board game or launch one minigame.","Brettspiel oder einzelnes Minispiel starten.","Joue sur un plateau ou lance directement un mini-jeu.","Juega en tablero o inicia un minijuego.","Avvia una partita o un singolo minigioco."));
        SelectList(T("Connexion","Connection"),new[]{T("Direct","Direct"),"UPnP",T("Relais","Relay")},network,n=>network=n,T("LAN ou IP enregistrée. Pour Internet, utilisez l’UPnP si votre box le permet.","LAN or saved IP. Use UPnP for Internet if your router supports it."));
        Add(T("Ouvrir le salon","Open room"),"",ListingHost?T("Utilisez un mot de passe unique. Partagez-le en privé.","Use a unique password. Share it privately."):T("Gardez le code d’invitation privé.","Keep the invitation private."),()=>Start(true,false));
        if(showNetwork)sectionIndex=rows.Count;
        Add(T("Réglages avancés","Advanced settings"),showNetwork?"−":"+", "UDP "+port,()=>showNetwork=!showNetwork);
        if(network==2)Field(T("Relais IP et port","Relay IP and port"),relay,64,s=>relay=s);
        if(!showNetwork)return;
        if(network!=2)SwitchList(T("Sur invitation uniquement","Private invite only"),advanced,v=>advanced=v,T("Envoyer une invitation privée et masquer le salon.","Send a private invitation instead of listing this room."));
        if(network!=2 && advanced)Field(T("IPv4 ou IPv6","IPv4 or IPv6"),ip,45,s=>ip=s,T("127.0.0.1 reste limité à ce PC.","127.0.0.1 only works on this PC."));
        SwitchList(T("Chat du salon","Room chat"),allowChat,v=>allowChat=v,
            T("Autoriser les messages entre les PC avant le lancement.","Allow messages between computers before launch."));
        Number(T("Port UDP","UDP port"),port,1024,65535,n=>port=n);
        Number(T("Délai en images","Input delay"),delay,0,10,n=>delay=n);
        sectionEnd=rows.Count;
    }
    void Rebuild(){
        dirty=true;rows.Clear();choices.Clear();sectionEnd=0;
        switch(page){
        case "home":
            title=T("Accueil","Home");
            Link(T("Partie locale","Local play"),"local",T("Seul ou à plusieurs sur ce PC","Solo or together on this PC"));
            Link(T("En ligne","Online"),"online",T("Créer, rejoindre ou reprendre","Host, join or resume"));
            Link(T("Mini-jeux","Minigames"),"catalog",T("60 jeux, favoris et listes","60 games, favorites and lists"));
            Add(T("Compétitions","Competitions"),"",T("Marathon, tournoi et mort subite","Marathon, tournament and sudden death"),()=>{Go("cups");LoadCup();Rebuild();});
            Link(T("Statistiques","Statistics"),"stats",T("Profils, records et historique","Profiles, records and history"));
            Link(T("Paramètres","Settings"),"settings",T("Disque, manettes, vidéo et mods","Disc, controls, video and mods"));
            break;
        case "online":
            title=T("En ligne","Online");
            Add(T("Créer un salon","Host a room"),"",T("Invitez vos amis sur Internet ou sur le réseau local.","Invite friends over the Internet or LAN."),()=>{turn=null;game=0;Go("host");});
            Link(T("Rejoindre","Join a room"),"browser",BrowseHelp);
            Link(T("Reprendre","Resume"),"turns",T("Hébergez une sauvegarde ou gérez les tours enregistrés.","Host a save or manage saved turns."));
            break;
        case "cups":Cups();break;
        case "cupSetup":CupSetup();break;
        case "standings":Standings();break;
        case "catalog":Catalog();break;
        case "mini":MiniSetup();break;
        case "local":
            title=T("Partie locale","Local play");PickRules();
            Add(T("Lancer le jeu","Start game"),"",T("Les commandes se configurent aussi en jeu.","You can also configure controls in game."),()=>Start(false,false));
            if(CardList().Any())Link(CardTitle,"cards",CardHint);
            break;
        case "cards":LocalCards();break;
        case "host":
            title=turn==null?T("Créer un salon","Host a room"):T("Reprise","Resume");
            if(turn==null)PickRules();
            else Add(T("Sauvegarde","Save"),BoardName(turn.Board),TurnLabel(turn),Back);
            Network(true);

            break;
        case "browser":Rooms();break;
        case "password":PasswordPage();break;
        case "join":
            title=T("Rejoindre","Join a room");Network(false);
            Field(T("Invitation","Invitation"),invite,512,s=>invite=s,T("Y colle le contenu du presse-papiers.","Press Y to paste from the clipboard."));
            Add(T("Coller le code","Paste code"),"","",()=>invite=Clipboard().Trim());
            Add(T("Vérifier et rejoindre","Review and join"),"","",()=>{
                if(ModesConfig.Invitation(invite)==null)throw new ArgumentException(T("Invitation invalide.","Invalid invitation."));
                Go("review");
            });
            break;
        case "rules":case "review":
            bool review=page=="review";
            string rules=review?ModesConfig.Invitation(invite):mode;
            title=Rules(rules);
            if(review)Add(T("Accepter et rejoindre","Accept and join"),invite.Split('|')[1]=="R"?T("Relais","Relay"):T("Direct","Direct"),RuleHelp(rules),()=>Start(false,true));
            if(rules.StartsWith('Q')){QuickOptions(rules,review);break;}
            if(review && ModesConfig.Extended(rules) && ModesConfig.QuickTurns(rules)>0)QuickOptions(rules,true);
            if(rules.StartsWith('U')){UltimateOptions(rules,review);break;}
            if(rules.StartsWith('R')){
                MixOptions(rules,review);
                if(!review)Add("Ultimate Chaos","+",RuleHelp("U"),()=>{mode=UpgradeMix(mode);index=first=0;});
                break;
            }
            if(!review){ChaosPreset();PlusOptions(rules,false);}
            else if(rules[0] is 'X' or 'K')PlusOptions(rules,true);
            int bits=Convert.ToInt32(ModesConfig.Mask(rules),16);
            for(int i=0;i<24;i++){
                int bit=1<<i;
                bool enabled=(bits&bit)!=0;
                SwitchList(T(ModesConfig.Labels[i],englishRules[i]),enabled,v=>{
                    plusBits=v?plusBits|bit:plusBits&~bit;
                    mode=rules[0] is 'X' or 'K'?Plus():"P"+plusBits.ToString("X6");

                },Tip("event"),review);
            }
            if(!review)PresetFiles();
            break;
        case "turns":SavedGames();break;
        case "save":SaveActions();break;
        case "import":Files();break;
        case "settings":
            title=T("Paramètres","Settings");
            string help=T("Enregistrez pour conserver vos modifications.","Save to keep your changes.");
            Section(T("Général","General"),"general",T("Langue, thème et disque du jeu.","Language, theme and game disc."));
            Section(T("Affichage","Display"),"display",T("Fenêtre, résolution, FPS et qualité.","Window, resolution, FPS and quality."));
            Section("Audio","audio",T("Mixage, tampon et son en arrière-plan.","Mix, buffer and background audio."));
            Section(T("Manettes","Controllers"),"input",T("Icônes et préférences par port.","Button icons and per-port preferences."));
            Link("Mods","packs",T("Profils, thèmes, textures et textes du jeu.","Profiles, themes, textures and game messages."));
            Section(T("Avancé","Advanced"),"tools",T("État du réseau, dernier relevé F4 et restauration.","Network status, last F4 snapshot and restore options."));
            Add(T("Enregistrer","Save changes"),"",help,()=>{Save(false);message=T("Réglages enregistrés.","Settings saved.");});
            break;
        case "stats":case "statRank":case "statBoards":case "statRecords":case "statDetail":case "statHistory":case "statAwards":StatsPage();break;
        case "bindings":BindingsPage();break;
        case "packs":Packs();break;
        case "general":case "audio":case "display":case "input":case "tools":Settings();break;
        case "diagnostics":
            title=T("Diagnostics","Diagnostics");
            string helpKeys=T("F3 affiche le panneau en jeu. F4 exporte un relevé.","F3 shows details in game. F4 exports a snapshot.");
            Add("QUIC",On(System.Net.Quic.QuicConnection.IsSupported),helpKeys,Back);
            Add(T("Disque","Game disc"),On(File.Exists(disc)),European?"GMPP01   /   Europe Rev. 0":"GMPE01   /   USA Rev. 0",Back);
            var file=Path.Combine(profile,"Diagnostics","performance.txt");
            var miniFile=Path.Combine(profile,"Selector","Diagnostics","performance.txt");
            if(File.Exists(miniFile) && File.GetLastWriteTimeUtc(miniFile)>File.GetLastWriteTimeUtc(file))file=miniFile;
            JsonObject last;
            try{last=Read(Path.Combine(profile,"Diagnostics","selector.json"));}
            catch(System.Text.Json.JsonException){last=new();}
            if(last["game"] is JsonValue value && value.TryGetValue<int>(out int id) && FindMini(id) is Mini prior){
                var detail=last["exit"]?.ToString()=="46"?T("Retour au menu","Back to menu"):T("Code ","Code ")+last["exit"];
                Add(MiniTitle(prior),"#"+id,$"{detail}  /  {last["seconds"]} s  /  {last["peakMiB"]} MiB. "+T("Valider pour rejouer.","Confirm to replay."),()=>{
                    humans=Math.Clamp((int?)last["players"]??1,1,prior.Slots);
                    difficulty=Math.Clamp((int?)last["level"]??2,0,3);
                    if(last["cast"]?.ToString() is string line && line.Length==4 && line.Distinct().Count()==4 && line.All(x=>x>='0' && x<='7'))
                        for(int i=0;i<4;i++)cast[i]=line[i]-'0';
                    Pick(prior);
                });
            }
            if(File.Exists(file))foreach(string line in File.ReadLines(file).Take(8))Add(line,"",line,Back);
            else Add(T("Aucun relevé F4","No F4 snapshot"),"",helpKeys,Back);
            break;
        case "files":Files();break;
        case "netcheck":NetworkCheck();break;
        case "chat":ChatMenu();break;
        case "session":
            title=room?.Waiting==true || room?.CheckingSeats==true?T("Salon privé","Private room"):T("Session","Session");
            SessionActions();
            if(room?.Listed==true && !room.Waiting && !room.CheckingSeats)Add(room.RoomName,"UDP "+room.Port,"",()=>{});
            if(shared!="")Add(T("Copier l’invitation","Copy invitation"),"",T("Partagez-la en privé.","Only share it privately."),Copy);
            if(shared!="")Add(showCode?T("Masquer le code","Hide code"):T("Afficher le code","Show code"),"",T("Ne le diffusez pas publiquement.","Keep this code private."),()=>showCode=!showCode);
            if(room!=null)Add(T("Fermer le salon","Stop session"),"","",Stop);
            else Add(T("Jeu en cours","Game running"),"",T("Fermez le jeu pour revenir au lanceur.","Exit the game to return here."),()=>{});
            break;
        }
        index=Math.Clamp(index,0,rows.Count-1);Scroll();
    }
    void Scroll(){first=Math.Clamp(first,Math.Max(0,index-6),index);first=Math.Min(first,Math.Max(0,rows.Count-7));dirty=true;}
}
