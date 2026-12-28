#include <assert.h>
#include <stdio.h>
#define CHAOS_TEST
static unsigned seed = 443522;
static unsigned BoardRand(void) {
    return seed = seed * 0x19660Du + 0x3C6EF35Fu;
}
#include "game/board/chaos.h"

int main(void) {
    unsigned active=0, total=0;
    for (unsigned board=0; board<6; board++)
    for (unsigned turn=1; turn<=50; turn++)
    for (unsigned rule=0; rule<24; rule++) {
        assert(!ChaosPlusActive(42,board,turn,rule,1,0));
        for (unsigned step=1;step<=5;step++)
            assert(ChaosPlusActive(42,board,turn,rule,step,100)==((turn-1)%step==0));
        for (unsigned key=0;key<100;key++) {
            int pick=ChaosPlusActive(key,board,turn,rule,1,50);
            assert(pick==ChaosPlusActive(key,board,turn,rule,1,50));
            active+=pick;
            total++;
        }
    }
    printf("Chaos+ %u / %u ",active,total);
    assert(active>total*49/100 && active<total*51/100);
    assert(ChaosPick(0) == -1 && ChaosPick(1) == 0 && seed == 443522);
    for (int m = 1; m <= 3; m += 2)
    for (int f = 0; f <= 151; f++)
    for (int i = 0; i < 4; i++) {
        int valid = ((i & 1) && f >= 5*m) + 2*((i & 2) && f >= 50*m);
        int seen = 0;
        for (int n = 0; n < 128; n++)
            seen |= 1 << ChaosSteal(f, i & 1, i & 2, m);
        assert(seen == (valid ? valid : 4));
    }
    for (int p = 0; p < 4; p++)
    for (int mask = 0; mask < 8; mask++) {
        signed char enabled[3], targets[3];
        int eligible = 0, seen = 0;
        for (int i = 0; i < 3; i++) {
            targets[i] = (p+i+1)%4;
            enabled[i] = mask & (1<<i);
            if (enabled[i]) eligible |= 1 << targets[i];
        }
        for (int n = 0; n < 128; n++) {
            int v = ChaosVictim(enabled, targets);
            if (!mask) assert(v == -1);
            else { assert(v >= 0 && v < 4); seen |= 1 << v; }
            assert(ChaosOther(p) != p);
        }
        assert(seen == eligible);
    }
    // Model the 16 Goomba pockets and the four bonus exits.
    const int wheel[] = {-1,2,2,2,-1,1,1,1,-1,0,0,0,-1,3,3,3};
    int bins[4] = {0};
    for (int i = 0; i < 400000; i++) {
        unsigned before = seed;
        int slot = ChaosPick(16);
        seed = before;
        assert(ChaosPick(16) == slot);
        bins[wheel[slot] < 0 ? ChaosPick(4) : wheel[slot]]++;
    }
    for (int i = 0; i < 4; i++) {
        printf("%d ", bins[i]);
        assert(bins[i] > 98000 && bins[i] < 102000);
    }
    puts("PASS");
}
