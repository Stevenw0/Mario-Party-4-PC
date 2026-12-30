// Compile against the same pure C layout function used by the game.
#include "game/pb_geometry.h"
#include <assert.h>
#include <math.h>
#include <stdio.h>
int main(void) {
    PBFrame f=PBLayout(1920,1200,0,1,1,0,0);
    assert(f.x==0 && f.y==60 && f.w==1920 && f.h==1080);
    f=PBLayout(1920,1080,0,2,1,0,0);
    assert(f.x==96 && f.y==0 && f.w==1728 && f.h==1080);
    f=PBLayout(1920,1200,1,2,1,0,0);
    assert(f.x==160 && f.w==1600 && f.factor==1);
    assert(!PBLayout(0,0,0,1,1,0,0).w);
    assert(PBLayout(3440,1440,2,1,0,1,0).fallback);
    assert(PBLayout(3440,1440,2,0,1,1,0).w==2560);
    assert(PBLayout(3440,1440,2,0,1,0,1).w==2560);
    assert(PBLayout(3440,1440,2,0,1,0,0).w==3440);
    assert(PBLayout(1920,1200,0,1500,1,0,0).w==1800);
    for(int w=320;w<=3840;w+=11) for(int h=480;h<=2160;h+=73)
    for(int mode=0;mode<4;mode++) for(int target=0;target<3;target++) {
        f=PBLayout(w,h,mode,target,1,0,0);
        assert(f.w+2*f.x<=w && f.w+2*f.x>=w-1);
        assert(f.h+2*f.y<=h && f.h+2*f.y>=h-1);
        assert(f.factor>=1 && (mode==2 || f.factor<=1.33334f));
        if(mode==3)assert(f.factor==1 && f.w==w && f.h==h);
        double margin=288*(f.factor-1);
        for(int i=0;i<=576;i+=12) {
            double px=f.x+(i+margin)*f.w/(576+2*margin);
            double ux=(px-f.x)*(576+2*margin)/f.w-margin;
            assert(fabs(ux-i)<0.001 && px>=f.x-0.01 && px<=f.x+f.w+0.01);
        }
    }
    puts("PASS viewport geometry and online limits");
}
