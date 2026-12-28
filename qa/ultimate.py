"""Run the actual board algorithms against a small deterministic board fixture."""
from pathlib import Path
import os, subprocess
root = Path(__file__).resolve().parents[1]
src = root / 'partyboard/src/game/board'
out = root / 'tests/ultimate-unit'
out.mkdir(parents=True, exist_ok=True)
def section(file, first, last):
    text = (src/file).read_text()
    return text[text.index(first):text.index(last, text.index(first))]
fixture = r"""
#include <assert.h>
#include <stdio.h>
#define QUICK_TEST
#define MIX_TEST
#include "quick.h"
#include "randomizer.h"
typedef struct {int type,link_cnt,link[5];} BoardSpace;
typedef signed char s8;
struct {int player_curr,turn,last5_effect;} GWSystem;
static BoardSpace spaceData[1][256];
int spaceCnt[1]={24};
int UltimateBoard(void){return PartyExtended(PartyId()) && PartyId()[0]=='U';}
unsigned MixKey(void){return PartyField(PartyId(),10,4)<<16|GWSystem.turn;}
""" + section('../../../include/game/board/randomizer.h','static inline int EconomyActive','static inline int MixEnabled') + r"""
static const char *testMessage;
#define MessData_MesPtrGet(data,msg) testMessage
""" + section('window.c','static char amountText','static s32 winAttr;') + r"""
int items[3],n;
int BoardPlayerItemCount(int p){return n;}
void BoardPlayerItemRemove(int p,int slot){assert(slot>=0 && slot<n);items[slot]=items[--n];}
void BoardPlayerItemAdd(int p,int item){assert(n<3 && item>=0 && item<14);items[n++]=item;}
""" + section('space.c','static unsigned char baseType','s32 BoardSpaceRead(') + section('mushroom.c','static s8 itemResult;','static void giveRewards') + section('mushroom.c','static void giveRewards','\n}') + r"""
}
int main(void){
    if(EconomyActive()){
        assert(EconomyRange(E_STAR,MixKey(),3,20)==21);
        assert(PartyField(PartyId(),E_START,2)==23);
        assert(PartyField(PartyId(),E_BATTLE,1)==5);
        for(unsigned k=0;k<10000;k++){
            int price=EconomyRange(E_SHOP,k,5,0);
            assert(price>=5 && price<=30 && price==EconomyRange(E_SHOP,k,5,0));
            int blue=EconomyRange(E_BLUE,k,9,0);
            assert(blue>=1 && blue<=6 && EconomyRange(E_RED,k,9,0)==3);
        }
    }else assert(EconomyRange(E_STAR,42,1,20)==20);
    if(strlen(PartyId())==132){
        if(PartyId()[108]=='3'){
            unsigned itemsSeen=0,minWin=100,maxWin=0;
            for(int i=0;i<10000;i++){
                int coin=BooTariff(i,1,0),star=BooTariff(i,1,1),win=WinReward(i),item=LotteryReward(i,1,2);
                assert(coin>=5 && coin<=9 && star>=50 && star<=99 && coin==BooTariff(i,1,0));
                assert(win>=10 && win<=30 && win==WinReward(i) && item>=0 && item<14);
                if(win<minWin)minWin=win;
                if(win>maxWin)maxWin=win;
                itemsSeen|=1u<<item;
            }
            assert(itemsSeen==16383 && minWin==10 && maxWin==30);
        }else{
        assert(Advanced(90,2,0)==7 && Advanced(92,2,0)==40);
        assert(AllowedIndex(4,123)==2 && AllowedIndex(5,1)==2);
        assert(FilterMG() && ExcludedMG(0) && !ExcludedMG(1));
        for(unsigned i=0;i<1000;i++){
            int a[3],b[3];
            assert(BonusOrder(a,i)==2 && BonusOrder(b,i)==2);
            assert(a[0]==b[0] && a[1]==b[1] && a[0]+a[1]==2 && a[0]!=a[1]);
        }
        }
    }else assert(!FilterMG() && Advanced(90,2,5)==5);
    testMessage="5 coins / 50 / 150 / 500";
    BoardWinAmount(50,40);BoardWinAmount(5,7);
    assert(AmountMessage() && !strcmp(amountText,"7 coins / 40 / 150 / 500"));
    testMessage="20 coins / 120 / 200 / 20";
    BoardWinAmount(20,7);
    assert(AmountMessage() && !strcmp(amountText,"7 coins / 120 / 200 / 7"));
    testMessage="10 pieces";
    BoardWinAmount(10,23);
    assert(AmountMessage() && !strcmp(amountText,"23 pieces"));
    assert(QuickTurns(20)==10 && QuickConfig()==102);
    for(int i=0;i<24;i++){
        baseType[i]=spaceData[0][i].type=1+i%2;
        spaceData[0][i].link_cnt=1;
        spaceData[0][i].link[0]=i+2;
    }
    spaceData[0][23].type=10;
    baseType[22]=0;
    spaceData[0][22].type=8;
    GWSystem.turn=1;
    BoardRedistribute();
    int red=0,prior[22],changed=0;
    for(int i=0;i<22;i++){
        int v=prior[i]=spaceData[0][i].type;
        if(PartyId()[50]=='1'){assert(v==1 || v==2);red+=v==2;}
        else if(PartyId()[67]=='0')assert(v==3);
        else if(i>=2)assert(v!=prior[i-1] || v!=prior[i-2]);
    }
    if(PartyId()[50]=='1')assert(red==11);
    assert(spaceData[0][22].type==8 && spaceData[0][23].type==10);
    GWSystem.turn=2;BoardRedistribute();
    for(int i=0;i<22;i++)assert(prior[i]==spaceData[0][i].type);
    GWSystem.turn=3;BoardRedistribute();
    for(int i=0;i<22;i++)changed|=prior[i]!=spaceData[0][i].type;
    if(PartyId()[67]!='0')assert(changed);
    GWSystem.turn=1;BoardRedistribute();
    for(int i=0;i<22;i++)assert(prior[i]==spaceData[0][i].type);
    for(int k=1;k<=50;k++){
        GWSystem.turn=k;
        for(int p=0;p<4;p++){
            GWSystem.player_curr=p;
            itemResult=rewardDraw(0,0);
            n=0;giveRewards(p);
            if(PartyId()[20]=='1'){assert(n==1 && items[0]==12);}
            else{
                assert(n==3 && items[0]!=items[1] && items[0]!=items[2] && items[1]!=items[2]);
                giveRewards(p);assert(n==3);
            }
        }
    }
    puts("PASS native layout, protected tiles, resume, rewards, duration and economy");
}
"""
(out/'test.c').write_text(fixture)
subprocess.run(['cl','/nologo','/std:c11','/I'+str(root/'partyboard/include/game/board'),'test.c'],cwd=out,check=True)
for layout in ['102'+'01'*7+'0','202000064000000000','202'+'01'*7+'2']:
    for rewards in ['211'+'00'*12+'01'+'00','232'+'01'*14]:
        mode='UFFFFFF164002A3F102'+rewards+layout
        assert len(mode)==68
        for extra in ('','1515051E0106030317ECF5','1515051E0106030317ECF50728AA21513BFE10001100000000000000010F3521','1515051E0106030317ECF50000FFF3FF3BFF1FFF3'+'0'*16+'0644731'):
            subprocess.run([str(out/'test.exe')],env=dict(os.environ,PB_MODE=mode+extra),check=True)
