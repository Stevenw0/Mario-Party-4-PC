using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text.Json;

sealed partial class Deck {
    Competition cup;
    int eventKind,roundCount=6,goalType=1;
    readonly int[] targets={30,3,2};
    bool chain,playingCup,cupDisconnected;
    string CupPath=>Path.Combine(profile,European?"competition-eur.json":"competition.json");
    string ResultPath=>Path.Combine(profile,"Selector","series-result.txt");
    string CupName(int kind)=>new[]{T("Marathon","Marathon"),T("Tournoi","Tournament"),T("Mort subite","Sudden death")}[kind];
    string Unit(int n)=>new[]{T("pièces","coins"),T("victoires","wins"),T("étoiles","stars")}[n];
    string Seat(int i)=>T("J","P")+(i+1)+" "+characters[cup.Cast[i]];
    string FormatSeats(int[] seats)=>string.Join(" + ",seats.Select(Seat));
    string Phase()=>cup.Done?T("Résultats","Results"):cup.Final.Length==2?T("Finale","Final"):
        cup.Tiebreak?T("Départage","Tiebreak"):cup.Kind==1?T("Qualifications","Qualifying"):T("Manche","Round");
    void LoadCup(){
        cup=null;
        if(!File.Exists(CupPath))return;
        try{
            var saved=JsonSerializer.Deserialize<Competition>(File.ReadAllText(CupPath));
            if(saved?.Valid()!=true)throw new JsonException();
            cup=saved;
        }catch(JsonException){message=T("Sauvegarde de série illisible.","Unreadable series save.");}
    }
    void SaveCup(Competition value){
        if(!value.Valid())throw new InvalidDataException(T("Série invalide.","Invalid series."));
        Write(CupPath,JsonSerializer.SerializeToNode(value).AsObject());
        cup=value;
    }
    void Cups(){
        title=T("Compétitions locales","Local competitions");
        if(cup!=null)Link(cup.Done?T("Derniers résultats","Last results"):T("Reprendre","Resume"),"standings",
            cup.Done?FormatSeats(cup.Winners):MiniTitle(cup.Next),CupName(cup.Kind));
        string[] desc={
            T("Cumulez les pièces sur un nombre fixe de manches. Les premiers ex æquo gagnent ensemble.","Collect coins over a fixed number of rounds. Tied leaders share victory."),
            T("Les deux meilleurs aux pièces vont en finale, chacun avec un CPU. Les autres sont éliminés.","Top two by coins advance to the final, each paired with a CPU. Others are eliminated."),
            T("Atteignez le seuil choisi. En cas d’égalité, continuez jusqu’à avoir un seul leader.","Reach the chosen target. If tied, keep playing until one player leads.")};
        for(int i=0;i<3;i++){
            int kind=i;
            Add(CupName(i),"",desc[i],()=>{eventKind=kind;Go("cupSetup");});
        }
    }
    void CupSetup(){
        title=CupName(eventKind);
        Add(T("Créer la série","Create series"),"1–4",T("La série se sauvegarde entre les manches. Les équipes changent à chaque tirage.","Saved between rounds. Teams are drawn for each round."),()=>{
            if(File.Exists(CupPath))Ask(T("Remplacer la série enregistrée ?","Replace saved series?"),NewCup);
            else NewCup();
        });
        if(eventKind==2){
            SelectList(T("Objectif","Target"),Enumerable.Range(0,3).Select(Unit).ToArray(),goalType,n=>goalType=n,
                T("Une victoire pour chaque meilleur gain positif hors égalité générale. Deux victoires donnent une étoile de série.","Top earners win except on a full draw. Two wins earn a series star."));
            Number(T("Seuil","Goal"),targets[goalType],1,goalType==0?100:10,n=>targets[goalType]=n);
        }else Number(eventKind==0?T("Manches","Rounds"):T("Manches de qualification","Qualifiers"),roundCount,1,30,n=>roundCount=n);
        Number(T("Joueurs sur ce PC","Players here"),humans,1,4,n=>humans=n);
        SelectList("CPU",new[]{T("Facile","Easy"),T("Normal","Normal"),T("Difficile","Hard"),T("Expert","Expert")},difficulty,n=>difficulty=n);
        SwitchList(T("Enchaîner automatiquement","Auto advance"),chain,v=>chain=v,T("Fermez le jeu pour suspendre la série.","Close the game to suspend the series."));
        for(int i=0;i<4;i++){
            int j=i;
            SelectList((i<humans?T("Joueur ","Player "):"CPU ")+(i+1),characters,cast[i],n=>{
                int other=Array.IndexOf(cast,n);
                if(other>=0)cast[other]=cast[j];
                cast[j]=n;
            });
        }
    }
    void NewCup(){
        var value=new Competition{Kind=eventKind,Limit=eventKind==2?targets[goalType]:roundCount,
            Metric=eventKind==2?goalType:0,Humans=humans,Level=difficulty,Cast=cast.ToArray(),Auto=chain};
        value.Draw();SaveCup(value);
        Back();Go("standings");
    }
    string Teams(){
        var order=cup.Order;
        int split=cup.Next.Type;
        if(cup.Final.Length==2)return Seat(order[0])+" + CPU / "+Seat(order[2])+" + CPU";
        if(split==0)return Category(0);
        return FormatSeats(order[..split])+" / "+FormatSeats(order[split..]);
    }
    void Standings(){
        title=CupName(cup.Kind)+" · "+Phase();
        if(cup.Done)Add(cup.Winners.Length==1?T("Victoire","Winner"):T("Égalité","Tie"),"",FormatSeats(cup.Winners),Back);
        else{
            Add(T("Jouer · ","Play · ")+MiniTitle(cup.Next),Category(cup.Next.Type),Teams(),PlayCup);
            if(cup.Final.Length==2)Add(T("Finalistes","Finalists"),"",FormatSeats(cup.Final)+T(" · Partenaires CPU"," · CPU partners"),()=>index=0);
        }
        foreach(int i in cup.Ranking){
            string label=Seat(i)+((cup.HumanMask&(1<<i))==0?" CPU":"");
            if(cup.Final.Length==2 && !cup.Final.Contains(i))label+=T(" · éliminé"," · out");
            if(cup.Winners.Contains(i))label="★ "+label;
            string detail=$"{cup.Coins[i]} {Unit(0)} · {cup.Wins[i]} {Unit(1)} · {cup.Wins[i]/2} {Unit(2)}";
            if(cup.Round>0)detail+=" · "+MiniTitle(FindMini(cup.Previous))+" +"+cup.Last[i];
            Add(label,cup.Score(i)+" "+Unit(cup.Metric),detail,()=>index=0);
        }
        if(!cup.Done && cup.Final.Length==0)SwitchList(T("Enchaîner automatiquement","Auto advance"),cup.Auto,v=>{
            var copy=CloneCup();copy.Auto=v;SaveCup(copy);
        });
        Add(T("Retour aux compétitions","Back to competitions"),"",T("Progression sauvegardée.","Progress saved."),Back);
    }
    Competition CloneCup()=>JsonSerializer.Deserialize<Competition>(JsonSerializer.Serialize(cup));
    void PlayCup(){
        if(cup.Done || job!=null)return;
        series.Clear();
        cupDisconnected=false;playingCup=true;
        try{LaunchMini(cup.Next);}
        finally{if(activeMini==null)playingCup=false;}
    }
    void ConfigureCup(ProcessStartInfo app){
        var copy=CloneCup();
        copy.Ticket=Guid.NewGuid().ToString("N");
        SaveCup(copy);
        app.Environment["PB_SERIES"]=cup.Ticket;
        app.Environment["PB_ORDER"]=string.Concat(cup.Order);
        app.Environment["PB_HUMAN_MASK"]=cup.HumanMask.ToString();
        app.Environment["PB_SEATS"]=cup.Humans.ToString();
        app.Environment["PB_CAST"]=string.Concat(cup.Order.Select(i=>cup.Cast[i]));
        app.Environment["PB_LEVEL"]=cup.Level.ToString();
    }
    string FinishCup(int code){
        playingCup=false;
        if(cupDisconnected)return T("Manette déconnectée. Rebranchez-la et rejouez la manche.","Controller disconnected. Reconnect and replay this round.");
        int[] points=code==46 && File.Exists(ResultPath)?cup.Parse(File.ReadAllText(ResultPath)):null;
        if(points==null)return T("Manche interrompue. Rejouez-la sans perdre vos points.","Round interrupted. Replay without losing points.");
        var copy=CloneCup();
        copy.Apply(points);SaveCup(copy);
        FinishStats(points);
        recent.Insert(0,cup.Previous);
        if(recent.Count>30)recent.RemoveAt(30);
        SaveLibrary();
        index=first=0;
        if(cup.Done)return T("Classement final enregistré.","Final standings saved.");
        if(cup.Auto && !cup.Tiebreak && cup.Final.Length==0)PlayCup();
        return "";
    }
}
