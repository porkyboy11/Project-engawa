"""Rebuild the pond and bake a seamless, transparent animated sprite sheet."""
from math import atan2, sin, cos, degrees, tau
import json
from PIL import Image, ImageDraw
from pond import bank, layers, pad_positions, dest, grass

water=Image.open(dest/'bare.png').convert('RGBA')
frames=120
fps=10
width,height=water.size
out=dest/'animation'
out.mkdir(exist_ok=True)


def position(i,t):
    outer=i<5
    phase=(t+i/5 if outer else -t+(i-5)/3)*tau
    angle=phase+.11*sin(phase*3+i)+.06*sin(phase*2)
    if outer:
        return 190+112*cos(angle)+5*sin(3*angle+i),119+47*sin(angle)+8*sin(2*angle+.3)
    return 189+53*cos(angle),119+18*sin(angle)+5*sin(angle*2+i)


def swimmer(i,t):
    x,y=position(i,t)
    u,v=position(i,t+.002)
    angle=degrees(atan2(x-u,y-v))
    source=layers[('kohaku','ogon','showa')[i%3]]
    body=Image.new('RGBA',(32,32))
    beat=t*tau*(14+i%4)+i
    for j in range(32):
        bend=round(6*(j/31)**2.6*sin(beat-j*.19))
        body.paste(source.crop((0,j,16,j+1)),(8+bend,j))
    sprite=body.rotate(angle,expand=True)
    return sprite,(round(x)-sprite.width//2,round(y)-sprite.height//2)


def render(t):
    pond=water.copy()
    fish=[swimmer(i,t) for i in range(8)]
    for sprite,(x,y) in fish:
        shadow=Image.new('RGBA',sprite.size,'#072e46')
        shadow.putalpha(sprite.getchannel('A').point(lambda a:a//2))
        pond.alpha_composite(shadow,(x+3,y+5))
    for sprite,point in fish:
        pond.alpha_composite(sprite,point)
    rings=Image.new('RGBA',water.size)
    draw=ImageDraw.Draw(rings)
    for i in range(8):
        age=(t*2+i*.371)%1
        if age>.38:
            continue
        x,y=map(round,position(i,t-age/2))
        for delay in (0,.085):
            progress=(age-delay)/(.38-delay)
            if progress<=0:
                continue
            r=round(3+20*progress)
            alpha=round(185*sin(progress*3.14159)**.7)
            box=(x-r,y-r//3,x+r,y+r//3)
            draw.arc(box,10,146,(173,238,228,alpha))
            draw.arc(box,199,317,(130,213,211,alpha))
    pond.alpha_composite(rings)
    for i,(x,y) in enumerate(pad_positions):
        pad=layers[('lily','lotus','lily','snow_lily')[i%4]]
        pond.alpha_composite(pad,(x-16+round(sin(t*tau+i)),y-16+round(sin(t*tau*2+i))))
    pond.alpha_composite(bank)
    return pond


sheet=Image.new('RGBA',(width*10,height*12))
back=Image.new('RGB',water.size)
for x in range(0,width,128):
    for y in range(0,height,128):
        back.paste(grass,(x,y))
preview=[]
for index in range(frames):
    frame=render(index/frames)
    sheet.paste(frame,(index%10*width,index//10*height))
    scene=back.copy()
    scene.paste(frame,(0,0),frame)
    preview.append(scene)
assert render(0).tobytes()==render(1).tobytes()
sheet.save(out/'swim.png')
palette=preview[0].quantize(256)
images=[im.quantize(palette=palette,dither=Image.Dither.NONE) for im in preview]
images[0].save(out/'swim.gif',save_all=True,append_images=images[1:],duration=1000//fps,loop=0,optimize=False)
(out/'manifest.json').write_text(json.dumps(dict(texture='swim.png',frame_px=water.size,hframes=10,vframes=12,
    order='row-major',fps=fps,frames=frames,loop=True,footprint_tiles=[12,8]),indent=2))
assert Image.open(out/'swim.gif').n_frames==frames

