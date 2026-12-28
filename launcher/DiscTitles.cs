using System;
using System.IO;
using System.Buffers.Binary;
using System.Text;
using System.Collections.Generic;

// Read only the title bank on the player's European disc. No text is written to the profile.
static class DiscTitles {
    static int Word(byte[] b,int at){
        if(at<0 || at>b.Length-4)throw new InvalidDataException();
        return checked((int)BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(at)));
    }
    static string Decode(byte[] bank,int at){
        var text=new StringBuilder();
        for(int i=0;i<100 && at>=0 && at<bank.Length;i++){
            int b=bank[at++];
            if(b==0)return text.ToString().Trim();
            if(b==11)continue;
            if(b==30){at++;continue;}
            char letter=b switch{
                10 or 16=>' ',61=>'-',92=>'’',130=>',',133=>'.',
                146=>'Ö',148=>'ß',194=>'!',195=>'?',198=>'¿',199=>'¡',
                209=>'à',210=>'â',211=>'ä',213=>'è',214=>'é',215=>'ê',217=>'î',223=>'ü',
                224=>'á',226=>'í',228=>'ó',229=>'ú',230=>'ñ',
                >=48 and <=57 or >=65 and <=90 or >=97 and <=122=>(char)b,
                _=>'\0'
            };
            if(letter==0)return "";
            text.Append(letter);
        }
        return "";
    }
    // System order is English, German, French, Spanish, Italian.
    const string BankCodes="egfsi";
    internal static Dictionary<int,string> ReadTitles(string path,int language){
        if((uint)language>=BankCodes.Length)return new();
        var filename=Encoding.ASCII.GetBytes($"board_{BankCodes[language]}.dat\0");
        try{
            using var f=File.OpenRead(path);
            byte[] header=new byte[32768];
            f.ReadExactly(header);
            int block=0;
            if(header.AsSpan(0,4).SequenceEqual("CISO"u8)){
                block=BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(4));
                if(block<0x8000 || block>0x8000000 || header[8]!=1)return new();
            }
            byte[] Read(int offset,int size){
                if(offset<0 || size<1 || size>1048576)throw new InvalidDataException();
                byte[] result=new byte[size];
                for(int pos=0;pos<size;){
                    int logical=checked(offset+pos),count=size-pos;
                    long physical=logical;
                    if(block>0){
                        int idx=logical/block,inside=logical%block;
                        if(idx>=header.Length-8 || header[8+idx]!=1)throw new InvalidDataException();
                        int used=0;
                        for(int j=0;j<idx;j++)if(header[8+j]==1)used++;
                        physical=32768L+(long)used*block+inside;
                        count=Math.Min(count,block-inside);
                    }
                    f.Position=physical;
                    f.ReadExactly(result.AsSpan(pos,count));
                    pos+=count;
                }
                return result;
            }
            var boot=Read(0,0x42c);
            if(!boot.AsSpan(0,8).SequenceEqual("GMPP01\0\0"u8))return new();
            var fst=Read(Word(boot,0x424),Word(boot,0x428));
            int entries=Word(fst,8);
            if(entries>fst.Length/12)return new();
            for(int i=1;i<entries;i++){
                int entry=i*12;
                if(fst[entry]!=0)continue;
                int name=entries*12+Word(fst,entry);
                if(name>=fst.Length || !fst.AsSpan(name).StartsWith(filename))continue;
                var data=Read(Word(fst,entry+4),Word(fst,entry+8));
                int banks=Word(data,0),table=Word(data,4);
                if(banks>data.Length/4)return new();
                for(int j=0;j<banks-1;j++){
                    int key=Word(data,checked(table+4*j));
                    if((key>>16)!=0x17)continue;
                    int start=Word(data,4+4*(key&65535));
                    if(Word(data,start)<62)return new();
                    var names=new Dictionary<int,string>();
                    foreach(var game in Mini.All){
                        // No title slot for 452 or 454 in the PAL bank.
                        int slot=game.Id-400-(game.Id>452?1:0)-(game.Id>454?1:0);
                        int at=checked(start+Word(data,checked(start+4+4*slot)));
                        string title=Decode(data,at);
                        if(title.Length!=0)names.Add(game.Id,title);
                    }
                    return names;
                }
                break;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException or OverflowException or ArgumentException){}
        return new();
    }
}

sealed partial class Deck {
    Dictionary<int,string> cachedTitles;
    int titleLanguage=-1;
    // Tie a launcher override to the current game language. A change in the
    // game config outside the launcher must not leave the old titles pinned.
    int? titleOverrideFor;
    int TitleLanguage(){
        int gameLanguage=GameDisc.Language(settings);
        bool followLauncher=titleOverrideFor.HasValue
            ? titleOverrideFor.Value==gameLanguage
            : uiLanguage!=2 && gameLanguage==2; // Older English profiles inherited the French default.
        return followLauncher?uiLanguage:gameLanguage;
    }
    Dictionary<int,string> LocalTitles(){
        if(!European)return null;
        int language=TitleLanguage();
        if(cachedTitles==null || titleLanguage!=language){
            cachedTitles=DiscTitles.ReadTitles(disc,language);
            titleLanguage=language;
        }
        return cachedTitles;
    }
    string MiniTitle(Mini game){
        var titles=LocalTitles();
        return titles!=null && titles.TryGetValue(game.Id,out var name)?name:game.Name;
    }
}
