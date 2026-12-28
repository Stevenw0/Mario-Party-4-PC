#define QUICK_TEST
#include "game/board/quick.h"
#include <assert.h>
#include <stdio.h>
int main(void) {
    char id[16];
    for(int turns=0;turns<=99;turns++) {
        for(int pace=0;pace<=9;pace++) {
            snprintf(id,sizeof(id),"Q%02d%d000",turns,pace);
            int valid=turns>=5 && turns<=50 && pace<=2;
            assert(QuickParse(id)==(valid?turns*10+pace:0));
        }
    }
    assert(!QuickParse(NULL) && !QuickParse("Q05100") && !QuickParse("Q0510000"));
    assert(!QuickParse("Q051001") && !QuickParse("Q0A1000") && !QuickParse("R051000"));
    for(int n=-1;n<=120;n++) {
        assert(QuickDelay(n,0)==n);
        for(int pace=1;pace<=2;pace++) {
            int speed=1<<pace;
            assert(QuickDelay(n,pace)==(n<=1?n:1+(n-1)/speed));
        }
    }
    puts("PASS QuickParse QuickDelay");
    return 0;
}
