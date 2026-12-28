using System;
using System.IO;
using System.Linq;

sealed partial class Deck {
    internal static Action TrackTrial(Room peer,int i){
        var deck=new Deck(peer.Folder);
        bool enabled=i==0 || Environment.GetEnvironmentVariable("MP_TEST_HOST_ONLY")!="1";
        if(enabled){
            deck.stats.Enabled=true;
            deck.SwapPort(0,1);
            peer.Tracking=deck.boardRun=new BoardTracking(deck.StatsDir,deck.stats.Ports);
        }
        return ()=>{
            var raw=enabled?File.ReadAllText(deck.ResultPath).Trim().Split(' '):null;
            deck.FinishBoard(peer,0);
            if(!enabled){
                if(Directory.Exists(deck.StatsDir) || File.Exists(deck.ResultPath))throw new Exception("Opt-out ignored");
                return;
            }
            var restored=new Deck(peer.Folder);
            var results=restored.StatRows();
            if(results.Count!=peer.Seats)throw new Exception("Wrong seat count: "+results.Count+" "+deck.statWarning);
            if(File.Exists(deck.ResultPath))throw new Exception("Unconsumed network result");
            if(raw.Length!=10 || raw[0]!=peer.Tracking.Token || raw[1]!=peer.Game.ToString())throw new Exception("Missing result");
            for(int j=0;j<peer.Seats;j++){
                var row=results.Single(r=>r.Player==restored.stats.Ports[j]);
                int seat=peer.LocalOffset+j;
                int coins=int.Parse(raw[2+2*seat])+int.Parse(raw[3+2*seat]);
                if(row.Mode!=-2 || row.Game!=peer.Game || row.Character!=seat || row.Coins!=coins || row.Seconds!=peer.Frames/60)
                    throw new Exception("Wrong local result");
            }
        };
    }
}
