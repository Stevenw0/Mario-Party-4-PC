using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

sealed partial class Deck {
    Room.Turn[] saves;
    Room.Turn selectedSave;
    int slotFilter;
    readonly Dictionary<int,Room.Turn> previews=new();
    string thumbnailPath;
    byte[] thumbnail;
    byte[] LoadPreview(string path){
        if(path==thumbnailPath)return thumbnail;
        thumbnailPath=path;thumbnail=null;
        if(string.IsNullOrEmpty(path))return null;
        try{
            using var stream=File.OpenRead(path);
            if(stream.Length==38400){
                byte[] data=new byte[38400];
                stream.ReadExactly(data);thumbnail=data;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        return thumbnail;
    }
    string BoardName(int id)=>id==2?T("Maskass","Shy Guy"):Room.Boards[id];
    string TurnLabel(Room.Turn t)=>RulesTitle(t.Rules)+$" · {t.Date:dd/MM HH:mm} · "+BoardName(t.Board)+
        " · "+T("Tour","Turn")+$" {t.Number}/{t.Limit} · {t.Players} "+T("J","P");
    void RefreshSaves(){
        thumbnailPath=null;
        saves=Room.Turns(folder).OrderByDescending(t=>t.Date).DistinctBy(t=>(t.Slot,t.Key)).ToArray();
    }
    void SavedGames(){
        title=T("Reprendre","Resume");
        if(saves==null)RefreshSaves();
        previews.Clear();
        var (slot,interval)=Room.Policy(folder);
        SelectList(T("Historique","History"),new[]{T("Tous","All"),"#1","#2","#3",T("Anciens","Legacy")},slotFilter,n=>slotFilter=n,T("Filtrer par emplacement.","Filter by slot."));
        SelectList(T("Enregistrer dans","Save to"),new[]{"#1","#2","#3"},slot-1,n=>Room.SetPolicy(folder,n+1,interval),
            T("Pour les futurs tours en réseau et les imports. Les anciens tours restent disponibles.","For future network turns and imports. Previous turns stay available."));
        SelectList(T("Sauvegarde auto","Autosave"),Room.Intervals.Select(v=>v==1?T("Chaque tour","Every turn"):string.Format(T("Tous les {0} tours","Every {0} turns"),v)).ToArray(),Array.IndexOf(Room.Intervals,interval),
            n=>Room.SetPolicy(folder,slot,Room.Intervals[n]),
            T("Premier et dernier tours inclus. Réglage propre à ce PC.","First and last turns included. Local setting on this PC."));
        string flag=Path.Combine(profile,"no-previews.flag");
        bool enabled=!File.Exists(flag);
        SwitchList(T("Miniatures","Previews"),enabled,v=>{
            Directory.CreateDirectory(profile);
            if(!v)File.WriteAllText(flag,"");else File.Delete(flag);
        },T("Capture différée du plateau sur ce PC. Facultative pour la reprise.","Delayed board capture on this PC. Optional for resume."));
        Add(T("Importer un tour","Import turn"),".mp4turn",T("Sélectionnez un fichier exporté. Les tours existants sont conservés.","Select an exported file. Existing turns are preserved."),()=>{
            directory="";Go("import");
        });
        foreach(var t in saves.Where(t=>slotFilter==0 || t.Slot==slotFilter%4)){
            previews[rows.Count]=t;
            string marker=t.Slot==0?"—":$"#{t.Slot}";
            string detail=t.Backup?T("Secours","Backup"):t.Engine==""?T("Ancien","Legacy"):T("Tour","Turn");
            string duration=t.Engine==""?"—":TimeSpan.FromSeconds(t.Duration/60).ToString("c");
            string hint=$"{t.Date:dd/MM/yyyy HH:mm}  ·  {duration}  ·  "+string.Format(T("{0} joués, {1} restants. ","{0} played, {1} left. "),t.Number-1,t.Limit-t.Number+1)+detail+"  "+t.Key.Split('-')[1][..6];
            Add($"{marker}  {BoardName(t.Board)}  {t.Number}/{t.Limit}  ·  {t.Players}"+T("J","P"),Rules(t.Rules),hint,()=>{selectedSave=t;Go("save");});
        }
        if(previews.Count==0)Add(T("Aucun tour compatible","No compatible turns"),"",T("Les tours réseau valides apparaîtront ici.","Valid network turns appear here."),Back);
    }
    void SaveActions(){
        var t=selectedSave;
        title=$"{BoardName(t.Board)}  ·  {t.Number}/{t.Limit}";
        Add(T("Héberger la reprise","Host this turn"),Rules(t.Rules),T("Le tour manquant est envoyé aux invités. Gardez le même nombre de joueurs.","Missing saves are sent to guests. Keep the same player count."),()=>{
            turn=t;game=0;computers=t.Players;seats=1;Go("host");
        });
        Add(T("Exporter une copie","Export a copy"),".mp4turn",T("Nouveau fichier dans Jeu/profile/Exports.","New file in Jeu/profile/Exports."),()=>{
            string path=Room.Export(folder,t);
            message=T("Export dans ","Saved to ")+"Jeu/profile/Exports/"+Path.GetFileName(path);
        });
        for(int i=0;i<4;i++){
            Add(characters[t.Character(i)],$"{t.Stars(i)} ★  {t.Coins(i)} "+T("pièces","coins"),TurnLabel(t),()=>index=0);
        }
    }
}
