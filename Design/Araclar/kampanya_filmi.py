"""Yesil fonlu kampanya rozeti videosunu oyunun filmine cevirir (ustte resim, altta saydamlik).
python3 kampanya_filmi.py kaynak.mp4 cikti.mp4"""
import cv2,numpy as np,subprocess,sys
c=cv2.VideoCapture(sys.argv[1]);F=[]
while len(F)<112:
    ok,f=c.read()
    if not ok:break
    F.append(f)
h,w=F[0].shape[:2]
def ex(f): f=f.astype(np.float32); return f[...,1]-np.maximum(f[...,0],f[...,2])
bgx=np.median(ex(F[0])[:, :120]); m=ex(F[0])<bgx*.5; ys,xs=np.where(cv2.morphologyEx(m.astype(np.uint8),cv2.MORPH_OPEN,np.ones((9,9)))); 
x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1; D=(x1-x0+y1-y0)/2; cx,cy=(x0+x1)/2,(y0+y1)/2; print('halka',x0,x1,y0,y1,D)
# Parlama kutusu: sandigin duran on yuzu temiz kareden alinir
u=h/270; ox=(w-h)//2; fix=np.zeros((h,w),np.float32)
cv2.fillPoly(fix,[np.array([(44,149),(212,149),(214,175),(216,236),(130,236),(40,232),(38,205)],np.float32).__mul__(u).__add__([ox,0]).astype(np.int32)],1); fix=cv2.GaussianBlur(fix,(0,0),4)[...,None]
clean=F[98].astype(np.float32)
for i in range(66,97): k=min(1,(i-65)/3,(97-i)/3); F[i]=(F[i]*(1-fix*k)+clean*fix*k).astype(np.uint8)
N=100; X=8 # son kareler ilk kareye erir
S=400; side=D/.90; M=np.float32([[S/side,0,S/2-cx*S/side],[0,S/side,S/2-cy*S/side]])
yy,xx=np.mgrid[0:S,0:S]; R=np.hypot(xx-S/2+.5,yy-S/2+.5); r=D/2*S/side
e=subprocess.Popen(['ffmpeg','-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',f'{S}x{S*2}','-r','24','-i','-','-c:v','libx264','-crf','18','-preset','slow','-pix_fmt','yuv420p','-movflags','+faststart',sys.argv[2]],stdin=subprocess.PIPE)
for i in range(X,N+X):
    f=F[i].astype(np.float32)
    if i>=N: k=(i-N+1)/(X+1); f=f*(1-k)+F[i-N].astype(np.float32)*k
    f=cv2.warpAffine(f,M,(S,S),flags=cv2.INTER_AREA,borderMode=cv2.BORDER_REPLICATE)
    bg=np.median(f[:12,:40].reshape(-1,3),0); a=1-np.clip(ex(f)/(bg[1]-max(bg[0],bg[2])),0,1)
    a=np.clip((a-.12)/.80,0,1); a[R<r-5]=1; a[R>r+26]=0
    rgb=f.copy(); edge=R>r-6; g=np.maximum(rgb[...,0],rgb[...,2]); rgb[...,1]=np.where(edge,np.minimum(rgb[...,1],g*.86),rgb[...,1])
    p=(rgb*a[...,None]).clip(0,255); o=np.concatenate([p[...,::-1],np.repeat(a[...,None]*255,3,2)]).round().astype(np.uint8); e.stdin.write(o.tobytes())
e.stdin.close();e.wait(); print('boyut',162*508/512/(D/side))
