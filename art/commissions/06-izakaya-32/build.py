"""Export the 32 px izakaya pack. Requires Python 3 and Pillow."""
import importlib.util
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parent
OLD=ROOT.parent/'02-izakaya-and-locale'
MARKET=ROOT.parent/'05-market-32'
STUDY=ROOT.parent/'04-market-resolution-study'
sys.path[:0]=[str(ROOT),str(OLD),str(MARKET),str(ROOT.parent/'01-island-supermarket')]

spec=importlib.util.spec_from_file_location('build_study',STUDY/'build.py')
study=importlib.util.module_from_spec(spec)
sys.modules['build_study']=study
spec.loader.exec_module(study)

from izakaya import ASSETS
import fixtures
import props
from materials import Pixels

FONT=ImageFont.load_default(size=12)
HEAD=ImageFont.load_default(size=16)


def draw_asset(draw,kind,w,h,facing):
    family=draw.__name__
    if family in ('tap','counter','backbar'):
        return getattr(fixtures,family)(w,h,facing,kind)
    if family=='vessel':
        return fixtures.barrel(w,h,facing,kind)
    if family=='dish':
        return props.dish(w,h,kind)
    if family=='kitchen':
        return props.kitchen(w,h,facing,kind)
    if kind in ('lantern','noren'):
        return getattr(props,kind)(w,h)
    return props.legacy_native(draw,w,h,facing,kind)


def overlay(*layers):
    im=layers[0].copy()
    for extra in layers[1:]:
        im.alpha_composite(extra)
    return im


def export():
    old=json.loads((OLD/'manifest.json').read_text(encoding='utf8'))
    assets={a['id']:a for a in old['assets']}
    collection=[]
    previews={}
    for name,draw,kind,_,_,_,mount in ASSETS:
        folder=ROOT/'sprites'/name
        folder.mkdir(parents=True,exist_ok=True)
        entry={'id':name,'mount':mount,'orientations':{}}
        photo={}
        for face,meta in assets[name]['orientations'].items():
            w,h=(2*x for x in meta['canvas_px'])
            states=draw_asset(draw,kind,w,h,face)
            if 'shell' in states:
                shell=states['shell']
                trim=states.get('trim')
                stock=states['contents']
                layers=[trim] if trim is not None and trim.getbbox() else []
                if not layers:
                    states.pop('trim',None)
                states['empty']=overlay(shell,*layers)
                states['stocked']=overlay(shell,stock,*layers)
                assert states['empty'].tobytes()!=states['stocked'].tobytes(),(name,face)
            paths={}
            for label,im in sorted(states.items()):
                assert im.mode=='RGBA' and im.size==(w,h) and im.getbbox(),(name,face,label,im.size)
                path=folder/f'{face}_{label}.png'
                im.save(path)
                paths[label]=path.relative_to(ROOT).as_posix()
            output=dict(meta,canvas_px=[w,h],states=paths)
            for key in ('placement_top_left_px','base_anchor_px','attachment_anchor_px','north_overhang_px'):
                source=meta.get(key)
                if isinstance(source,list):
                    output[key]=[v*2 for v in source]
                elif source is not None:
                    output[key]=source*2
            if 'stocked' in states:
                output['stock_layer_order']=[key for key in ('shell','contents','trim') if key in paths]
            entry['orientations'][face]=output
            photo[face]=states
        collection.append(entry)
        previews[name]=photo
    manifest={
        'source_tile_px':32,'world_tile_px':32,'texture_scale':1,
        'anchor_convention':'Pixel-edge coordinates. Floor fixtures use the base anchor and footprint. Wall and hanging pieces attach at their top anchor.',
        'stock_layers':'Use stock_layer_order back to front, or choose the empty and stocked PNGs directly.',
        'assets':collection,
    }
    (ROOT/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf8')
    print(len(collection),'assets;',sum(len(v['states']) for a in collection for v in a['orientations'].values()),'PNG files')
    return previews,assets


def best(choices):
    for name in ('stocked','empty','default'):
        if name in choices:
            return choices[name]
    raise ValueError('Missing drawable state')


def label(d,x,y,value,anchor=None):
    d.text((x,y),value,font=FONT,fill='#f2dfbf',anchor=anchor)


def catalog(photos):
    count=len(photos)
    cellw,cellh=149,119
    page=Image.new('RGBA',(5*cellw,30+((count+4)//5)*cellh),'#272e38')
    d=ImageDraw.Draw(page)
    d.text((10,6),'Engawa izakaya / 32 px source at 1x',font=HEAD,fill='#f2dfbf')
    for i,(name,views) in enumerate(photos.items()):
        x,y=(i%5)*cellw,(i//5)*cellh+29
        d.rectangle((x+3,y+2,x+cellw-6,y+cellh-5),fill='#3d4748')
        im=best(views['south'])
        page.alpha_composite(im,(x+(cellw-im.width)//2,y+92-im.height))
        label(d,x+cellw//2,y+105,name.replace('_',' '),'mm')
    page.save(ROOT/'review'/'contact-sheet.png')
    direction=[(name,views) for name,views in photos.items() if len(views)>1]
    page=Image.new('RGBA',(620,30+108*((len(direction)+1)//2)),'#272e38')
    d=ImageDraw.Draw(page)
    d.text((10,6),'Fixture directions / south, west, north, east',font=HEAD,fill='#f2dfbf')
    for i,(name,views) in enumerate(direction):
        x,y=(i%2)*310,(i//2)*108+29
        d.rectangle((x+3,y+2,x+305,y+103),fill='#3d4748')
        for j,face in enumerate(('south','west','north','east')):
            im=best(views[face])
            cx=x+40+j*76
            page.alpha_composite(im,(cx-im.width//2,y+83-im.height))
            label(d,cx,y+88,face[0].upper(),'mm')
        label(d,x+155,y+99,name.replace('_',' '),'mm')
    page.save(ROOT/'review'/'directions.png')


def stock_sheet(photos):
    panels=[(name,face,states) for name,views in photos.items() for face,states in views.items()
            if face=='south' and 'stocked' in states]
    page=Image.new('RGBA',(610,30+((len(panels)+1)//2)*119),'#272e38')
    d=ImageDraw.Draw(page)
    d.text((10,6),'Empty / stock overlay / stocked',font=HEAD,fill='#f2dfbf')
    for i,(name,_,states) in enumerate(panels):
        x,y=(i%2)*305,(i//2)*119+30
        d.rectangle((x+3,y+1,x+300,y+114),fill='#3d4748')
        for j,key in enumerate(('empty','contents','stocked')):
            im=states[key]
            page.alpha_composite(im,(x+j*100+(105-im.width)//2,y+98-im.height))
        label(d,x+152,y+107,name.replace('_',' '),'mm')
    page.save(ROOT/'review'/'stock-layers.png')


def compare(photos,assets):
    hero=('triple_beer_tap','wooden_barrel','wrapped_sake_cask','beer_keg','bottle_backbar')
    page=Image.new('RGBA',(578,242),'#272e38')
    d=ImageDraw.Draw(page)
    for j,text in enumerate(('Earlier art / 16 px at 2x','Redraw / 32 px at 1x')):
        label(d,10,5+j*119,text)
    for i,name in enumerate(hero):
        previous=assets[name]['orientations']['south']['states']
        path=previous.get('stocked',previous.get('default'))
        with Image.open(OLD/path) as src:
            old=src.convert('RGBA').resize((src.width*2,src.height*2),Image.Resampling.NEAREST)
        new=best(photos[name]['south'])
        assert old.size==new.size
        x=7+i*115
        for j,im in enumerate((old,new)):
            y=22+j*119
            d.rectangle((x,y,x+108,y+96),fill='#3d4748')
            page.alpha_composite(im,(x+(108-im.width)//2,y+79-im.height))
            label(d,x+54,y+88,name.replace('_',' '),'mm')
    page.resize((1156,484),Image.Resampling.NEAREST).save(ROOT/'review'/'hardware-comparison.png')


def room(photos):
    w,h=412,249
    p=Pixels((w,h),822)
    p.box(0,0,w,h,'#8b644a')
    p.box(0,0,w,51,'#cbb18c')
    for y in range(1,51,11):
        p.box(0,y,w,1,'#b59b7e')
        for x in range(y%13,w,23):
            p.box(x,y+1,1,8,'#bfa484')
    p.box(0,48,w,7,'#5c3f3b')
    p.box(0,48,w,1,'#ae8057')
    for y in range(55,h,7):
        for x in range(-((y//7)*13)%31-31,w,31):
            ramp=('#8a624a','#956b51','#9c7052','#96684e','#885f49')
            p.box(x,y,30,6,p.rng.choice(ramp))
            p.box(x,y,30,1,'#b88861')
            p.box(x+p.rng.randrange(3,20),y+3,4,1,'#a77a56')
    # Tatami edge and thresholds between the drinking area and the room's back corner.
    p.box(251,171,w-251,h-171,'#949268')
    for y in range(173,h,2):
        p.box(252,y,w-252,1,'#a5a071')
    for x in (251,333,411):
        p.box(x,171,2,h-171,'#515c4b')
    p.box(251,171,w-251,2,'#545a43')
    objects=[
        ('wooden_menu_slats',54,42),('wooden_menu_slats',159,42),
        ('chalkboard_menu',283,52),('indigo_noren',338,52),
        ('bottle_backbar',30,104),('glass_backbar',96,104),('bottle_backbar',162,104),
        ('red_chochin',3,76),('red_chochin',226,69),('red_chochin',317,70),
        ('yakitori_grill',258,100),('prep_counter',326,104),('rinse_sink',375,142),
        ('bottle_crate',342,136),('beer_keg',299,142),('wrapped_sake_cask',5,123),
        ('bar_counter',31,155),('bar_counter',95,155),('service_counter',159,155),
        ('triple_beer_tap',81,132),('single_beer_tap',155,134),('condiment_caddy',29,129),
        ('draft_beer_mug',51,132),('bar_stool',41,182),('bar_stool',105,182),('bar_stool',173,182),
        ('wooden_barrel',11,217),('lacquer_booth',264,183),('lacquer_booth',336,183),
        ('tatami_low_table',262,211),('tatami_low_table',335,211),
        ('yakitori_plate',261,194),('edamame_plate',334,194),('tokkuri_and_cups',281,207),('draft_beer_mug',306,207),
        ('indigo_zabuton',279,235),('indigo_zabuton',352,235),
    ]
    hang={'red_chochin','indigo_noren','wooden_menu_slats','chalkboard_menu',
          'triple_beer_tap','single_beer_tap','condiment_caddy','draft_beer_mug',
          'yakitori_plate','edamame_plate','tokkuri_and_cups'}
    for name,x,y in objects:
        im=best(photos[name]['south'])
        if name not in hang:
            p.oval(x+4,y-5,im.width-7,8,'#634638')
        p.im.alpha_composite(im,(x,y-im.height))
    for x,y,width,height in ((58,244,16,33),(164,238,24,36)):
        p.box(x,y-height,width,height,'#4b4540')
        p.line([(x,y),(x,y-height),(x+width-1,y-height),(x+width-1,y)],'#ead5af')
        label(p.d,x+width//2,y-height//2,str(height),'mm')
    p.im.save(ROOT/'review'/'izakaya-native.png')
    p.im.resize((w*2,h*2),Image.Resampling.NEAREST).save(ROOT/'review'/'izakaya-preview.png')


def main():
    (ROOT/'review').mkdir(exist_ok=True)
    previews,assets=export()
    catalog(previews)
    stock_sheet(previews)
    compare(previews,assets)
    room(previews)


if __name__=='__main__':
    main()
