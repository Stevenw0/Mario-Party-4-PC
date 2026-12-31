using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

sealed partial class Deck {
    static int Main(string[] args){
        if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RL_SESSION")))throw new Exception("Test mode only");
        var d=new Deck(Path.Combine(AppContext.BaseDirectory,Guid.NewGuid().ToString("N"))){humans=2,uiLanguage=0};
        var ids=new Dictionary<string,(int Number,int Points)>{
            ["mp4_one_against_all"]=(45,10),
            ["mp4_high_stakes"]=(50,10),
            ["mp4_both_sides"]=(56,10),
            ["mp4_battle_veteran"]=(59,10),
            ["mp4_outsmarted"]=(60,10),
            ["mp4_crowd_favorite"]=(62,10),
            ["mp4_from_nothing"]=(87,25),
            ["mp4_no_safety_net"]=(97,10),
            ["mp4_against_all_odds"]=(78,25),
            ["mp4_wire_to_wire"]=(108,50),
            ["mp4_express_delivery"]=(63,5),
            ["mp4_secret_passage"]=(64,5),
            ["mp4_steamroller"]=(65,10),
            ["mp4_nice_try_boo"]=(67,5),
            ["mp4_full_hands"]=(68,5),
            ["mp4_jackpot"]=(70,10),
            ["mp4_well_equipped"]=(72,10),
            ["mp4_mushroom_jackpot"]=(83,5),
            ["mp4_triple_trouble"]=(89,10),
            ["mp4_no_shopping_required"]=(90,10),
            ["mp4_minefield"]=(94,10),
            ["mp4_thrill_seeker"]=(22,10),
            ["mp4_no_more_bets"]=(24,10),
            ["mp4_by_air_and_water"]=(26,10),
            ["mp4_the_big_scare"]=(28,10),
            ["mp4_dolphin_rider"]=(30,10),
            ["mp4_trial_by_fire"]=(32,10),
            ["mp4_karma"]=(74,10),
            ["mp4_wrong_target"]=(75,5),
            ["mp4_fortunes_favorite"]=(76,10),
            ["mp4_rough_start"]=(81,10),
            ["mp4_bankruptcy_simulator"]=(86,10),
            ["mp4_unbreakable"]=(106,25),
            ["mp4_first_present"]=(6,5),
            ["mp4_castle_gates"]=(12,10),
            ["mp4_happy_birthday"]=(13,25),
            ["mp4_hard_mode_hero"]=(19,25),
            ["mp4_park_champion"]=(7,5),
            ["mp4_place_your_bets"]=(8,5),
            ["mp4_heart_of_the_jungle"]=(9,5),
            ["mp4_fearless"]=(10,5),
            ["mp4_beach_champion"]=(11,5),
            ["mp4_triple_bonus"]=(16,10),
            ["mp4_first_win"]=(1,5),
            ["mp4_five_games"]=(2,5),
            ["mp4_series_champion"]=(98,10),
            ["mp4_hundred_coins"]=(3,10),
            ["mp4_board_win"]=(4,10),
            ["mp4_six_boards"]=(5,25),
            ["mp4_star_tycoon"]=(104,25),
            ["mp4_perfect_party"]=(43,25),
            ["mp4_versatile_winner"]=(47,10),
            ["mp4_party_regular"]=(52,10),
            ["mp4_team_spirit"]=(54,10),
            ["mp4_free_for_all"]=(55,10),
            ["mp4_grand_tour"]=(61,10),
            ["mp4_castle_conqueror"]=(31,5),
            ["mp4_majority_rules"]=(53,10),
            ["mp4_last_word"]=(57,10),
            ["mp4_going_the_distance"]=(99,10),
            ["mp4_straight_through"]=(101,10),
            ["mp4_first_strike"]=(102,5),
            ["mp4_triple_crown"]=(103,25),
            ["mp4_halfway"]=(111,25),
            ["mp4_superstars"]=(112,50),
            ["mp4_all_rounder"]=(44,10),
            ["mp4_trust_the_dice"]=(73,5),
            ["mp4_chaos_king"]=(77,25),
            ["mp4_chaos_explorer"]=(82,10),
            ["mp4_bowsers_playground"]=(84,10),
            ["mp4_escape_from_hell"]=(85,50),
            ["mp4_unpredictable"]=(91,25),
            ["mp4_master_of_chaos"]=(92,50),
            ["mp4_run_it_back"]=(96,10),
            ["mp4_party_master"]=(110,50),
        };
        var all=d.Achievements(Array.Empty<StatRound>(),Array.Empty<BoardScore>());
        if(all.Length!=ids.Count || all.Any(a=>a.Earned))throw new Exception("Expected empty catalog progress");
        if(args[0]=="list"){
            var list=all.Select(a=>new{id=ids[a.Id].Number,title=a.Label,description=a.Goal,points=ids[a.Id].Points,@event=a.Id}).OrderBy(a=>a.id);
            File.WriteAllText("draft.json",JsonSerializer.Serialize(new{format=1,game="mario-party-4-pc",source="events",achievements=list},new JsonSerializerOptions{WriteIndented=true}));
            return 0;
        }
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RL_ACH_TEST")))throw new Exception("Test mode required");
        Recomp.Start();
        if(!Recomp.Active)throw new Exception("Missing SDK");
        if(args[0] is "standard" or "assisted" or "resume" or "card"){
            Recomp.CheckSession(args[0]=="assisted",args[0]=="resume",args[0]=="card");
            Recomp.Tick();
            return 0;
        }
        if(args[0]=="catalog"){
            foreach(var goal in all)Recomp.Send(goal.Id,false);
        }else{
            d.stats.Enabled=true;d.stats.ShareAchievements=true;d.SaveStats();
            d.stats.Primary=2;
            var app=new System.Diagnostics.ProcessStartInfo();
            void Play(int game,int coins){
                d.StartStats(app,FindMini(game));
                d.FinishStats(new[]{coins,0,0,0});
            }
            if(args[0]=="repeat"){
                d.stats.Primary=0;
                for(int game=401;game<=405;game++)Play(game,20);
                Recomp.Loaded();
                Play(405,0); // do not send a prior event after a live unlock
                var restored=new Deck(d.folder);
                var rows=restored.StatRows();
                if(rows.Count!=12 || rows.Where(r=>r.Player==0).Sum(r=>r.Coins)!=100)
                    throw new Exception("Repeated wins must still accumulate locally");
                Recomp.Tick();
                return 0;
            }
            Play(407,10); // primary absent
            d.stats.Primary=1;
            Play(407,10); // other local won
            d.stats.Primary=0;
            Recomp.Loaded();
            Play(401,0); // previous win must only be sent as earlier
            Play(401,0); // repeated prior unlock
            Play(402,10); // first live win after prior unlock
            Play(402,10); // duplicate live win
            d.stats.ShareAchievements=false;
            Play(410,100); // local only
            d.stats.Enabled=false;
            Play(410,100);
            if(d.StatRows().Count!=14)throw new Exception("Incorrect local history");
        }
        Recomp.Tick();
        return 0;
    }
}
