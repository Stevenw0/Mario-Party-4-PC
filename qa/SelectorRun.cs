using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Security.Cryptography;

sealed partial class Deck {
    // Run only in a dedicated test installation with an already configured disc.
    static void Main(){
        var dir=Path.Combine(AppContext.BaseDirectory,"Jeu");
        var d=new Deck(dir);
        string card=Path.Combine(d.profile,"MemoryCardA.USA.raw");
        if(!File.Exists(card))throw new Exception("Test card missing");
        var before=SHA256.HashData(File.ReadAllBytes(card));
        d.Go("catalog");d.playlist.Clear();d.playlist.AddRange(new[]{442,463});
        d.Rebuild();d.index=1;d.Input("ok");
        int count=0;
        Mini previous=null;
        while(d.job!=null){
            if(previous!=d.activeMini){
                previous=d.activeMini;count++;
                Console.WriteLine("START "+previous.Name+" "+Environment.WorkingSet);
            }
            Thread.Sleep(100);d.Poll();
        }
        if(count!=2 || d.page!="catalog" || !d.recent.Take(2).SequenceEqual(new[]{463,442}) ||
            !SHA256.HashData(File.ReadAllBytes(card)).SequenceEqual(before))throw new Exception("Playlist failed "+d.message);
        Console.WriteLine("PASS playlist, history, return and card SHA256");
    }
}
