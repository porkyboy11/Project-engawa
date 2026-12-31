"""Original Engawa blockout art. Optional rebuild: python art/source/seaside.py (Pillow)."""
from pathlib import Path
import math
import random
from PIL import Image, ImageDraw

out = Path(__file__).resolve().parents[2] / 'src/Game/assets/original/seaside'
out.mkdir(parents=True, exist_ok=True)
rng = random.Random(27)
pick, rand = rng.choice, rng.randrange
ink, wood, gold, cream = '383745', '795043', 'e9ab63', 'fff2c8'

def canvas(w,h):
    global img,d
    img=Image.new('RGBA',(w,h))
    d=ImageDraw.Draw(img)

def save(name): img.save(out/(name+'.png'))
def box(x,y,w,h,c): d.rectangle((x,y,x+w-1,y+h-1),'#'+c)
def line(x,y,u,v,c): d.line((x,y,u,v),'#'+c)
def oval(x,y,w,h,c): d.ellipse((x,y,x+w-1,y+h-1),'#'+c)
def poly(points,c): d.polygon(points,'#'+c)
def rim(x,y,w,h,c,edge=ink):
    box(x,y,w,h,edge)
    box(x+1,y+1,w-2,h-2,c)

# A continuous ground layer, with the playable beach ending at row 24.
canvas(704,448)
box(0,0,704,448,'8bad65')
for i in range(1500):
    x,y=rand(704),rand(339)
    oval(x,y,rand(4,27),rand(3,10),pick(['95b567','83a663','7da263','9fbc6c']))
for i in range(4600):
    x,y=rand(704),rand(338)
    colour=pick(['bdd277','74985a','618956','adca71'])
    box(x,y,rand(1,4),1,colour)
    if i%4==0:
        line(x,y,x-1,y-2,colour); line(x+1,y,x+2,y-3,colour)
for i in range(95):
    x,y=rand(704),rand(330)
    for j in range(7):
        u,v=x+rand(-9,10),y+rand(-4,5)
        box(u,v,1,3,'4d8056'); box(u,v,2,1,pick([cream,'ffdf70','fff7d6','f5ac88']))
for x in range(704):
    y=int(337+3*math.sin(x/23)+rand(4))
    box(x,y,1,448-y,'dab076');box(x,y+3,1,448-y,'f3d394')
    y=int(382+2*math.sin(x/14)+1.5*math.sin(x/5))
    for n,c in [(-7,'e7bd89'),(-3,'f9dfaf'),(-1,'f9fbdb'),(1,'92dfcf'),(4,'5ec6bc'),(13,'44adae'),(30,'378fa2'),(49,'307d98')]:
        box(x,y+n,1,448-y-n,c)
for i in range(930):
    x,y=rand(704),rand(348,446)
    if y<374:
        box(x,y,rand(1,4),1,pick(['deb278','ffedb7','e5bc7e']))
        if i%18==0: box(x,y-1,2,2,pick([cream,'d68d72','ad8270']))
    if y>=388: box(x,y,rand(2,13),1,pick(['def8cb','76d5c3','64c6bf','368ba5']))
for x in (14*16,30*16):
    for y in range(180,353):
        a=x-5+int(4*math.sin(y/16))+rand(4)
        box(a,y,24+rand(4),1,'dec084')
        for k in range(3):box(a+rand(24),y,2,1,pick(['f4d79b','c6a673']))
    for y in range(194,237,11):
        rim(x-1+rand(-3,4),y,18,9,'d8c6a4','b09178')
for y in (239,284):
    for x in range(0,704,16):
        rim(x,y,16,6,'baaf99','777b7a');box(x+1,y,15,1,'e4d7b4')
box(0,245,704,39,'86858b');box(0,245,704,2,'747681')
for i in range(700):box(rand(704),rand(247,284),rand(1,4),1,pick(['777984','969399']))
for y in (249,279):box(0,y,704,1,'e8dbbf')
for x in range(0,704,44):box(x,264,20,2,'dacea9')
for start,end in [(0,12),(17,28),(33,44)]:
    for x in range(start*16,end*16,16):
        for y in (312,318):
            box(x,y,16,3,wood);box(x,y,16,1,'dfb27a')
        rim(x,309,5,15,'a77558');box(x,309,5,2,'f5cd92')
save('coast')

# The two houses share an entrance, but have different roof and paint colours.
def window(x,y,w,h):
    rim(x-2,y-2,w+4,h+4,wood)
    rim(x,y,w,h,'567487');box(x+1,y+1,w-2,h//2,'8dc2bf')
    for i in range(3,w-2,8):line(x+i,y+1,x+i-3,y+5,'ccdfc7')
    for i in range(0,w,10):box(x+i,y,1,h,wood)
    box(x,y+h//2,w,1,wood);box(x-2,y+h+1,w+4,1,gold)

def pot(x,y):
    rim(x-4,y-6,9,7,'b66348');box(x-5,y-6,11,2,'e99a64')
    for i in range(12):
        u,v=x+rand(-5,6),y+rand(-16,-7)
        line(x,y-7,u,v,'396758');oval(u-1,v-1,4,3,pick(['599550','a2bf58','3b7253']))
        if i%3==0:box(u,v-1,2,2,'ffc9a7')

for name,shades,wall in [('cottage',('273647','405268','566f7c','809396'),'ecd39f'),('neighbour',('543642','883e40','ad5744','e48b58'),'f1b888')]:
    canvas(176,160)
    box(9,54,158,95,'29264355');rim(8,62,160,82,wall)
    for x in range(10,166,8):box(x,80,1,55,'c89873')
    for y in range(119,136,4):
        box(9,y,158,4,wood);box(9,y,158,1,'a3654a')
    for x in (10,60,70,90,100,161):rim(x,72,5,65,'905440')
    window(20,90,32,23);window(110,90,42,23)
    rim(70,85,20,52,'654037');rim(73,89,14,43,'bf774c')
    for x in range(74,87,3):box(x,90,1,40,wood)
    rim(73,91,14,14,'f4cd83');box(79,91,1,14,wood);box(73,98,14,1,wood)
    box(84,111,2,4,'ffda83')
    for y in range(133,144,4):
        rim(7,y,162,5,wood);box(8,y,160,1,'d59761')
    rim(68,141,24,5,'b28363');box(69,141,22,1,'fbd598')
    # Shade the opaque plaster and beams, not the scenery behind the house.
    img.alpha_composite(Image.new('RGBA',(160,9),'#36304959'),(8,74))
    for x in (64,95):
        box(x,78,1,10,ink);oval(x-4,85,9,13,'9a3b36');oval(x-3,85,6,12,'ec6641');box(x-1,86,2,9,'ffae52');box(x-2,96,5,2,ink)
    a,b,c,e=shades
    for i in range(10):
        y=16+i*6;left=22-2*i
        box(left-2,y,180-left*2,8,a);box(left,y,176-left*2,6,c)
        for x in range(left,176-left,8):
            line(x,y,x-2,y+5,b);line(x+1,y,x-1,y+5,e);box(x-1,y+5,4,1,b)
        box(left-1,y+6,178-left*2,1,a)
    for x in range(3,173,6):
        oval(x-2,73,7,7,a);oval(x-1,74,5,4,c);box(x,74,3,1,e)
    rim(15,11,146,7,b,a);box(16,12,144,2,e)
    for x in range(16,161,10):box(x,12,2,5,a)
    pot(16,142);pot(106,141);pot(118,141)
    rim(142,120,16,16,'85563e');box(143,122,14,1,gold)
    assert img.getchannel('A').crop((8,74,168,83)).getextrema() == (255,255), f'{name}: translucent eaves'
    save(name)

canvas(160,128)
rim(0,0,160,128,'784335')
for y in range(8,125,8):
    for x in range(1-(y%24),159,32):
        box(x,y,31,7,pick(['ca8c5c','d59968','ce9160']));box(x,y,31,1,'e4af77')
for x in (0,150):rim(x,0,10,128,'90593f')
for x in (0,80):rim(x,121,64 if x==0 else 80,7,wood)
rim(0,0,160,16,'e9c897');window(49,2,34,11);window(106,2,34,11)
rim(45,56,55,42,'e8ba77',wood);rim(48,59,49,36,'d98769','fff0ac');rim(51,62,43,30,'c46552','eeab6d')
for x in (54,86):
    for y in (65,84):box(x,y,5,5,'f1b879')
box(63,118,18,8,'e3b174');save('inside')
canvas(32,48);rim(0,0,32,48,wood);rim(2,3,28,42,cream);rim(5,5,22,10,'fffcdf','dda984');rim(2,16,28,28,'428a89','36606b');box(3,17,26,4,'a3d4be')
for x in range(6,29,7):box(x,23,1,20,'6ab0a2')
save('bed')
canvas(32,32);rim(1,4,30,28,wood);rim(0,0,32,27,'b96843');rim(2,2,28,22,'db9557',wood)
# Keep the tabletop clear: its contents are individual, movable instances.
for y in [9,16]: line(3,y,28,y,'cb804c')
for x,y in [(5,5),(21,12),(12,20)]: line(x,y,x+4,y,'e7a463')
save('table')
canvas(16,16);rim(0,0,16,16,wood);rim(0,0,16,12,'ddd6ad');rim(2,2,12,8,'708e94');box(7,0,2,6,cream);save('sink')
canvas(16,20);pot(8,19);save('pot')

canvas(56,68)
rim(24,37,9,30,wood);box(25,46,2,19,'af784b');line(25,59,14,43,wood)
for x,y,r in [(27,39,16),(16,36,15),(40,35,14),(29,23,20),(14,24,10),(39,24,11),(25,14,12)]:
    for i,col in enumerate(('294e48','397257','539253','80ab51','adc659')):
        rad=r-i*2
        if rad<2:continue
        oval(x-rad-i,y-rad-i*2,rad*2,rad*2,col)
        for j in range(14):
            xx=x+rand(-rad,rad)-i;yy=y+rand(-rad,rad)-i*2
            if (xx-x+i)**2+(yy-y+i*2)**2<rad**2:oval(xx-2,yy-1,5,4,col)
save('tree')

canvas(16,24)
pixels=['.....kkkkkk.....','...kkhhhhhhkk...','..khhbbbbbbhhk..','..khbbbhhhbbhk..','.khbhhhhbhhhbhk.','.khhhhhhhhhhhhk.','.khhkhhhkhhkhhk.','.khkfkhkffkfkhk.','.khffkffffkffhk.','..kffkffffkffk..','..ksppffffppsk..','...kkssffsskk...','..krrrffffrrrk..','..kerrrrrrrrek..','.kreeeeeeeeeerk.','.krkkeeeeeekk rk.'.replace(" ",""),'.kffkeewweerkffk.','..kkkeeeeeekkk..','....krrrrrrk....','....kddkkddk....','....kddkkddk....','....kwwkkwwk....','...kgggkkgggk...','...kkkkkkkkkk...']
colors=dict(k=ink,h='503443',b='825040',f='ffdaa0',s='dd8b62',p='ea9277',r='a63d41',e='e95942',w=cream,g='603e38',d='3e5368')
for y,row in enumerate(pixels):
    for x,ch in enumerate(row):
        if ch!='.':box(x,y,1,1,colors[ch])
save('traveller')

# Standalone neighbour for installs without optional character sheets.
canvas(16,24)
colors.update(h='383545', b='6d5869', r='205264', e='31928d', d='354159', w='f5c568')
for y,row in enumerate(pixels):
    for x,ch in enumerate(row):
        if ch!='.':box(x,y,1,1,colors[ch])
box(2,4,3,1,gold);box(4,3,1,1,cream)
save('aki')
