using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json.Nodes;
using System.Security.Cryptography;

sealed partial class Deck {
    readonly List<IPEndPoint> friends=new();
    Room.Found[] found=Array.Empty<Room.Found>();
    Room.Found selectedRoom;
    Task<Room.Found[]> search;
    CancellationTokenSource searching;
    long nextSearch;
    bool advanced,showNetwork;
    bool ListingHost=>network!=2 && !advanced;
    string BrowseHelp=>T("Salons locaux et adresses enregistrées.","LAN rooms and saved addresses.");
    string PasswordHint=>T("Mot de passe de 8 à 16 caractères requis.","Use an 8–16 character password.");
    void LoadFriends(JsonObject data){
        if(data["friends"] is not JsonArray list)return;
        foreach(var value in list.Take(16)){
            if(value is not JsonValue json || !json.TryGetValue<string>(out string text) || string.IsNullOrWhiteSpace(text))continue;
            try{
                var ep=Room.Friend(text);
                if(!friends.Contains(ep))friends.Add(ep);
            }catch(Exception e) when(e is ArgumentException or FormatException){}
        }
    }
    void SaveFriends(){
        var data=Read(preferences);
        data["friends"]=new JsonArray(friends.Select(ep=>(JsonNode)JsonValue.Create(ep.ToString())).ToArray());
        Write(preferences,data);
    }
    void StopSearch(){
        searching?.Cancel();searching?.Dispose();searching=null;search=null;
    }
    void SearchRooms(){
        StopSearch();
        searching=new();
        var token=searching.Token;
        var addresses=friends.ToArray();
        search=Task.Run(()=>Room.Browse(addresses,token),token);
        dirty=true;
    }
    void PollRooms(){
        if(page!="browser" || editing!=null || confirm!=null)return;
        if(search==null){
            if(Environment.TickCount64>=nextSearch){SearchRooms();Rebuild();}
            return;
        }
        if(!search.IsCompleted)return;
        var old=index<found.Length?found[index].Pin:null;
        int offset=index-found.Length;
        try{found=search.GetAwaiter().GetResult();}
        catch(Exception ex){found=Array.Empty<Room.Found>();Error(ex.Message);}
        StopSearch();
        nextSearch=Environment.TickCount64+12000;
        index=old==null?(offset==0?0:found.Length+offset):Math.Max(0,Array.FindIndex(found,r=>r.Pin==old));
        Rebuild();
    }
    void Rooms(){
        title=T("Salons disponibles","Available rooms");
        foreach(var result in found){
            var info=result.Info;
            Add(info.Name,$"{info.Joined}/{info.Capacity} PC",PasswordHint+" · "+result.Address,()=>{
                selectedRoom=result;invite=guestPass="";Go("password");
            });
        }
        Add(T("Actualiser","Refresh"),search!=null?"…":found.Length.ToString(),found.Length==0 && search==null?
            T("Aucun salon ouvert. Ajoutez l’IP d’un ami ou vérifiez le réseau local.","No rooms found. Add a friend’s IP or check your LAN."):BrowseHelp,SearchRooms);
        if(friends.Count<16)Field(T("Ajouter une IP","Add friend IP"),"",64,s=>{
            IPEndPoint ep;
            try{ep=Room.Friend(s);}catch(Exception e) when(e is FormatException or ArgumentException){
                throw new ArgumentException(T("Adresse IP ou port incorrect","Invalid IP or port"));
            }
            if(!friends.Contains(ep)){
                friends.Add(ep);
                try{SaveFriends();}catch{friends.Remove(ep);throw;}
            }
            index=first=0;SearchRooms();
        },T("IP ou IP:port · port par défaut 51904. Enregistré sur ce PC.","IP or IP:port · default 51904. Saved on this PC."));
        foreach(var ep in friends){
            Add(ep.ToString(),"−",T("Supprimer cette adresse ?","Remove this address?"),()=>Ask(T("Supprimer cette adresse ?","Remove this address?"),()=>{
                friends.Remove(ep);SaveFriends();found=found.Where(r=>!r.Address.Equals(ep)).ToArray();SearchRooms();
            }));
        }
        Link(T("Invitation","Invitation"),"join",T("Utilisez l’invitation privée de l’hôte.","Enter a private invitation."));
    }
    void PasswordPage(){
        title=selectedRoom.Info.Name;
        CodeField(false);
        Field(T("Pseudo","Name"),nick,20,s=>nick=s);
        Number(T("Joueurs sur ce PC","Players here"),seats,1,3,n=>seats=n);
        Add(T("Vérifier et rejoindre","Review and join"),"",RulesTitle(selectedRoom.Info.Rules),()=>{
            if(guestPass.Length<8)throw new ArgumentException(PasswordHint);
            try{invite=Room.Unlock(selectedRoom,guestPass);}
            catch(CryptographicException){
                guestPass=buffer="";index=0;Rebuild();
                throw new ArgumentException(T("Mot de passe incorrect ou salon modifié.","Wrong password or room changed."));
            }
            Go("review");
        });
    }
}
