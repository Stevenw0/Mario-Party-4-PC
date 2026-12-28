using System;
using System.IO;
using System.Linq;

// Scores and controller ownership are indexed by the original seat, never by team order.
sealed class Competition {
    public int Kind {get;set;} // Marathon, tournament, sudden death
    public string SeriesId {get;set;}=Guid.NewGuid().ToString("N");
    public int Limit {get;set;}
    public int Metric {get;set;} // coins, wins, stars
    public int Humans {get;set;}
    public int Level {get;set;}
    public int[] Cast {get;set;}
    public int[] Coins {get;set;}=new int[4];
    public int[] Wins {get;set;}=new int[4];
    public int[] Last {get;set;}=new int[4];
    public int[] Order {get;set;}=new[]{0,1,2,3};
    public int[] Final {get;set;}=Array.Empty<int>();
    public int[] Winners {get;set;}=Array.Empty<int>();
    public int Round {get;set;}
    public int Game {get;set;}
    public int Previous {get;set;}
    public bool Auto {get;set;}
    public bool Tiebreak {get;set;}
    public string Ticket {get;set;}
    internal Mini Next=>Mini.All.FirstOrDefault(m=>m.Id==Game);
    internal bool Done=>Winners.Length!=0;
    internal int Score(int i)=>Metric switch{1=>Wins[i],2=>Wins[i]/2,_=>Coins[i]};
    internal int[] Ranking=>Enumerable.Range(0,4).OrderByDescending(i=>Winners.Contains(i)).ThenByDescending(i=>Final.Contains(i)).ThenByDescending(Score).ToArray();
    internal int HumanMask=>Enumerable.Range(0,Humans).Where(i=>Final.Length==0 || Final.Contains(i)).Sum(i=>1<<i);
    internal static bool Eligible(Mini m)=>m!=null && m.Type<=2 && m.Id<=443;
    internal bool Valid(){
        static bool Four(int[] a)=>a?.Length==4 && a.All(i=>i>=0 && i<100000000);
        static bool Seats(int[] a)=>a!=null && a.All(i=>i>=0 && i<4) && a.Distinct().Count()==a.Length;
        return Kind is >=0 and <=2 && Metric is >=0 and <=2 && (Kind==2 || Metric==0)
            && Limit is >=1 and <=100 && Humans is >=1 and <=4 && Level is >=0 and <=3
            && Round is >=0 and <1000000 && Cast?.Length==4 && Cast.All(i=>i>=0 && i<8) && Cast.Distinct().Count()==4
            && Four(Coins) && Four(Wins) && Four(Last) && Seats(Order) && Order.Length==4
            && Seats(Final) && (Final.Length==0 || (Kind==1 && Final.Length==2)) && Seats(Winners)
            && Eligible(Next) && (Previous==0 || Eligible(Mini.All.FirstOrDefault(m=>m.Id==Previous)))
            && Guid.TryParseExact(Ticket,"N",out _);
    }
    internal void Draw(){
        // Avoid the collection games in the final, which needs a clear winning team.
        int type=Final.Length!=0?2:Tiebreak?0:Round%3;
        var pool=Mini.All.Where(m=>Eligible(m) && m.Type==type && m.Id!=Previous &&
            (Final.Length==0 || m.Id!=430)).ToArray();
        Game=pool[Random.Shared.Next(pool.Length)].Id;
        Order=Enumerable.Range(0,4).ToArray();
        Random.Shared.Shuffle(Order);
        if(Final.Length==2){
            var others=Order.Except(Final).ToArray();
            Order=new[]{Final[0],others[0],Final[1],others[1]};
        }
        Ticket=Guid.NewGuid().ToString("N");
    }
    internal int[] Parse(string line){
        string[] fields=line.Trim().Split(' ');
        if(fields.Length!=10 || fields[0]!=Ticket || fields[1]!=Game.ToString())return null;
        int[] points=new int[4];
        for(int i=0;i<8;i++){
            if(!int.TryParse(fields[2+i],out int amount) || amount<0 || amount>999)return null;
            points[Order[i/2]]+=amount;
        }
        return points;
    }
    internal void Apply(int[] points){
        if(Done || points.Length!=4 || points.Any(n=>n<0 || n>1998))throw new InvalidDataException();
        Previous=Game;Round++;Last=points.ToArray();
        int high=points.Max();
        if(Final.Length==2){
            int a=points[Final[0]],b=points[Final[1]];
            if(a!=b)Winners=new[]{a>b?Final[0]:Final[1]};
            else Draw();
            return;
        }
        for(int i=0;i<4;i++){
            Coins[i]+=points[i];
            if(high>0 && points[i]==high && points.Min()!=high)Wins[i]++;
        }
        var rank=Ranking;
        if(Kind==1 && Round>=Limit){
            if(Score(rank[1])==Score(rank[2]))Tiebreak=true;
            else {Final=rank.Take(2).ToArray();Tiebreak=false;}
        }else if(Kind==0 && Round>=Limit){
            Winners=rank.TakeWhile(i=>Score(i)==Score(rank[0])).ToArray();
        }else if(Kind==2 && Score(rank[0])>=Limit){
            if(Score(rank[0])==Score(rank[1]))Tiebreak=true;
            else Winners=new[]{rank[0]};
        }
        if(!Done)Draw();
    }
}
