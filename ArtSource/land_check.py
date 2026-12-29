"""Ground and plants together, placed like GridEnvironment does, in summer and at the first snow."""
import sys,os,math;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, ground_check as K, scene as S
from PIL import Image
R=22
def noise(seed,s=.1):
    r=np.random.default_rng(seed);g=r.uniform(-1,1,(30,30,2))
    def f(x,y):
        x,y=(x+R)*s*1.6+3,(y+R)*s*1.6+3;i,j=int(x),int(y);u,v=x-i,y-j;w=lambda t:t*t*(3-2*t)
        d=lambda a,b:g[i+a,j+b]@np.array([u-a,v-b]);return (d(0,0)*(1-w(u))+d(1,0)*w(u))*(1-w(v))+(d(0,1)*(1-w(u))+d(1,1)*w(u))*w(v)
    return {(x,y):f(x,y) for x in range(-R,R+1) for y in range(-R,R+1)}
def top(n,k,ok=lambda c:True): return set(sorted((c for c in n if ok(c)),key=lambda c:-n[c])[:k])
N=(2*R+1)**2;wood=top(noise(5),N//4);berry=top(noise(8),N//6);grow=wood|berry
free=lambda c:not any((c[0]+a,c[1]+b) in grow for a in(-1,0,1) for b in(-1,0,1))
desert=top(noise(3),N//18,free);rock=top(noise(9),N//25,lambda c:free(c) and c not in desert)
M=0xFFFFFFFF
def turn(x,y): h=((x*73856093)&M)^((y*19349663)&M);h=((h^(h>>13))*1274126177)&M;return ((h^(h>>16))&M)%1000/1000
def scatter(x,y):
    h=((x*374761393)&M)^((y*668265263)&M);h=((h^(h>>13))*1274126177)&M;a=round(((h&255)/127.5-1)*.16*64)/64;b=round((((h>>16)&255)/127.5-1)*.06*64)/64;return x+a+2*b,y+2*b-a
T=[('oak',1),('oak',2),('oak',3),('birch',1),('birch',2),('pine',1),('pine',2),('pine',3)];rnd=np.random.default_rng(1);var={c:int(rnd.integers(8)) for c in noise(1)}
def shot(cover,season,w=900,h=520):
    snowy=lambda x,y:turn(x,y)<cover
    at=lambda x,y:'snow' if snowy(x,y) else 'sand' if (x,y) in desert else 'rock' if (x,y) in rock else 'grass'
    im=K.draw(at,w,h);items=[]
    for c in var:
        s='winter' if snowy(*c) else season;X,Y=scatter(*c);k,n=T[var[c]]
        if c in wood: items.append((f'tree_{k}_{n}_{s}',X,Y,0))
        if c in berry: items.append((f"bush_{'picked' if var[c]==3 else 'ripe'}_{var[c]%2+1}_{'winter' if s=='winter' else 'summer'}",X,Y,.01))
    for n,x,y,o in sorted(items,key=lambda i:-(i[1]+i[2]+i[3])):
        s,ax,ay=S.spr(n);p=(int(round((x-y)*32+w//2-ax)),int(round(h//2-(x+y)*16-ay)))
        if -200<p[0]<w and -200<p[1]<h: t=Image.new('RGBA',im.size);t.paste(s,p);im=Image.alpha_composite(im,t)
    return im.convert('RGB')
a,b=shot(0,'summer'),shot(.6,'autumn');W=Image.new('RGB',(1800,520));W.paste(a,(0,0));W.paste(b,(900,0));W.save(sys.argv[1])
