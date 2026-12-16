import numpy as np, cv2, sys, os, math
OUT=sys.argv[1]; os.makedirs(OUT,exist_ok=True); SS=4
def grid(w,h):
    y,x=np.mgrid[0:h*SS,0:w*SS].astype(np.float32); return (x+0.5)/SS,(y+0.5)/SS
def sd_rrect(x,y,cx,cy,hw,hh,r):
    qx=np.abs(x-cx)-(hw-r); qy=np.abs(y-cy)-(hh-r)
    return np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r
def sd_circle(x,y,cx,cy,r): return np.hypot(x-cx,y-cy)-r
def cov(d,soft=0.6): return np.clip(0.5-d/soft,0,1)
def hexc(h): h=h.lstrip('#'); return np.array([int(h[i:i+2],16)/255 for i in (0,2,4)],np.float32)
class Img:
    def __init__(s,w,h): s.w,s.h=w,h; s.x,s.y=grid(w,h); s.c=np.zeros((h*SS,w*SS,4),np.float32)
    def paint(s,mask,col,alpha=1.0):
        col=np.broadcast_to(col,(s.h*SS,s.w*SS,3)) if np.ndim(col)==1 else col
        a=mask*alpha; da=s.c[...,3]
        out_a=a+da*(1-a)
        s.c[...,:3]=(col*a[...,None]+s.c[...,:3]*da[...,None]*(1-a[...,None]))/np.maximum(out_a[...,None],1e-6)
        s.c[...,3]=out_a
    def vgrad(s,top,bot,y0,y1):
        t=np.clip((s.y-y0)/max(y1-y0,1e-3),0,1)[...,None]; return hexc(top)*(1-t)+hexc(bot)*t
    def save(s,name):
        im=cv2.resize(s.c,(s.w,s.h),interpolation=cv2.INTER_AREA)
        bgra=np.dstack([im[...,2],im[...,1],im[...,0],im[...,3]])
        cv2.imwrite(os.path.join(OUT,name+".png"),(np.clip(bgra,0,1)*255+0.5).astype(np.uint8)); print(name,s.w,s.h)
def rrect_layers(name,w,h,r,layers,gloss=None,shadow=None):
    I=Img(w,h); cx,cy=w/2,h/2
    if shadow: I.paint(cov(sd_rrect(I.x,I.y,cx,cy+shadow[0],w/2-2,h/2-2-shadow[0],r)),hexc(shadow[1]),shadow[2])
    sh=shadow[0] if shadow else 0
    inset=2
    for (thick,top,bot) in layers:
        hw,hh=w/2-inset,(h-sh)/2-inset; c_y=(h-sh)/2
        d=sd_rrect(I.x,I.y,cx,c_y,hw,hh,max(r-inset+2,2))
        I.paint(cov(d),I.vgrad(top,bot,c_y-hh,c_y+hh)); inset+=thick
    if gloss:
        hw,hh=w/2-inset-gloss[0],(h-sh)/2-inset; c_y=(h-sh)/2
        d=sd_rrect(I.x,I.y,cx,c_y-hh*0.45,hw,hh*0.42,max(r-inset-gloss[0],4))
        I.paint(cov(d,1.5),np.array([1,1,1],np.float32),gloss[1])
    return I
def star(I,cx,cy,R,r,col_top,col_bot,outline=None):
    pts=[]
    for k in range(10):
        a=-math.pi/2+k*math.pi/5; rr=R if k%2==0 else r; pts.append((cx+rr*math.cos(a),cy+rr*math.sin(a)))
    def sd_poly(pts):
        x,y=I.x,I.y; d=np.full(x.shape,1e9,np.float32); s=np.ones(x.shape,np.float32); n=len(pts)
        for i in range(n):
            ax,ay=pts[i]; bx,by=pts[(i+1)%n]; ex,ey=bx-ax,by-ay; wx,wy=x-ax,y-ay
            t=np.clip((wx*ex+wy*ey)/(ex*ex+ey*ey),0,1); dx,dy=wx-ex*t,wy-ey*t; d=np.minimum(d,dx*dx+dy*dy)
            c1=(y>=ay); c2=(y<by); c3=(ex*wy>ey*wx); m=(c1&c2&c3)|(~c1&~c2&~c3); s=np.where(m,-s,s)
        return s*np.sqrt(d)
    d=sd_poly(pts)
    if outline: I.paint(cov(d-outline[0]),hexc(outline[1]))
    I.paint(cov(d),I.vgrad(col_top,col_bot,cy-R,cy+R))
    return d
# --- panels / buttons (9-slice) ---
rrect_layers("ui_pill",200,124,58,[(7,"#4FF266","#2FCB45"),(0,"#2E2080","#1A1250")],shadow=(6,"#0D0830",0.55)).save("ui_pill")
rrect_layers("ui_frame",256,256,72,[(9,"#FFE27A","#F0A622"),(5,"#3E1180","#3E1180"),(0,"#7432C4","#4C1A8E")]).save("ui_frame")
rrect_layers("ui_ribbon",300,160,64,[(8,"#FFE27A","#F0A622"),(0,"#6A24E6","#3F10A8")],gloss=(10,0.14),shadow=(8,"#1F0848",0.5)).save("ui_ribbon")
rrect_layers("ui_card",180,180,46,[(4,"#E3D2B4","#D6C09A"),(0,"#FFFBF3","#F4EBDC")]).save("ui_card")
for name,body,rim in [("green",("#6BFF55","#1ECC2C"),"#118A1C"),("orange",("#FFC15A","#F57A12"),"#B5520A"),("blue",("#6AD0FF","#1F86EE"),"#1159AE"),("purple",("#A866FF","#6A25D8"),"#45138F")]:
    rrect_layers("ui_btn_"+name,300,160,70,[(7,"#FFE27A","#F0A622"),(6,rim,rim),(0,body[0],body[1])],gloss=(10,0.28),shadow=(9,"#20103F",0.45)).save("ui_btn_"+name)
# square buttons (gear / toggles) - native size
rrect_layers("ui_btn_square",150,150,40,[(9,"#FFE27A","#E89B12"),(0,"#9447FF","#5A1CCB")],gloss=(8,0.2),shadow=(7,"#140A30",0.5)).save("ui_btn_square")
rrect_layers("ui_toggle_on",180,180,46,[(8,"#FFE27A","#F0A622"),(6,"#118A1C","#118A1C"),(0,"#6BFF55","#1ECC2C")],gloss=(9,0.26),shadow=(9,"#20103F",0.45)).save("ui_toggle_on")
rrect_layers("ui_toggle_off",180,180,46,[(8,"#D9D3E6","#A8A0BE"),(6,"#6E6688","#6E6688"),(0,"#B9B1CC","#8D84A6")],gloss=(9,0.18),shadow=(9,"#20103F",0.45)).save("ui_toggle_off")
# close X
I=Img(112,112); c=56
I.paint(cov(sd_circle(I.x,I.y,c,c+4,52)),hexc("#2A0C10"),0.5)
I.paint(cov(sd_circle(I.x,I.y,c,c,52)),hexc("#FFFFFF"))
I.paint(cov(sd_circle(I.x,I.y,c,c,44)),I.vgrad("#FF6A5C","#D21A1A",12,100))
I.paint(cov(sd_rrect(I.x,I.y,c,c-22,30,14,14),1.5),np.array([1,1,1],np.float32),0.25)
for s in (1,-1):
    u=((I.x-c)+s*(I.y-c))/math.sqrt(2); v=((I.x-c)-s*(I.y-c))/math.sqrt(2)
    d=np.maximum(np.abs(u)-22,np.abs(v)-6)
    I.paint(cov(d),hexc("#FFFFFF"))
I.save("ui_btn_close")
# icons (white, native size 96)
def gear(name,size,teeth=8):
    I=Img(size,size); c=size/2; x,y=I.x-c,I.y-c; r=np.hypot(x,y); a=np.arctan2(y,x)
    tooth=0.5+0.5*np.cos(a*teeth); tooth=np.clip((tooth-0.35)*3,0,1)
    R=size*0.30+size*0.12*tooth
    d=r-R; d=np.maximum(d,-(r-size*0.14))
    I.paint(cov(d,1.2),hexc("#FFFFFF")); I.save(name)
gear("ui_icon_gear",96)
def speaker(I,c,off=0):
    x,y=I.x,I.y
    body=sd_rrect(x,y,c*0.62+off,c,c*0.16,c*0.22,4)
    # cone: trapezoid
    t=np.clip((x-(c*0.62+off))/(c*0.42),0,1); half=c*0.22+t*c*0.30
    cone=np.maximum(np.maximum(np.abs(y-c)-half,(c*0.62+off)-x),x-(c*1.04+off))
    return np.minimum(body,cone)
I=Img(96,96); c=48
I.paint(cov(speaker(I,c,-8),1.0),hexc("#FFFFFF"))
for rr in (16,28):
    r=np.hypot(I.x-(c+4),I.y-c); a=np.abs(np.arctan2(I.y-c,I.x-(c+4)))
    d=np.maximum(np.abs(r-rr)-3.5,a-0.85); I.paint(cov(d,1.0),hexc("#FFFFFF"))
I.save("ui_icon_sound")
I=Img(96,96)
for hx,hy in ((30,70),(66,62)): I.paint(cov(sd_rrect(I.x,I.y,hx,hy,12,9,9),1.0),hexc("#FFFFFF"))
I.paint(cov(sd_rrect(I.x,I.y,39,44,3.5,26,2),1.0),hexc("#FFFFFF"))
I.paint(cov(sd_rrect(I.x,I.y,75,36,3.5,26,2),1.0),hexc("#FFFFFF"))
u=I.x-57; v=I.y-(22+ (I.x-39)*(-8/36)); I.paint(cov(np.maximum(np.abs(v)-6,np.maximum(36-(I.x)+3,(I.x)-78)),1.0),hexc("#FFFFFF"))
I.save("ui_icon_music")
I=Img(96,96); c=48
outer=sd_rrect(I.x,I.y,c,c,17,30,7); inner=sd_rrect(I.x,I.y,c,c+1,11,21,3)
I.paint(cov(np.maximum(outer,-inner),1.0),hexc("#FFFFFF"))
I.paint(cov(sd_circle(I.x,I.y,c,c+25.5,2.6),1.0),hexc("#FFFFFF"))
for s in (-1,1):
    for k,off in enumerate((25,34)):
        xx=c+s*off; zig=np.abs(((I.y-c)/7)%2-1)*5-2.5
        d=np.maximum(np.abs(I.x-xx-zig*s)-2.6,np.abs(I.y-c)-(16-k*4)); I.paint(cov(d,1.0),hexc("#FFFFFF"))
I.save("ui_icon_vibrate")
I=Img(96,96); c=48; r=np.hypot(I.x-c,I.y-c); a=np.arctan2(I.y-c,I.x-c)
d=np.maximum(np.abs(r-26)-6,-(np.where(a>-0.2,1.0,-1.0))*np.minimum(np.abs(a+0.2),np.abs(a-1.2))*26)
ring=np.maximum(np.abs(r-26)-6,np.where((a>-0.6)&(a<0.75),3.0,-3.0))
I.paint(cov(ring,1.0),hexc("#FFFFFF"))
ax,ay=c+26*math.cos(-0.6),c+26*math.sin(-0.6)
tri=[(ax-14,ay-2),(ax+12,ay-4),(ax+2,ay+18)]
def sdtri(p):
    x,y=I.x,I.y; d=np.full(x.shape,1e9,np.float32); inside=np.ones(x.shape,bool)
    for i in range(3):
        (ax_,ay_),(bx,by)=p[i],p[(i+1)%3]; ex,ey=bx-ax_,by-ay_; wx,wy=x-ax_,y-ay_
        t=np.clip((wx*ex+wy*ey)/(ex*ex+ey*ey),0,1); d=np.minimum(d,(wx-ex*t)**2+(wy-ey*t)**2); inside&=(ex*wy-ey*wx)>0
    return np.where(inside,-1,1)*np.sqrt(d)
I.paint(cov(sdtri(tri),1.0),hexc("#FFFFFF")); I.save("ui_icon_restart")
I=Img(120,120); c=60
u=((I.x-c)+(I.y-c))/math.sqrt(2); v=((I.x-c)-(I.y-c))/math.sqrt(2)
bar=np.maximum(np.abs(u)-52,np.abs(v)-7)
I.paint(cov(bar-4,1.0),hexc("#FFFFFF")); I.paint(cov(bar,1.0),hexc("#E5262B")); I.save("ui_off_slash")
I=Img(260,250); star(I,130,132,118,54,"#FFE680","#F5A214",outline=(7,"#B8650A")); 
d2=None; I.save("ui_star")
# --- power-up (booster) buttons + icons ---
rrect_layers("ui_btn_round",170,176,80,[(9,"#FFE27A","#E89B12"),(0,"#9447FF","#5A1CCB")],gloss=(8,0.22),shadow=(8,"#140A30",0.5)).save("ui_btn_round")
rrect_layers("ui_btn_round_locked",170,176,80,[(9,"#D9D3E6","#A8A0BE"),(0,"#8D84A6","#6B6385")],gloss=(8,0.14),shadow=(8,"#140A30",0.5)).save("ui_btn_round_locked")
I=Img(64,64); c=32
I.paint(cov(sd_circle(I.x,I.y,c,c,30)),hexc("#FFFFFF")); I.paint(cov(sd_circle(I.x,I.y,c,c,25)),I.vgrad("#FF5A5F","#D91E2A",7,57)); I.save("ui_badge_count")
I=Img(64,64); c=32
I.paint(cov(sd_circle(I.x,I.y,c,c,30)),hexc("#FFFFFF")); I.paint(cov(sd_circle(I.x,I.y,c,c,25)),I.vgrad("#6BFF55","#1ECC2C",7,57))
plus=np.minimum(sd_rrect(I.x,I.y,c,c,14,4.5,2),sd_rrect(I.x,I.y,c,c,4.5,14,2)); I.paint(cov(plus,1.0),hexc("#FFFFFF")); I.save("ui_badge_plus")
# padlock
I=Img(96,96); c=48
shackle=np.maximum(np.abs(np.hypot(I.x-c,I.y-40)-17)-5.5,I.y-44)
legs=np.minimum(sd_rrect(I.x,I.y,c-17,48,5.5,8,1),sd_rrect(I.x,I.y,c+17,48,5.5,8,1))
body=sd_rrect(I.x,I.y,c,64,27,21,7); hole=np.minimum(sd_circle(I.x,I.y,c,60,5.5),sd_rrect(I.x,I.y,c,68,2.5,8,1))
I.paint(cov(np.minimum(np.minimum(shackle,legs),body),1.0),hexc("#FFFFFF")); I.paint(cov(hole,1.0),hexc("#6B6385")); I.save("ui_icon_lock")
# +1 slot: rack socket (ellipse ring) with a plus above
I=Img(96,96); c=48
ring=np.abs(np.hypot((I.x-c)/34,(I.y-66)/14)-1)*14-4
I.paint(cov(ring,1.0),hexc("#FFFFFF"))
plus=np.minimum(sd_rrect(I.x,I.y,c,30,17,6,2.5),sd_rrect(I.x,I.y,c,30,6,17,2.5)); I.paint(cov(plus,1.0),hexc("#FFFFFF")); I.save("ui_icon_slot")
# undo: upper arc from right to left with an arrowhead pointing down-left at the left end
I=Img(96,96); c=50; r=np.hypot(I.x-c,I.y-56); a=np.arctan2(I.y-56,I.x-c)
arc=np.maximum(np.abs(r-24)-6.5,np.where(a<0,0.0,1.0)*(I.y-56)+np.where(a<0,-1.0,0.0))
arc=np.maximum(np.abs(r-24)-6.5,(I.y-56)-0.0)
arc=np.maximum(arc,(I.x-(c+24))-6.5)
I.paint(cov(arc,1.0),hexc("#FFFFFF"))
tri=[(c-24-16,54),(c-24+16,54),(c-24,76)]
def sdtri2(p):
    x,y=I.x,I.y; d=np.full(x.shape,1e9,np.float32); s=None
    cr=[]
    for i in range(3):
        (ax_,ay_),(bx,by)=p[i],p[(i+1)%3]; ex,ey=bx-ax_,by-ay_; wx,wy=x-ax_,y-ay_
        t=np.clip((wx*ex+wy*ey)/(ex*ex+ey*ey),0,1); d=np.minimum(d,(wx-ex*t)**2+(wy-ey*t)**2); cr.append(ex*wy-ey*wx)
    inside=((cr[0]>0)&(cr[1]>0)&(cr[2]>0))|((cr[0]<0)&(cr[1]<0)&(cr[2]<0))
    return np.where(inside,-1,1)*np.sqrt(d)
I.paint(cov(sdtri2(tri),1.0),hexc("#FFFFFF")); I.save("ui_icon_undo")
# shuffle: two crossing arrows (left -> right), heads on the right
I=Img(96,96)
def seg(x0,y0,x1,y1,w):
    ex,ey=x1-x0,y1-y0; wx,wy=I.x-x0,I.y-y0; t=np.clip((wx*ex+wy*ey)/(ex*ex+ey*ey),0,1)
    return np.hypot(wx-ex*t,wy-ey*t)-w
s1=np.minimum(np.minimum(seg(14,30,34,30,5),seg(34,30,62,66,5)),seg(62,66,72,66,5))
s2=np.minimum(np.minimum(seg(14,66,34,66,5),seg(34,66,62,30,5)),seg(62,30,72,30,5))
I.paint(cov(np.minimum(s1,s2),1.0),hexc("#FFFFFF"))
for yy in (30,66): I.paint(cov(sdtri2([(70,yy-14),(70,yy+14),(88,yy)]),1.0),hexc("#FFFFFF"))
I.save("ui_icon_shuffle")
# power-up sprites are drawn at the base size above, then scaled down to fit the right-side column without covering the figure / rack
_small={"ui_btn_round":0.88,"ui_btn_round_locked":0.88,"ui_icon_slot":0.875,"ui_icon_undo":0.875,"ui_icon_shuffle":0.875,"ui_icon_lock":0.75,"ui_badge_count":0.875,"ui_badge_plus":0.875}
for _n,_k in _small.items():
    _p=os.path.join(OUT,_n+".png"); _im=cv2.imread(_p,cv2.IMREAD_UNCHANGED)
    _im=cv2.resize(_im,(round(_im.shape[1]*_k),round(_im.shape[0]*_k)),interpolation=cv2.INTER_AREA); cv2.imwrite(_p,_im); print(_n,"->",_im.shape[1],_im.shape[0])
# --- feature tutorial icons (white symbol on a coloured disc) + pointing hand ---
def disc(name_col_top,name_col_bot):
    I=Img(140,140); c=70
    I.paint(cov(sd_circle(I.x,I.y,c,c+3,66)),hexc("#20103F"),0.45)
    I.paint(cov(sd_circle(I.x,I.y,c,c,64)),hexc("#FFFFFF"))
    I.paint(cov(sd_circle(I.x,I.y,c,c,58)),I.vgrad(name_col_top,name_col_bot,12,128))
    return I,c
def seg2(I,x0,y0,x1,y1,w):
    ex,ey=x1-x0,y1-y0; wx,wy=I.x-x0,I.y-y0; t=np.clip((wx*ex+wy*ey)/(ex*ex+ey*ey),0,1)
    return np.hypot(wx-ex*t,wy-ey*t)-w
W=hexc("#FFFFFF")
# frozen: snowflake
I,c=disc("#8FE3FF","#2E9BDB")
d=np.full(I.x.shape,1e9,np.float32)
for k in range(6):
    a=k*math.pi/3; ex,ey=c+40*math.cos(a),c+40*math.sin(a); d=np.minimum(d,seg2(I,c,c,ex,ey,4.5))
    for s in (-1,1):
        bx,by=c+26*math.cos(a),c+26*math.sin(a); a2=a+s*0.7; d=np.minimum(d,seg2(I,bx,by,bx+13*math.cos(a2),by+13*math.sin(a2),3.5))
I.paint(cov(d,1.0),W); I.save("ui_feat_frozen")
# chain: two interlocked links
I,c=disc("#B8BCC8","#6B7080")
def link(cx,cy,ang):
    u=(I.x-cx)*math.cos(ang)+(I.y-cy)*math.sin(ang); v=-(I.x-cx)*math.sin(ang)+(I.y-cy)*math.cos(ang)
    return np.abs(sd_rrect(u,v,0,0,24,13,13))-5.5
I.paint(cov(link(c-15,c+10,-0.7),1.0),W); I.paint(cov(link(c+15,c-10,-0.7),1.0),W); I.save("ui_feat_chain")
# link: two spool tops tied with a string
I,c=disc("#FFD9A8","#F08A3C")
I.paint(cov(seg2(I,c-30,c,c+30,c,4),1.0),W)
for xx in (c-30,c+30):
    I.paint(cov(sd_circle(I.x,I.y,xx,c,17),1.0),W); I.paint(cov(sd_circle(I.x,I.y,xx,c,7),1.0),hexc("#F08A3C"))
I.save("ui_feat_link")
# key
I,c=disc("#FFE680","#F0A622")
ring=np.abs(sd_circle(I.x,I.y,c-22,c,17))-6
shaft=seg2(I,c-6,c,c+38,c,6)
teeth=np.minimum(seg2(I,c+22,c,c+22,c+16,5),seg2(I,c+34,c,c+34,c+13,5))
I.paint(cov(np.minimum(np.minimum(ring,shaft),teeth),1.0),W); I.save("ui_feat_key")
# question mark helper
def qmark(I,c,col):
    r=np.hypot(I.x-c,I.y-(c-14)); a=np.arctan2(I.y-(c-14),I.x-c)
    arc=np.maximum(np.abs(r-18)-6.5,np.where((a>-math.pi)&(a<math.pi*0.55),-1.0,1.0)*0+(np.where((a>math.pi*0.55)&(a<math.pi*0.95),6.0,-6.0)))
    arc=np.maximum(np.abs(r-18)-6.5,-np.minimum(-(a-math.pi*0.5)*20,(a-math.pi*0.98)*20)*0+np.where((a>math.pi*0.5)&(a<math.pi),3.0,-3.0))
    stem=seg2(I,c,c+4,c,c+16,6.5); dot=sd_circle(I.x,I.y,c,c+32,7)
    I.paint(cov(np.minimum(np.minimum(arc,stem),dot),1.0),col)
I,c=disc("#C9C9D3","#83838F"); qmark(I,c,W); I.save("ui_feat_hidden")
I,c=disc("#5B4E73","#2A2236"); qmark(I,c,W); I.save("ui_feat_mystery")
# pointing hand (fingertip at top-left, around (26,14)); white with a dark outline
I=Img(150,170)
finger=sd_rrect(I.x,I.y,40,50,15,40,14)
palm=sd_rrect(I.x,I.y,78,112,50,44,26)
thumb=seg2(I,40,110,18,86,14)
k=[sd_rrect(I.x,I.y,72+i*20,72,10,18,9) for i in range(3)]
hand=np.minimum(np.minimum(finger,palm),thumb)
for kk in k: hand=np.minimum(hand,kk)
I.paint(cov(hand-6,1.0),hexc("#2A1B4A")); I.paint(cov(hand,1.0),hexc("#FFFFFF"))
I.save("ui_hand")
