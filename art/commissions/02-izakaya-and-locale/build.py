"""Build the artwork-only commission with Python and Pillow."""
import csv
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parent
PROJECT=ROOT.parents[2]
GAME=PROJECT/'src/Game/assets/original'
FIRST=ROOT.parent/'01-island-supermarket'
sys.path[:0]=[str(FIRST),str(PROJECT/'art/source')]

from draw import Art
from audit import native_cell, revised
from flora import PLANTS, draw as plant
from izakaya import ASSETS
from locales import GROUPS
from engawa_street import SPRITES as STREET

FONT=ImageFont.load_default()
PAPER='#ecd7b4'
FACES=('south','west','north','east')


def place(canvas,sprite,x,y,scale=1):
    if scale!=1:
        sprite=sprite.resize((sprite.width*scale,sprite.height*scale),Image.Resampling.NEAREST)
    canvas.alpha_composite(sprite,(x,y))


def sheet(entries,path,title,cols=5,cell=(142,122),zoom=2):
    w,h=cell
    page=Image.new('RGBA',(cols*w,30+((len(entries)+cols-1)//cols)*h),'#262e37')
    draw=ImageDraw.Draw(page)
    draw.text((9,8),title,font=FONT,fill=PAPER)
    for i,(name,sprite) in enumerate(entries):
        x,y=i%cols*w,i//cols*h+30
        draw.rectangle((x+3,y+2,x+w-5,y+h-5),fill='#39474a')
        art=sprite.crop(sprite.getbbox())
        size=min(zoom,(w-13)/art.width,(h-30)/art.height)
        art=art.resize((max(1,round(art.width*size)),max(1,round(art.height*size))),Image.Resampling.NEAREST)
        place(page,art,x+(w-art.width)//2,y+h-23-art.height)
        draw.text((x+w//2,y+h-16),name,font=FONT,fill=PAPER,anchor='mm')
    page.save(path)


def alpha_bounds(img):
    return img.getchannel('A').point(lambda pixel: 255 if pixel>=160 else 0).getbbox()


def dimensions(img):
    x,y,r,b=alpha_bounds(img)
    return (r-x,b-y)


def audit():
    out=ROOT/'locale-review'
    out.mkdir(exist_ok=True)
    rows=[]
    for key,heading,entries in GROUPS:
        if key=='waterfront':
            continue
        path=GAME/'locales'/f'{key}.png'
        atlas=Image.open(path).convert('RGBA')
        icons=Image.open(path.with_name(key+'_brushes.png')).convert('RGBA')
        proposed=atlas.copy()
        comparisons=[]
        for i,(name,*_) in enumerate(entries):
            src=native_cell(atlas,i)
            new,note=revised(key,i,src,GAME,FIRST)
            changed=new is not src
            rows.append((key,i%5,i//5,name,*dimensions(src),*dimensions(new),'revise' if changed else 'keep',note))
            if not changed:
                continue
            pos=(i%5,i//5)
            proposed.paste(new,(pos[0]*192,pos[1]*176))
            icon=new.crop(new.getbbox())
            icon.thumbnail((30,30),Image.Resampling.NEAREST)
            tile=Image.new('RGBA',(32,32))
            tile.alpha_composite(icon,((32-icon.width)//2,31-icon.height))
            icons.paste(tile,(pos[0]*32,pos[1]*32))
            pair=Image.new('RGBA',(180,96))
            for j,card in enumerate((src,new)):
                art=card.crop(card.getbbox())
                art.thumbnail((86,86),Image.Resampling.NEAREST)
                place(pair,art,j*90+(90-art.width)//2,92-art.height)
            comparisons.append((name,pair))
        if comparisons:
            proposed.save(out/f'{key}.png')
            icons.save(out/f'{key}_brushes.png')
            sheet(comparisons,out/f'{key}-comparison.png',heading+'  /  original left, revision right',
                  cols=4,cell=(196,122),zoom=1)
    for key,names in (
        ('engawa_street',[n for n,_ in STREET]),
        ('engawa_garden',['Stone lantern','Basin','Maple','Hydrangea','Cosmos','Screen','Steps','Shore rocks']),
    ):
        atlas=Image.open(GAME/'locales'/f'{key}.png').convert('RGBA')
        for i,name in enumerate(names):
            w,h=dimensions(atlas.crop((i*192,0,(i+1)*192,176)))
            rows.append((key,i,0,name,w,h,w,h,'keep','Already authored as the compact Engawa street or garden set.'))
    with (out/'audit.csv').open('w',encoding='utf8',newline='') as f:
        writer=csv.writer(f)
        writer.writerow(('atlas','column','row','name','old_width_px','old_height_px','new_width_px','new_height_px','decision','reason'))
        writer.writerows(rows)
    print(sum(row[-2]=='revise' for row in rows),'revised of',len(rows),'audited brushes')


def build_izakaya():
    catalog=[]
    preview={}
    entries=[]
    for name,draw,kind,fp,height,rotates,mount in ASSETS:
        item={'id':name,'mount':mount,'orientations':{}}
        folder=ROOT/'izakaya'/name
        folder.mkdir(exist_ok=True,parents=True)
        for face in (FACES if rotates else ('south',)):
            side=face in ('west','east')
            width,depth=fp[::-1] if side and mount=='floor' else fp
            w=width*16
            h=max(height,16*depth if mount=='floor' else height)
            a,g=Art((w,h),27),Art((w,h),90)
            draw(a,g,w,h,face,kind)
            states={'default':a.image}
            if g.image.getbbox():
                states={'empty':a.image,'contents':g.image,'stocked':Image.alpha_composite(a.image,g.image)}
                assert states['stocked'].tobytes()!=states['empty'].tobytes()
            files={}
            for state,img in states.items():
                assert img.getbbox() and img.mode=='RGBA'
                path=folder/f'{face}_{state}.png'
                img.save(path)
                files[state]=path.relative_to(ROOT).as_posix()
            ground=[width,depth] if mount=='floor' else [0,0]
            item['orientations'][face]={
                'footprint_tiles':ground,'allocation_tiles':list(fp) if mount!='floor' else ground,
                'canvas_px':[w,h],'placement_top_left_px':[0,h-16*depth] if mount=='floor' else None,
                'north_overhang_px':h-16*depth if mount=='floor' else None,
                'base_anchor_px':[w//2,h],
                'attachment_anchor_px':[w//2,0] if mount in ('hanging','wall') else [w//2,h] if mount=='counter' else None,
                'states':files,
            }
            sprite=states.get('stocked',a.image)
            catalog.append((name.replace('_',' ')+' · '+face[0].upper(),sprite))
            if face=='south':
                preview[name]=sprite
                entries.append((name.replace('_',' '),sprite))
        manifest.append(item)
    return preview,entries,catalog


def layout(preview):
    floor=Image.open(GAME/'seaside/inside.png').convert('RGBA').crop((12,25,143,49))
    page=Image.new('RGBA',(336,191),'#26323b')
    for y in range(0,page.height,floor.height):
        for x in range(0,page.width,floor.width):
            place(page,floor,x,y)
    a=ImageDraw.Draw(page)
    a.rectangle((0,0,335,23),fill='#734b40')
    a.rectangle((0,21,335,23),fill='#492d34')
    props=[
        ('wooden_menu_slats',36,21),('wooden_menu_slats',145,21),('chalkboard_menu',259,30),
        ('bottle_backbar',24,52),('glass_backbar',58,52),('bottle_backbar',92,52),
        ('wrapped_sake_cask',3,52),('yakitori_grill',158,53),('prep_counter',199,53),
        ('ice_bin',232,53),('rinse_sink',252,53),('bottle_crate',291,61),('beer_keg',308,62),
        ('bar_counter',24,92),('service_counter',56,92),('bar_counter',88,92),
        ('bar_return',120,92),('triple_beer_tap',54,77),('single_beer_tap',100,77),
        ('condiment_caddy',27,76),('bar_stool',31,111),('bar_stool',65,111),('bar_stool',102,111),
        ('indigo_noren',282,25),('red_chochin',5,45),('red_chochin',315,40),
        ('izakaya_chair',28,138),('izakaya_chair',79,138),('wooden_barrel',7,177),
        ('lacquer_booth',226,113),('lacquer_booth',272,113),
        ('indigo_zabuton',233,161),('indigo_zabuton',279,161),
    ]
    table=Image.open(GAME/'seaside/table.png').convert('RGBA')
    for x in (21,72):
        place(page,table,x,137)
    a.rectangle((212,113,319,174),fill='#8f8c52')
    for y in range(113,175,2):
        a.line((213,y,318,y),fill='#96935c')
    for x in (212,265,319):
        a.line((x,113,x,174),fill='#4b5a49',width=2)
    props.extend([('tatami_low_table',226,145),('tatami_low_table',272,145)])
    props.extend([('yakitori_plate',226,137),('edamame_plate',272,137),
                  ('tokkuri_and_cups',281,139),('draft_beer_mug',248,140)])
    for name,x,y in props:
        sprite=preview[name]
        place(page,sprite,x,y-sprite.height)
    a=ImageDraw.Draw(page)
    for x,y,w,h in [(152,113,16,33),(177,123,24,36)]:
        a.rectangle((x,y-h,x+w-1,y-1),fill='#273b42',outline='#e0e6bd')
        a.text((x+2,y-h+10),str(h),font=FONT,fill='#e0e6bd')
    a.rectangle((0,180,215,190),fill='#25343a')
    a.text((4,180),'Memao scale markers in native pixels',font=FONT,fill=PAPER)
    page.save(ROOT/'izakaya-native.png')
    page.resize((1008,573),Image.Resampling.NEAREST).save(ROOT/'izakaya-preview.png')


manifest=[]
def main():
    preview,entries,catalog=build_izakaya()
    sheet(entries,ROOT/'izakaya-contact.png','Engawa / Bar and izakaya / front views')
    sheet(catalog,ROOT/'izakaya-orientations.png','Engawa / All fixture elevations')
    layout(preview)
    flowers=[]
    (ROOT/'flora').mkdir(exist_ok=True)
    for name,form,ramp,height,footprint in PLANTS:
        img=plant(form,ramp,height)
        path=ROOT/'flora'/f'{name}.png'
        img.save(path)
        flowers.append((name.replace('_',' '),img))
        manifest.append({'id':name,'mount':'decorative ground',
                         'orientations':{'south':{'footprint_tiles':list(footprint),'canvas_px':[192,176],
                        'placement_top_left_px':[96-footprint[0]*8,160-footprint[1]*8],
                        'base_anchor_px':[96,160],'states':{'default':path.relative_to(ROOT).as_posix()}}}})
    sheet(flowers,ROOT/'flora-contact.png','Engawa / Coastal and garden planting',cols=4)
    data={'source_tile_px':16,'world_tile_px':32,'import_scale':2,
          'coordinate_space':'Image pixels from top left. Base anchors use pixel-edge coordinates. Flora anchors are the placement centre. Furniture base anchors are the front edge centre.',
          'assets':manifest}
    (ROOT/'manifest.json').write_text(json.dumps(data,indent=2)+'\n',encoding='utf8')
    audit()
    print(len(ASSETS),'izakaya objects and',len(PLANTS),'flora brushes')


if __name__=='__main__':
    main()
