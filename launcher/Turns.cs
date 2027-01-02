using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Text;

sealed partial class Room {
    public string ResumeKey="";
    byte[] initial=Array.Empty<byte>();
    int elapsedFrames,restoredFrame;
    readonly string runId=DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..6];
    public static readonly string[] Boards={"Toad","Goomba","Maskass","Boo","Koopa","Bowser"};
    public sealed record Turn(string Key,string Label,byte[] Bytes,string Rules,DateTime Date,int Slot,int Duration,string Engine,bool Backup,string Preview=""){
        public int Board=>(int)Word(Bytes,4);
        public int Number=>(int)Word(Bytes,8);
        public int Limit=>(int)Word(Bytes,12);
        public int Players=>(int)Word(Bytes,16);
        public override string ToString()=>Label+" · "+Key.Split('-')[1][..6];
        public int Character(int i)=>(Bytes[253+48*i]>>1)&15;
        public int Stars(int i)=>BitConverter.ToInt16(Bytes,294+48*i);
        public int Coins(int i)=>BitConverter.ToInt16(Bytes,280+48*i);
        public string Scores()=>string.Join("    ",Enumerable.Range(0,4).Select(i=>$"J{i+1}  {Stars(i)} ★  {Coins(i)} pièces"));
    }
    static string Key(byte[] state)=>Convert.ToHexString(SHA256.HashData(state));
    // Mirror OnlineLoadTurn, including the duplicate fields in SystemState.
    const int TurnV2=444, TurnV3=480;
    static bool ValidLayout(byte[] s){
        if(s.Length==TurnV2)return Word(s,0)==2;
        if(s.Length!=TurnV3 || Word(s,0)!=3)return false;
        for(int i=TurnV2;i<476;i+=2){
            int id=BitConverter.ToUInt16(s,i);
            if(id!=0 && (id<401 || id>464))return false;
        }
        return s[476]<8 && s[477]<3 && s[478]<3 && s[479]<2;
    }
    static bool Valid(byte[] s) => ValidLayout(s) && Word(s,4)<6 &&
        Word(s,8)>0 && Word(s,8)<=Word(s,12) && Word(s,12)<=50 && Word(s,16)>=2 && Word(s,16)<=4 &&
        (s[32]&128)!=0 && s[36]==Word(s,8) && s[37]==Word(s,12) && (s[40]&31)==Word(s,4) && s[42]==0 &&
        Enumerable.Range(0,4).All(i=>(s[253+48*i]&16)==0 && s[256+48*i]<4);

    // These local builds share the native v2 checkpoint layout. Only migrate forward.
    const string Win7="7371B62775D56E8AA4F18338B65CDC7CA413F97BF76F64454B53476E9ECA9666";
    const string Win8="4417DA2FC26C26D119E0574A304D386449909927F9DAEB9BBB072C6167435DFE";
    const string Win9="113B1F79E813A37340B74E1C0D4615D197A271728EF3F591FCECAEC94E59A164";
    const string WinRandom="314A0198F083F4DADDC43BA58BC88A438330A218F2CC38982220743C9526C99D";
    const string WinSeries="7AFB014E60B619A819C7E38AF5FA16BB36278F6F2A058B996F1891183EAD50D6";
    const string WinQuick="47A5C6A37A3FE2A47127B60681FFFECB059D82C8358F77DDC9723E56F5A0F41B";
    const string WinPacks="207D496B9B3564DF6D2936B1E29DBA04C73647B0879C293D47BD7F26D2500B5E";
    const string WinEurope="06E3EA33480FE9DB76B6023652D665453EB3A5166BA4D2295E163CA60C22EA1A";
    const string WinStats="EB1E46EEA0E2B4FC68D7A1C4BD365162302F4D9787ECCD0129429048D0F31BF9";
    const string PalEurope="60D9EBA9EC76FA244238C3DAC8E178A811A429B29C2104F1CE9B89F4A383DB2D";
    const string PalStats="03CAF6FDF54921F2859EB67774B3B2F67A83B046EC8E9CD40ACE745CBEF41ABA";
    const string WinResults="BCD3D8C6A0F5E6EE4911E70D1606781941E902CC68475E4A042DCA1AFF224CC3";
    const string PalResults="50925AC1EC0EFAAC1EA24A56F32BABD3CF54844F568826F43C7D5A3251411D12";
    const string WinBowser="B51424E4C3D4206E5C7B4B011A7EB896D987505B5A43A25BB13CD98AF9AE3A66";
    const string PalBowser="990BAF370B5CEA70FD11CC1EC0DF85B3E20529F9EDEDCB5A6F2D2DE9862663DF";
    const string WinPiano="4215AD31355A0CF2848779FCD0830BE1F0D480B1381E1C27BA13F98AE1955DCF";
    const string PalPiano="4B4A704E7D87D4FB11EEC3BBC38CC710FCCE2B4C631AD107E072878D78138FC9";
    const string WinWide="3C1E68BD46C0330BF2AECB9B86467AFB3727D887ECE9302E79613088FF5F90CE";
    const string PalWide="AE722D090887EEFA04E98331C009B3C4974D51587748E40E6550E4E0745DA50E";
    const string WinPanels="5B314A5F6C1C1EBAF7E080524561E94D120E0F6C1F4E49FA6E788A7F0A5B327D";
    const string PalPanels="4B43C6F2ECA1841E3974BD4626EC2517C25874BF8FCD9C1A4580D55F66540BE1";
    const string WinQuality="BABB1EFE9DD66DE94DB82EF3EDF086A13F0F5D6FB8E98B5D4D0C710838F78FDC";
    const string PalQuality="4555693DCB0175C8A03A2275C5A579DFD5B55C805319F05A558AFDD748E9F81B";
    const string WinTitles="8C2A885A7CFF6508DEB939E72F8D5E8F99B6B5A828C56B861AAD87F2E33F01C9";
    const string PalTitles="61A3BC9B06360908A65676199960B5EAD10E169285D1F9EA5D8B09CAE2E37902";
    const string WinUltra="CFE45D3453BD20EB5229C60B8B291BEECFBA39016239DBE45F883FC3071BC7E0";
    const string PalUltra="F81806CFA1C6E5F52462F2C09D6A2E52F95587EB83C876947DAE4A75EB6BA1E3";
    const string WinEdges="52C78F7D339B6A082E1C6C93A95986C4A0B89D98E3F0EA41E200B027FE380E61";
    const string PalEdges="199F2B1570A90D8F5906C9FF07A7CFFC6E4FFE21C7C985932665E23EF58FF1DB";
    const string WinLimits="750040CBDBFC5265F0972A5C224D83F448589AD852F947CC7A799B1A1A782ED6";
    const string PalLimits="64B69F5A43F0BF050750338E8DF71D9DCFF72F129EC90D10D352442B8D4E2CCC";
    const string WinLobby="28DCF404602A31455F8A5B46EC2FDFFC05AA0719B6E55BDBAFA1F439078172D1";
    const string PalLobby="6D3BEDD83CBE5EB2525F9CE94A4DD5D616418EE5FAEBDE8E2FF77F855C75B497";
    const string WinUltimate="74D3CF591FD2BDDD78556CE491907D1696D3BDCB639C3197AEBA158C4008E94C";
    const string PalUltimate="A06AF24D15E8794CC70EAF6109D812BB42D57BA566957274BF1F4E75960D9137";
    const string WinEconomy="5D1C503FD81A35B49D9BCAB306DEFEB44F76930B79D9121990DCC9BF464E56C5";
    const string PalEconomy="CADFB5D8AB64D16C9B11478CD3FC0F5B29DF04D52922E00989384959A9CFA006";
    const string WinAdvanced="CEC759042CF87DFA99976137251551E2504A83706182517EF241FD8D0CA5758F";
    const string PalAdvanced="0BE9D132FC8555FD4F8E320BA14E2CC1A30DA247B919126FB10A6D3A2E7A5005";
    const string WinPrefs="0A7C5AEB9E7546FF13BD7E7765B98AF78381DA3E4A90ECDBB151AB4AC4E87DE3";
    const string PalPrefs="F516B64E91FDC6D83B8753A35807DD223F18F1C9B23D7316469BCA15C5132F81";
    // v0.1.2 and local presentation updates share the v2 turn format.
    const string WinPublic012="A3E0605093A661D57C21F1F3E13ACA8E869AC2A99582694B071C252052D734AF";
    const string PalPublic012="19FEF582A40A1F5CC289A8156E7B0D26D6286B7A5A75180D409A7D61391AEE56";
    const string WinWideTitle="4C78E6DD8A302A3FB26A885C1FEEA6B0B6899B9609E2B4B5D33B082D897FB1EA";
    const string PalWideTitle="87C9AEA4BBAE84BE36A4BA83D9C63103991AC3A1AC7DD220BADD7DD9ECFF059A";
    const string WinWideSelect="3DED725987B9894DDB211E3D0F2EF5D0D8F498C0B600709D6D612CE1CE191D6A";
    const string PalWideSelect="D0A7F4248A5F33C35D31DB54F4EA09EF73096378CCAE7CC6338AD26F18680D89";
    const string WinWideHub="49C4FDF85062BB74222B961EF2DFB53D0A18A82E813B005FAC9A6A5AB6E00419";
    const string PalWideHub="6984A321DD544DA2D20C3D5726E1FC201A54A7780C20E6DC51D4BACAA5A90FF3";
    const string WinWideMovies="59CA7B6B04E685408F6BD218AD9AEFE3BAF44B211449CBA2B38EA145E8E1A495";
    const string PalWideMovies="346E66F9C21C214A60B640FBCA477B6528FB157EB457EC79F884A24E7F83EE12";
    const string WinWideStory="26695A4A35B12418C5C13A0C3B96576345185E892D679980DDD4700E1447C862";
    const string PalWideStory="DD4282F57B05354B31A08273413EB1A2CA9510714526E7AD5A43C8711565956A";
    const string WinResumeHistory="92937380C7D24312D1FEDACA8AB50BA1AB07B48F2083CE2CFBB1C9DE64FD0B34";
    const string PalResumeHistory="D0092E011208BECCC83E1D530B3E1F565CED768FE0BEB4FFD0FAD0E69E5A78E2";
    const string WinCaptions="67E905D6F86F2765F12299CC15E73F3A11851AEC0B0D2827B2498F450761FB04";
    const string PalCaptions="DB84F39D90CCA832F37A682531D30C075764773D53A61B248EE18CC1C7D8C3BC";
    const string WinPublic020="B2FE74BDCA11CA26388F95D3246923537F4D728124D47E5D56144DE0BD9A1481";
    const string PalPublic020="CADDD9D0A0793F29E66FAA09F1191D99EAF1B52C69B8EC8242A65BEC443F76A2";
    const string WinReturn="95DC6122800613E3C6A012BC9E31304D2F3FD101393B189E060D1C27AF011931";
    const string PalReturn="68B65588773DE593507741A4DB5647A9FC350E39FB8DF009C219D0982DC8215D";
    const string WinPublic014="A4C885C83247CD26F3787DCDA6E25D9E0A0868F7F416922A7408DC0F3EEC4715";
    const string PalPublic014="3A630424C70B966E83B2598FC9A21A6EDB1CB7B4DAB34853692996F901195DB2";
    const string WinProgress="A80E2C8332C18C43F762E952530AA1B53755E0E001CDAA9170AFEED350DD1F55";
    const string PalProgress="3A5818D141CD3A9C1E1F2C087364751178852F3F565DB0A94CF0FA7376BD1B60";
    const string WinPublic013="CFCEAB2893FDBF13980C5779A3B227F540D9A4AC2DAF655D2844A52F469C56AE";
    const string PalPublic013="0B52D67101B0E5CE47F001C624A1DB986873172D10155F968A780DA7411692E4";
    static readonly string[] EuropeRevisions={PalEurope,PalStats,PalResults,PalBowser,PalPiano,PalWide,PalPanels,PalQuality,PalTitles,PalUltra,PalEdges,PalLimits,PalLobby,PalUltimate,PalEconomy,PalAdvanced,PalPrefs,PalPublic012,PalWideTitle,PalWideSelect,PalWideHub,PalWideMovies,PalWideStory,PalResumeHistory,PalCaptions,PalPublic013,PalProgress,PalPublic014,PalPublic020,PalReturn};
    static readonly string[] WindowsRevisions={Win7,Win8,Win9,WinRandom,WinSeries,WinQuick,WinPacks,WinEurope,WinStats,WinResults,WinBowser,WinPiano,WinWide,WinPanels,WinQuality,WinTitles,WinUltra,WinEdges,WinLimits,WinLobby,WinUltimate,WinEconomy,WinAdvanced,WinPrefs,WinPublic012,WinWideTitle,WinWideSelect,WinWideHub,WinWideMovies,WinWideStory,WinResumeHistory,WinCaptions,WinPublic013,WinProgress,WinPublic014,WinPublic020,WinReturn};
    static bool CanRead(string current,string source,string simulation){
        bool Upgrade(string[] versions){
            int prior=Array.IndexOf(versions,source);
            return prior>=0 && Array.IndexOf(versions,current)>prior;
        }
        return Compatible(current,source,simulation) ||
            (simulation==Simulation && (Upgrade(WindowsRevisions) || Upgrade(EuropeRevisions)));
    }
    static bool MatchesLimit(byte[] state,string rules)=>BoardRules.FromId(rules).Turns is not int limit || Word(state,12)==limit;
    static string Bank(string rules)=> rules switch {
        "C"=>"Tours","H"=>"Tours-Chaos1",_=>"Tours-Perso"
    };
    public static IEnumerable<Turn> Turns(string root){
        string engine=null;
        bool pal=GameDisc.PalLanguage(root)>=0;
        foreach(var mode in new[]{"C","H","P"}){
            string path=Path.Combine(root,"profile",Bank(mode));
            if(!Directory.Exists(path))continue;
            string[] names;
            try{
                names=Directory.GetFiles(path,"*.mp4turn*")
                    .Where(x=>x.EndsWith(".mp4turn") || x.EndsWith(".mp4turn.bak"))
                    .Select(x=>x.EndsWith(".bak")?x[..^4]:x).Distinct().ToArray();
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){continue;}
            foreach(var name in names){
                var t=Decode(name,mode)??Decode(name+".bak",mode);
                if(t==null)continue;
                if(pal && t.Engine=="")continue;
                if(t.Engine!="" && !CanRead(engine??=EngineBuild(root,OperatingSystem.IsLinux()),t.Engine,Simulation))continue;
                string run=Path.GetFileName(name).Split("-P")[0];
                if(run.Length==22 && run.All(ch=>"0123456789abcdef-".Contains(ch)))
                    t=t with {Preview=Path.Combine(root,"profile","Previews",$"{run}-{t.Number}.rgb565")};
                yield return t;
            }
        }
    }
    // Historical files use SHA256 + native v2 (plus seven custom-rule bytes for P).
    // New files append a fixed trailer before calculating the digest over the whole payload.
    static readonly byte[] contract=SHA256.HashData(Encoding.ASCII.GetBytes(Simulation));
    static byte[] Encode(byte[] state,string rules,string engine,int slot,DateTime date,int frames){
        if(!Valid(state) || !ModesConfig.Valid(rules) || !MatchesLimit(state,rules) || engine?.Length!=64 || slot<1 || slot>3 || frames<0)
            throw new InvalidDataException("Tour incompatible.");
        using var buffer=new MemoryStream();
        using var writer=new BinaryWriter(buffer);
        writer.Write(state);
        writer.Write("MP4S"u8);
        writer.Write(contract);
        writer.Write(Convert.FromHexString(engine));
        writer.Write(Encoding.ASCII.GetBytes(rules.PadRight(7)));
        writer.Write((byte)slot);
        writer.Write(date.ToUniversalTime().Ticks);
        writer.Write(frames);
        byte[] body=buffer.ToArray();
        return SHA256.HashData(body).Concat(body).ToArray();
    }
    static Turn Decode(string path,string mode){
        try{
            using var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            static bool Modern(long length)=>length is 564 or 571 || length==557+ModesConfig.ExtendedLength ||
                length==557+ModesConfig.EconomyLength || length==557+ModesConfig.AdvancedLength;
            if(f.Length is not (476 or 483) && !Modern(f.Length) && !Modern(f.Length-(TurnV3-TurnV2)))return null;
            byte[] data=new byte[(int)f.Length];
            f.ReadExactly(data);
            if(!SHA256.HashData(data.AsSpan(32)).AsSpan().SequenceEqual(data.AsSpan(0,32)))return null;
            int extra=Word(data,32)==3 ? TurnV3-TurnV2 : 0;
            if(data.Length>=564 && !Modern(data.Length-extra))return null;
            byte[] body=data[32..(476+extra)];
            if(!Valid(body))return null;
            string rules=mode,engine="";
            int slot=0,frames=0;
            DateTime date=File.GetLastWriteTime(path);
            if(data.Length>=564){
                int start=544+extra;
                if(!data.AsSpan(476+extra,4).SequenceEqual("MP4S"u8) || !data.AsSpan(480+extra,32).SequenceEqual(contract))return null;
                engine=Convert.ToHexString(data,512+extra,32);
                int end=data.Length-13;
                rules=Encoding.ASCII.GetString(data,start,end-start).TrimEnd(' ');
                if(end>start+14 && rules.Length!=end-start)return null;
                if((end==start+14)!=rules.StartsWith('X') || (end>start+14)!=ModesConfig.Extended(rules))return null;
                slot=data[end];
                long ticks=BitConverter.ToInt64(data,end+1);
                frames=BitConverter.ToInt32(data,end+9);
                if(slot<1 || slot>3 || ticks<0 || ticks>DateTime.MaxValue.Ticks || frames<0)return null;
                date=new DateTime(ticks,DateTimeKind.Utc).ToLocalTime();
            }else if(data.Length==483){
                rules=Encoding.ASCII.GetString(data,476,7);
                if(!rules.StartsWith('P'))return null;
            }else if(mode is not ("C" or "H"))return null;
            if(!ModesConfig.Valid(rules) || !MatchesLimit(body,rules) || (mode!=null && Bank(mode)!=Bank(rules)))return null;
            string label=$"{ModesConfig.Title(rules)} · {date:dd/MM HH:mm}  ·  {Boards[Word(body,4)]}  ·  Tour {Word(body,8)}/{Word(body,12)}  ·  {Word(body,16)} J";
            return new(rules+"-"+Key(body),label,body,rules,date,slot,frames,engine,path.EndsWith(".bak"));
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){return null;}
    }
    static void WriteNew(string path,byte[] bytes){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        bool created=false;
        try{
            using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                created=true;
                file.Write(bytes);file.Flush(true);
            }
            File.Move(tmp,path);
        }finally{if(created && File.Exists(tmp))File.Delete(tmp);}
    }
    static bool Store(string path,byte[] bytes){
        WriteNew(path,bytes);
        try{WriteNew(path+".bak",bytes);return true;}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){return false;}
    }
    internal static string Export(string root,Turn t){
        string engine=EngineBuild(root,OperatingSystem.IsLinux());
        if(t.Engine==""?GameDisc.PalLanguage(root)>=0:!CanRead(engine,t.Engine,Simulation))throw new InvalidDataException("Moteur incompatible.");
        var path=Path.Combine(root,"profile","Exports",$"{Boards[t.Board]}-T{t.Number:D2}-{Guid.NewGuid():N}.mp4turn");
        WriteNew(path,Encode(t.Bytes,t.Rules,engine,Math.Max(t.Slot,1),t.Date,t.Duration));
        return path;
    }
    internal static Turn Import(string root,string path,int slot){
        // Bare legacy files do not distinguish Classic and Chaos outside their original bank.
        var t=Decode(path,null)??throw new InvalidDataException("Fichier invalide ou ancien. Exportez depuis le lanceur d’origine.");
        var engine=EngineBuild(root,OperatingSystem.IsLinux());
        if(t.Engine==""?GameDisc.PalLanguage(root)>=0:!CanRead(engine,t.Engine,Simulation))throw new InvalidDataException("Moteur incompatible.");
        if(Turns(root).Any(x=>x.Key==t.Key && x.Slot==slot))throw new InvalidDataException("Tour déjà présent dans cet emplacement.");
        string dest=Path.Combine(root,"profile",Bank(t.Rules),$"import-{Guid.NewGuid():N}.mp4turn");
        if(!Store(dest,Encode(t.Bytes,t.Rules,engine,slot,t.Date,t.Duration)))throw new IOException("Tour importé, copie de secours indisponible.");
        return t with {Slot=slot,Engine=engine};
    }
    internal static readonly int[] Intervals={1,2,5};
    internal static (int slot,int interval) Policy(string root){
        try{
            var b=File.ReadAllBytes(Path.Combine(root,"profile","autosave.bin"));
            if(b.Length==2 && b[0]>=1 && b[0]<=3 && Intervals.Contains((int)b[1]))return (b[0],b[1]);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        return (1,1);
    }
    internal static void SetPolicy(string root,int slot,int interval){
        if(slot<1 || slot>3 || !Intervals.Contains(interval))throw new ArgumentException();
        string path=Path.Combine(root,"profile","autosave.bin"),tmp=path+"."+Guid.NewGuid().ToString("N");
        WriteNew(tmp,new byte[]{(byte)slot,(byte)interval});
        try{File.Move(tmp,path,true);}
        finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    void LoadCheckpoint(){
        if(ResumeKey=="") return;
        var checkpoint=Turns(Folder).FirstOrDefault(t=>t.Key==ResumeKey);
        if(Game!=0 || checkpoint==null || checkpoint.Rules!=Rules) throw new InvalidDataException("Sauvegarde manquante ou endommagée sur ce PC.");
        if(checkpoint.Players!=total) throw new InvalidDataException("Reprenez avec le même nombre de joueurs.");
        initial=checkpoint.Bytes;
        elapsedFrames=checkpoint.Duration;
        Status(T("Reprise · ","Resume · ")+TurnLabel(checkpoint));
    }
    sealed record CheckedTurn(byte[] State,int Duration);
    volatile CheckedTurn latest;
    internal void SaveAndLeave(){
        var saved=latest;
        if(saved==null)throw new InvalidOperationException("Pas encore de tour confirmé.");
        int number=(int)Word(saved.State,8);
        if(LastSaved<number){
            string path=Path.Combine(Folder,"profile",Bank(Rules),$"manual-{Guid.NewGuid():N}.mp4turn");
            Store(path,Encode(saved.State,Rules,build,Policy(Folder).slot,DateTime.Now,saved.Duration));
            RememberSeats(Rules+"-"+Key(saved.State));
            LastSaved=number;
        }
        Stop.Cancel();
    }
    // A disconnected PC may also own ports configured as permanent CPUs.
    // The engine clears temporary flags when saving or handing back control.
    static byte TemporaryCpu(byte requested,byte[] state){
        if(requested==0 || state==null)return 0;
        int humans=0;
        for(int i=0;i<4;i++)
            if((state[253+48*i]&32)==0)humans|=1<<state[256+48*i];
        return (byte)(requested&humans);
    }
    void Commit(byte[] state){
        if(!Valid(state) || !MatchesLimit(state,Rules) || Word(state,16)!=total) throw new InvalidDataException("État du plateau invalide");
        int turn=(int)Word(state,8);
        if(initial.Length>0 && Word(initial,8)==turn) {
            if(!state.AsSpan().SequenceEqual(initial)) throw new InvalidDataException("Le tour restauré ne correspond pas à la sauvegarde.");
            Tracking?.Checkpoint(Rules+"-"+Key(state),true);
            latest=new(state,elapsedFrames);
            LastSaved=LastTurn=turn;restoredFrame=Frames;
            Status(string.Format(T("Tour {0} restauré et vérifié","Turn {0} restored and verified"),turn));
            return;
        }
        int duration=(int)Math.Min(int.MaxValue,(long)elapsedFrames+Frames-restoredFrame);
        Tracking?.Checkpoint(Rules+"-"+Key(state),false);
        latest=new(state,duration);
        LastTurn=turn;
        var (slot,interval)=Policy(Folder);
        if(turn!=1 && turn!=Word(state,12) && turn%interval!=0)return;
        try {
            var target=Path.Combine(Folder,"profile",Bank(Rules),$"{runId}-P{Word(state,4)+1}-T{turn:D2}.mp4turn");
            bool backup=Store(target,Encode(state,Rules,build,slot,DateTime.Now,duration));
            LastSaved=turn;
            RememberSeats(Rules+"-"+Key(state));
            Status(string.Format(T("Tour {0}/{1} sauvegardé · {2}","Turn {0}/{1} saved · {2}"),turn,Word(state,12),Key(state)[..10])+(backup?"":T(" · secours indisponible"," · backup unavailable")));
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
            Status(string.Format(T("Tour {0} non enregistré · {1}","Turn {0} not saved · {1}"),turn,ex.Message));
        }
    }
}
