#define MIX_TEST
#include "game/board/randomizer.h"
#include <assert.h>
#include <stdio.h>
int main(void){
    assert(MixConfig("R3F002A")==0x3f002au && MixConfig("R01FFFF")==0x1ffffu);
    assert(!MixConfig("XFFFFFF132002A") && !MixConfig("PFFFFFF") && !MixConfig("H") && !MixConfig("R400000") && !MixConfig("R3F000Z"));
    unsigned seen=0,types=0,checksum=0;
    for(unsigned key=0;key<65536;key++){
        unsigned k=(key<<16)|((key%6)<<8)|(1+key%50);
        int stock[5],again[5],colors[4],slots[]={0,1,2,3,4,5,6,7};
        signed char prices[16]={0};
        MixStock(k,stock);
        MixPrices(k,stock,prices);
        MixShuffle(k,MIX_STAR,slots,8);
        MixStock(k,again);
        assert(!memcmp(stock,again,sizeof stock));
        int mask=0,cheap=0,stars=0;
        for(int i=0;i<8;i++){
            assert(slots[i]>=0 && slots[i]<8);
            stars|=1<<slots[i];
        }
        assert(stars==255);
        for(int i=0;i<5;i++){
            int id=stock[i];
            assert(id>=0 && id<14 && id!=10 && !(mask&(1<<id)));
            mask|=1<<id;
            assert(prices[id]>=5 && prices[id]<=30 && prices[id]%5==0);
            cheap+=prices[id]==5;
            checksum=checksum*31u+id*32+prices[id];
        }
        assert((mask&3) && cheap);
        seen|=mask;
        for(int partner=0;partner<4;partner++){
            int type=MixCategory(k,partner!=0,partner,colors);
            assert(type>=0 && type<=2);
            if(partner)assert(type!=1 && colors[partner]==colors[0]);
            types|=1<<type;
            int red=0;
            for(int i=0;i<4;i++){assert(colors[i]==1 || colors[i]==2);red+=colors[i]==2;}
            assert(red==type);
            checksum=checksum*31u+type;
        }
        assert(MixDraw(k,MIX_BLUE,77,6)<6 && MixDraw(k,MIX_EVENT,5,2)<2);
        checksum=checksum*31u+slots[0];
    }
    assert(checksum==0xeaf685fdu);
    assert(seen==(0x3fff^1024) && types==7);
    printf("PASS 65536 seeds, fingerprint %08X\n",checksum);
}
