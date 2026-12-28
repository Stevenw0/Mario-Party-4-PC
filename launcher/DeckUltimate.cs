using System;
using System.Linq;

sealed partial class Deck {
    string ultimateId;
    int ultimateSection=-1;
    string L(params string[] labels)=>labels[uiLanguage];
    static string Weights(int[] values)=>string.Concat(values.Select(v=>v.ToString("X2")));
    internal static string UltimateId(int key)=>"U"+ModesConfig.Plus(0xffffff,1,100,key)[1..]+"1F000111"+
        Weights(Enumerable.Repeat(1,14).ToArray())+"200"+Weights(Enumerable.Repeat(1,7).ToArray())+"2"+
        "01320532010A010A0AFFF0"+"0000FFF3FF3BFF1FFF3"+new string('0',16)+"0644731";
    internal static string LegacyUltimate(int key)=>"U"+ModesConfig.Plus(0xffffff,1,100,key)[1..]+"3F000111"+
        Weights(Enumerable.Repeat(1,14).ToArray())+"000"+Weights(new[]{40,15,10,15,10,5,5})+"0";
    // Existing R saves keep their six flags and seed, with all new mechanics off.
    static string UpgradeMix(string id){
        string template=LegacyUltimate(ModesConfig.MixSeed(id));
        return "U000000100"+id[3..]+id[1..3]+"0000"+template[20..];
    }
    void SetTimed(bool enabled){
        if(!enabled){
            mode=mode[0]=='K'?"X"+mode[1..14]:mode[..16]+"000"+mode[19..];
            return;
        }
        if(mode[0]=='R')mode=UpgradeMix(mode);
        if(mode[0]=='U')quickPace=0;
        if(mode[0]!='U')mode="K"+Plus()[1..14]+"00"+new string('0',52);
        mode=Quick();
    }
    void UltimateOptions(string id,bool review){
        if(id.Length==ModesConfig.ExtendedLength)id+=ModesConfig.EconomyDefaults;
        if(id.Length==ModesConfig.EconomyLength)id+=ModesConfig.AdvancedDefaults;
        string constraints=L("Keep two star slots, five shop items and one choice per pool. Board restrictions take priority.","Zwei Sternplätze, fünf Ladenartikel und je eine Wahl behalten. Brettregeln gehen vor.","Garde deux emplacements d’étoile, cinq objets en boutique et un choix par liste. Le plateau reste prioritaire.","Conserva dos estrellas, cinco artículos y una opción por lista. El tablero tiene prioridad.","Mantieni due posizioni stella, cinque articoli e una scelta per lista. Il tabellone ha priorità.");
        string[] groups={
            L("Chaos events","Chaos-Ereignisse","Interactions Chaos","Eventos de Caos","Eventi Caos"),
            L("Shops and board","Läden und Brett","Boutiques et plateau","Tiendas y tablero","Negozi e tabellone"),
            L("Mushroom spaces","Pilzfelder","Cases Champignon","Casillas Champiñón","Caselle Fungo"),
            L("Space layout","Feldverteilung","Répartition des cases","Distribución de casillas","Distribuzione caselle"),
            L("Economy","Wirtschaft","Économie","Economía","Economia"),
            L("Starting inventory","Startinventar","Inventaire de départ","Inventario inicial","Inventario iniziale"),
            L("Events","Ereignisse","Événements","Eventos","Eventi"),
            L("Shop stock","Ladenangebot","Stock des boutiques","Artículos en tienda","Scorte negozio"),
            L("Item bag and lottery","Beutel und Lotterie","Sac et loterie","Bolsa y lotería","Borsa e lotteria"),
            L("Minigames","Minispiele","Mini-jeux","Minijuegos","Minigiochi"),
            L("Bonus stars","Bonussterne","Étoiles bonus","Estrellas extra","Stelle bonus"),
            L("Presets","Vorlagen","Préréglages","Ajustes predefinidos","Preimpostazioni")
        };
        int Read(int pos,int size=1)=>Convert.ToInt32(id.Substring(pos,size),16);
        string hint=Tip("seed");
        void Apply(int pos,string text){
            string next=id[..pos]+text+id[(pos+text.Length)..];
            if(!ModesConfig.Valid(next)){
                if(ultimateSection>=6){Error(constraints);return;}
                Error(L("Keep enough choices for the quantity and repeat limit.","Genug Optionen für Menge und Wiederholungen behalten.","Garde assez de choix pour la quantité et la limite de répétitions.","Mantén suficientes opciones para la cantidad y el límite.","Mantieni abbastanza opzioni per quantità e limite."));
                return;
            }
            if(next.EndsWith(ModesConfig.AdvancedDefaults,StringComparison.Ordinal))next=next[..ModesConfig.EconomyLength];
            mode=next.Length==ModesConfig.EconomyLength && next.EndsWith(ModesConfig.EconomyDefaults,StringComparison.Ordinal)?next[..ModesConfig.ExtendedLength]:next;
        }
        void Choose(string label,string[] values,int current,Action<int> update,string help="",Func<int,string> detail=null){
            if(review)Add(label,values[current],detail?.Invoke(current)??help,()=>{});
            else SelectList(label,values,current,update,help,describe:detail);
        }
        void Weight(int start,int count,int slot,string label){
            int pos=start+slot*2,total=Enumerable.Range(0,count).Sum(i=>Read(start+2*i,2));
            int w=Read(pos,2);
            Choose(label,Enumerable.Range(0,101).Select(n=>n.ToString()).ToArray(),w,n=>Apply(pos,n.ToString("X2")),
                detail:n=>string.Format(Tip("weight"),n,(100.0*n/Math.Max(1,total-w+n)).ToString("0.##")));
        }
        string[] original={T("Original","Original")};
        if(review)Add(T("Graine","Seed"),ModesConfig.Seed(id).ToString(),hint,()=>{});
        else{
            Number(T("Graine","Seed"),mixSeed,0,65535,n=>{mixSeed=n;mode=Mix();});
            Add(T("Nouvelle graine","New seed"),"",hint,()=>{mixSeed=(mixSeed+Random.Shared.Next(1,65536))%65536;mode=Mix();});
        }
        for(int i=0;i<groups.Length-(review?1:0);i++){
            int group=i;
            bool open=ultimateSection==i;
            if(open)sectionIndex=rows.Count;
            string summary=i switch{
                0=>Tip("chance"),1=>RuleHelp("U"),2=>Tip("reward"+Read(19)),3=>Tip("layout"+Read(50)),
                4=>L("Set prices, coin gains, losses and fees.","Preise, Gewinne und Kosten festlegen.","Règle les prix, les gains, les pertes et les tarifs.","Ajusta precios, ganancias y gastos.","Regola prezzi, guadagni e costi."),
                5=>L("Starting coins and three item slots per player.","Startmünzen und drei Items pro Spieler.","Pièces et trois emplacements par joueur au départ.","Monedas y tres espacios por jugador.","Monete e tre slot per giocatore."),
                6=>Tip("pool"),7=>Tip("stock"),8=>Tip("bag"),
                9=>L("Exclusions relax only if no compatible game remains.","Nur bei leerer Liste werden Ausschlüsse gelockert.","Les exclusions sont levées si aucun jeu compatible ne reste.","Las exclusiones se omiten si no queda ningún juego compatible.","Le esclusioni decadono solo se non restano giochi compatibili."),
                10=>L("Enable bonus stars in game.","Bonussterne im Spiel einschalten.","Active les étoiles bonus en jeu.","Activa estrellas extra en el juego.","Attiva le stelle bonus nel gioco."),
                11=>L("Save up to five sets or share a rules file.","Fünf Vorlagen speichern oder eine Datei teilen.","Enregistre cinq configurations ou partage un fichier de règles.","Guarda cinco ajustes o comparte un archivo.","Salva cinque configurazioni o condividi un file."),
                _=>hint
            };
            Add(groups[i],open?"−":"+",summary,()=>{ultimateSection=open?-1:group;index=2+group+(review && ModesConfig.QuickTurns(id)>0?2:0);});
            if(!open)continue;
            if(i==0){
                Choose(T("Un tour sur","Every N turns"),new[]{"1","2","3","4","5"},Read(7)-1,n=>Apply(7,(n+1).ToString()),Tip("every"));
                Choose(T("Probabilité par événement","Chance per event"),Enumerable.Range(0,101).Select(n=>n+" %").ToArray(),Read(8,2),n=>Apply(8,n.ToString("X2")),Tip("chance"));
                int mask=Read(1,6);
                for(int j=0;j<24;j++){
                    int bit=1<<j;
                    SwitchList(T(ModesConfig.Labels[j],englishRules[j]),(mask&bit)!=0,v=>Apply(1,(mask^bit).ToString("X6")),Tip("event"),review);
                }
            }else if(i==1){
                MixOptions(id,review);
            }else if(i==2){
                string[] rewards={original[0],L("All items","Alle Items","Tous les objets","Todos los objetos","Tutti gli oggetti"),T("Personnalisé","Custom")};
                Choose(L("Rewards","Belohnungen","Récompenses","Premios","Premi"),rewards,Read(19),n=>{
                    if(n==1)Apply(19,"1"+id[20..22]+Weights(Enumerable.Repeat(1,14).ToArray()));
                    else Apply(19,n.ToString());
                },detail:n=>Tip("reward"+n));
                if(Read(19)>0){
                    Choose(L("Quantity","Anzahl","Quantité","Cantidad","Quantità"),new[]{"1","2","3"},Read(20)-1,n=>Apply(20,(n+1).ToString()),Tip("quantity"));
                    int flags=Read(21);
                    SwitchList(L("Allow duplicates","Duplikate erlauben","Doublons autorisés","Permitir duplicados","Consenti doppioni"),(flags&1)!=0,v=>Apply(21,(flags^1).ToString()),Tip("duplicates"),review);
                    SwitchList(L("Replace if full","Bei Platzmangel ersetzen","Remplacer si plein","Reemplazar si lleno","Sostituisci se pieno"),(flags&2)!=0,v=>Apply(21,(flags^2).ToString()),Tip("replace"),review);
                    if(Read(19)==2){
                        for(int j=0;j<14;j++)Weight(22,14,j,L(itemNames.Select(row=>row[j]).ToArray()));
                        if(!review)Add(L("Apply rarity weights","Seltenheit anwenden","Appliquer les raretés","Usar rarezas","Applica rarità"),"",Tip("rarity"),()=>Apply(22,Weights(new[]{20,20,10,10,8,8,7,10,7,5,3,2,1,3})));
                    }
                }
            }else if(i==3){
                string[] layouts={original[0],L("Shuffle","Mischen","Mélangée","Mezclada","Mescolata"),L("Random","Zufällig","Aléatoire","Aleatoria","Casuale")};
                Choose(L("Distribution","Verteilung","Distribution","Distribución","Distribuzione"),layouts,Read(50),n=>Apply(50,n.ToString()),L("Special spaces stay in place.","Spezialfelder bleiben fest.","Les cases spéciales restent en place.","Las casillas especiales se conservan.","Le caselle speciali restano fisse."),n=>Tip("layout"+n));
                if(Read(50)>0){
                    var periods=new[]{L("At start","Am Anfang","Au départ","Al inicio","All’inizio")}.Concat(Enumerable.Range(1,50).Select(n=>n==1?L("Every turn","Jede Runde","Chaque tour","Cada turno","Ogni turno"):n+T(" tours"," turns"))).ToArray();
                    Choose(L("Frequency","Häufigkeit","Fréquence","Frecuencia","Frequenza"),periods,Read(51,2),n=>Apply(51,n.ToString("X2")),Tip("frequency"));
                    if(Read(50)==2){
                        string[] names=L("Blue|Red|Bowser|Mushroom|Battle|Fortune|Warp","Blau|Rot|Bowser|Pilz|Kampf|Glück|Teleport","Bleue|Rouge|Bowser|Champignon|Bataille|Fortune|Téléportation","Azul|Roja|Bowser|Champiñón|Batalla|Fortuna|Teletransporte","Blu|Rossa|Bowser|Fungo|Battaglia|Fortuna|Teletrasporto").Split('|');
                        for(int j=0;j<7;j++)Weight(53,7,j,names[j]);
                        Choose(L("Repeat limit","Wiederholungslimit","Limite de répétitions","Límite de repetición","Limite ripetizioni"),new[]{"∞","1","2","3","4","5"},Read(67),n=>Apply(67,n.ToString()),Tip("limit"));
                    }
                }
            }else if(i==4){
                var names=L("Stars|Shop prices|Blue spaces|Red spaces","Sterne|Ladenpreise|Blaue Felder|Rote Felder","Prix des étoiles|Prix en boutique|Gains des cases bleues|Pertes des cases rouges","Estrellas|Precios de tienda|Casillas azules|Casillas rojas","Stelle|Prezzi negozio|Caselle blu|Caselle rosse").Split('|');
                string rangeHint=L("Overrides the default. Set equal limits for a fixed amount.","Gleiche Grenzen ergeben einen festen Betrag.","Remplace le réglage de base. Choisis deux valeurs identiques pour un montant fixe.","Usa dos límites iguales para fijar el importe.","Usa due limiti uguali per un importo fisso.");
                for(int r=0;r<4;r++){
                    int pos=68+4*r,low=r==1?5:1,high=r>=2?49:99;
                    int min=Read(pos,2),max=Read(pos+2,2);
                    string preset=new[]{"1414","051E","0106","0303"}[r];
                    SwitchList(names[r],min>0,on=>Apply(pos,on?preset:"0000"),rangeHint,review);
                    if(min==0)continue;
                    var values=Enumerable.Range(low,high-low+1).Select(n=>n.ToString()).ToArray();
                    Choose("   "+L("Minimum","Minimum","Minimum","Mínimo","Minimo"),values,min-low,n=>Apply(pos,(n+low).ToString("X2")+Math.Max(max,n+low).ToString("X2")),rangeHint);
                    Choose("   "+L("Maximum","Maximum","Maximum","Máximo","Massimo"),values,max-low,n=>Apply(pos,Math.Min(min,n+low).ToString("X2")+(n+low).ToString("X2")),rangeHint);
                }
                Choose(L("Battle stake","Kampfeinsatz","Mise des batailles","Apuesta de batalla","Posta battaglia"),
                    new[]{original[0],"5","10","20","30","50"},Read(89),n=>Apply(89,n.ToString()),L("Coins per player, up to their balance.","Münzen pro Spieler, höchstens das Guthaben.","Mise par joueur, dans la limite de ses pièces.","Monedas por jugador, hasta su saldo.","Monete per giocatore, fino al saldo disponibile."));
                if(!review)Add(L("Reset economy","Wirtschaft zurücksetzen","Réinitialiser l’économie","Restablecer economía","Ripristina economia"),"",rangeHint,()=>{Apply(68,UltimateId(mixSeed)[68..84]+id[84..89]+"00000");index=sectionIndex;});
                Choose(L("Boo · coins","Buu · Münzen","Boo · pièces","Boo · monedas","Boo · monete"),Enumerable.Range(1,9).Select(n=>n.ToString()).Prepend("5–9").ToArray(),Read(90,2),n=>Apply(90,n.ToString("X2")),detail:n=>Tip(n==0?"boo0":"boo1"));
                Choose(L("Boo · star","Buu · Stern","Boo · étoile","Boo · estrella","Boo · stella"),Enumerable.Range(10,90).Select(n=>n.ToString()).Prepend("50–99").ToArray(),Math.Max(0,Read(92,2)-9),n=>Apply(92,(n==0?0:n+9).ToString("X2")),detail:n=>Tip(n==0?"boo0":"boo1"));
            }else if(i==5){
                var startHint=L("Only when a new game starts.","Nur beim Spielstart.","Uniquement au début d’une nouvelle partie.","Solo al empezar una partida.","Solo all’inizio di una partita.");
                Choose(L("Starting coins","Startmünzen","Pièces de départ","Monedas iniciales","Monete iniziali"),Enumerable.Range(0,100).Select(n=>n.ToString()).ToArray(),Read(84,2),n=>Apply(84,n.ToString("X2")),startHint);
                var items=new[]{L("Empty","Leer","Vide","Vacío","Vuoto"),L("Random","Zufällig","Aléatoire","Aleatorio","Casuale")}.Concat(itemNames[uiLanguage]).ToArray();
                for(int j=0;j<3;j++){
                    int pos=86+j,current=Read(pos);
                    Choose(L("Item","Gegenstand","Objet","Objeto","Oggetto")+" "+(j+1),items,current>=14?15-current:current+2,
                        n=>Apply(pos,(n<2?15-n:n-2).ToString("X")),startHint);
                }
            }else if(i==6){
                void Mask(int pos,int width,string name,string[] values){
                    int mask=Read(pos,width);
                    for(int j=0;j<values.Length;j++){
                        int bit=1<<j;
                        SwitchList(name+" · "+values[j],(mask&bit)!=0,v=>Apply(pos,(mask^bit).ToString("X"+width)),Tip("pool"),review);
                    }
                }
                Mask(94,2,L("Star slot","Sternplatz","Emplacement étoile","Lugar estrella","Posizione stella"),Enumerable.Range(1,8).Select(n=>n.ToString()).ToArray());
                Mask(96,1,"Bowser",L("Minigame|Shuffle|Revolution|Suit","Minispiel|Tausch|Revolution|Anzug","Mini-jeu|Mélange|Révolution|Costume","Minijuego|Mezcla|Revolución|Traje","Minigioco|Scambio|Rivoluzione|Costume").Split('|'));
                Mask(97,2,L("Fortune","Glück","Fortune","Fortuna","Fortuna"),L("Swap coins|1 star|20 coins|Swap all|2 stars|Swap stars","Münztausch|1 Stern|20 Münzen|Alles tauschen|2 Sterne|Sterntausch","Échange de pièces|1 étoile|20 pièces|Tout échanger|2 étoiles|Échange d’étoiles","Intercambiar monedas|1 estrella|20 monedas|Cambiar todo|2 estrellas|Intercambiar estrellas","Scambio monete|1 stella|20 monete|Scambia tutto|2 stelle|Scambio stelle").Split('|'));
                Mask(99,1,L("Last 5","Letzte 5","Derniers tours","Últimos 5","Ultimi 5"),L("Coin bonus|Bowser|Fortune|Free stars","Münzbonus|Bowser|Glück|Gratissterne","Bonus de pièces|Bowser|Fortune|Étoiles gratuites","Monedas extra|Bowser|Fortuna|Estrellas gratis","Monete extra|Bowser|Fortuna|Stelle gratis").Split('|'));
            }else if(i==7 || i==8){
                int pos=i==7?100:104,mask=Read(pos,4);
                if(i==8)Choose(L("Lottery item","Lotteriepreis","Objet de loterie","Premio de lotería","Premio lotteria"),new[]{original[0],itemNames[uiLanguage][2],itemNames[uiLanguage][3],L("All items","Alle Items","Tous les objets","Todos los objetos","Tutti gli oggetti")},Read(108),n=>Apply(108,n.ToString()),detail:n=>Tip("lottery"+(n==2?1:n)));
                for(int j=0;j<14;j++){
                    if(j==(i==7?10:13))continue;
                    int bit=1<<j;
                    SwitchList(itemNames[uiLanguage][j],(mask&bit)!=0,v=>Apply(pos,(mask^bit).ToString("X4")),Tip(i==7?"stock":"bag"),review);
                }
            }else if(i==9){
                SwitchList(L("Allow repeats","Wiederholungen","Autoriser les répétitions","Permitir repeticiones","Consenti ripetizioni"),Read(125)>0,v=>Apply(125,v?"1":"0"),Tip("repeats"),review);
                Choose(L("Win reward","Siegprämie","Gain de victoire","Premio por victoria","Premio vittoria"),original.Concat(Enumerable.Range(1,99).Select(n=>n.ToString())).Append("10–30").ToArray(),Read(126,2),n=>Apply(126,n.ToString("X2")),L("Replaces the usual 10 coins.","Ersetzt die üblichen 10 Münzen.","Remplace le gain habituel de 10 pièces.","Sustituye las 10 monedas habituales.","Sostituisce le solite 10 monete."),n=>n==100?Tip("victory"):L("Base coins for a standard win.","Grundgewinn bei einem Sieg.","Gain de base pour une victoire normale.","Monedas base por victoria.","Monete base per una vittoria."));
                Choose(L("Battle chance","Kampfchance","Probabilité de bataille","Probabilidad de batalla","Probabilità di battaglia"),new[]{"0 %","25 %","50 %","75 %","100 %"},Read(128),n=>Apply(128,n.ToString()),L("Otherwise the space awards blue coins.","Sonst gilt das blaue Feld.","Sinon, gain d’une case bleue.","En otro caso se aplica la casilla azul.","Altrimenti vale la casella blu."));
                foreach(var m in Mini.All.Where(m=>m.Type is 0 or 1 or 2 or 4).OrderBy(m=>m.Type)){
                    int pos=109+(m.Id-401)/4,bit=1<<((m.Id-401)%4);
                    SwitchList(new[]{"4P","1v3","2v2","",L("Battle","Kampf","Bataille","Batalla","Battaglia")}[m.Type]+" · "+MiniTitle(m),(Read(pos)&bit)==0,v=>Apply(pos,(Read(pos)^bit).ToString("X")),Tip("minigame"),review);
                }
            }else if(i==10){
                int mask=Read(129),count=Read(130);
                int Pop(int n)=>System.Numerics.BitOperations.PopCount((uint)n);
                Choose(L("Maximum","Maximum","Maximum","Máximo","Massimo"),Enumerable.Range(0,Pop(mask)+1).Select(n=>n.ToString()).ToArray(),count,n=>Apply(130,n.ToString()),Tip("bonus"));
                SwitchList(L("Shuffle categories","Kategorien mischen","Mélanger les catégories","Mezclar categorías","Mescola categorie"),Read(131)>0,v=>Apply(131,v?"1":"0"),Tip("shuffle"),review);
                var names=L("Minigames|Coins|Happening spaces","Minispiele|Münzen|Ereignisfelder","Mini-jeux|Pièces|Cases événement","Minijuegos|Monedas|Casillas de evento","Minigiochi|Monete|Caselle evento").Split('|');
                for(int j=0;j<3;j++){
                    int bit=1<<j,next=mask^bit;
                    SwitchList(names[j],(mask&bit)!=0,v=>Apply(129,next.ToString()+Math.Min(count,Pop(next))),Tip("bonus"),review);
                }
            }else Presets();
            if(!review && i<11 && i!=4){
                Add(L("Reset section","Bereich zurücksetzen","Réinitialiser la section","Restablecer sección","Ripristina sezione"),"",groups[i],()=>{
                    var ranges=new (int pos,int len)[]{(1,9),(14,2),(19,31),(50,18),(68,16),(84,5),(94,6),(100,4),(104,5),(109,20),(129,3)};
                    var (pos,len)=ranges[group];
                    var defaults=UltimateId(mixSeed);
                    Apply(pos,defaults.Substring(pos,len));
                    mixFlags=ModesConfig.MixFlags(mode);index=sectionIndex;
                });
            }
            sectionEnd=rows.Count;
        }
    }
    static readonly string[][] itemNames={
        "Mini Mushroom|Mega Mushroom|Super Mini|Super Mega|Mini-Mega Hammer|Warp Pipe|Swap Card|Sparky Sticker|Gaddlight|Chomp Call|Bowser Suit|Boo’s Crystal Ball|Magic Lamp|Item Bag".Split('|'),
        "Mini-Pilz|Mega-Pilz|Super-Mini|Super-Mega|Mini-Mega-Hammer|Warp-Röhre|Tauschkarte|Elektrofalle|Taschenlampe|Kettenhund|Bowser-Anzug|Buu Huu-Kugel|Wunderlampe|Item-Beutel".Split('|'),
        "Mini Champignon|Méga Champignon|Super Mini|Super Méga|Marteau Mini-Méga|Tuyau|Carte d’échange|Piège électrique|Lampe torche|Appel de Chomp|Costume de Bowser|Boule de cristal de Boo|Lampe magique|Sac à objets".Split('|'),
        "Minichampiñón|Megachampiñón|Supermini|Supermega|Martillo Mini-Mega|Tubería|Carta de cambio|Trampa eléctrica|Linterna|Llamada Chomp|Traje de Bowser|Bola de Boo|Lámpara mágica|Bolsa de objetos".Split('|'),
        "Minifungo|Megafungo|Super mini|Super mega|Martello Mini-Mega|Tubo|Carta scambio|Trappola elettrica|Torcia|Chiamata Chomp|Tuta Bowser|Sfera di Boo|Lampada magica|Borsa oggetti".Split('|')
    };
}
