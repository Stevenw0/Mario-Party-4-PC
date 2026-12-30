"""Audit local menu captures, compare two-client transitions and make a local contact sheet."""
import argparse
import csv
import json
from pathlib import Path
from math import isclose

from check_views import timeline
from check_auto_view import SCENES

WINDOWS = {1:(640,480), 3:(1280,720), 5:(1920,1080), 6:(1280,800), 11:(1920,1200)}
ROUTES = {**{prefix+i:name for prefix,name in [('ins2','instructions'),('win','battle'),
          ('cust','custom'),('result','results')] for i in 'ABC'},
          **{prefix+i:name for prefix in ('euWide','usWide') for i,name in
             [('7','options'),('8','presents'),('9','credits'),('10','extra'),('12','rewards')]},
          **{d:'opening-files' for d in ('blur1','blur2','orig1','auto10','auto9','force9','stretch')},
          **{d:'story-entry' for d in ('storyInA','storyInC','palEntry','pal43')},
          **{d:'story-ending' for d in ('storyEndA','storyEndC','palEnd','endLong')},
          **{d:'localized-menu' for d in ('langDe','langEn','language2','language3','language4')},
          **{f'transition{i}{j}':name for i in range(4) for j,name in [(2,'lottery'),(4,'item')]},
          'goomba':'goomba-dice','ultimate':'ultimate-shop','balloon1':'balloon'}

def inspect(folder, route):
    config = json.loads((folder/'profile/config.json').read_text(encoding='utf-8-sig'))
    region = 'Europe' if '(Europe' in config['backend.isoPath'] else 'USA'
    lang = 'English' if region == 'USA' else ['English','German','French','Spanish','Italian'][config.get('game.language',0)%5]
    mode = config['video.wideMode']
    target = config.get('video.targetAspect',0)
    w,h = WINDOWS[config['video.windowPreset']]
    ratio = [w/h,16/9,1.6][target]
    if mode == 1:
        ratio = 4/3
    scale = 1 if mode == 3 else ratio*.75
    aw,ah = min(w,round(h*ratio)),min(h,round(w/ratio))
    rect = ((w-aw)//2,(h-ah)//2,aw,ah)
    scenes = {}
    seen = set()
    for line in (folder/'view.log').read_text().splitlines():
        scene,frame,factor,*extra = line.split()
        if not isclose(float(factor),scale,abs_tol=1e-6) or extra and tuple(map(int,extra[:4])) != rect:
            raise ValueError(f'{folder}: {line} expected {scale} {rect}')
        capture = folder/f'scene-{scene}-{int(frame):05}.rgb565'
        if capture.is_file() and capture not in seen:
            if capture.stat().st_size != 640*480*2:
                raise ValueError(capture)
            seen.add(capture)
            scenes[scene] = scenes.get(scene,0)+1
    if not seen or route in ('item','lottery') and not (folder/'event.txt').is_file():
        raise ValueError(folder)
    aspect = ['Auto','4:3','Force','Stretch'][mode] if not target else ['','16:9','16:10'][target]
    movie = ['Original','Zoom','Blur'][config.get('video.movieMode',0)]
    for scene,count in scenes.items():
        yield region,lang,f'{w}x{h}',aspect,movie,route,scene,round(scale,6),count,'geometry-checked'

def compare(root):
    from PIL import Image, ImageDraw
    from view_samples import decode
    sheet = Image.new('RGB',(1496,914),'#11192e')
    draw = ImageDraw.Draw(sheet)
    for col,(suffix,label,width) in enumerate([('C','4:3',360),('B','16:10',432),('A','16:9',480)]):
        center = 252 + col*496
        draw.text((center,24),label,fill='white',anchor='mm',font_size=22)
        for row,(name,scene,frame) in enumerate([('sel',70,1020),('ins2',3,180),('result',84,90)]):
            im = decode(root/(name+suffix)/f'scene-{scene}-{frame:05}.rgb565')
            sheet.paste(im.resize((width,270)),(center-width//2,52+row*286))
    sheet.save(root/'comparison.png')

def network(root):
    for suffix,game in zip('ABCDEF',[407,404,407,406,429,439]):
        folder = root/('pair'+suffix)
        scene = SCENES[game]
        frames,_ = timeline(folder,scene)
        for seat in ('0','1'):
            data = (folder/seat/'presentation.csv').read_text().splitlines()
            events = [line.split(';') for line in data if int(line.split(';')[1])==scene]
            expected = (1 if game!=407 or (seat=='0' and suffix=='C') else
                        4/3 if seat=='0' else 1.2)
            if not events or any(r[3]!='1' or not isclose(float(r[12]),expected,abs_tol=1e-6) for r in events):
                raise ValueError(f'{folder} seat {seat}')
        print(game,frames,'frames OK')

if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('folder',type=Path)
    args = cli.parse_args()
    network(args.folder)
    data = [row for d,name in ROUTES.items() for row in inspect(args.folder/d,name)]
    print(len(ROUTES),'routes,',sum(r[-2] for r in data),'samples')
    with (args.folder/'verified.csv').open('w',newline='') as stream:
        csv.writer(stream,lineterminator='\n').writerows(data)
    compare(args.folder)
