using System;
using System.IO;
using System.Linq;

sealed partial class Deck {
    // New Ultimate cards share records. Each saved board carries its own rules
    // in the last 160 bytes of its final 8 KiB sector. Legacy cards stay separate.
    string[] SharedBoards(){
        try{return ReadBoardTags().Distinct().ToArray();}
        catch(IOException){return Array.Empty<string>();}
        catch(UnauthorizedAccessException){return Array.Empty<string>();}
    }
    System.Collections.Generic.IEnumerable<string> ReadBoardTags(){
        var path=Path.Combine(profile,"MemoryCardA."+region+"-Ultimate.raw");
        if(!File.Exists(path))yield break;
        using var card=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
        if(card.Length>128L*1024*1024)yield break;
        byte[] tag=new byte[160];
        for(long end=8192;end<=card.Length;end+=8192){
            card.Position=end-tag.Length;
            if(card.Read(tag,0,tag.Length)!=tag.Length || !tag.AsSpan(0,8).SequenceEqual("PBSEED1:"u8))continue;
            int stop=Array.IndexOf(tag,(byte)0,8);
            if(stop<9 || stop>140 || tag[8]!='U')continue;
            string rules=System.Text.Encoding.ASCII.GetString(tag,8,stop-8);
            if(ModesConfig.Valid(rules))yield return rules;
        }
    }
    string CardTitle=>L("Local memory cards","Lokale Speicherkarten","Cartes mémoire locales","Tarjetas locales","Memory card locali");
    string CardHint=>L("Open a previous game card with its original rules and seed.","Vorhandene Karte mit ursprünglichen Regeln und Seed öffnen.","Ouvre une carte existante avec ses règles et sa graine d’origine.","Abre una tarjeta con sus reglas y semilla originales.","Apri una scheda con le regole e il seme originali.");
    System.Collections.Generic.IEnumerable<(string id,DateTime stamp)> CardList(){
        if(region=="" || !Directory.Exists(profile))yield break;
        string prefix="MemoryCardA."+region+"-";
        foreach(var id in SharedBoards())
            yield return (id,File.GetLastWriteTime(Path.Combine(profile,prefix+"Ultimate.raw")));
        foreach(var f in new DirectoryInfo(profile).EnumerateFiles(prefix+"*.raw")){
            string id=f.Name[prefix.Length..^4];
            if(id.Length>0 && (id[0] is 'U' or 'R') && ModesConfig.Valid(id))yield return (id,f.LastWriteTime);
        }
    }
    void LocalCards(){
        title=CardTitle;
        foreach(var id in SharedBoards())
            Add("Ultimate Chaos","#"+ModesConfig.MixSeed(id),CardHint,()=>Start(false,false,savedCard:id,sharedCard:true));
        foreach(var (id,stamp) in CardList().Where(x=>File.Exists(Path.Combine(profile,"MemoryCardA."+region+"-"+x.id+".raw"))).DistinctBy(x=>x.id).OrderByDescending(x=>x.stamp))
            Add(stamp.ToString("yyyy-MM-dd HH:mm"),"#"+ModesConfig.MixSeed(id),CardHint,()=>Start(false,false,savedCard:id));
        if(rows.Count==0)Add(T("Retour","Back"),"",CardHint,Back);
    }
    bool rollSeed,rollChaos;
    bool IsChaos=>mode[0] is 'H' or 'P' or 'X' or 'K';
    void MigrateUltimate(){
        var marker=Path.Combine(profile,"ultimate-defaults-v2.flag");
        if(File.Exists(marker))return;
        Directory.CreateDirectory(profile);
        var old=Path.Combine(profile,"mode.txt");
        void Backup(string path){
            if(File.Exists(path) && !File.Exists(path+".before-v2"))File.Copy(path,path+".before-v2");
        }
        if(mode[0] is 'R' or 'U'){
            Backup(old);
            mode=UltimateId(ModesConfig.MixSeed(mode));
            ModesConfig.Remember(folder,mode);
        }
        Backup(SeedFile);
        File.WriteAllText(SeedFile,"1");
        File.WriteAllText(marker,"2");
    }
    void ReadSeeds(){
        try{
            rollSeed=!File.Exists(SeedFile) || File.ReadAllText(SeedFile)=="1";
            rollChaos=File.Exists(ChaosSeedFile) && File.ReadAllText(ChaosSeedFile)=="1";
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    string ChaosSeedFile=>Path.Combine(profile,"chaos-reroll.flag");
    int presetSlot;
    string SeedFile=>Path.Combine(profile,"ultimate-reroll.flag");
    string PresetFile(string name)=>Path.Combine(profile,"Presets",name+".mp4rules");
    void WritePreset(string name){
        var path=PresetFile(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path+".tmp",mode+"\n"+((IsChaos?rollChaos:rollSeed)?"1":"0"));
        File.Move(path+".tmp",path,true);
    }
    void LoadPreset(string name){
        var path=PresetFile(name);
        if(File.Exists(path) && new FileInfo(path).Length<=160){
            var lines=File.ReadAllLines(path);
            if(lines.Length==2 && lines[1] is "0" or "1" && ModesConfig.Valid(lines[0]) && (IsChaos?BoardRules.FromId(lines[0]).Family==GameFamily.Chaos:lines[0][0]=='U')){
                UsePreset(lines[0]);
                SetSeedPolicy(lines[1]=="1");
                return;
            }
        }
        Error(L("Missing or invalid preset","Vorlage fehlt oder ist ungültig","Préréglage absent ou invalide","Ajuste ausente o inválido","Preimpostazione assente o non valida")+" · "+name);
    }
    void SetSeedPolicy(bool enabled){
        Directory.CreateDirectory(profile);
        File.WriteAllText(IsChaos?ChaosSeedFile:SeedFile,enabled?"1":"0");
        if(IsChaos)rollChaos=enabled;else rollSeed=enabled;
    }
    void UsePreset(string id){
        if(!ModesConfig.Valid(id))throw new InvalidDataException();
        if(id[0]!='U'){
            var rules=BoardRules.FromId(id);
            plusBits=rules.Interactions;every=rules.Interval;percent=rules.Chance;seed=rules.Seed??seed;
            chaosId=mode=id;editingCustom=false;return;
        }
        mixFlags=ModesConfig.MixFlags(id);
        mixSeed=ModesConfig.MixSeed(id);
        ultimateId=mode=id;
    }
    string NewPartyRules(string rules,bool fresh){
        if(!fresh || !ModesConfig.Valid(rules))return rules;
        if(rollChaos && BoardRules.FromId(rules).Family==GameFamily.Chaos){
            var r=BoardRules.FromId(rules);
            var id=ModesConfig.Plus(r.Interactions,r.Interval,r.Chance,((r.Seed??this.seed)+Random.Shared.Next(1,65536))%65536);
            return rules[0]=='K'?"K"+id[1..]+rules[14..]:id;
        }
        if(!rollSeed || rules[0]!='U')return rules;
        var seed=(ModesConfig.MixSeed(rules)+Random.Shared.Next(1,65536))%65536;
        return rules[..10]+seed.ToString("X4")+rules[14..];
    }
    string[] Templates()=>RuleTemplates(mixSeed,mode);
    static string[] RuleTemplates(int mixSeed,string mode){
        string u=UltimateId(mixSeed);
        u=u[..16]+mode[16..19]+u[19..];
        string Layout(string id,int interval,int cap,params int[] weights)=>id[..50]+"2"+interval.ToString("X2")+Weights(weights)+cap+id[68..];
        string legacy=LegacyUltimate(mixSeed);
        legacy=legacy[..16]+mode[16..19]+legacy[19..];
        string light=legacy[..8]+"32"+legacy[10..14]+"06"+legacy[16..];
        return new[]{Layout(light,0,2,45,20,5,15,5,5,5),u,Layout(legacy,1,0,5,10,30,15,15,20,5),Layout(legacy,0,0,0,0,80,20,0,0,0)};
    }
    void Presets(){
        var templates=Templates();
        var labels=new[]{L("Balanced","Ausgewogen","Équilibré","Equilibrado","Equilibrato"),"Ultimate Chaos",L("Apocalypse","Apokalypse","Apocalypse","Apocalipsis","Apocalisse"),"Bowser Hell",T("Personnalisé","Custom")};
        int selectedIndex=Array.IndexOf(templates,mode);
        string hint=L("Bowser Hell targets 80% Bowser and 20% Mushroom on eligible spaces.","Bowser Hell verteilt 80 % Bowser und 20 % Pilze auf geeignete Felder.","Bowser Hell vise 80 % de Bowser et 20 % de Champignon sur les cases admissibles.","Bowser Hell usa 80 % Bowser y 20 % champiñones en casillas aptas.","Bowser Hell usa 80% Bowser e 20% funghi sulle caselle valide.");
        SelectList(L("Preset","Vorlage","Préréglage","Preajuste","Preimpostazione"),labels,selectedIndex<0?4:selectedIndex,n=>{if(n<4)UsePreset(templates[n]);},hint,describe:n=>n switch{
            0=>L("50% event chance and more blue spaces.","50 % Ereignischance und mehr blaue Felder.","50 % de chance par interaction et davantage de cases bleues.","50 % por evento y más casillas azules.","50% per evento e più caselle blu."),
            1=>L("All events, seven equally weighted spaces, random prices and rewards.","Alle Ereignisse, sieben gleiche Gewichte, zufällige Preise und Gewinne.","Toutes les interactions, sept cases de même poids, prix et gains aléatoires.","Todos los eventos, siete pesos iguales y precios y premios aleatorios.","Tutti gli eventi, sette pesi uguali, prezzi e premi casuali."),
            2=>L("Redistribute every turn with 30% Bowser and 20% Fortune.","Jede Runde neu, 30 % Bowser und 20 % Glück.","Redistribue à chaque tour avec 30 % de Bowser et 20 % de Fortune.","Redistribuye cada turno con 30 % Bowser y 20 % Fortuna.","Ridistribuisci ogni turno con 30% Bowser e 20% Fortuna."),
            3=>hint,_=>RuleHelp("U")
        });
        PresetFiles();
        Add(L("Reset","Zurücksetzen","Réinitialiser","Restablecer","Ripristina"),"Ultimate Chaos",RuleHelp("U"),()=>{UsePreset(UltimateId(mixSeed));quickPace=0;SetSeedPolicy(true);});
    }
    void PresetFiles(){
        SwitchList(L("New seed per game","Neuer Seed pro Spiel","Nouvelle graine par partie","Nueva semilla por partida","Nuovo seme a partita"),IsChaos?rollChaos:rollSeed,SetSeedPolicy,L("Resuming keeps the saved seed.","Fortsetzen behält den Seed.","Une reprise conserve la graine sauvegardée.","Al reanudar se conserva la semilla.","La ripresa conserva il seme."));
        SelectList(L("Save slot","Speicherplatz","Emplacement","Ranura","Slot"),new[]{"1","2","3","4","5"},presetSlot,n=>presetSlot=n,Tip("slot"));
        string slot=(IsChaos?"Chaos":"")+"Slot"+(presetSlot+1);
        void ActionRow(string label,string name,bool write){
            Add(label,name,"Jeu/profile/Presets/"+name+".mp4rules",()=>{
                if(write){WritePreset(name);Error("✓ "+name+".mp4rules");}
                else LoadPreset(name);
            });
        }
        ActionRow(L("Save","Speichern","Enregistrer","Guardar","Salva"),slot,true);
        ActionRow(L("Load","Laden","Charger","Cargar","Carica"),slot,false);
        ActionRow(L("Export","Exportieren","Exporter","Exportar","Esporta"),"Share",true);
        ActionRow(L("Import","Importieren","Importer","Importar","Importa"),"Share",false);
    }
}
