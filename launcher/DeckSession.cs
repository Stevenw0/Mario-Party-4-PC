using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text.Json.Nodes;

sealed partial class Deck {
    string directory="";
    void BrowseDisc(){
        directory="";
        Go("files");
    }
#if !LINUX
    static System.Windows.Forms.OpenFileDialog DiscDialog(string title,string current){
        var picker=new System.Windows.Forms.OpenFileDialog{
            Title=title,Filter="GameCube (*.iso, *.ciso)|*.iso;*.ciso",
            CheckFileExists=true,Multiselect=false,RestoreDirectory=true,
            AddToRecent=false
        };
        string dir=Path.GetDirectoryName(current);
        if(Directory.Exists(dir))picker.InitialDirectory=dir;
        return picker;
    }
    Func<string,string,string> pickDisc=(title,current)=>{
        using var picker=DiscDialog(title,current);
        return picker.ShowDialog()==System.Windows.Forms.DialogResult.OK?picker.FileName:null;
    };
#endif
    void ChooseDisc(){
#if !LINUX
        if(OperatingSystem.IsWindows() && !usingPad){
            dirty=true;
            string file;
            try{
                file=pickDisc(T("Choisir un disque","Select disc")+" · Mario Party 4 (USA / Europe Rev. 0)",disc);
            }catch(Exception e) when(e is System.Runtime.InteropServices.COMException or System.ComponentModel.Win32Exception or InvalidOperationException){
                BrowseDisc();
                message=T("Fenêtre Windows indisponible. Choisissez un dossier.","Windows dialog unavailable. Choose a folder.");
                return;
            }
            if(file==null)return;
            if(Path.GetExtension(file).ToLowerInvariant() is not (".iso" or ".ciso") || !ValidDisc(file)){
                Error(T("Disque USA ou Europe Rev. 0 requis.","USA or Europe Rev. 0 disc required."));
                return;
            }
            SelectDisc(file);
            if(page=="home"){
                Save(false);
                message=T("Disque enregistré.","Disc saved.");
            }else if(SettingsArea=="general"){
                // The language option appears only on European discs.
                message=T("Disque sélectionné. Pensez à enregistrer.","Disc selected. Remember to save changes.");
            }
            Rebuild();
            if(SettingsArea=="general"){
                index=Math.Max(0,rows.FindIndex(row=>row.Label==T("Disque du jeu","Game disc")));
                Scroll();
            }
            return;
        }
#endif
        BrowseDisc();
    }
    void Files(){
        bool importing=page=="import";
        title=importing?T("Importer un tour","Import turn"):T("Choisir un disque","Select disc");
        if(directory==""){
            if(importing && Directory.Exists(Path.Combine(profile,"Exports")))
                Add("Exports","",profile,()=>Browse(Path.Combine(profile,"Exports")));
            Add(T("Dossier personnel","Home folder"),"","",()=>Browse(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
            foreach(string drive in Directory.GetLogicalDrives())Add(drive,"","",()=>Browse(drive));
        }else{
            Add("..","",directory,()=>Browse(Directory.GetParent(directory)?.FullName??""));
            foreach(var dir in Directory.EnumerateDirectories(directory).OrderBy(f=>f,StringComparer.OrdinalIgnoreCase))
                Add(Path.GetFileName(dir),">",dir,()=>Browse(dir));
            foreach(var file in Directory.EnumerateFiles(directory).Where(f=>importing?Path.GetExtension(f).Equals(".mp4turn",StringComparison.OrdinalIgnoreCase):Path.GetExtension(f).ToLowerInvariant() is ".iso" or ".ciso"))
                Add(Path.GetFileName(file),importing?T("Tour","Turn"):"ISO",file,()=>{
                    if(importing){
                        var t=Room.Import(folder,file,Room.Policy(folder).slot);
                        RefreshSaves();slotFilter=t.Slot;Back();
                        index=previews.First(x=>x.Value.Key==t.Key).Key;
                        message=T("Tour importé.","Turn imported.");return;
                    }
                    if(!ValidDisc(file))throw new InvalidDataException(T("Disque USA ou Europe Rev. 0 requis.","USA or Europe Rev. 0 disc required."));
                    SelectDisc(file);Back();
                });
        }
    }
    void Browse(string next){
        string old=directory;directory=next;index=first=0;
        try{Rebuild();}catch{directory=old;Rebuild();throw;}
    }
    static readonly string[] sizes={"1280 × 960","640 × 480","960 × 720","1280 × 720","1600 × 900","1920 × 1080","1280 × 800","2560 × 1440","3840 × 2160",
        "1440 × 900","1680 × 1050","1920 × 1200","1680 × 720","2560 × 1080","3440 × 1440"};
    // Profiles are inferred from the live values so a manual edit cannot leave a stale label.
    static readonly (int Scale,int AF,int Density,bool Smooth,bool Fxaa,bool Msaa)[] qualityLevels={
        (1,1,50,false,false,false),
        (2,4,75,true,true,false),
        (3,8,100,true,true,false),
        (4,16,100,true,false,true)
    };
    int QualityIndex()=>Array.IndexOf(qualityLevels,(
        (int?)settings["game.internalResolutionScale"]??0,(int?)settings["video.anisotropy"]??0,
        (int?)settings["video.effectDensity"]??100,(bool?)settings["video.smoothShadows"]??true,
        (bool?)settings["video.fxaa"]??false,(bool?)settings["video.msaa4x"]??false));
    void ApplyQuality(int i){
        var q=qualityLevels[i];
        settings["game.internalResolutionScale"]=q.Scale;
        settings["video.anisotropy"]=q.AF;
        settings["video.effectDensity"]=q.Density;
        settings["video.smoothShadows"]=q.Smooth;
        settings["video.fxaa"]=q.Fxaa;
        settings["video.msaa4x"]=q.Msaa;
    }
    void QualityMenu(){
        int q=QualityIndex();
        string[] labels={T("Faible","Low"),T("Moyen","Medium"),T("Élevé","High"),"Ultra"};
        SelectList(T("Qualité graphique","Graphics quality"),labels,q,ApplyQuality,
            T("Règle le rendu, les filtres et les effets. Ultra utilise le MSAA 4× et demande davantage de mémoire vidéo.",
              "Sets resolution, filtering and effects. Ultra uses 4× MSAA and requires more video memory."),T("Personnalisé","Custom"));
        var gpu=GraphicsAdapter.Current.Value;
        if(gpu!=null){
            string info=gpu.Name+" · "+gpu.MemoryMiB+T(" Mio dédiés."," MiB dedicated.");
            Add(T("Profil conseillé","Recommended preset"),labels[gpu.Recommended],
                info+T(" Estimation par mémoire vidéo. Validez pour appliquer."," Based on video memory. Confirm to apply."),
                ()=>Ask(T("Appliquer le profil ","Apply preset ")+labels[gpu.Recommended]+" ?",()=>ApplyQuality(gpu.Recommended)));
        }
        void Steps(string key,string label,int[] values,int fallback,Func<int,string> format,string help){
            int n=Array.IndexOf(values,(int?)settings[key]??fallback);
            if(n<0)n=Array.IndexOf(values,fallback);
            SelectList(label,values.Select(format).ToArray(),n,i=>settings[key]=values[i],help);
        }
        Steps("video.anisotropy",T("Filtrage anisotrope","Anisotropic filtering"),new[]{0,1,2,4,8,16},0,
            v=>v==0?T("Original","Original"):v+"×",
            T("Améliore les textures vues de biais. 1× désactive le filtrage anisotrope.","Sharpens angled textures. 1× disables anisotropic filtering."));
        Steps("video.effectDensity",T("Particules","Particles"),new[]{50,75,100},100,v=>v+" %",
            T("Densité des effets décoratifs des personnages. Les indicateurs restent visibles.",
              "Character effect density. Status symbols remain visible."));
    }
    bool maximizeGame,savedMaximize,openingZoom,savedOpeningZoom;
    int ReadDisplayInt(string key,int fallback=0)=>settings[key] is JsonValue v && v.TryGetValue<int>(out int n)?n:fallback;
    int TargetAspect=>ReadDisplayInt("video.targetAspect") switch{1=>1,2=>2,>=1334 and <=1777=>ReadDisplayInt("video.targetAspect"),_=>0};
    int MovieMode=>ReadDisplayInt("video.movieMode",openingZoom?1:0) switch{1=>1,2=>2,_=>0};
    string SettingsArea=>page=="settings"?section:page;
    void Settings(string area=null){
        area??=page;
        if(page!="settings")title=page switch{"general"=>T("Général","General"),"display"=>T("Affichage","Display"),"input"=>T("Manettes","Controllers"),"tools"=>T("Restauration","Restore"),_=>"Audio"};
        void Toggle(string key,string name,bool def=false){
            bool value=(bool?)settings[key]??def;
            SwitchList(name,value,v=>settings[key]=v,Tip(key));
        }
        void Choice(string key,string name,string[] choices){
            int n=Math.Clamp((int?)settings[key]??0,0,choices.Length-1);
            SelectList(name,choices,n,i=>settings[key]=i,Tip(key));
        }
        void Level(string key,string name,int def=100,int min=0){
            int n=(int?)settings[key]??def;
            var levels=Enumerable.Range(0,(100-min)/5+1).Select(i=>min+i*5).Append(Math.Clamp(n,min,100)).Distinct().Order().ToArray();
            SelectList(name,levels.Select(i=>i+(min==0?" %":" ms")).ToArray(),Array.IndexOf(levels,Math.Clamp(n,min,100)),i=>settings[key]=levels[i],Tip(min==0?"volume":"buffer"));
        }
        string hint=T("Appliqué au prochain lancement du jeu.","Applied at the next game launch.");
        if(page!="settings")Add(T("Enregistrer","Save changes"),"",hint,()=>{Save(false);message=T("Réglages enregistrés.","Settings saved.");});
        if(SettingsArea=="general"){
            SelectList(T("Langue du lanceur","Launcher language"),languageOrder.Select(i=>GameDisc.Languages[i]).ToArray(),Array.IndexOf(languageOrder,uiLanguage),i=>ChangeLanguage(i-Array.IndexOf(languageOrder,uiLanguage)),T("Change aussi les titres des mini-jeux du disque Europe.","Also changes minigame titles on the European disc."));
            SelectList(T("Thème","Theme"),new[]{T("Sombre","Dark"),T("Clair","Light")},light?1:0,n=>{light=n==1;Preferences();},Tip("theme"));
            SwitchList(T("Navigation lente","Slow navigation"),slow,v=>{slow=v;Preferences();},
                T("Ralentit le défilement lorsque vous maintenez une direction.","Slower scrolling while holding a direction."));
            SwitchList(L("Unlock everything","Alles freischalten","Tout débloquer","Desbloquear todo","Sblocca tutto"),unlockAll,v=>{unlockAll=v;Preferences();},
                L("Access all boards, minigames, gifts, music and CPU difficulties without changing your unlocks. Online, the host decides.",
                  "Alle Bretter, Minispiele, Geschenke, Musik und CPU-Stufen ohne Änderung des Fortschritts. Online entscheidet der Host.",
                  "Accès à tous les plateaux, mini-jeux, cadeaux, musiques et niveaux CPU sans modifier ta progression. En ligne, l’hôte décide.",
                  "Accede a todos los tableros, minijuegos, regalos, música y niveles de CPU sin alterar tu progreso. En línea decide el anfitrión.",
                  "Tutti i tabelloni, minigiochi, regali, brani e livelli CPU senza modificare i progressi. Online decide chi ospita."));
            SelectList(T("Région du jeu","Game region"),new[]{"USA",T("Europe","Europe")},European?1:region=="USA"?0:-1,n=>ChangeRegion(n==1?"EUR":"USA"),
                T("Change de disque. Les cartes mémoire USA et Europe sont séparées.","Switch discs. USA and Europe use separate memory cards."),"—");
            if(European)SelectList(T("Langue du jeu","Game language"),GameDisc.Languages,GameDisc.Language(settings),
                lang=>{
                    settings["game.language"]=lang;
                    titleOverrideFor=-1;
                },
                T("Textes du disque européen. En salon, choisissez tous la même langue.","European disc text. All peers must select the same language."));
            Add(T("Disque du jeu","Game disc"),Path.GetFileName(disc),disc,ChooseDisc);
#if !LINUX
            Add(T("Parcourir les dossiers","Browse folders"),"",T("Utiliser le navigateur intégré du lanceur.","Use the built-in folder browser."),BrowseDisc);
#endif
            Field(T("Chemin du disque","Disc path"),disc,1024,s=>SelectDisc(s.Trim('"')));
        }else if(area=="display"){
            var windows=sizes.Append(L("Maximized","Maximiert","Maximisée","Maximizada","Massimizzata")).ToArray();
            SelectList(T("Fenêtre","Window"),windows,maximizeGame?sizes.Length:Math.Clamp((int?)settings["video.windowPreset"]??0,0,sizes.Length-1),n=>{
                maximizeGame=n==sizes.Length;
                if(!maximizeGame)settings["video.windowPreset"]=n;
                settings["video.enableFullscreen"]=false;
            },L("Window size at launch. Fullscreen takes priority.","Fenstergröße beim Start. Vollbild hat Vorrang.","Taille au lancement. Le plein écran est prioritaire.","Tamaño al iniciar. La pantalla completa tiene prioridad.","Dimensione all’avvio. Lo schermo intero ha priorità."));
            Toggle("video.enableFullscreen",T("Plein écran","Fullscreen"));
            int old=ReadDisplayInt("video.wideMode",settings.ContainsKey("video.lockAspectRatio")?1:0);
            bool stretch=settings["video.lockAspectRatio"] is JsonValue flag && flag.TryGetValue<bool>(out var locked) && !locked;
            int target=TargetAspect;
            int ratio=stretch?5:old==1?1:target==0?0:target<=2?target+1:4;
            SelectList(T("Format","Aspect ratio"),new[]{"Auto","4:3","16:9","16:10",L("Custom","Eigene","Personnalisé","Personalizado","Personalizzato"),T("Étiré","Stretch")},ratio,next=>{
                settings["video.lockAspectRatio"]=next!=5;
                settings["video.wideMode"]=next==1?1:old==2?2:0;
                settings["video.targetAspect"]=next switch{2=>1,3=>2,4=>target>=1334?target:1500,_=>0};
            },L("Fixed ratios fit inside the window. Auto follows its shape up to 16:9.",
                "Feste Formate passen ins Fenster. Auto folgt dem Fenster bis 16:9.",
                "Les formats fixes restent centrés. Auto suit la fenêtre jusqu’au 16:9.",
                "Los formatos fijos se centran. Auto sigue la ventana hasta 16:9.",
                "I formati fissi sono centrati. Auto segue la finestra fino a 16:9."));
            var filmLabel=L("Movies","Filme","Vidéos","Vídeos","Filmati");
            var safety=L("Unverified scenes","Ungeprüfte Szenen","Scènes non validées","Escenas sin probar","Scene non verificate");
            if(stretch || ratio==1){
                string note=L("Choose a wide ratio first.","Zuerst Breitbild wählen.","Choisis un format large.","Elige primero un formato ancho.","Scegli un formato ampio.");
                Add(filmLabel,"—",note,()=>message=note);
                Add(safety,"—",note,()=>message=note);
            }else{
                SelectList(filmLabel,new[]{L("Original","Original","Original","Original","Originale"),"Zoom",L("Blurred sides","Unscharfe Ränder","Fond flouté","Fondo borroso","Sfondo sfocato")},MovieMode,n=>{
                    settings["video.movieMode"]=n;openingZoom=n==1;
                },describe:n=>n switch{
                    1=>L("Opening movies lose the top and bottom, including possible text.","Intro oben und unten beschnitten. Text kann fehlen.","Le zoom coupe le haut et le bas des intros, y compris les textes éventuels.","Se recortan los bordes superior e inferior de la intro y puede perderse texto.","Lo zoom taglia sopra e sotto nei filmati iniziali, anche il testo."),
                    2=>L("Keep the full movie with dim, blurred sides.","Ganzes Video mit dunklen, unscharfen Rändern.","Image entière avec des côtés floutés et assombris.","Vídeo completo con bordes oscuros y difuminados.","Video intero con bordi scuri e sfocati."),
                    _=>L("Full movie with black bars.","Ganzes Video mit schwarzen Balken.","Image entière avec bandes noires.","Vídeo completo con barras negras.","Video intero con bande nere.")});
                SelectList(safety,new[]{"4:3",T("Forcer en local","Force locally")},old==2?1:0,n=>settings["video.wideMode"]=n==1?2:0,
                    L("Local forcing may show unfinished scenery. Online restrictions remain active.","Lokal können Kulissen fehlen. Online gelten die Schutzregeln.","Forcer en local peut révéler des décors incomplets. Les restrictions en ligne restent actives.","Forzar puede mostrar fondos incompletos. Se mantienen los límites en línea.","Forzando si possono vedere sfondi incompleti. I limiti online restano attivi."));
                if(ratio==4){
                    var values=Enumerable.Range(134,44).Select(x=>x*10).Append(target).Distinct().Order().ToArray();
                    SelectList(L("Custom ratio","Eigenes Format","Rapport personnalisé","Formato propio","Formato personale"),
                        values.Select(x=>(x/1000.0).ToString("0.00#")+" : 1").ToArray(),Array.IndexOf(values,target),n=>settings["video.targetAspect"]=values[n],
                        L("Experimental, up to 16:9.","Experimentell bis 16:9.","Expérimental, limité au 16:9.","Experimental, hasta 16:9.","Sperimentale, fino a 16:9."));
                }
            }
            Choice("game.internalResolutionScale",T("Résolution interne","Internal resolution"),Enumerable.Range(0,13).Select(i=>i==0?"Auto":i+"×").ToArray());
            QualityMenu();
            Toggle("video.smoothShadows",T("Ombres lissées","Smooth shadows"),true);
            Toggle("video.fxaa","FXAA");
            Toggle("video.enableVsync","VSync",true);Toggle("video.msaa4x","MSAA 4×");
            Toggle("game.enableFpsOverlay",T("Compteur FPS","FPS counter"));
            SelectList(T("Cache réseau","Online cache"),new[]{"128 MiB","16 MiB"},compact?1:0,n=>compact=n==1,Tip("cache"));
        }else if(area=="audio"){
            Level("audio.masterVolume",T("Volume général","Master volume"),80);
            Level("audio.mainMusicVolume",T("Musique","Music"));
            Level("audio.subMusicVolume",T("Flux audio","Streams"));
            Level("audio.soundEffectsVolume",T("Effets et voix","Effects and voices"));
            Level("audio.fanfareVolume",T("Fanfares","Fanfares"));
            Level("audio.queueMs",T("Tampon audio","Audio buffer"),40,15);
            Toggle("audio.muteBackground",T("Muet en arrière-plan","Mute in background"));
        }else if(area=="input"){
            string[] labels={"Auto","GameCube","Xbox","PlayStation",T("Clavier","Keyboard")};
            Choice("game.promptLayout",T("Icônes de boutons","Button icons"),labels);
            for(int p=1;p<=4;p++){
                string key=$"input.port{p}.layout";
                int n=Math.Clamp((int?)settings[key]??-1,-1,4);
                SelectList(T("Port","Port")+" "+p,labels.Prepend(T("Global","Global")).ToArray(),n+1,i=>settings[key]=i-1,Tip("game.promptLayout"));
            }
            Link(MapTitle,"bindings",MapHelp);
            Toggle("game.allowBackgroundInput",T("Commandes en arrière-plan","Background input"),true);
        }else{
            Add(T("Annuler les modifications","Discard changes"),"",T("Recharge le fichier de configuration.","Reload the configuration file."),()=>{Reload();compact=(bool?)Read(preferences)["compact"]??false;});
            if(File.Exists(config+".deck-backup"))Add(T("Restaurer les réglages","Restore settings"),"",T("Recharge la sauvegarde précédente.","Reload the previous backup."),()=>Ask(T("Restaurer la configuration précédente ?","Restore previous configuration?"),()=>{
                settings=Read(config+".deck-backup");SelectDisc((string)settings["backend.isoPath"]??"");Save(false);
            }));
            Add(T("Diagnostic réseau","Network check"),"UDP "+port,T("IP locales et disponibilité du port UDP.","Local IPs and UDP availability."),()=>{
                showAddresses=false;localIPs=Room.LocalAddresses();Go("netcheck");
            });
            Link(T("Diagnostics","Diagnostics"),"diagnostics",T("Dernier relevé F4 et état du réseau.","Last F4 snapshot and network status."));
            Add(T("Ancien lanceur","Legacy launcher"),"",T("Ouvre l’interface précédente.","Open the previous interface."),()=>{legacy=true;exit=true;});
        }
    }
    void Copy(){
        if(shared.Length==0)return;
        if(SDL_SetClipboardText(shared)==0)throw NativeError();
        message=T("Invitation copiée.","Invitation copied.");
    }
    void Start(bool host,bool join,Mini selected=null,string savedCard=null,bool sharedCard=false){
        if(job!=null)return;
        if(disc!=loadedDisc)SelectDisc(disc);
        if(!ValidDisc(disc)){
            ChooseDisc();
            if(ValidDisc(disc))message=T("Disque sélectionné. Relancez la partie.","Disc selected. Start the game again.");
            else if(page=="files" && message=="")message=T("Choisissez le disque USA ou Europe Rev. 0 puis relancez.","Choose the USA or Europe Rev. 0 disc, then start again.");
            return;
        }
        if(host && ListingHost && hostPass.Length<8)throw new ArgumentException(PasswordHint);
        if(host && (computers+seats-1>4 || (turn!=null && computers+seats-1>BitConverter.ToInt32(turn.Bytes,16))))
            throw new ArgumentException(T("Trop de places pour cette partie.","Too many seats for this game."));
        if(host && network==2 && string.IsNullOrWhiteSpace(relay))throw new ArgumentException(T("Indiquez le relais.","Enter a relay address."));
        string hostAddress=host && ListingHost?Room.LocalAddresses().FirstOrDefault(a=>System.Net.IPAddress.Parse(a).AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork)??"127.0.0.1":ip;
        if(host)CheckHosting(hostAddress);
        string rules=join?ModesConfig.Invitation(invite):host && turn!=null?turn.Rules:savedCard??mode;
        rules=NewPartyRules(rules,savedCard==null && !join && turn==null && selected==null);
        if(!ModesConfig.Valid(rules))throw new ArgumentException(T("Invitation invalide.","Invalid invitation."));
        Directory.CreateDirectory(profile);
        guard=new FileStream(Path.Combine(profile,"online.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        try{
            if(stats.Enabled && stats.ShareAchievements){
                Recomp.Start();
                // Check the host's effective settings before reporting online results.
                if(!host && !join)Recomp.CheckSession(unlockAll,turn!=null,savedCard!=null);
            }
            boardRun=stats.Enabled && selected==null?new BoardTracking(StatsDir,stats.Ports):null;
            var packs=PackList(rules);
            Save(true);
            if(!join && savedCard==null && turn==null){
                ModesConfig.Remember(folder,rules);
                if(rules!=mode)UsePreset(rules);
            }
            shared=status="";showCode=false;
            BeginOverlay();
            if(host||join){
                var r=new Room{T=T,RuleLabel=RulesTitle,TurnLabel=TurnLabel,LocalTitles=LocalTitles(),Tracking=boardRun,OverlayToken=overlayToken,TexturePacks=packs,Interactive=true,UnlockAll=unlockAll,AllowChat=allowChat,RoomName=roomTitle,Passcode=host?hostPass:guestPass,Folder=folder,Nick=nick,Seats=seats,Computers=computers,Rules=rules,
                    Listed=host && ListingHost,Address=hostAddress,Port=port,Delay=delay,Game=host?ids[game]:0,ResumeKey=host?turn?.Key??"":"",
                    Upnp=host && network==1,CompactTextures=compact,Invite=join?invite:null,
                    Relay=join?(invite.Split('|')[1]=="R"?"accept":""):network==2?relay:"",
                    Status=s=>{lock(gate)pendingStatus=s;},Share=s=>{lock(gate)pendingCode=s;}};
                room=r;hostPass=guestPass=sessionStamp="";

                job=Task.Run(async()=>{await r.Run();return 0;});
            }else{
                var app=new ProcessStartInfo(Path.Combine(folder,OperatingSystem.IsWindows()?"partyboard.exe":"partyboard")){WorkingDirectory=folder,UseShellExecute=false};
                SetControls(app,folder);
                Room.ConfigureProgress(app,rules,unlockAll,savedCard==null || sharedCard);
                app.Environment["PB_MODE"]=rules;app.Environment["PB_RULES"]=ModesConfig.Mask(rules);
                app.Environment["PB_COMPACT_TEXTURES"]=compact?"1":"0";
                app.Environment.Remove("PB_MATCH");app.Environment.Remove("PB_ONLINE_PIPE");
                app.Environment.Remove("PB_ARCADE");
                if(selected!=null)ConfigureMini(app,selected);
                LocalPacks(app,packs);
                app.Environment.Remove("PB_BOARD_STATS");
                boardRun?.Configure(app);
                app.Environment["PB_ACH_DIR"]=Path.GetFullPath(StatsDir);
                app.Environment["PB_ACH_VIEW"]=overlayToken;
                var handle=Process.Start(app);
                activeMini=selected;
                job=selected==null?Wait(handle):MonitorMini(handle,selected);
            }
            chatSeen=0;
            Go("session");
        }catch{EndOverlay();guard.Dispose();guard=null;room=null;throw;}
    }
    static async Task<int> Wait(Process p){using(p){await p.WaitForExitAsync();return p.ExitCode;}}
    bool gameWindowHandled,pauseVisible;
    // Run once on the SDL thread. The user can reopen the launcher during play.
    void OnGameWindow(){
        if(window==IntPtr.Zero || room?.GameStarted==false)return;
        if(room?.NetworkPaused==true){
            if(!pauseVisible){
                ReturnToLauncher();
                pauseVisible=true;
                page="session";
                editing=null;confirm=null;
                index=first=0;
                showCode=false;
                Rebuild();
            }
            return;
        }
        if(pauseVisible){
            pauseVisible=false;
            confirm=null;
            Rebuild();
        }
        if(gameWindowHandled)return;
        gameWindowHandled=true;
        SDL_MinimizeWindow(window);
    }
    void ReturnToLauncher(){
        if(window!=IntPtr.Zero){
            SDL_RestoreWindow(window);
            SDL_RaiseWindow(window);
        }
        gameWindowHandled=pauseVisible=false;
    }
    string pendingCode,pendingStatus;
    void Poll(){
        PollRooms();
        if(job==null)return;
        lock(gate){
            if(pendingCode!=null){shared=pendingCode;pendingCode=null;index=0;Rebuild();}
            if(pendingStatus!=null){status=pendingStatus;pendingStatus=null;dirty=true;}
        }
        if(room!=null){
            if(page=="chat" && !room.ChatOpen){editing=null;confirm=null;Back();}
            string current=room.Waiting+"|"+string.Join("|",room.LobbyRows)+"|"+room.LastTurn+"|"+string.Join("|",room.Absent)+"|"+room.ChatOpen+"|"+room.ChatRevision+"|"+room.CheckingSeats+"|"+room.ReadyMask+"|"+room.NetworkWarning;
            if(current!=sessionStamp){
                if(page=="session" && room.Waiting && !sessionStamp.StartsWith("True|"))index=first=0;
                sessionStamp=current;showCode=false;
                Rebuild();
            }
        }
        if(!job.IsCompleted){OnGameWindow();PollOverlay();return;}
        string result;
        int code=-1;
        try{code=job.GetAwaiter().GetResult();result=code==0?T("Session terminée.","Session finished."):T("Code ","Code ")+code;}
        catch(OperationCanceledException){result=T("Salon fermé ou délai dépassé.","Room closed or timed out.");}
        catch(Exception ex){
            result=ex.Message;
            if(room?.LastSaved>0)result=T("Partie interrompue. Reprendre au tour ","Session ended. Resume turn ")+room.LastSaved+" · "+result;
        }
        miniAwardNotice=null;
        FinishBoard(room,code);
        EndOverlay();
        if(page=="chat"){editing=null;confirm=null;Back();}
        guard.Dispose();guard=null;job=null;room=null;shared=status="";confirm=null;drop=null;
        Back();
        if(page=="review" && selectedRoom!=null){Back();Back();}
        Reload();
        if(activeMini!=null)result=FinishMini(code);
        saves=null;
        Rebuild();message=miniAwardNotice==null?result:miniAwardNotice+" · "+result;ReturnToLauncher();
    }
    void Stop(){
        if(room!=null)Ask(T("Fermer la session réseau ?","Close this network session?"),()=>room.Stop.Cancel());
        else Error(T("Fermez le jeu pour revenir au menu.","Close the game to return to the menu."));
    }
}
