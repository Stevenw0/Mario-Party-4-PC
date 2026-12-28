using System;
using System.IO;
using System.Linq;

enum GameFamily { Classic, Chaos, Ultimate }

// Preserve the exact wire ID: older saves and memory cards are keyed by this value.
readonly record struct BoardRules(GameFamily Family,int Interactions,int Interval,int Chance,int? Seed,int Mix,int? Turns,int Pace){
    public static BoardRules FromId(string id){
        if(!ModesConfig.Valid(id))throw new InvalidDataException("Invalid board rules");
        int bits=Convert.ToInt32(ModesConfig.Mask(id),16);
        return id[0] switch{
            'U' or 'K'=>new(id[0]=='U'?GameFamily.Ultimate:GameFamily.Chaos,bits,
                ModesConfig.Every(id),ModesConfig.Percent(id),ModesConfig.Seed(id),ModesConfig.MixFlags(id),
                id[16]=='0' && id[17]=='0'?null:ModesConfig.QuickTurns(id),ModesConfig.QuickPace(id)),
            'Q'=>new(GameFamily.Classic,0,1,0,null,0,ModesConfig.QuickTurns(id),ModesConfig.QuickPace(id)),
            'C'=>new(GameFamily.Classic,0,1,0,null,0,null,0),
            'R'=>new(GameFamily.Ultimate,0,1,0,ModesConfig.MixSeed(id),ModesConfig.MixFlags(id),null,0),
            'X'=>new(GameFamily.Chaos,bits,ModesConfig.Every(id),ModesConfig.Percent(id),ModesConfig.Seed(id),0,null,0),
            _=>new(GameFamily.Chaos,bits,1,100,null,0,null,0)
        };
    }
}

static class ModesConfig {
    public static readonly string[] Labels={
        "Boule de cristal · cible de Boo", // Orb
        "Maison de Boo · cible du vol", // House
        "Boo · type de vol", // Steal
        "Marteau · adversaire", // Hammer
        "Marteau · Mini ou Méga", // Size
        "Carte d’échange · adversaire", // Swap
        "Tuyau · adversaire", // Pipe
        "Case téléportation · destination", // Warp
        "Case Champignon · boîte", // Box
        "Sac · objets automatiques", // Bag
        "Goomba · roulette équitable sans paiement", // Wheel
        "Goomba · destination après le bonus", // Bonus
        "Boo · aiguillages du train", // Train
        "Grand Boo · type de vol après accord", // King
        "Toad · direction des tasses", // Cups
        "Toad · chemin de la fusée", // Rocket
        "Maskass · souhait et effet de la statue", // Wish
        "Koopa · banane avec le costume", // Banana
        "Koopa · quai du dauphin", // Dolphin
        "Bowser · objet détruit", // Fire
        "Bowser · ponts", // Bridge
        "Bataille · mini-jeu", // Battle
        "Fortune · participants et effet", // Fortune
        "Cinq derniers tours · roulette", // Final
    };
    public static string Plus(int bits,int every,int percent,int seed)=>
        $"X{bits:X6}{every:X1}{percent:X2}{seed:X4}";
    public static int Every(string mode)=>mode[7]-'0';
    public static int Percent(string mode)=>Convert.ToInt32(mode.Substring(8,2),16);
    public static int Seed(string mode)=>Convert.ToInt32(mode.Substring(10,4),16);
    public static readonly string[] MixLabels={"Prix en boutique","Stock en boutique","Emplacements des étoiles","Gains des cases bleues","Champignons et batailles","Catégories de mini-jeux"};
    public static string Mix(int flags,int key)=>$"R{flags:X2}{key:X4}";
    public static int MixFlags(string mode)=>Convert.ToInt32(mode.Substring(Extended(mode)?14:1,2),16);
    public static int MixSeed(string mode)=>Extended(mode)?Seed(mode):Convert.ToInt32(mode[3..],16);
    public static string Quick(int turns,int pace)=>FormattableString.Invariant($"Q{turns:D2}{pace}000");
    public static int QuickTurns(string id)=>Extended(id)?int.Parse(id.Substring(16,2)):(id[1]-'0')*10+id[2]-'0';
    public static int QuickPace(string id)=>id[Extended(id)?18:3]-'0';
    // 0 family, 1..13 Chaos, 14..15 mix, 16..18 turns/pace, 19..21 rewards,
    // 22..49 item weights, 50..52 layout/interval, 53..66 space weights, 67 run limit.
    public const int ExtendedLength=68;
    // Optional extension: 4 min/max pairs, starting coins, 3 item slots and battle stake.
    public const int EconomyLength=90;
    public const string EconomyDefaults="00000000000000000AFFF0";
    public static bool Extended(string id)=>(id?.Length==ExtendedLength && id[0] is 'K' or 'U') ||
        (id?.Length is EconomyLength or AdvancedLength && id[0]=='U');
    public const int AdvancedLength=132;
    public const string AdvancedDefaults="0532FFF3FF3BFF1FFF0"+"0000000000000000"+"0004730";
    static bool ValidAdvanced(string id){
        int R(int pos,int width=1)=>Convert.ToInt32(id.Substring(pos,width),16);
        int Bits(int pos,int width=1)=>System.Numerics.BitOperations.PopCount((uint)R(pos,width));
        if(R(90,2)>9 || R(92,2) is (>0 and <10) or >99 || Bits(94,2)<2 ||
            R(96)==0 || R(97,2) is <1 or >63 || R(99)==0 ||
            (R(100,4)&~0x3bff)!=0 || Bits(100,4)<5 || R(104,4) is <1 or >8191 ||
            R(108)>3 || R(125)>1 || R(126,2)>100 || R(128)>4 ||
            R(129)>7 || R(130)>Bits(129) || R(131)>1)return false;
        for(int i=0;i<64;i++)if((R(109+i/4)&(1<<(i%4)))!=0 &&
            !Mini.All.Any(m=>m.Id==401+i && m.Type is 0 or 1 or 2 or 4))return false;
        return Mini.All.Where(m=>m.Type is 0 or 1 or 2 or 4).GroupBy(m=>m.Type)
            .All(g=>g.Any(m=>(R(109+(m.Id-401)/4)&(1<<((m.Id-401)%4)))==0));
    }
    static bool ValidEconomy(string id){
        for(int offset=68;offset<84;offset+=4){
            int min=Convert.ToInt32(id.Substring(offset,2),16),max=Convert.ToInt32(id.Substring(offset+2,2),16);
            if(min==0 && max==0)continue;
            if(min<(offset==72?5:1) || max<min || max>(offset>=76?49:99))return false;
        }
        return Convert.ToInt32(id.Substring(84,2),16)<=99 && id[89]<='5';
    }
    static bool ValidExtended(string id){
        if(!id.Skip(1).All(char.IsAsciiHexDigitUpper) || Every(id) is <1 or >5 || Percent(id)>100 ||
            MixFlags(id)>63 || !id.Substring(16,3).All(char.IsAsciiDigit) ||
            (id.Substring(16,3)!="000" && (QuickTurns(id) is <5 or >50 || QuickPace(id)>2)))return false;
        if(id.Length==AdvancedLength && !ValidAdvanced(id))return false;
        if(id.Length>=EconomyLength && !ValidEconomy(id))return false;
        if(id[0]=='K')return MixFlags(id)==0 && id[19..]==new string('0',49);
        if(id[19]>'2' || id[20] is <'1' or >'3' || id[21]>'3' || id[50]>'2' ||
            Convert.ToInt32(id.Substring(51,2),16)>50 || id[67]>'5')return false;
        int CountWeights(int start,int count){
            int active=0;
            for(int i=0;i<count;i++){
                int weight=Convert.ToInt32(id.Substring(start+2*i,2),16);
                if(weight>100 || (start==22 && id[19]=='1' && weight!=1))return -1;
                if(weight>0)active++;
            }
            return active;
        }
        int available=CountWeights(22,14),spaces=CountWeights(53,7);
        if(available<0 || spaces<0)return false;
        if(id[19]!='0' && available<((id[21]&1)==0?id[20]-'0':1))return false;
        return id[50]!='2' || spaces>=(id[67]=='0'?1:2);
    }
    public static bool Valid(string mode)=> mode is "C" or "H" || Extended(mode) && ValidExtended(mode) ||
        (mode?.Length==7 && mode[0]=='Q' && char.IsAsciiDigit(mode[1]) && char.IsAsciiDigit(mode[2])
            && QuickTurns(mode) is >=5 and <=50 && QuickPace(mode) is >=0 and <=2 && mode[4..]=="000") ||
        (mode?.Length==14 && mode[0]=='X' && mode.Skip(1).All(c=>"0123456789ABCDEF".Contains(c))
            && Every(mode) is >=1 and <=5 && Percent(mode)<=100) ||
        (mode?.Length==7 && (mode[0]=='P' || (mode[0]=='R' && mode[1]<='3')) && mode.Skip(1).All(c=>"0123456789ABCDEF".Contains(c)));
    public static string Mask(string mode)=>mode switch{
        "C"=>"000000","H"=>"FFFFFF",_ when Valid(mode) && mode[0] is 'R' or 'Q'=>"000000",_ when Valid(mode)=>mode.Substring(1,6),
        _=>throw new InvalidDataException("Règles invalides")
    };
    public static string Title(string mode)=>mode switch{
        _ when Extended(mode) && Valid(mode)=>(mode[0]=='U'?"Ultimate Chaos":"Chaos")+" · #"+Seed(mode),
        _ when Valid(mode) && mode[0]=='Q'=>$"Partie rapide · {QuickTurns(mode)} tours · "+new[]{"Normal","Rapide","Express"}[QuickPace(mode)],
        "C"=>"Classique","H"=>"Chaos",_ when Valid(mode) && mode[0]=='X'=>$"Chaos+ · 1/{Every(mode)} · {Percent(mode)} % · #{Seed(mode)}",_ when Valid(mode) && mode[0]=='R'=>$"Randomizer · #{MixSeed(mode)} · {MixFlags(mode):X2}",_=>"Personnalisé · "+Mask(mode)
    };
    public static string Describe(string mode){
        int bits=Convert.ToInt32(Mask(mode),16);
        if(mode[0]=='Q')return Title(mode);
        if(mode[0]=='R')return Title(mode)+"\n"+string.Join("\n",MixLabels.Where((_,i)=>(MixFlags(mode)&(1<<i))!=0));
        return Title(mode)+"\n"+(bits==0?"Toutes les règles classiques.":
            string.Join("\n",Labels.Where((_,i)=>(bits & (1<<i))!=0)));
    }
    public static string Invitation(string invitation){
        var fields=invitation.Trim().Split('|');
        return fields.Length==7 && fields[0]==Room.Protocol && Valid(fields[6])?fields[6]:null;
    }
    public static string Last(string folder){
        try {
            var value=File.ReadAllText(Path.Combine(folder,"profile","mode.txt")).Trim();
            if(Valid(value))return value;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        return "C";
    }
    public static void Remember(string folder,string mode){
        if(!Valid(mode))throw new InvalidDataException("Règles invalides");
        var path=Path.Combine(folder,"profile","mode.txt");
        File.WriteAllText(path+".new",mode);
        File.Move(path+".new",path,true);
    }
}
