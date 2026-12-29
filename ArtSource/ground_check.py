"""The ground as the game draws it: tiles, then one edge per tile and terrain."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import ground as G, math, random
from PIL import Image
def variant(x,y):                        # same as MapView.GetVariant
    M=0xFFFFFFFF;h=((x*73856093)&M)^((y*83492791)&M);h=((h^(h>>13))*1274126177)&M;return ((h>>16)&0xFFFF)%4
def mask(at,x,y,t):
    m=sum(1<<b for b,(a,c) in enumerate(G.BITS) if at(x+a,y+c)==t)
    for b in range(4,8):
        if m>>(b-4)&1 or m>>((b-3)%4)&1: m&=~(1<<b)
    return m
def draw(at,w,h):
    im=Image.new('RGBA',(w,h));R=range(-22,23);P=lambda x,y:((x-y)*32+w//2-32,h//2-(x+y)*16-16)
    cells=sorted(((x,y) for x in R for y in R),key=lambda c:-(c[0]+c[1]))
    for x,y in cells: a=Image.fromarray(G.tile_with_skirt(at(x,y),variant(x,y)),'RGBA'); im.paste(a,P(x,y),a)
    for t in G.SPREADING:
        for x,y in cells:
            if G.ORDER.index(t)>G.ORDER.index(at(x,y)):
                m=mask(at,x,y,t)
                if m: a=Image.fromarray(G.edge(t,m),'RGBA'); im.paste(a,P(x,y),a)
    return im
def at(x,y):
    n=lambda s,o:math.sin(x*s+o)+math.sin(y*s*1.1+o*2)+.6*math.sin((x+y)*s*1.7+o)
    if abs(x+2)<=1 and abs(y+1)<=1: return 'paved'
    if n(.35,1)>1.35: return 'sand'
    if n(.4,4)>1.35: return 'rock'
    if n(.3,2.2)>1.7: return 'water'
    r=random.Random(x*991+y).random()
    return 'snow' if x-y>7 and r<.55 else 'grass'
draw(at,900,460).resize((1800,920),0).convert('RGB').save(sys.argv[1])
