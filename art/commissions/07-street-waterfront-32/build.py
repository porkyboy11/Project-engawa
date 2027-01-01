"""Build the staged 32 px street and waterfront sets. Python plus Pillow."""
import importlib.util
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parent
PROJECT=ROOT.parents[2]
GAME=PROJECT/'src/Game/assets/original'
sys.path[:0]=[str(ROOT),str(ROOT.parent/'05-market-32'),str(ROOT.parent/'03-market'),str(ROOT.parent/'01-island-supermarket')]
spec=importlib.util.spec_from_file_location('build_study',ROOT.parent/'04-market-resolution-study'/'build.py')
study=importlib.util.module_from_spec(spec)
sys.modules['build_study']=study
spec.loader.exec_module(study)

import streets
import shore
import public
from materials import Pixels

FONT=ImageFont.load_default(size=13)
TITLE=ImageFont.load_default(size=17)
# The order follows the earlier decorative atlases. Allocation is advisory.
SETS={
 'street': [
    ('produce_stall',streets.stall,('produce',),(3,2)),('fish_stall',streets.stall,('fish',),(3,2)),
    ('fruit_stall',streets.stall,('fruit',),(3,2)),('tea_stall',streets.stall,('tea',),(3,2)),
    ('fruit_crate',None,(),(1,1)),('produce_crate',None,(),(1,1)),
    ('wooden_bench',streets.bench,(),(2,1)),('stone_bench',streets.bench,(True,),(2,1)),
    ('trail_signpost',streets.sign,('trail',),(1,1)),('sandwich_board',streets.sign,('board',),(1,1)),
    ('vending_machine',streets.vending,(),(1,1)),('post_box',streets.postbox,(),(1,1)),
    ('festival_banner',streets.festive,('banner',),(1,1)),('lantern_string',streets.festive,('string',),(3,1)),
    ('picnic_blanket',streets.picnic,(),(2,1)),
 ],
 'waterfront': [
    ('fishing_boat',shore.boat,(True,),(4,2)),('rowboat',shore.boat,(False,),(3,1)),
    ('jetty_landing',shore.dock,(),(2,2)),('fishing_net',shore.net,(),(2,1)),
    ('fish_crate',shore.fish_crate,(False,),(1,1)),('empty_crate',shore.fish_crate,(True,),(1,1)),
    ('float_buoys',shore.buoys,(),(1,1)),('shell_scatter',shore.shells,(),(1,1)),
    ('driftwood',shore.driftwood,(),(2,1)),('red_beach_parasol',shore.parasol,(False,),(2,2)),
    ('blue_beach_parasol',shore.parasol,(True,),(2,2)),('beach_grass',shore.grass,(),(1,1)),
 ],
 'engawa_street': [
    ('red_postbox',public.postbox,(),(1,1)),('navy_vending_machine',public.vending,(True,),(1,1)),
    ('timber_bench',public.bench,(),(2,1)),('lamp_post',public.lamp,(),(1,1)),
    ('bus_stop_sign',public.bus_stop,(),(1,1)),('timetable_shelter',public.shelter,(),(3,2)),
    ('parked_bicycle',public.bicycle,(),(2,1)),('noticeboard',public.noticeboard,(),(2,1)),
 ],
}


def blend(a,b):
    im=a.copy()
    im.alpha_composite(b)
    return im


def crate(kind):
    a,g=Pixels((32,26),41),Pixels((32,26),18)
    streets.crate_form(a,0,3,32,kind,g)
    return a.im,g.im


def render():
    data={'source_tile_px':32,'world_tile_px':32,'scale':1,
          'placement':'Canvas edge coordinates. Foot is bottom centre unless otherwise specified. Suggested tile allocations describe visual placement for later integration.',
          'assets':[],'atlases':{}}
    previews={}
    for group,entries in SETS.items():
        art_root=ROOT/'sprites'/group
        art_root.mkdir(exist_ok=True,parents=True)
        cols=8 if group=='engawa_street' else 5
        rows=(len(entries)+cols-1)//cols
        cell=(384,352)
        pivot=(192,320)
        atlas=Image.new('RGBA',(cols*cell[0],rows*cell[1]))
        icons=Image.new('RGBA',(cols*32,rows*32))
        for index,(name,draw,args,footprint) in enumerate(entries):
            if group=='street' and name in ('fruit_crate','produce_crate'):
                body=crate('fruit' if name=='fruit_crate' else 'produce')
            else:
                body=draw(*args)
            if isinstance(body,tuple):
                base,stock=body
            else:
                base,stock=body,None
            if stock is not None:
                states={'empty':base,'contents':stock,'stocked':blend(base,stock)}
            else:
                states={'default':base}
            sprite=states.get('stocked',base)
            files={}
            for state,im in states.items():
                assert im.mode=='RGBA' and im.getbbox() and im.size==base.size,(name,state)
                out=art_root/f'{name}_{state}.png'
                im.save(out)
                files[state]=out.relative_to(ROOT).as_posix()
            x,y=index%cols,index//cols
            # A brush keeps its old row and column. Its placement pixel doubles.
            foot=(base.width//2,base.height)
            atlas.alpha_composite(sprite,(x*384+192-foot[0],y*352+320-foot[1]))
            icon=sprite.crop(sprite.getbbox())
            icon.thumbnail((30,30),Image.Resampling.NEAREST)
            icons.alpha_composite(icon,(x*32+(32-icon.width)//2,y*32+31-icon.height))
            data['assets'].append({'id':name,'atlas':group,'column':x,'row':y,'canvas_px':list(base.size),
                'base_anchor_px':list(foot),'suggested_footprint_tiles':list(footprint),
                'states':files,'orientation':'south / three-quarter'})
            previews[name]=sprite
        atlas.save(ROOT/'atlases'/f'{group}.png',optimize=True)
        icons.save(ROOT/'atlases'/f'{group}_brushes.png')
        data['atlases'][group]={'cell_px':list(cell),'foot_anchor_px':list(pivot),'columns':cols,'rows':rows,
                              'art':f'atlases/{group}.png','swatches':f'atlases/{group}_brushes.png'}
    (ROOT/'manifest.json').write_text(json.dumps(data,indent=2)+'\n',encoding='utf8')
    return previews


def contacts(previews):
    for group,entries in SETS.items():
        cols,w,h=4,158,139
        page=Image.new('RGBA',(cols*w,29+((len(entries)+cols-1)//cols)*h),'#27343b')
        d=ImageDraw.Draw(page)
        d.text((12,5),f'{group.replace("_"," ").title()} / 32 px source art at 1x',font=TITLE,fill='#f4e0bf')
        for i,(name,*_) in enumerate(entries):
            x,y=(i%cols)*w,(i//cols)*h+29
            d.rectangle((x+3,y+2,x+w-5,y+h-5),fill='#3b484a')
            art=previews[name]
            page.alpha_composite(art,(x+(w-art.width)//2,y+110-art.height))
            d.text((x+w//2,y+124),name.replace('_',' '),font=FONT,fill='#e7dbc4',anchor='mm')
        page.save(ROOT/'review'/f'{group}.png')


def quay(previews):
    w,h=522,282
    p=Pixels((w,h),97)
    # Sample the established town meadow for the preview at its game scale.
    terrain=Image.open(GAME/'seaside'/'terrain.png').convert('RGBA')
    meadow=Image.new('RGBA',(128,128))
    for i in range(64):
        x,y=i%16*16,(9+i//16)*16
        meadow.paste(terrain.crop((x,y,x+16,y+16)),(i%8*16,i//8*16))
    meadow=meadow.resize((256,256),Image.Resampling.NEAREST)
    for y in range(h):
        for x in range(w):
            boundary=338+round(y*.19)
            if x<boundary:
                p.box(x,y,1,1,meadow.getpixel((x%256,y%256)))
            else:
                p.box(x,y,1,1,p.rng.choice(('#508994','#508b95','#4d8692','#528c98')))
    # Set dressing for review only. Keep the grassy square, the quay, and the water readable.
    for y in range(h):
        x=338+round(y*.19)
        p.box(x-37,y,33,1,('#b9a789','#c6b595','#c0ad90')[y%3])
        p.box(x-4,y,5,1,'#847a70')
        p.box(x,y,3,1,'#b7a997')
        p.box(x+3,y,4,1,'#60767a')
        if y%8==0:
            p.box(x-35,y,29,1,'#ac9c83')
        for u in range(x+10,w-4,16):
            if (u*13+y*7)%14<3:
                p.box(u,y,5,1,'#72a4a8')
    p.box(0,57,350,38,'#adab91')
    p.box(0,61,349,1,'#d5c9ac')
    p.box(0,91,351,1,'#8b8c75')
    for y in range(64,91,4):
        for x in range((y*7)%11,347,11):
            p.box(x,y,4,1,'#b7b49d')
    p.box(0,201,384,33,'#bdae8c')
    p.box(0,202,384,1,'#d1c5a8')
    for y in range(207,234,6):
        for x in range((y*5)%11,383,11):
            p.box(x,y,3,1,'#a99a7d')
    objects=[
       ('timetable_shelter',5,75),('bus_stop_sign',113,75),('red_postbox',145,74),
       ('noticeboard',191,75),('navy_vending_machine',253,76),('lamp_post',290,82),
       ('parked_bicycle',28,113),('lantern_string',169,122),
       ('produce_stall',12,201),('fish_stall',113,201),('tea_stall',227,202),
       ('fruit_crate',21,217),('produce_crate',57,219),('fish_crate',131,217),
       ('empty_crate',163,217),('sandwich_board',260,224),('trail_signpost',310,142),
       ('jetty_landing',347,221),('fishing_boat',380,166),('rowboat',417,268),
       ('fishing_net',328,209),('float_buoys',475,183),('driftwood',349,269),
       ('wooden_bench',8,273),('picnic_blanket',95,271),('red_beach_parasol',190,275),
       ('blue_beach_parasol',256,276),('beach_grass',318,274),('shell_scatter',354,251),
    ]
    for name,x,y in objects:
        art=previews[name]
        p.im.alpha_composite(art,(x,y-art.height))
    p.im.save(ROOT/'review'/'market-quay-native.png')
    p.im.resize((w*2,h*2),Image.Resampling.NEAREST).save(ROOT/'review'/'market-quay.png')


def main():
    for name in ('atlases','review'):
        (ROOT/name).mkdir(exist_ok=True)
    previews=render()
    contacts(previews)
    quay(previews)
    print(len(previews),'assets across three locale atlases')


if __name__=='__main__':
    main()
