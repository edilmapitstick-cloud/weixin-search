from pathlib import Path
from collections import defaultdict
from details import load,clean
import csv,re,sys
from datetime import datetime

def key(t,a):
    return (re.sub(r'\s+','',t),re.sub(r'\s+','',a))
def match(folder,summary):
    source=folder/'文章汇总.csv'
    if not source.is_file() or not summary.is_file():return
    index=defaultdict(dict)
    for d in load(summary):
        if d['公众号'] and d['标题'] and clean(d['精简链接']):
            index[key(d['标题'],d['公众号'])][d['精简链接']]=d
    rows=load(source)
    if not rows:return
    count=0
    for r in rows:
        p=Path(r['截图']).parent.name
        r['卡片批次时间']=datetime.strptime(p,'cards_%Y%m%d_%H%M%S').isoformat(' ') if re.fullmatch('cards_[0-9]{8}_[0-9]{6}',p) else ''
        opts=index.get(key(r['标题（控件）'],r['公众号（OCR）']),{})
        r['复核账号']=''
        r['复核时间']=''
        if not opts:
            parts=r.get('底部复读','').split(' | ')
            if len(parts)==2:
                a,t=map(str.strip,parts)
                original=r['公众号（OCR）'].strip()
                if (original and a.startswith(original) and a[len(original):].isdigit()
                    and re.fullmatch(r'[0-9]{1,3}(?:分钟|小时|天|周|个月|年)前',t)
                    and key(a+t,'')==key(r.get('底部原文（OCR）',''),'')):
                    opts=index.get(key(r['标题（控件）'],a),{})
                    if len(opts)==1:
                        r['复核账号'],r['复核时间']=a,t
        r['匹配状态']='标题和复读公众号匹配' if r['复核账号'] else '标题和公众号匹配' if len(opts)==1 else '多个候选，请复核' if opts else '尚无匹配'
        d=next(iter(opts.values())) if len(opts)==1 else {}
        count+=int(bool(d))
        for k in ['采集时间','公众号','页面地区','署名候选','页面发布时间','原创标记','阅读','赞','分享','推荐','听过','正文可读文本字符数','精简链接']:r['详情_'+k]=d.get(k,'')
    with (folder/'文章与详情.csv').open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]))
        w.writeheader()
        w.writerows(rows)
    print('文章与详情',len(rows),'匹配',count)
if __name__=='__main__':match(Path(sys.argv[1]),Path('详情汇总.csv'))
