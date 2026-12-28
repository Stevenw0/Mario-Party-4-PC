using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Quic;
using System.Net.Sockets;

sealed partial class Deck {
    string roomTitle="Party",hostPass="",guestPass="",sessionStamp="";
    string[] localIPs=Array.Empty<string>();
    string PasswordLabel=>T("Mot de passe","Password");
    void CodeField(bool hosting){
        string value=hosting?hostPass:guestPass;
        bool required=hosting?ListingHost:page=="password";
        Add(PasswordLabel,value==""?(required?"8–16":T("Facultatif","Optional")):new string('•',value.Length),
            required?PasswordHint:T("Code réservé à cette partie, à communiquer séparément.","Use a new game code. Share separately."),()=>{
                editing=PasswordLabel;buffer=hosting?hostPass:guestPass;limit=16;keyboard=0;upper=true;
                accept=s=>{if(hosting)hostPass=s;else guestPass=s;};
            });
    }
    static SocketError? ProbeUdp(IPAddress address,int number){
        try{
            using var socket=new Socket(address.AddressFamily,SocketType.Dgram,ProtocolType.Udp);
            if(address.AddressFamily==AddressFamily.InterNetworkV6)socket.DualMode=false;
            socket.Bind(new IPEndPoint(address,number));
            return null;
        }catch(SocketException e){return e.SocketErrorCode;}
    }
    void CheckHosting(string address){
        if(!QuicConnection.IsSupported || !QuicListener.IsSupported)
            throw new NotSupportedException(T("QUIC indisponible sur ce PC.","QUIC is unavailable on this PC."));
        if(!IPAddress.TryParse(address,out var parsed))
            throw new ArgumentException(T("Adresse IP invalide.","Invalid IP address."));
        bool v6=parsed.AddressFamily==AddressFamily.InterNetworkV6;
        if(network==1 && v6)throw new ArgumentException(T("UPnP nécessite une IPv4.","UPnP requires IPv4."));
        var bind=network!=1 && IPAddress.IsLoopback(parsed)?parsed:v6?IPAddress.IPv6Any:IPAddress.Any;
        if(ProbeUdp(bind,port)!=null)
            throw new InvalidOperationException($"UDP {port} · "+T("Port indisponible. Choisissez un autre port.","Port unavailable. Choose another port."));
    }
    void NetworkCheck(){
        title=T("Diagnostic réseau","Network check");
        const string loop="127.0.0.1";
        var hint=T("Seul un essai depuis l’autre réseau confirme l’accès Internet.","Only a test from another network confirms Internet access.");
        Add("QUIC",On(QuicConnection.IsSupported && QuicListener.IsSupported),hint,Back);
        foreach(var family in new[]{AddressFamily.InterNetwork,AddressFamily.InterNetworkV6}){
            bool v6=family==AddressFamily.InterNetworkV6;
            var error=ProbeUdp(v6?IPAddress.IPv6Any:IPAddress.Any,port);
            string result=error?.ToString()??T("Disponible","Available");
            Add((v6?"IPv6":"IPv4")+" · UDP "+port,result,hint,Back);
        }
        Add(T("Adresses locales","Local addresses"),showAddresses?"−":"+",hint,()=>showAddresses=!showAddresses);
        if(showAddresses)foreach(string value in localIPs.Prepend(loop))
            Add(value,"",value==loop?T("Test sur ce PC uniquement.","This PC only."):hint,Back);
    }
    bool showAddresses;
    bool allowChat=true;
    int chatSeen;
    void ChatMenu(){
        title=T("Chat du salon","Room chat");
        var r=room;
        if(r?.Waiting==true && !r.IsHost)title+=T(" · Place à confirmer"," · Confirm seat");
        if(r?.ChatOpen==true){
            chatSeen=r.ChatRevision;
            Field(T("Écrire un message","Write a message"),"",72,text=>{
                if(!r.Say(text))throw new ArgumentException(T("Vérifiez le texte ou attendez une seconde.","Check your message or wait a second."));
            },T("Visible par tous les PC du salon. Les 20 derniers messages sont conservés jusqu’au départ.",
                "Visible to everyone in this room. The last 20 messages are kept until launch."));
            foreach(var line in r.ChatRows.Reverse())
                Add(line,"",line,()=>index=0);
        }
        Add(T("Retour au salon","Back to room"),"",T("Revenir pour confirmer le départ.","Return to confirm the start."),Back);
    }
    void SessionActions(){
        var r=room;
        if(r==null)return;
        if(r.GameStarted && r.NetworkPaused){
            title=T("Partie en pause","Game paused");
            Add(T("Attendre la reconnexion","Wait for reconnection"),"",r.IsHost
                ?T("Un invité est déconnecté. La partie reprendra automatiquement à son retour.","A guest disconnected. Play resumes automatically when they reconnect.")
                :T("Connexion à l’hôte interrompue. Nouvelle tentative en cours.","Connection to host lost. Retrying automatically."),()=>{});
        }
        bool waiting=r.Waiting;
        if(waiting || r.CheckingSeats){
            var labels=r.LobbyRows;
            int mask=r.ReadyMask;
            if(waiting)Add(r.IsHost?T("Valider les places","Lock seats"):T("Je suis prêt","Ready to play"),"",r.IsHost?T("Vérifiez les places, puis attendez la confirmation des invités.","Review seats, then wait for guest confirmation."):T("Vérifiez votre place avant de confirmer.","Review your seat before confirming."),()=>{showCode=false;r.ConfirmLobby();});
            else if(r.IsHost)Add(T("PC prêts","PCs ready"),$"{System.Numerics.BitOperations.PopCount((uint)mask)} / {labels.Length}",
                T("Départ automatique dès que chaque PC a confirmé ses places et sa sauvegarde.","Starts when every PC confirms seats and save data."),()=>{});
            else Add(T("Place confirmée","Seat confirmed"),"",T("En attente des autres PC.","Waiting for other computers."),()=>{});
            for(int i=0;i<labels.Length;i++){
                int group=i;
                if(r.IsHost && waiting)SelectList(labels[i],labels,group,n=>r.MoveGroup(group,n-group),
                    labels[i]+T(". Gauche et droite pour permuter les PC.",". Use left and right to swap PCs."),showValue:false);
                else if(r.IsHost)Add(labels[i],(mask & (1<<i))!=0?T("Prêt","Ready"):T("En attente","Waiting"),labels[i],()=>index=0);
                else Add(labels[i],"",labels[i],()=>index=0);
            }
            var delayLabel=T("Délai en images","Input delay");
            var help=T("Le ping est mesuré à la connexion. Un délai plus élevé retarde les commandes et peut réduire les attentes réseau.",
                "Ping is measured on connection. Higher delay postpones inputs and can reduce network stalls.");
            if(r.IsHost && waiting)SelectList(delayLabel,Enumerable.Range(0,11).Select(n=>n.ToString()).ToArray(),r.Delay,r.SetDelay,help,adjust:r.ChangeDelay);
            else Add(delayLabel,r.Delay.ToString(),help,()=>index=0);
            if(!r.IsHost && r.LobbyPing>=0)Add("Ping",r.LobbyPing+" ms",help,()=>index=0);
            Add(T("Règles","Rules"),RulesTitle(r.Rules),r.Summary,()=>index=0);
        }
        if(r.ChatOpen){
            int unread=Math.Max(0,r.ChatRevision-chatSeen);
            Link(T("Chat du salon","Room chat"),"chat",T("Discuter avec les joueurs connectés avant le départ.","Talk with connected players before launch."),
                unread>0?"+"+unread:"");
        }
        foreach(string name in r.Absent)
            Add(T("Remplacer par CPU","Replace with CPU"),name,T("Retour au prochain tour après vérification. Gardez le jeu ouvert.","Return at a verified turn boundary. Keep the game open."),
                ()=>Ask(T("Confier ses places au CPU ?","Hand these seats to CPU?"),()=>r.UseCpu(name)));
        if(r.LastTurn>0)
            Add(T("Sauvegarder et quitter","Save and leave"),r.LastTurn.ToString(),
                T("Les actions depuis le début de ce tour seront à rejouer.","Actions since the start of this turn must be replayed."),()=>Ask(T("Sauvegarder le début du tour et quitter ?","Save the start of this turn and exit?"),r.SaveAndLeave));
    }
}
