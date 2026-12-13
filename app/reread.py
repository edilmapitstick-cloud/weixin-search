import numpy as np,cv2
from scan import engine
def reread(img,thumb=True):
    h,w=img.shape[:2]
    roi=img[h-round(w*.078):h-round(w*.034),round(w*(.19 if thumb else .026)):round(.965*w)]
    g=cv2.cvtColor(roi,cv2.COLOR_BGR2GRAY)
    bg=np.median(g)
    active=np.flatnonzero((abs(g.astype(float)-bg)>48).any(axis=0))
    groups=np.split(active,np.where(np.diff(active)>=round(w*.015))[0]+1)
    if not len(active):return []
    out=[]
    for group in groups:
        if len(group)<4:continue
        part=g[:,max(0,group[0]-3):group[-1]+4]
        if bg<128:part=255-part
        part=cv2.resize(part,None,fx=2,fy=2,interpolation=cv2.INTER_CUBIC)
        txt,score=engine(part,use_det=False,use_cls=False)[0][0]
        out.append((txt,round(score,3)))
    return out
