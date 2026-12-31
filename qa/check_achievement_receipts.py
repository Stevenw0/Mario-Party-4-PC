"""Compile the actual board receipt writers with deterministic input (MSVC developer shell)."""
from pathlib import Path
import os
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
patch = (ROOT / 'patches/achievement-rounds.patch').read_text()
code = '\n'.join(line[1:] for line in patch.splitlines() if line.startswith('+'))
helpers = code[code.index('static void PBRecordRound'):].split('#endif', 1)[0]
helpers += '\n' + code[code.index('static void PBRecordBonus'):].split('#endif', 1)[0]
helpers += '\n' + code[code.index('static void PBStoryGift'):].split('#endif', 1)[0]
action_patch = (ROOT / 'patches/achievement-actions.patch').read_text()
actions = '\n'.join(line[1:] for line in action_patch.splitlines() if line.startswith('+'))
helpers += '\n' + actions[actions.index('static void PBAction'):].split('#endif', 1)[0]
events = (ROOT / 'patches/achievement-board-events.patch').read_text()
body = '\n'.join(line[1:] for line in events.splitlines() if line.startswith('+'))
helpers += '\n' + body[body.index('static inline void PBForcedLoss'):].split('#endif', 1)[0]
fixture = r"""
#include <stdlib.h>
#include <stdio.h>
#include <string.h>
typedef short s16;
int party=1;
#define GWPartyGet() party
#define GWStoryCharGet() 7
#define FLAG_ID_MAKE(group,index) (index)
#define _CheckFlag(flag) ((flag)>=2 && (flag)<=6)
#define GWPlayerCoinWinGet(i) wins[i]
#define GWPlayerCoinBattleGet(i) costs[i]
enum {DLL_m408dll=408,DLL_m422dll=422,DLL_m430dll=430};
int resultMgNo=0,wins[4]={10,0,0,0},costs[4]={20,20,20,20};
struct {int board,max_turn,turn,team,diff_story;} GWSystem={2,10,1,0};
struct {int pad_idx,iscom,diff,character;} GWPlayerCfg[4]={{1,0,0},{0,1,3},{2,1,3},{3,1,3}};
struct {int stars,coins;} GWPlayer[4]={{1,20},{1,19},{0,999},{0,15}};
struct {int ovl,type;} mgInfoTbl[1]={{401,0}};
int lbl_1_bss_1458[4]={3},lbl_1_bss_1448[4]={2,1,0};
struct {struct {struct {int unk00;} unk00;} unkC4[4];} lbl_1_bss_1580;
""" + helpers + r"""
int main(void) {
    s16 awards[4]={10,0,0,0};
    PBRecordRound(awards);
    _putenv_s("PB_BOARD_STATS","0123456789abcdef0123456789abcdef");
    PBRecordRound(awards);
    PBRecordStanding();
    GWPlayer[1].coins=20;
    GWPlayerCfg[3].iscom=0;
    PBRecordStanding();
    mgInfoTbl[0].type=1;
    PBRecordRound(awards);
    wins[1]=wins[2]=10;
    PBRecordRound(awards);
    mgInfoTbl[0].type=4;
    wins[0]=0;wins[1]=1;wins[2]=2;wins[3]=3;
    PBRecordRound(awards);
    wins[1]=0;
    PBRecordRound(awards);
    lbl_1_bss_1580.unkC4[2].unk00.unk00=3;
    lbl_1_bss_1580.unkC4[1].unk00.unk00=1;
    PBRecordBonus(0);
    lbl_1_bss_1458[0]=1;
    PBRecordBonus(1);
    lbl_1_bss_1458[0]=4;
    PBRecordBonus(2);
    GWPlayerCfg[0].character=7;
    GWSystem.diff_story=2;
    PBStoryGift(5,7);
    PBAction(0,"turn",0);
    PBAction(1,"lamp",0);
    PBAction(0,"use",12);
    GWSystem.turn=2;
    PBAction(3,"squish",1);
    PBForcedLoss(0,35);
    PBForcedLoss(0,-1);
    PBBooTheft(3,0,1,1);
    PBBooTheft(0,2,1,1);
    GWPlayer[3].stars=1;
    PBFortuneState prior;
    PBFortuneStart(&prior);
    GWPlayer[0].stars=3;
    GWPlayer[0].coins=11;
    GWPlayer[3].stars=0;
    PBFortuneEnd(&prior,0);
    PBFortuneStart(&prior);
    GWPlayer[3].stars=1;
    PBFortuneEnd(&prior,1);
    party=0;
    PBAction(0,"turn",0);
    PBStoryGift(5,6);
    PBStoryGift(5,7);
    GWPlayerCfg[0].iscom=1;
    PBStoryGift(5,7);
    return 0;
}
"""
with tempfile.TemporaryDirectory() as work:
    folder = Path(work)
    (folder/'profile/Stats').mkdir(parents=True)
    (folder/'trial.c').write_text(fixture)
    subprocess.run(['cl','/nologo','/std:c11','trial.c'], cwd=folder, check=True)
    subprocess.run([str(folder/'trial.exe')], cwd=folder, check=True,
                   env={k:v for k,v in os.environ.items() if k != 'PB_BOARD_STATS'})
    receipt, = (folder/'profile/Stats').glob('*.txt')
    got = [line.split(' ',1)[1] for line in receipt.read_text().splitlines()]
    expected = [
        'round 2 10 1 2 2 401 0 2 0 10 0 0',
        'standing 2 10 1 2 0',
        'standing 2 10 1 0 8',
        'round 2 10 1 10 2 401 2 0 0 10 0 0',
        'round 2 10 1 10 2 401 0 0 0 10 0 0',
        'battle 2 10 1 10 2 80',
        'battle 2 10 1 10 0 80',
        'mgbonus 2 10 10 0',
        'mgbonus 2 10 8 1',
        'begin',
        'action 2 10 1 1 turn 0',
        'action 2 10 1 1 use 12',
        'action 2 10 2 3 squish 1',
        'action 2 10 2 1 loss 20',
        'action 2 10 2 3 stole 0',
        'action 2 10 2 1 robbed 3',
        'action 2 10 2 3 wrong 0',
        'action 2 10 2 1 firstloss 0',
        'action 2 10 2 1 fortune 2',
        'action 2 10 2 1 stars 2',
        'action 2 10 2 1 loss 9',
        'action 2 10 2 3 stars -1',
        'action 2 10 2 3 fortune 1',
        'gift 1 5 31 2',
    ]
    if got != expected:
        raise ValueError(got)
    print("PASS native winners, CPU, remapped ports, standings, ties, solo/trio, battle pot, shared bonuses, Story gift, Boo, Fortune and loss caps")
