"""Read already loaded articles from the current card batch, on demand."""
import csv, msvcrt, subprocess, sys, time
from tempfile import TemporaryDirectory
from pathlib import Path
from details import root, load, clean, summarize
from join import match

def changes(rows, allowed, seen):
    result = {}
    for row in rows:
        url = row['精简链接']
        if row['标题'] in allowed and row['公众号'].strip() and clean(url):
            result[url] = row
    for url, row in result.items():
        signature = {k:v for k,v in row.items() if k != '采集时间'}
        if signature != seen.get(url):
            seen[url] = signature
            yield row

def poll(allowed, seen):
    with TemporaryDirectory(dir=root) as tmp:
        folder = Path(tmp)
        (folder/'详情标题.txt').write_text('\n'.join(sorted(allowed)), encoding='utf-8-sig')
        subprocess.run([str(root/'Collector.exe'),'--detail'],cwd=folder,
                       stdout=subprocess.DEVNULL, timeout=30, check=True)
        rows = [r for p in folder.glob('详情_*.csv') for r in load(p)]
        updated = list(changes(rows, allowed, seen))
        if updated:
            name = time.strftime('详情_%Y%m%d_%H%M%S_')+str(time.time_ns())+'.csv'
            with (folder/name).open('w',encoding='utf-8-sig',newline='') as f:
                w = csv.DictWriter(f, list(updated[0]))
                w.writeheader()
                w.writerows(updated)
            (folder/name).rename(root/name)
        return len(updated)

def main():
    lock = open('queue.lock','a+b')
    try: msvcrt.locking(lock.fileno(),msvcrt.LK_NBLCK,1)
    except OSError: sys.exit('请先结束采集或其他详情任务。')
    current = root/'current.txt'
    if not current.exists(): sys.exit('请先采集卡片。')
    batch = (root/current.read_text().strip()).resolve()
    source = batch/'文章汇总.csv'
    if batch.parent != root or not batch.name.startswith('batch_') or not source.is_file():
        sys.exit('当前批次没有文章汇总，请先完成卡片采集。')
    allowed = {r['标题（控件）'].strip() for r in load(source)}
    allowed = {s for s in allowed if s and len(s.splitlines()) == 1}
    if not allowed: sys.exit('没有可用标题。')
    stop = root/'STOP.flag'
    stop.unlink(missing_ok=True)
    subprocess.run(['cmd.exe','/d','/c','buildrun.cmd'], check=True)
    print(batch.name, len(allowed),'个标题。只读取已加载文章。运行安全停止.cmd 可结束。')
    seen = {}
    pending = True
    once = '--once' in sys.argv
    while not stop.exists():
        try:
            count = poll(allowed, seen)
        except subprocess.TimeoutExpired:
            sys.exit('读取超时，已停止。')
        if count:
            print('新增或更新',count,'篇，本次已读取',len(seen),'篇')
            pending = True
        elif not seen and pending: print('暂未匹配到已加载文章。')
        if pending:
            try:
                summarize()
                match(batch,root/'详情汇总.csv')
                pending = False
            except PermissionError:
                print('请关闭占用汇总表的程序，原始记录已保留。')
        if once: break
        for _ in range(20):
            if stop.exists(): break
            time.sleep(.25)
    print('监听结束。')
if __name__ == '__main__':
    try: main()
    except KeyboardInterrupt: print('已停止。')
