from pathlib import Path
import subprocess,sys,time,os,msvcrt,csv
root=Path(__file__).resolve().parent
os.chdir(root)
os.environ['PYTHONUTF8']='1'
mode=sys.argv[1]
signal=root/'STOP.flag'
def words(p):
    if not p.is_file():return []
    return list(dict.fromkeys(x.strip() for x in p.read_text(encoding='utf-8-sig').splitlines() if x.strip()))
if mode=='stop':
    signal.touch()
    print('已请求安全停止。等待当前采集或识别收尾。')
    sys.exit(0)
mutex=open('queue.lock','a+b')
try:msvcrt.locking(mutex.fileno(),msvcrt.LK_NBLCK,1)
except OSError:sys.exit('已有任务在执行。')
if signal.exists():signal.rename(root/('stopped_'+str(time.time_ns())+'.txt'))
batchfile=root/'current.txt'
if mode=='resume':
    if not batchfile.exists():sys.exit('没有可继续的批次。')
    folder=(root/batchfile.read_text().strip()).resolve()
    if folder.parent!=root or not folder.name.startswith('batch_') or not folder.is_dir():sys.exit('无效的批次路径。')
    mode=(folder/'mode.txt').read_text().strip()
else:
    folder=root/time.strftime('batch_%Y%m%d_%H%M%S')
    folder.mkdir()
    (folder/'mode.txt').write_text(mode)
    (folder/'input.txt').write_text('\n'.join(words(root/'关键词.txt')),encoding='utf-8')
    batchfile.write_text(folder.name)
print('输出目录',folder,flush=True)
todo=[w for w in words(folder/'input.txt') if w not in words(folder/'done.txt')]
if not words(folder/'input.txt'):sys.exit('请填写关键词。')
if mode=='cards':
    import cv2,numpy,shapely,pyclipper,yaml,six,onnxruntime,rapidocr_onnxruntime
if todo:
    (folder/'关键词.txt').write_text('\n'.join(todo),encoding='utf-8-sig')
    subprocess.run(['cmd.exe','/d','/c','buildrun.cmd'],check=True)
    args=['--articles'] if mode=='cards' else []
    rc=subprocess.run([str(root/'Collector.exe'),*args],cwd=folder).returncode
    if rc and not signal.exists():sys.exit('采集已中断。请检查微信是否在搜一搜首页或文章结果页，并清空搜索框，之后可继续本批。')
if mode=='cards' and not signal.exists():
    from extract import run
    for name in words(folder/'pending.txt'):
        d=(folder/name).resolve()
        if d.parent!=folder or not d.name.startswith('cards_') or not (d/'index.csv').is_file():continue
        if signal.exists():break
        if (d/'ocr.ok').exists():continue
        if not list(d.glob('*.png')):continue
        print('正在识别',name,flush=True)
        run(d)
        (d/'ocr.ok').touch()
    from combine import merge
    merge(folder)
    from join import match
    match(folder,root/'详情汇总.csv')
left=[w for w in words(folder/'input.txt') if w not in words(folder/'done.txt')]
print('批次已暂停，使用继续上批.cmd。' if signal.exists() or left else '本批完成。')
