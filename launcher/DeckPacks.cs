using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;

sealed partial class Deck {
    sealed class Pack {
        public string Name {get;set;}
        public string[] Requires {get;set;}=Array.Empty<string>();
        public string[] Conflicts {get;set;}=Array.Empty<string>();
        public string Accent {get;set;}
        public string Panel {get;set;}
        public string Rules {get;set;}
        public Dictionary<string,string> Text {get;set;}=new();
    }
    readonly Dictionary<string,Pack> catalog=new();
    readonly List<string>[] slots={new(),new(),new(),new()};
    int slot;
    int? packAccent,packPanel;
    string packNotice="";
    string PackFile=>Path.Combine(profile,"packs.json");
    string ModsRoot=>Path.Combine(folder,"Mods");
    static bool IdOk(string s)=>s!=null && Regex.IsMatch(s,@"\A[a-z0-9_-]{1,40}\z");
    static int? ColorCode(string s)=>s==null?null:Regex.IsMatch(s,@"\A#[0-9a-fA-F]{6}\z")?
        Convert.ToInt32(s[1..],16):throw new InvalidDataException("Couleur #RRGGBB");
    static string EncodeLine(string value){
        if(string.IsNullOrWhiteSpace(value) || value.Length>2000)throw new InvalidDataException("Texte invalide");
        var bytes=new StringBuilder();
        foreach(char c in value.Replace("œ","oe").Replace("Œ","OE").Normalize(NormalizationForm.FormD)){
            if(char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.NonSpacingMark)continue;
            bytes.Append(c switch{
                ' '=>'\x10','.'=>'\x85',','=>'\x82','!'=>'\xc2','?'=>'\xc3','-'=>'=','’' or '\''=>'\\',
                '|' or >= '0' and <= '9' or >= 'A' and <= 'Z' or >= 'a' and <= 'z'=>c,
                _=>throw new InvalidDataException("Caractère non pris en charge / Unsupported character "+c)
            });
        }
        return bytes.ToString();
    }
    void LoadPacks(){
        catalog.Clear();packNotice="";slot=0;packAccent=packPanel=null;
        foreach(var list in slots)list.Clear();
        try{
            if(Directory.Exists(ModsRoot))
            foreach(var dir in Directory.EnumerateDirectories(ModsRoot).OrderBy(x=>x,StringComparer.Ordinal)){
                var id=Path.GetFileName(dir);
                if(!IdOk(id) || catalog.Count>=32)continue;
                var file=new FileInfo(Path.Combine(dir,"pack.json"));
                if(!file.Exists || file.Length>2000000)continue;
                try{
                    var p=JsonSerializer.Deserialize<Pack>(File.ReadAllText(file.FullName),
                        new JsonSerializerOptions{UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow});
                    if(p==null || string.IsNullOrWhiteSpace(p.Name) || p.Name.Length>48 ||
                       p.Requires==null || p.Conflicts==null || !p.Requires.Concat(p.Conflicts).All(IdOk) ||
                       p.Text==null || p.Text.Count>4096 || (p.Rules!=null && !ModesConfig.Valid(p.Rules)))throw new InvalidDataException();
                    ColorCode(p.Panel);ColorCode(p.Accent);
                    foreach(var (key,value) in p.Text){
                        if(!Regex.IsMatch(key,@"\A[0-9a-f]{8}:[0-9a-f]{8}\z"))throw new InvalidDataException();
                        EncodeLine(value);
                    }
                    catalog.Add(id,p);
                }catch(Exception e) when(e is JsonException or InvalidDataException or ArgumentException){
                    packNotice=T("Pack invalide · ","Invalid pack · ")+id;
                }
            }
            var saved=Read(PackFile);
            for(int i=1;i<=3;i++){
                var keys=saved[i.ToString()]?.Deserialize<string[]>()??Array.Empty<string>();
                if(keys.Length>32 || !keys.All(IdOk))throw new InvalidDataException();
                // Retired bundled translation. Keep any user-supplied pack with this ID.
                slots[i].AddRange(keys.Where(id=>id!="fr" || catalog.ContainsKey(id)));
            }
            slot=(int?)saved["active"]??0;
            if(slot<0 || slot>3)throw new InvalidDataException();
            ValidateList(slots[slot]);Palette();
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or InvalidOperationException or FormatException){
            slot=0;packNotice=T("Profil désactivé · ","Profile disabled · ")+e.Message;
        }
    }
    void ValidateList(List<string> keys){
        var seen=new HashSet<string>();
        string rule=null;
        foreach(string id in keys){
            if(!catalog.TryGetValue(id,out var p))throw new InvalidDataException(T("Pack absent · ","Missing pack · ")+id);
            foreach(string dep in p.Requires)if(!seen.Contains(dep))throw new InvalidDataException(id+T(" nécessite d’abord "," requires ")+dep);
            foreach(string conflict in p.Conflicts)if(keys.Contains(conflict))throw new InvalidDataException(id+" × "+conflict);
            if(!seen.Add(id))throw new InvalidDataException(id);
            if(p.Rules!=null && rule!=null && rule!=p.Rules)throw new InvalidDataException(T("Règles incompatibles","Conflicting rules"));
            rule=p.Rules??rule;
        }
    }
    void Palette(){
        packAccent=packPanel=null;
        foreach(var id in slots[slot]){
            packAccent=ColorCode(catalog[id].Accent)??packAccent;
            packPanel=ColorCode(catalog[id].Panel)??packPanel;
        }
    }
    void SetPacks(int next,List<string> keys){
        try{
            ValidateList(keys);
            var saved=new JsonObject{["active"]=next};
            for(int i=1;i<=3;i++)saved[i.ToString()]=JsonSerializer.SerializeToNode(next==i?keys:slots[i]);
            Write(PackFile,saved);
            slot=next;slots[next]=keys;Palette();message=T("Profil enregistré","Profile saved");
        }catch(InvalidDataException e){Error(e.Message);}
    }
    void Packs(){
        title="Mods";
        SelectList(T("Profil","Profile"),new[]{T("Original","Original"),"1","2","3"},slot,next=>{
            try{ValidateList(slots[next]);SetPacks(next,slots[next]);}
            catch(InvalidDataException e){Ask(e.Message+T(" · Réinitialiser ce profil ?"," · Reset profile?"),()=>SetPacks(next,new()));}
            index=0;
        },T("Original désactive tout. Choisissez un profil de 1 à 3.","Original disables all packs. Choose profile 1 to 3."));
        Add(T("Actualiser","Refresh"),catalog.Count.ToString(),packNotice!=""?packNotice:T("Jeu/Mods. Les textes en ligne viennent du disque.","Jeu/Mods folder. Online text comes from the disc."),LoadPacks);
        if(slot==0)return;
        var list=slots[slot];
        Add(T("Vider le profil","Clear profile"),"",T("Les fichiers sont conservés.","Keeps installed files."),()=>Ask(T("Vider ce profil ?","Clear this profile?"),()=>SetPacks(slot,new())));
        foreach(var id in catalog.Keys){
            int pos=list.IndexOf(id);
            var p=catalog[id];
            string info=T("Valider pour activer. Gauche et droite changent l’ordre.","Confirm to toggle. Left and right reorder.");
            if(p.Rules!=null)info+=" "+RulesTitle(p.Rules);
            if(p.Text.Count>0)info+=European?T(" Textes du disque prioritaires."," Disc text takes priority."):" "+p.Text.Count+T(" textes locaux."," local texts.");
            var order=Enumerable.Range(1,list.Count+(pos<0?1:0)).Select(n=>"#"+n).Prepend(On(false)).ToArray();
            SelectList(p.Name,order,pos+1,n=>{
                var copy=list.ToList();
                copy.Remove(id);
                if(n>0)copy.Insert(n-1,id);
                SetPacks(slot,copy);
            },info,adjust:delta=>{
                if(pos<0)return;
                var copy=list.ToList();copy.RemoveAt(pos);copy.Insert(Math.Clamp(pos+delta,0,copy.Count),id);SetPacks(slot,copy);
            });
        }
    }
    string PackList(string rules){
        ValidateList(slots[slot]);
        foreach(string id in slots[slot]){
            var required=catalog[id].Rules;
            if(required!=null && required!=rules)throw new InvalidDataException(T("Règles requises · ","Required rules · ")+RulesTitle(required));
        }
        return string.Join(",",slots[slot]);
    }
    void LocalPacks(ProcessStartInfo app,string list){
        app.Environment.Remove("PB_LOCAL_TEXT");app.Environment.Remove("PB_PACKS");
        if(list=="")return;
        app.Environment["PB_PACKS"]=list;
        var text=new Dictionary<string,string>();
        foreach(string id in slots[slot])foreach(var pair in catalog[id].Text)text[pair.Key]=EncodeLine(pair.Value);
        if(European || text.Count==0)return;
        if(text.Count>4096)throw new InvalidDataException("4096 messages maximum");
        var path=Path.Combine(profile,"active-text.tsv");
        File.WriteAllText(path+".tmp",string.Join("\n",text.Select(p=>p.Key+"\t"+p.Value)),Encoding.Latin1);
        File.Move(path+".tmp",path,true);
        app.Environment["PB_LOCAL_TEXT"]="1";
    }
}
