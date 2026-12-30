using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

sealed partial class Deck {
    [DllImport(Lib)] static extern IntPtr SDL_GetScancodeName(int code);
    static readonly string[] navActions={"ok","back","up","down","left","right","start","erase","paste"};
    static readonly int[] defaultKeys={40,41,82,81,80,79,62,42};
    static readonly int[] defaultButtons={0,1,11,12,13,14,6,2,3};
    static readonly int[] gameKeys={13,14,24,12,40,15,20,8,82,81,80,79,7,4,26,22,11,9,23,10};
    static readonly int[] gameButtons={0,1,2,3,6,10,32,33,11,12,13,14};
    static readonly string[] gameActions={"A","B","X","Y","Start","Z","L","R","D-pad ↑","D-pad ↓","D-pad ←","D-pad →","Stick →","Stick ←","Stick ↑","Stick ↓","C →","C ←","C ↑","C ↓"};
    int bindingScope,bindingPort,capturing=-1;
    bool waitRelease;
    JsonObject bindings=new();
    string BindingFile=>Path.Combine(profile,"bindings.json");
    string MapId=>bindingScope switch{0=>"PB_KEYS"+bindingPort,1=>"PB_PAD"+bindingPort,2=>"MenuKeys",_=>"MenuPad"};
    int[] Defaults=>bindingScope switch{0=>gameKeys,1=>gameButtons,2=>defaultKeys,_=>defaultButtons};
    int[] menuKeys=defaultKeys,menuPad=defaultButtons;
    static int[] ValidMap(JsonObject data,string id,int[] defaults){
        if(data[id] is not JsonArray a || a.Count!=defaults.Length)return null;
        bool pad=id=="MenuPad" || id.StartsWith("PB_PAD");
        int[] result=new int[a.Count];
        for(int i=0;i<a.Count;i++){
            if(a[i] is not JsonValue v || !v.TryGetValue<int>(out int n) ||
               (pad ? !(n is >=0 and <=25 or 32 or 33) : n<4 || n>511))return null;
            result[i]=n;
        }
        return result.Distinct().Count()==a.Count?result:null;
    }
    void LoadMaps(){
        try{bindings=Read(BindingFile);}
        catch(Exception e) when(e is System.Text.Json.JsonException or InvalidOperationException){bindings=new();}
        menuKeys=ValidMap(bindings,"MenuKeys",defaultKeys)??defaultKeys;
        menuPad=ValidMap(bindings,"MenuPad",defaultButtons)??defaultButtons;
    }
    void StoreMap(int[] map){
        var next=bindings.DeepClone().AsObject();
        if(map==null)next.Remove(MapId);
        else next[MapId]=new JsonArray(map.Select(v=>(JsonNode)JsonValue.Create(v)).ToArray());
        Write(BindingFile,next);LoadMaps();
    }
    internal static void SetControls(ProcessStartInfo app,string dir){
        string root=Path.Combine(dir,"profile");
        JsonObject data;
        try{data=Read(Path.Combine(root,"bindings.json"));}
        catch(Exception e) when(e is System.Text.Json.JsonException or InvalidOperationException){data=new();}
        var config=Read(Path.Combine(root,"config.json"));
        var prefs=Read(Path.Combine(root,"launcher.json"));
        bool maximize=(bool?)prefs["maximizeGame"]??((int?)config["video.windowPreset"]??0)==0;
        app.Environment.Remove("PB_OPENING_ZOOM");
        if(config["video.movieMode"] is JsonValue film ? film.TryGetValue<int>(out var framed) && framed==1 : !config.ContainsKey("video.movieMode") && (bool?)prefs["openingZoom"]==true)app.Environment["PB_OPENING_ZOOM"]="1";
        app.Environment.Remove("PB_MAXIMIZE");
        if(maximize && (bool?)config["video.enableFullscreen"]!=true)app.Environment["PB_MAXIMIZE"]="1";
        for(int p=0;p<4;p++)foreach(string prefix in new[]{"PB_PAD","PB_KEYS"}){
            string id=prefix+p;
            app.Environment.Remove(id);
            if(ValidMap(data,id,prefix=="PB_PAD"?gameButtons:gameKeys) is int[] map)
                app.Environment[id]=string.Join(",",map);
        }
    }
    string MapTitle=>L("Button mapping","Tastenbelegung","Attribution des touches","Asignación de botones","Assegnazione tasti");
    string MapHelp=>L("Select an action, then press a key or button. Changes save immediately.","Aktion wählen und Taste drücken. Wird sofort gespeichert.","Choisis une action puis appuie sur une touche ou un bouton. Enregistrement immédiat.","Elige una acción y pulsa una tecla o botón. Se guarda al instante.","Scegli un’azione e premi un tasto o pulsante. Salvataggio immediato.");
    string[] ActionLabels()=>bindingScope<2?gameActions:L("Confirm|Back|Up|Down|Left|Right|Start / F5|Delete|Paste","Bestätigen|Zurück|Oben|Unten|Links|Rechts|Start / F5|Löschen|Einfügen","Confirmer|Retour|Haut|Bas|Gauche|Droite|Démarrer / F5|Effacer|Coller","Confirmar|Volver|Arriba|Abajo|Izquierda|Derecha|Inicio / F5|Borrar|Pegar","Conferma|Indietro|Su|Giù|Sinistra|Destra|Avvio / F5|Cancella|Incolla").Split('|');
    string ButtonName(int code){
        if(bindingScope%2==0){
            string name=Marshal.PtrToStringUTF8(SDL_GetScancodeName(code));
            return string.IsNullOrEmpty(name)?"#"+code:name;
        }
        string[] labels={"A / ×","B / ○","X / □","Y / △","Back","Guide","Start","L3","R3","LB / L1","RB / R1","↑","↓","←","→"};
        return code<labels.Length?labels[code]:code==32?"LT / L2":code==33?"RT / R2":"#"+code;
    }
    void BindingsPage(){
        title=MapTitle;
        string key=T("Clavier","Keyboard"),pad=L("Controller","Controller","Manette","Mando","Controller"),game=L("Game","Spiel","Jeu","Juego","Gioco");
        SelectList(L("Controls","Steuerung","Commandes","Controles","Comandi"),new[]{game+" · "+key,game+" · "+pad,"Launcher · "+key,"Launcher · "+pad},bindingScope,n=>bindingScope=n,MapHelp);
        if(bindingScope<2)SelectList("Port",new[]{"1","2","3","4"},bindingPort,n=>bindingPort=n,MapHelp);
        var map=ValidMap(bindings,MapId,Defaults)??Defaults;
        var labels=ActionLabels();
        for(int j=0;j<map.Length;j++){
            int slot=j;
            string how=bindings[MapId]==null && bindingScope<2 ?
                L("First edit activates this whole layout for this port.","Erste Änderung aktiviert das ganze Layout für diesen Port.","La première modification active toute cette disposition pour ce port.","El primer cambio activa todo el esquema en este puerto.","La prima modifica attiva tutto lo schema per questa porta.") : MapHelp;
            Add(labels[j],capturing==slot?"…":ButtonName(map[j]),how,()=>{
                capturing=slot;waitRelease=true;
                message=L("Press input · Esc to cancel","Taste drücken · Esc zum Abbrechen","Appuie sur la touche · Échap pour annuler","Pulsa un botón · Esc para cancelar","Premi un tasto · Esc per annullare");
            });
        }
        Add(L("Restore defaults","Standard wiederherstellen","Rétablir par défaut","Restablecer","Ripristina"),"",MapHelp,()=>Ask(L("Reset this mapping?","Belegung zurücksetzen?","Réinitialiser ces touches ?","¿Restablecer controles?","Ripristinare i tasti?"),()=>StoreMap(null)));
    }
    void FinishBinding(int code){
        int slot=capturing;
        capturing=-1;message="";waitRelease=true;
        if(slot>=0 && code>=0){
            int[] map=(ValidMap(bindings,MapId,Defaults)??Defaults).ToArray();
            int other=Array.IndexOf(map,code);
            void Commit(){
                if(other>=0)map[other]=map[slot];
                map[slot]=code;StoreMap(map);
            }
            if(other>=0 && other!=slot)Ask(L("Swap with","Tauschen mit","Échanger avec","Intercambiar con","Scambiare con")+" "+ActionLabels()[other]+" ?",Commit);
            else Commit();
        }
        Rebuild();
    }
    string NavPad(IntPtr p){
        bool Down(int n)=>n>=32?SDL_GetGamepadAxis(p,n-28)>18000:SDL_GetGamepadButton(p,n)!=0;
        if(capturing>=0 || waitRelease){
            int button=-1;
            for(int i=0;i<=33;i++)if((i<=25 || i>=32) && Down(i)){button=i;break;}
            if(button<0)return "";
            if(!waitRelease && capturing>=0){
                if(bindingScope%2==1)FinishBinding(button);
                else if(button==menuPad[1])FinishBinding(-1);
            }
            return "hold";
        }
        for(int i=0;i<menuPad.Length;i++)if(Down(menuPad[i]))return navActions[i];
        return PadAction(b=>b==4 && !menuPad.Contains(4) && Down(4),SDL_GetGamepadAxis(p,0),SDL_GetGamepadAxis(p,1));
    }
}
