"""Original 32 px-per-cell market study. Build with Python and Pillow."""
from pathlib import Path
from random import Random

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
MARKET = ROOT.parent / '03-market' / 'sprites'
FONT = ImageFont.load_default()
INK = '#2c2937'
CEDAR = ('#47303a','#805043','#ac714e','#cd905e','#efbe81')
TEAL = ('#23363c','#35565a','#548077','#79a090','#bbccb0')
STEEL = ('#2b3542','#495c66','#718791','#a4b7b4','#dee4cd')
CREAM = ('#574854','#987b69','#c5aa88','#e2cba5','#fff0cc')
RED = ('#582e3c','#98434b','#c1594b','#e9835b','#ffd48b')
LEAF = ('#263d3a','#406549','#67904e','#97b763','#d6e58f')
GOLD = ('#5c443d','#9f6d44','#d29950','#eec06b','#fff0a7')
BLUE = ('#34354c','#4c617a','#638ca9','#a3c8cf','#dbefdf')


class Pixels:
    def __init__(self, size, seed=826):
        self.im = Image.new('RGBA', size)
        self.d = ImageDraw.Draw(self.im)
        self.rng = Random(seed)

    def box(self, x, y, w, h, p):
        if w > 0 and h > 0:
            self.d.rectangle((x,y,x+w-1,y+h-1), fill=p)

    def line(self, points, p, width=1):
        self.d.line(points, fill=p, width=width)

    def poly(self, points, p):
        self.d.polygon(points, fill=p)

    def oval(self, x, y, w, h, p):
        self.d.ellipse((x,y,x+w-1,y+h-1), fill=p)

    def frame(self, x, y, w, h, p, wood=False):
        self.poly([(x+2,y),(x+w-3,y),(x+w-1,y+2),(x+w-1,y+h-2),
                   (x+w-3,y+h-1),(x+2,y+h-1),(x,y+h-2),(x,y+2)],p[0])
        self.box(x+1,y+2,w-2,h-4,p[2])
        self.box(x+2,y+1,w-4,1,p[4])
        self.box(x+2,y+2,w-4,2,p[3])
        self.box(x+1,y+4,1,h-6,p[3])
        self.box(x+w-2,y+3,1,h-5,p[1])
        self.box(x+2,y+h-3,w-4,2,p[1])
        if wood and h >= 7 and w >= 5:
            for _ in range(w*h//16):
                u=self.rng.randint(x+2,x+w-3)
                v=self.rng.randint(y+4,y+h-3)
                self.box(u,v,min(self.rng.randint(1,6),x+w-1-u),1,p[self.rng.choice((1,3))])

    def tag(self,x,y,label=RED):
        self.box(x,y,6,4,CREAM[1])
        self.box(x,y,6,3,CREAM[4])
        self.box(x+1,y+1,2,1,label[2])
        self.box(x+4,y+1,1,1,STEEL[1])


def bottle(p,x,bottom,ramp,shape):
    h={'tea':17,'soda':14,'can':10,'milk':13,'juice':13}[shape]
    y=bottom-h
    if shape=='can':
        p.frame(x,y,7,h,ramp)
        p.box(x+1,y,5,1,STEEL[4])
        p.box(x+2,y+3,4,2,CREAM[4])
        p.box(x+1,bottom-2,5,1,ramp[3])
    elif shape=='milk':
        p.poly([(x,y+3),(x+2,y),(x+6,y),(x+8,y+3),(x+8,bottom-1),(x,bottom-1)],CREAM[0])
        p.box(x+1,y+4,7,h-5,CREAM[4])
        p.box(x+2,y+1,4,2,CREAM[3])
        p.box(x+1,y+6,7,4,ramp[2])
        p.box(x+2,y+7,3,1,CREAM[4])
        p.box(x+7,y+5,1,h-6,ramp[1])
    else:
        w=7 if shape=='soda' else 8
        p.poly([(x+2,y+2),(x+5,y+2),(x+w-1,y+6),(x+w-1,bottom-2),
                (x+w-3,bottom-1),(x+1,bottom-1),(x,bottom-2),(x,y+6)],ramp[0])
        p.box(x+1,y+6,w-2,h-8,ramp[2])
        p.line([(x+2,y+5),(x+1,y+7),(x+1,bottom-3)],ramp[3])
        p.box(x+2,y,4,2,CREAM[3] if shape=='tea' else ramp[4])
        p.box(x+2,y,3,1,CREAM[4] if shape=='tea' else ramp[3])
        p.box(x+1,bottom-8,w-2,5,CREAM[4])
        p.box(x+2,bottom-7,w-4,2,ramp[2])
        p.box(x+3,bottom-4,2,1,ramp[1])
        p.box(x+w-2,y+7,1,h-9,ramp[1])
        p.box(x+2,bottom-2,w-4,1,ramp[3])


def chiller():
    p=Pixels((64,86))
    goods=Pixels(p.im.size)
    glass=Pixels(p.im.size)
    p.frame(0,1,64,83,STEEL)
    p.frame(0,0,64,12,TEAL)
    p.frame(6,3,52,5,CREAM)
    p.box(8,4,8,2,RED[2])
    p.line([(20,5),(52,5)],TEAL[3])
    p.box(4,14,56,58,INK)
    p.box(6,15,52,55,STEEL[1])
    p.box(7,15,50,2,STEEL[4])
    p.box(7,17,1,49,STEEL[3])
    for y in range(19,69,3):
        p.box(9,y,46,1,'#52686d')
    for y in (32,50,68):
        p.box(7,y-3,50,4,STEEL[2])
        p.box(5,y,54,4,STEEL[0])
        p.box(6,y,52,1,STEEL[4])
        p.box(7,y+2,50,1,STEEL[2])
        for x in (8,20,33,46):
            p.tag(x,y+1,TEAL)
    p.frame(2,73,60,10,STEEL)
    for x in range(6,58,3):
        p.box(x,76,2,3,STEEL[0])
        p.box(x,76,1,1,STEEL[3])
    p.box(51,80,5,1,TEAL[4])
    p.box(4,83,6,3,INK)
    p.box(54,83,6,3,INK)
    rows=(
        (32,[(8,LEAF,'tea'),(17,LEAF,'tea'),(27,GOLD,'tea'),(39,RED,'soda'),(47,RED,'soda')]),
        (50,[(8,BLUE,'milk'),(18,BLUE,'milk'),(28,RED,'milk'),(39,GOLD,'juice'),(48,RED,'juice')]),
        (68,[(8,GOLD,'can'),(16,GOLD,'can'),(25,RED,'can'),(34,BLUE,'can'),(49,TEAL,'soda')]),
    )
    for y,items in rows:
        for x,ramp,shape in items:
            bottle(goods,x,y,ramp,shape)
    for x in (3,31,59):
        glass.box(x,12,2,60,STEEL[0])
        glass.box(x+1,13,1,58,STEEL[3])
    for x in (7,35):
        glass.poly([(x,20),(x+13,16),(x+17,16),(x,23)],'#f0ffe660')
        glass.line([(x,42),(x+7,37)],'#c7e8d846')
        glass.line([(x+13,33),(x+21,27)],'#c7e8d844')
        glass.box(x+17,37,3,11,STEEL[0])
        glass.box(x+17,37,1,10,STEEL[4])
    return p.im,goods.im,glass.im


def apple(p,x,y,ramp):
    p.poly([(x+1,y+2),(x+2,y),(x+5,y),(x+7,y+1),(x+8,y+4),
            (x+7,y+7),(x+5,y+8),(x+3,y+7),(x+1,y+7),(x,y+4)],ramp[0])
    p.oval(x+1,y+1,7,6,ramp[2])
    p.oval(x+1,y+1,5,4,ramp[3])
    p.box(x+1,y+2,2,1,ramp[4])
    p.box(x+4,y,1,2,CEDAR[0])
    p.line([(x+4,y+1),(x+6,y-1),(x+7,y-1)],LEAF[2])
    p.box(x+5,y+6,2,1,ramp[1])


def mikan(p,x,y):
    p.oval(x,y,8,7,GOLD[1])
    p.oval(x,y,7,6,GOLD[2])
    p.oval(x+1,y,5,4,GOLD[3])
    p.box(x+1,y+1,2,1,GOLD[4])
    p.box(x+4,y,2,1,LEAF[2])
    p.box(x+1,y+4,1,1,RED[3])
    p.box(x+5,y+2,1,1,GOLD[2])


def produce():
    p=Pixels((64,52))
    goods=Pixels(p.im.size)
    front=Pixels(p.im.size)
    p.box(3,47,6,5,INK)
    p.box(55,47,6,5,INK)
    p.frame(2,27,60,23,CEDAR,True)
    for x in (5,32):
        p.frame(x,33,26,13,TEAL)
        p.box(x+2,35,22,1,TEAL[3])
        for u in range(x+4,x+24,5):
            p.box(u,36,1,7,TEAL[1])
    p.poly([(1,16),(8,7),(56,7),(62,17),(62,33),(1,33)],CEDAR[0])
    p.poly([(3,17),(9,9),(55,9),(60,17),(60,28),(3,28)],CEDAR[2])
    for x in (5,34):
        p.poly([(x+1,17),(x+5,11),(x+22,11),(x+25,17),(x+24,28),(x,28)],CEDAR[0])
        p.line([(x+1,17),(x+5,11),(x+22,11)],CEDAR[4])
        p.line([(x+2,19),(x+3,25),(x+23,25)],CEDAR[1])
    fruit=((11,10),(20,10),(8,16),(16,16),(23,17),(11,22),(20,23))
    for i,(x,y) in enumerate(fruit):
        apple(goods,x,y,RED if i%3 else LEAF)
    for x,y in ((38,10),(46,11),(51,14),(35,16),(43,16),(50,21),(38,22)):
        mikan(goods,x,y)
    front.frame(1,28,62,5,CEDAR,True)
    front.frame(31,13,3,18,CEDAR)
    for x,y,r in ((16,27,RED),(45,26,GOLD)):
        front.tag(x,y,r)
    front.box(5,32,54,1,CEDAR[4])
    return p.im,goods.im,front.im


def checkout():
    p=Pixels((64,52))
    p.frame(1,19,62,32,TEAL)
    for x in (5,34):
        p.frame(x,28,25,17,TEAL)
        p.box(x+3,31,19,1,TEAL[3])
        p.box(x+17,35,5,2,STEEL[4])
        p.box(x+18,37,4,1,TEAL[0])
        p.box(x+3,42,19,1,TEAL[1])
    p.box(4,46,56,4,TEAL[0])
    p.box(7,47,48,1,STEEL[1])
    p.poly([(0,24),(5,10),(58,10),(63,24),(63,29),(0,29)],CEDAR[0])
    p.poly([(2,23),(6,12),(57,12),(61,23),(61,25),(2,25)],CEDAR[3])
    p.line([(6,12),(56,12),(60,21)],CEDAR[4])
    for y in (15,18,22):
        p.box(6,y,50,1,CEDAR[2])
        for x in range(7+y%3,56,6):
            p.box(x,y+1,p.rng.randint(1,4),1,p.rng.choice(CEDAR[2:]))
    p.box(1,25,62,1,CEDAR[4])
    p.box(2,26,60,2,CEDAR[1])
    p.box(5,48,4,3,INK)
    p.box(55,48,4,3,INK)
    return p.im


def register():
    p=Pixels((32,30))
    p.frame(1,19,30,10,CREAM)
    p.poly([(2,20),(7,12),(24,12),(29,20),(29,22),(2,22)],CREAM[0])
    p.poly([(4,20),(8,13),(23,13),(27,20),(27,21),(4,21)],CREAM[3])
    for y in (15,18):
        for x in range(8,23,3):
            p.box(x,y,2,2,STEEL[1] if x!=20 else RED[2])
            p.box(x,y,1,1,STEEL[4])
    p.frame(6,2,17,11,CREAM)
    p.frame(9,5,11,5,TEAL)
    for x in (11,14,17):
        p.box(x,6,2,2,LEAF[4])
    p.box(23,6,6,9,CREAM[1])
    p.box(24,3,4,9,CREAM[4])
    p.box(25,5,2,1,CREAM[2])
    p.box(25,7,2,1,CREAM[2])
    p.box(6,24,20,2,CREAM[1])
    p.box(14,24,5,1,STEEL[0])
    return p.im


def bag():
    p=Pixels((17,21))
    p.poly([(2,8),(4,5),(12,5),(14,8),(16,18),(13,21),(3,21),(1,17)],CREAM[1])
    p.poly([(3,8),(5,6),(11,6),(13,8),(14,17),(11,19),(4,19),(2,16)],CREAM[3])
    p.line([(5,7),(5,3),(7,1),(11,2),(11,7)],CEDAR[1])
    p.line([(5,5),(6,2),(10,2)],CREAM[4])
    p.box(5,11,6,5,TEAL[2])
    p.box(6,12,4,1,TEAL[4])
    p.box(7,14,2,1,TEAL[4])
    p.line([(4,9),(3,14),(4,17)],CREAM[4])
    return p.im


def labels():
    p=Pixels((19,8))
    for x,y,r in [(0,2,RED),(7,0,GOLD),(13,3,TEAL)]:
        p.tag(x,y,r)
    return p.im


def composite(*layers):
    out=layers[0].copy()
    for im in layers[1:]:
        out.alpha_composite(im)
    return out


def old(relative):
    with Image.open(MARKET/relative) as img:
        return img.convert('RGBA').resize((2*img.width,2*img.height),Image.Resampling.NEAREST)


def floor():
    p=Pixels((270,168),321)
    p.box(0,0,270,168,'#aa9a82')
    p.box(0,0,270,41,'#dfc9a5')
    for y in range(42,168,8):
        for x in range(-4,270,8):
            p.box(x,y,7,7,p.rng.choice(('#b7a489','#b09e85','#bbaa90','#b5a087')))
            p.box(x,y,7,1,'#c1af96')
            if p.rng.random()<.45:
                p.box(x+p.rng.randrange(1,6),y+p.rng.randrange(2,6),1,1,'#9e8e7c')
    for v in range(0,39,11):
        p.box(0,v,270,1,'#cfb899')
        for x in range((v*3)%17,270,17):
            p.box(x,v+1,1,9,'#d1ba98')
    p.box(0,38,270,6,TEAL[1])
    p.box(0,38,270,1,TEAL[3])
    p.box(0,43,270,1,'#786459')
    return p.im


def scene(new):
    page=floor()
    pen=ImageDraw.Draw(page)
    placed=[
        ('chiller',16,100),('produce',98,100),('checkout',183,135),
    ]
    for name,x,y in placed:
        im=new[name]
        length=im.width
        pen.ellipse((x+2,y-4,x+length,y+3),fill='#968273')
        page.alpha_composite(im,(x,y-im.height))
    for name,x,y in [('register',188,117),('bag',228,119),('tags',122,79)]:
        im=new.get(name)
        if im:
            page.alpha_composite(im,(x,y-im.height))
    pen=ImageDraw.Draw(page)
    # Numerical character markers only. No third-party pixels are used.
    for x,w,h in ((27,16,33),(115,24,36)):
        y=154
        pen.rectangle((x,y-h,x+w-1,y-1),fill='#3d5653',outline='#f1e7cb')
        pen.text((x+w//2,y-h//2),str(h),font=FONT,fill='#f1e7cb',anchor='mm')
    return page


def main():
    out=ROOT/'sprites'
    out.mkdir(exist_ok=True)
    ch,drinks,glass=chiller()
    pr,fruit,trim=produce()
    check,reg=checkout(),register()
    art={
        'chiller_empty':composite(ch,glass),'chiller_shell':ch,'chiller_glass':glass,
        'chiller_stock':drinks,'chiller_stocked':composite(ch,drinks,glass),
        'produce_empty':composite(pr,trim),'produce_shell':pr,'produce_trim':trim,
        'produce_stock':fruit,'produce_stocked':composite(pr,fruit,trim),
        'checkout':check,'register':reg,'paper_bag':bag(),'price_cards':labels(),
    }
    for name,im in art.items():
        assert im.getbbox() and im.mode=='RGBA'
        im.save(out/f'{name}.png')
    new=scene({'chiller':art['chiller_stocked'],'produce':art['produce_stocked'],
               'checkout':check,'register':reg,'bag':art['paper_bag'],'tags':art['price_cards']})
    old_art={
        'chiller':old('displays/drinks_chiller/seafoam_south_stocked.png'),
        'produce':old('displays/produce_display/fruit_south_stocked.png'),
        'checkout':old('checkout/checkout_counter/seafoam_south_default.png'),
        'register':old('checkout/cash_register/ivory_south_default.png'),
    }
    current=scene(old_art)
    for key,old_img,new_img in [('chiller',old_art['chiller'],art['chiller_stocked']),
                                 ('produce',old_art['produce'],art['produce_stocked']),
                                 ('checkout',old_art['checkout'],check),
                                 ('register',old_art['register'],reg)]:
        assert old_img.size==new_img.size,(key,old_img.size,new_img.size)
    new.save(ROOT/'study-native.png')
    canvas=Image.new('RGBA',(558,196),'#232f35')
    d=ImageDraw.Draw(canvas)
    d.text((6,6),'Current / 16 px source at 2x',font=FONT,fill='#f5e5c4')
    d.text((282,6),'Redrawn / 32 px source at 1x',font=FONT,fill='#f5e5c4')
    canvas.alpha_composite(current,(5,24))
    canvas.alpha_composite(scene({'chiller':art['chiller_stocked'],'produce':art['produce_stocked'],
                                  'checkout':check,'register':reg}),(282,24))
    canvas.save(ROOT/'comparison-native.png')
    canvas.resize((1116,392),Image.Resampling.NEAREST).save(ROOT/'comparison-enlarged.png')


if __name__=='__main__':
    main()
