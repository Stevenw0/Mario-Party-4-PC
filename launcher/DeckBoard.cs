using System;

sealed partial class Deck {
    const int TileWidth=310, TileHeight=205;
    static (int x,int y) Tile(int i)=>(51+334*(i%3),143+232*(i/3));

    static void Star(DeckCanvas c,int x,int y,int r,int color,int points=5){
        var path=new (int,int)[points*2];
        for(int i=0;i<path.Length;i++){
            double a=i*Math.PI/points, size=i%2==0?r:r*(points==4?.31:.51);
            path[i]=(x+(int)Math.Round(Math.Sin(a)*size),y-(int)Math.Round(Math.Cos(a)*size));
        }
        c.Polygon(color,path);
    }
    void PartySky(DeckCanvas c){
        int shade=light?0xDCEEFF:0x202E62;
        for(int y=0;y<602;y+=36)
            for(int x=(y/36%2)*36;x<=1080;x+=72)
                c.Polygon(shade,(x,y-14),(x+14,y),(x,y+14),(x-14,y));
        int[] confetti={0xFF5985,0xFFC943,0x4CDECE,0x9278FC};
        for(int i=0;i<42;i++){
            int x=(i*173+19)%1080,y=(i*103+15)%585;
            if(x>38 && x<1042 && (page!="home" || y>117 || x<320 || x>780))continue;
            int k=confetti[i%4];
            if(i%3==0)Star(c,x,y,9,k,4);
            else c.Polygon(k,(x,y),(x+5,y-3),(x+10,y+7),(x+5,y+10));
        }
    }
    void PartyHeader(DeckCanvas c,bool home){
        int ink=light?0x162853:0xFFFFFF;
        int top=home?36:20;
        string regionName=European?"EU  ·  "+GameDisc.Languages[GameDisc.Language(settings)]:
            region=="USA"?"USA  ·  English":home?T("Choisir un disque","Select disc"):T("Aucun disque","No disc");
        string pad=pads.Count==0?T("Clavier + souris","Keyboard + mouse"):pads.Count+"  "+T("manette(s)","gamepad(s)");
        c.Box(51,top,205,36,light?0xFFFFFF:0x30447E,18);
        c.Box(67,top+12,12,12,region==""?0xFF9556:0x22CB97,6);
        c.Text(regionName,89,top+7,16,ink,158,true);
        c.Text(pad,1028,top+6,17,ink,256,true,1);
        if(!home)return;
        // Layered lettering keeps the title legible on either colour scheme.
        void Word(string word,int x,int y,int color){
            foreach(var (dx,dy) in new[]{(-3,0),(3,0),(0,-3),(0,4),(1,6)})
                c.Text(word,x+dx,y+dy,51,0x101946,255,true);
            c.Text(word,x,y,51,color,255,true);
        }
        Word("MARIO",340,14,0xFFDA4A);
        Word("PARTY",522,14,0xFFFFFF);
        Word("4",697,14,0xFF7296);
        Star(c,313,49,15,0xFED855);
        Star(c,760,49,15,0xFED855);
        c.Text(T("ÉDITION PC","PC EDITION"),540,87,16,ink,300,true,2);
    }
    void HomeBoard(DeckCanvas c){
        PartyHeader(c,true);
        int[] colors={0xE73E64,0x2868D6,0x0C9985,0xEE8128,0x8450D2,0x287EA6};
        int[] shades={0xC62850,0x2053BE,0x087F77,0xD7651A,0x673AB4,0x1C6894};
        int focus=packAccent??0xFFDF4A;
        for(int i=0;i<6;i++){
            var (x,y)=Tile(i);
            bool active=index==i;
            int edge=active?focus:light?0xFFFFFF:0x4A5E93;
            c.Box(x-4,y+4,318,212,light?0xAEC5E0:0x0C1639,28);
            if(active)c.Box(x-7,y-7,324,219,0xFFFFFF,30);
            c.Box(x-4,y-4,318,213,edge,26);
            c.Box(x,y,310,205,active?0xFFF6CF:light?0xFFFFFF:0x293970,22);
            c.Box(x,y,310,114,colors[i],22);
            c.Box(x,y+88,310,26,colors[i]);
            for(int j=0;j<4;j++){
                int a=x+12+j*71;
                c.Polygon(shades[i],(a,y+114),(a+36,y+114),(a+84,y+35),(a+48,y+35));
            }
            c.Box(x+16,y+14,37,24,shades[i],12);
            c.Text("0"+(i+1),x+34,y+16,14,0xFFFFFF,32,true,2);
            Star(c,x+73,y+72,9,0xFFFFFF,4);
            Star(c,x+244,y+41,13,0xFFEC98,4);
            Star(c,x+264,y+74,5,0xFFFFFF,4);
            TileIcon(c,i,x+155,y+56,shades[i]);
            int ink=active||light?0x162451:0xFFFFFF;
            c.Text(rows[i].Label,x+155,y+124,27,ink,286,true,2);
            c.Text(rows[i].Hint,x+155,y+165,15,active||light?0x3D4964:0xD0DDFB,290,false,2);
            if(active){
                c.Box(x+256,y+14,38,38,0x132257,19);
                c.Box(x+258,y+13,34,34,focus,17);
                c.Text("A",x+275,y+15,21,0x132257,30,true,2);
            }
        }
    }
    static void TileIcon(DeckCanvas c,int i,int x,int y,int shadow){
        const int navy=0x1E2857,white=0xFFFFFF,gold=0xFFDE54,amber=0xEC9326;
        void Dot(int a,int b,int r,int color)=>c.Box(x+a-r,y+b-r,r*2,r*2,color,r);
        void Bar(int a,int b,int w,int h,int color,int r=4)=>c.Box(x+a,y+b,w,h,color,r);
        void Pawn(int a,int b,int color){
            Bar(a-20,b+25,40,13,shadow,6);
            Bar(a-12,b-3,24,34,navy,10);Bar(a-9,b-2,18,30,color,8);
            Bar(a-20,b+19,40,14,navy,7);Bar(a-17,b+21,34,9,color);
            Dot(a,b-10,18,navy);Dot(a,b-10,15,color);Dot(a-5,b-16,4,white);
        }
        switch(i){
        case 0:
            Bar(-48,-34,72,74,shadow,14);Bar(-48,-40,72,72,navy,14);
            Bar(-45,-37,66,66,white,12);
            for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)Dot(-12+17*j,-4+17*k,6,navy);
            Dot(-12,-4,7,0xEB4263);Pawn(33,7,gold);break;
        case 1:
            for(int j=-2;j<=2;j++)Dot(10*j,5,3,white);
            Pawn(-35,3,gold);Pawn(35,3,0x64F3D0);
            Star(c,x,y-24,18,navy);Star(c,x,y-24,14,white);break;
        case 2:
            Bar(-53,-17,106,58,shadow,27);Bar(-54,-24,108,58,navy,27);
            Bar(-50,-20,100,50,white,24);Bar(-38,0,26,9,navy);Bar(-30,-9,10,27,navy);
            Dot(18,9,8,0xFF4F69);Dot(33,-3,8,0x3A65DD);
            Bar(-5,-36,10,17,navy);Star(c,x,y-34,12,gold);break;
        case 3:
            foreach(int side in new[]{-1,1}){
                Dot(side*26,-14,21,gold);Dot(side*26,-14,13,shadow);
            }
            Bar(-7,1,14,32,amber);Bar(-28,-39,56,55,amber,26);
            Bar(-28,-40,56,49,gold,23);Bar(-31,-41,62,10,0xFFF1A2);
            Star(c,x,y-13,15,0xC97417);Bar(-24,23,48,17,navy,6);Bar(-12,27,24,7,gold);break;
        case 4:
            for(int j=0;j<3;j++){
                int h=new[]{37,57,27}[j],a=j*34-49;
                Bar(a,42-h,30,h,shadow);Bar(a,37-h,30,h,j==1?gold:white,6);
                Bar(a,37-h,30,7,j==1?0xFFF2A5:0xB9CBFF);
            }
            Star(c,x,y-34,15,gold);break;
        default:
            for(int j=0;j<8;j++){
                double angle=j*Math.PI/4;
                Bar((int)(34*Math.Cos(angle))-9,(int)(34*Math.Sin(angle))-9,18,18,white,5);
            }
            Dot(0,0,36,white);Dot(0,0,23,navy);Dot(0,0,17,shadow);Dot(0,0,10,gold);break;
        }
    }
}
