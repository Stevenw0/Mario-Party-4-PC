using System.Collections.Generic;
using System;
using System.Linq;
using System.IO;

sealed partial class Deck {
    const string keys="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.-_:/\\|@+=,?";
    string KeyLabel(int i)=>i<48?(upper?keys[i]:char.ToLowerInvariant(keys[i])).ToString():
        i switch{48=>"Aa",49=>T("Espace","Space"),50=>T("Effacer","Delete"),51=>T("Coller","Paste"),52=>T("Vider","Clear"),_=>"OK"};
    static readonly (int x,int y,int w,int h) miniButton=(705,515,302,52);
    void Input(string key){
        if(drop!=null){DropInput(key);return;}
        if(key=="start")key=editing==null && confirm==null && Preview()!=null?"quickMini":"ok";
        if(key=="quickMini"){
            if(editing!=null || confirm!=null || job!=null || Preview() is not Mini selected)return;
            dirty=true;message="";
            StartSingleMini(selected);
            if(!exit)Rebuild();
            return;
        }
        dirty=true;message="";
        if(key=="back"){Back();return;}
        if(confirm!=null){
            if(key=="ok"){var run=confirm;confirm=null;run();if(!exit)Rebuild();}
            return;
        }
        if(editing!=null){
            switch(key){
                case "up":keyboard=keyboard>=48?(keyboard-48)*2+36:keyboard<12?48+keyboard/2:keyboard-12;break;
                case "down":keyboard=keyboard>=48?(keyboard-48)*2:keyboard>=36?48+(keyboard-36)/2:keyboard+12;break;
                case "left":keyboard=Cycle(keyboard,-1,54);break;
                case "right":keyboard=Cycle(keyboard,1,54);break;
                case "erase":if(buffer.Length>0)buffer=buffer[..Math.Max(0,buffer.Length-(char.IsLowSurrogate(buffer[^1])?2:1))];break;
                case "paste":Append(Clipboard().Trim());break;
                case "ok":
                    switch(keyboard){
                        case 48:upper=!upper;break;
                        case 49:Append(" ");break;
                        case 50:Input("erase");break;
                        case 51:Input("paste");break;
                        case 52:buffer="";break;
                        case 53:FinishEdit();break;
                        default:Append(KeyLabel(keyboard));break;
                    }
                    break;
            }
            return;
        }
        if(page=="home" && key is "previous" or "next"){
            index=Cycle(index,key=="previous"?-1:1,rows.Count);return;
        }
        if(page=="home" && key is "left" or "right" or "up" or "down"){
            index=key is "up" or "down" ? (index+3)%6 : index/3*3+Cycle(index%3,key=="left"?-1:1,3);
            return;
        }
        if(key=="copy"){Copy();return;}
        if(key=="paste" && page=="join"){invite=Clipboard().Trim();if(invite.Length>512)invite="";Rebuild();return;}
        if(key=="up" || key=="down"){
            index=Cycle(index,key=="up"?-1:1,rows.Count);Scroll();return;
        }
        if(key=="left" || key=="right"){
            int d=key=="left"?-1:1;
            if(rows[index].Adjust==null){index=Math.Clamp(index+d*7,0,rows.Count-1);Scroll();return;}
            rows[index].Adjust(d);
        }else if(key=="ok")rows[index].Run();
        if(!exit)Rebuild();
    }
    void Click(int x,int y){
        if(drop!=null){
            if(x>=229 && x<647 && y>=DropY && y<DropY+Visible*48){cursor=top+(y-DropY)/48;DropInput("ok");}
            else DropInput(y>=610 && x>840?"ok":"back");
            return;
        }
        if(y>=610 && x<220){Input("back");return;}
        if(confirm!=null){
            if(y>=370 && y<432 && x>=265 && x<815)Input(x<540?"back":"ok");
            return;
        }
        if(editing!=null){
            if(x<84 || x>=996 || y<207 || y>=557)return;
            int line=(y-207)/70;
            keyboard=line==4?48+(x-84)/152:line*12+(x-84)/76;
            Input("ok");return;
        }
        var b=miniButton;
        if(x>=b.x && x<b.x+b.w && y>=b.y && y<b.y+b.h && Preview()!=null){
            Input("quickMini");return;
        }
        if(y>=610 && x>840){Input("ok");return;}
        if(page=="home"){
            if(x is >=51 and <256 && y is >=36 and <72){
                ChooseDisc();return;
            }
            for(int i=0;i<rows.Count;i++){
                var (tx,ty)=Tile(i);
                if(x>=tx && x<tx+TileWidth && y>=ty && y<ty+TileHeight){
                    index=i;Input("ok");return;
                }
            }
            return;
        }
        if(x<52||x>655||y<128||y>=590)return;
        int n=first+(y-128)/66;
        if(n>=rows.Count)return;
        index=n;
        Input("ok");
    }
    void Draw(DeckCanvas c){
        int bg=light?0xEBF6FF:0x182451, panel=light?0xFFFFFF:0x293970;
        int ink=light?0x14203B:0xF5F8FF,soft=light?0x455975:0xAABEDA,accent=light?0x224EA7:0xFFDF55;
        int mint=packAccent??0xFFDE58,dark=0x17224F,blue=packPanel??0x314CB9;
        if(!light)accent=packAccent??accent;
        c.Box(0,0,1080,680,bg);
        void Text(string s,int x,int y,int z,int col,int max=1000,bool bold=false,int align=0)=>c.Text(s,x,y,z,col,max,bold,align);
        void Wrap(string text,int x,int y,int size,int color,int chars,int max,int width){
            string remaining=text??"";
            for(int i=0;i<max && remaining.Length>0;i++){
                int n=Math.Min(chars,remaining.Length);
                if(n<remaining.Length && i<max-1){
                    int space=remaining.LastIndexOf(' ',n-1,n);
                    if(space>chars/2)n=space;
                }
                if(i==max-1)n=remaining.Length;
                Text(remaining[..n],x,y,size,color,width);
                remaining=remaining[n..].TrimStart();y+=size+7;
            }
        }
        void Die(int x,int y,int side,int face,int fill,int spot){
            c.Box(x,y+6,side,side,0x162E79,side/5);
            c.Box(x,y,side,side,fill,side/5);
            int dot=side/6;
            void Pip(int u,int v)=>c.Box(x+u*side/4-dot/2,y+v*side/4-dot/2,dot,dot,spot,dot/2);
            if(face%2==1)Pip(2,2);
            if(face>=2){Pip(1,1);Pip(3,3);}
            if(face>=4){Pip(3,1);Pip(1,3);}
        }
        PartySky(c);
        if(page=="home"){
            HomeBoard(c);
        }else{
        PartyHeader(c,false);
        bool inside=InSection(index);
        if(inside)Text(page is "rules" or "review"?rows[sectionIndex].Label:title+"  ·  "+rows[sectionIndex].Label,51,71,29,ink,478,true);
        else Text(title,51,67,38,ink,478,true);
        // Keep the frame aligned with the visible part of the expanded group.
        int start=Math.Max(first,sectionIndex),end=Math.Min(first+7,sectionEnd);
        if(start<end){
            int y=128+(start-first)*66-6,h=(end-start)*66+4;
            c.Box(44,y,614,h,0xFFDE58,20);
            c.Box(48,y+4,606,h-8,bg,16);
        }
        Text($"{index+1:00}   /   {rows.Count:00}",646,84,17,soft,152,true,1);
        for(int i=first;i<Math.Min(first+7,rows.Count);i++){
            int y=128+(i-first)*66;
            bool on=i==index;
            var row=rows[i];
            c.Box(52,y,598,58,on?mint:panel,14);
            bool disabled=row.Value=="—" && !choices.ContainsKey(i);
            Text(row.Label,75,y+14,21,on?dark:disabled?soft:ink,row.Value==""?506:320,true);

            Text(row.Value,604,y+16,18,on?dark:soft,196,true,1);
            if(!disabled && row.Value is not ("+" or "−"))Text(choices.ContainsKey(i)?"⌄":"›",627,y+8,28,on?dark:soft,24,true,2);
        }
        if(rows.Count>7){
            c.Box(666,128,4,454,panel,2);
            c.Box(666,128+first*454/rows.Count,4,7*454/rows.Count,accent,2);
        }
        c.Box(684,128,344,454,panel,20);
        c.Box(684,128,344,212,blue,20);
        c.Box(705,147,301,174,0x3154C6,18);
        for(int i=0;i<8;i++)for(int j=0;j<4;j++)c.Box(722+i*37,168+j*42,5,5,0x5979DD,2);
        Die(740,176,112,5,0xFAFAFF,0x2643A6);Die(866,214,78,3,mint,dark);
        var preview=Preview();
        if(preview==null)Text(page=="session"?T("ÉTAT DU SALON","SESSION STATUS"):T("SÉLECTION","SELECTION"),708,362,14,accent,291,true);
        bool modeList=choices.TryGetValue(index,out var menu) && menu.Describe!=null;
        string heading=modeList && (page is "host" or "local") && rows[index].Label==T("Règles","Rules")?(drop==null?rows[index].Value:drop.Labels[cursor]):rows[index].Label;
        Text(heading,708,preview==null?(drop==null?390:380):350,23,ink,294,true);
        if(drop!=null && drop.Describe!=null && heading!=drop.Labels[cursor])Text(drop.Labels[cursor],708,preview==null?410:372,14,mint,294,true);
        string info=drop?.Describe?.Invoke(cursor)??rows[index].Hint;
        if(page=="session" && status!="" && rows[index].Hint=="")info=status;
        if(info=="")info=rows[index].Value!=""?rows[index].Value:T("Validez pour continuer.","Confirm to continue.");
        if(preview==null)Wrap(info,708,drop==null?433:438,16,soft,30,6,292);
        else Wrap(info,708,386,16,soft,31,5,292);
        if((page=="browser" && index<found.Length) || page=="password"){
            var infoRow=(page=="password"?selectedRoom:found[index]).Info;
            c.Box(684,128,344,212,blue,20);
            Text(infoRow.Name,708,151,25,0xffffff,295,true);
            Text(infoRow.Joined+" / "+infoRow.Capacity+" PC",708,199,21,mint,286,true);
            Text(infoRow.Language<0?"USA":"EU · "+GameDisc.Languages[infoRow.Language],708,238,18,0xffffff,282,true);
            Wrap(RulesTitle(infoRow.Rules),708,275,16,0xffffff,30,2,290);
        }
        if(page=="session" && room!=null && (room.Waiting || room.CheckingSeats || room.LastTurn>0)){
            c.Box(684,128,344,212,blue,20);
            Text(room.RoomName,708,149,25,0xffffff,296,true);
            if(room.Waiting || room.CheckingSeats){
                Text(room.LobbyGame,708,195,19,0xffffff,295,true);
                Text(room.DiscLabel+" · "+room.PlayerCount+T(" joueurs"," players"),708,228,17,mint,295,true);
                Wrap(RulesTitle(room.Rules),708,261,17,0xffffff,29,2,295);
            }else Wrap(status,708,197,17,0xffffff,29,4,295);
            if(room.LastSaved>0)Text(T("Sauvegarde · tour ","Saved turn ")+room.LastSaved,708,300,17,mint,295,true);
        }
        if(page=="standings" && cup!=null){
            c.Box(684,128,344,212,blue,20);
            string count=cup.Kind==2?$"{cup.Limit} {Unit(cup.Metric)}":cup.Kind==1?$"{cup.Round}":$"{cup.Round} / {cup.Limit}";
            Text(cup.Kind==2?T("OBJECTIF","GOAL"):T("MANCHES JOUÉES","ROUNDS PLAYED"),706,147,15,mint,298,true);
            Text(count,706,170,28,0xffffff,300,true);
            Text(cup.Done?(cup.Winners.Length>1?T("ÉGALITÉ","TIE"):T("VICTOIRE","WINNER")):MiniTitle(cup.Next),706,219,18,mint,298,true);
            Wrap(cup.Done?FormatSeats(cup.Winners):Teams(),706,247,16,0xffffff,24,3,300);
        }
        var checkpoint=page=="turns"?previews.GetValueOrDefault(index):page=="save"?selectedSave:null;
        if(checkpoint!=null){
            c.Box(684,128,344,212,blue,20);
            Text(T("Personnage","Character"),708,141,16,mint,157,true);
            Text(T("Étoiles","Stars"),907,141,16,mint,80,true,1);
            Text(T("Pièces","Coins"),1004,141,16,mint,86,true,1);
            for(int i=0;i<4;i++){
                int y=176+i*39;
                Text(characters[checkpoint.Character(i)],708,y,19,0xffffff,155,true);
                Text(checkpoint.Stars(i).ToString(),907,y,19,0xffd669,80,true,1);
                Text(checkpoint.Coins(i).ToString(),1004,y,19,0xffffff,80,true,1);
            }
        }
        if(page=="save" && LoadPreview(selectedSave.Preview) is byte[] picture){
            c.Box(684,128,344,212,blue,20);
            c.Thumbnail(picture,700,174);
            Text(BoardName(selectedSave.Board),878,172,20,0xffffff,137,true);
            Text($"{selectedSave.Number}/{selectedSave.Limit}",878,211,22,mint,134,true);
            Text(selectedSave.Date.ToString("dd/MM HH:mm"),878,252,16,0xffffff,136);
        }
        if(preview!=null){
            var b=miniButton;
            c.Box(b.x,b.y+4,b.w,b.h,0x08796C,15);
            c.Box(b.x,b.y,b.w,b.h,0x54E9BE,15);
            c.Polygon(dark,(b.x+19,b.y+16),(b.x+19,b.y+36),(b.x+35,b.y+26));
            Text(StartGameLabel,b.x+47,b.y+11,21,dark,173,true);
            string hotkey=pads.Count==0?"F5":"START";
            c.Box(b.x+226,b.y+10,64,32,dark,9);
            Text(hotkey,b.x+258,b.y+16,14,0xFFFFFF,58,true,2);
            c.Box(684,128,344,212,blue,20);
            Text(Category(preview.Category),708,145,21,0xffffff,220,true);
            Text("#"+preview.Id,1004,149,16,mint,71,true,1);
            for(int i=0;i<preview.Slots;i++){
                int x=708+(i%2)*151,y=194+(i/2)*61;
                int team=preview.Category==2?i/2:preview.Category==1?Math.Min(i,1):i;
                int color=new[]{mint,0xFFC573,0xFF99AC,0xC6BCFF}[team];
                c.Box(x,y,142,50,0x152D77,11);
                c.Box(x+10,y+12,5,26,color,2);
                Text((i<humans?T("J","P")+(i+1):"CPU")+"  "+characters[cast[i]],x+23,y+14,16,color,112,true);
            }
            if(preview.Slots<=2)Text(Players(preview),708,262,18,0xffffff,284,true);
        }
        if(page=="session" && showCode && shared.Length>0){
            c.Box(52,355,598,223,panel,18);
            Text(T("INVITATION PRIVÉE","PRIVATE INVITATION"),75,374,15,accent,520,true);
            for(int i=0;i<shared.Length;i+=35)
                Text(shared.Substring(i,Math.Min(35,shared.Length-i)),75,405+i/35*25,17,ink,555,true);
        }
        if(page is "general" or "audio" or "display" or "input" && rows[index].Adjust!=null)Text(T("Gauche / droite pour régler","Left / right to adjust"),708,548,15,accent,295,true);
        if(SettingsArea=="display" && (page!="settings" || inside)){
            c.Box(684,128,344,212,blue,20);
            int preset=Math.Clamp((int?)settings["video.windowPreset"]??0,0,sizes.Length-1);
            int width=preset<3?192:preset>=12?296:preset is 6 or 9 or 10 or 11?230:256;
            int height=preset switch{12=>127,13=>125,14=>124,_=>144};
            int y0=218-height/2;
            c.Box(856-width/2,y0,width,height,0x0C1426,8);
            int modeValue=ReadDisplayInt("video.wideMode",settings.ContainsKey("video.lockAspectRatio")?1:0);
            bool locked=settings["video.lockAspectRatio"] is not System.Text.Json.Nodes.JsonValue v || !v.TryGetValue<bool>(out var enabled) || enabled;
            double aspect=(double)width/height;
            double r=!locked?aspect:modeValue==1?4d/3:TargetAspect switch{
                1=>16d/9,2=>1.6,0=>Math.Clamp(aspect,4d/3,16d/9),_=>TargetAspect/1000d};
            int active=Math.Min(width,(int)Math.Round(height*r)), activeH=Math.Min(height,(int)Math.Round(width/r));
            bool previewFilm=rows[index].Label==L("Movies","Filme","Vidéos","Vídeos","Filmati");
            int movie=previewFilm && locked && modeValue!=1?(drop==null?MovieMode:cursor):1;
            int movieW=movie==1?active:Math.Min(active,activeH*4/3);
            if(movie==2)c.Box(856-active/2+4,218-activeH/2+4,active-8,activeH-8,0x354570,5);
            c.Box(856-movieW/2+5,218-activeH/2+5,movieW-10,activeH-10,0x465FCA,5);
            Die(822,177,70,5,mint,dark);
            Text((bool?)settings["video.enableFullscreen"]==true?T("Plein écran","Fullscreen"):maximizeGame?L("Maximized","Maximiert","Maximisée","Maximizada","Massimizzata"):sizes[preset],856,301,17,0xffffff,300,true,2);
        }
        if(SettingsArea=="audio" && (page!="settings" || inside)){
            c.Box(684,128,344,212,blue,20);
            string[] audioKeys={"masterVolume","mainMusicVolume","subMusicVolume","soundEffectsVolume","fanfareVolume"};
            for(int i=0;i<5;i++){
                int level=Math.Clamp((int?)settings["audio."+audioKeys[i]]??(i==0?80:100),0,100);
                c.Box(736+52*i,163,32,118,0x162E79,9);
                if(level>0)c.Box(736+52*i,281-level,32,level,index==i+1+(page=="settings"?sectionIndex:0)?0xFFCE69:mint,9);
                Text(level.ToString(),752+i*52,292,15,0xFFFFFF,50,true,2);
            }
        }
        }
        if(editing!=null){
            c.Box(0,63,1080,544,bg);
            c.Box(48,77,984,520,panel,24);
            Text(editing,84,97,26,ink,760,true);
            Text($"{buffer.Length}/{limit}",988,105,16,soft,150,false,1);
            c.Box(84,145,904,48,bg,9);
            Text((editing==PasswordLabel?new string('•',buffer.Length):buffer.Length>32?"…"+buffer[^32..]:buffer)+"|",101,153,22,ink,868);
            for(int i=0;i<54;i++){
                int w=i>=48?152:76,x=84+(i>=48?i-48:i%12)*w,y=207+Math.Min(i/12,4)*70;
                bool selected=keyboard==i;
                c.Box(x,y,w-8,59,selected?mint:bg,11);
                Text(KeyLabel(i),x+w/2-4,y+15,21,selected?dark:ink,w-13,true,2);
            }
            Text(T("X   Effacer      Y   Coller      Entrée   Valider","X   Delete      Y   Paste      Enter   Confirm"),85,559,17,soft);
        }
        if(confirm!=null){
            c.Box(220,230,640,235,blue,24);
            Text(question,540,273,25,0xffffff,586,true,2);
            c.Box(265,370,254,58,0x1C3387,14);c.Box(560,370,254,58,mint,14);
            Text(T("B   Annuler","B   Cancel"),392,385,20,0xffffff,230,true,2);
            Text(T("A   Confirmer","A   Confirm"),687,385,20,dark,230,true,2);
        }
        if(drop!=null)DrawDrop(c,panel,ink,mint,dark,blue);
        c.Box(52,609,976,2,panel);
        Text(page=="home" && editing==null && confirm==null?T("B   Quitter","B   Quit"):T("B   Retour","B   Back"),54,631,19,soft,180,true);
        string notice=message!=""?message:page=="session"?room?.NetworkWarning??"":"";
        if(notice!="")Wrap(notice,220,617,16,light?0x9D4115:0xFFC573,62,2,620);
        else if(page=="home")Text(T("Flèches ou stick pour naviguer","Use the arrows or stick to move"),540,632,17,soft,600,true,2);
        else Text(T("Flèches   Naviguer       Gauche / droite   Modifier","Arrows   Navigate       Left / right   Adjust"),540,634,16,soft,615,false,2);
        Text(T("A   Valider","A   Confirm"),1026,631,19,accent,180,true,1);
    }
}
