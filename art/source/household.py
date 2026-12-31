"""Mio, a child's quilt, the almanac and original garden ornaments. Pillow only."""
from pathlib import Path
from PIL import Image, ImageDraw
from random import Random

out = Path(__file__).resolve().parents[2]/'src/Game/assets/original/seaside'
ink = '35273e'
def start(w,h):
    global im,d
    im = Image.new('RGBA',(w,h));d=ImageDraw.Draw(im)
def box(x,y,w,h,c):d.rectangle((x,y,x+w-1,y+h-1),'#'+c)
def oval(x,y,w,h,c):d.ellipse((x,y,x+w-1,y+h-1),'#'+c)
def rim(x,y,w,h,c):box(x,y,w,h,ink);box(x+1,y+1,w-2,h-2,c)
def save(name):im.save(out/(name+'.png'))

start(16,24)
palette=dict(k=ink,h='5c3642',b='8d4d46',f='ffdbad',c='ef9473',s='f3ad85',r='c44e49',
             t='5399a3',g='ef993c',y='ffce51',a='fff1ad',w='fff5db',l='48425f')
for y,row in enumerate(['....kk....kk....','...krhkkkkhrk...','..kkkbhbbbhkkk..','..khbbhbhbbhhk..',
                        '..khbhhhhhhbhk..','..khhhfhffhhhk..','..khkffkfffkhk..','..khfffkfffkhk..',
                        '...kfccffffcck..','....kkfsfffkk...','.....ktywwtk....','....kygyyytak...',
                        '....kafayygtk...','....kffyyggfk...','.....krrrrrk....','.....ktwwttk....',
                        '......kfkfk.....','......klklk.....','.....kkkkkk.....']):
    for x,c in enumerate(row):
        if c!='.':box(x,y+5,1,1,palette[c])
save('mio')
start(32,32);rim(1,1,30,30,'ffc8a1');rim(8,2,16,8,'fff1ce');box(10,7,12,1,'e9b997')
rim(1,9,30,22,'c85c55');box(2,10,28,3,'ffe4ad');box(3,15,26,14,'df765c')
for x in (6,15,24):
    for y in (18,25):
        oval(x-2,y-1,5,3,'ffd5a3');oval(x-1,y-2,3,5,'ffd5a3');box(x,y,1,1,'ffac42')
save('futon')
start(12,12);rim(1,0,10,12,'307584');box(2,9,8,2,'fbd39c');box(2,1,1,8,'234669');box(5,2,4,2,'ffdfa7')
for i in range(6):box(i+4,6+i//2%2,1,1,'acf1db')
save('almanac')

# Each ornament fits the same 64 x 80 foot pivot as the Garden atlas.
sheet=Image.new('RGBA',(64*6,80*3));r=Random(121)
def mark(i):sheet.alpha_composite(im,(64*(i%6),80*(i//6)))
for i,pal in enumerate([['5b3148','933941','c3513f','e97842','ffbd54'],['1d4146','285451','37715a','549461','93b65e'],['663e57','a65d75','cc8390','ffb1ac','ffddc4']]):
    start(64,80);oval(18,68,36,9,'1b253c61');rim(28,24,8,50,'75483c');box(29,45,2,27,'ac7049')
    for side in (-1,1):d.line((32,58,32+side*17,35),'#543b39',4)
    for y in range(46,15,-6):
        spread = (y-10)//2 if i==1 else int(19-abs(y-33)*.54)
        for x in range(32-spread,34+spread,6):
            yy=y+r.randint(-3,3)
            for k in range(5):
                rad=11-k*2;oval(x-rad-k, yy-rad-k,rad*2,rad*(1 if i==1 else 2),pal[k])
                for j in range(9):oval(x+r.randint(-rad,rad)-k,yy+r.randint(-rad,rad//2)-k,3,2,pal[k])
    mark(i)
for i in range(3,18):
    start(64,80);oval(21,70,24,5,'17233850')
    if i<=8:
        for j in range(26):
            x,y=r.randint(20,42),r.randint(69,74);a=x+r.randint(-4,4);b=y-r.randint(5,14)-(12 if i==8 else 0)
            d.line((x,y,a,b),'#'+r.choice(['366044','87a547','568b46','aabb58']),2)
            col=['cf4051','fff8cf','ffd14f','ed423c','ad87de','f8dc9e'][i-3]
            if j%2:oval(a-2,b-2,5,4,col);box(a,b,1,1,'af552b')
    if i in (9,10,11):
        for j in range(4):
            x,y=r.randint(23,37),r.randint(68,73);w=4+(i-9)*5
            oval(x-w//2,y-w//2,w+2,w//2+3,'444451');oval(x-w//2,y-w//2,w,w//2+1,'787884');oval(x-w//2,y-w//2,w-2,w//3,'b7b09a' if i<11 else '87a758')
    if i==12:
        for x,y in [(31,68),(23,73),(40,73)]:oval(x-5,y-1,10,5,'695950');oval(x-5,y-2,10,4,'d9c6a2')
    if i==13:
        rim(28,58,8,16,'817a76');rim(24,52,16,10,'d2a569');box(26,54,12,6,'ffe39c');rim(22,49,20,4,'6a686b');oval(26,44,12,7,'8d8983');oval(30,40,4,5,'bfb5a1')
    if i==14:
        rim(25,65,14,9,'ae5243');rim(23,62,18,5,'de8050')
        for j in range(14):oval(r.randint(21,37),r.randint(49,60),6,5,r.choice(['54753f','95b346','f18c74','ffe497']))
    if i==15:
        for x in [18,43]:rim(x,53,4,21,'735140')
        for y in [53,58,64,67]:rim(15,y,35,4,'cc824a');box(16,y+1,33,1,'f4b567')
    if i==16:
        rim(30,24,5,50,'495066');rim(28,68,9,6,'646676');rim(30,24,14,4,'677084');rim(38,27,11,13,'ffc16b');box(40,29,6,9,'fff4c2');rim(37,25,13,4,'56627a')
    if i==17:
        rim(30,58,5,16,'a73132');rim(24,46,17,19,'d8443c');rim(23,44,19,5,'f65942');box(27,51,11,2,ink);box(28,56,9,5,'ffe9c4');box(29,47,6,1,'ffc38a')
    mark(i)
sheet.save(out/'ornaments.png')
icons=Image.new('RGBA',(192,96))
for i in range(18):
    x,y=i%6,i//6; icon=sheet.crop((64*x,80*y,64*x+64,80*y+80));icon=icon.crop(icon.getbbox());icon.thumbnail((32,32),Image.Resampling.NEAREST)
    icons.alpha_composite(icon,(32*x+(32-icon.width)//2,32*y+32-icon.height))
icons.save(out/'ornament_brushes.png')
