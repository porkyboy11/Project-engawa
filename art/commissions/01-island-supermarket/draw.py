"""Original Engawa fixtures at 16 source pixels per placement cell. Pillow only."""
from random import Random

from PIL import Image, ImageDraw

INK = '#352934'
WOOD = ('#5b3838', '#9a5e43', '#bd8054', '#dfa86e', '#f4cc95')
TEAL = ('#23363e', '#3b595c', '#547d75', '#78a093', '#b4c8aa')
CREAM = ('#514451', '#8c7774', '#b6a08b', '#dbcbac', '#f4e6c7')
STEEL = ('#26303f', '#495667', '#6d8291', '#a3b4b9', '#d4d9ca')
RED = ('#512d38', '#874044', '#b65746', '#d87755', '#f0ab73')
BOX = ('#52404a', '#865f4c', '#b88c60', '#d3ad7b', '#efcd99')
GLASS = ('#253846', '#334f5d', '#4c6e78', '#79a6ac', '#c2dad0')
FOOD = (
    ('#40373f', '#9c443d', '#d46543', '#f1995a', '#fbd49a'),
    ('#2c3e38', '#466345', '#638c55', '#90ac65', '#d0d78d'),
    ('#3c394d', '#536b8c', '#7298a4', '#adcad0', '#edf0d5'),
    ('#574051', '#94596b', '#bf7b85', '#e9a3a3', '#ffe0cb'),
    BOX,
)


class Art:
    def __init__(self, size, seed=0):
        self.image = Image.new('RGBA', size)
        self.draw = ImageDraw.Draw(self.image)
        self.rng = Random(seed)

    def box(self, x, y, w, h, color):
        if w > 0 and h > 0:
            self.draw.rectangle((x, y, x+w-1, y+h-1), fill=color)

    def line(self, coords, color, width=1):
        self.draw.line(coords, fill=color, width=width)

    def poly(self, coords, color):
        self.draw.polygon(coords, fill=color)

    def oval(self, x, y, w, h, color):
        self.draw.ellipse((x, y, x+w-1, y+h-1), fill=color)

    def face(self, x, y, w, h, ramp, *, grain=False):
        self.box(x, y, w, h, ramp[0])
        self.box(x+1, y+1, w-2, h-2, ramp[2])
        self.box(x+1, y+1, w-2, 1, ramp[4])
        self.box(x+1, y+2, 1, h-3, ramp[3])
        self.box(x+w-2, y+2, 1, h-3, ramp[1])
        for _ in range(w*h//(16 if grain else 33)):
            u, v = self.rng.randrange(2, max(3,w-3)), self.rng.randrange(2,max(3,h-2))
            self.box(x+u, y+v, min(w-2-u,self.rng.randint(1,4)), 1, self.rng.choice(ramp[1:4]))

    def slab(self, x, y, w, depth, ramp):
        self.poly([(x,y+2),(x+2,y),(x+w-3,y),(x+w-1,y+2),
                   (x+w-1,y+depth+2),(x,y+depth+2)], INK)
        self.face(x+1,y+1,w-2,depth,ramp,grain=ramp in (WOOD,BOX))
        self.box(x+1,y+depth,w-2,1,ramp[4])
        self.box(x+1,y+depth+1,w-2,1,ramp[1])


def shelf(a, goods, w, bottom, facing, kind, piece):
    side = facing in ('west','east')
    cold = kind == 'chiller'
    tall = kind in ('wall_shelf','stockroom')
    frame = STEEL if cold or kind == 'stockroom' else TEAL
    shelf_ramp = STEEL if cold or kind == 'stockroom' else WOOD
    top = bottom-(37 if tall or cold else 29)-(7 if side and w >= 16 else 0)
    if kind == 'aisle_end':
        top += 4
    left_cap = piece == 'single' or (piece == 'start' and facing == 'south') or (piece == 'end' and facing == 'north')
    right_cap = piece == 'single' or (piece == 'end' and facing == 'south') or (piece == 'start' and facing == 'north')
    left = 1 if side or left_cap else 0
    right = w-1 if side or right_cap else w
    span = right-left
    if side:
        # Show the end panel and the recessed shelf edges on the facing side.
        edge = left if facing == 'east' else right-5
        a.poly([(left,top+5),(left+3,top),(right-3,top),(right-1,top+4),
                (right-1,bottom-3),(left,bottom-1)], frame[0])
        a.face(edge,top+6,5,bottom-top-8,frame)
        if piece == 'single':
            a.slab(left,top,span,5,shelf_ramp)
        else:
            cap_at_top = (piece == 'start' and facing == 'west') or (piece == 'end' and facing == 'east')
            a.face(left,top,span,6,shelf_ramp)
            if cap_at_top:
                a.box(left+2,top+1,span-4,1,shelf_ramp[4])
            if piece != 'middle' and not cap_at_top:
                a.face(left,bottom-8,span,7,frame)
        slot = left+1 if facing == 'west' else left+6
        a.box(slot,top+10,span-7,bottom-top-14,frame[0])
        for y in range(top+16,bottom-3,8):
            product_row(goods,slot,y-1,span-7,kind,1)
            lip = slot-1 if facing == 'west' else slot
            a.box(lip,y,span-5,2,shelf_ramp[3])
            a.box(lip,y+2,span-5,1,shelf_ramp[1])
        a.box(left+1,bottom-3,span-2,2,frame[1])
        return
    a.face(left,top+4,span,bottom-top-5, frame)
    if piece == 'single':
        a.slab(left,top,span,5,shelf_ramp)
    else:
        a.face(left,top,span,7,shelf_ramp)
        a.box(left+int(left_cap),top+1,span-int(left_cap)-int(right_cap),1,shelf_ramp[4])
    if facing == 'north' and kind != 'aisle':
        a.face(left+2,top+9,span-4,bottom-top-13, frame,grain=not cold)
        if cold:
            for y in range(bottom-11,bottom-5,2):
                a.box(left+4,y,span-8,1,frame[0])
        a.box(left+2,bottom-4,span-4,2,frame[0])
        return
    a.box(left+2,top+8,span-4,bottom-top-11,frame[0])
    if cold:
        a.box(left+2,top+8,span-4,1,GLASS[4])
    for index,y in enumerate(range(top+15,bottom-3,8)):
        a.box(left+2,y-3,span-4,3,frame[1])
        a.box(left+1,y,span-2,3,shelf_ramp[2])
        a.box(left+1,y,span-2,1,shelf_ramp[4])
        a.box(left+1,y+2,span-2,1,frame[1])
        for u in range(left+4,right-3,8):
            a.box(u,y+1,2,1,CREAM[4])
        product_row(goods,left+3,y,span-6,kind,index)
    if left_cap:
        a.box(left,top+7,1,bottom-top-9,frame[4])
    if right_cap:
        a.box(right-1,top+7,1,bottom-top-9,frame[1])
    if cold:
        for u in range(left+3,right-2,13):
            a.box(u,top+10,1,bottom-top-15,GLASS[2])
        for u in range(left+7,right-4,13):
            a.line([(u,top+10),(u-3,top+13)],GLASS[3])
            a.box(u+3,top+13,1,5,STEEL[4])
    a.box(left+2,bottom-3,span-4,2,frame[0])


def product_row(a,x,baseline,width,kind,row):
    step = 7 if kind == 'stockroom' else 5
    for i,u in enumerate(range(x,x+width-2,step)):
        w = min(step-1,x+width-u)
        h = (4+i%2) if kind != 'stockroom' else (4+row%2)
        ramp = BOX if kind == 'stockroom' else FOOD[(row+i//2)%len(FOOD)]
        a.box(u,baseline-h,w,h,ramp[0])
        a.box(u,baseline-h,w-1,h-1,ramp[2])
        a.box(u,baseline-h,w-1,1,ramp[4])
        a.box(u+1,baseline-h+2,max(1,w-2),1,CREAM[4] if i%3==0 else ramp[3])


def produce(a,goods,w,bottom,facing,cold=False):
    side = facing in ('east','west')
    top = bottom-(27 if side else 20)
    frame = STEEL if cold else WOOD
    a.face(1,top+5,w-2,bottom-top-6,frame,grain=not cold)
    a.slab(0,top,w,12 if side else 9,frame)
    if not cold:
        a.box(2,bottom-5,w-4,2,WOOD[0])
    if facing == 'north' and cold:
        for y in range(bottom-10,bottom-4,2):
            a.box(3,y,w-6,1,STEEL[0])
    divisions = 2 if w>=30 else 1
    for i in range(divisions):
        x = 2+i*(w-4)//divisions
        span = (w-4)//divisions
        h = 10 if side else 7
        a.box(x,top+2,span-1,h,GLASS[1] if cold else WOOD[0])
        a.box(x+1,top+2,span-2,1,GLASS[4] if cold else WOOD[3])
        for v in range(top+4,top+2+h,3):
            for u in range(x+1,x+span-3,4):
                ramp = FOOD[(i+1)%2] if not cold else FOOD[2+(u//4)%2]
                if cold:
                    goods.face(u,v-1,4,3,ramp)
                else:
                    goods.oval(u,v-1,4,4,ramp[0])
                    goods.oval(u,v-1,3,3,ramp[2])
                    goods.box(u,v-1,1,1,ramp[4])
        a.box(x,top+h+2,span-1,2,frame[3])
    for x in range(5,w-4,8):
        a.box(x,top+(16 if side else 13),3,2,CREAM[4])


def counter(a,w,bottom,facing,kind,piece):
    side = facing in ('west','east')
    top = bottom-(33 if side and kind=='checkout' else 24 if not side else 29)
    if piece=='accessible':
        top += 4
    finish = WOOD if kind=='counter' else TEAL
    a.face(1,top+8,w-2,bottom-top-9,finish,grain=True)
    a.slab(0,top,w,13 if side else 9,WOOD)
    face_y=top+(18 if side else 14)
    if facing=='north' or side:
        start = 2 if facing!='east' else w//2
        span = (w-4) if not side else w//2-2
        a.box(start,face_y,span,max(2,bottom-face_y-4),finish[0])
        a.box(start,face_y+2,span,1,finish[3])
    else:
        for u in range(4,w-6,13):
            a.box(u,face_y,10,max(3,bottom-face_y-4),finish[1])
            a.box(u,face_y+1,10,1,finish[3])
            a.box(u+3,face_y+2,3,1,finish[0])
    if kind=='checkout':
        if side:
            u=4 if facing=='east' else 2
            a.face(u,top+3,w-8,10,STEEL)
        else:
            u=4 if facing=='south' else w//2-1
            a.face(u,top+2,w//2-2,7,STEEL)
            for v in range(top+4,top+8,2):
                a.box(u+2,v,w//2-5,1,STEEL[0])
        a.box(w-7,bottom-7,4,2,CREAM[4])
    if piece=='corner':
        # Exposed inside join on the side that meets the return.
        cut_x = w-5 if facing in ('south','east') else 0
        cut_y = top if facing in ('south','west') else top+7
        a.box(cut_x,cut_y,5,6,(0,0,0,0))
        edge = cut_x-1 if cut_x else 5
        a.box(edge,cut_y+1,1,5,WOOD[3])
    a.box(2,bottom-3,w-4,2,finish[0])


def seating(a,bottom,facing,chair):
    y = bottom-12
    right = facing=='west'
    if chair and facing!='north':
        xs = (10,13) if right else (2,5) if facing=='east' else (3,11)
        for x in xs:
            a.face(x,y-10,2,12,WOOD)
            a.box(x,y-9,1,10,WOOD[1])
        a.face(min(xs)-1,y-12,max(xs)-min(xs)+4,5,WOOD,grain=True)
        if facing=='south':
            a.box(7,y-8,1,7,WOOD[1])
    for x in (2,11):
        a.face(x,y+4,3,8,WOOD)
        a.box(x+1,y+7,1,4,WOOD[3])
    a.box(4,bottom-5,8,2,WOOD[1])
    a.slab(1,y,14,5,WOOD)
    a.face(3,y+1,10,4,TEAL)
    if chair and facing=='north':
        for x in (3,11):
            a.box(x,y-9,2,16,WOOD[1])
            a.box(x,y-8,1,14,WOOD[3])
        a.face(2,y-11,12,5,WOOD,grain=True)
        a.box(7,y-7,1,9,WOOD[2])


def accessory(a,w,bottom,facing,kind,piece):
    if kind=='register':
        y=bottom-15
        a.slab(1,y+5,w-2,5,CREAM)
        a.box(3,y+10,w-6,2,STEEL[0])
        if facing=='north':
            a.face(4,y,w-8,7,CREAM)
            a.box(6,y+2,w-12,2,STEEL[1])
            a.box(6,y+3,3,1,STEEL[0])
        elif facing=='south':
            a.face(4,y,w-8,7,CREAM)
            a.box(6,y+2,w-12,2,TEAL[0])
            a.box(6,y+2,2,1,TEAL[4])
            for x in range(4,w-3,2):
                a.box(x,y+8,1,1,STEEL[0])
        else:
            u=3 if facing=='east' else w-7
            a.face(u,y,5,7,CREAM)
            a.box(u+1,y+2,3,2,TEAL[0])
            for v in range(y+6,y+10,2):
                a.box(6,v,4,1,STEEL[1])
    elif kind=='basket':
        for i in range(3 if piece=='stack' else 1):
            y=bottom-8-i*2
            a.poly([(1,y),(w-2,y),(w-4,y+7),(3,y+7)],TEAL[0])
            a.box(3,y+1,w-6,5,TEAL[2])
            for x in range(4,w-4,2):
                a.box(x,y+3,1,3,TEAL[0])
            a.box(1,y,w-2,2,TEAL[3])
            a.box(3,y+1,w-6,1,TEAL[0])
        if facing in ('south','north'):
            a.line([(3,y),(4,y-5),(w-5,y-5),(w-4,y)],TEAL[4])
        else:
            a.line([(w//2-3,y),(w//2-2,y-5),(w//2+2,y-5),(w//2+3,y)],TEAL[4])
    else:
        for i in range(2 if piece=='stack' else 1):
            span=w-2-i*4
            x=(w-span)//2
            y=bottom-12-i*8
            a.face(x,y+4,span,8,BOX,grain=True)
            a.slab(x,y,span,4,BOX)
            tape=x+(span//2 if facing in ('north','south') else 3)
            a.box(tape,y+1,2,7,BOX[4])
            a.box(x+2,y+8,4,2,CREAM[4])
            a.box(x+2,y+9,2,1,BOX[1])
