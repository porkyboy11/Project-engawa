"""Build all 46 market assets at native 32 source px per placement tile."""
import importlib.util
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parent
OLD=ROOT.parent/'03-market'
STUDY=ROOT.parent/'04-market-resolution-study'
GAME=ROOT.parents[2]/'src/Game/assets/original'
sys.path.insert(0,str(OLD))


def load(name,path):
    spec=importlib.util.spec_from_file_location(name,path)
    module=importlib.util.module_from_spec(spec)
    sys.modules[name]=module
    spec.loader.exec_module(module)
    return module


study=load('build_study',STUDY/'build.py')
previous=load('market_layout',OLD/'build.py')

import equipment as layouts
from fixtures import cabinetry,open_display
from hardware import checkout_native,register_native,native_recipe

FONT=ImageFont.load_default(size=12)
HEADING=ImageFont.load_default(size=16)


def over(*images):
    im=images[0].copy()
    for layer in images[1:]:
        im.alpha_composite(layer)
    return im


def states_for(draw,kind,w,h,face,finish):
    if draw.__name__=='fixture':
        states=cabinetry(w,h,face,kind,finish)
    elif draw.__name__=='display':
        states=open_display(w,h,face,kind,finish)
    elif draw.__name__=='checkout':
        states=checkout_native(w,h,face,kind,finish)
    elif kind=='register':
        states=register_native(w,h,face,finish)
    else:
        states=native_recipe(layouts,draw,w,h,face,kind,finish)
    if 'shell' in states:
        shell=states['shell']
        trim=states.get('trim',Image.new('RGBA',(w,h)))
        states['empty']=over(shell,trim)
        stock=states.get('merchandise')
        if stock is not None and stock.getbbox():
            states['stocked']=over(shell,stock,trim)
        else:
            states.pop('merchandise',None)
        if not trim.getbbox():
            states.pop('trim',None)
        if stock is None or not stock.getbbox():
            states.pop('shell',None)
    return states


def export():
    old=json.loads((OLD/'manifest.json').read_text(encoding='utf8'))
    prior={item['id']:item for item in old['assets']}
    assets,photos={},{}
    count=0
    for group,entries in previous.CATALOG:
        for id,draw,kind,_,_,variants,mount in entries:
            base=prior[id]
            entry={'id':id,'group':group,'mount':mount,'variants':{}}
            folder=ROOT/'sprites'/group.lower()/id
            folder.mkdir(exist_ok=True,parents=True)
            photos[id]={}
            for finish in variants:
                views={}
                photos[id][finish]={}
                for face,meta in base['variants'][finish].items():
                    w,h=(n*2 for n in meta['canvas_px'])
                    states=states_for(draw,kind,w,h,face,finish)
                    paths={}
                    for key,im in sorted(states.items()):
                        assert im.size==(w,h) and im.mode=='RGBA' and im.getbbox(),(id,finish,face,key)
                        path=folder/f'{finish}_{face}_{key}.png'
                        im.save(path)
                        paths[key]=path.relative_to(ROOT).as_posix()
                        count+=1
                    updated=dict(meta,canvas_px=[w,h],states=paths)
                    for prop in ('placement_top_left_px','base_anchor_px','attachment_anchor_px','north_overhang_px'):
                        source=meta.get(prop)
                        updated[prop]=[v*2 for v in source] if isinstance(source,list) else source*2 if source is not None else None
                    if 'stocked' in paths:
                        updated['stock_layer_order']=[key for key in ('shell','merchandise','trim') if key in paths]
                    views[face]=updated
                    photos[id][finish][face]=states
                entry['variants'][finish]=views
            assets[id]=entry
    doc={'source_tile_px':32,'world_tile_px':32,'scale':1,
         'coordinates':old['coordinates'],
         'stock_layers':'Use stock_layer_order back to front. Ready-to-place empty and stocked PNGs are also provided.',
         'assets':list(assets.values())}
    (ROOT/'manifest.json').write_text(json.dumps(doc,indent=2)+'\n',encoding='utf8')
    print(len(assets),'assets,',count,'PNG files')
    return photos


def photo(photos,id,variant=None,face='south',state=None):
    appearances=photos[id]
    states=appearances[variant or next(iter(appearances))][face]
    if state:
        return states[state]
    for key in ('stocked','empty','default'):
        if key in states:
            return states[key]
    raise ValueError(id)


def contact_sheets(photos):
    path=ROOT/'review'
    path.mkdir(exist_ok=True)
    for group,entries in previous.CATALOG:
        cellw,cellh=224,128
        page=Image.new('RGBA',(4*cellw,28+((len(entries)+3)//4)*cellh),'#26343a')
        d=ImageDraw.Draw(page)
        d.text((9,6),f'Engawa island market / {group} / 32 px source at 1x',font=HEADING,fill='#f3e5c6')
        for i,(id,_,_,_,_,variants,_) in enumerate(entries):
            x,y=i%4*cellw,i//4*cellh+28
            d.rectangle((x+3,y+1,x+cellw-5,y+cellh-4),fill='#39494c')
            sw=(cellw-12)//len(variants)
            for j,variant in enumerate(variants):
                im=photo(photos,id,variant)
                cx=x+6+j*sw+sw//2
                page.alpha_composite(im,(cx-im.width//2,y+92-im.height))
                d.text((cx,y+103),variant,font=FONT,fill='#cbd7c5',anchor='mm')
            d.text((x+cellw//2,y+118),id.replace('_',' '),font=FONT,fill='#f3e5c6',anchor='mm')
        page.save(path/(group.lower()+'.png'))

    rows=[]
    for id,finishes in photos.items():
        for finish,views in finishes.items():
            if 'stocked' in views['south']:
                rows.append((id,finish))
                break
    page=Image.new('RGBA',(648,28+120*((len(rows)+1)//2)),'#26343a')
    d=ImageDraw.Draw(page)
    d.text((9,6),'Empty / merchandise / stocked, at game scale',font=HEADING,fill='#f3e5c6')
    for i,(id,finish) in enumerate(rows):
        x,y=i%2*324,i//2*120+29
        d.rectangle((x+3,y,x+320,y+117),fill='#39494c')
        for j,state in enumerate(('empty','merchandise','stocked')):
            im=photo(photos,id,finish,state=state)
            page.alpha_composite(im,(x+j*105+(105-im.width)//2,y+93-im.height))
        d.text((x+162,y+105),id.replace('_',' '),font=FONT,fill='#f3e5c6',anchor='mm')
    page.save(path/'stock-layers.png')
    directions=[(id,next(iter(variants))) for id,variants in photos.items()
                if len(next(iter(variants.values())))>1]
    page=Image.new('RGBA',(768,29+112*((len(directions)+1)//2)),'#26343a')
    d=ImageDraw.Draw(page)
    d.text((9,6),'Directional views / south, west, north, east',font=HEADING,fill='#f3e5c6')
    for i,(id,variant) in enumerate(directions):
        x,y=i%2*384,i//2*112+29
        d.rectangle((x+3,y,x+380,y+109),fill='#39494c')
        for j,face in enumerate(previous.FACES):
            im=photo(photos,id,variant,face)
            page.alpha_composite(im,(x+j*94+(101-im.width)//2,y+88-im.height))
            d.text((x+j*94+49,y+93),face[0].upper(),font=FONT,fill='#cbd7c5',anchor='mm')
        d.text((x+192,y+103),id.replace('_',' '),font=FONT,fill='#f3e5c6',anchor='mm')
    page.save(path/'directions.png')


def market(photos):
    w,h=474,318
    p=study.Pixels((w,h),194)
    p.box(0,0,w,h,'#b2a087')
    p.box(0,0,w,58,'#e4cfa9')
    for y in range(59,h,8):
        for x in range(-(y%2)*4,w,8):
            palette=('#b6a68e','#b3a18b','#bba88e','#bda88b','#b7a38a')
            p.box(x,y,7,7,p.rng.choice(palette))
            p.box(x,y,7,1,'#c1af96')
            p.box(x+p.rng.randrange(2,6),y+p.rng.randrange(2,6),1,1,'#a8967d')
    for y in range(3,51,15):
        p.box(0,y,w,1,'#d0b48e')
        for x in range(y%12,w,24):
            p.box(x,y+1,1,13,'#d8bc94')
    p.box(0,52,w,7,'#53746a')
    p.box(0,52,w,1,'#90a589')
    p.box(0,59,w,1,'#8c7462')
    p.box(353,160,w-353,h-160,'#af947b')
    for y in range(161,h,7):
        p.box(353,y,w-353,1,'#9e856f')
    p.box(354,160,w-354,3,'#614f48')
    p.box(354,160,w-354,1,'#d4b18d')
    props=[
        ('exterior_shop_sign','green',165,33),('opening_hours','red',20,61),
        ('wall_clock','wood',310,43),('security_mirror','steel',440,46),
        ('wall_shelving','seafoam',11,113),('bakery_display','seafoam',81,113),
        ('drinks_chiller','seafoam',155,113),('refrigerated_food_display','ivory',223,113),
        ('seafood_display','seafoam',292,114),('rice_sack_display','ivory',365,114),
        ('employee_lockers','steel',405,113),
        ('hanging_aisle_sign','produce',185,155),('stockroom_door','open',402,170),
        ('gondola_aisle','seafoam',16,190),('aisle_end_display','everyday',112,187),
        ('produce_display','vegetables',170,203),('produce_display','fruit',239,203),
        ('chest_freezer','open',286,155),('wooden_produce_crate','fruit',307,233),
        ('wooden_produce_crate','vegetables',274,232),
        ('metal_storage_rack','ivory',359,254),('manager_desk','working',409,281),
        ('delivery_box_stack','mixed',363,287),('plastic_delivery_crate','red',397,297),
        ('hand_trolley','red',438,313),('floor_mat','green',145,298),
        ('magazine_rack','ivory',9,261),('checkout_conveyor','cream',48,267),
        ('checkout_counter','seafoam',112,267),('bagging_counter','seafoam',176,267),
        ('cash_register','ivory',119,249),('payment_terminal','charcoal',149,255),
        ('shopping_trolley','seafoam',36,301),('basket_stack','red',9,297),
    ]
    mount_exceptions={'exterior_shop_sign','wall_clock','security_mirror','opening_hours','hanging_aisle_sign',
                      'cash_register','payment_terminal','floor_mat','stockroom_door'}
    for id,variant,x,y in props:
        im=photo(photos,id,variant)
        if id not in mount_exceptions:
            p.oval(x+3,y-5,im.width-4,9,'#8e7868')
        p.im.alpha_composite(im,(x,y-im.height))
    p.im.save(ROOT/'review'/'market-native.png')
    p.im.resize((w*2,h*2),Image.Resampling.NEAREST).save(ROOT/'review'/'market-preview.png')


def main():
    photos=export()
    contact_sheets(photos)
    market(photos)


if __name__=='__main__':
    main()
