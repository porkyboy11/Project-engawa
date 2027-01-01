"""Build the complete supermarket commission with Python 3 and Pillow."""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parent
GAME=ROOT.parents[2]/'src/Game/assets/original'
sys.path.insert(0,str(ROOT.parent/'01-island-supermarket'))

from displays import fixture, display
from equipment import checkout, payment, carrier, backroom, decor

FACES=('south','west','north','east')
FONT=ImageFont.load_default()
# Drawing family, mode, footprint, standing canvas height, variants, mount.
CATALOG=(
    ('Displays',[
        ('gondola_aisle',fixture,'aisle',(3,1),36,('seafoam','ivory'),'floor'),
        ('wall_shelving',fixture,'wall',(2,1),41,('seafoam','ivory'),'floor'),
        ('aisle_end_display',fixture,'endcap',(1,1),30,('everyday','promotion'),'floor'),
        ('drinks_chiller',fixture,'drinks',(2,1),43,('seafoam','ivory'),'floor'),
        ('refrigerated_food_display',fixture,'food',(2,1),42,('seafoam','ivory'),'floor'),
        ('chest_freezer',display,'freezer',(2,1),26,('closed','open'),'floor'),
        ('produce_display',display,'produce',(2,1),26,('fruit','vegetables'),'floor'),
        ('wooden_produce_crate',display,'crate',(1,1),24,('empty','fruit','vegetables'),'floor'),
        ('bakery_display',fixture,'bakery',(2,1),33,('seafoam','ivory'),'floor'),
        ('seafood_display',display,'seafood',(2,1),27,('seafoam','ivory'),'floor'),
        ('rice_sack_display',fixture,'rice',(1,1),29,('seafoam','ivory'),'floor'),
        ('magazine_rack',fixture,'magazine',(1,1),30,('seafoam','ivory'),'floor'),
        ('seasonal_stand',fixture,'seasonal',(1,1),31,('spring','autumn'),'floor'),
    ]),
    ('Checkout',[
        ('checkout_counter',checkout,'counter',(2,1),26,('seafoam','cream'),'floor'),
        ('checkout_conveyor',checkout,'conveyor',(2,1),27,('seafoam','cream'),'floor'),
        ('cash_register',payment,'register',(1,1),15,('ivory','charcoal'),'counter'),
        ('payment_terminal',payment,'terminal',(1,1),17,('ivory','charcoal'),'counter'),
        ('money_tray',payment,'money_tray',(1,1),12,('seafoam','charcoal'),'counter'),
        ('bagging_counter',checkout,'bagging',(2,1),27,('seafoam','cream'),'floor'),
        ('shopping_basket',carrier,'basket',(1,1),16,('seafoam','red'),'item'),
        ('basket_stack',carrier,'stack',(1,1),19,('seafoam','red'),'floor'),
        ('shopping_trolley',carrier,'cart',(1,1),25,('seafoam','red'),'floor'),
        ('trolley_return',carrier,'return',(2,1),25,('seafoam','red'),'floor'),
        ('service_bell',payment,'bell',(1,1),13,('brass','steel'),'counter'),
    ]),
    ('Backroom',[
        ('delivery_box',backroom,'box',(1,1),16,('closed','open'),'floor'),
        ('delivery_box_stack',backroom,'box_stack',(1,1),24,('sealed','mixed'),'floor'),
        ('metal_storage_rack',fixture,'storage',(2,1),40,('seafoam','ivory'),'floor'),
        ('wooden_pallet',backroom,'pallet',(2,1),16,('light','dark'),'floor'),
        ('plastic_delivery_crate',backroom,'crate',(1,1),16,('seafoam','red'),'floor'),
        ('hand_trolley',carrier,'hand_trolley',(1,1),28,('seafoam','red'),'floor'),
        ('industrial_fridge',backroom,'fridge',(2,1),43,('closed','open'),'floor'),
        ('employee_lockers',backroom,'lockers',(2,1),40,('steel','green'),'floor'),
        ('folding_step_ladder',backroom,'ladder',(1,1),27,('open','folded'),'floor'),
        ('manager_desk',backroom,'desk',(2,1),27,('bare','working'),'floor'),
        ('stockroom_door',backroom,'door',(1,1),37,('closed','open'),'wall'),
    ]),
    ('Decor',[
        ('hanging_aisle_sign',decor,'aisle',(2,1),16,('produce','fish'),'hanging'),
        ('promotional_sign',decor,'promotion',(1,1),18,('red','green'),'wall'),
        ('price_card',decor,'price',(1,1),13,('red','green'),'counter'),
        ('sale_banner',decor,'banner',(1,1),26,('sale','rice'),'hanging'),
        ('opening_hours',decor,'hours',(1,1),20,('red','green'),'wall'),
        ('open_closed_sign',decor,'open',(2,1),15,('open','closed'),'wall'),
        ('floor_mat',decor,'mat',(2,1),16,('green','blue'),'floor'),
        ('wall_clock',decor,'clock',(1,1),16,('wood','steel'),'wall'),
        ('fluorescent_fixture',decor,'fluorescent',(2,1),8,('lit','unlit'),'hanging'),
        ('security_mirror',decor,'mirror',(1,1),16,('wood','steel'),'wall'),
        ('exterior_shop_sign',decor,'exterior',(3,1),16,('green','red'),'wall'),
    ]),
)
ROTATES={'gondola_aisle','wall_shelving','aisle_end_display','drinks_chiller',
         'refrigerated_food_display','produce_display','bakery_display','seafood_display',
         'checkout_counter','checkout_conveyor','bagging_counter','cash_register',
         'shopping_basket','metal_storage_rack'}


def offset(a,g):
    assert a.size==g.size and a.mode==g.mode=='RGBA'
    return Image.alpha_composite(a,g)


def save():
    assets=[]
    reviews={}
    for group,entries in CATALOG:
        reviews[group]={}
        for item,draw,kind,fp,h,variants,mount in entries:
            target=ROOT/'sprites'/group.lower()/item
            target.mkdir(parents=True,exist_ok=True)
            entry={'id':item,'group':group,'mount':mount,'variants':{}}
            for finish in variants:
                views={}
                for facing in FACES if item in ROTATES else ('south',):
                    side=facing in ('east','west')
                    cols,rows=fp[::-1] if side and mount=='floor' else fp
                    w=cols*16
                    height=max(rows*16,h) if mount=='floor' else h
                    if side and cols!=fp[0]:
                        height+=6
                    states=draw(w,height,facing,kind,finish)
                    if 'merchandise' in states:
                        if states['merchandise'].getbbox():
                            states['stocked']=offset(states['empty'],states['merchandise'])
                        else:
                            states.pop('merchandise')
                    paths={}
                    for state,img in states.items():
                        assert img.size==(w,height) and img.mode=='RGBA' and img.getbbox(), (item,state)
                        path=target/f'{finish}_{facing}_{state}.png'
                        img.save(path)
                        paths[state]=path.relative_to(ROOT).as_posix()
                    ground=mount=='floor'
                    views[facing]={
                        'canvas_px':[w,height],'footprint_tiles':[cols,rows] if ground else [0,0],
                        'allocation_tiles':[cols,rows],
                        'placement_top_left_px':[0,height-rows*16] if ground else None,
                        'base_anchor_px':[w//2,height],
                        'attachment_anchor_px':[w//2,0] if mount in ('wall','hanging') else [w//2,height] if not ground else None,
                        'north_overhang_px':height-rows*16 if ground else None,'states':paths,
                    }
                    if facing=='south':
                        reviews[group].setdefault(item,{})[finish]=states
                entry['variants'][finish]=views
            assets.append(entry)
    manifest={
        'source_tile_px':16,'world_tile_px':32,'scale':2,
        'coordinates':'Pixel-edge coordinates. Placement origin is the upper left of its physical floor rectangle. Mount points for wall and hanging elements are measured at the top edge.',
        'assets':assets,
    }
    (ROOT/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf8')
    return manifest,reviews


def paste(page,sprite,x,y,zoom=1):
    if zoom!=1:
        sprite=sprite.resize((round(sprite.width*zoom),round(sprite.height*zoom)),Image.Resampling.NEAREST)
    page.alpha_composite(sprite,(int(x),int(y)))


def catalog(reviews):
    path=ROOT/'review'
    path.mkdir(exist_ok=True)
    for group,entries in reviews.items():
        width,height=192,140
        page=Image.new('RGBA',(4*width,30+((len(entries)+3)//4)*height),'#262e37')
        d=ImageDraw.Draw(page)
        d.text((10,8),'Engawa island market  /  '+group+'  /  game scale',font=FONT,fill='#f6e4c4')
        for i,(item,finishes) in enumerate(entries.items()):
            x,y=i%4*width,i//4*height+30
            d.rectangle((x+3,y,x+width-5,y+height-5),fill='#39474b')
            lane=(width-10)//len(finishes)
            for j,(finish,states) in enumerate(finishes.items()):
                img=states.get('stocked',next(iter(states.values())))
                art=img.crop(img.getbbox())
                zoom=min(2,(lane-6)/art.width)
                cx=x+5+j*lane+lane//2
                paste(page,art,cx-round(art.width*zoom)//2,y+height-37-round(art.height*zoom),zoom)
                d.text((cx,y+height-31),finish,font=FONT,fill='#c5d3c0',anchor='mm')
            d.text((x+width//2,y+height-15),item.replace('_',' ').title(),font=FONT,fill='#f6e4c4',anchor='mm')
        page.save(path/(group.lower()+'.png'))
    layered=[]
    for item,variants in reviews['Displays'].items():
        for finish,states in variants.items():
            if 'stocked' in states:
                layered.append((item,finish,states))
                break
    page=Image.new('RGBA',(596,32+108*((len(layered)+1)//2)),'#262e37')
    d=ImageDraw.Draw(page)
    d.text((10,6),'Empty   /   merchandise   /   stocked · aligned native canvases at game scale',font=FONT,fill='#f6e4c4')
    for i,(item,finish,states) in enumerate(layered):
        x,y=(i%2)*298,(i//2)*108+25
        d.rectangle((x+2,y,x+294,y+105),fill='#39474b')
        for j,state in enumerate(('empty','merchandise','stocked')):
            img=states[state]
            paste(page,img,x+4+j*98+(96-img.width*2)//2,y+87-img.height*2,2)
        d.text((x+149,y+96),item.replace('_',' ').title()+' / '+finish,font=FONT,fill='#e9dfc8',anchor='mm')
    page.save(path/'stock-layers.png')


def scene(reviews):
    pool={k:v for entries in reviews.values() for k,v in entries.items()}
    page=Image.new('RGBA',(352,210),'#5b4c43')
    d=ImageDraw.Draw(page)
    for y in range(26,210,8):
        for x in range(-8,352,8):
            tone=(x//8+3*(y//8))%7
            colors=('#b5a58e','#bbac94','#b8a891','#c0ae94','#b7a88e','#beac94','#bcad94')
            d.rectangle((x,y,x+7,y+7),fill=colors[tone])
            d.line((x,y+7,x+7,y+7),fill='#a79681')
            d.point((x+3,y+4),fill='#c8b69c')
    d.rectangle((0,0,351,25),fill='#e6d2b2')
    d.rectangle((0,19,351,25),fill='#5a7770')
    d.line((0,20,351,20),fill='#91aa93')
    d.rectangle((257,108,351,209),fill='#a59178')
    for y in range(109,210,8):
        d.line((258,y,351,y),fill='#94816e')
    d.rectangle((254,102,351,108),fill='#615348')
    d.line((255,102,351,102),fill='#dbc19b')
    placements=[
       ('exterior_shop_sign','green',148,19),('opening_hours','red',12,23),
       ('wall_clock','wood',311,22),('security_mirror','steel',334,22),
       ('wall_shelving','seafoam',12,56),('bakery_display','seafoam',48,56),
       ('drinks_chiller','seafoam',95,56),('refrigerated_food_display','seafoam',130,56),
       ('seafood_display','seafoam',165,56),('rice_sack_display','seafoam',204,56),
       ('chest_freezer','closed',226,56),('industrial_fridge','closed',273,63),
       ('employee_lockers','steel',314,63),('hanging_aisle_sign','produce',36,75),
       ('gondola_aisle','seafoam',12,107),('aisle_end_display','promotion',62,108),
       ('gondola_aisle','ivory',99,107),('seasonal_stand','spring',153,109),
       ('produce_display','vegetables',185,107),('produce_display','fruit',219,107),
       ('stockroom_door','open',275,104),('magazine_rack','seafoam',9,161),
       ('checkout_conveyor','seafoam',50,157),('checkout_counter','seafoam',82,157),
       ('bagging_counter','seafoam',114,157),('cash_register','ivory',86,136),
       ('payment_terminal','charcoal',101,141),('price_card','red',188,129),
       ('wooden_produce_crate','fruit',200,133),('wooden_produce_crate','vegetables',220,133),
       ('metal_storage_rack','seafoam',278,158),('manager_desk','working',314,158),
       ('delivery_box_stack','mixed',283,181),('plastic_delivery_crate','red',306,181),
       ('hand_trolley','red',333,188),('basket_stack','red',11,195),
       ('shopping_trolley','seafoam',33,194),('trolley_return','seafoam',52,201),
       ('floor_mat','green',127,203),('sale_banner','sale',229,172),
    ]
    for name,finish,x,y in placements:
        states=pool[name][finish]
        img=states.get('stocked',next(iter(states.values())))
        if name not in ('price_card','cash_register','payment_terminal','hanging_aisle_sign','opening_hours',
                       'security_mirror','exterior_shop_sign','wall_clock','sale_banner','floor_mat','stockroom_door'):
            shadow=Image.new('RGBA',page.size)
            pen=ImageDraw.Draw(shadow)
            pen.ellipse((x+3,y-3,x+img.width-2,y+2),fill='#493a3941')
            page.alpha_composite(shadow)
        paste(page,img,x,y-img.height)
    d=ImageDraw.Draw(page)
    for x,y,ww,hh in ((164,158,16,33),(191,193,24,36)):
        d.rectangle((x,y-hh,x+ww-1,y-1),outline='#f8efd8',fill='#293a3c')
        d.text((x+ww//2,y-hh//2),str(hh),font=FONT,fill='#f8efd8',anchor='mm')
    page.save(ROOT/'review'/'native-market.png')
    page.resize((1056,630),Image.Resampling.NEAREST).save(ROOT/'review'/'market-preview.png')


def compare_scale(reviews):
    page=Image.new('RGBA',(344,134),'#303839')
    d=ImageDraw.Draw(page)
    d.text((10,8),'Original furniture',font=FONT,fill='#f6e4c4')
    d.text((10,58),'New market fixtures / native source pixels',font=FONT,fill='#f6e4c4')
    d.line((10,49,331,49),fill='#778476')
    d.line((10,115,331,115),fill='#778476')
    for i,name in enumerate(('counter','chair','cupboard','traveller','mio')):
        with Image.open(GAME/'seaside'/f'{name}.png') as img:
            sprite=img.convert('RGBA')
        paste(page,sprite,12+i*51,49-sprite.height)
    for i,(category,key,finish) in enumerate([
        ('Checkout','checkout_counter','seafoam'),('Displays','wooden_produce_crate','fruit'),
        ('Displays','gondola_aisle','seafoam'),('Displays','drinks_chiller','seafoam'),
        ('Backroom','metal_storage_rack','seafoam')]):
        states=reviews[category][key][finish]
        img=states.get('stocked',next(iter(states.values())))
        paste(page,img,8+i*51,115-img.height)
    d=ImageDraw.Draw(page)
    for x,w,h in ((271,16,33),(302,24,36)):
        d.rectangle((x,115-h,x+w-1,114),fill='#29393c',outline='#f2e4c6')
        d.text((x+w//2,111-h//2),str(h),font=FONT,fill='#f2e4c6',anchor='mm')
    d.text((259,119),'Memao scale',font=FONT,fill='#f6e4c4')
    page.save(ROOT/'review'/'native-fit.png')


def main():
    manifest,reviews=save()
    catalog(reviews)
    scene(reviews)
    compare_scale(reviews)
    print(len(manifest['assets']),'market assets')


if __name__=='__main__':
    main()
