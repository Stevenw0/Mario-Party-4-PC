using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Collections.Generic;

sealed partial class Room {
    readonly Channel<byte[]> outgoing=Channel.CreateBounded<byte[]>(16), ready=Channel.CreateBounded<byte[]>(16);
    internal static string ConfigureProgress(ProcessStartInfo app,string rules,bool unlock,bool shared){
        app.Environment["PB_UNLOCK_ALL"]=unlock?"1":"0";
        app.Environment.Remove("PB_SHARED_ULTIMATE");
        if(shared && rules[0]=='U'){
            app.Environment["PB_SHARED_ULTIMATE"]="1";
            return "-Ultimate";
        }
        return rules=="C"?"":rules=="H"?"-Chaos1":"-"+rules;
    }
    public volatile bool GameStarted;
    public int Frames;
#if TRIAL
    readonly List<(long stamp,uint scene)> timing=new();
#endif
    public long Peak;
    string metrics;
    int recoveries;
    void Sample(string state, uint scene, long memory){
        if(metrics==null) return;
        try{
            File.AppendAllText(metrics,$"{Frames};{scene&65535};{scene>>16};{memory>>20};{Peak>>20};{recoveries};{state}\n");
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){
            metrics=null;
            Status(T("Journal mémoire indisponible.","Memory log unavailable."));
        }
    }
    uint lastScene;
    long privateBytes;
    public string Trace="";
#if TRIAL
    public bool Corrupt;
#endif
    static uint Word(byte[] b,int at)=>BitConverter.ToUInt32(b,at);
    static void Check(byte[] expected,byte[] remote){
        if(!expected.AsSpan(0,17).SequenceEqual(remote.AsSpan(0,17)))
            throw new InvalidDataException($"Désynchronisation à l’image {Word(expected,0)} · {Convert.ToHexString(expected,0,20)} / {Convert.ToHexString(remote,0,20)}");
    }
    // A client reports capabilities for its own physical controllers only.
    static byte MotorSeats(byte mask,int first,int count)=>
        (byte)((mask & ((1<<count)-1)) << first);
    byte[] previous;
    async Task Transport(){
        await foreach(var frame in outgoing.Reader.ReadAllAsync(Token)){
            var packet=new byte[52];
            if(Host){
                frame.AsSpan(0,20).CopyTo(packet);
                Buffer.BlockCopy(frame,20,packet,20+offset*8,Seats*8);
                var motors=await Task.WhenAll(peers.Select(async peer=>{
                    var remote=new byte[52];
                    await Receive(peer,remote,frame);
                    if(peer.Bot)return (byte)0;
                    Check(frame,remote);
                    Buffer.BlockCopy(remote,20,packet,20+peer.First*8,peer.Count*8);
                    return MotorSeats(remote[18],peer.First,peer.Count);
                }));
                packet[18]=MotorSeats(frame[18],offset,Seats);
                foreach(var mask in motors)packet[18]|=mask;
                foreach(var p in peers.Where(p=>p.Bot))
                    packet[19]|=MotorSeats(15,p.First,p.Count);
                previous=packet;
                await Task.WhenAll(peers.Select(p=>Deliver(p,packet)));
            }else{
                await Request(peers[0],frame,packet);
                Check(frame,packet);
                if((packet[19]&MotorSeats(15,offset,Seats))==0 && !frame.AsSpan(20,Seats*8).SequenceEqual(packet.AsSpan(20+8*offset,Seats*8))) throw new InvalidDataException("Commandes incohérentes");
            }
            await ready.Writer.WriteAsync(packet,Token);
            if(frame[16]==1){
                if(Host){
                    foreach(var p in peers.Where(x=>!x.Bot)) await p.Stream.ReadExactlyAsync(new byte[1],Token);
                } else await peers[0].Stream.WriteAsync(new byte[]{1},Token);
                return;
            }
        }
    }
    async Task Pump(NamedPipeServerStream pipe,Process game){
        await pipe.WaitForConnectionAsync(Token);
        await pipe.WriteAsync(BitConverter.GetBytes(seed),Token);
        await pipe.WriteAsync(BitConverter.GetBytes(initial.Length),Token);
        if(initial.Length>0) await pipe.WriteAsync(initial,Token);
        var saves=new Dictionary<uint,byte[]>();
        uint last=uint.MaxValue;
        int entered=0;
#if TRIAL
        var recorded=new Dictionary<(int,int),int[]>();
        string script=Environment.GetEnvironmentVariable("MP_SCRIPT");
        int shift=int.Parse(Environment.GetEnvironmentVariable("MP_SHIFT")??"0");
        if(Test && script!=null)foreach(var row in File.ReadLines(script)){
            var a=row.Split(';').Select(int.Parse).ToArray();
            recorded[(a[0],a[1])]=a;
        }
#endif
        while(true){
            byte[] f=new byte[52];
            await pipe.ReadExactlyAsync(f,Token);
            if(f[16]==2){
                byte[] length=new byte[4];
                await pipe.ReadExactlyAsync(length,Token);
                uint size=Word(length,0);
                if(size<32 || size>2048) throw new InvalidDataException("Taille de sauvegarde incorrecte");
                byte[] state=new byte[size];
                await pipe.ReadExactlyAsync(state,Token);
                saves.Add(Word(f,0),state);
                SHA256.HashData(state).AsSpan(0,4).CopyTo(f.AsSpan(12,4));
            }
            if(Word(f,0)!=Frames) throw new InvalidDataException("Numéro de trame invalide");
            Stop.CancelAfter(Timeout.InfiniteTimeSpan);
#if TRIAL
            if(Test){
                Array.Clear(f,20,32);
                if(Corrupt && Frames==90) f[12]^=1;
                for(int i=0;i<Seats;i++){
                    int j=i+offset;
                    if(Game==0 || Game==444 || Environment.GetEnvironmentVariable("PB_QUEUE")!=null){
                        if((Frames+7*j)%24<3) f[21+i*8]=(byte)((Word(f,4)&65535)==3?16:1);
                        if((Word(f,4)&65535)==78){
                            // A opens the detail view. B closes it. Start leaves the standings.
                            f[21+i*8]=(byte)((Frames%48) switch {10=>16,34=>2,_=>0});
                        }
                        int scene=(int)Word(f,4)&65535;
                        if(scene==89 && Frames%200==0) f[22+i*8]=60;
                        if(scene>=9 && scene<=69){
                            f[22+i*8]=(byte)((Frames/40+j)%2==0?55:201);
                            f[23+i*8]=(byte)(scene==52?(Frames%100<65?191:0):65);
                            f[26+i*8]=(byte)(Frames%36<9?150:0);
                            f[27+i*8]=(byte)(Frames%36>=18 && Frames%36<27?150:0);
                            if(Frames%57==14) f[21+i*8]=2;
                            if(script!=null && (scene==40 || scene==59)){
                                Array.Clear(f,20+i*8,8);
                                if(recorded.TryGetValue((Frames+Delay+shift,j),out var a)){
                                    int buttons=a[4]|a[5];
                                    f[20+i*8]=(byte)buttons;
                                    f[21+i*8]=(byte)(buttons>>8);
                                    f[22+i*8]=(byte)a[2];
                                    f[23+i*8]=(byte)a[3];
                                    f[26+i*8]=(byte)a[6];
                                    f[27+i*8]=(byte)a[7];
                                }
                            }
                            if(scene==63){
                                int t=Frames%(j==0?12:22);
                                f[20+i*8]=(byte)(t==0?96:0);
                                f[21+i*8]=(byte)(t==0?1:0);
                            }
                            if(scene==48){
                                int t=(Frames+31*j)%240;
                                f[22+i*8]=(byte)(t<120?45:211);
                                f[23+i*8]=0;
                                f[20+i*8]=32;
                                f[27+i*8]=150;
                            }
                            if(scene==17){
                                // Sweep the reticle over multiple rows instead of holding it at the top.
                                int t=Frames+43*j;
                                f[22+i*8]=(byte)(t%90<45?42:214);
                                f[23+i*8]=(byte)(t%58<29?30:226);
                                f[21+i*8]=(byte)(t%9==0?1:0);
                            }
                            if(scene==35){
                                // Synchronized strokes for each pair.
                                int t=Frames%(j<2?12:19);
                                f[21+i*8]=(byte)(t==0?3:0);
                            }
                            if(scene==13){
                                // Mario Medley: both buttons, then alternating triggers/buttons.
                                int phase=(Frames+j*3)%24;
                                f[20+i*8]=(byte)(phase==0?64:phase==12?32:0);
                                f[21+i*8]=(byte)(phase==0?3:phase==12?1:0);
                                f[26+i*8]=f[27+i*8]=0;
                            }
                        }
                        continue;
                    }
                    if(j==0 && Frames>=420 && Frames<425) f[21+i*8]=16;
                    if(Frames>=540){
                        if(Frames%(6+j)<3) f[21+i*8]=1;
                        f[22+i*8]=(byte)((Frames/32+j)%2==0?55:201);
                    }
                }
            }
#endif
            Array.Clear(f,20+8*Seats,32-8*Seats);
            await outgoing.Writer.WriteAsync(f,Token);
            var result=new byte[35];
            result[0]=(byte)total;
            if(Frames>=Delay) {
                var combined=await ready.Reader.ReadAsync(Token);
                if(Word(combined,0)!=Frames-Delay) throw new InvalidDataException();
                if(saves.Remove(Word(combined,0),out var turn)) Commit(turn);
                Buffer.BlockCopy(combined,20,result,1,32);
                result[0]|=(byte)(combined[18]<<4); // Same rumble availability on every PC.
                result[34]=TemporaryCpu(combined[19],latest?.State);
                result[33]=combined[17]; // Host event music, delayed with the inputs.
            }
            if(Word(f,4)!=last) entered=Frames;
            if(Word(f,4)!=last || Frames%300==0){
                game.Refresh();
                privateBytes=game.PrivateMemorySize64;
                Peak=Math.Max(Peak,privateBytes);
                lastScene=last=Word(f,4);
                Sample("mesure",lastScene,privateBytes);
                if(Test && Frames%300!=0) Trace+=$" {Frames}/{last}";
                if(Absent.Length==0)Status(string.Format(T("J{0} · {1} joueurs · image {2} · scène {3} · tour {4} · {5} Mio","P{0} · {1} players · frame {2} · scene {3} · turn {4} · {5} MiB"),offset+1,total,Frames,last&65535,last>>16,game.PrivateMemorySize64/1048576));
            }
#if TRIAL
            if(Test)timing.Add((Stopwatch.GetTimestamp(),Word(f,4)));
#endif
            Frames++;
            if(f[16]==1){
#if TRIAL
                if(Test)File.WriteAllLines(Path.Combine(Folder,"pace.csv"),timing.Select(t=>$"{t.scene};{t.stamp};{Stopwatch.Frequency}"));
#endif
                for(int i=0;i<Math.Min(Delay,Frames);i++) await ready.Reader.ReadAsync(Token);
                result[0]=0;
                await pipe.WriteAsync(result,Token);
                return;
            }
            if(Test && (Frames>1000000 || ((Game!=0 || (last&65535)==78) && Frames-entered>12000))) throw new TimeoutException("Fin de manche non atteinte");
            await pipe.WriteAsync(result,Token);
        }
    }
    string FailureDetail(string stage,Exception error,int? exitCode){
        // Keep private paths, invitations and arbitrary exception messages out of CSVs.
        string code=exitCode.HasValue?$"0x{exitCode.Value:X8}":"running";
        string detail=error is System.Net.Quic.QuicException q?$" {q.QuicError} {q.ApplicationErrorCode}":"";
        return $"{(Host?"host":"guest")} {stage} {error.GetType().Name}{detail} game={code}";
    }
    async Task Play(){
        string id=Guid.NewGuid().ToString("N");
#if LINUX
        string pipeName=Path.Combine(Path.GetTempPath(),"mp4-"+id);
        string binary="partyboard";
#else
        string pipeName="mp4-"+id;
        string binary="partyboard.exe";
#endif
        using var pipe=new NamedPipeServerStream(pipeName,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
        var start=new ProcessStartInfo(Path.Combine(Folder,binary)){WorkingDirectory=Folder,UseShellExecute=false};
#if LINUX
        start.Environment["PB_PIPE_DIR"]=Path.GetDirectoryName(pipeName);
#endif
        start.Environment.Remove("PB_PREVIEW");
        if(Game==0 && !File.Exists(Path.Combine(Folder,"profile","no-previews.flag")))
            start.Environment["PB_PREVIEW"]=runId;
        start.Environment.Remove("PB_LOCAL_TEXT");
        start.Environment.Remove("PB_PACKS");
        if(TexturePacks!="")start.Environment["PB_PACKS"]=TexturePacks;
        Deck.SetControls(start,Folder);
        start.Environment["PB_MODE"]=Rules;
        start.Environment["PB_RULES"]=ModesConfig.Mask(Rules);
        start.Environment["PB_ONLINE_PIPE"]=id;
        start.Environment["PB_SEAT_CONTROL"]="1";
        start.Environment["PB_COMPACT_TEXTURES"]=CompactTextures?"1":"0";
        if(CompactTextures) Status(T("Cache de textures réduit à 16 Mio sur ce PC","Texture cache reduced to 16 MiB on this PC"));
        start.Environment["PB_SEATS"]=total.ToString();
        start.Environment["PB_LOCAL_PADS"]=$"{offset}{Seats}";
        string suffix=ConfigureProgress(start,Rules,UnlockAll,true);
        string card=Path.Combine(Folder,"profile","MemoryCardA."+(palLanguage>=0?"EUR":"USA")+suffix+".raw");
        start.Environment.Remove("PB_NEW_CARD");
        if(Game==0 && !File.Exists(card)) start.Environment["PB_NEW_CARD"]="1";
        start.Environment.Remove("PB_MATCH");
        if(Game!=0) start.Environment["PB_MATCH"]=Game.ToString();
#if TRIAL
        if(Test){
            if(Host) start.Environment.Remove("PB_SKIP_NINE");
            start.Environment["PB_TIMING_TEST"]="1";
            start.Environment["PB_TURNS_TEST"]=Environment.GetEnvironmentVariable("MP_TURNS")??"10";
            if(Environment.GetEnvironmentVariable("MP_TEST_CPU")=="1") start.Environment["PB_CPU_TEST"]="1";
            start.Environment["PB_BOARD_TEST"]=Environment.GetEnvironmentVariable("MP_TEST_BOARD")??"0";
            start.Environment["SDL_AUDIO_DRIVER"]="dummy";
            start.Environment["SDL_WINDOW_ACTIVATE_WHEN_SHOWN"]="0";
            start.WindowStyle=ProcessWindowStyle.Hidden;
            start.CreateNoWindow=true;
        }
#endif
        start.Environment.Remove("PB_BOARD_STATS");
        start.Environment.Remove("PB_SERIES");
        if(Game==0)Tracking?.Configure(start);
        else if(Tracking!=null)start.Environment["PB_SERIES"]=Tracking.Token;
        start.Environment["PB_ACH_DIR"]=Path.GetFullPath(Path.Combine(Folder,"profile","Stats"));
        start.Environment["PB_ACH_VIEW"]=OverlayToken;
        using var proc=Process.Start(start)??throw new InvalidOperationException("Game failed to start.");
        GameStarted=true;
        try{
            string folder=Directory.CreateDirectory(Path.Combine(Folder,"profile","Diagnostics")).FullName;
            string path=Path.Combine(folder,runId+".csv");
            File.WriteAllText(path,"Image;Scene;Tour;Prive_Mio;Pic_Mio;Reconnexions;Etat\n");
            metrics=path;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){
            Status(T("Journal mémoire indisponible.","Memory log unavailable."));
        }
        Stop.CancelAfter(TimeSpan.FromSeconds(120));
        var network=Transport();
        var game=Pump(pipe,proc);
        var exit=proc.WaitForExitAsync();
        string stage="session";
        try{
            var first=await Task.WhenAny(game,network,exit);
            stage=first==network?"network":first==game?"pipe":"process";
            if(first==exit && !game.IsCompleted) throw new IOException($"Jeu arrêté (code {proc.ExitCode})");
            await first;
            stage=first==game?"network":"pipe";
            await Task.WhenAll(game,network);
            stage="shutdown";
            // Play and data exchange have both finished. Keep the final score
            // separate from the time needed to release graphics resources.
            Stop.CancelAfter(Timeout.InfiniteTimeSpan);
            var closing=Stopwatch.StartNew();
            if(await Task.WhenAny(exit,Task.Delay(12000,Token))!=exit){
                Status(T("Manche synchronisée · fermeture du jeu en cours…","Round synced · closing game…"));
                try{await exit.WaitAsync(TimeSpan.FromSeconds(33),Token);}
                catch(TimeoutException){
                    throw new TimeoutException("Manche synchronisée, mais le jeu est encore ouvert après 45 secondes.");
                }
            }
            await exit;
            Status(string.Format(T("Fermeture du jeu · {0} ms","Closing game · {0} ms"),closing.ElapsedMilliseconds));
            if(proc.ExitCode!=0) throw new IOException($"Jeu arrêté (code {proc.ExitCode})");
            if(Game==0 && Host && File.Exists(card)){
                var archive=Path.Combine(Folder,"profile","Archives");
                Directory.CreateDirectory(archive);
                File.Copy(card,Path.Combine(archive,"Online-"+Rules+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+id[..5]+".raw"));
                Status(T("Copie de la carte locale dans le dossier Archives","Copying local card to Archives"));
            }
            Sample("fin",lastScene,privateBytes);
            Status(string.Format(T("Session terminée · {0} images · pic mesuré {1} Mio","Session ended · {0} frames · peak {1} MiB"),Frames,Peak>>20));
        }catch(Exception e){
            // Capture the first failing channel before cleanup closes the other one.
            if(e is not OperationCanceledException){
                if(stage=="pipe" && e is IOException && !proc.HasExited)
                    await Task.WhenAny(exit,Task.Delay(500));
                Sample(FailureDetail(stage,e,proc.HasExited?proc.ExitCode:null),lastScene,privateBytes);
            }
            Sample(e is OperationCanceledException ? "annulation" : e is InvalidDataException ? "divergence" : "interruption",lastScene,privateBytes);
            if(e is EndOfStreamException && stage=="network")
                throw new IOException(T("Flux réseau fermé par l’autre PC.","Network stream closed by the other PC."),e);
            if(e is EndOfStreamException && stage=="pipe")
                throw new IOException(T("Communication avec le jeu local interrompue.","Lost contact with the local game.")+
                    (proc.HasExited?$" (0x{proc.ExitCode:X8})":""),e);
            throw;
        }finally{
            Stop.Cancel();
            pipe.Dispose();
            if(!proc.HasExited && await Task.WhenAny(exit,Task.Delay(6000))!=exit){
                if(Test) proc.Kill();
                else proc.CloseMainWindow();
            }
        }
    }
}