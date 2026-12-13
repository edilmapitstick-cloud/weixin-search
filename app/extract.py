from reread import reread
from scan import scan,cv2
import csv,sys,re
from pathlib import Path
from difflib import SequenceMatcher
def norm(x):
    return re.sub(r'[^a-z0-9一-龥]','',x.lower())
def safe(x):
    return "'"+x if x.lstrip().startswith(('=','+','-','@')) else x
def run(folder):
    folder=Path(folder)
    with (folder/'index.csv').open(encoding='utf-8-sig') as f: rows=list(csv.DictReader(f))
    with (folder/'文章卡片.csv').open('w',encoding='utf-8-sig',newline='') as f:
        out=csv.writer(f)
        out.writerow(['关键词','页面顺序','标题（控件）','公众号（OCR）','发布时间原文（OCR）','阅读量标记（OCR）','摘要片段（OCR）','底部原文（OCR）','核对提示','截图','账号初读','底部复读','标题相似度'])
        for r in rows:
            im=cv2.imdecode(__import__('numpy').fromfile(str(folder/r['file']),dtype='uint8'),1)
            if r.get("thumb","True")=="True": im[int(float(r["base"]))+4:,:round(im.shape[1]*.19)]=im[-3,-3]
            lines=scan(im)
            cut=float(r['base'])+4
            title=''.join(s for y,s,c in lines if y<=cut)
            score=SequenceMatcher(None,norm(title),norm(r['title'])).ratio()
            body=[]; prev=-100
            for y,s,c in lines:
                if y<=cut:continue
                if abs(y-prev)<10: body[-1]+=' '+s
                else:body.append(s)
                prev=y
            meta=body[-1] if body else ''
            meta=re.sub(r'\s*最近读过\s*$','',meta).strip()
            badge=re.search(r'阅读\s*([\d.]+\s*[万千亿]?[+＋]?)\s*$',meta)
            reads=badge.group(1).replace(' ','') if badge else ''
            footer=meta[:badge.start()].rstrip() if badge else meta
            m=re.search(r'(刚刚|(?:今天|昨天|前天)(?:\s*\d+:\d+)?|\d+\s*(?:秒|分钟|小时|天|个月|年)前|(?:\d{4}年)?\d{1,2}月\d{1,2}日|\d{4}[-./]\d{1,2}[-./]\d{1,2})\s*$',footer)
            name=meta[:m.start()].strip() if m else ''
            time=m.group(0).strip() if m else ''
            abstract=''.join(body[:-1]) if m else ''
            note='核对底部' if not m or not name else '机器识别'
            first=name
            parts=reread(im,r.get("thumb","True")=="True")
            other=" | ".join(x[0] for x in parts)
            if len(parts)>1 and time and parts[1][0].strip()==time and parts[1][1]>=.92:
                if name!=parts[0][0] or parts[0][1]<.95:
                    note='复核账号'
                    if parts[0][1]>=.92:name=parts[0][0]
            else:note='复核底部'
            if reads:note+=' / 阅读量为页面标记'
            if score<.65:first=other=''
            if score<.65: name=time=abstract=meta=reads='';note='标题不匹配，未合并'
            print(r['rank'],round(score,2),reads,note)
            out.writerow(list(map(safe,[r['keyword'],r['rank'],r['title'],name,time,reads,abstract,meta,note,r['file'],first,other,str(round(score,3))])))
if __name__=='__main__':run(sys.argv[1])


