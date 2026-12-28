using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Text.Json;

sealed partial class Deck {
    // One process per round. The harness must use a disposable four-CPU profile.
    static int Main(string[] args){
        string dir=Path.Combine(AppContext.BaseDirectory,"Jeu");
        if(!File.Exists(Path.Combine(dir,"qa-cup.flag")))throw new Exception("Missing QA marker");
        int kind=int.Parse(args[0]),round=int.Parse(args[1]);
        var d=new Deck(dir);
        d.Go("cups");
        if(round==0){
            d.eventKind=kind;d.Go("cupSetup");
            d.humans=4;d.roundCount=kind==1?1:3;d.goalType=0;d.targets[0]=1;d.NewCup();
        }else{
            d.LoadCup();d.Go("standings");
        }
        var c=d.cup;
        if(c==null || c.Kind!=kind || c.Round!=round || c.Done)throw new Exception("Unexpected resume");
        bool final=c.Final.Length==2;
        int game=final?425:c.Tiebreak?408:new[]{408,418,425}[round%3];
        if(final && (c.Order[0]!=c.Final[0] || c.Order[2]!=c.Final[1]))throw new Exception("Final order");
        c.Game=game;d.SaveCup(c);
        d.PlayCup();
        if(d.job==null)throw new Exception(d.message);
        while(d.job!=null){Thread.Sleep(100);d.Poll();}
        var restored=new Deck(dir);restored.LoadCup();
        var result=restored.cup;
        if(d.page!="standings" || result.Ticket==c.Ticket || result.Round!=round+1 || result.Previous!=game ||
           JsonSerializer.Serialize(result)!=JsonSerializer.Serialize(d.cup))throw new Exception(d.message+" "+result.Round);
        for(int i=0;i<4;i++)
            if(result.Coins[i]!=c.Coins[i]+(final?0:result.Last[i]))throw new Exception("Coin totals");
        if(kind==0 && result.Done!=(round==2))throw new Exception("Marathon duration");
        if(kind==1 && result.Done && (!final || result.Winners.Length!=1 || !c.Final.Contains(result.Winners[0])))
            throw new Exception("Invalid champion");
        if(kind==2 && result.Done && result.Score(result.Winners[0])<result.Limit)throw new Exception("Below target");
        Console.WriteLine($"PASS {d.CupName(kind)} round {result.Round} game {game} gains {string.Join(',',result.Last)} finalists {string.Join(',',result.Final)} winners {string.Join(',',result.Winners)}");
        return result.Done?0:10;
    }
}
