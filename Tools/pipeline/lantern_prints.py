"""Produce the Lantern Row decal sheet from game fonts and a drawn fish motif."""
from PIL import Image, ImageFont, ImageDraw
from pathlib import Path
from math import sin, cos, pi, sqrt
import numpy as np
im=Image.new("RGB",(2048,2048))
d=ImageDraw.Draw(im)
ink="#0a1924"; teal="#1a4c50"; paper="#f3d6a0"; red="#d64524"; gold="#ffa53c"
def label(x,y,s,size,colour=paper,f="big-shoulders-display-latin-800-normal"):
    font=ImageFont.truetype(str(Path("Assets/Resources/Fonts")/(f+".ttf")),size)
    d.text((x,y),s,font=font,fill=colour,anchor='mm')
def tide(x,y,w,h,step,colour):
    for j in range(h//step):
        for i in range(w//(step*2)+2):
            a=x+2*i*step-(j%2)*step
            b=y+j*step
            for n in range(step,0,-max(1,step//4)):
                d.arc((a-n,b-n,a+n,b+n),180,360,fill=colour,width=3)
def disk(x,y,r,c):
    d.ellipse((x-r,y-r,x+r,y+r),fill=c)
# Screen-printed carp swimming across an evening sun.
d.rectangle((1024,0,2047,1023),ink)
disk(1510,456,348,red)
for y in range(84,820,19):
    d.line((1055,y,2000,y),fill=ink,width=2)
tide(1120,790,740,190,48,teal)
# A curved silhouette with a forked tail, fins and an overlapping scale pattern.
def shape(points,fill,outline=ink):
    pts=[(x+1024,y) for x,y in points]
    d.polygon(pts,fill,outline,width=7)
shape([(335,580),(329,703),(269,807),(169,879),(173,807),(209,732),(126,729),(36,652),(133,666),(216,658)],paper)
shape([(376,603),(372,742),(486,825),(481,767),(422,651)],gold)
shape([(564,318),(503,255),(508,154),(557,108),(568,188),(675,262)],gold)
for n in range(8):
    d.line((1347,637,1172+n*19,750+n*8),fill=red,width=4)
for i in range(140,-1,-1):
    t=i/140
    x=1808-505*t
    y=210+480*t+68*sin(t*pi)
    r=140*(1-t*t)+23*t
    disk(x,y,r+2,gold)
    disk(x,y,r,paper if i<33 else gold)
for j in range(11):
    for n in range(-4,5):
        t=.25+.052*j+.026*(n%2)
        w=1-t*t
        x=1808-505*t+n*21*w
        y=210+480*t+68*sin(t*pi)+n*21*w
        r=23*w
        disk(x,y,r+3,ink)
        disk(x,y,r,red if (j-2*n)%9<3 else paper)
        disk(x+4,y-4,r*.74,gold if n>0 else red)
disk(1785,175,67,red)
disk(1871,234,25,ink)
disk(1878,225,7,paper)
d.arc((1622,123,1867,368),32,120,fill=ink,width=9)
d.arc((1618,128,1856,379),40,108,fill=red,width=6)
shape([(672,371),(789,409),(861,474),(875,540),(755,514),(639,430)],paper)
for n in range(6):
    d.line((1693,143+n*8+245,1857+n*5,463+n*11),fill=red,width=5)
d.arc((1890,126,1993,349),270,400,fill=paper,width=6)
label(1240,106,"LOW",106)
label(1250,212,"TIDE",106)
label(1772,879,"FISH  MARKET",62)
label(1770,943,"L A N T E R N    R O W",27,gold)
# Long woven pennants and split curtains.
for j,(bg,fg,text,foot) in enumerate([(teal,paper,"夜市街","NIGHT MARKET"),(red,paper,"夜食堂","LATE KITCHEN")]):
    l=512*j
    d.rectangle((l,0,l+511,1535),bg)
    tide(l+110,1305,290,190,46,ink)
    d.rectangle((l+28,26,l+483,1507),outline=fg,width=5)
    disk(l+256,180,92,fg)
    for t in range(4):d.line((l+156,183+t*21,l+356,183+t*21),fill=bg,width=9)
    for t,c in enumerate(text):label(l+256,450+t*284,c,244,fg,"DotGothic16")
    label(l+256,1215,foot,56,fg)
for j,(l,y,txt,bg,fg) in enumerate([(1024,1024,"N I G H T    L I N E",teal,paper),(1024,1280,"ESTUARY",ink,gold),(0,1536,"MOTOR  WORKS",ink,paper),(1024,1536,"LOW  TIDE",paper,ink),(0,1792,"NIGHT  MARKET",red,paper),(1024,1792,"NOODLE  BAR",ink,paper)]):
    d.rectangle((l,y,l+1023,y+255),bg)
    d.rectangle((l+17,y+17,l+1006,y+238),outline=fg,width=3)
    label(l+512,y+119,txt,128 if j!=0 else 90,fg)
rng=np.random.default_rng(44)
grain=rng.normal(0,6,(2048,2048,1))+rng.normal(0,4,(1,2048,1))
rgb=np.array(im,dtype=float)+grain
rgb[rng.random((2048,2048))<.016]*=.34
Image.fromarray(np.uint8(np.clip(rgb,0,255))).save("Assets/StreamingAssets/LanternPrints.png")
