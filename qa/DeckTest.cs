using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

sealed partial class Deck {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
    [DllImport(Lib)] static extern byte SDL_PushEvent(IntPtr e);
    [DllImport(Lib)] static extern uint SDL_AttachVirtualJoystick(byte[] desc);
    [DllImport(Lib)] static extern byte SDL_DetachVirtualJoystick(uint id);
    [DllImport(Lib)] static extern IntPtr SDL_GetGamepadJoystick(IntPtr pad);
    [DllImport(Lib)] static extern byte SDL_SetJoystickVirtualButton(IntPtr joy,int button,byte down);
    [DllImport(Lib)] static extern void SDL_UpdateGamepads();
    void ProbePad(){
        room=new Room();
        OnGameWindow();
        Check(!gameWindowHandled,"stay visible in online lobby");
        room.GameStarted=true;
        OnGameWindow();
        Check(gameWindowHandled,"minimize on network game start");
        page="session";
        room.TestPause(2);
        OnGameWindow();
        Check(pauseVisible && !gameWindowHandled && rows[0].Label==T("Attendre la reconnexion","Wait for reconnection"),"restore on disconnect");
        room.TestPause(1);
        OnGameWindow();
        Check(pauseVisible,"keep visible until last guest returns");
        room.TestPause(0);
        OnGameWindow();
        Check(!pauseVisible && gameWindowHandled,"minimize on recovery");
        page="home";Rebuild();
        ReturnToLauncher();
        Check(!gameWindowHandled,"reset after network game");
        room=null;
        OnGameWindow();
        Check(gameWindowHandled,"minimize on local game start");
        ReturnToLauncher();
        byte[] desc=new byte[136];
        desc[0]=136;desc[4]=1;desc[12]=6;desc[14]=21;
        uint id=SDL_AttachVirtualJoystick(desc);
        Scan();
        Check(id>0 && pads.ContainsKey(id),"SDL virtual pad attached");
        var pad=pads[id];
        var joy=SDL_GetGamepadJoystick(pad);
        void PressButton(int button){
            SDL_SetJoystickVirtualButton(joy,button,1);SDL_UpdateGamepads();
            Input(PadAction(b=>SDL_GetGamepadButton(pad,b)!=0,SDL_GetGamepadAxis(pad,0),SDL_GetGamepadAxis(pad,1)));
            SDL_SetJoystickVirtualButton(joy,button,0);SDL_UpdateGamepads();
        }
        PressButton(14);PressButton(0);PressButton(0);
        Check(page=="host","SDL D-pad and confirm");
        PressButton(1);PressButton(1);
        Check(page=="home","SDL back");
        var ev=Marshal.AllocHGlobal(128);
        try {
            Marshal.Copy(new byte[128],0,ev,128);
            Marshal.WriteInt32(ev,0,0x300);
            Marshal.WriteInt32(ev,24,81);
            Check(SDL_PushEvent(ev)!=0,"keyboard event");
            while(SDL_PollEvent(ev)!=0)Event(ev);
            foreach(int percent in new[]{100,125,150}){
                foreach(var (w,h) in new[]{(1280,720),(960,800),(1080,680)}){
                    LayoutCanvas(w,h,w*percent/100,h*percent/100);
                    Check(CanvasPoint(w/2d,h/2d,out var mx,out var my) && Math.Abs(mx-540)<=1 && Math.Abs(my-340)<=1,
                          $"center at {percent}% {w}x{h}");
                    Check(!CanvasPoint((view.x-.1)/pixelX,h/2d,out _,out _) &&
                          !CanvasPoint(w/2d,(view.y-.1)/pixelY,out _,out _) &&
                          !CanvasPoint((view.x+view.w+.1)/pixelX,h/2d,out _,out _) &&
                          !CanvasPoint(w/2d,(view.y+view.h+.1)/pixelY,out _,out _),
                          $"ignore margins at {percent}% {w}x{h}");
                    Check(CanvasPoint((view.x+view.w-.1)/pixelX,(view.y+view.h-.1)/pixelY,out mx,out my)
                          && mx==1079 && my==679,$"last pixel at {percent}% {w}x{h}");
                }
            }
            LayoutCanvas(0,0,0,0);
            Check(!CanvasPoint(0,0,out _,out _),"minimized pointer ignored");
            Check(index==4,"keyboard navigation");
        }finally{Marshal.FreeHGlobal(ev);}
        bindingScope=3;Go("bindings");capturing=0;waitRelease=false;
        SDL_SetJoystickVirtualButton(joy,9,1);SDL_UpdateGamepads();NavPad(pad);
        Check(capturing<0 && menuPad[0]==9,"capture virtual controller button");
        SDL_SetJoystickVirtualButton(joy,9,0);SDL_UpdateGamepads();StoreMap(null);
        bindingScope=2;capturing=0;
        var scanEvent=Marshal.AllocHGlobal(128);
        try{
            Marshal.Copy(new byte[128],0,scanEvent,128);
            Marshal.WriteInt32(scanEvent,0,0x300);Marshal.WriteInt32(scanEvent,24,9);Event(scanEvent);
            Check(menuKeys[0]==9 && capturing<0,"capture keyboard scancode");StoreMap(null);
        }finally{Marshal.FreeHGlobal(scanEvent);}
        Back();
        SDL_DetachVirtualJoystick(id);Scan();
        Check(!pads.ContainsKey(id),"SDL hot unplug");
    }
    [STAThread] static void Main(){
        Check(OpenMenu(PlayOptions(["--play","--menu"])),"RecompLauncher menu default");
        Check(OpenMenu(PlayOptions(["--play","--menu","--menu"])),"saved menu option");
        Check(!OpenMenu(PlayOptions(["--play","--menu","--direct"])),"direct play override");
        Check(!OpenMenu(PlayOptions(["--play"])),"standalone direct play");
        const string image=@"D:\Games & mods\Été = 4.ciso";
        Check(PlayOptions(["--play","--game="+image,"--menu"])["--game"]==image,"Easy Setup path");
        Check(PlayOptions(["--play","--game",image])["--game"]==image,"separate game argument");
        foreach(var bad in new[]{"--rules=other","--game","--scale=99","--menu=yes","--fxaa=maybe","--vsync=off"}){
            try{PlayOptions(["--play","--vsync=on",bad]);throw new Exception("accepted "+bad);}
            catch(ArgumentException){Check(true,"invalid or duplicate "+bad);}
        }
        var dir=Path.Combine(AppContext.BaseDirectory,"Jeu");
        Directory.CreateDirectory(Path.Combine(dir,"profile"));
        var file=Path.Combine(dir,"profile","config.json");
        File.WriteAllText(file,"{\"kept\":123,\"video.lockAspectRatio\":true}");
        // Generate a disposable turn so this test never depends on a user save.
        var body=new byte[444];
        body[0]=2;body[4]=1;body[8]=3;body[12]=20;body[16]=2;
        body[32]=128;body[36]=3;body[37]=20;body[40]=1;
        for(int i=0;i<4;i++){body[253+i*48]=(byte)(i*2);body[256+i*48]=(byte)i;body[280+i*48]=(byte)(10+i);body[294+i*48]=(byte)i;}
        Room.CheckStorage(dir,body);
        if(Environment.GetEnvironmentVariable("MP_TEST_LEGACY") is string archive){
            var count=Directory.GetFiles(Path.Combine(archive,"profile","Tours-Chaos1"),"*.mp4turn").Length;
            Check(count>0 && Room.Turns(archive).Count(t=>t.Rules=="H")==count,"legacy archive read only");
        }
        var bank=Directory.CreateDirectory(Path.Combine(dir,"profile","Tours")).FullName;
        File.WriteAllBytes(Path.Combine(bank,"test.mp4turn"),System.Security.Cryptography.SHA256.HashData(body).Concat(body).ToArray());
        File.Delete(Path.Combine(dir,"profile","mode.txt"));
        File.Delete(Path.Combine(dir,"profile","launcher.json"));
        File.Delete(Path.Combine(dir,"profile","ultimate-reroll.flag"));
        File.Delete(Path.Combine(dir,"profile","bindings.json"));
        var d=new Deck(dir);
        using var c=new DeckCanvas();
        void Capture(string name){d.Draw(c);c.Flush();c.Capture(name+".png");}
        Capture("home");
        {
            string root=Directory.CreateTempSubdirectory("mp4-prefs-").FullName;
            var prof=Directory.CreateDirectory(Path.Combine(root,"profile")).FullName;
            ModesConfig.Remember(root,LegacyUltimate(123));
            File.WriteAllText(Path.Combine(prof,"ultimate-reroll.flag"),"0");
            var p=new Deck(root);
            Check(p.mode==UltimateId(123) && p.rollSeed && p.maximizeGame &&
                File.ReadAllText(Path.Combine(prof,"mode.txt.before-v2"))==LegacyUltimate(123),"migrate prior Ultimate once with backup");
            ModesConfig.Remember(root,LegacyUltimate(7));
            Check(new Deck(root).mode==LegacyUltimate(7),"do not remigrate user edits");
            p.region="USA";
            File.WriteAllBytes(Path.Combine(prof,"MemoryCardA.USA-"+LegacyUltimate(123)+".raw"),new byte[]{1,2});
            Check(p.CardList().Single().id==LegacyUltimate(123),"recover original card with exact rules");
            var card=new byte[32768];
            var sharedId=UltimateId(546);
            System.Text.Encoding.ASCII.GetBytes("PBSEED1:"+sharedId).CopyTo(card,16384-160);
            System.Text.Encoding.ASCII.GetBytes("PBSEED1:Ubogus").CopyTo(card,32768-160);
            File.WriteAllBytes(Path.Combine(prof,"MemoryCardA.USA-Ultimate.raw"),card);
            Check(p.SharedBoards().Single()==sharedId && p.CardList().Count()==2,"shared and legacy cards coexist");
            p.region="EUR";
            Check(!p.CardList().Any(),"separate regional progress");
            p.region="";
            var app=new System.Diagnostics.ProcessStartInfo("test.exe");
            Check(!p.unlockAll,"unlocks off by default");
            p.unlockAll=true;p.Preferences();Check(new Deck(root).unlockAll,"unlock preference persists");
            Check(Room.ConfigureProgress(app,sharedId,true,true)=="-Ultimate" && app.Environment["PB_UNLOCK_ALL"]=="1","temporary unlock and shared card");
            Check(Room.ConfigureProgress(app,UltimateId(9),false,true)=="-Ultimate" && app.Environment["PB_UNLOCK_ALL"]=="0","new seed same card");
            Check(Room.ConfigureProgress(app,sharedId,false,false)=="-"+sharedId && !app.Environment.ContainsKey("PB_SHARED_ULTIMATE"),"legacy card isolated");
            Check(Room.ConfigureProgress(app,"C",false,true)=="" && Room.ConfigureProgress(app,"H",false,true)=="-Chaos1","unchanged Classic and Chaos cards");
            SetControls(app,root);
            Check(app.Environment.ContainsKey("PB_MAXIMIZE"),"fresh game window maximized");
            p.Go("display");p.choices[1].Select(3);p.Save(false);SetControls(app,root);
            Check(!app.Environment.ContainsKey("PB_MAXIMIZE") && !new Deck(root).maximizeGame,"explicit window size persists");
            Check(!app.Environment.ContainsKey("PB_OPENING_ZOOM"),"opening movies keep original framing by default");
            p.choices[4].Select(1);p.Save(false);SetControls(app,root);
            Check(app.Environment["PB_OPENING_ZOOM"]=="1" && new Deck(root).openingZoom,"opening zoom persists");
            p.choices[4].Select(0);p.Save(false);SetControls(app,root);
            Check(!app.Environment.ContainsKey("PB_OPENING_ZOOM") && !new Deck(root).openingZoom,"opening zoom resets");
            p.choices[4].Select(2);p.choices[3].Select(3);p.Save(false);
            var fixedView=new Deck(root);
            Check(fixedView.TargetAspect==2 && fixedView.MovieMode==2,"16:10 with blur persists");
            fixedView.Go("display");fixedView.choices[5].Select(1);fixedView.Rebuild();fixedView.choices[3].Select(4);fixedView.Rebuild();
            Check(fixedView.TargetAspect==1500 && fixedView.choices[5].Current==1,"custom aspect preserves offline force");
            fixedView.choices[3].Select(5);fixedView.Rebuild();
            Check(!fixedView.choices.ContainsKey(4) && !fixedView.choices.ContainsKey(5),"legacy stretch disables movie choices");
            p.settings["video.enableFullscreen"]=true;p.maximizeGame=true;p.Save(false);SetControls(app,root);
            Check(!app.Environment.ContainsKey("PB_MAXIMIZE"),"fullscreen wins over maximization");
            p.bindingScope=1;p.bindingPort=2;p.Go("bindings");
            p.capturing=0;p.FinishBinding(1);
            Check(p.confirm!=null && !File.Exists(p.BindingFile),"conflicting button prompts before saving");
            p.Input("ok");SetControls(app,root);
            Check(app.Environment["PB_PAD2"].StartsWith("1,0,") && !app.Environment.ContainsKey("PB_PAD0"),"swap saved for selected port");
            p.capturing=2;p.FinishBinding(-1);
            Check(new Deck(root).bindings["PB_PAD2"][2].GetValue<int>()==2,"cancel retains previous binding");
            p.StoreMap(null);SetControls(app,root);
            Check(!app.Environment.ContainsKey("PB_PAD2"),"reset returns control to original game bindings");
            p.bindingScope=0;p.StoreMap(gameKeys);SetControls(app,root);
            Check(app.Environment["PB_KEYS2"].Split(',').Length==20,"keyboard buttons and sticks");
            p.bindingScope=2;p.StoreMap(new[]{9,41,82,81,80,79,62,42});
            Check(new Deck(root).menuKeys[0]==9 && p.bindings["PB_KEYS2"]!=null,"separate launcher and game controls");
            p.mode=UltimateId(8);p.Go("rules");p.ultimateSection=2;
            for(int lang=0;lang<5;lang++){
                p.uiLanguage=lang;p.Rebuild();p.index=5;p.Scroll();
                Check(p.rows[5].Hint==p.Tip("reward1") && p.choices[5].Describe(2)==p.Tip("reward2"),"localized rewards preview "+lang);
                p.Input("ok");p.Input("down");
                Check(p.drop.Describe(p.cursor)==p.Tip("reward2") && p.mode==UltimateId(8),"hover without changing saved choice "+lang);
                p.Input("back");
            }
            p.uiLanguage=2;p.Rebuild();p.Draw(c);c.Flush();c.Capture("pref-rewards.png");
        }
        foreach(string id in new[]{"C","Q502000","H","P123456","XAAAAAA519FFFF","R3F0000"}){
            ModesConfig.Remember(dir,id);
            var priorMenu=new Deck(dir);
            priorMenu.Go("local");
            var rules=BoardRules.FromId(id);
            Check(priorMenu.mode==id && priorMenu.choices[0].Current==(int)rules.Family && ModesConfig.Last(dir)==id,"keep exact saved rules "+id);
            priorMenu.Input("right");priorMenu.Input("left");
            Check(priorMenu.mode==id,"restore mode after switching "+id);
        }
        File.Delete(Path.Combine(dir,"profile","mode.txt"));
        foreach(string area in new[]{"local","host"}){
            for(int lang=0;lang<5;lang++){
                var rulesMenu=new Deck(dir){uiLanguage=lang,mode="C",light=false};
                rulesMenu.Go(area);
                rulesMenu.Input("ok");
                var descriptions=new System.Collections.Generic.HashSet<string>();
                Check(rulesMenu.drop.Labels.Length==3,"three modes "+area+lang);
                foreach(char key in "CHU"){
                    string help=rulesMenu.drop.Describe(rulesMenu.cursor);
                    Check(help==rulesMenu.RuleHelp(key.ToString()) && descriptions.Add(help) && help.Length>30 && rulesMenu.mode=="C","mode preview "+area+lang+key);
                    rulesMenu.Draw(c);c.Flush();
                    if(area=="local" && lang==2)c.Capture("mode-"+key+".png");
                    rulesMenu.Input("down");
                }
                rulesMenu.Input("back");
                Check(rulesMenu.rows[0].Hint==rulesMenu.RuleHelp("C") && rulesMenu.mode=="C","mode preview cancel "+area+lang);
            }
        }
        {
            var menu=new Deck(dir){uiLanguage=0,light=false};
            menu.Go("settings");menu.Input("ok");
            Check(menu.InSection(0) && !menu.InSection(menu.sectionEnd),"general frame boundaries");
            menu.Draw(c);c.Flush();c.Capture("general-frame.png");
            menu.Input("back");menu.index=1;menu.Input("ok");
            int windowRow=menu.sectionIndex+1;
            var prior=menu.rows[windowRow].Value;
            menu.Click(423,148+(windowRow-menu.first)*66);
            Check(menu.drop!=null && menu.rows[windowRow].Value==prior,"old left arrow opens dropdown without changing value");
            menu.Input("back");
            menu.index=menu.sectionEnd-1;menu.Scroll();
            Check(menu.first>menu.sectionIndex && menu.InSection(menu.index),"scrolled display section");
            menu.Draw(c);c.Flush();c.Capture("display-frame.png");
            menu.Input("down");Check(!menu.InSection(menu.index),"next category outside frame");
            menu.light=true;menu.Draw(c);c.Flush();c.Capture("frame-end.png");
            menu.Input("back");Check(menu.sectionEnd==0,"collapse removes frame");
            menu.Go("host");menu.showNetwork=true;menu.Rebuild();
            Check(menu.network==1 && !menu.rows.Any(r=>r.Label=="Check network"),"UPnP default and no host diagnostic");
            Check(menu.InSection(menu.rows.Count-1) && !menu.InSection(menu.sectionIndex-1),"advanced room frame");
        }
        Check(d.uiLanguage==0 && d.rows[5].Label=="Settings","fresh launcher defaults to English");
        // Exercise the existing French menu paths with a legacy French profile.
        Write(d.preferences,new JsonObject {["english"]=false});
        d=new Deck(dir);
        Check(d.uiLanguage==2 && d.rows[5].Label=="Paramètres","legacy French profile preserved");
        string[] targets={"local","online","catalog","cups","stats","settings"};
        for(int i=0;i<targets.Length;i++){
            var board=new Deck(dir);
            board.Click(190+334*(i%3),220+232*(i/3));
            Check(board.page==targets[i],"tile "+targets[i]);
            board.Back();
            Check(board.page=="home" && board.index==i,"return "+targets[i]);
        }
        {
            string root=Directory.CreateDirectory(Path.Combine(dir,"language-legacy")).FullName;
            Directory.CreateDirectory(Path.Combine(root,"profile"));
            var old=new Deck(root);
            Write(old.preferences,new JsonObject {["theme"]="dark"});
            Check(new Deck(root).uiLanguage==0,"missing language defaults to English");
            Write(old.preferences,new JsonObject {["english"]=true});
            Check(new Deck(root).uiLanguage==0,"legacy English profile");
            Write(old.preferences,new JsonObject {["uiLanguage"]=123,["english"]=false});
            Check(new Deck(root).uiLanguage==2,"invalid language fallback");
        }
        var shortcut=new Deck(dir);
        shortcut.Input("previous");shortcut.Input("next");
        Check(shortcut.index==0,"wheel wrap");
        int opens=0;
        shortcut.pickDisc=(title,current)=>{opens++;return null;};
        shortcut.Click(125,52);
        Check(opens==1 && shortcut.page=="home","cancel disc shortcut");
        {var grid=new Deck(dir);grid.light=true;grid.uiLanguage=0;grid.Rebuild();grid.Draw(c);c.Flush();c.Capture("home-light.png");}
        {
            var display=new Deck(dir);
            display.settings=new JsonObject { ["video.windowPreset"]=6, ["video.wideMode"]=1,
                ["video.enableVsync"]=false, ["game.shadowResolutionMultiplier"]=3, ["video.msaa4x"]=true };
            display.Go("display");
            Check(display.QualityIndex()==-1 && (bool)display.settings["video.msaa4x"],"legacy graphics unchanged");
            for(int i=0;i<4;i++){
                display.rows.Single(r=>r.Label=="Qualité graphique" || r.Label=="Graphics quality").Adjust(1);
                display.Rebuild();
                Check(display.QualityIndex()==i,"graphics preset "+i);
            }
            Check((int)display.settings["video.anisotropy"]==16 && (bool)display.settings["video.msaa4x"] &&
                !(bool)display.settings["video.fxaa"] && (int)display.settings["game.internalResolutionScale"]==4,
                "Ultra graphics settings");
            Check((int)display.settings["video.windowPreset"]==6 && (int)display.settings["video.wideMode"]==1 &&
                !(bool)display.settings["video.enableVsync"] && (int)display.settings["game.shadowResolutionMultiplier"]==3,
                "quality preserves display and legacy preferences");
            for(int lang=0;lang<5;lang++){
                display.uiLanguage=lang;display.Rebuild();
                foreach(string key in new[]{"FXAA","VSync","MSAA 4×"}){
                    display.index=display.rows.FindIndex(r=>r.Label==key);display.Scroll();
                    display.PadInput("ok");
                    Check(display.drop.Labels.SequenceEqual(new[]{display.On(false),display.On(true)}),key+" localized list "+lang);
                    display.PadInput("back");
                }
            }
            display.uiLanguage=2;display.Rebuild();
            display.index=display.rows.FindIndex(r=>r.Label=="FXAA");display.Scroll();
            display.Input("ok");display.Input("down");
            Check(display.drop!=null && !(bool)display.settings["video.fxaa"],"FXAA preview without changes");
            display.Draw(c);c.Flush();c.Capture("fxaa.png");
            display.Input("back");Check(!(bool)display.settings["video.fxaa"],"cancel FXAA");
            display.Input("ok");display.Input("down");display.Input("ok");
            Check((bool)display.settings["video.fxaa"],"enable FXAA");
            display.index=display.rows.FindIndex(r=>r.Label=="VSync");display.Scroll();
            display.Click(540,148+(display.index-display.first)*66);
            Check(display.drop!=null && display.Visible==2,"VSync dropdown by mouse");
            display.Click(458,display.DropY+64);
            Check(display.drop==null && (bool)display.settings["video.enableVsync"],"confirm VSync by mouse");
            display.Input("left");Check(!(bool)display.settings["video.enableVsync"],"VSync shortcut");
            Check(display.QualityIndex()==-1,"custom after manual adjustment");
            display.index=display.rows.FindIndex(r=>r.Label=="Qualité graphique" || r.Label=="Graphics quality");
            display.Rebuild();display.Draw(c);c.Flush();c.Capture("quality.png");
            Check(sizes.Length==15 && sizes[6]=="1280 × 800" && sizes[8]=="3840 × 2160","existing display indexes unchanged");
            Check(new GraphicsAdapter("test",128).Recommended==0 && new GraphicsAdapter("test",2048).Recommended==1 &&
                new GraphicsAdapter("test",8192).Recommended==2,"VRAM recommendations");
            if(GraphicsAdapter.Current.Value is {} gpu){
                Console.WriteLine("GPU detected "+gpu.Name+" "+gpu.MemoryMiB);
                display.settings["video.windowPreset"]=12;display.settings["video.wideMode"]=0;
                display.Rebuild();display.index=display.rows.FindIndex(r=>r.Label=="Profil conseillé" || r.Label=="Recommended preset");
                display.Rebuild();display.Draw(c);c.Flush();c.Capture("gpu.png");
                var before=display.settings.ToJsonString();
                display.Input("ok");display.Input("back");
                Check(display.settings.ToJsonString()==before,"cancel recommendation leaves graphics unchanged");
                display.Input("ok");display.Input("ok");
                Check(display.QualityIndex()==gpu.Recommended && (int)display.settings["video.windowPreset"]==12 &&
                    (int)display.settings["video.wideMode"]==0,"recommended quality independent of ultrawide format");
            }
        }
        {
            string root=Path.Combine(dir,"StatsTest-"+Guid.NewGuid().ToString("N"));
            var st=new Deck(root){humans=2,region="EUR"};
            var priorSession=Environment.GetEnvironmentVariable("RL_SESSION");
            try{
                Environment.SetEnvironmentVariable("RL_SESSION",null);
                Check(st.stats.Enabled && !st.stats.ShareAchievements,"standalone tracking defaults on with sharing off");
                var shareRoot=root+"Sharing";
                var prefs=new Deck(shareRoot);
                prefs.SaveStats();
                Check(!Read(prefs.StatsFile).ContainsKey("ShareAchievements"),"saving unrelated settings preserves automatic sharing");
                Environment.SetEnvironmentVariable("RL_SESSION","isolated-settings-test");
                prefs=new Deck(shareRoot);
                Check(prefs.stats.ShareAchievements,"RecompLauncher defaults to sharing after standalone");
                prefs.SaveStats();
                Environment.SetEnvironmentVariable("RL_SESSION",null);
                Check(!new Deck(shareRoot).stats.ShareAchievements,"standalone after RecompLauncher stays local");
                Environment.SetEnvironmentVariable("RL_SESSION","isolated-settings-test");
                prefs.stats.ShareAchievements=false;prefs.SaveStats();
                Check(!new Deck(shareRoot).stats.ShareAchievements,"explicit opt-out overrides session");
                prefs.stats.ShareAchievements=true;prefs.SaveStats();
                Check(new Deck(shareRoot).stats.ShareAchievements,"explicit opt-in persists");
                File.WriteAllText(prefs.StatsFile,"{");
                Check(!new Deck(shareRoot).stats.Enabled,"unreadable preferences prevent reporting");
            }finally{Environment.SetEnvironmentVariable("RL_SESSION",priorSession);}
            st.stats.Enabled=false;
            var app=new System.Diagnostics.ProcessStartInfo();
            st.StartStats(app,FindMini(407));st.FinishStats(new[]{10,0,0,0});
            Check(!Directory.Exists(st.StatsDir) && !app.Environment.ContainsKey("PB_SERIES"),"disabled tracking skips results");
            st.Go("stats");st.Input("ok");st.Input("down");st.Input("ok");
            st.stats.Names=new[]{"Alice","Basile","J3","J4"};st.SaveStats();
            st.StartStats(app,FindMini(407));
            var previous=st.statRun;
            Check(app.Environment["PB_HUMAN_MASK"]=="3","human mask only");
            st.FinishStats(new[]{10,0,0,0});
            Check(!string.IsNullOrEmpty(st.miniAwardNotice),"standalone award on return");
            st.statRun=previous;st.FinishStats(new[]{10,0,0,0});
            Check(st.StatRows().Count==2,"no duplicate results");
            st.SwapPort(0,1);
            st=new Deck(root){humans=2,region="EUR"};
            st.StartStats(app,FindMini(408));
            st.FinishStats(new[]{4,16,8,2});
            var alice=st.StatRows().Where(r=>r.Player==0).ToArray();
            var basile=st.StatRows().Where(r=>r.Player==1).ToArray();
            Check(alice.Sum(r=>r.Coins)==26 && basile.Sum(r=>r.Coins)==4 && alice[1].Character==1 && basile[1].Character==0,"controller swap and records");
            Check(st.Awards(alice).Length==1 && st.Awards(basile).Length==0,"independent achievements");
            st.ExportStats(1);
            Check(Read(Path.Combine(st.StatsDir,"export-2.json"))["Rounds"].AsArray().All(r=>(int)r["Player"]==1),"isolated JSON export");
            st.Go("stats");st.Draw(c);c.Flush();c.Capture("stats11.png");
            st.Go("statDetail");st.Draw(c);c.Flush();c.Capture("results11.png");
            st.Go("statRecords");Check(st.rows.Count==4,"two individual records");
            st.Go("statHistory");st.Go("statRank");
            st.cup=new Competition{Kind=0,Limit=1,Humans=2,Cast=st.cast.ToArray()};
            st.cup.Draw();st.playingCup=true;
            st.StartStats(app,st.cup.Next);st.FinishStats(new[]{1,3,2,0});
            st.cup.Ticket=Guid.NewGuid().ToString("N");
            st.StartStats(app,st.cup.Next);st.FinishStats(new[]{1,3,2,0});
            Check(st.StatRows().Count==6,"resumed competition counted once");
            st.stats.Enabled=false;st.SaveStats();
            st=new Deck(root);
            st.StartStats(app,FindMini(407));st.FinishStats(new[]{10,0,0,0});
            Check(st.StatRows().Count==6 && !st.stats.Enabled,"tracking disabled persists");
            File.WriteAllText(st.RoundsFile,"broken");
            st=new Deck(root);st.Go("statDetail");
            Check(st.rows.Count==1 && File.ReadAllText(st.RoundsFile)=="broken","damaged statistics kept");
        }
        {
            string root=Path.Combine(dir,"BoardStatsTest-"+Guid.NewGuid().ToString("N"));
            var st=new Deck(root){region="EUR"};
            st.stats.Enabled=true;st.SwapPort(0,1);
            BoardTracking StartBoard()=>st.boardRun=new BoardTracking(st.StatsDir,st.stats.Ports);
            var run=StartBoard();
            const string solo=" 1 5 0 3 1 3 1 2 52 0 0 0 2 1 43 1 0 1 3 0 46 2 1 2 4 0 28";
            const string team=" 2 10 1 2 0 2 1 3 50 0 0 0 1 2 56 1 0 1 2 1 30 3 0 3 2 0 18";
            void Receipt(string tail)=>File.WriteAllText(run.Receipt,run.Token+" "+run.Started+tail);
            run.Checkpoint("first",false);
            Receipt(solo);st.FinishBoard(null,0);
            var firstBoard=st.BoardRows();
            Check(firstBoard.Count==2 && !File.Exists(run.Receipt) && firstBoard.All(r=>!r.Online && r.Region=="EUR"),"board humans only and receipt consumed");
            Check(firstBoard.Single(r=>r.Player==1) is {Character:0,Place:2,Stars:1,Coins:43} &&
                firstBoard.Single(r=>r.Player==0) is {Character:1,Place:3,Stars:0,Coins:46},"board results follow swapped profiles");
            long prior=run.Started-120;
            var localRows=ParseBoard(run.Token+" "+run.Started+solo,run,0,"EUR","C",false,0,4,0,ref prior);
            Check(localRows.All(r=>r.Seconds==120) && prior==run.Started,"local board elapsed time");
            Check(st.Awards(Array.Empty<StatRound>(),Enumerable.Range(0,6).Select(i=>firstBoard[0] with {Board=i}).ToArray()).Length==1,
                "achievement for six different boards");
            {
                var history=new RoundHistory();
                void Round(int t,int winners,int humans=3)=>history.Observe($"{run.Token} round 1 10 {t} {humans} {winners}");
                for(int t=1;t<=4;t++)Round(t,3);
                Round(4,0);Round(5,-1);
                Check(history.Best(1,10,0)==4 && history.Best(1,10,1)==4,"team wins, duplicate and neutral coin game");
                Round(6,1);
                Check(history.Best(1,10,0)==5 && history.Best(1,10,1)==4,"fifth win per human only");
                history=new RoundHistory();
                Round(1,1);Round(2,0);Round(3,1);Round(4,2,2);Round(5,1);Round(7,1);
                Check(history.Best(1,10,0)==1 && history.Best(2,10,0)==0,"draw, CPU replacement, missing round and different board break streak");
                var a=new Deck(root+"Awards"){region="EUR"};
                a.stats.Enabled=true;a.SwapPort(0,1);a.SaveStats();
                Check(a.PrimaryProfile(new[]{1,0})==1,"auto primary follows first local human");
                a.stats.Primary=2;a.SaveStats();
                a=new Deck(root+"Awards");
                Check(a.PrimaryProfile(new[]{1,0})==null && a.PrimaryProfile(new[]{1,2})==2,"manual primary persists and never borrows a different seat");
                var testRun=a.boardRun=new BoardTracking(a.StatsDir,a.stats.Ports);
                testRun.Checkpoint("achievements",false);
                var token=testRun.Token;
                File.WriteAllLines(testRun.Receipt,Enumerable.Range(1,5).Select(t=>$"{token} round 1 5 {t} 3 1")
                    .Append(token+" "+testRun.Started+solo.Replace(" 2 1 43"," 2 5 43")+" 0 0 0 0"));
                a.FinishBoard(null,0);
                a=new Deck(root+"Awards");
                var scored=a.BoardRows().Single(r=>r.Player==1);
                Check(scored is {BestStreak:5,Stars:5,Handicap:0,Place:2} && a.BoardRows().Single(r=>r.Player==0).BestStreak==0,"receipt persists wins with swapped controllers");
                bool Tycoon(int stars,int? handicap)=>a.Achievements(Array.Empty<StatRound>(),new[]{scored with{Stars=stars,Handicap=handicap}}).Single(x=>x.Id=="mp4_star_tycoon").Earned;
                Check(!Tycoon(4,0) && Tycoon(5,0) && Tycoon(6,1) && !Tycoon(5,1) && !Tycoon(6,null),"star threshold, handicap and legacy history");
                for(int lang=0;lang<5;lang++){
                    a.uiLanguage=lang;
                    var goals=a.Achievements(Array.Empty<StatRound>(),new[]{scored});
                    Check(goals.Select(x=>x.Id).Distinct().Count()==AwardCount && goals.Count(x=>x.Earned)==2 && goals.All(x=>x.Goal.Length>0),"achievement catalog "+lang);
                }
                Achievement[] Progress(int n)=>a.Milestones(Enumerable.Range(1,n).Select(i=>"test_"+i)
                    .Concat(new[]{"test_1","mp4_halfway","mp4_superstars"}));
                Check(!Progress(36)[0].Earned && Progress(37)[0].Earned,"halfway excludes duplicates and milestones");
                Check(!Progress(72)[1].Earned && Progress(73)[1] is {Earned:true,Label:"Superstars"},"Superstars requires all 73");
                var normal=scored with{Place=1,Turns=20,Rules="C"};
                var chaos=normal with{Rules="H"};
                var ultimate=normal with{Rules=UltimateId(42)};
                var hell=normal with{Rules=RuleTemplates(42,ultimate.Rules)[3]};
                bool Goal(string id,params BoardScore[] games)=>a.Achievements(Array.Empty<StatRound>(),games).Single(g=>g.Id=="mp4_"+id).Earned;
                var actionLog=new RoundHistory();
                void ActionAt(int turn,string kind,int value=0,int port=0)=>actionLog.Observe($"{token} action 1 5 {turn} {port} {kind} {value}");
                BoardScore ActionResult(int port=0)=>actionLog.Complete(ultimate with{Board=1,Turns=5},port);
                ActionAt(1,"turn");ActionAt(1,"squish",1);ActionAt(1,"squish",1);ActionAt(2,"squish",2);
                ActionAt(1,"bowser");ActionAt(1,"bowser");ActionAt(2,"bowser");ActionAt(4,"bowser",0,1);
                ActionAt(1,"use",12);ActionAt(1,"use",12);ActionAt(2,"use",3);ActionAt(3,"use",7);ActionAt(4,"use",10);
                ActionAt(4,"use",99);ActionAt(4,"use",8);
                Check(!Goal("steamroller",ActionResult()) && !Goal("express_delivery",ActionResult()) &&
                    !Goal("well_equipped",ActionResult()),"same victim, different moves, lamp without purchase and repeated items");
                Check(!Goal("minefield",ActionResult()) && !Goal("triple_trouble",ActionResult()) &&
                    !Goal("no_shopping_required",ActionResult()),"duplicate Bowser and incomplete tracking excluded");
                ActionAt(1,"squish",2);ActionAt(4,"bowser");
                Check(Goal("steamroller",ActionResult()) && Goal("minefield",ActionResult()) &&
                    !Goal("triple_trouble",ActionResult()),"distinct victims and nonconsecutive Bowser turns");
                foreach(string kind in new[]{"defend","lamp","bag","delivery","shortcut","jackpot","bowser"})ActionAt(3,kind);
                for(int at=2;at<=5;at++)ActionAt(at,"turn");
                foreach(string id in new[]{"express_delivery","secret_passage","steamroller","nice_try_boo","full_hands","jackpot",
                    "well_equipped","mushroom_jackpot","triple_trouble","no_shopping_required","minefield"})
                    Check(Goal(id,ActionResult()) && !Goal(id,ActionResult(1)),"action isolation "+id);
                var outcome=ActionResult();
                Check(!Goal("mushroom_jackpot",outcome with{Rules=ultimate.Rules[..19]+"2"+ultimate.Rules[20..]}) &&
                    !Goal("triple_trouble",outcome with{Rules="H"}) && !Goal("minefield",outcome with{Place=2}),
                    "custom reward pool, wrong mode and loss do not qualify");
                ActionAt(5,"purchase");
                Check(!Goal("no_shopping_required",ActionResult()),"last turn purchase counts");
                var actionDeck=new Deck(root+"Actions"){region="EUR"};
                actionDeck.stats.Enabled=true;actionDeck.SaveStats();
                var actionJob=actionDeck.boardRun=new BoardTracking(actionDeck.StatsDir,actionDeck.stats.Ports);
                Directory.CreateDirectory(actionDeck.StatsDir);
                File.WriteAllLines(actionJob.Receipt,new[]{actionJob.Token+" action 1 5 1 0 defend 0",actionJob.Token+" begin",
                    actionJob.Token+" action 1 5 2 0 bag 0",actionJob.Token+" "+actionJob.Started+solo});
                actionDeck.FinishBoard(null,0);
                var persisted=new Deck(root+"Actions").BoardRows().Single(b=>b.Player==0);
                Check(Goal("full_hands",persisted) && !Goal("nice_try_boo",persisted),"action receipt survives restart and ignores abandoned game");
                BoardScore Events(int board,string rules,params string[] steps){
                    var log=new RoundHistory();
                    foreach(var step in steps)log.Observe($"{token} action {board} 5 "+step);
                    return log.Complete(normal with{Board=board,Rules=rules,Turns=5,Team=false},0);
                }
                var coaster=Events(0,"C","1 0 coaster 0","3 1 cups 0");
                var tea=Events(0,"C","3 0 cups 0");
                Check(!Goal("thrill_seeker",coaster,tea) && Goal("thrill_seeker",Events(0,"C","1 0 cups 0","3 0 coaster 0")),
                    "Toad rides require one player and one party");
                Check(Goal("no_more_bets",Events(1,"C","1 0 wheel 0")) && !Goal("no_more_bets",Events(1,"C","1 0 wheel 1")),
                    "Goomba bonus excludes invalid payment marker");
                Check(Goal("by_air_and_water",Events(2,"H","1 0 raft 0","5 0 condor 0")) &&
                    !Goal("by_air_and_water",Events(2,"H","1 0 raft 0","5 1 condor 0")),"jungle travel by one player");
                Check(Goal("the_big_scare",Events(3,"H","2 0 king 0")) && !Goal("the_big_scare",Events(3,"H","2 0 stole 1")),"ordinary Boo is not Big Boo");
                Check(!Goal("dolphin_rider",Events(4,"C","1 0 dock 24","2 0 dock 24")) &&
                    Goal("dolphin_rider",Events(4,"C","1 0 dock 24","2 0 dock 15")),"two distinct dolphin docks");
                var fireWin=Events(5,"C","1 0 burn 0");
                Check(Goal("trial_by_fire",fireWin) && !Goal("trial_by_fire",fireWin with{Place=2},normal),"fire and win on same board");
                var revenge=Events(3,"H","1 0 robbed 2","2 0 stole 2","2 0 wrong 0");
                Check(Goal("karma",revenge) && !Goal("karma",Events(3,"H","1 0 stole 2","2 0 robbed 2","3 0 stole 1")),
                    "revenge must follow a theft by the same opponent");
                Check(Goal("wrong_target",revenge) && !Goal("wrong_target",revenge with{Rules="C"},revenge with{Rules=ultimate.Rules}),
                    "wrong target requires Chaos");
                var fortuneOne=Events(1,"H","1 0 fortune 1");
                Check(!Goal("fortunes_favorite",fortuneOne,fortuneOne) && Goal("fortunes_favorite",Events(1,"H","1 0 fortune 1","2 0 fortune 1")),
                    "Fortune gains accumulate only on one board");
                var roughWin=Events(2,"H","1 0 initial 0","1 0 stars 1","2 0 firstloss 0","2 0 stars -1");
                Check(Goal("rough_start",roughWin) && !Goal("rough_start",roughWin with{Place=2},
                    Events(2,"H","1 0 initial 0","1 0 stars 1","2 0 stars -1","3 0 stars 1","4 0 firstloss 0")),
                    "first star lost to random Boo then won");
                var broke=Events(0,ultimate.Rules,"1 0 loss 99","2 0 purchase 0","3 1 loss 10");
                Check(!Goal("bankruptcy_simulator",broke,broke) && Goal("bankruptcy_simulator",Events(0,ultimate.Rules,"1 0 loss 99","5 0 loss 1")),
                    "forced loss threshold and profile isolation");
                var hardTurns=Enumerable.Range(1,5).SelectMany(t=>new[]{$"{t} 0 turn 0",$"{t} 0 expert 0"}).Prepend("1 0 initial 0").ToArray();
                var flawless=Events(0,"C",hardTurns.Append("3 0 stars 1").ToArray());
                Check(Goal("unbreakable",flawless) && !Goal("unbreakable",flawless with{Place=2},Events(0,"C",hardTurns),
                    Events(0,"C",hardTurns.SkipLast(1).Append("3 0 stars 1").ToArray()),
                    Events(0,"C",hardTurns.Concat(new[]{"3 0 stars 1","4 0 stars -1","5 0 stars 1"}).ToArray())),
                    "Unbreakable rejects bonus only, missing Expert turn and regained stars");
                var catalogIds=a.Achievements(Array.Empty<StatRound>(),Array.Empty<BoardScore>()).Select(x=>x.Id).ToArray();
                Check(catalogIds.Length==75 && a.Milestones(catalogIds).All(m=>m.Earned) &&
                    !a.Milestones(catalogIds.Where(x=>x!="mp4_karma")).Last().Earned,"Superstars requires all 73 real catalog IDs");
                var hud=new Deck(root+"Overlay"){region="EUR",uiLanguage=2};
                hud.stats.Enabled=true;hud.SwapPort(0,1);hud.SaveStats();
                hud.BeginOverlay();
                var snapshot=hud.overlayPath;
                var panel=Read(snapshot);
                Check(panel["rows"].AsArray().Count==75 && panel["tabs"].AsArray().Count==5 &&
                    panel["title"].ToString()=="Succès" && panel["profile"].ToString()==hud.StatName(1),"F1 catalog, language and swapped controller");
                Check(panel["pending"].ToString()=="Non obtenu" && panel["progressing"].ToString()=="En cours" &&
                    panel["earned"].ToString()=="Obtenu","F1 localized achievement states");
                var receipt=hud.boardRun=new BoardTracking(hud.StatsDir,hud.stats.Ports);
                File.WriteAllLines(receipt.Receipt,Enumerable.Range(1,5).Select(t=>$"{receipt.Token} round 1 5 {t} 3 1")
                    .Append(receipt.Token+" "+receipt.Started+solo+" 0 0 0 0"));
                hud.PollOverlay();
                Check(Read(snapshot)["rows"].AsArray().Single(r=>r["id"].ToString()=="mp4_perfect_party")["value"].GetValue<int>()==5 &&
                    hud.BoardRows().Count==0,"F1 previews the receipt without persisting it");
                hud.EndOverlay();
                Check(!File.Exists(snapshot),"F1 session cleanup");
                hud.FinishBoard(null,0);
                hud.stats.Enabled=false;hud.BeginOverlay();
                Check(Read(hud.overlayPath)["rows"].AsArray().Count==0,"F1 disabled statistics hide history");
                hud.EndOverlay();
                var giftsDeck=new Deck(root+"Gifts"){region="EUR"};
                giftsDeck.stats.Enabled=true;giftsDeck.SwapPort(0,1);giftsDeck.SaveStats();
                void Grant(string receipt){
                    var job=giftsDeck.boardRun=new BoardTracking(giftsDeck.StatsDir,giftsDeck.stats.Ports);
                    Directory.CreateDirectory(giftsDeck.StatsDir);
                    File.WriteAllText(job.Receipt,job.Token+" gift "+receipt);
                    giftsDeck.FinishBoard(null,0);
                    giftsDeck=new Deck(root+"Gifts");
                    Check(giftsDeck.BoardRows().Count==0,"a gift does not fabricate a board result");
                }
                Grant("0 1 3 2");
                Check(giftsDeck.storyAwards[1]==StoryAward.Present && giftsDeck.storyAwards[0]==StoryAward.None,"Story gift follows swapped profile");
                Grant("0 2 28 2");
                Check(giftsDeck.storyAwards[1]==StoryAward.Present,"unrelated campaign flags never combine");
                Grant("0 3 31 2");
                Check(giftsDeck.storyAwards[1]==(StoryAward.Present|StoryAward.Castle),"five clears do not count as a final win");
                Grant("0 5 31 4");
                Check(giftsDeck.storyAwards[1]==(StoryAward.Present|StoryAward.Castle|StoryAward.Finale),"random difficulty is not Hard");
                Grant("0 5 31 2");
                Grant("0 5 31 2");
                Check(giftsDeck.Achievements(Array.Empty<StatRound>(),Array.Empty<BoardScore>(),giftsDeck.storyAwards[1]).Count(g=>g.Earned)==4,"repeated hard finale persists four distinct goals");
                Grant("1 5 31 1");
                Check(!giftsDeck.storyAwards[0].HasFlag(StoryAward.Hard) && giftsDeck.storyAwards[0].HasFlag(StoryAward.Finale),"normal finale isolated from Hard");
                Grant("2 5 32 2");
                Check(giftsDeck.storyAwards[2]==StoryAward.None,"invalid story flags ignored");
                var storyIds=new[]{"park_champion","place_your_bets","heart_of_the_jungle","fearless","beach_champion"};
                for(int board=0;board<5;board++){
                    var storyWin=normal with{Board=board,Story=true};
                    Check(Goal(storyIds[board],storyWin) && !Goal(storyIds[board],storyWin with{Place=2},storyWin with{Story=false},storyWin with{Board=5}) &&
                        !Goal("board_win",storyWin),"Story victory only on the correct board "+board);
                }
                var ceremony=new RoundHistory();
                ceremony.Observe($"{token} mgbonus 1 5 3 0");
                ceremony.Observe($"{token} mgbonus 1 5 1 1");
                ceremony.Observe($"{token} mgbonus 1 5 1 1");
                ceremony.Observe($"{token} mgbonus 2 5 1 2");
                long storyStamp=testRun.Started;
                BoardScore[] Ceremony(int flag)=>ParseBoard(token+" "+testRun.Started+solo+" 0 0 0 0 0 "+flag,testRun,0,"EUR","C",false,0,4,0,ref storyStamp,ceremony).ToArray();
                Check(!Goal("triple_bonus",Ceremony(1)),"duplicate bonus and other board excluded");
                ceremony.Observe($"{token} mgbonus 1 5 3 2");
                var shared=Ceremony(1);
                Check(Goal("triple_bonus",shared.Single(b=>b.Player==1)) && !Goal("triple_bonus",shared.Single(b=>b.Player==0)) &&
                    !Goal("triple_bonus",Ceremony(0)),"shared Story bonuses follow ports, not rank or Party results");

                Check(Goal("party_master",normal,chaos,ultimate) && !Goal("party_master",normal,chaos,ultimate with{Board=2}),"same board for Party Master");
                Check(Goal("chaos_king",chaos) && !Goal("chaos_king",chaos with{Turns=19}) && !Goal("chaos_king",chaos with{Rules="PFFFFFE"}),"Chaos full mask and exact duration");
                Check(Goal("escape_from_hell",hell) && !Goal("escape_from_hell",ultimate),"Bowser Hell exact template");
                Check(Goal("unpredictable",Enumerable.Range(1,5).Select(i=>normal with{Rules=UltimateId(i)}).ToArray()) &&
                    !Goal("unpredictable",Enumerable.Repeat(ultimate,5).ToArray()),"five distinct seeds");
                var lost=ultimate with{Place=2,Date=ultimate.Date.AddSeconds(-1)};
                Check(Goal("run_it_back",lost,ultimate) && !Goal("run_it_back",lost,ultimate with{Rules=UltimateId(43)}),"rematch requires same seed");
                history=new RoundHistory();
                for(int t=1;t<=10;t++)history.Observe($"{token} round 1 10 {t} 3 {(t<=5 || t==10?1:0)} {new[]{407,418,425}[t%3]}");
                var rich=history.Complete(normal with{Board=1,Turns=10},0);
                Check(rich.Majority && rich.LastWin && Goal("all_rounder",rich) && Goal("last_word",rich),"board format wins, majority and last win");
                Check(!history.Complete(normal with{Board=1,Turns=10},1).Majority && !Goal("last_word",rich with{Place=2}),"no awards to another seat or runner up");
                history=new RoundHistory();
                history.Observe($"{token} round 1 5 1 15 1 418 1 0 10 0 0 0");
                history.Observe($"{token} round 1 5 2 15 7 418 0 0 10 10 10 0");
                history.Observe($"{token} round 1 5 3 1 1 407 0 1 10 0 0 0");
                history.Observe($"{token} round 1 5 4 15 -1 408 0 0 15 9 2 1");
                history.Observe($"{token} round 1 5 5 15 1 407 0 0 10 0 0 0");
                history.Observe($"{token} mgbonus 1 5 5");
                history.Observe($"{token} battle 1 5 1 15 1 79");
                history.Observe($"{token} battle 1 5 1 15 3 200");
                history.Observe($"{token} battle 1 5 1 15 0 200");
                history.Observe($"{token} battle 1 5 6 15 1 200");
                var firstSeat=history.Complete(normal with{Board=1,Turns=5},0);
                var otherSeat=history.Complete(normal with{Board=1,Turns=5},1);
                Check(firstSeat.BattlesWon==1 && !Goal("high_stakes",firstSeat) && !Goal("battle_veteran",firstSeat),"battle below threshold, ties and malformed turn");
                history.Observe($"{token} battle 1 5 1 15 1 80");
                var twice=history.Complete(normal with{Board=1,Turns=5},0);
                Check(twice.BattlesWon==2 && Goal("high_stakes",twice) && Goal("battle_veteran",firstSeat,twice,twice),"multiple battles in one turn, pot 80 and cumulative fifth victory");
                Check(Goal("both_sides",firstSeat) && !Goal("both_sides",otherSeat) && firstSeat.SoloWins==1 &&
                    Goal("one_against_all",Enumerable.Repeat(firstSeat,5).ToArray()),"solo and trio tracked separately by port");
                Check(Goal("outsmarted",firstSeat) && !Goal("outsmarted",otherSeat),"expert CPU win only for the human winner");
                Check(firstSeat.MiniCoins==55 && otherSeat.MiniCoins==19 && Goal("hundred_coins",firstSeat,twice) &&
                    !Goal("hundred_coins",firstSeat,otherSeat),"board minigame prizes include coin rounds and exclude battles");
                Check(firstSeat.MiniBonus && !otherSeat.MiniBonus && history.Complete(normal with{Board=1,Turns=5},2).MiniBonus &&
                    !Goal("crowd_favorite",firstSeat,firstSeat,firstSeat) &&
                    Goal("crowd_favorite",firstSeat,firstSeat with{Board=2},firstSeat with{Board=3}),"shared minigame bonus across distinct boards");
                var zero=ultimate with{Rules=ultimate.Rules[..84]+"00"+ultimate.Rules[86..]};
                Check(Goal("from_nothing",zero) && !Goal("from_nothing",ultimate) &&
                    !Goal("from_nothing",zero with{Handicap=1}) && !Goal("from_nothing",zero with{Stars=4}),"zero starting coins and stars, final threshold");
                Check(Goal("no_safety_net",ultimate with{BonusEnabled=false}) && !Goal("no_safety_net",ultimate) &&
                    !Goal("no_safety_net",ultimate with{BonusEnabled=true}) &&
                    !Goal("no_safety_net",ultimate with{BonusEnabled=false,Turns=19}),"bonus setting and minimum duration require evidence");
                history=new RoundHistory();
                for(int t=1;t<=9;t++)history.Observe($"{token} standing 1 10 {t} 1 2");
                var ten=chaos with{Board=1,Turns=10};
                Check(!Goal("wire_to_wire",history.Complete(ten,0)),"missing standings cannot prove a lead");
                history.Observe($"{token} standing 1 10 10 1 2");
                Check(Goal("wire_to_wire",history.Complete(ten,0)) && !Goal("wire_to_wire",history.Complete(ten with{Place=2},0)),"leader must win after bonus stars");
                Check(Goal("against_all_odds",history.Complete(ten,1)) && !Goal("against_all_odds",history.Complete(ten with{Rules="C"},1)) &&
                    !Goal("against_all_odds",history.Complete(ten,0)),"last at start of final five only in Chaos");
                // Evaluate the full catalog together, without sending events to a user account.
                var allBoards=new System.Collections.Generic.List<BoardScore>{
                    normal,chaos,hell,lost,ultimate,zero with{BonusEnabled=false},rich,revenge,roughWin,flawless,
                    fireWin,outcome,Events(0,"C","1 0 cups 0","3 0 coaster 0"),Events(1,"C","1 0 wheel 0"),
                    Events(2,"H","1 0 raft 0","5 0 condor 0"),Events(3,"H","2 0 king 0"),
                    Events(4,"C","1 0 dock 24","2 0 dock 15"),Events(1,"H","1 0 fortune 2"),
                    Events(0,ultimate.Rules,"1 0 loss 100"),chaos with{LastBeforeFive=true},normal with{LedEveryTurn=true}
                };
                for(int k=0;k<6;k++){
                    allBoards.Add(normal with{Board=k,Story=true,TripleBonus=k==0});
                    allBoards.Add(chaos with{Board=k,MiniBonus=true,SoloWins=1,TrioWin=true,
                        BattlesWon=1,LargestPot=80,ExpertWin=true,BestStreak=5});
                    allBoards.Add(ultimate with{Board=k,Rules=UltimateId(k+1)});
                }
                var allRounds=Enumerable.Range(0,129).Select(k=>new StatRound("trial"+k,DateTimeOffset.UtcNow,
                    "EUR",k%3,401+k%43,0,0,30,10,"win",k<3,k==0?10:k==1?4:1,3)).ToArray();
                var full=a.Achievements(allRounds,allBoards.ToArray(),(StoryAward)15);
                Check(full.Length==75 && full.All(x=>x.Earned),"complete synthetic profile, missing "+string.Join(",",full.Where(x=>!x.Earned).Select(x=>x.Id)));
                var almost=a.Achievements(allRounds,allBoards.Where(b=>b!=fireWin).ToArray(),(StoryAward)15);
                Check(almost.Count(x=>x.Earned)==73 && !almost.Single(x=>x.Id=="mp4_superstars").Earned,
                    "72 base goals and Halfway cannot grant Superstars");
                var practice=new Deck(root+"Direct"){humans=1,difficulty=3};
                practice.stats.Enabled=true;practice.SaveStats();
                void DirectWin(int id,int[] scores){
                    practice.StartStats(new System.Diagnostics.ProcessStartInfo(),FindMini(id));
                    practice.FinishStats(scores);
                }
                DirectWin(407,new[]{10,10,0,0});
                DirectWin(408,new[]{25,10,5,0});
                practice.difficulty=2;DirectWin(407,new[]{10,0,0,0});
                Check(practice.StatRows().All(r=>!r.ExpertWin),"no expert win for ties, coin games or lower difficulty");
                practice.difficulty=3;DirectWin(407,new[]{10,0,0,0});
                for(int trial=0;trial<5;trial++)DirectWin(418,new[]{10,0,0,0});
                var directGoals=practice.Achievements(new Deck(root+"Direct").StatRows().ToArray(),Array.Empty<BoardScore>());
                Check(directGoals.Count(g=>g.Earned && (g.Id=="mp4_outsmarted" || g.Id=="mp4_one_against_all"))==2,"direct mode persists solo wins and expert opponent setting");
                a.uiLanguage=2;a.statPlayer=1;a.Go("statAwards");a.index=a.rows.Count-2;a.Scroll();a.Draw(c);c.Flush();c.Capture("achievements.png");
            }
            var lobby=new Room{Game=0,Seats=1,Rules="C",Frames=3600};
            st=new Deck(root){region="EUR"};
            run=StartBoard();
            run.Checkpoint("team",false);
            Receipt(team);st.FinishBoard(lobby,0);
            Check(st.BoardRows().Count==3 && st.BoardRows().Last() is {Online:true,Team:true,Player:1,Place:1,Seconds:60},"board team win without remote players");
            run=StartBoard();run.Checkpoint("team",true);
            Receipt(team);st.FinishBoard(lobby,0);
            Check(st.BoardRows().Count==3,"restored online game counted once");
            long stamp=run.Started;
            var guestRows=ParseBoard(run.Token+" "+stamp+team,run,0,"EUR","C",true,2,2,135,ref stamp);
            Check(guestRows.Count==2 && guestRows.Single(r=>r.Player==1) is {Character:2,Place:1,Seconds:135} &&
                guestRows.Single(r=>r.Player==0) is {Character:3,Place:2},"late guest slots on different teams");
            st.ExportStats(1);
            var data=Read(Path.Combine(st.StatsDir,"export-2.json"));
            Check(data["Boards"].AsArray().Count==2 && data["Boards"].AsArray().All(r=>(int)r["Player"]==1) &&
                data["Awards"].AsArray().Count==1,"individual board export and achievement");
            st.Go("statRank");st.Input("right");
            Check(st.rankBoards && st.rows[1].Label==st.StatName(1),"board wins ranking");
            st.statPlayer=1;st.Go("statBoards");st.Draw(c);c.Flush();c.Capture("board11.png");
            st.index=1;st.Input("right");st.Input("right");
            Check(st.boardFilter==2 && st.rows[2].Value=="1","single-board history filter");
            run=StartBoard();Receipt(team);st.FinishBoard(lobby,1);
            Check(st.BoardRows().Count==3 && !File.Exists(run.Receipt),"failed board session ignored");
            run=StartBoard();File.WriteAllText(run.Receipt,"stale "+run.Started+team);st.FinishBoard(null,0);
            Check(st.BoardRows().Count==3 && !File.Exists(run.Receipt) && st.statWarning!="","foreign board result rejected");
            run=StartBoard();Receipt(" 1 5 0 1");st.FinishBoard(null,0);
            Check(st.BoardRows().Count==3,"incomplete board result rejected");
            run=StartBoard();Receipt(solo);st.stats.Enabled=false;st.FinishBoard(null,0);
            Check(st.BoardRows().Count==3 && !File.Exists(run.Receipt),"disabled board tracking");
            st.stats.Enabled=true;run=StartBoard();
            lobby.Game=408;Directory.CreateDirectory(Path.GetDirectoryName(st.ResultPath));
            File.WriteAllText(st.ResultPath,"foreign 408 1 2 3 4 5 6 7 8");
            st.FinishBoard(lobby,0);
            Check(st.StatRows().Count==0 && File.Exists(st.ResultPath),"no online score from a different session");
            var blocked=new BoardTracking(st.BoardFile,st.stats.Ports);
            var app=new System.Diagnostics.ProcessStartInfo();
            app.Environment.Remove("PB_BOARD_STATS");
            blocked.Configure(app);
            Check(!app.Environment.ContainsKey("PB_BOARD_STATS"),"unavailable tracking does not block game");
            File.WriteAllText(st.BoardFile,"null");
            st=new Deck(root);st.Go("statBoards");
            Check(st.rows.Count==1 && File.ReadAllText(st.BoardFile)=="null","damaged board history retained");
        }
        {
            var clean=Path.Combine(dir,"migration");
            Directory.CreateDirectory(Path.Combine(clean,"profile"));
            Directory.CreateDirectory(Path.Combine(clean,"Mods","custom"));
            File.WriteAllText(Path.Combine(clean,"Mods","custom","pack.json"),"""{"Name":"Custom"}""");
            var migrated=new Deck(clean);
            File.WriteAllText(migrated.PackFile,"""{"active":1,"1":["fr","custom"]}""");
            migrated.LoadPacks();
            Check(migrated.PackList("C")=="custom","retired pack leaves other mods active");
        }
        void Fixture(string id,string json){
            string path=Path.Combine(dir,"Mods",id);
            Directory.CreateDirectory(path);File.WriteAllText(Path.Combine(path,"pack.json"),json);
        }
        Fixture("fr","""{"Name":"Test","Text":{"001a0000:f4649a83":"Test"}}""");
        Fixture("ocean","""{"Name":"Océan","Panel":"#2244AA","Accent":"#66DDDD","Requires":["fr"]}""");
        Fixture("other","""{"Name":"Other","Conflicts":["fr"],"Rules":"H"}""");
        Fixture("bad","""{"Name":"Bad","Text":{"001a0000:f4649a83":"bad{0}"}}""");
        d.LoadPacks();d.SetPacks(0,new());
        Check(!d.catalog.ContainsKey("bad") && d.catalog["fr"].Text.Count==1,"custom text pack and invalid control");
        d.SetPacks(1,new(){"ocean"});Check(d.slot==0,"missing dependency");
        d.SetPacks(1,new(){"fr","other"});Check(d.slot==0,"conflicting mods");
        d.SetPacks(1,new(){"fr","ocean"});d=new Deck(dir);
        Check(d.PackList("C")=="fr,ocean" && d.packPanel==0x2244AA,"packs persisted in order");
        d.Go("packs");d.index=d.rows.FindIndex(r=>r.Value=="#2");d.Input("ok");
        Check(d.drop.Current==2 && d.drop.Labels.Length==3,"mod order dropdown");
        d.Input("back");d.Back();
        d.Go("packs");Capture("packs10");
        var launch=new System.Diagnostics.ProcessStartInfo();
        d.LocalPacks(launch,d.PackList("C"));
        Check(launch.Environment["PB_LOCAL_TEXT"]=="1" && File.ReadAllLines(Path.Combine(d.profile,"active-text.tsv"),System.Text.Encoding.Latin1).Length==d.catalog["fr"].Text.Count,"local text table");
        d.SetPacks(2,new(){"other"});
        try{d.PackList("C");throw new Exception("incompatible preset accepted");}catch(InvalidDataException){}
        Check(d.PackList("H")=="other","rules locked");
        d.SetPacks(0,new());d.LocalPacks(launch,d.PackList("C"));
        Check(!launch.Environment.ContainsKey("PB_LOCAL_TEXT") && !launch.Environment.ContainsKey("PB_PACKS") && d.packPanel==null,"restore original");
        d=new Deck(dir);
        File.Delete(d.CupPath);
        d.index=3;d.Input("ok");
        Check(d.page=="cups" && d.rows.Count==3,"competition menu");
        Capture("cups");
        d.Input("ok");d.roundCount=2;d.Input("ok");
        Check(d.page=="standings" && d.cup.Valid() && d.cup.Next.Type==0,"Marathon draw");
        var first=d.cup;
        first.Order=new[]{2,0,3,1};
        var gains=first.Parse(first.Ticket+" "+first.Game+" 10 0 0 7 0 0 0 3");
        Check(gains.SequenceEqual(new[]{7,3,10,0}) && first.Parse("wrong "+first.Game+" 10 0 0 0 0 0 0 0")==null,"identity and stale result");
        first.Apply(gains);d.SaveCup(first);
        d=new Deck(dir);d.LoadCup();d.Go("cups");d.Input("ok");
        Check(d.cup.Next.Type==1 && d.cup.Coins.SequenceEqual(gains) && d.cup.Order.SequenceEqual(first.Order),"resume exact match");
        d.playingCup=true;
        d.FinishCup(0);
        Check(d.cup.Round==1 && !d.playingCup,"interrupted round has no points");
        d.cupDisconnected=true;d.playingCup=true;
        d.FinishCup(46);
        Check(d.cup.Round==1 && !d.playingCup,"disconnect blocks score");
        d.cupDisconnected=false;
        d.cup.Apply(new[]{3,0,0,0});
        Check(d.cup.Done && d.cup.Winners.SequenceEqual(new[]{0,2}),"Marathon shared victory");
        Competition Event(int kind,int metric,int target){
            var v=new Competition{Kind=kind,Metric=metric,Limit=target,Humans=4,Cast=new[]{0,2,4,6}};
            v.Draw();return v;
        }
        var tournament=Event(1,0,1);
        tournament.Apply(new[]{10,0,0,0});
        Check(tournament.Tiebreak && tournament.Next.Type==0,"qualification tie");
        tournament.Apply(new[]{0,0,10,0});
        Check(tournament.Final.SequenceEqual(new[]{0,2}) && tournament.HumanMask==5 && tournament.Next.Type==2 && tournament.Order[2]==2,"final with CPU partners");
        d.SaveCup(tournament);d.Rebuild();Capture("final9");
        tournament.Apply(new int[4]);
        Check(!tournament.Done && tournament.Final.Length==2,"replay drawn final");
        tournament.Apply(new[]{0,10,10,0});
        Check(tournament.Winners.SequenceEqual(new[]{2}) && tournament.Ranking[0]==2,"only finalist can win");
        for(int metric=0;metric<3;metric++){
            var death=Event(2,metric,metric==0?10:1);
            death.Apply(new int[4]);
            Check(!death.Done && death.Wins.Sum()==0,"no win on blank "+metric);
            death.Apply(new[]{10,10,0,0});
            if(metric==2)death.Apply(new[]{10,10,0,0});
            Check(death.Tiebreak && !death.Done,"sudden death tie "+metric);
            death.Apply(new[]{0,10,0,0});
            if(metric==2)death.Apply(new[]{0,10,0,0});
            Check(death.Done && death.Winners.SequenceEqual(new[]{1}),"sudden death winner "+metric);
        }
        File.Delete(d.CupPath);
        File.Delete(d.LibraryPath);
        d=new Deck(dir);
        d.index=2;d.Input("ok");
        Check(d.page=="catalog" && d.VisibleGames().Length==60 && Mini.Online.Length==43,"60 local, 43 online");
        var grouped=Enumerable.Range(5,8).SelectMany(f=>{d.filter=f;return d.VisibleGames();}).ToArray();
        Check(grouped.Length==60 && grouped.Distinct().Count()==60,"each game in one category");
        d.filter=0;d.Rebuild();
        foreach(var m in Mini.All){
            d.index=d.rows.FindIndex(r=>r.Label==m.Name);
            if(d.Preview()!=m)throw new Exception(m.Name);
            d.Input("ok");
            var spec=new System.Diagnostics.ProcessStartInfo();
            d.humans=4;d.ConfigureMini(spec,m);d.humans=1;
            if(d.picked!=m || spec.Environment["PB_MATCH"]!=m.Id.ToString() ||
                spec.Environment["PB_SEATS"]!=m.Slots.ToString() || spec.Environment["PB_CAST"]!="0123" ||
                d.rows.Any(r=>r.Label=="Créer un salon")!=m.Network)throw new Exception("Invalid "+m.Name);
            d.Back();
        }
        Check(FindMini(444)==null && FindMini(452)==null && FindMini(454)==null,"exclude board and placeholders");
        d.index=4;d.Scroll();Capture("catalog");
        d.Pick(FindMini(427));Capture("mini");
        d.index=4;d.Input("right");
        Check(d.cast.SequenceEqual(new[]{1,0,2,3}),"unique character swap");
        d.index=d.rows.Count-2;d.Input("ok");d.Input("down");d.Input("ok");
        d.index=d.rows.Count-1;d.Input("ok");
        d.activeMini=d.picked;d.FinishMini(46);
        d.activeMini=FindMini(402);d.FinishMini(0);
        var library=new Deck(dir);
        Check(library.playlist.Single()==427 && library.recent.Single()==427 && library.favorites.Single()==427,"favorites, playlist and interrupted round");
        d.index=1;d.Input("ok");
        Check(d.page=="host" && ids[d.game]==427,"catalog to host");
        File.Delete(d.LibraryPath);
        d=new Deck(dir);
        Write(Path.Combine(d.profile,"Diagnostics","selector.json"),new JsonObject{["game"]=427,["players"]=2,["level"]=1,["cast"]="7302",["exit"]=46});
        d.Go("diagnostics");d.index=2;d.Input("ok");
        Check(d.page=="mini" && d.picked.Id==427 && d.humans==2 && d.cast[0]==7 && d.difficulty==1,"replay diagnostic setup");
        d=new Deck(dir);
        void Press(int button)=>d.PadInput(PadAction(i=>i==button,0,0));
        Check(PadAction(i=>false,0,19000)=="down" && PadAction(i=>false,100,0)=="","axis dead zone");
        Press(0);Press(14);Press(12);Press(0);
        Check(d.page=="rules" && d.rows.Count==35 && d.mode=="H","Chaos setup");
        Press(14);Check(d.editingCustom && d.index==1,"custom preset jumps to settings");
        d.index=0;Press(14);Check(d.percent==25 && d.every==1,"light preset");
        Press(14);Check(d.percent==50 && d.mode.StartsWith('X'),"balanced preset");
        Press(14);Check(d.mode=="H" && d.percent==100,"full preset keeps original Chaos ID");
        Press(13);Press(12);
        Press(14);Press(12);Press(14);
        d.index=3;Press(0);d.buffer="42";d.FinishEdit();
        d.index=5;Press(0);Press(12);Press(0);
        Check(d.mode=="XFFFFFE237002A","Chaos+ interval, chance, seed and event");
        Capture("plus9");
        ModesConfig.Remember(dir,d.mode);
        var reopened=new Deck(dir);
        Check(reopened.Plus()==d.mode,"Chaos+ persisted");
        File.Delete(Path.Combine(dir,"profile","mode.txt"));
        d.invite=Room.Protocol+"|D|127.0.0.1|51904|"+new string('A',64)+"|"+new string('B',48)+"|XFFFFFF1320000";
        d.Go("review");d.index=1;Press(14);d.index=4;Press(0);
        Check(d.rows.Count==28 && d.mode=="XFFFFFE237002A" && ModesConfig.Invitation(d.invite)=="XFFFFFF1320000","Chaos+ guest preview locked");
        d=new Deck(dir);
        Press(0);Press(14);Press(14);Press(12);Press(0);
        Check(d.page=="rules" && d.rows.Count==14 && d.mode.StartsWith('U') && ModesConfig.Valid(d.mode),"Ultimate setup");
        Check(d.mode==UltimateId(d.mixSeed) && d.rollSeed && d.mode[50..68]=="200010101010101012" &&
            d.mode[68..84]=="01320532010A010A" && d.mode[108]=='3' && d.mode[125..]=="0644731","questionnaire defaults");
        d.UsePreset(LegacyUltimate(d.mixSeed));d.Rebuild();
        Check(ModesConfig.Mask(d.mode)=="FFFFFF" && ModesConfig.MixFlags(d.mode)==63,"combined mechanics");
        Press(0);d.buffer="42";d.FinishEdit();
        d.index=2;Press(0);d.index=5;Press(13);
        Check(ModesConfig.Mask(d.mode)=="FFFFFE","Ultimate event toggles");
        d.index=2;Press(0);d.index=3;Press(0);d.index=4;Press(13);
        Check(ModesConfig.MixFlags(d.mode)==62 && ModesConfig.Seed(d.mode)==42,"Ultimate shop flags and seed");
        d.index=3;Press(0);d.index=4;Press(0);d.index=5;Press(14);
        Check(d.mode[19]=='2',"custom rewards");
        for(int i=0;i<14;i++)if(i!=12){d.index=9+i;Press(13);}
        Check(d.mode[22..50]==new string('0',24)+"0100","lamp only");
        d.index=21;d.Scroll();Capture("ultimate-lamp");Press(13);Check(ModesConfig.Valid(d.mode) && d.mode[47]=='1',"empty item pool rejected");
        d.index=4;Press(0);d.index=5;Press(0);d.index=6;Press(13);
        Check(d.mode[50]=='2',"random layout");
        d.index=10;d.Scroll();Capture("ultimate-layout");
        d.index=5;Press(0);d.index=6;Press(0);
        d.index=7;Press(14);d.index=8;Press(14);
        Check(d.mode.Length==90 && d.mode[68..72]=="1515","custom star price and paired limits");
        d.index=10;Press(14);d.index=13;Press(14);d.index=16;Press(14);d.index=19;Press(13);
        Check(d.mode[72..84]=="051E01060303" && d.mode[89]=='5',"economy ranges and battle stake");
        d.Scroll();Capture("ultimate-economy");
        d.index=6;Press(0);d.index=7;Press(0);d.index=8;Press(14);d.index=9;Press(14);d.index=10;Press(13);Press(13);
        Check(d.mode[84..]=="0BECF5","starting coins, random item and lamp");
        d.Scroll();Capture("ultimate-start");
        Press(1);d.index=2;Press(14);
        Check(ModesConfig.QuickTurns(d.mode)==5 && d.mode[50]=='2',"Ultimate plus quick");
        ModesConfig.Remember(dir,d.mode);
        var savedUltimate=new Deck(dir);
        Check(savedUltimate.mode==d.mode && savedUltimate.mixSeed==42,"persist all options");
        var custom=savedUltimate.mode+"0728AA21513BFE10001100000000000000010F3521";
        Check(ModesConfig.Valid(custom) && !ModesConfig.Valid(custom[..100]+"0001"+custom[104..]) &&
            !ModesConfig.Valid(custom[..129]+"031"),"advanced validation and empty pools");
        savedUltimate.UsePreset(custom);
        savedUltimate.SetSeedPolicy(true);
        var rerolled=savedUltimate.NewPartyRules(custom,true);
        Check(rerolled!=custom && rerolled[14..]==custom[14..] && savedUltimate.NewPartyRules(custom,false)==custom,"seed fresh only for new games");
        savedUltimate.WritePreset("Share");
        var presets=savedUltimate.Templates();
        Check(presets.All(ModesConfig.Valid) && presets[3][53..67]=="00005014000000","Bowser Hell and built-ins");
        savedUltimate.UsePreset(presets[3]);
        savedUltimate.LoadPreset("Share");
        Check(savedUltimate.mode==custom && savedUltimate.rollSeed,"import preset with policy");
        File.WriteAllText(savedUltimate.PresetFile("Share"),"U123");
        savedUltimate.LoadPreset("Share");
        Check(savedUltimate.mode==custom,"bad import preserves settings");
        savedUltimate.SetSeedPolicy(false);
        for(int lang=0;lang<5;lang++){
            savedUltimate.uiLanguage=lang;
            savedUltimate.Go("rules");
            for(int section=0;section<12;section++){
                savedUltimate.ultimateSection=section;
                savedUltimate.Rebuild();
                Check(savedUltimate.rows.Count>14 && savedUltimate.mode==custom,$"advanced menu {lang}/{section}");
            }
        }
        savedUltimate.UsePreset("XFFFFFE237002A");
        savedUltimate.SetSeedPolicy(true);
        var chaosRoll=savedUltimate.NewPartyRules(savedUltimate.mode,true);
        Check(chaosRoll[..10]=="XFFFFFE237" && chaosRoll[10..]!="002A" && savedUltimate.NewPartyRules("C",true)=="C","Chaos reroll and classic isolation");
        savedUltimate.WritePreset("ChaosSlot1");
        savedUltimate.UsePreset("H");
        savedUltimate.LoadPreset("ChaosSlot1");
        Check(savedUltimate.mode=="XFFFFFE237002A" && savedUltimate.seed==42,"Chaos preset restores controls");
        savedUltimate.SetSeedPolicy(false);
        savedUltimate.UsePreset(custom);
        savedUltimate.ultimateSection=-1;
        savedUltimate.invite=Room.Protocol+"|D|127.0.0.1|51904|"+new string('A',64)+"|"+new string('B',48)+"|"+custom;
        savedUltimate.Go("review");savedUltimate.index=6;savedUltimate.Input("ok");
        Check(savedUltimate.rows.Count>20 && savedUltimate.choices.Count==0,"read-only Ultimate lobby review");
        d.index=0;Press(13);d.index=2;Press(14);
        Check(d.mode.StartsWith('K') && ModesConfig.Valid(d.mode) && ModesConfig.QuickTurns(d.mode)==5,"timed Chaos");
        ModesConfig.Remember(dir,"R3F0000");
        d=new Deck(dir);d.Go("local");d.index=1;Press(0);
        Check(d.page=="rules" && d.rows.Count==9 && d.mode.StartsWith('R'),"legacy Randomizer setup");
        Press(0);d.buffer="42";d.FinishEdit();
        d.index=2;Press(0);Press(12);Press(0);
        Check(d.mode=="R3E002A" && ModesConfig.Mask(d.mode)=="000000","Randomizer seed and independent toggles");
        Press(14);d.index=3;Capture("randomizer");
        ModesConfig.Remember(dir,d.mode);
        Check(new Deck(dir).Mix()=="R3F002A","Randomizer persisted");
        File.Delete(Path.Combine(dir,"profile","mode.txt"));
        d.invite=Room.Protocol+"|D|127.0.0.1|51904|"+new string('A',64)+"|"+new string('B',48)+"|R010000";
        d.Go("review");d.index=2;Press(0);
        Check(d.rows.Count==8 && d.mode=="R3F002A" && ModesConfig.Invitation(d.invite)=="R010000","Randomizer guest preview locked");
        d=new Deck(dir);
        Press(0);Press(12);Press(14);Press(12);Press(0);
        Check(d.page=="rules" && d.mode=="Q051000" && d.rows.Count==2,"Quick party default");
        Press(13);Check(d.mode=="Q501000","Quick party wrap to 50");
        Press(14);Press(14);Press(12);Press(14);
        Check(d.mode=="Q062000" && ModesConfig.Mask(d.mode)=="000000","Quick party six turns express");
        Capture("quick9");
        ModesConfig.Remember(dir,d.mode);
        Check(new Deck(dir).Quick()=="Q062000","Quick party persisted");
        File.Delete(Path.Combine(dir,"profile","mode.txt"));
        d.invite=Room.Protocol+"|D|127.0.0.1|51904|"+new string('A',64)+"|"+new string('B',48)+"|Q080000";
        d.Go("review");d.index=1;Press(0);
        Check(d.rows.Count==3 && d.mode=="Q062000" && ModesConfig.Invitation(d.invite)=="Q080000","Quick party guest duration locked");
        d=new Deck(dir);
        Press(0);Press(14);Press(12);Press(0);
        Check(d.page=="rules" && d.rows.Count==35,"custom rules");d.index=5;
        Press(0);Press(12);Press(0);Check(d.mode=="PFFFFFE","rule toggle");
        Press(1);Press(1);
        d.Click(520,235);Check(d.page=="online","network hub");Capture("online");d.Click(100,220);Check(d.page=="browser","room browser");d.index=d.rows.Count-1;Press(0);Press(0);Press(2);Press(0);d.keyboard=53;Press(0);
        Check(d.nick=="PlayeA","virtual keyboard");
        Press(12);Press(12);Press(12);Press(0);Capture("keyboard");
        d.Append(Room.Protocol+"|D|127.0.0.1|51904|"+new string('A',64)+"|"+new string('B',48)+"|P000001");
        d.FinishEdit();Press(12);Press(12);Press(0);
        Check(d.page=="review" && d.rows.Count==25,"guest rule preview");
        Press(12);Press(0);Check(d.mode=="PFFFFFE","guest rules read only");
        Press(1);Press(1);Press(1);Press(1);
        d.index=5;Press(0);Press(0);Press(12);Press(0);
        Check(d.drop!=null && d.page=="settings","inline language menu");Press(12);Press(0);Press(12);Press(0);Press(12);Press(0);
        Check(d.uiLanguage==0 && d.light,"language and theme");
        Press(1);Press(12);Press(0);d.index=4;Press(0);Capture("settings");Check(d.drop!=null,"aspect dropdown");Press(12);Press(1);Check(d.drop==null,"cancel dropdown");
        d.Input("ok");int target=d.cursor+1-d.top;d.Click(440,d.DropY+target*48+16);
        Check(d.drop==null && d.page=="settings" && (int)d.settings["video.wideMode"]==0 && (int)d.settings["video.targetAspect"]==1,"mouse commits dropdown");
        d.index=d.rows.Count-1;Press(0);var config=Read(file);
        Check((int)config["kept"]==123 && (int)config["video.wideMode"]==0 && (int)config["video.targetAspect"]==1,"preserve profile");
        var again=new Deck(dir);
        Check(again.uiLanguage==0 && again.light,"reload preferences");
        again.Go("tools");again.index=2;again.Input("ok");again.Input("ok");
        Check(!Read(file).ContainsKey("video.wideMode") && (int)Read(file)["kept"]==123,"backup restoration");
        again.index=2;again.Input("ok");again.Input("ok");
        Check((int)Read(file)["video.targetAspect"]==1,"undo restoration");
        again.index=again.rows.Count-1;again.Input("ok");
        Check(again.legacy && again.exit,"legacy launcher accessible");
        Press(1);Press(1);d.index=1;Press(0);d.index=2;Press(0);
        Check(d.page=="turns","resume list");
        Check(Room.Turns(dir).Any(),"valid checkpoint");
        {
            d.index=d.rows.FindIndex(r=>r.Label.Contains("3/20"));Capture("history");
            Press(0);Check(d.page=="save","turn details");Capture("details");
            string photo=Path.Combine(dir,"profile","test.rgb565");
            File.WriteAllBytes(photo,new byte[50]);
            Check(d.LoadPreview(photo)==null,"damaged thumbnail ignored");
            d.thumbnailPath=null;
            string sample=Environment.GetEnvironmentVariable("MP_TEST_PREVIEW");
            File.WriteAllBytes(photo,sample==null?new byte[38400]:File.ReadAllBytes(sample));
            d.selectedSave=d.selectedSave with {Preview=photo};
            Capture("preview");
            Check(d.thumbnail?.Length==38400,"thumbnail loaded independently");
            d.index=0;
            Press(0);Check(d.turn!=null && d.game==0 && d.page=="host","resume saved rules");
            Capture("turn");Press(1);Press(1);
        }
        Press(1);Press(1);
        d.index=0;Press(0);d.index=d.rows.Count-1;Press(0);
        Check(d.page=="files","missing disc selection");
        var fake=Path.Combine(dir,"test.iso");
        File.WriteAllBytes(fake,"GMPE01\0\0"u8.ToArray());
        Check(ValidDisc(fake),"disc revision");
        var european=Path.Combine(dir,"Party Europe.ciso");
        var header=new byte[32776];
        "CISO"u8.CopyTo(header);
        header[6]=32;header[8]=1;
        "GMPP01\0\0"u8.CopyTo(header.AsSpan(32768));
        File.WriteAllBytes(european,header);
        {
            string root=Directory.CreateDirectory(Path.Combine(dir,"disc-dialog")).FullName;
            Directory.CreateDirectory(Path.Combine(root,"profile"));
            var picker=new Deck(root){uiLanguage=0};
            using var dialog=DiscDialog("Game disc",fake);
            Check(dialog.Filter.EndsWith("|*.iso;*.ciso") && !dialog.Multiselect && dialog.CheckFileExists &&
                dialog.InitialDirectory==Path.GetDirectoryName(fake) && dialog.RestoreDirectory,"Windows disc dialog options");
            picker.pickDisc=(title,current)=>fake;
            picker.Click(150,55);
            Check(picker.region=="USA" && new Deck(root).disc==fake,"home disc persisted");
            picker.pickDisc=(title,current)=>null;
            picker.Click(150,55);
            Check(picker.disc==fake && picker.page=="home","cancel keeps disc");
            string badIso=Path.Combine(root,"bad.iso");
            File.WriteAllText(badIso,"bad");
            picker.pickDisc=(title,current)=>badIso;
            picker.Click(150,55);
            Check(picker.disc==fake && picker.message!="" && new Deck(root).disc==fake,"invalid image keeps disc");
            picker.Go("settings");picker.Go("general");
            picker.index=picker.rows.FindIndex(row=>row.Label=="Game disc");
            picker.pickDisc=(title,current)=>european;
            picker.PadInput("ok");
            Check(picker.page=="files" && picker.disc==fake,"pad uses folder browser");
            picker.Back();picker.Input("ok");
            Check(picker.European && picker.disc==european && picker.rows[picker.index].Label=="Game disc" && new Deck(root).disc==fake,"settings CISO waits for save");
            picker.index=picker.rows.FindIndex(row=>row.Label=="Browse folders");
            picker.Input("ok");Check(picker.page=="files","manual browser");
            picker.Back();
            picker.index=picker.rows.FindIndex(row=>row.Label=="Game disc");
            picker.pickDisc=(title,current)=>throw new System.ComponentModel.Win32Exception();
            picker.Input("ok");
            Check(picker.page=="files" && picker.message!="" && picker.disc==european,"native dialog fallback");
        }
        var eu=new Deck(dir){uiLanguage=2};
        eu.SelectDisc(fake);eu.ChangeRegion();eu.Go("general");eu.Save(false);
        Check(eu.European && GameDisc.PalLanguage(dir)==2 && eu.CupPath.EndsWith("competition-eur.json"),"PAL French default and separate series");
        Check(eu.MiniTitle(FindMini(407))==FindMini(407).Name,"truncated Europe image falls back to original names");
        var localPal=Environment.GetEnvironmentVariable("MP_TEST_FRENCH");
        if(!string.IsNullOrEmpty(localPal)){
            var local=new Deck(dir){uiLanguage=2};
            local.SelectDisc(localPal);
            var titles=DiscTitles.ReadTitles(localPal,2);
            {
                string root=Path.Combine(dir,"language-switch");
                Directory.CreateDirectory(Path.Combine(root,"profile"));
                var ui=new Deck(root){uiLanguage=2};
                ui.SelectDisc(localPal);
                ui.settings["game.language"]=2;
                ui.titleOverrideFor=null;
                ui.Save(false);
                bool Matches(int lang){
                    var expected=DiscTitles.ReadTitles(localPal,lang);
                    return expected.Count==60 && Mini.All.All(m=>ui.MiniTitle(m)==expected[m.Id]);
                }
                ui.Go("general");
                Check(Matches(2),"French titles before interface change");
                ui.index=ui.rows.FindIndex(row=>row.Label=="Langue du lanceur");
                ui.Input("right");
                Check(ui.uiLanguage==0 && Matches(0) && GameDisc.Language(ui.settings)==2,"English launcher changes 60 titles only");
                ui.Go("catalog");ui.Draw(c);c.Flush();c.Capture("english-launcher-french-game.png");
                var namesEn=DiscTitles.ReadTitles(localPal,0);
                Check(ui.rows.Any(row=>row.Label==namesEn[429]),"English catalog after language switch");
                ui=new Deck(root);
                Check(ui.uiLanguage==0 && Matches(0) && GameDisc.PalLanguage(root)==2,"launcher language survives restart");
                ui.Go("general");
                ui.index=ui.rows.FindIndex(row=>row.Label=="Game language");
                foreach(int value in new[]{3,4,0,1,2}){
                    ui.Input("right");
                    Check(ui.uiLanguage==0 && Matches(value),"game language changes 60 titles "+GameDisc.Languages[value]);
                }
                ui.Save(false);
                ui=new Deck(root);
                Check(ui.uiLanguage==0 && Matches(2),"explicit French game language survives restart");
                ui.Go("general");
                ui.index=ui.rows.FindIndex(row=>row.Label=="Launcher language");
                ui.Input("left");
                Check(ui.uiLanguage==2 && Matches(2),"return to French interface");
                foreach(var (id,settingsLabel,gamesLabel) in new[]{
                    (0,"Settings","Minigames"),(1,"Einstellungen","Minispiele"),
                    (3,"Ajustes","Minijuegos"),(4,"Impostazioni","Minigiochi"),(2,"Paramètres","Mini-jeux")}){
                    ui.Input("right");
                    Check(ui.uiLanguage==id && Matches(id) && GameDisc.Language(ui.settings)==2,
                        "interface and 60 titles "+GameDisc.Languages[id]);
                    ui=new Deck(root);
                    Check(ui.uiLanguage==id && ui.rows[5].Label==settingsLabel && ui.rows[2].Label==gamesLabel,
                        "persisted UI "+GameDisc.Languages[id]);
                    ui.Draw(c);c.Flush();c.Capture($"ui-{id}-home.png");
                    ui.Go("settings");ui.Go("general");ui.index=1;
                    ui.Draw(c);c.Flush();c.Capture($"ui-{id}-general.png");
                }
                ui.Input("left");Check(ui.uiLanguage==4,"reverse language cycle");
                ui.Input("right");
            }
            Check(titles.Count==Mini.All.Length && titles.Values.Distinct().Count()==titles.Count,"60 distinct titles on local French disc");
            Check(local.MiniTitle(FindMini(429)).Contains("é") && titles[427].Contains("â") &&
                titles[422].Contains("è") && titles[438].Contains("î") && titles[434].Contains("ê"),"French accents in minigame titles");
            local.Go("catalog");local.Draw(c);c.Flush();c.Capture("fr-catalog.png");
            Check(local.rows.Any(row=>row.Label.EndsWith(titles[407])),"catalog uses European game names");
            local.Pick(FindMini(429));
            Check(local.title==titles[429],"setup uses localized name");
            for(int lang=0;lang<GameDisc.Languages.Length;lang++){
                local.settings["game.language"]=lang;
                var names=DiscTitles.ReadTitles(localPal,lang);
                Check(names.Count==Mini.All.Length && Mini.All.All(g=>names.TryGetValue(g.Id,out var label) &&
                    label.Length>0 && local.MiniTitle(g)==label),"EU title bank "+GameDisc.Languages[lang]);
                if(lang==1)Check(names[404].Contains('ü') && names[425].Contains('ß') &&
                    names.Values.Any(x=>x.Contains('Ö')) && names[428].Contains('ä'),"German letters");
                if(lang==3)Check(names[406].StartsWith("¡") && names.Values.Any(x=>x.Contains('ñ')) &&
                    names.Values.Any(x=>x.StartsWith("¿")),"Spanish punctuation and accents");
                local.Go("catalog");local.Draw(c);c.Flush();c.Capture($"pal-{lang}-catalog.png");
            }
            Check(DiscTitles.ReadTitles(localPal,-1).Count==0 && DiscTitles.ReadTitles(localPal,5).Count==0,
                "Invalid title bank rejected");
            local.settings["game.language"]=2;local.SelectDisc(fake);
            Check(local.MiniTitle(FindMini(407))==FindMini(407).Name,"no European title cache on US disc");
        }
        eu.Draw(c);c.Flush();c.Capture("europe10.png");
        eu.index=eu.rows.FindIndex(row=>row.Label=="Langue du jeu");
        eu.Input("right");eu.Save(false);
        eu.SetPacks(1,new(){"fr"});
        eu.LocalPacks(launch,eu.PackList("C"));
        Check(!launch.Environment.ContainsKey("PB_LOCAL_TEXT"),"native PAL language wins");
        eu.SetPacks(0,new());
        Check(GameDisc.PalLanguage(dir)==3 && !Room.Turns(dir).Any(),"Spanish and no legacy USA turns on PAL");
        eu.SelectDisc(fake);eu.uiLanguage=d.uiLanguage;eu.Save(false);Check(GameDisc.PalLanguage(dir)==-1,"return USA");
        header[32775]=1;File.WriteAllBytes(european,header);
        Check(!ValidDisc(european),"unsupported PAL revision");
        File.Delete(european);
        {
            var play=new Deck(dir);
            play.Go("catalog");
            play.Click(840,540);
            Check(play.page=="catalog" && play.job==null,"no quick launch on filter");
            play.index=play.rows.FindIndex(row=>row.Label.EndsWith(FindMini(427).Name));play.Scroll();
            var labels=new[]{"Start game","Spiel starten","Lancer le jeu","Iniciar partida","Avvia partita"};
            for(int lang=0;lang<labels.Length;lang++){
                play.uiLanguage=lang;play.Rebuild();
                Check(play.StartGameLabel==labels[lang] && play.Preview()?.Id==427,"start button "+labels[lang]);
                play.Draw(c);c.Flush();c.Capture($"start-{lang}.png");
            }
            void VerifyLaunch(string page,string trigger){
                Check(play.page=="session" && play.activeMini?.Id==427 && play.job!=null,"minigame launch "+trigger);
                for(int i=0;i<100 && play.job!=null;i++){Thread.Sleep(30);play.Poll();}
                Check(play.page==page && play.guard==null && play.job==null,"minigame return "+trigger);
            }
            play.Click(845,540);VerifyLaunch("catalog","click");
            play.Input("ok");play.index=play.rows.Count-1;play.Scroll();
            play.Draw(c);c.Flush();c.Capture("start-scrolled.png");
            play.PadInput(PadAction(i=>i==6,0,0));VerifyLaunch("mini","controller start");
            var keyboardEvent=Marshal.AllocHGlobal(128);
            try{
                Marshal.WriteInt32(keyboardEvent,0,0x300);
                Marshal.WriteInt32(keyboardEvent,24,62);
                Marshal.WriteInt16(keyboardEvent,32,0);Marshal.WriteByte(keyboardEvent,37,0);
                play.Event(keyboardEvent);
            }finally{Marshal.FreeHGlobal(keyboardEvent);}
            VerifyLaunch("mini","F5");
        }
        d.Back();d.disc=fake;
        d.Start(false,false);
        for(int i=0;i<100 && d.job!=null;i++){Thread.Sleep(30);d.Poll();}
        Check(d.page=="local" && d.guard==null && d.job==null,"local game and return");
        d.Back();d.index=1;Press(0);Press(0);d.network=0;d.port=39145;d.advanced=true;d.Start(true,false);
        for(int i=0;i<160 && d.shared=="" && d.job!=null;i++){Thread.Sleep(50);d.Poll();}
        Check(d.shared!="" && ModesConfig.Invitation(d.shared)==d.mode,"private room via loopback");
        d.Stop();Press(0);
        for(int i=0;i<120 && d.job!=null;i++){Thread.Sleep(30);d.Poll();}
        Check(d.job==null && d.shared=="" && d.guard==null,"room cancelled");
        string peer=Path.Combine(AppContext.BaseDirectory,"Guest-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(peer,"profile","Tours"));
        foreach(var f in new[]{"SDL3.dll","partyboard.exe","test.iso"})File.Copy(Path.Combine(dir,f),Path.Combine(peer,f),true);
        File.WriteAllBytes(Path.Combine(peer,"profile","Tours","broken.mp4turn"),new byte[]{7});
        var guest=new Deck(peer){nick="Guest",guestPass="123",disc=Path.Combine(peer,"test.iso")};
        var host=new Deck(dir){hostPass="123",nick="Host",port=39146,disc=fake};
        host.Go("turns");
        host.index=host.rows.FindIndex(r=>r.Label.Contains("3/20"));
        host.Input("ok");host.Input("ok");
        host.network=0;host.hostPass="123";host.advanced=true;host.Start(true,false);
        for(int i=0;i<200 && host.shared=="" && host.job!=null;i++){Thread.Sleep(30);host.Poll();}
        Check(host.shared!="" && host.turn!=null,"resume invitation");
        guest.invite=host.shared;
        guest.Go("join");guest.index=guest.rows.Count-1;guest.Input("ok");guest.Input("ok");
        var chatGuest=guest.room;var chatHost=host.room;
        bool spoke=false,answered=false,received=false;
        for(int i=0;i<300 && (guest.job!=null || host.job!=null);i++){
            Thread.Sleep(30);guest.Poll();host.Poll();
            if(host.room?.Waiting==true){
                if(!spoke){
                    if(guest.room?.ChatOpen!=true)continue;
                    Check(host.room.ChatOpen && !host.room.Say(" ") && !host.room.Say("a\nb") &&
                        !host.room.Say(new string('x',73)),"chat rejects invalid messages");
                    guest.index=guest.rows.FindIndex(row=>row.Label.Contains("chat",StringComparison.OrdinalIgnoreCase));
                    guest.Input("ok");guest.Input("ok");guest.Append("Prêt ?");guest.FinishEdit();
                    guest.Back();
                    Check(guest.page=="session" && guest.confirm==null,"chat returns without closing lobby");
                    spoke=true;
                }
                if(!answered){
                    if(host.room.ChatRows.Length==0)continue;
                    Check(host.room.ChatRows.Single()=="Guest (PC 2) · Prêt ?" && host.room.Say("Oui !"),"host receives and answers chat");
                    answered=true;
                }
                if(guest.room.ChatRows.Length<2)continue;
                Check(guest.room.ChatRows.Last()=="Host (H) · Oui !","guest receives host chat before confirmation");
                guest.Go("chat");guest.Draw(c);c.Flush();c.Capture("room-chat.png");guest.Back();
                received=true;
                if(!host.room.LobbyRows[0].StartsWith("Guest"))host.room.MoveGroup(0,1);
                host.Poll();
                Check(host.room.LobbyRows[0].StartsWith("Guest"),"host switches seats before start");
                host.uiLanguage=2;host.Rebuild();
                host.index=host.rows.FindIndex(row=>row.Label=="Délai en images");
                host.Input("right");
                Check(host.room.Delay==5,"host edits delay after ping");
                host.Draw(c);c.Flush();c.Capture("room8.png");
                host.index=0;host.Input("ok");
                host.room.ChangeDelay(1);
                Check(host.room.Delay==5 && host.room.CheckingSeats && host.room.ReadyMask==2,"host J2 locked while J1 waits");
                host.Draw(c);c.Flush();c.Capture("room-pending.png");
            }
            if(guest.room?.Waiting==true){
                Check(guest.room.LobbyRows[0].Contains("Guest"),"guest sees roster before confirming");
                Check(guest.room.Delay==5 && guest.room.LobbyPing>=0 && guest.room.DiscLabel=="USA Rev. 0",
                    "guest receives ping and locked delay");
                guest.Draw(c);c.Flush();c.Capture("room-guest.png");
                guest.Input("ok");
            }
        }
        Check(chatHost.ReadyMask==3 && !chatHost.CheckingSeats && !chatGuest.CheckingSeats,"all PCs ready after verification");
        Check(received,"chat exchange completed");
        Check(!chatHost.ChatOpen && !chatGuest.ChatOpen && chatHost.ChatRows.Length==0 &&
            chatGuest.ChatRows.Length==0 && !chatGuest.Say("late"),"chat closes and clears on launch");
        Check(guest.job==null && host.job==null && Room.resumed==2,"two peers loaded turn 3 through QUIC");
        Check(Room.Turns(peer).Single().Number==3 && File.ReadAllBytes(Path.Combine(peer,"profile","Tours","broken.mp4turn")).Single()==7,"automatic missing turn transfer without overwrite");
        Check(Room.hostSeat==1 && Room.guestSeat==0,"host retains J2 and guest J1");
        Room.CheckIdentity(peer,Room.Turns(peer).Single().Key).GetAwaiter().GetResult();
        Room.CheckThreePCs(dir).GetAwaiter().GetResult();
        Room.CheckThreePCs(dir,true).GetAwaiter().GetResult();
        var listed=new Room{Folder=dir,Port=39149,Listed=true,RoomName="Friday",Nick="Host",Passcode="RoomPass123",Interactive=true};
        try{
            var opened=new System.Threading.Tasks.TaskCompletionSource<bool>();
            listed.Status=s=>{if(s.Contains("39149"))opened.TrySetResult(true);};
            var serving=listed.Run();
            opened.Task.WaitAsync(TimeSpan.FromSeconds(8)).GetAwaiter().GetResult();
            var browser=new Deck(peer){uiLanguage=0};
            browser.Go("browser");browser.index=1;browser.Input("ok");
            browser.Append("127.0.0.1:39149");browser.FinishEdit();
            Check(new Deck(peer).friends.Any(ep=>ep.Port==39149),"saved friend port");
            for(int i=0;i<220 && browser.search!=null;i++){Thread.Sleep(30);browser.Poll();}
            browser.index=Array.FindIndex(browser.found,r=>r.Info.Name=="Friday");
            Check(browser.index>=0,"saved IP room found");
            browser.Scroll();browser.Draw(c);c.Flush();c.Capture("room-list.png");
            browser.Input("ok");browser.Input("ok");browser.Append("bad-pass");browser.FinishEdit();
            browser.index=browser.rows.Count-1;
            try{browser.Input("ok");throw new Exception("wrong password accepted");}catch(ArgumentException){}
            Check(browser.page=="password" && browser.invite=="" && browser.guestPass=="","wrong password keeps room private");
            browser.Input("ok");browser.Append(listed.Passcode);browser.FinishEdit();
            browser.index=browser.rows.Count-1;browser.Input("ok");
            Check(browser.page=="review" && ModesConfig.Invitation(browser.invite)=="C","browser unlocks rule review");
            browser.Back();browser.Back();browser.Back();
            Check(browser.search==null && browser.guestPass=="" && browser.invite=="","browser cleanup");
            Check(!File.ReadAllText(browser.preferences).Contains(listed.Passcode),"no password persisted");
        }finally{listed.Stop.Cancel();}
        if(Environment.GetEnvironmentVariable("MP4_CHECK_LAN")=="1"){
            var addr=Room.LocalAddresses().First(a=>System.Net.IPAddress.Parse(a).AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork);
            var lan=new Room{Folder=dir,Port=39150,Address=addr,Listed=true,RoomName="LAN Test",Nick="Host",Passcode=Guid.NewGuid().ToString("N")[..16]};
            var listening=new System.Threading.Tasks.TaskCompletionSource<bool>();
            lan.Status=s=>{if(s.Contains("39150"))listening.TrySetResult(true);};
            var serve=lan.Run();
            try{
                listening.Task.WaitAsync(TimeSpan.FromSeconds(8)).GetAwaiter().GetResult();
                var rooms=Room.Browse(Array.Empty<System.Net.IPEndPoint>(),default).GetAwaiter().GetResult();
                Check(rooms.Any(r=>r.Info.Name=="LAN Test" && r.Address.Port==39150),"LAN broadcast + QUIC listing on local adapter");
            }finally{lan.Stop.Cancel();try{serve.GetAwaiter().GetResult();}catch(OperationCanceledException){}}
        }
        host.uiLanguage=0;host.Go("settings");
        host.index=host.rows.FindIndex(r=>r.Label=="Advanced");host.Input("ok");
        host.index=host.rows.FindIndex(r=>r.Label=="Network check");host.Input("ok");
        Check(host.page=="netcheck","advanced network menu");
        Check(!host.rows.Any(r=>r.Label=="127.0.0.1"),"network addresses initially hidden");
        host.index=host.rows.Count-1;host.Input("ok");
        Check(host.rows.Any(r=>r.Label=="127.0.0.1"),"reveal local IPs");
        using(var busy=new System.Net.Sockets.UdpClient(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback,0))){
            host.port=((System.Net.IPEndPoint)busy.Client.LocalEndPoint).Port;
            try{host.CheckHosting("127.0.0.1");throw new Exception("occupied port accepted");}
            catch(InvalidOperationException e){Check(e.Message.Contains(host.port.ToString()),"busy UDP warning");}
        }
        Check(host.rows.Any(r=>r.Label.Contains("IPv6")) && host.rows.Any(r=>r.Label.Contains("IPv4")),"network diagnostics");
        // Exercise the real SDL window with a dummy video driver.
        Check(Deck.Run()==0,"SDL window and exit");
    }
}

sealed partial class Room {
    internal void TestPause(int count)=>reconnecting=count;
    internal static int resumed,hostSeat=-1,guestSeat=-1;
    internal static async System.Threading.Tasks.Task CheckThreePCs(string dir,bool listed=false){
        var code=new System.Threading.Tasks.TaskCompletionSource<string>(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
        var h=new Room{Folder=dir,Interactive=true,AllowChat=false,Computers=3,Nick="Host",Port=39147,Seats=2,Share=s=>code.TrySetResult(s)};
        var a=new Room{Folder=dir,Interactive=true,Nick="One"};
        var b=new Room{Folder=dir,Interactive=true,Nick="Two"};
        var limit=TimeSpan.FromSeconds(10);
        async System.Threading.Tasks.Task Until(Func<bool> done){
            for(int i=0;i<500;i++){
                if(done())return;
                await System.Threading.Tasks.Task.Delay(10);
            }
            throw new Exception("Timed out waiting for lobby");
        }
        try{
            h.Listed=listed;h.UnlockAll=listed;a.UnlockAll=b.UnlockAll=!listed;
            var opened=new System.Threading.Tasks.TaskCompletionSource<bool>();
            if(listed){
                h.Port=39148;
                h.Passcode=a.Passcode=b.Passcode="Party-Test123";
                h.Status=s=>{if(s.Contains("39148"))opened.TrySetResult(true);};
            }
            var host=h.Run();
            if(listed){
                await opened.Task.WaitAsync(limit);
                var result=await Probe(Friend("127.0.0.1:39148"),default);
                if(result==null || result.Info.Joined!=1 || result.Info.Capacity!=3 || code.Task.IsCompleted)throw new Exception("listing");
                try{Unlock(result,"wrong-password");throw new Exception("password bypass");}
                catch(System.Security.Cryptography.CryptographicException){}
                try{Unlock(result with {Pin=new string('0',64)},a.Passcode);throw new Exception("pin mismatch");}
                catch(System.Security.Cryptography.CryptographicException){}
                a.Invite=b.Invite=Unlock(result,a.Passcode);
                var other=Directory.CreateDirectory(Path.Combine(dir,"different-build")).FullName;
                File.Copy(Path.Combine(dir,"partyboard.exe"),Path.Combine(other,"partyboard.exe"),true);
                File.WriteAllBytes(Path.Combine(other,"extra.dll"),new byte[]{1,2,3});
                var mismatch=new Room{Folder=other,Invite=a.Invite,Passcode=a.Passcode,Nick="Other"};
                try{await mismatch.Run().WaitAsync(limit);throw new Exception("accepted different build");}
                catch(InvalidDataException ex) when(ex.Message==mismatch.BuildMismatch()){
                    Console.WriteLine("PASS QUIC build rejection delivered before close");
                }
                Console.WriteLine("PASS listed room, no shared code, password and certificate binding");
            }else a.Invite=b.Invite=await code.Task.WaitAsync(limit);
            var first=a.Run();
            var last=b.Run();
            await Until(()=>h.Waiting);
            if(h.ChatOpen || h.PlayerCount!=4 || h.LobbyRows.Length!=3)throw new Exception("PC count");
            h.SetDelay(8);if(h.Delay!=8)throw new Exception("explicit delay");
            for(int i=0;i<12;i++)h.ChangeDelay(-1);
            if(h.Delay!=0)throw new Exception("delay floor");
            for(int i=0;i<12;i++)h.ChangeDelay(1);
            h.ConfirmLobby();
            await Until(()=>a.Waiting && b.Waiting);
            if(a.UnlockAll!=listed || b.UnlockAll!=listed)throw new Exception("host unlock policy");
            if(a.Delay!=10 || b.Delay!=10 || a.ChatOpen || b.ChatOpen)throw new Exception("lobby options");
            a.ConfirmLobby();
            await Until(()=>System.Numerics.BitOperations.PopCount((uint)h.ReadyMask)==2);
            if(!h.CheckingSeats || !b.Waiting || !a.CheckingSeats || host.IsCompleted)throw new Exception("early launch");
            b.ConfirmLobby();
            await System.Threading.Tasks.Task.WhenAll(host,first,last).WaitAsync(limit);
            if(h.ReadyMask!=7 || h.CheckingSeats)throw new Exception("final confirmations");
            Console.WriteLine("PASS 3 local clients, 4 seats, disabled chat, delay limits and staggered confirmations");
        }finally{h.Stop.Cancel();a.Stop.Cancel();b.Stop.Cancel();}
    }
    internal static async System.Threading.Tasks.Task CheckIdentity(string dir,string key){
        var r=new Room{Folder=dir,Nick="Host",ResumeKey=key,total=2,Game=0};
        r.peers.Add(new Peer{Name="Guest",Count=1,First=1});
        await r.PrepareLobby(default);
        if(r.offset!=1 || r.peers[0].First!=0)throw new Exception("J2 mapping lost");
        Console.WriteLine("PASS recognized host as J2 from guest save");
    }
    internal static void CheckStorage(string dir,byte[] state){
        void Assert(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
        string root=Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(dir),"save-"+Guid.NewGuid().ToString("N"))).FullName;
        foreach(var f in new[]{"SDL3.dll","partyboard.exe"})File.Copy(Path.Combine(dir,f),Path.Combine(root,f));
        string engine=EngineBuild(root,false);
        var history=new byte[TurnV3];
        state.CopyTo(history,0);
        history[0]=3;
        history[444]=145;history[445]=1;history[476]=1;
        string historyFile=Path.Combine(root,"history.mp4turn");
        foreach(string rule in new[]{"C","H","Q200000"}){
            File.WriteAllBytes(historyFile,Encode(history,rule,engine,1,DateTime.Now,123));
            Assert(Decode(historyFile,rule)?.Bytes.SequenceEqual(history)==true,"v3 history "+rule);
        }
        foreach(var (offset,value) in new[]{(0,2),(445,3),(476,8),(477,3),(478,3),(479,2)}){
            var invalid=(byte[])history.Clone();
            invalid[offset]=(byte)value;
            Assert(!Valid(invalid),"invalid history offset "+offset);
        }
        Assert(!Valid(history[..^1]) && !Valid(history[..444]),"truncated history");
        foreach(var pair in new[]{(WinPublic014,WinPublic013),(PalPublic014,PalPublic013),
                (WinPublic014,WinProgress),(PalPublic014,PalProgress),
                (WinPublic013,WinPublic012),(PalPublic013,PalPublic012),(WinPublic013,WinCaptions),(PalPublic013,PalCaptions),
                (WinCaptions,WinResumeHistory),(PalCaptions,PalResumeHistory),
                (WinCaptions,WinPublic012),(PalCaptions,PalPublic012),(WinResumeHistory,WinWideStory),(PalResumeHistory,PalWideStory),
                (WinResumeHistory,WinPublic012),(PalResumeHistory,PalPublic012),(WinWideStory,WinPublic012),(PalWideStory,PalPublic012),
                (WinWideStory,WinWideMovies),(PalWideStory,PalWideMovies)}){
            Assert(CanRead(pair.Item1,pair.Item2,Simulation) && !CanRead(pair.Item2,pair.Item1,Simulation)
                && !Compatible(pair.Item1,pair.Item2,Simulation),"widescreen turn migration only");
        }
        Assert(!CanRead(WinWideStory,PalPublic012,Simulation) && !CanRead(PalWideStory,WinPublic012,Simulation)
            && !CanRead(WinWideStory,WinPublic012,"invalid") && !CanRead(WinWideStory,new string('0',64),Simulation),
            "widescreen rejects other regions, protocols and unknown builds");
        Assert(CanRead(WinBowser,WinResults,Simulation) && CanRead(PalBowser,PalResults,Simulation) &&
            !CanRead(WinResults,WinBowser,Simulation) && !CanRead(PalBowser,WinResults,Simulation) &&
            !Compatible(WinBowser,WinResults,Simulation),"Bowser fix accepts older saves but not mixed lobby builds");
        Assert(CanRead(WinLimits,WinEdges,Simulation) && CanRead(PalLimits,PalEdges,Simulation) &&
            !CanRead(WinEdges,WinLimits,Simulation) && !CanRead(PalEdges,PalLimits,Simulation) &&
            !CanRead(PalLimits,WinLimits,Simulation) && !CanRead(WinLimits,PalLimits,Simulation) &&
            !Compatible(WinLimits,WinEdges,Simulation) && !Compatible(PalLimits,PalEdges,Simulation),
            "Wide scene limits preserve save upgrades and lobby isolation");
        Assert(CanRead(WinEdges,WinUltra,Simulation) && CanRead(PalEdges,PalUltra,Simulation) &&
            !CanRead(WinUltra,WinEdges,Simulation) && !CanRead(PalUltra,PalEdges,Simulation) &&
            !CanRead(PalEdges,WinEdges,Simulation) && !CanRead(WinEdges,PalEdges,Simulation) &&
            !Compatible(WinEdges,WinUltra,Simulation) && !Compatible(PalEdges,PalUltra,Simulation),
            "Scenery adjustments preserve save upgrades and lobby isolation");
        Assert(CanRead(WinUltra,WinTitles,Simulation) && CanRead(PalUltra,PalTitles,Simulation) &&
            !CanRead(WinTitles,WinUltra,Simulation) && !CanRead(PalTitles,PalUltra,Simulation) &&
            !CanRead(PalUltra,WinUltra,Simulation) && !CanRead(WinUltra,PalUltra,Simulation) &&
            !Compatible(WinUltra,WinTitles,Simulation) && !Compatible(PalUltra,PalTitles,Simulation),
            "Ultrawide presets preserve save upgrades and lobby isolation");
        Assert(CanRead(WinTitles,WinQuality,Simulation) && CanRead(PalTitles,PalQuality,Simulation) &&
            !CanRead(WinQuality,WinTitles,Simulation) && !CanRead(PalQuality,PalTitles,Simulation) &&
            !CanRead(PalTitles,WinTitles,Simulation) && !CanRead(WinTitles,PalTitles,Simulation) &&
            !Compatible(WinTitles,WinQuality,Simulation) && !Compatible(PalTitles,PalQuality,Simulation),
            "Regional instruction titles preserve save upgrades and lobby isolation");
        Assert(CanRead(WinQuality,WinPanels,Simulation) && CanRead(PalQuality,PalPanels,Simulation) &&
            !CanRead(WinPanels,WinQuality,Simulation) && !CanRead(PalPanels,PalQuality,Simulation) &&
            !CanRead(PalQuality,WinQuality,Simulation) && !CanRead(WinQuality,PalQuality,Simulation) &&
            !Compatible(WinQuality,WinPanels,Simulation) && !Compatible(PalQuality,PalPanels,Simulation),
            "Graphics quality preserves regional save upgrades and lobby isolation");
        Assert(CanRead(WinPanels,WinWide,Simulation) && CanRead(PalPanels,PalWide,Simulation) &&
            !CanRead(WinWide,WinPanels,Simulation) && !CanRead(PalWide,PalPanels,Simulation) &&
            !CanRead(PalPanels,WinPanels,Simulation) && !CanRead(WinPanels,PalPanels,Simulation) &&
            !Compatible(WinPanels,WinWide,Simulation) && !Compatible(PalPanels,PalWide,Simulation),
            "Split-screen framing preserves regional save upgrades and lobby isolation");
        Assert(CanRead(WinWide,WinPiano,Simulation) && CanRead(PalWide,PalPiano,Simulation) &&
            !CanRead(WinPiano,WinWide,Simulation) && !CanRead(PalPiano,PalWide,Simulation) &&
            !CanRead(PalWide,WinWide,Simulation) && !CanRead(WinWide,PalWide,Simulation) &&
            !Compatible(WinWide,WinPiano,Simulation) && !Compatible(PalWide,PalPiano,Simulation),
            "Auto wide preserves regional save upgrades and lobby isolation");
        Assert(CanRead(WinPiano,WinBowser,Simulation) && CanRead(PalPiano,PalBowser,Simulation) &&
            !CanRead(WinBowser,WinPiano,Simulation) && !CanRead(PalPiano,WinBowser,Simulation) &&
            !Compatible(WinPiano,WinBowser,Simulation),"Piano fix preserves save upgrades and lobby isolation");
        Assert(CanRead(WinResults,WinStats,Simulation) && CanRead(PalResults,PalStats,Simulation) &&
            CanRead(PalResults,PalEurope,Simulation) && !CanRead(PalStats,PalResults,Simulation) &&
            !CanRead(WinResults,PalStats,Simulation) && !CanRead(PalResults,WinStats,Simulation) &&
            !Compatible(WinResults,WinStats,Simulation),"results save migration preserves lobby compatibility checks");
        Assert(CanRead(WinStats,WinEurope,Simulation) && CanRead(PalStats,PalEurope,Simulation) &&
            !CanRead(WinEurope,WinStats,Simulation) && !CanRead(PalEurope,PalStats,Simulation) &&
            !CanRead(PalStats,WinEurope,Simulation) && !CanRead(WinStats,PalEurope,Simulation) &&
            !CanRead(PalStats,PalEurope,"old"),"stats migration forward and same region only");
        Assert(CanRead(Win9,Win8,Simulation) && CanRead(Win9,Win7,Simulation) && !CanRead(Win8,Win9,Simulation),"Windows turn migration");
        Assert(!ModesConfig.Valid("XFFFFFF0650000") && !ModesConfig.Valid("XFFFFFF1650000") && !ModesConfig.Valid("XFFFFFF1FF") && !ModesConfig.Valid("XFFFFFF100ZZZZ"),"invalid Chaos+ options");
        Assert(CanRead(WinRandom,Win9,Simulation) && CanRead(WinRandom,Win7,Simulation) && !CanRead(Win9,WinRandom,Simulation),"Randomizer migration");
        Assert(!ModesConfig.Valid("R400000") && !ModesConfig.Valid("R3F000Z") && !ModesConfig.Valid("R3F000"),"invalid Randomizer flags");
        string test=Path.Combine(root,"plus.mp4turn");
        Assert(CanRead(WinQuick,WinSeries,Simulation) && CanRead(WinQuick,Win7,Simulation) &&
            !CanRead(WinSeries,WinQuick,Simulation) && !CanRead(WinQuick,Win7,"old"),"Quick party migration");
        foreach(string rule in new[]{"Q041000","Q511000","Q003000","Q053000","Q051001","Q0A1000","Q5"})
            if(ModesConfig.Valid(rule))throw new Exception("Invalid quick settings accepted");
        for(int count=5;count<=50;count++)for(int pace=0;pace<=2;pace++){
            var body=state.ToArray();body[12]=body[37]=(byte)count;
            var id=ModesConfig.Quick(count,pace);
            File.WriteAllBytes(test,Encode(body,id,engine,1,DateTime.Now,100));
            var restored=Decode(test,null);
            if(restored?.Rules!=id || restored.Limit!=count || ModesConfig.QuickPace(id)!=pace)throw new Exception("Quick party checkpoint");
        }
        Assert(true,"Quick party all 138 configurations");
        try{Encode(state,"Q051000",engine,1,DateTime.Now,100);throw new Exception("Wrong limit");}
        catch(InvalidDataException){Assert(true,"Quick party rejects inconsistent save");}
        for(int i=0;i<64;i++){
            var mixed=ModesConfig.Mix(i,i*1040);
            File.WriteAllBytes(test,Encode(state,mixed,engine,3,DateTime.Now,123));
            var back=Decode(test,null);
            if(back?.Rules!=mixed || ModesConfig.MixFlags(back.Rules)!=i || ModesConfig.MixSeed(back.Rules)!=i*1040 ||
                !back.Bytes.SequenceEqual(state) || Decode(test,"H")!=null)throw new Exception("Randomizer state");
        }
        Assert(true,"64 Randomizer checkpoint combinations");
        Assert(CanRead(WinUltimate,WinLobby,Simulation) && CanRead(PalUltimate,PalLobby,Simulation) &&
            !CanRead(WinUltimate,PalLobby,Simulation) && !Compatible(WinUltimate,WinLobby,Simulation),"old saves and lobby isolation");
        Assert(CanRead(WinEconomy,WinUltimate,Simulation) && CanRead(PalEconomy,PalUltimate,Simulation) &&
            !CanRead(WinEconomy,PalUltimate,Simulation) && !Compatible(WinEconomy,WinUltimate,Simulation),"economy save upgrade and lobby isolation");
        var u=Deck.LegacyUltimate(42);
        foreach(var id in new[]{u,u+"1515051E010603030BECF5","K"+u[1..14]+"00"+Word(state,12).ToString("D2")+"2"+new string('0',49)}){
            File.WriteAllBytes(test,Encode(state,id,engine,1,DateTime.Now,123));
            Assert(Decode(test,null)?.Rules==id,"extended rules checkpoint "+id[0]);
        }
        Assert(!ModesConfig.Valid(u+"1514051E010603030BECF5") && !ModesConfig.Valid(u+"1515041E010603030BECF5") &&
            !ModesConfig.Valid(u+"1515051E013203030BECF5") && !ModesConfig.Valid(u+"1515051E0106030364ECF5") &&
            !ModesConfig.Valid(u+"1515051E010603030BECF6"),"invalid economy settings");
        Assert(!ModesConfig.Valid(u[..67]) && !ModesConfig.Valid(u[..22]+new string('0',28)+u[50..]) &&
            !ModesConfig.Valid(u[..16]+"992"+u[19..]),"reject malformed combined settings");
        foreach(string rule in new[]{"XFFFFFF132002A","X000000500FFFF","XFFFFFE1640000"}){
            File.WriteAllBytes(test,Encode(state,rule,engine,2,DateTime.Now,123));
            var restored=Decode(test,null);
            Assert(restored?.Rules==rule && restored.Slot==2 && restored.Duration==123 && restored.Bytes.SequenceEqual(state) && Decode(test,"C")==null,"Chaos+ checkpoint "+rule);
        }
        var room=new Room{Folder=root,build=engine,total=2,Rules="P800405",Frames=3600,Status=_=>{}};
        SetPolicy(root,2,2);
        room.Commit(state);
        Assert(!Turns(root).Any(),"skip odd turn on interval 2");
        var manual=new Room{Folder=root,build=engine,total=2,Rules="C",Frames=100,Status=_=>{}};
        manual.Commit(state);manual.SaveAndLeave();
        Assert(manual.Stop.IsCancellationRequested && Turns(root).Single().Number==3,"save and leave outside interval");
        byte[] At(byte n){var copy=state.ToArray();copy[8]=copy[36]=n;return copy;}
        foreach(byte n in new byte[]{1,2,20})room.Commit(At(n));
        var all=Turns(root).Where(x=>x.Rules==room.Rules).ToArray();
        Assert(all.Length==3 && all.All(x=>x.Slot==2 && x.Duration==3600 && x.Rules==room.Rules && x.Engine==engine),"slots, duration and frequency");
        var turn=all.Single(x=>x.Number==2);
        Assert(turn.Preview.EndsWith(room.runId+"-2.rgb565"),"preview mapped to correct session");
        Assert(Turns(root).Count(x=>x.Rules==room.Rules)==3,"reload without images");
        Assert(turn.Character(3)==3 && turn.Stars(2)==2 && turn.Coins(1)==11,"native player fields");
        string file=Directory.GetFiles(Path.Combine(root,"profile","Tours-Perso"),"*T02.mp4turn").Single();
        byte[] good=File.ReadAllBytes(file);
        File.WriteAllBytes(file+".interrupted.tmp",good[..50]);
        Assert(Turns(root).Count(x=>x.Rules==room.Rules)==3,"ignore interrupted temporary save");
        File.WriteAllBytes(file,good[..20]);
        Assert(Turns(root).Single(x=>x.Number==2).Backup,"recover truncated primary");
        File.WriteAllBytes(file+".bak",good[..32]);
        Assert(Turns(root).Count(x=>x.Rules==room.Rules)==2,"reject two incomplete copies");
        Assert(Decode(file,"P")==null,"reject incomplete file");
        void Mutate(int offset,byte value,bool rehash=true){
            byte[] copy=good.ToArray();copy[offset]=value;
            if(rehash)System.Security.Cryptography.SHA256.HashData(copy.AsSpan(32)).CopyTo(copy,0);
            File.WriteAllBytes(file,copy);
        }
        Mutate(33,255,false);
        Assert(Decode(file,"P")==null,"digest mismatch");
        Mutate(32,1);
        Assert(Decode(file,"P")==null,"old native version");
        Mutate(68,4);
        Assert(Decode(file,"P")==null,"inconsistent turn");
        Mutate(285,16);
        Assert(Decode(file,"P")==null,"invalid character");
        Mutate(288,4);
        Assert(Decode(file,"P")==null,"invalid controller");
        Mutate(480,(byte)(good[480]^1));
        Assert(Decode(file,"P")==null,"incompatible rules contract");
        Mutate(512,(byte)(good[512]^1));
        Assert(Turns(root).Count(x=>x.Rules==room.Rules)==2,"foreign engine");
        try{Import(root,file,3);throw new Exception("foreign import");}catch(InvalidDataException){}
        File.WriteAllBytes(file,good);
        Assert(Decode(file,"C")==null,"wrong rules bank");
        var a=Export(root,turn);var b=Export(root,turn);
        Assert(a!=b && File.ReadAllBytes(a).SequenceEqual(good),"non-destructive exports");
        var imported=Import(root,a,3);
        Assert(imported.Key==turn.Key && Turns(root).Count(x=>x.Rules==room.Rules)==4,"import into another slot");
        try{Import(root,a,3);throw new Exception("duplicate import");}catch(InvalidDataException){}
        try{WriteNew(a,new byte[]{1});throw new Exception("overwrite");}catch(IOException){}
        Assert(File.ReadAllBytes(a).SequenceEqual(good) && Turns(root).Count(x=>x.Rules==room.Rules)==4,"no overwrite or duplicate");
        var old=state.Concat(System.Text.Encoding.ASCII.GetBytes("P000001")).ToArray();
        File.WriteAllBytes(file,System.Security.Cryptography.SHA256.HashData(old).Concat(old).ToArray());
        Assert(Decode(file,"P").Rules=="P000001" && Decode(file,"H")==null,"legacy custom rules");
        File.WriteAllBytes(file,System.Security.Cryptography.SHA256.HashData(state).Concat(state).ToArray());
        Assert(Decode(file,"H").Rules=="H" && Decode(file,null)==null,"legacy Chaos only with bank context");
    }
    internal async System.Threading.Tasks.Task TestStart(){
        if(Host)hostSeat=offset;else guestSeat=offset;
        if(initial.Length==444 && BitConverter.ToInt32(initial,8)==3)
            System.Threading.Interlocked.Increment(ref resumed);
        await System.Threading.Tasks.Task.Delay(250);
    }
}
