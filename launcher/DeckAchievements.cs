using System;
using System.Collections.Generic;
using System.Linq;

sealed partial class Deck {
    // All values are per profile. Stable IDs are independent of launcher language.
    const int AwardCount=75;
    sealed record Achievement(string Id,string Label,string Goal,long Value,int Target){
        internal bool Earned=>Value>=Target;
    }
    Achievement[] Achievements(StatRound[] rounds,BoardScore[] boards,StoryAward gifts=StoryAward.None){
        var story=boards.Where(b=>b.Story).ToArray();
        boards=boards.Where(b=>!b.Story).ToArray();
        int StoryWin(int board)=>story.Any(b=>b.Board==board && b.Place==1)?1:0;
        string StoryGoal(int i){
            var name=BoardName(i);
            return L($"Win the {name} board in Story Mode.",$"Gewinne im Story-Modus auf dem Brett von {name}.",$"Gagne le plateau de {name} en mode Histoire.",$"Gana en el tablero de {name} en el modo Historia.",$"Vinci sul tabellone di {name} nella modalità Storia.");
        }
        long Best(Func<BoardScore,int> score)=>boards.Select(score).DefaultIfEmpty().Max();
        var played=boards.SelectMany(b=>b.Games??Array.Empty<int>()).ToArray();
        var victories=rounds.Where(r=>r.Result=="win").Select(r=>r.Game).Concat(played.Where(g=>g>0)).ToArray();
        int Wins(int type)=>victories.Count(g=>FindMini(g)?.Category==type);
        int Formats(BoardScore score)=>(score.Games??Array.Empty<int>()).Where(g=>g>0)
            .Select(g=>FindMini(g)?.Category).Where(t=>t is 0 or 1 or 2).Distinct().Count();
        bool FullChaos(BoardScore b)=>BoardRules.FromId(b.Rules) is
            {Family:GameFamily.Chaos,Interactions:0xffffff,Interval:1,Chance:100};
        bool DefaultChaos(BoardScore b)=>b.Rules=="H" || (b.Rules.StartsWith("X") && FullChaos(b));
        var templates=RuleTemplates(0,UltimateId(0));
        int Preset(BoardScore b)=>b.Rules.StartsWith("U")?
            Array.IndexOf(templates,b.Rules[..10]+"0000"+b.Rules[14..]):-1;
        var won=boards.Where(b=>b.Place==1).ToArray();
        int seeds=won.GroupBy(Preset).Where(g=>g.Key>=0).Select(g=>g.Select(b=>ModesConfig.Seed(b.Rules)).Distinct().Count()).DefaultIfEmpty().Max();
        int master=won.Where(b=>b.Turns>=20).GroupBy(b=>b.Board).Select(g=>
            (g.Any(b=>b.Rules=="C")?1:0)+(g.Any(DefaultChaos)?1:0)+(g.Any(b=>Preset(b)==1)?1:0)).DefaultIfEmpty().Max();
        var losses=new HashSet<(int,string)>();
        bool rematch=false;
        foreach(var b in boards.Where(b=>b.Rules.StartsWith("U")).OrderBy(b=>b.Date)){
            if(b.Place!=1)losses.Add((b.Board,b.Rules));
            else if(losses.Contains((b.Board,b.Rules)))rematch=true;
        }
        var actions=boards.Where(b=>b.Actions!=null).ToArray();
        var wild=actions.Where(b=>b.Rules.StartsWith("U")).ToArray();
        var chaosActions=actions.Where(b=>BoardRules.FromId(b.Rules).Family==GameFamily.Chaos).ToArray();
        var goals=new Achievement[]{
            new("mp4_against_all_odds",L("Against All Odds","Allen Widrigkeiten zum Trotz","Contre toute attente","Contra todo pronóstico","Contro ogni previsione"),
                L("Win Chaos after entering the final 5 turns in last place. Minimum 10 turns.","Gewinne Chaos vom letzten Platz vor den letzten 5 Runden aus. Mindestens 10 Runden.","Gagne en Chaos en étant dernier au début des 5 derniers tours. Au moins 10 tours.","Gana en Caos entrando último en los 5 turnos finales. Mínimo 10 turnos.","Vinci in Caos da ultimo all’inizio degli ultimi 5 turni. Minimo 10 turni."),won.Count(b=>!b.Team && b.Turns>=10 && b.LastBeforeFive && BoardRules.FromId(b.Rules).Family==GameFamily.Chaos),1),
            new("mp4_wire_to_wire",L("Wire to Wire","Start-Ziel-Sieg","Sans jamais lâcher la tête","De principio a fin","Dall’inizio alla fine"),
                L("Lead alone after every turn and win. Minimum 10 turns.","Führe nach jeder Runde allein und gewinne. Mindestens 10 Runden.","Reste seul en tête à la fin de chaque tour et gagne. Au moins 10 tours.","Lidera en solitario al final de cada turno y gana. Mínimo 10 turnos.","Resta primo da solo alla fine di ogni turno e vinci. Minimo 10 turni."),won.Count(b=>!b.Team && b.Turns>=10 && b.LedEveryTurn),1),
            new("mp4_one_against_all",L("One Against All","Allein gegen alle","Seul contre tous","Uno contra todos","Uno contro tutti"),
                L("Win 5 times as the solo player in 1 vs. 3.","Gewinne 5 Mal allein gegen drei.","Gagne 5 fois en solo face à trois adversaires.","Gana 5 veces en solitario contra tres.","Vinci 5 volte da solo contro tre."),boards.Sum(b=>(long)b.SoloWins)+rounds.Count(r=>r.SoloWin),5),
            new("mp4_high_stakes",L("High Stakes","Hoher Einsatz","Gros enjeu","Grandes apuestas","Posta alta"),
                L("Win a Battle with at least 80 coins in the pot.","Gewinne einen Kampf um mindestens 80 Münzen.","Remporte une Bataille avec au moins 80 pièces en jeu.","Gana una batalla con al menos 80 monedas en juego.","Vinci una battaglia con almeno 80 monete in palio."),Best(b=>b.LargestPot),80),
            new("mp4_both_sides",L("Both Sides","Beide Seiten","Des deux côtés","Ambos lados","Entrambe le parti"),
                L("Win on both sides of 1 vs. 3 in one board game.","Gewinne in einer Partie allein und im Dreierteam.","Dans la même partie, gagne en solo puis en trio ou inversement.","Gana en solitario y en trío en una misma partida.","Vinci da solo e in gruppo da tre nella stessa partita."),Best(b=>(b.SoloWins>0?1:0)+(b.TrioWin?1:0)),2),
            new("mp4_battle_veteran",L("Battle Veteran","Kampfveteran","Habitué des batailles","Veterano de batallas","Veterano delle battaglie"),
                L("Win 5 Battle minigames.","Gewinne 5 Kampf-Minispiele.","Remporte 5 mini-jeux de Bataille.","Gana 5 minijuegos de batalla.","Vinci 5 minigiochi di battaglia."),boards.Sum(b=>(long)b.BattlesWon),5),
            new("mp4_outsmarted",L("Outsmarted","Überlistet","Plus fort que la machine","Más listo que la máquina","Più furbo della CPU"),
                L("Win a free-for-all against 3 Expert CPUs.","Gewinne allein gegen 3 Experten-CPU.","Gagne en chacun pour soi contre 3 CPU experts.","Gana un todos contra todos contra 3 CPU expertas.","Vinci un tutti contro tutti contro 3 CPU esperte."),boards.Count(b=>b.ExpertWin)+rounds.Count(r=>r.ExpertWin),1),
            new("mp4_crowd_favorite",L("Crowd Favorite","Publikumsliebling","Favori du public","Favorito del público","Preferito del pubblico"),
                L("Earn the minigame bonus star on 3 different boards.","Erhalte auf 3 Brettern den Minispiel-Bonusstern.","Obtiens l’étoile bonus des mini-jeux sur 3 plateaux différents.","Consigue la estrella extra de minijuegos en 3 tableros.","Ottieni la stella bonus dei minigiochi su 3 tabelloni."),boards.Where(b=>b.MiniBonus).Select(b=>b.Board).Distinct().Count(),3),
            new("mp4_from_nothing",L("From Nothing","Aus dem Nichts","Parti de rien","Desde cero","Dal nulla"),
                L("Start Ultimate Chaos with no coins or stars and finish with 5 or more stars.","Starte Ultimate Chaos ohne Münzen oder Sterne und erreiche 5 Sterne.","En Ultimate Chaos, pars sans pièce ni étoile et termine avec au moins 5 étoiles.","Empieza Caos definitivo sin monedas ni estrellas y acaba con 5 estrellas o más.","In Caos supremo parti senza monete né stelle e finisci con almeno 5 stelle."),Best(b=>b.Rules[0]=='U' && b.Rules.Length>=90 && b.Rules.Substring(84,2)=="00" && b.Handicap==0?b.Stars:0),5),
            new("mp4_no_safety_net",L("No Safety Net","Ohne Netz","Sans filet","Sin red","Senza rete"),
                L("Win Ultimate Chaos in 20+ turns without starting stars or bonus stars enabled.","Gewinne Ultimate Chaos in mindestens 20 Runden ohne Start- und Bonussterne.","Gagne en Ultimate Chaos sur 20 tours ou plus, sans étoile de départ et bonus désactivés.","Gana Caos definitivo en 20 turnos o más sin estrellas iniciales ni bonificaciones activadas.","Vinci in Caos supremo in almeno 20 turni senza stelle iniziali e con bonus disattivati."),won.Count(b=>b.Rules[0]=='U' && b.Turns>=20 && b.Handicap==0 && b.BonusEnabled==false),1),
            new("mp4_all_rounder",L("All-Rounder","Alleskönner","Polyvalent","Polivalente","Tuttofare"),
                L("Win all 3 minigame formats in one board game.","Gewinne alle 3 Formate in einer Partie.","Gagne dans les 3 formats en une partie sur plateau.","Gana en los 3 formatos en una partida.","Vinci in tutti e 3 i formati in una partita."),Best(Formats),3),
            new("mp4_trust_the_dice",L("Trust the Dice","Würfelglück","Fais confiance aux dés","Confía en los dados","Fidati dei dadi"),
                L("Finish Chaos with all 24 interactions always on.","Beende Chaos mit allen 24 Aktionen bei 100 %.","Termine en Chaos avec les 24 interactions à 100 % à chaque occasion.","Termina Caos con las 24 interacciones siempre activas.","Completa Caos con tutte le 24 interazioni sempre attive."),boards.Count(FullChaos),1),
            new("mp4_chaos_king",L("Chaos King","Chaoskönig","Roi du chaos","Rey del caos","Re del caos"),
                L("Win 20 turns of Chaos with all interactions always on.","Gewinne 20 Runden Chaos mit allen Aktionen bei 100 %.","Gagne en 20 tours en Chaos avec les 24 interactions toujours actives.","Gana en 20 turnos de Caos con todas las interacciones siempre activas.","Vinci in 20 turni di Caos con tutte le interazioni sempre attive."),won.Count(b=>FullChaos(b) && b.Turns==20),1),
            new("mp4_chaos_explorer",L("Chaos Explorer","Chaos-Entdecker","Partout chez moi","Explorador del caos","Esploratore del caos"),
                L("Win on 3 boards with default Chaos rules.","Gewinne auf 3 Brettern mit Standard-Chaosregeln.","Gagne sur 3 plateaux en Chaos par défaut.","Gana en 3 tableros con Caos predeterminado.","Vinci su 3 tabelloni con Caos predefinito."),won.Where(DefaultChaos).Select(b=>b.Board).Distinct().Count(),3),
            new("mp4_bowsers_playground",L("Bowser’s Playground","Bowsers Spielplatz","Le terrain de Bowser","El patio de Bowser","Il parco di Bowser"),
                L("Finish the Bowser Hell preset unchanged.","Beende Bowser Hell ohne Änderungen.","Termine une partie avec Bowser Hell intact.","Termina con Bowser Hell sin cambios.","Completa Bowser Hell senza modifiche."),boards.Count(b=>Preset(b)==3),1),
            new("mp4_escape_from_hell",L("Escape from Hell","Flucht aus der Hölle","Évasion infernale","Huida del infierno","Fuga dall’inferno"),
                L("Win a 20-turn game with Bowser Hell unchanged.","Gewinne Bowser Hell über 20 Runden ohne Änderungen.","Gagne en 20 tours avec Bowser Hell intact.","Gana en 20 turnos con Bowser Hell sin cambios.","Vinci in 20 turni con Bowser Hell invariato."),won.Count(b=>b.Turns==20 && Preset(b)==3),1),
            new("mp4_unpredictable",L("Unpredictable","Unberechenbar","Imprévisible","Imprevisible","Imprevedibile"),
                L("Win 5 seeds with one official Ultimate Chaos preset.","Gewinne mit 5 Seeds derselben Ultimate-Chaos-Vorlage.","Gagne avec 5 graines et un même préréglage officiel Ultimate Chaos.","Gana con 5 semillas y el mismo ajuste oficial de Caos definitivo.","Vinci con 5 semi e la stessa configurazione ufficiale di Caos supremo."),seeds,5),
            new("mp4_master_of_chaos",L("Master of Chaos","Meister des Chaos","Maître du chaos","Maestro del caos","Maestro del caos"),
                L("Win all 6 boards with default Ultimate Chaos rules.","Gewinne alle 6 Bretter mit Ultimate-Chaos-Standardregeln.","Gagne sur les 6 plateaux en Ultimate Chaos par défaut.","Gana los 6 tableros en Caos definitivo predeterminado.","Vinci sui 6 tabelloni con Caos supremo predefinito."),won.Where(b=>Preset(b)==1).Select(b=>b.Board).Distinct().Count(),6),
            new("mp4_run_it_back",L("Run It Back","Revanche","La revanche","La revancha","Rivincita"),
                L("After losing, win with the same board, seed and Ultimate Chaos rules.","Gewinne nach einer Niederlage mit gleichem Brett, Seed und Ultimate-Chaos-Regeln.","Après une défaite, gagne sur le même plateau avec la même graine et les mêmes règles Ultimate Chaos.","Tras perder, gana con el mismo tablero, semilla y reglas de Caos definitivo.","Dopo una sconfitta vinci con lo stesso tabellone, seme e regole di Caos supremo."),rematch?1:0,1),
            new("mp4_party_master",L("Party Master","Partymeister","Maître de la fête","Maestro de la fiesta","Maestro della festa"),
                L("Win on one board in all 3 default modes, 20+ turns each.","Gewinne auf einem Brett in allen 3 Standardmodi mit je 20+ Runden.","Gagne sur le même plateau dans les 3 modes par défaut, au moins 20 tours chacun.","Gana en un tablero en los 3 modos predeterminados con 20 turnos o más.","Vinci sullo stesso tabellone nelle 3 modalità predefinite con almeno 20 turni."),master,3),
            new("mp4_express_delivery",L("Express Delivery","Expresslieferung","Livraison express","Entrega urgente","Consegna express"),
                L("Use a Magic Lamp and buy the star on arrival.","Kaufe nach dem Flug mit der Wunderlampe den Stern.","Utilise la lampe magique et achète l’étoile à l’arrivée.","Usa la lámpara mágica y compra la estrella al llegar.","Usa la lampada magica e compra la stella all’arrivo."),actions.Any(b=>b.Actions.Delivery)?1:0,1),
            new("mp4_secret_passage",L("Secret Passage","Geheimgang","Passage secret","Pasadizo secreto","Passaggio segreto"),
                L("Take a Mini-only shortcut.","Nimm eine Abkürzung für Mini-Figuren.","Emprunte un raccourci réservé aux Mini.","Toma un atajo exclusivo para Mini.","Prendi una scorciatoia riservata ai Mini."),actions.Any(b=>b.Actions.Shortcut)?1:0,1),
            new("mp4_steamroller",L("Steamroller","Dampfwalze","Rouleau compresseur","Apisonadora","Schiacciasassi"),
                L("Squash two different opponents in one Mega move.","Zertritt zwei verschiedene Gegner in einem Mega-Zug.","Écrase deux adversaires différents en un déplacement Méga.","Aplasta a dos rivales distintos en un movimiento Mega.","Schiaccia due avversari diversi in una mossa Mega."),actions.Any(b=>b.Actions.Steamroller)?1:0,1),
            new("mp4_nice_try_boo",L("Nice Try, Boo!","Netter Versuch, Buu Huu!","Bien essayé, Boo !","¡Buen intento, Boo!","Bel tentativo, Boo!"),
                L("Stop a Boo theft with the flashlight.","Verhindere einen Diebstahl mit der Taschenlampe.","Repousse Boo avec la lampe de poche.","Evita un robo de Boo con la linterna.","Blocca un furto di Boo con la torcia."),actions.Any(b=>b.Actions.Defended)?1:0,1),
            new("mp4_full_hands",L("Full Hands","Volle Hände","Les mains pleines","Manos llenas","Mani piene"),
                L("Fill three empty slots from one Item Bag.","Fülle drei leere Plätze mit einem Beutel.","Remplis trois emplacements vides avec un seul sac à objets.","Llena tres huecos vacíos con una bolsa de objetos.","Riempi tre spazi vuoti con un solo sacco di oggetti."),actions.Any(b=>b.Actions.FullBag)?1:0,1),
            new("mp4_jackpot",L("Jackpot","Hauptgewinn","Gros lot","Premio gordo","Primo premio"),
                L("Win first prize in either lottery game.","Gewinne den Hauptpreis in der Lotterie.","Gagne le premier prix au grattage ou au tirage de la loterie.","Gana el primer premio en cualquiera de las dos loterías.","Vinci il primo premio in una delle due lotterie."),actions.Any(b=>b.Actions.Jackpot)?1:0,1),
            new("mp4_well_equipped",L("Well Equipped","Gut ausgestattet","Toujours équipé","Bien equipado","Ben equipaggiato"),
                L("Use five different item types in one party.","Verwende fünf verschiedene Items in einer Partie.","Utilise cinq types d’objets en une partie.","Usa cinco tipos de objetos en una partida.","Usa cinque tipi di oggetti in una partita."),Best(b=>b.Actions?.ItemTypes??0),5),
            new("mp4_mushroom_jackpot",L("Mushroom Jackpot","Pilz-Jackpot","Champignon magique","Champiñón mágico","Fungo magico"),
                L("Get a Magic Lamp on a Mushroom space with the default Ultimate Chaos item pool.","Erhalte auf einem Pilzfeld eine Wunderlampe mit der Standardliste von Ultimate Chaos.","Reçois une lampe magique sur une case Champignon avec la liste par défaut d’Ultimate Chaos.","Recibe una lámpara mágica en una casilla de champiñón con la lista predeterminada de Ultimate Chaos.","Ottieni una lampada magica su una casella Fungo con gli oggetti predefiniti di Ultimate Chaos."),wild.Any(b=>ModesConfig.Extended(b.Rules) && b.Rules[19]=='1' && b.Rules[22..50]==UltimateId(0)[22..50] && b.Actions.Lamp)?1:0,1),
            new("mp4_triple_trouble",L("Triple Trouble","Dreifacher Ärger","Jamais deux sans trois","Problemas por triplicado","Triplo guaio"),
                L("Trigger Bowser on three consecutive turns of your own in Ultimate Chaos.","Löse in Ultimate Chaos in drei eigenen Zügen in Folge Bowser aus.","Déclenche Bowser lors de trois de tes tours consécutifs en Ultimate Chaos.","Activa a Bowser en tres turnos propios consecutivos en Ultimate Chaos.","Attiva Bowser in tre tuoi turni consecutivi in Ultimate Chaos."),wild.Any(b=>b.Actions.TripleBowser)?1:0,1),
            new("mp4_no_shopping_required",L("No Shopping Required","Ohne Einkauf","Sans faire les courses","Sin ir de compras","Niente acquisti"),
                L("Win Ultimate Chaos without buying from a shop. Stars are allowed.","Gewinne Ultimate Chaos ohne Ladeneinkauf. Sterne sind erlaubt.","Gagne en Ultimate Chaos sans achat en boutique. Les étoiles sont autorisées.","Gana en Ultimate Chaos sin comprar en tiendas. Las estrellas cuentan como excepción.","Vinci in Ultimate Chaos senza acquisti in negozio. Puoi comprare stelle."),wild.Any(b=>b.Place==1 && b.Actions.NoShopping)?1:0,1),
            new("mp4_minefield",L("Minefield","Minenfeld","Terrain miné","Campo de minas","Campo minato"),
                L("Win Ultimate Chaos after triggering Bowser on at least three of your turns.","Gewinne Ultimate Chaos nach Bowser-Ereignissen in drei eigenen Zügen.","Gagne en Ultimate Chaos après avoir déclenché Bowser lors d’au moins trois de tes tours.","Gana en Ultimate Chaos tras activar a Bowser en tres turnos propios.","Vinci in Ultimate Chaos dopo aver attivato Bowser in almeno tre tuoi turni."),wild.Where(b=>b.Place==1).Select(b=>b.Actions.BowserTurns).DefaultIfEmpty().Max(),3),
            new("mp4_thrill_seeker",L("Thrill Seeker","Nervenkitzel","Sensations fortes","Emociones fuertes","Brividi forti"),
                L("Ride the coaster and the teacups in one party on Toad’s board.","Fahre auf Toads Brett in einer Partie Achterbahn und Teetassen.","Monte dans les montagnes russes et les tasses dans une même partie chez Toad.","Sube a la montaña rusa y a las tazas en una partida en el tablero de Toad.","Sali sulle montagne russe e sulle tazze nella stessa partita da Toad."),actions.Any(b=>b.Board==0 && b.Actions.Rides)?1:0,1),
            new("mp4_no_more_bets",L("No More Bets","Nichts geht mehr","Rien ne va plus","No va más","Les jeux sont faits"),
                L("Hit the star bonus on Goomba’s roulette without paying for an advantage.","Triff den Sternbonus am Gumba-Roulette ohne Bestechung.","Obtiens le bonus étoile à la roulette de Goomba sans avoir payé pour influencer ce lancer.","Consigue el premio estrella de la ruleta de Goomba sin pagar por una ventaja.","Ottieni il bonus stella alla roulette di Goomba senza pagare per un vantaggio."),actions.Any(b=>b.Board==1 && b.Actions.Wheel)?1:0,1),
            new("mp4_by_air_and_water",L("By Air and Water","Zu Luft und zu Wasser","Par les airs et par l’eau","Por aire y agua","Per aria e per acqua"),
                L("Ride the condor and the raft in one party on Shy Guy’s board.","Fliege mit dem Kondor und fahre mit dem Floß in einer Partie bei Shy Guy.","Emprunte le condor et le radeau dans une même partie chez Maskass.","Usa el cóndor y la balsa en una misma partida en el tablero de Shy Guy.","Usa il condor e la zattera nella stessa partita da Tipo Timido."),actions.Any(b=>b.Board==2 && b.Actions.Jungle)?1:0,1),
            new("mp4_the_big_scare",L("The Big Scare","Der große Schreck","Le grand frisson","El gran susto","Il grande spavento"),
                L("Have Big Boo steal at least one star for you.","Lass den großen Buu Huu mindestens einen Stern für dich stehlen.","Fais voler au moins une étoile par Grand Boo.","Haz que el Gran Boo robe al menos una estrella para ti.","Fai rubare almeno una stella a Grande Boo."),actions.Any(b=>b.Board==3 && b.Actions.King)?1:0,1),
            new("mp4_dolphin_rider",L("Dolphin Rider","Delfinreiter","À dos de dauphin","A lomos del delfín","In groppa al delfino"),
                L("Reach two different docks by dolphin in one party on Koopa’s board.","Erreiche mit dem Delfin zwei verschiedene Anleger in einer Partie bei Koopa.","Rejoins deux quais différents à dos de dauphin dans une même partie chez Koopa.","Llega en delfín a dos muelles distintos en una partida en el tablero de Koopa.","Raggiungi due moli diversi in delfino nella stessa partita da Koopa."),Best(b=>b.Board==4?b.Actions?.Docks??0:0),2),
            new("mp4_trial_by_fire",L("Trial by Fire","Feuerprobe","Retour de flammes","Prueba de fuego","Prova del fuoco"),
                L("Lose an item to Bowser’s statue and win that party.","Verliere durch Bowsers Statue ein Item und gewinne diese Partie.","Perds un objet dans les flammes de la statue de Bowser puis gagne la partie.","Pierde un objeto por el fuego de la estatua de Bowser y gana esa partida.","Perdi un oggetto tra le fiamme della statua di Bowser e vinci la partita."),actions.Any(b=>b.Board==5 && b.Place==1 && b.Actions.Burn)?1:0,1),
            new("mp4_karma",L("Karma","Karma","Karma","Karma","Karma"),
                L("In Chaos, use Boo to steal a star back from a player who stole one from you in the same party.","Stiehl in Chaos mit Buu Huu einen Stern von jemandem zurück, der dich in dieser Partie bestohlen hat.","En Chaos, fais voler par Boo une étoile à un joueur qui t’en a volé une dans cette partie.","En Caos, usa a Boo para recuperar una estrella de quien te robó una en esa partida.","In Caos, usa Boo per rubare una stella a chi te ne ha rubata una nella stessa partita."),chaosActions.Any(b=>b.Actions.Karma)?1:0,1),
            new("mp4_wrong_target",L("Wrong Target","Falsches Ziel","Mauvaise cible","Objetivo equivocado","Bersaglio sbagliato"),
                L("In Chaos, have Boo randomly target the last player and steal a star.","Lass Buu Huu in Chaos per Zufall dem Letzten einen Stern stehlen.","En Chaos, laisse Boo choisir au hasard le dernier du classement et lui voler une étoile.","En Caos, haz que Boo elija al azar al último y le robe una estrella.","In Caos, fai scegliere a Boo un bersaglio casuale e ruba una stella all’ultimo in classifica."),chaosActions.Any(b=>b.Actions.Wrong)?1:0,1),
            new("mp4_fortunes_favorite",L("Fortune’s Favorite","Glückskind","Les faveurs de la fortune","Favorito de la fortuna","Baciato dalla fortuna"),
                L("Gain two stars from Fortune spaces in one Chaos party.","Gewinne in einer Chaos-Partie zwei Sterne auf Glücksfeldern.","Gagne deux étoiles grâce aux cases Fortune dans une même partie en Chaos.","Gana dos estrellas en casillas de fortuna en una partida de Caos.","Ottieni due stelle dalle caselle Fortuna in una sola partita Caos."),chaosActions.Select(b=>b.Actions.Fortune).DefaultIfEmpty().Max(),2),
            new("mp4_rough_start",L("Rough Start","Schwerer Start","Mauvais départ","Mal comienzo","Brutta partenza"),
                L("Lose your first star to a random Boo theft and still win that Chaos party.","Verliere deinen ersten Stern durch einen zufälligen Buu-Huu-Diebstahl und gewinne die Chaos-Partie.","En Chaos, perds ta première étoile lors d’un vol aléatoire de Boo et gagne la partie.","En Caos, pierde tu primera estrella por un robo aleatorio de Boo y gana la partida.","In Caos, perdi la prima stella per un furto casuale di Boo e vinci la partita."),chaosActions.Any(b=>b.Place==1 && b.Actions.Rough)?1:0,1),
            new("mp4_bankruptcy_simulator",L("Bankruptcy Simulator","Pleitesimulator","Faillite simulée","Simulador de bancarrota","Simulatore di fallimento"),
                L("Lose 100 coins in one Ultimate Chaos party, excluding purchases and voluntary payments.","Verliere in einer Ultimate-Chaos-Partie 100 Münzen ohne Einkäufe und freiwillige Zahlungen.","Perds 100 pièces en une partie d’Ultimate Chaos, hors achats et paiements volontaires.","Pierde 100 monedas en una partida de Ultimate Chaos sin contar compras ni pagos voluntarios.","Perdi 100 monete in una partita Ultimate Chaos, esclusi acquisti e pagamenti volontari."),wild.Select(b=>b.Actions.LostCoins).DefaultIfEmpty().Max(),100),
            new("mp4_unbreakable",L("Unbreakable","Unerschütterlich","Inébranlable","Inquebrantable","Incrollabile"),
                L("Beat three Expert CPUs without losing a star. Earn at least one before bonuses.","Besiege drei Experten-CPU ohne Sternverlust. Hole vor den Boni mindestens einen Stern.","Bats trois CPU de difficulté maximale sans perdre d’étoile. Gagnes-en au moins une avant les bonus.","Vence a tres CPU de nivel máximo sin perder estrellas. Gana una antes de los premios extra.","Batti tre CPU al livello massimo senza perdere stelle. Ottieni almeno una stella prima dei bonus."),actions.Any(b=>b.Place==1 && b.Actions.Unbroken)?1:0,1),
            new("mp4_first_present",L("First Present","Erstes Geschenk","Premier cadeau","Primer regalo","Primo regalo"),
                L("Earn a present in Story Mode.","Erhalte ein Geschenk im Story-Modus.","Obtiens un cadeau en mode Histoire.","Recibe un regalo en el modo Historia.","Ottieni un regalo nella modalità Storia."),gifts.HasFlag(StoryAward.Present)?1:0,1),
            new("mp4_castle_gates",L("At the Castle Gates","Vor dem Burgtor","Aux portes du château","A las puertas del castillo","Alle porte del castello"),
                L("Clear the first five Story boards with one character.","Schließe die ersten fünf Story-Bretter mit derselben Figur ab.","Termine les cinq premiers plateaux de l’Histoire avec le même personnage.","Completa los cinco primeros tableros de Historia con el mismo personaje.","Completa i primi cinque tabelloni della Storia con lo stesso personaggio."),gifts.HasFlag(StoryAward.Castle)?1:0,1),
            new("mp4_happy_birthday",L("Happy Birthday!","Alles Gute!","Joyeux anniversaire !","¡Feliz cumpleaños!","Buon compleanno!"),
                L("Defeat Bowser in the Story finale.","Besiege Bowser im Story-Finale.","Bats Bowser en finale du mode Histoire.","Derrota a Bowser en la final del modo Historia.","Sconfiggi Bowser nel finale della Storia."),gifts.HasFlag(StoryAward.Finale)?1:0,1),
            new("mp4_hard_mode_hero",L("Hard Mode Hero","Held auf Schwer","La manière forte","Héroe en difícil","Eroe in difficile"),
                L("Complete Story Mode on Hard or higher.","Schließe den Story-Modus auf Schwer oder höher ab.","Termine l’Histoire en difficulté Difficile ou supérieure.","Completa el modo Historia en difícil o superior.","Completa la Storia a difficoltà difficile o superiore."),gifts.HasFlag(StoryAward.Hard)?1:0,1),
            new("mp4_park_champion",L("Park Champion","Parkmeister","Roi du parc","Campeón del parque","Campione del parco"),StoryGoal(0),StoryWin(0),1),
            new("mp4_place_your_bets",L("Place Your Bets","Einsätze bitte","Faites vos jeux","Hagan sus apuestas","Fate il vostro gioco"),StoryGoal(1),StoryWin(1),1),
            new("mp4_heart_of_the_jungle",L("Heart of the Jungle","Im Herzen des Dschungels","Au cœur de la jungle","Corazón de la selva","Cuore della giungla"),StoryGoal(2),StoryWin(2),1),
            new("mp4_fearless",L("Fearless","Furchtlos","Même pas peur","Sin miedo","Senza paura"),StoryGoal(3),StoryWin(3),1),
            new("mp4_beach_champion",L("Beach Champion","Strandmeister","Roi de la plage","Campeón de la playa","Campione della spiaggia"),StoryGoal(4),StoryWin(4),1),
            new("mp4_triple_bonus",L("Triple Bonus","Dreifachbonus","Les trois bonus","Triple bonificación","Triplo bonus"),
                L("Get all three bonus stars on one Story board. Shared stars count.","Erhalte alle drei Bonussterne auf einem Story-Brett. Geteilte Sterne zählen.","Obtiens les trois étoiles bonus sur un plateau de l’Histoire. Les étoiles partagées comptent.","Consigue las tres estrellas extra en un tablero del modo Historia. Las compartidas cuentan.","Ottieni tutte e tre le stelle bonus su un tabellone della Storia. Valgono anche quelle condivise."),story.Any(b=>b.TripleBonus)?1:0,1),
            new("mp4_first_win",T("Première victoire","First win"),
                L("Win a minigame.","Gewinne ein Minispiel.","Gagne un mini-jeu.","Gana un minijuego.","Vinci un minigioco."),victories.Length,1),
            new("mp4_five_games",T("Cinq mini-jeux","Five minigames"),
                L("Finish 5 different minigames.","Beende 5 verschiedene Minispiele.","Termine 5 mini-jeux différents.","Termina 5 minijuegos distintos.","Completa 5 minigiochi diversi."),rounds.Select(r=>r.Game).Concat(played.Select(g=>Math.Abs(g))).Distinct().Count(),5),
            new("mp4_series_champion",T("Champion de série","Series champion"),
                L("Win a competition.","Gewinne einen Wettbewerb.","Remporte une compétition.","Gana una competición.","Vinci una competizione."),rounds.Count(r=>r.Champion),1),
            new("mp4_hundred_coins",T("Cent pièces","Hundred coins"),
                L("Earn 100 coins across minigames.","Sammle 100 Münzen in Minispielen.","Cumule 100 pièces en mini-jeux.","Consigue 100 monedas en minijuegos.","Ottieni 100 monete nei minigiochi."),rounds.Sum(r=>(long)(r.Coins??0))+boards.Sum(b=>(long)b.MiniCoins),100),
            new("mp4_board_win",T("Victoire sur plateau","Board victory"),
                L("Finish first on a board.","Gewinne auf einem Spielbrett.","Termine premier sur un plateau.","Gana en un tablero.","Vinci su un tabellone."),boards.Count(r=>r.Place==1),1),
            new("mp4_six_boards",T("Les six plateaux","All six boards"),
                L("Finish a game on all 6 boards.","Spiele auf allen 6 Brettern bis zum Ende.","Termine une partie sur chacun des 6 plateaux.","Termina una partida en cada uno de los 6 tableros.","Finisci una partita su ognuno dei 6 tabelloni."),boards.Select(r=>r.Board).Distinct().Count(),6),
            new("mp4_star_tycoon",L("Star Tycoon","Sternmagnat","Magnat des étoiles","Magnate estelar","Magnate delle stelle"),
                L("Finish with 5 stars after subtracting handicap stars.","Beende eine Partie mit 5 Sternen ohne Vorgabe.","Termine avec 5 étoiles, hors étoiles de handicap.","Termina con 5 estrellas sin contar las de ventaja.","Concludi con 5 stelle escluse quelle di vantaggio."),Best(r=>Math.Max(0,r.Stars-(r.Handicap??r.Stars))),5),
            new("mp4_perfect_party",L("Perfect Party","Perfekte Party","Fête parfaite","Fiesta perfecta","Festa perfetta"),
                L("Win 5 end-of-turn minigames in a row in one board game. Coin rounds are skipped.","Gewinne in einer Partie 5 Runden-Minispiele in Folge. Münzspiele zählen nicht.","Gagne 5 mini-jeux de fin de tour à la suite dans une partie. Les jeux de pièces sont ignorés.","Gana 5 minijuegos de fin de turno seguidos en una partida. Se omiten los de monedas.","Vinci 5 minigiochi di fine turno di fila in una partita. Quelli di monete non contano."),Best(r=>r.BestStreak),5),
            new("mp4_versatile_winner",L("Versatile Winner","Vielseitig","Victoire sur tous les fronts","Todoterreno","Versatile"),
                L("Win 10 different minigames.","Gewinne 10 verschiedene Minispiele.","Gagne 10 mini-jeux différents.","Gana 10 minijuegos distintos.","Vinci 10 minigiochi diversi."),victories.Distinct().Count(),10),
            new("mp4_party_regular",L("Party Regular","Stammgast","Pilier de la fête","Habitual de la fiesta","Veterano della festa"),
                L("Win 50 minigames.","Gewinne 50 Minispiele.","Gagne 50 mini-jeux.","Gana 50 minijuegos.","Vinci 50 minigiochi."),victories.Length,50),
            new("mp4_team_spirit",L("Team Spirit","Teamgeist","Esprit d’équipe","Espíritu de equipo","Spirito di squadra"),
                L("Win 20 two-on-two minigames.","Gewinne 20 Minispiele im 2 gegen 2.","Gagne 20 mini-jeux en 2 contre 2.","Gana 20 minijuegos de 2 contra 2.","Vinci 20 minigiochi 2 contro 2."),Wins(2),20),
            new("mp4_free_for_all",L("Free-for-All","Jeder gegen jeden","Chacun pour soi","Todos contra todos","Tutti contro tutti"),
                L("Win 20 free-for-all minigames.","Gewinne 20 Minispiele im Einzelkampf.","Gagne 20 mini-jeux à quatre sans équipe.","Gana 20 minijuegos de todos contra todos.","Vinci 20 minigiochi tutti contro tutti."),Wins(0),20),
            new("mp4_grand_tour",L("Grand Tour","Große Tour","Tour d’horizon","Gran gira","Gran tour"),
                L("Finish 30 different minigames.","Beende 30 verschiedene Minispiele.","Termine 30 mini-jeux différents.","Termina 30 minijuegos distintos.","Completa 30 minigiochi diversi."),rounds.Select(r=>r.Game).Concat(played.Select(g=>Math.Abs(g))).Distinct().Count(),30),
            new("mp4_castle_conqueror",L("Castle Conqueror","Burgherr","Prise du château","Conquista del castillo","Conquista del castello"),
                L("Win on Bowser’s board in Party Mode.","Gewinne auf Bowsers Brett im Party-Modus.","Gagne chez Bowser en mode Fête.","Gana en el tablero de Bowser en modo Fiesta.","Vinci sul tabellone di Bowser in modalità Festa."),boards.Count(b=>b.Board==5 && b.Place==1),1),
            new("mp4_majority_rules",L("Majority Rules","Mehrheit","La majorité","Mayoría","Maggioranza"),
                L("Win over half the end-of-turn games in a game of 10+ turns. Coin rounds are skipped.","Gewinne über die Hälfte der Minispiele in 10 oder mehr Runden. Münzspiele zählen nicht.","Gagne plus de la moitié des mini-jeux sur au moins 10 tours, hors jeux de pièces.","Gana más de la mitad de los minijuegos en 10 o más turnos, sin contar los de monedas.","Vinci più della metà dei minigiochi in almeno 10 turni, esclusi quelli di monete."),boards.Count(b=>b.Majority),1),
            new("mp4_last_word",L("The Last Word","Das letzte Wort","Le dernier mot","La última palabra","L’ultima parola"),
                L("Win the final minigame and the board.","Gewinne das letzte Minispiel und die Partie.","Gagne le dernier mini-jeu et la partie.","Gana el último minijuego y la partida.","Vinci l’ultimo minigioco e la partita."),boards.Count(b=>b.LastWin && b.Place==1),1),
            new("mp4_going_the_distance",L("Going the Distance","Ausdauer","La distance","Resistencia","Resistenza"),
                L("Win a Marathon of at least 10 rounds.","Gewinne einen Marathon mit mindestens 10 Runden.","Remporte un Marathon d’au moins 10 manches.","Gana un Maratón de al menos 10 rondas.","Vinci una Maratona di almeno 10 turni."),rounds.Count(r=>r.Champion && r.Mode==0 && r.CupLength>=10),1),
            new("mp4_straight_through",L("Straight Through","Direkter Sieg","Droit au but","Sin desempates","Senza spareggi"),
                L("Win a Tournament without a tiebreaker.","Gewinne ein Turnier ohne Stechen.","Remporte un Tournoi sans départage.","Gana un Torneo sin desempates.","Vinci un Torneo senza spareggi."),rounds.Count(r=>r.Champion && r.Mode==1 && r.CupLength>0 && r.CupLength==r.CupLimit+1),1),
            new("mp4_first_strike",L("First Strike","Erster Schlag","Premier sang","Primer golpe","Primo colpo"),
                L("Win Sudden Death in the first round.","Gewinne Sudden Death in der ersten Runde.","Remporte une Mort subite dès la première manche.","Gana Muerte súbita en la primera ronda.","Vinci Morte improvvisa al primo turno."),rounds.Count(r=>r.Champion && r.Mode==2 && r.CupLength==1),1),
            new("mp4_triple_crown",L("Triple Crown","Dreifachkrone","Triple couronne","Triple corona","Tripla corona"),
                L("Win a Marathon, a Tournament and Sudden Death.","Gewinne Marathon, Turnier und Sudden Death.","Gagne en Marathon, Tournoi et Mort subite.","Gana Maratón, Torneo y Muerte súbita.","Vinci Maratona, Torneo e Morte improvvisa."),rounds.Where(r=>r.Champion && r.Mode>=0).Select(r=>r.Mode).Distinct().Count(),3)
        };
        return goals.Concat(Milestones(goals.Where(x=>x.Earned).Select(x=>x.Id))).ToArray();
    }
    Achievement[] Milestones(IEnumerable<string> earned){
        int count=earned.Where(id=>id!="mp4_halfway" && id!="mp4_superstars").Distinct().Count();
        return new Achievement[]{
            new("mp4_halfway",L("Halfway to the Party","Halbzeit","À mi-fête","A mitad de fiesta","A metà festa"),
                L("Earn half of the 73 base achievements.","Erreiche die Hälfte der 73 Basis-Erfolge.","Obtiens la moitié des 73 succès de base.","Consigue la mitad de los 73 logros básicos.","Ottieni metà dei 73 obiettivi base."),count,37),
            new("mp4_superstars",L("Superstars","Superstars","Superstars","Superstars","Superstars"),
                L("Earn all 73 base achievements.","Erreiche alle 73 Basis-Erfolge.","Obtiens les 73 succès de base.","Consigue los 73 logros básicos.","Ottieni tutti i 73 obiettivi base."),count,73)
        };
    }
    string[] Awards(StatRound[] list,BoardScore[] boards=null,StoryAward gifts=StoryAward.None)=>
        Achievements(list,boards??Array.Empty<BoardScore>(),gifts).Where(a=>a.Earned).Select(a=>a.Label).ToArray();

    void ShowAchievements(StatRound[] list,BoardScore[] boards,StoryAward gifts){
        title=T("Succès","Achievements");
        SelectList(L("Primary profile","Hauptprofil","Profil principal","Perfil principal","Profilo principale"),
            new[]{L("Auto","Auto","Auto","Auto","Auto")}.Concat(Enumerable.Range(0,4).Select(StatName)).ToArray(),
            (stats.Primary??-1)+1,n=>{stats.Primary=n==0?null:n-1;SaveStats();},
            L("Auto follows the first local human. Each profile keeps its own history.","Auto folgt dem ersten lokalen Spieler. Profile bleiben getrennt.","Auto suit le premier joueur humain local. Chaque profil garde son historique.","Auto sigue al primer jugador local. Cada perfil conserva su historial.","Auto segue il primo giocatore locale. Ogni profilo mantiene il suo storico."));
        SwitchList("RecompLauncher",stats.ShareAchievements,v=>{stats.ShareAchievements=v;SaveStats();},
            L("With tracking on, send primary profile achievements to RecompLauncher.",
              "Bei aktiver Statistik Erfolge des Hauptprofils an RecompLauncher senden.",
              "Avec le suivi actif, envoyer les succès du profil principal à RecompLauncher.",
              "Con el seguimiento activo, enviar los logros del perfil principal a RecompLauncher.",
              "Con il monitoraggio attivo, invia gli obiettivi del profilo principale a RecompLauncher."));
        foreach(var a in Achievements(list,boards,gifts))
            Add(a.Label,a.Earned?L("Earned","Erreicht","Obtenu","Logrado","Ottenuto"):$"{a.Value}/{a.Target}",a.Goal,()=>{});
        Add(T("Retour","Back"),"",T("Succès","Achievements"),Back);
    }

    // Human and winner masks use controller ports, before online seat offsets.
    sealed record ActionSummary(bool Delivery,bool Shortcut,bool Steamroller,bool Defended,bool FullBag,
        bool Jackpot,int ItemTypes,bool Lamp,int BowserTurns,bool TripleBowser,bool NoShopping,
        bool Rides=false,bool Wheel=false,bool Jungle=false,bool King=false,int Docks=0,bool Burn=false,
        bool Karma=false,bool Wrong=false,int Fortune=0,bool Rough=false,int LostCoins=0,bool Unbroken=false);
    sealed class RoundHistory {
        readonly List<(int Board,int Length,int Turn,int Port,string Kind,int Value)> actions=new();
        ActionSummary Summarize(BoardScore score,int port){
            var mine=actions.Where(a=>a.Board==score.Board && a.Length==score.Turns && a.Port==port).ToArray();
            if(mine.Length==0 || score.Story)return null;
            bool Has(string kind)=>mine.Any(a=>a.Kind==kind);
            var bowser=mine.Where(a=>a.Kind=="bowser").Select(a=>a.Turn).ToHashSet();
            bool stomp=mine.Where(a=>a.Kind=="squish").GroupBy(a=>a.Turn)
                .Any(group=>group.Select(a=>a.Value).Distinct().Count()>=2);
            int items=mine.Where(a=>a.Kind=="use").Select(a=>a.Value).Concat(Has("defend")?new[]{8}:Array.Empty<int>()).Distinct().Count();
            bool complete=mine.Count(a=>a.Kind=="turn")==score.Turns &&
                mine.Where(a=>a.Kind=="turn").Select(a=>a.Turn).Distinct().Count()==score.Turns;
            // Preserve event order, including a theft and retaliation in one turn.
            int thieves=0,earnedStars=0,losses=0,fortune=0;
            bool karma=false,rough=false,lostStar=false,startedEmpty=false;
            foreach(var e in mine){
                switch(e.Kind){
                    case "initial": startedEmpty=e.Value==0;break;
                    case "robbed": thieves|=1<<e.Value;break;
                    case "stole": karma|=(thieves&(1<<e.Value))!=0;break;
                    case "firstloss": rough|=startedEmpty && earnedStars==1 && !lostStar;break;
                    case "stars":
                        if(e.Value<0)lostStar=true;
                        else earnedStars+=e.Value;
                        break;
                    case "loss": losses+=e.Value;break;
                    case "fortune": fortune+=e.Value;break;
                }
            }
            int docks=mine.Where(a=>a.Kind=="dock").Select(a=>a.Value).Distinct().Count();
            bool unbroken=complete && !score.Team && Has("initial") && !lostStar && earnedStars>0 &&
                mine.Where(a=>a.Kind=="expert").Select(a=>a.Turn).Distinct().Count()==score.Turns;
            return new(Has("delivery"),Has("shortcut"),stomp,Has("defend"),Has("bag"),Has("jackpot"),items,
                Has("lamp"),bowser.Count,bowser.Any(t=>bowser.Contains(t+1) && bowser.Contains(t+2)),complete && !Has("purchase"),
                Has("coaster") && Has("cups"),Has("wheel"),Has("condor") && Has("raft"),Has("king"),docks,
                Has("burn"),karma,Has("wrong"),fortune,rough,losses,unbroken);
        }
        readonly Dictionary<int,(int Board,int Length,int Humans,int Wins,int Game,int Solo,int Expert,int[] Coins)> events=new();
        readonly Dictionary<(int Board,int Length,int Turn),(int First,int Last)> standings=new();
        readonly List<(int Board,int Length,int Winners,int Pot)> battles=new();
        readonly Dictionary<(int Board,int Length,int Type),int> bonuses=new();
        internal void Observe(string line){
            var f=line.Split(' ');
            if(f.Length<5 || !int.TryParse(f[2],out int board) || board is <0 or >5 ||
               !int.TryParse(f[3],out int length) || length is <5 or >50)return;
            if(f[1]=="action"){
                if(f.Length!=8 || !int.TryParse(f[4],out int at) || at<1 || at>length ||
                    !int.TryParse(f[5],out int port) || port is <0 or >3 || !int.TryParse(f[7],out int value))return;
                bool valid=f[6] switch {
                    "use"=>value is >=0 and <=13 and not 8,
                    "squish" or "stole" or "robbed"=>value is >=0 and <=3,
                    "initial"=>at==1 && value is >=0 and <=9,
                    "stars"=>value is >=-999 and <=999 and not 0,
                    "dock"=>value is >0 and <=32767,
                    "fortune" or "loss"=>value is >0 and <=999,
                    "coaster" or "cups" or "wheel" or "condor" or "raft" or "king" or
                    "burn" or "wrong" or "firstloss" or "expert"=>value==0,
                    "turn" or "delivery" or "shortcut" or "defend" or "bag" or "jackpot" or
                    "lamp" or "bowser" or "purchase"=>value==0,
                    _=>false
                };
                if(valid)actions.Add((board,length,at,port,f[6],value));
                return;
            }
            if(f[1]=="mgbonus"){
                int type=0;
                if((f.Length==5 || (f.Length==6 && int.TryParse(f[5],out type) && type is >=0 and <=2)) && int.TryParse(f[4],out int mask) && mask is >=0 and <=15)
                    bonuses.TryAdd((board,length,type),mask);
                return;
            }
            if(f.Length is not (7 or 8 or 14) || !int.TryParse(f[4],out int turn) || turn<1 || turn>length)return;
            if(f[1]=="standing"){
                if(f.Length==7 && int.TryParse(f[5],out int leader) && leader is 0 or 1 or 2 or 4 or 8 &&
                   int.TryParse(f[6],out int tail) && tail is 0 or 1 or 2 or 4 or 8 && (leader&tail)==0)
                    standings.TryAdd((board,length,turn),(leader,tail));
                return;
            }
            if(!int.TryParse(f[5],out int humans) || humans is <0 or >15 ||
               !int.TryParse(f[6],out int wins) || wins is <-1 or >15 ||
               (wins!=-1 && (wins&~humans)!=0))return;
            if(f[1]=="battle"){
                // Multiple battles are possible during one board turn.
                if(f.Length==8 && wins is 1 or 2 or 4 or 8 &&
                   int.TryParse(f[7],out int pot) && pot is >=0 and <=3996 && battles.Count<4*length)
                    battles.Add((board,length,wins,pot));
                return;
            }
            int game=0,solo=0,expert=0;
            int[] coins=null;
            if(f[1]!="round" || (f.Length>=8 && (!int.TryParse(f[7],out game) || game is <401 or >443)))return;
            if(f.Length==14){
                if(!int.TryParse(f[8],out solo) || !int.TryParse(f[9],out expert) ||
                    (solo!=0 && (solo!=wins || FindMini(game)?.Type!=1 || wins is not (1 or 2 or 4 or 8))) ||
                    (expert!=0 && (expert!=wins || FindMini(game)?.Type!=0 || humans is not (1 or 2 or 4 or 8))))return;
                coins=new int[4];
                for(int i=0;i<4;i++)if(!int.TryParse(f[10+i],out coins[i]) || coins[i] is <0 or >32767)return;
            }
            events.TryAdd(turn,(board,length,humans,wins,game,solo,expert,coins));
        }
        internal BoardScore Complete(BoardScore score,int port){
            int mask=1<<port,decided=0,wins=0;
            bool last=false,complete=true,trio=false,expert=false;
            int solos=0,coins=0;
            var games=new List<int>();
            for(int t=1;t<=score.Turns;t++){
                if(!events.TryGetValue(t,out var e) || e.Board!=score.Board || e.Length!=score.Turns || (e.Humans&mask)==0){
                    complete=false;continue;
                }
                bool won=e.Wins!=-1 && (e.Wins&mask)!=0;
                if(e.Coins!=null){
                    coins+=e.Coins[port];
                    if((e.Expert&mask)!=0)expert=true;
                    if(won && FindMini(e.Game)?.Type==1){
                        if((e.Solo&mask)!=0)solos++;
                        else if(e.Game!=422)trio=true;
                    }
                }
                if(e.Game!=0)games.Add(won?e.Game:-e.Game);
                if(e.Wins==-1)continue;
                decided++;
                if(won)wins++;
                if(t==score.Turns)last=won;
            }
            var pots=battles.Where(b=>b.Board==score.Board && b.Length==score.Turns && b.Winners==mask).Select(b=>b.Pot).ToArray();
            return score with {Actions=Summarize(score,port),Games=games.ToArray(),LastWin=last,SoloWins=solos,TrioWin=trio,
                LedEveryTurn=!score.Team && Enumerable.Range(1,score.Turns).All(t=>standings.GetValueOrDefault((score.Board,score.Turns,t)).First==mask),
                LastBeforeFive=!score.Team && standings.GetValueOrDefault((score.Board,score.Turns,score.Turns-5)).Last==mask,
                ExpertWin=expert,MiniCoins=coins,BattlesWon=pots.Length,LargestPot=pots.DefaultIfEmpty().Max(),
                MiniBonus=(bonuses.GetValueOrDefault((score.Board,score.Turns,0))&mask)!=0,
                TripleBonus=score.Story && Enumerable.Range(0,3).All(t=>(bonuses.GetValueOrDefault((score.Board,score.Turns,t))&mask)!=0),
                Majority=complete && score.Turns>=10 && wins*2>decided};
        }
        internal int Best(int board,int length,int port){
            int best=0,current=0,mask=1<<port;
            for(int i=1;i<=length;i++){
                if(!events.TryGetValue(i,out var e) || e.Board!=board || e.Length!=length || (e.Humans&mask)==0){
                    current=0;continue;
                }
                if(e.Wins==-1)continue;
                current=(e.Wins&mask)!=0?current+1:0;
                best=Math.Max(current,best);
            }
            return best;
        }
    }
}
