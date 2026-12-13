import base64,json,re,msvcrt
from details import root,load,clean,summarize
from join import match

def render(batch):
    summary=root/'详情汇总.csv'
    match(batch,summary)
    source=batch/'文章与详情.csv' if summary.exists() else batch/'文章汇总.csv'
    rows=load(source)
    if not rows: raise SystemExit('没有卡片')
    for r in rows:
        f=(batch/r['截图']).resolve()
        r['img']=base64.b64encode(f.read_bytes()).decode() if f.is_relative_to(batch.resolve()) and f.is_file() and f.suffix.lower()=='.png' else ''
        url=r.get('详情_精简链接','')
        r['url']=url if clean(url) else ''
    tips={}
    norm=lambda s:re.sub(r'\s+','',s).lower()
    seeds={norm(r['关键词']):r['关键词'] for r in rows}
    for path in sorted(root.glob('batch_*/*.csv')):
        with path.open(encoding='utf-8-sig') as f:
            if '联想词' not in f.readline():continue
        for r in load(path):
            k=seeds.get(norm(r['种子词']))
            if k and r.get('搜索范围')=='文章' and norm(k)!=norm(r['联想词']):
                if k not in tips or r['采集时间']>tips[k][0]:tips[k]=[r['采集时间'],[]]
                if r['采集时间']==tips[k][0] and r['联想词'] not in tips[k][1]:tips[k][1].append(r['联想词'])
    data=json.dumps([rows,tips],ensure_ascii=False).replace('<',r'\u003c')
    page=(root/'template.html').read_text(encoding='utf8').replace('/*DATA*/',data)
    (batch/'选题台.html').write_text(page,encoding='utf8')
    print(batch.name,'卡片',len(rows),'已有地址',sum(bool(r['url']) for r in rows),'有阅读标记',sum(bool(r['阅读量标记（OCR）']) for r in rows))
if __name__=='__main__':
    lock=open('queue.lock','a+b')
    try:msvcrt.locking(lock.fileno(),msvcrt.LK_NBLCK,1)
    except OSError:raise SystemExit('请先安全停止采集及监听。')
    batches=[p for p in sorted(root.glob('batch_*')) if (p/'文章汇总.csv').exists() and p.resolve().parent==root]
    if not batches:raise SystemExit('请先采集卡片。')
    summarize()
    render(batches[-1])

