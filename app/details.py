from pathlib import Path
import csv,subprocess,os,sys,re,msvcrt
from urllib.parse import urlsplit,parse_qs
root=Path(__file__).resolve().parent
os.chdir(root)
def load(p):
    with p.open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def clean(link):
    u=urlsplit(link)
    return u.scheme=='https' and u.netloc=='mp.weixin.qq.com' and not u.fragment and ((u.path=='/s' and len(u.query.split('&'))==4 and set(parse_qs(u.query))=={'__biz','mid','idx','sn'}) or (re.fullmatch('/s/[a-zA-Z0-9_-]{10,60}',u.path) and not u.query))
def summarize():
    result={}
    for p in sorted(root.glob('详情_*.csv')):
        for r in load(p):
            for k in ('阅读','赞','分享','推荐','听过'):
                if not re.search(r'[0-9]', r[k]): r[k]=''
            if clean(r['精简链接']): result[r['精简链接']]=r
    if not result:return
    with open('详情汇总.csv','w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,list(next(iter(result.values()))))
        w.writeheader()
        w.writerows(result.values())
    print('按精简链接去重后共',len(result),'篇')
if __name__=='__main__':
    lock=open('queue.lock','a+b')
    try:msvcrt.locking(lock.fileno(),msvcrt.LK_NBLCK,1)
    except OSError:sys.exit('请等待后台任务结束后再读取详情。')
    subprocess.run(['cmd.exe','/d','/c','buildrun.cmd'],check=True)
    subprocess.run([str(root/'Collector.exe'),'--detail'],check=True)
    summarize()
    from join import match
    for batch in root.glob('batch_*'):
        if batch.is_dir():match(batch,root/'详情汇总.csv')
