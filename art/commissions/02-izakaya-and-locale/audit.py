"""Staged replacements on the existing locale grid. Source atlases are read-only."""
from PIL import Image
from draw import Art, BOX, CREAM, FOOD, GLASS, RED, STEEL, TEAL, WOOD
from izakaya import lantern

SIZE=(192,176)
FOOT=(96,160)


def anchor(sprite):
    canvas=Image.new('RGBA',SIZE)
    canvas.alpha_composite(sprite,(96-sprite.width//2,161-sprite.height))
    return canvas


def scale(native,percent):
    crop=native.getbbox()
    visible=native.crop(crop)
    output=Image.new('RGBA',SIZE)
    output.alpha_composite(
        visible.resize(tuple(max(1,round(n*percent)) for n in visible.size),Image.Resampling.NEAREST),
        (96+round((crop[0]-96)*percent),160+round((crop[1]-160)*percent)))
    return output


def market(kind):
    a=Art((44,44),21)
    shade=(RED,TEAL,FOOD[2],BOX)[kind]
    a.oval(1,37,42,7,'#25293655')
    for u in (4,37):
        a.face(u,10,4,30,WOOD)
    a.face(2,25,40,16,WOOD,grain=True)
    a.slab(1,21,42,7,WOOD)
    a.face(4,29,36,10,shade,grain=True)
    a.box(8,35,28,1,WOOD[3])
    for i,x in enumerate((6,22)):
        a.face(x,20,13,7,BOX)
        for u in range(x+1,x+11,3):
            ramp=FOOD[(1,0,2,4)[kind]]
            a.oval(u,18-i,4,4,ramp[0])
            a.box(u,18-i,3,2,ramp[2])
            a.box(u,18-i,1,1,ramp[4])
    for u in range(44):
        for y in range(12):
            left=round(5*(1-y/11))
            if left<=u<44-left:
                stripe=shade if (u//6)%2 else CREAM
                a.box(u,y,1,1,stripe[1 if y>8 else 3 if y<3 else 2])
    for u in range(1,43,6):
        a.oval(u,9,6,5,(shade if (u//6)%2 else CREAM)[1])
        a.box(u+1,9,4,2,(shade if (u//6)%2 else CREAM)[3])
    if kind==3:
        lantern(a,31,16,True)
    return anchor(a.image)


def produce_crate(green):
    a=Art((16,14))
    a.face(0,6,16,8,BOX,grain=True)
    a.slab(0,4,16,3,WOOD)
    ramp=FOOD[1 if green else 0]
    for x,y in [(2,4),(5,3),(8,4),(11,3),(7,1)]:
        a.oval(x,y,4,4,ramp[0])
        a.box(x+1,y,3,2,ramp[2])
        a.box(x+1,y,1,1,ramp[4])
    a.box(6,9,4,2,CREAM[4])
    return anchor(a.image)


def stool():
    a=Art((16,16))
    for x in (2,11):
        a.face(x,7,3,9,WOOD)
    a.box(4,12,8,2,WOOD[1])
    a.slab(1,3,14,5,WOOD)
    return anchor(a.image)


def miniature(kind):
    a=Art((24,16))
    if kind=='bonsai':
        a.oval(3,11,18,5,TEAL[0])
        a.oval(4,10,16,4,TEAL[2])
        a.line([(12,12),(12,7),(8,5),(9,2)],WOOD[1],2)
        for x,y,w in [(4,3,8),(10,1,9),(13,5,10)]:
            a.oval(x,y,w,5,FOOD[1][0])
            a.oval(x,y,w-1,3,FOOD[1][2])
            a.box(x+1,y,3,1,FOOD[1][3])
    else:
        from izakaya import cup, bottle
        if kind=='tea':
            a.oval(5,3,11,9,TEAL[0])
            a.oval(5,3,9,7,TEAL[2])
            a.oval(8,2,4,3,TEAL[3])
            a.line([(7,8),(2,4)],TEAL[3],2)
            cup(a,16,8,CREAM)
        elif kind=='sake':
            bottle(a,4,13,CREAM)
            cup(a,13,8,TEAL)
            cup(a,17,10,CREAM)
        else:
            cup(a,3,9,TEAL)
            cup(a,10,10,CREAM)
            cup(a,15,7,GLASS)
    return anchor(a.image)


# Smaller silhouettes only where the object is intended as handheld, person-scale,
# or a room fixture. Large landscape and architectural landmarks get separate review.
SHRINK={
 'shrine': {4:.76,5:.72,6:.84,8:.69,9:.75,10:.75,11:.64,12:.72,13:.72,14:.72,15:.78},
 'wilds': {7:.78,8:.84,10:.85,12:.79,13:.72,14:.61,16:.75,17:.75,20:.82},
 'farm': {3:.78,4:.73,5:.76,6:.76,7:.70,8:.68,10:.73,11:.81,12:.84,13:.84},
 'street': {6:.72,7:.73,8:.76,9:.64,10:.80,11:.78,12:.87},
 'interior': {2:.84,3:.63,4:.63,5:.71,6:.63,8:.78,10:.72,12:.70,18:.70,19:.70,20:.82,21:.67,22:.78},
}


def native_cell(atlas,index):
    x,y=index%5*192,index//5*176
    return atlas.crop((x,y,x+192,y+176))


def revised(group,index,src,game,commission):
    if group=='street':
        if index<4:
            return market(index),'Redrawn as a compact two-to-three-cell market stand.'
        if index in (4,5):
            return produce_crate(index==5),'Redrawn to fit one placement cell.'
        if index==6:
            return anchor(Image.open(game/'seaside/bench.png').convert('RGBA')),'Matched the established two-cell cedar bench.'
    if group=='interior':
        if index in (0,1,11,13):
            art=['bed','futon','sink','counter'][(0,1,11,13).index(index)]
            if index==0:
                im=Image.open(game/'seaside/futon.png').convert('RGBA')
                pixels=im.load()
                for y in range(im.height):
                    for x in range(im.width):
                        r,g,b,a=pixels[x,y]
                        if r>g*1.25 and r>b*1.3:
                            pixels[x,y]=(round(g*.83),round(r*.68),round(r*.72),a)
                return anchor(im),'Matched the two-cell futon and rendered indigo bedding.'
            return anchor(Image.open(game/'seaside'/f'{art}.png').convert('RGBA')),'Matched the existing playable furniture scale.'
        if index==7:
            return stool(),'Redrawn as a single-cell stool.'
        if index==9:
            return anchor(Image.open(commission/'sprites/wall_shelf/south_stocked.png').convert('RGBA')),'Matched the commission 01 shelf.'
        if index in (14,15,16,17):
            return miniature(('tea','sake','cups','bonsai')[index-14]),'Redrawn as a countertop prop.'
    if group=='wilds' and index in (16,17,19,20):
        grove=Image.open(game/'locales/grove.png').convert('RGBA')
        return scale(native_cell(grove,{16:14,17:25,19:29,20:13}[index]),.64),'Reworked with layered foliage from the grove palette.'
    percent=SHRINK.get(group,{}).get(index)
    if percent:
        return scale(src,percent),f'Adjusted to {round(percent*100)}% around the original foot pivot.'
    return src,'Accepted at existing scale.'
