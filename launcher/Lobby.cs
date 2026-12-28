using System;
using System.IO;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using System.Linq;

sealed class Lobby:Form {
    TextBox name=new(){Text=Environment.UserName,MaxLength=20},ip=new(),code=new(){MaxLength=256},endpoint=new(){PlaceholderText="IPv4:port du relais UDP"};
    NumericUpDown seats=new(){Minimum=1,Maximum=3},hosts=new(){Minimum=2,Maximum=4},port=new(){Minimum=1024,Maximum=65535,Value=51904},delay=new(){Minimum=0,Maximum=10,Value=4};
    ComboBox mode=new(){DropDownStyle=ComboBoxStyle.DropDownList},game=new(){DropDownStyle=ComboBoxStyle.DropDownList};
    CheckBox compact=new(){Text="Cache réduit (16 Mio)",AutoSize=true};
    CheckBox nat=new(){Text="UPnP temporaire",AutoSize=true},relay=new(){Text="Relais externe",AutoSize=true};
    Button launch=new(),stop=new(){Text="Arrêter",Enabled=false},copy=new(){Text="Copier",Enabled=false};
    TextBox log=new(){Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.FromArgb(21,34,53),ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle};
    Room room;
    readonly ComboBox preset=new(){DropDownStyle=ComboBoxStyle.DropDownList};
    readonly Button customize=new(){Text="Voir les règles"};
    bool localRunning;
    string custom="PFFFFFF";
    static string Folder=>Path.Combine(AppContext.BaseDirectory,"Jeu");
    string SelectedRules=>preset.SelectedIndex switch{1=>"H",2=>custom,_=>"C"};
    string EffectiveRules=>mode.SelectedIndex==1 ? ModesConfig.Invitation(code.Text) :
        mode.SelectedIndex==0 && game.SelectedIndex==0 && checkpoint.SelectedItem is Room.Turn t ? t.Rules : SelectedRules;
    void ShowRules(){
        var value=EffectiveRules;
        if(value==null)return;
        if(value[0] is 'R' or 'Q'){MessageBox.Show(this,ModesConfig.Describe(value),ModesConfig.Title(value));return;}
        bool editable=preset.Enabled && preset.SelectedIndex==2;
        using var dialog=new Form{Text="Règles · "+ModesConfig.Title(value),Font=Font,StartPosition=FormStartPosition.CenterParent,
            ClientSize=new Size(525,Math.Min(620,Screen.FromControl(this).WorkingArea.Height-95)),MinimumSize=new Size(390,310)};
        var hint=new Label{Dock=DockStyle.Top,Height=54,Padding=new Padding(8),Text="Case cochée = règle Chaos. Les autres interactions gardent les règles classiques."};
        var list=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,IntegralHeight=false,HorizontalScrollbar=true};
        int bits=Convert.ToInt32(ModesConfig.Mask(value),16);
        for(int i=0;i<ModesConfig.Labels.Length;i++)list.Items.Add(ModesConfig.Labels[i],(bits&(1<<i))!=0);
        if(!editable)list.ItemCheck+=(_,e)=>e.NewValue=e.CurrentValue;
        var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=54,Padding=new Padding(6)};
        if(editable)foreach(var text in new[]{"Tout cocher","Tout décocher"}){
            var b=new Button{Text=text,AutoSize=true};
            b.Click+=(_,_)=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,text=="Tout cocher");};
            bar.Controls.Add(b);
        }
        var ok=new Button{Text=editable?"Appliquer":"Fermer",DialogResult=DialogResult.OK,AutoSize=true};
        bar.Controls.Add(ok);
        dialog.Controls.AddRange(new Control[]{list,hint,bar});
        if(dialog.ShowDialog(this)!=DialogResult.OK || !editable)return;
        bits=0;
        foreach(int i in list.CheckedIndices)bits|=1<<i;
        custom="P"+bits.ToString("X6");
        LayoutState();
    }
    async Task Local(){
        localRunning=true;
        LayoutState();
        try{
            ModesConfig.Remember(Folder,SelectedRules);
            var app=new System.Diagnostics.ProcessStartInfo(Path.Combine(Folder,"partyboard.exe")){WorkingDirectory=Folder,UseShellExecute=false};
            app.Environment["PB_MODE"]=SelectedRules;
            app.Environment["PB_RULES"]=ModesConfig.Mask(SelectedRules);
            app.Environment["PB_COMPACT_TEXTURES"]=compact.Checked?"1":"0";
            app.Environment.Remove("PB_ONLINE_PIPE");
            app.Environment.Remove("PB_MATCH");
            log.Text="Partie locale · "+ModesConfig.Title(SelectedRules);
            using var proc=System.Diagnostics.Process.Start(app);
            await proc.WaitForExitAsync();
            log.Text=proc.ExitCode==0?"Partie terminée.":"Fin du jeu · code "+proc.ExitCode;
        }catch(Exception e){log.Text=e.Message;}
        finally{localRunning=false;LayoutState();}
    }
    readonly ComboBox checkpoint=new(){DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=550};
    readonly Label summary=new(){TextAlign=ContentAlignment.MiddleLeft};
    void RefreshTurns(){
        checkpoint.BeginUpdate();
        try {
            checkpoint.Items.Clear();
            checkpoint.Items.Add("Nouvelle partie");
            foreach(var t in Room.Turns(Path.Combine(AppContext.BaseDirectory,"Jeu")).DistinctBy(t=>t.Key))
                checkpoint.Items.Add(t);
        } catch(Exception e) when(e is IOException or UnauthorizedAccessException){
            log.AppendText("Sauvegardes inaccessibles · "+e.Message);
        } finally {checkpoint.SelectedIndex=0;checkpoint.EndUpdate();}
    }
    void ShowTurn(){
        summary.Text=mode.SelectedIndex!=0?"L’hôte choisit le tour. Gardez votre copie locale.":
            game.SelectedIndex!=0?"Pour reprendre, choisissez Menus et plateaux.":
            checkpoint.SelectedItem is Room.Turn t ? t.Scores() :
            "Une sauvegarde distincte sera créée au début de chaque tour.";
    }
    readonly TableLayoutPanel grid=new(){
        AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Top,
        ColumnCount=4,RowCount=14,Padding=new Padding(14,8,14,10)
    };
    void Place(Control c,int row,int col=0,int span=1){
        c.Margin=new Padding(6,5,6,5);
        c.Anchor=AnchorStyles.Left|AnchorStyles.Right;
        if(c is Label label){label.AutoSize=true;label.TextAlign=ContentAlignment.MiddleLeft;}
        if(c is CheckBox check)check.AutoSize=true;
        if(c is Button button){button.AutoSize=true;button.Padding=new Padding(4,3,4,3);}
        grid.Controls.Add(c,col,row==13?1:row==0?0:row+1);
        grid.SetColumnSpan(c,span);
    }
    void Field(string title,Control input,int row,int col=0,int span=1){
        Place(new Label{Text=title},row,col);
        Place(input,row,col+1,span);
    }

    void LayoutState(){
        bool host=mode.SelectedIndex==0,idle=room==null && !localRunning,local=mode.SelectedIndex==2;
        bool locked=host && game.SelectedIndex==0 && checkpoint.SelectedItem is Room.Turn;
        preset.Enabled=idle && (local || host && !locked);
        customize.Enabled=idle && EffectiveRules!=null;
        customize.Text=preset.Enabled && preset.SelectedIndex==2?"Personnaliser…":"Voir les règles";
        foreach(Control field in grid.Controls){
            int row=grid.GetRow(field);
            if(row>=2 && row<=10)field.Visible=!local || field==compact;
        }
        compact.Enabled=mode.Enabled=name.Enabled=seats.Enabled=relay.Enabled=launch.Enabled=idle;
        checkpoint.Enabled=idle && host && game.SelectedIndex==0;
        ShowTurn();
        if(!preset.Enabled && EffectiveRules!=null && (locked || !host && !local))
            summary.Text=ModesConfig.Title(EffectiveRules)+" · "+summary.Text;
        ip.Enabled=idle && host;
        port.Enabled=hosts.Enabled=game.Enabled=delay.Enabled=idle && host;
        nat.Enabled=idle && host && !relay.Checked;
        endpoint.Enabled=idle && host && relay.Checked;
        code.ReadOnly=host || !idle;
        launch.Text=local?"Jouer en local":host?"Créer le salon et être prêt":"Rejoindre et être prêt";
        stop.Enabled=room!=null;
    }
    void UpdateUi(Action fn){if(!IsDisposed && IsHandleCreated)BeginInvoke(fn);}
    internal bool CheckTurns(){
        mode.SelectedIndex=0;
        grid.PerformLayout();
        foreach(Control field in grid.Controls)
            if(grid.Controls.Cast<Control>().Any(other=>field!=other && field.Bounds.IntersectsWith(other.Bounds))) return false;
        code.Text="mp4-online5-room8|D|192.168.100.100|51904|"+new string('A',64)+"|"+new string('F',48)+"|PFFFFFF";
        var last=code.GetPositionFromCharIndex(code.TextLength-1);
        code.Clear();
        if(last.Y<=0 || last.Y+code.Font.Height>code.ClientSize.Height) return false;
        game.SelectedIndex=0;
        if(!checkpoint.Enabled || checkpoint.Items.Count<1) return false;
        if(checkpoint.Items.Count>1){
            checkpoint.SelectedIndex=1;
            if(checkpoint.SelectedItem is not Room.Turn t || !summary.Text.EndsWith(t.Scores())) return false;
        }
        mode.SelectedIndex=1;
        return !checkpoint.Enabled && !checkpoint.Bounds.IntersectsWith(summary.Bounds)
            && !summary.Bounds.IntersectsWith(hosts.Bounds);
    }
    public Lobby(){
        Text="PartyBoard   /   Classique + Chaos   ·   USA / EUR Rev. 0   ·   Rumble";
        SuspendLayout();
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        Font=new Font("Segoe UI",10);
        BackColor=Color.FromArgb(242,246,251);
        ForeColor=Color.FromArgb(22,42,69);
        ClientSize=new Size(740,716);
        AutoScroll=true;
        StartPosition=FormStartPosition.CenterScreen;
        grid.SuspendLayout();
        foreach(var percent in new[]{21,31,26,22})
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,percent));
        for(int i=0;i<grid.RowCount;i++) grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.MinimumSize=new Size(680,0);
        Controls.Add(grid);
        AutoScrollMinSize=grid.MinimumSize;
        DpiChanged+=(_,_)=>BeginInvoke(()=>AutoScrollMinSize=grid.MinimumSize);
        Place(new Label{Text="Mario Party 4",Font=new Font("Segoe UI",18,FontStyle.Bold)},0,0,2);
        mode.Items.AddRange(new[]{"Héberger","Rejoindre","Local"});
        preset.Items.AddRange(new[]{"Classique","Chaos","Personnalisé"});
        var last=ModesConfig.Last(Folder);
        if(last.StartsWith("P"))custom=last;
        preset.SelectedIndex=last=="C"?0:last=="H"?1:2;
        Field("Règles",preset,13);
        Place(customize,13,2,2);
        customize.Click+=(_,_)=>ShowRules();
        preset.SelectedIndexChanged+=(_,_)=>LayoutState();
        code.TextChanged+=(_,_)=>{if(mode.SelectedIndex==1)LayoutState();};
        Place(mode,0,2,2);
        Field("Pseudo",name,1);
        Field("Joueurs sur ce PC",seats,1,2);
        Field("Partie",game,2,0,3);
        game.Items.AddRange(Mini.Online.Select(x=>x.Name).Prepend("Menus et plateaux · expérimental").ToArray());
        game.SelectedIndex=0;
        Field("Reprise",checkpoint,3,0,3);
        Place(summary,4,0,4);
        checkpoint.SelectedIndexChanged+=(_,_)=>LayoutState();
        game.SelectedIndexChanged+=(_,_)=>LayoutState();
        RefreshTurns();
        Field("PC au total",hosts,5);
        Field("Délai en images",delay,5,2);
        Field("IPv4 à partager",ip,6);
        ip.Text=Dns.GetHostAddresses(Dns.GetHostName()).FirstOrDefault(a=>a.AddressFamily==AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))?.ToString()??"127.0.0.1";
        Field("Port UDP",port,6,2);
        Place(nat,7);
        Place(relay,7,1);
        Place(endpoint,7,2,2);
        Place(new Label{Text="Invitation privée · valable 10 min"},8,0,2);
        Place(compact,8,2,2);
        code.Multiline=true;
        code.WordWrap=true;
        code.ScrollBars=ScrollBars.Vertical;
        code.Font=new Font("Consolas",10);
        code.Height=98;
        Place(code,9,0,3);
        Place(copy,9,3);
        launch.BackColor=Color.FromArgb(24,78,171);launch.ForeColor=Color.White;
        launch.FlatStyle=FlatStyle.Flat;
        Place(launch,10,0,3);Place(stop,10,3);
        log.Height=112;
        Place(log,11,0,4);
        Place(new Label{Text="Connexion directe par défaut. Ne publiez pas l’invitation."},12,0,4);
        grid.ResumeLayout(true);
        ResumeLayout(true);
        Load+=(_,_)=>{
            AutoScrollMinSize=grid.MinimumSize;
            var area=Screen.FromControl(this).WorkingArea;
            Size=new Size(Math.Min(Width,area.Width),Math.Min(790,area.Height));
            CenterToScreen();
        };

        mode.SelectedIndexChanged+=(_,_)=>{code.Clear();copy.Enabled=false;nat.Checked=false;LayoutState();};
        relay.CheckedChanged+=(_,_)=>{if(relay.Checked) nat.Checked=false;LayoutState();};
        nat.CheckedChanged+=(_,_)=>LayoutState();
        copy.Click+=(_,_)=>{try{Clipboard.SetText(code.Text);}catch(Exception){code.SelectAll();code.Focus();}};
        launch.Click+=async(_,_)=>await Launch();
        stop.Click+=(_,_)=>room?.Stop.Cancel();
        FormClosing+=(_,e)=>{if(room!=null){e.Cancel=true;room.Stop.Cancel();}};
        mode.SelectedIndex=2;
        log.Text="Choisissez vos règles puis lancez une partie locale ou un salon. Les réglages sont verrouillés pendant la partie.";
    }
    static bool CorrectDisc(string path)=>GameDisc.Region(path)!="";
    bool PrepareProfile(){
        string file=Path.Combine(AppContext.BaseDirectory,"Jeu","profile","config.json");
        var cfg=JsonNode.Parse(File.ReadAllText(file)).AsObject();
        var path=(string)cfg["backend.isoPath"];
        if(!CorrectDisc(path)){
            using var picker=new OpenFileDialog{Title="Sélectionner Mario Party 4 USA ou Europe Rev. 0",Filter="Image GameCube|*.iso;*.ciso"};
            if(picker.ShowDialog(this)!=DialogResult.OK) return false;
            if(!CorrectDisc(picker.FileName)) throw new InvalidDataException("Le disque doit être USA ou Europe Rev. 0 en ISO ou CISO.");
            cfg["backend.isoPath"]=picker.FileName;
            cfg["backend.isoVerification"]=0;
        }
        if(GameDisc.Region((string)cfg["backend.isoPath"])=="EUR")cfg["game.language"]=GameDisc.Language(cfg);
        cfg["backend.skipBootSequence"]=true;
        cfg["backend.skipPreLaunchUI"]=true;
        cfg["backend.wasPresetChosen"]=true;
        cfg["game.pauseOnFocusLost"]=false;
        File.WriteAllText(file+".new",cfg.ToJsonString());
        File.Move(file+".new",file,true);
        return true;
    }
    async Task Launch(){
        bool host=mode.SelectedIndex==0;
        if(mode.SelectedIndex==2){await Local();return;}
        if(!host && string.IsNullOrWhiteSpace(code.Text)){log.Text="Collez l’invitation de l’hôte.";return;}
        if(host && relay.Checked && string.IsNullOrWhiteSpace(endpoint.Text)){log.Text="Indiquez le relais configuré pour cet hôte.";return;}
        var rules=EffectiveRules;
        if(rules==null){log.Text="Invitation invalide ou ancienne version.";return;}
        if(!host && MessageBox.Show(this,ModesConfig.Describe(rules),"Rejoindre avec ces règles ?",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        try{if(!PrepareProfile())return;if(host)ModesConfig.Remember(Folder,rules);}catch(Exception ex){log.Text=ex.Message;return;}
        if(host) code.Clear();
        copy.Enabled=false;
        log.Clear();
        room=new Room{Rules=rules,
            Folder=Path.Combine(AppContext.BaseDirectory,"Jeu"),Nick=name.Text.Trim(),Address=ip.Text.Trim(),
            Game=Mini.Modes[game.SelectedIndex],Computers=(int)hosts.Value,Seats=(int)seats.Value,
            ResumeKey=host && game.SelectedIndex==0 && checkpoint.SelectedItem is Room.Turn saved?saved.Key:"",
            CompactTextures=compact.Checked,Upnp=host && nat.Checked,Relay=relay.Checked ? (host?endpoint.Text.Trim():"accept"):"",
            Port=(int)port.Value,Delay=(int)delay.Value,Invite=host?null:code.Text.Replace("\r","").Replace("\n","").Trim(),
            Share=v=>UpdateUi(()=>{code.Text=v;copy.Enabled=true;}),
            Status=t=>UpdateUi(()=>{if(log.TextLength>10000)log.Clear();log.AppendText(t+Environment.NewLine);})
        };
        LayoutState();
        try { await Task.Run(room.Run); }
        catch(OperationCanceledException){log.AppendText("Salon fermé ou délai dépassé.");}
        catch(Exception ex){log.AppendText("Session interrompue · "+ex.Message);}
        finally{room=null;RefreshTurns();copy.Enabled=false;if(host)code.Clear();LayoutState();}
    }
}