using System;
using System.Linq;
using System.Collections.Generic;

sealed partial class Deck {
    string section="";
    int sectionIndex,sectionEnd;
    bool InSection(int i)=>i>=sectionIndex && i<sectionEnd;
    sealed record Choices(string[] Labels,int Current,Action<int> Select,Func<int,string> Describe);
    readonly Dictionary<int,Choices> choices=new();
    Choices drop;
    int cursor,top;
    int Anchor=>128+(index-first)*66;
    bool Above=>Anchor>320;
    int Visible=>Math.Min(drop.Labels.Length,Math.Min(6,Math.Max(1,(Above?Anchor-132:580-Anchor-58)/48)));
    int DropY=>Above?Anchor-Visible*48-6:Anchor+64;

    void SwitchList(string label,bool value,Action<bool> apply,string hint="",bool readOnly=false){
        if(hint==Tip("event")){
            string Describe(int n)=>label+" · "+Tip(n==0?"normal":"event");
            if(readOnly)Add(label,On(value),Describe(value?1:0),()=>{});
            else SelectList(label,new[]{On(false),On(true)},value?1:0,n=>apply(n==1),hint,describe:Describe);
            return;
        }
        if(readOnly){Add(label,On(value),hint,()=>{});return;}
        SelectList(label,new[]{On(false),On(true)},value?1:0,n=>apply(n==1),hint);
    }
    void SelectList(string label,string[] labels,int current,Action<int> select,string hint="",string fallback="",Action<int> adjust=null,bool showValue=true,Func<int,string> describe=null){
        if(describe==null && hint!="")describe=_=>hint;
        if(current>=0 && describe!=null)hint=describe(current);
        var menu=new Choices(labels,current,select,describe);
        choices[rows.Count]=menu;
        Add(label,!showValue?"":current<0?fallback:labels[current],hint,()=>{
            drop=menu;
            cursor=Math.Max(0,current);
            top=Math.Clamp(cursor-2,0,labels.Length-Visible);
        },adjust??(d=>select(current<0?(d>0?0:labels.Length-1):Cycle(current,d,labels.Length))));
    }
    void DropInput(string key){
        dirty=true;
        if(key=="back"){drop=null;return;}
        if(key is "ok" or "start"){
            var menu=drop;drop=null;
            if(cursor!=menu.Current)menu.Select(cursor);
            Rebuild();return;
        }
        int delta=key switch{"up"=>-1,"down"=>1,"left"=>-1,"right"=>1,"previous"=>-Visible,"next"=>Visible,_=>0};
        cursor=Math.Abs(delta)==1?Cycle(cursor,delta,drop.Labels.Length):Math.Clamp(cursor+delta,0,drop.Labels.Length-1);
        top=Math.Clamp(top,cursor-Visible+1,cursor);
    }
    void Section(string label,string id,string hint){
        int pos=rows.Count;
        bool open=section==id;
        Add(label,open?"−":"+",hint,()=>{section=open?"":id;sectionIndex=index=pos;Rebuild();index=sectionIndex;Scroll();});
        if(!open)return;
        sectionIndex=pos;
        Settings(id);
        sectionEnd=rows.Count;
    }
    void DrawDrop(DeckCanvas c,int panel,int ink,int mint,int dark,int blue){
        int y=DropY;
        c.Box(224,y-5,428,Visible*48+10,blue,14);
        for(int i=0;i<Visible;i++){
            int n=top+i,cy=y+i*48;
            int color=n==cursor?dark:ink;
            c.Box(229,cy,418,48,n==cursor?mint:panel,8);
            if(n==drop.Current)c.Box(244,cy+19,10,10,color,5);
            c.Text(drop.Labels[n],266,cy+10,20,color,362,n==cursor,0);
        }
        if(drop.Labels.Length>Visible){
            int count=drop.Labels.Length;
            c.Box(640,y+top*Visible*48/count,4,Math.Max(8,Visible*Visible*48/count),ink,2);
        }
    }
}
