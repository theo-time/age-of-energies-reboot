"""A dense forest, a berry field and bare land, as the game generates them, in three seasons."""
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import scene as S, random
from PIL import Image
ims=[]
def scatter(x,y):                       # same as MapChunk.GetScatter
    M=0xFFFFFFFF;h=((x*374761393)&M)^((y*668265263)&M);h=((h^(h>>13))*1274126177)&M
    a=round(((h&255)/127.5-1)*.16*64)/64;b=round((((h>>16)&255)/127.5-1)*.06*64)/64
    return a+2*b,2*b-a                  # map units on screen to grid
for se in ('summer','autumn','winter'):
    r=random.Random(2);it=[]
    for x in range(-14,15):
        for y in range(-14,15):
            v=r.randrange(8);k,n=[('oak',1),('oak',2),('oak',3),('birch',1),('birch',2),('pine',1),('pine',2),('pine',3)][v];a,b=x-y,x+y;dx,dy=scatter(x,y);X,Y=x+dx,y+dy
            if b>1 and a<4: it.append((f'tree_{k}_{n}_{se}',X,Y))
            elif b<=0 and b>-9 and a>-7 and a<5: it.append((f"bush_{'ripe' if r.random()<.6 else 'picked'}_{v%2+1}_{'winter' if se=='winter' else 'summer'}",X,Y))
    it+=[('villager_red_idle_SE',-3.02,-2.02),('villager_blue_walk_SW_2',1,1),('villager_cream_idle_SE',4,-3)]
    ims.append(S.draw(0,0,440,420,lambda x,y:'snow' if se=='winter' else 'grass',it).convert('RGB'))
W=Image.new('RGB',(1320,420));[W.paste(i,(440*k,0)) for k,i in enumerate(ims)];W.save(sys.argv[1])
