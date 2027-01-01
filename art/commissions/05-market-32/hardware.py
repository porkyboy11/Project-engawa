"""Native checkout and small fixture detail passes."""
from build_study import checkout, register
from materials import (Pixels, FixtureCanvas, edging, worktop, screw, mix, value,
                       CEDAR, TEAL, STEEL, CREAM, LEAF, RED, GOLD, BLUE, INK)


def checkout_native(w,h,face,kind,finish):
    if kind=='counter' and face=='south' and finish=='seafoam':
        return {'default':checkout()}
    p=Pixels((w,h),90)
    side=face in ('east','west')
    rear=face=='north'
    enamel=CREAM if finish=='cream' else TEAL
    y=h-(52 if side else 43)
    depth=24 if side else 15
    p.box(4,h-6,8,6,INK)
    p.box(w-12,h-6,8,6,INK)
    edging(p,1,y+12,w-2,h-y-17,enamel)
    panel_y=y+depth+7
    if rear:
        p.box(5,panel_y,w-10,h-panel_y-7,enamel[0])
        p.box(6,h-13,w-12,2,enamel[2])
        p.box(w//2-1,panel_y,3,h-panel_y-8,enamel[1])
        p.line([(8,h-16),(w-8,h-16)],CEDAR[2])
    else:
        for x in range(5,w-7,21 if side else 29):
            width=min(25,w-x-5)
            edging(p,x,panel_y,width,h-panel_y-7,enamel)
            p.box(x+width-9,panel_y+4,5,2,STEEL[4])
            p.box(x+width-8,panel_y+6,4,1,STEEL[0])
    p.box(5,h-9,w-10,3,enamel[0])
    worktop(p,0,y,w,depth,CEDAR)
    if kind=='conveyor':
        x=(5 if face=='west' else 8) if side else 8 if not rear else 27
        width=w-x-6 if side else min(w-x-5,27)
        edging(p,x,y+2,width,depth-1,STEEL)
        p.box(x+3,y+4,width-6,depth-6,'#303640')
        for v in range(y+5,y+depth-2,3):
            p.box(x+4,v,width-8,1,'#434b55')
            p.box(x+5,v+1,width-9,1,'#343e46')
        p.box(x+2,y+3,1,depth-4,STEEL[4])
        p.box(x+width-4,y+depth-4,3,2,RED[2])
        screw(p,x+width-5,y+3,STEEL)
    if kind=='bagging':
        edging(p,5,y+2,w-10,depth-1,STEEL,'glazed')
        p.line([(8,y+depth-4),(13,y+6),(w-12,y+6)],STEEL[4])
        for x in (10,w-12):
            p.box(x,y-6,2,12,STEEL[0])
            p.box(x,y-6,1,10,STEEL[4])
        p.box(10,y-6,w-20,2,STEEL[2])
        p.poly([(12,y-3),(20,y-3),(22,y+4),(11,y+4)],CREAM[3])
        p.line([(13,y-3),(14,y+3)],CREAM[4])
    return {'default':p.im}


def register_native(w,h,face,finish):
    if face=='south' and finish=='ivory':
        return {'default':register()}
    if face=='south':
        original=register()
        palette={CREAM[i]:STEEL[i] for i in range(5)}
        pixels=original.load()
        for y in range(h):
            for x in range(w):
                r,g,b,a=pixels[x,y]
                replacement=palette.get(f'#{r:02x}{g:02x}{b:02x}') if a==255 else None
                if replacement:
                    pixels[x,y]=tuple(bytes.fromhex(replacement.removeprefix('#')))+(255,)
        return {'default':original}
    p=Pixels((w,h))
    ramp=CREAM if finish=='ivory' else STEEL
    worktop(p,1,h-12,w-2,7,ramp)
    edging(p,2,h-8,w-4,7,ramp)
    x=4 if face=='west' else 11 if face=='east' else 7
    edging(p,x,3,18,13,ramp)
    if face=='north':
        edging(p,10,6,12,5,TEAL)
        p.box(13,8,4,1,LEAF[4])
        p.box(20,11,3,5,STEEL[2])
    else:
        bevel_x=x+2 if face=='west' else x+10
        edging(p,bevel_x,5,6,8,STEEL)
        for y in range(7,12,2):
            p.box(bevel_x+1,y,3,1,STEEL[4])
        p.line([(x+2,16),(x+12,16),(x+15,19)],STEEL[2])
        for u in range(x+3,min(w-2,x+14),3):
            p.box(u,18,2,2,STEEL[3])
    p.box(w//2-3,h-5,6,1,ramp[1])
    return {'default':p.im}


def native_recipe(module,draw,w,h,face,kind,finish):
    """Use the proven fixture layouts with native-resolution material drawing."""
    module.Art=FixtureCanvas
    states=draw(w//2,h//2,face,kind,finish)
    if 'merchandise' in states:
        states['shell']=states.pop('empty')
    if draw.__name__=='backroom' and kind in ('box','box_stack','crate','pallet','desk','door','fridge','lockers'):
        fine_hardware(states.get('shell',states.get('default')),kind,finish)
    elif draw.__name__=='payment':
        fine_payment(states['default'],kind)
    elif draw.__name__=='decor':
        fine_sign(states['default'],kind,finish)
    elif draw.__name__=='carrier':
        fine_carrier(states['default'],kind)
    return states


def writable(img):
    p=Pixels(img.size,201)
    p.im.alpha_composite(img)
    return p


def fine_hardware(img,kind,finish):
    p=writable(img)
    w,h=img.size
    if kind in ('box','box_stack'):
        for y in range(h-15, h-4, 4):
            p.box(7,y,w-17,1,CEDAR[2])
        p.box(6,h-9,7,4,CREAM[4])
        for x in range(7,12,2):
            p.box(x,h-8,1,2,CREAM[1])
        p.box(w-9,h-7,3,1,CEDAR[1])
    elif kind=='crate':
        for x in (4,w-7):
            screw(p,x,h-11,STEEL)
        p.box(12,h-8,8,3,CREAM[3])
        p.box(14,h-7,3,1,INK)
    elif kind=='pallet':
        for x in range(7,w-5,9):
            for y in (h-24,h-16):
                screw(p,x,y,CEDAR)
    elif kind=='desk':
        for x in range(9,w-5,11):
            p.box(x,h-33,4,1,CEDAR[4])
        if finish=='working':
            p.box(w-24,h-40,12,6,CREAM[4])
            for y in (h-39,h-37):
                p.box(w-23,y,8,1,CREAM[1])
            p.line([(w-20,h-33),(w-12,h-36)],STEEL[1])
    elif kind=='door':
        if finish=='closed':
            p.box(w-10,h-27,4,3,STEEL[4])
            p.box(w-8,h-27,1,3,STEEL[1])
            p.box(9,16,6,1,BLUE[4])
        for y in (14,h-16):
            screw(p,3,y,STEEL)
    else:
        for x in range(7,w-4,11):
            p.box(x,h-8,6,1,STEEL[1])
            p.box(x,h-7,6,1,STEEL[4])
        if finish!='open':
            p.tag(8,13,TEAL)
            p.box(10,21,3,1,RED[3])
    img.paste(p.im)


def fine_payment(img,kind):
    p=writable(img)
    w,h=img.size
    if kind=='terminal':
        p.box(12,11,5,2,LEAF[4])
        p.box(11,h-10,2,2,RED[3])
        p.box(15,h-10,2,2,GOLD[3])
        p.box(19,h-10,2,2,LEAF[3])
    elif kind=='money_tray':
        p.box(10,h-9,4,2,GOLD[3])
        p.box(18,h-9,4,2,STEEL[4])
        p.line([(6,h-7),(11,h-7),(11,h-8)],STEEL[3])
    elif kind=='bell':
        p.line([(w//2-4,h-15),(w//2-2,h-17),(w//2,h-17)],CREAM[4])
        p.box(w//2+3,h-13,2,1,GOLD[2])
    img.paste(p.im)


def fine_carrier(img,kind):
    p=writable(img)
    w,h=img.size
    if kind=='cart':
        for y in range(11,h-23,6):
            p.box(7,y,w-16,1,STEEL[3])
            p.box(8,y+1,w-18,1,STEEL[1])
        p.box(13,12,7,3,CREAM[3])
        p.box(15,13,3,1,TEAL[1])
    elif kind=='hand_trolley':
        p.box(8,h-22,w-16,1,STEEL[4])
        p.box(9,h-24,w-18,1,STEEL[1])
        for x in (6,w-8):
            screw(p,x,h-9,STEEL)
    elif kind=='return':
        p.line([(18,13),(w-20,13)],STEEL[4])
        for x in (5,w-9):
            p.box(x,h-7,4,2,GOLD[3])
    else:
        for x in range(8,w-7,4):
            p.box(x,h-9,1,2,TEAL[1])
        p.box(w//2-3,h-7,6,2,CREAM[3])
        p.box(w//2-1,h-7,2,1,TEAL[2])
    img.paste(p.im)


def fine_sign(img,kind,finish):
    p=writable(img)
    w,h=img.size
    if kind in ('hours','promotion','price'):
        for y in range(13,h-7,4):
            for x in range(7,w-7,6):
                p.box(x,y,2+(x+y)%3,1,CREAM[1] if (x+y)%4 else RED[1])
        if kind=='hours':
            p.box(7,9,w-14,1,TEAL[2])
        elif kind=='price':
            p.box(w-9,h-8,2,2,RED[3])
    elif kind in ('open','aisle','exterior'):
        for x in (4,w-6):
            screw(p,x,6,CREAM)
        if kind=='exterior':
            # Sun over the bay, used as the shop's mark on the fascia.
            p.oval(9,9,12,11,GOLD[3])
            p.box(9,15,12,4,TEAL[1])
            p.line([(10,15),(13,14),(16,15),(19,14)],CREAM[4])
    elif kind=='mat':
        p.box(6,5,w-12,1,TEAL[4])
        for y in range(8,h-7,3):
            p.box(7,y,w-14,1,TEAL[2] if finish=='green' else BLUE[2])
            for x in range(8+(y%3),w-8,4):
                p.box(x,y,1,1,TEAL[3] if finish=='green' else BLUE[3])
    elif kind=='clock':
        p.box(w//2,h//2,2,2,RED[2])
        for x,y in ((w//2,8),(w//2,h-9),(8,h//2),(w-9,h//2)):
            p.box(x,y,1,1,STEEL[1])
    elif kind=='mirror':
        p.line([(8,18),(11,15),(20,14),(23,17)],BLUE[1])
        p.line([(9,15),(11,12),(17,10)],BLUE[4])
    elif kind=='fluorescent':
        p.box(4,3,w-8,1,STEEL[1])
        p.box(7,6,w-14,1,CREAM[4] if finish=='lit' else STEEL[2])
        p.box(7,9,w-14,1,CREAM[3] if finish=='lit' else STEEL[3])
    elif kind=='banner':
        for y in range(8,h-8,4):
            p.box(w-5,y,1,2,RED[1] if finish=='sale' else TEAL[1])
    img.paste(p.im)
