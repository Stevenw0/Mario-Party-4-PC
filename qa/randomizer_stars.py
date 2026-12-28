"""Compile the actual star selector in isolation with a stub for occupied spaces."""
from pathlib import Path
src=Path("partyboard/src/game/board/space.c").read_text()
selector=src[src.index("s32 BoardSpaceStarGetNext(void)"):src.index("s32 BoardSpaceStarGetRandom(")]
pre=r"""
#define MIX_TEST
#include "game/board/randomizer.h"
#include <assert.h>
#include <stdio.h>
typedef int s32;
typedef short s16;
enum {BOARD_ID_MAIN1,BOARD_ID_MAIN2,BOARD_ID_MAIN3,BOARD_ID_MAIN4,BOARD_ID_MAIN5,BOARD_ID_MAIN6};
static struct {int board,star_total,star_pos,star_flag;} GWSystem;
static int blocked;
#define BoardStarSpaceTypeGet(i) ((i)==blocked ? 10 : 1)
#define BoardSpaceTypeGet(a,i) BoardStarSpaceTypeGet(i)
#define BoardSpaceStarGet(i) (i)
#define GWBoardGet() GWSystem.board
#define BoardRandMod(n) (abort(),0)
#define MixEnabled(f) 1
#define MixKey() (42u<<16 | GWSystem.board<<8 | 3)
"""
post=r"""
int main(void){
    int total=0;
    for(int b=0;b<6;b++)
    for(int n=0;n<4;n++)
    for(int current=0;current<8;current++)
    for(int mask=0;mask<256;mask++)
    for(blocked=-1;blocked<(b==5?8:0);blocked++){
        int allowed=255 & ~(1<<current);
        if(blocked>=0)allowed&=~(1<<blocked);
        if(b<2 && n<2)allowed&=63;
        if(b==2 && n==1)allowed&=~56;
        if(b==2 && n==2)allowed&=~24;
        if(b==3 && n==1)allowed&=31;
        if((b==3 || b==5) && n==2)allowed&=~32;
        if(b==4 && n==1)allowed&=12;
        if(b==5 && n==1)allowed&=~50;
        assert(allowed);
        GWSystem.board=b;GWSystem.star_total=n;GWSystem.star_pos=current;GWSystem.star_flag=mask;
        int result=BoardSpaceStarGetNext();
        assert(result>=0 && result<8 && ((1<<result)&allowed));
        if(allowed&~mask)assert(!(mask&(1<<result)));
        GWSystem.star_flag=mask;
        assert(result==BoardSpaceStarGetNext());
        total++;
    }
    printf("PASS %d star states\n",total);
}
"""
Path("tests").mkdir(exist_ok=True)
Path("tests/star-selector.c").write_text(pre+selector+post)
