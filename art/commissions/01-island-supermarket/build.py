"""Rebuild the standalone PNG pack and review sheets. Run with Python and Pillow."""
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from draw import Art, accessory, counter, produce, seating, shelf

ROOT = Path(__file__).resolve().parent
GAME = ROOT.parents[2] / 'src/Game/assets/original'
FACES = ('south','west','north','east')
# ID, renderer, role, variant, footprint when south-facing, sprite height.
ENTRIES = (
    ('aisle_start',shelf,'aisle','start',(2,1),36),
    ('aisle_middle',shelf,'aisle','middle',(2,1),36),
    ('aisle_end',shelf,'aisle','end',(2,1),36),
    ('aisle_endcap',shelf,'aisle_end','single',(1,1),34),
    ('wall_shelf',shelf,'wall_shelf','single',(2,1),44),
    ('upright_chiller',shelf,'chiller','single',(2,1),44),
    ('island_freezer',produce,'freezer','single',(2,1),30),
    ('produce_display',produce,'produce','single',(2,1),29),
    ('checkout_lane',counter,'checkout','single',(2,1),31),
    ('cash_register',accessory,'register','single',(1,1),18),
    ('shopping_basket',accessory,'basket','single',(1,1),16),
    ('basket_stack',accessory,'basket','stack',(1,1),18),
    ('stockroom_rack',shelf,'stockroom','single',(2,1),44),
    ('delivery_box',accessory,'box','single',(1,1),16),
    ('delivery_stack',accessory,'box','stack',(1,1),24),
    ('counter_module',counter,'counter','single',(2,1),28),
    ('counter_corner',counter,'counter','corner',(1,1),24),
    ('low_service_counter',counter,'counter','accessible',(2,1),24),
    ('counter_stool',seating,'stool','single',(1,1),19),
    ('dining_chair',seating,'chair','single',(1,1),26),
)


def render(entry, facing):
    name, draw, kind, variant, footprint, height = entry
    side = facing in ('east','west')
    cols, rows = footprint[::-1] if side else footprint
    w = 16*cols
    h = max(height, rows*16)+(8 if side and footprint[0]>1 else 0)
    base = Art((w,h), 172)
    goods = Art((w,h), 15)
    if draw is shelf:
        shelf(base,goods,w,h,facing,kind,variant)
        if kind=='chiller' and facing=='south':
            # Preserve the door mullions on top of the optional merchandise.
            for x in range(4,w-3,13):
                goods.box(x,h-27,1,22,(0,0,0,0))
    elif draw is produce:
        produce(base,goods,w,h,facing,kind=='freezer')
    elif draw is seating:
        seating(base,h,facing,kind=='chair')
    elif draw is counter:
        counter(base,w,h,facing,kind,variant)
    else:
        accessory(base,w,h,facing,kind,variant)
    return (cols,rows),base.image,goods.image


def put(page, sprite, x, y, scale):
    pix = sprite.resize((sprite.width*scale,sprite.height*scale),Image.Resampling.NEAREST)
    page.alpha_composite(pix,(x,y))


def references():
    # First frame is south-facing and uses the 16 px source-scale character set.
    base = GAME/'seaside'
    refs = []
    for name in ('counter','chair','cupboard','traveller','mio'):
        p = base/f'{name}.png'
        refs.append((name,Image.open(p).convert('RGBA')))
    return refs


def review(stocks, empties):
    font = ImageFont.load_default()
    page = Image.new('RGBA',(1150,16+42+5*151+91),'#252c34')
    d = ImageDraw.Draw(page)
    d.text((18,12),'Engawa / Island supermarket    |    Fixtures shown stocked when available    |    2x nearest-neighbour',font=font,fill='#f3e2c8')
    for index,entry in enumerate(ENTRIES):
        name = entry[0]
        x,y = 16+(index%4)*280,44+(index//4)*151
        d.rectangle((x,y,x+272,y+143),fill='#343d46')
        d.text((x+8,y+7),name.replace('_',' ').title(),fill='#f3e2c8',font=font)
        for i,face in enumerate(FACES):
            sprite = stocks.get((name,face),empties[name,face])
            put(page,sprite,x+4+i*67+(66-2*sprite.width)//2,y+118-2*sprite.height,2)
            d.text((x+33+i*67,y+122),face[0].upper(),fill='#b9c1bc',font=font)
    y=44+5*151
    d.text((17,y),'Existing Engawa references at the same scale',font=font,fill='#f3e2c8')
    for i,(name,sprite) in enumerate(references()):
        put(page,sprite,26+i*103,y+66-2*sprite.height,2)
        d.text((26+i*103,y+67),name,font=font,fill='#d8cbb7')
    page.save(ROOT/'contact-sheet.png')


def native_review(stocks, empties):
    floor = Image.open(GAME/'seaside/inside.png').convert('RGBA')
    floor = floor.crop((10,25,138,121))
    page = Image.new('RGBA',(343,242),'#232b32')
    d = ImageDraw.Draw(page)
    font = ImageFont.load_default()
    for x in (10,181):
        for y in (24,120):
            put(page,floor,x,y,1)
            put(page,floor.crop((0,0,24,96)),x+128,y,1)
    d.text((10,6),'Existing fixtures and characters',font=font,fill='#f0e0c8')
    d.text((181,6),'Commission / native resolution',font=font,fill='#f0e0c8')
    placements = [
        ('wall_shelf',7,67),('upright_chiller',43,67),('stockroom_rack',79,67),('delivery_stack',118,65),
        ('aisle_middle',10,119),('produce_display',50,119),('island_freezer',99,119),
        ('checkout_lane',9,168),('counter_module',49,168),('low_service_counter',101,168),
        ('basket_stack',8,202),('dining_chair',45,207),('counter_stool',80,207),('delivery_box',111,205),
    ]
    for name,x,y in placements:
        sprite=stocks.get((name,'south'),empties[name,'south'])
        put(page,sprite,181+x,y-sprite.height,1)
    put(page,empties['cash_register','south'],194,129,1)
    refs = dict(references())
    for name,x,y in [('counter',21,67),('cupboard',78,67),('chair',38,118),('traveller',100,138),('mio',57,174)]:
        im=refs[name]
        put(page,im,x,y-im.height,1)
    # Original scale gauges from numeric standing-frame bounds only.
    for x,y,width,height in [(275,145,16,33),(305,204,24,36)]:
        d.rectangle((x,y-height,x+width-1,y-1),fill='#283941',outline='#e3efcd')
        d.line((x-2,y,x+width+1,y), fill='#d4b060')
        d.text((x+2,y-height+11),str(height),font=font,fill='#e3efcd')
    d.text((181,222),'33-36 px standing height markers',font=font,fill='#f0e0c8')
    page.save(ROOT/'native-review.png')
    page.resize((1029,696),Image.Resampling.NEAREST).save(ROOT/'review-detail.png')


def state_sheet(stocks,empties):
    names=[e[0] for e in ENTRIES if (e[0],'south') in stocks]
    page=Image.new('RGBA',(510,28+76*len(names)),'#242c34')
    d=ImageDraw.Draw(page)
    font=ImageFont.load_default()
    for i,name in enumerate(names):
        y=20+i*76
        d.text((9,y+24),name.replace('_',' '),font=font,fill='#f3e2c8')
        for j,(label,im) in enumerate([('empty',empties[name,'south']),('stocked',stocks[name,'south'])]):
            x=193+j*140
            put(page,im,x,y+57-im.height,1)
            d.text((x,y+62),label,font=font,fill='#d8cbb7')
    page.save(ROOT/'stock-states.png')


def main():
    manifest=[]
    stocks,empties={},{}
    for entry in ENTRIES:
        name=entry[0]
        item={'id': name,'orientations':{}}
        if name == 'cash_register':
            item['mounting'] = 'Countertop prop. Suggested 1×1 surface allocation and zero additional floor collision when mounted. Use front_edge_center_px as the mounting point.'
        if name.startswith('aisle_'):
            item['assembly'] = 'Place start, one or more middle modules, then end along the aisle axis. Endcap is independent and faces out.'
        if name in ('counter_module','counter_corner','low_service_counter'):
            item['assembly'] = 'Align adjacent footprint edges. Orient the corner cutout toward the staff side of the return.'
        folder=ROOT/'sprites'/name
        folder.mkdir(parents=True,exist_ok=True)
        for facing in FACES:
            footprint,base,overlay=render(entry,facing)
            box=base.getbbox()
            assert box and base.mode=='RGBA' and base.getchannel('A').getextrema()==(0,255), (name,facing)
            w,h=base.size
            stateful=entry[1] in (shelf,produce)
            states={'empty' if stateful else 'default':base}
            empties[name,facing]=base
            if overlay.getbbox():
                states['merchandise']=overlay
                states['stocked']=Image.alpha_composite(base,overlay)
                stocks[name,facing]=states['stocked']
                assert states['stocked'].size==base.size and states['stocked'].tobytes()!=base.tobytes()
            paths={}
            for state,im in states.items():
                path=folder/f'{facing}_{state}.png'
                im.save(path)
                paths[state]=path.relative_to(ROOT).as_posix()
            item['orientations'][facing]={
                'footprint_tiles':list(footprint),'image_pixels':[w,h],
                'placement_top_left_px':[0,h-footprint[1]*16],
                'front_edge_center_px':[w//2,h],
                'overhang_px':{'north': h-footprint[1]*16,'south':0,'west':0,'east':0},
                'states': paths,
            }
        manifest.append(item)
    data={
        'source_tile_px':16,'world_tile_px':32,'import_scale':2,
        'coordinate_space':'Image pixel edges, origin top left. Footprint is width by depth in placement cells.',
        'orientation':'Cardinal direction of customer-facing fixture front. For checkout use the open north bay as staff side when south-facing. For bags and boxes, orientation is the handle or label.',
        'assets':manifest,
    }
    (ROOT/'manifest.json').write_text(json.dumps(data,indent=2)+'\n',encoding='utf-8')
    review(stocks,empties)
    native_review(stocks,empties)
    state_sheet(stocks,empties)
    print(f'{len(manifest)} assets, {len(empties)} orientations, {len(stocks)} merchandise layers')


if __name__=='__main__':
    main()
