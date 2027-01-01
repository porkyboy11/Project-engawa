"""Periodic 32 px terrain and corner transitions for Stillwater."""
from random import Random
import numpy as np
from PIL import Image, ImageDraw
from terrain import mask_sdf

TAU=np.pi*2
MATERIALS=['garden_moss','bamboo_trail','shrine_flags','moss_flags','silver_gravel','rake_east','rake_south','rake_waves']


def field(n,seed):
    rng=np.random.default_rng(seed)
    y,x=np.indices((n,n))
    value=np.zeros((n,n))
    for size,amount in [(2,1),(4,.55),(8,.26),(16,.14)]:
        grid=rng.normal(size=(size,size))
        a,b=x*size/n,y*size/n
        i,j=a.astype(int),b.astype(int)
        u,v=a-i,b-j
        value+=amount*((1-v)*((1-u)*grid[j,i]+u*grid[j,(i+1)%size])+
                       v*((1-u)*grid[(j+1)%size,i]+u*grid[(j+1)%size,(i+1)%size]))
    return value


def color(base,light):
    return np.clip(np.asarray(base)+light[:,:,None],0,255).astype('uint8')


def paving(n,noise,cloud,aged):
    # A toroidal field of individually chipped granite slabs.
    rng=np.random.default_rng(207 if aged else 122)
    y,x=np.indices((n,n))
    x=x+field(n,41)*1.3
    y=y+field(n,60)*1.2
    distances=[]
    colors=[]
    for j in range(n//8):
        for i in range(n//16):
            u=(i+.5*(j%2))*16+rng.uniform(-4,4)
            v=j*8+rng.uniform(-2,2)
            dx=abs((x-u+n/2)%n-n/2)
            dy=abs((y-v+n/2)%n-n/2)
            distances.append((dx**3+(dy*1.45)**3)**(1/3))
            colors.append(rng.choice([[147,148,141],[124,135,139],[162,154,141],[116,123,126],[141,146,149]]))
    ids=np.argmin(distances,axis=0)
    first,second=np.partition(distances,1,axis=0)[:2]
    gap=second-first+noise*.035
    edge=gap<1.12
    top=np.roll(edge,1,0)|(np.roll(ids,1,0)!=ids)
    left=np.roll(edge,1,1)|(np.roll(ids,1,1)!=ids)
    bottom=np.roll(edge,-1,0)|(np.roll(ids,-1,0)!=ids)
    light=noise*.76+cloud*9+top*32+left*13-bottom*39-(np.roll(bottom,-1,0)*12)
    stone=color(np.array(colors)[ids],light)
    stone[edge]=color([52,53,58],noise*.5)[edge]
    moss=(gap<(3.5 if aged else 2.2))&(field(n,28)+noise*.065>(-.45 if aged else .72))
    stone[moss]=color([100,126,61],noise*1.7+cloud*8)[moss]
    return stone


def surface(name,n):
    y,x=np.indices((n,n))
    rng=np.random.default_rng(317)
    noise=rng.normal(0,7,(n,n))
    cloud=field(n,713)
    if name.endswith('_flags'):
        pixels=paving(n,noise,cloud,name=='moss_flags')
    elif name=='garden_moss':
        light=cloud*17+noise*1.6+field(n,9)*9
        pixels=color([76,107,58],light)
        pixels[:,:,2]=np.clip(52+light*.4,35,105)
    elif name=='bamboo_trail':
        pixels=color([160,130,87],noise+cloud*12)
    else:
        phase=y.astype(float)
        if name=='rake_south':
            phase=x
        if name=='rake_waves':
            phase=phase+5*np.sin(x*TAU/n)+1.5*np.sin(x*TAU*2/n)
        relief=0 if name=='silver_gravel' else grooves(phase)
        pixels=color([205,196,172],noise*1.4+cloud*3+relief)
    image=Image.fromarray(pixels).convert('RGBA')
    draw=ImageDraw.Draw(image)
    rand=Random(name)
    for _ in range(n*n//12):
        u,v=rand.randrange(n),rand.randrange(n)
        if name=='garden_moss':
            draw.line((u,v,u+1,v-rand.randrange(3)),rand.choice(['#304937','#658843','#96ac55','#547239']))
        if name=='bamboo_trail':
            draw.line((u,v,u+rand.randrange(3),v),rand.choice(['#806042','#b89b69','#d4b884','#987852']))
    if name=='bamboo_trail':
        for _ in range(n*n//192):
            x,y=rand.randrange(n),rand.randrange(n)
            dx=rand.choice([-1,1])*rand.randint(4,10)
            dy=rand.randint(-5,5)
            for u in [x,x-n,x+n]:
                for v in [y,y-n,y+n]:
                    draw.line((u,v+1,u+dx,v+dy+1),'#795e3e')
                    draw.polygon([(u,v),(u+dx//2,v+dy//2-1),(u+dx,v+dy),(u+dx//2,v+dy//2+1)],
                                 rand.choice(['#b4b456','#7a893b','#d9b95b','#766a35']))
                    draw.line((u,v,u+dx//2,v+dy//2-1),'#e5ce79')
    return image


def grooves(phase):
    return np.array([-29,-14,8,21,11,4,-2,-11])[np.floor(phase+.5).astype(int)%8]


def ripple(size):
    y,x=np.indices((size,size))
    r=np.hypot(x-(size-1)/2,y-(size-1)/2)
    noise=np.random.default_rng(87).normal(0,10,r.shape)
    im=Image.fromarray(color([205,196,172],noise+grooves(r))).convert('RGBA')
    fade=np.clip((size/2-1-r+noise*.1)/12,0,1)
    im.putalpha(Image.fromarray((fade*fade*(3-2*fade)*255).astype('uint8')))
    return im


def edges():
    masks=[]
    for m in range(16):
        d=np.array([[2*mask_sdf(m,i/2-.25,j/2-.25) for i in range(32)] for j in range(32)])
        # Keep a fixed two-pixel boundary for all matching corner pairs.
        for row in (0,1,30,31):
            a,b=(1,2) if row<2 else (4,8)
            for i in range(32):
                d[row,i]=boundary(m,a,b,i)
        for col in (0,1,30,31):
            a,b=(1,4) if col<2 else (2,8)
            for i in range(32):
                d[i,col]=boundary(m,a,b,i)
        masks.append(d)
    return masks


def boundary(m,a,b,i):
    if bool(m&a)==bool(m&b):
        return 32 if m&a else -32
    return 15.5-i if m&a else i-15.5


def margins(n,seed):
    # Sample the same grains on both sides of every tile boundary, including wrap.
    rng=np.random.default_rng(seed)
    index=np.arange(n)
    index[31::32]=(index[31::32]+1)%n
    coarse=rng.normal(size=(n//8,n//8))
    coarse=np.asarray(Image.fromarray(coarse.astype('float32')).resize((n,n),Image.Resampling.BILINEAR))
    grain=rng.normal(size=(n,n))
    broken=rng.normal(size=(n//2,n//2)).repeat(2,0).repeat(2,1)
    noise=1.8*coarse+.95*broken+1.15*grain
    return noise[np.ix_(index,index)]


def transition(tile,d,name,noise):
    if d.min()>20 or d.max()<-20:
        return tile.copy() if d.min()>20 else Image.new('RGBA',tile.size)
    if name.endswith('_flags'):
        width,scatter=4.5,.68
    elif name.startswith('rake') or name=='silver_gravel':
        width,scatter=6,.65
    else:
        width,scatter=9,1.35
    distance=d+noise*scatter
    t=np.clip(.5+distance/(2*width),0,1)
    alpha=t*t*(3-2*t)
    # Keep the pixel grain visible through the transition instead of outlining it.
    light=(1-alpha)*(noise*4-10)
    result=Image.fromarray(color(np.asarray(tile)[:,:,:3],light)).convert('RGBA')
    result.putalpha(Image.fromarray(np.rint(alpha*255).astype('uint8')))
    return result

