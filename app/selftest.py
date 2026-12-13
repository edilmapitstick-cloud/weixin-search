"""Offline smoke test. No WeChat access or interaction with existing batches."""
from pathlib import Path
import os,sys,csv,subprocess,tempfile
from PIL import Image,ImageFont,ImageDraw
from scan import scan
import numpy as np
import combine,extract,report,join,watch

def check(ok,message):
    if not ok:raise RuntimeError(message)

def main():
    base=Path(__file__).resolve().parent
    subprocess.run([str(base/'Collector.exe'),'--selftest'],check=True)
    subprocess.run([sys.executable,str(base/'menu.py'),'--check'],check=True)
    fonts=Path(os.environ['WINDIR'])/'Fonts'
    fontfile=next((fonts/f for f in ('msyh.ttc','msyh.ttf','simhei.ttf','simsun.ttc') if (fonts/f).exists()),None)
    check(fontfile,'请先安装 Windows 简体中文字体。')
    title='春天的旅行计划'
    image=Image.new('RGB',(640,190),'white')
    d=ImageDraw.Draw(image)
    d.text((18,10),title,fill='black',font=ImageFont.truetype(str(fontfile),33))
    d.text((18,138),'旅行日记   3天前',fill='black',font=ImageFont.truetype(str(fontfile),21))
    check(any(title in s.replace(' ','') for _,s,_ in scan(np.array(image))),'中文 OCR 未识别出测试标题')
    print('中文 OCR 通过')
    with tempfile.TemporaryDirectory() as tmp:
        report.root=Path(tmp)
        (report.root/'template.html').write_bytes((base/'template.html').read_bytes())
        batch=report.root/'batch_demo'
        card=batch/'cards_20000101_120000'
        card.mkdir(parents=True)
        image.save(card/'1.png')
        with (card/'index.csv').open('w',encoding='utf-8-sig',newline='') as f:
            w=csv.writer(f)
            w.writerow(['keyword','rank','title','file','top','base','thumb'])
            w.writerow(['旅行',1,title,'1.png',10,56,'False'])
        extract.run(card)
        combine.merge(batch)
        report.render(batch)
        html=(batch/'选题台.html').read_text(encoding='utf8')
        check(title in html and 'iVBOR' in html and '/*DATA*/' not in html,'选题台校验失败')
    print('PASS  本地卡片、CSV 和选题台测试完成，未连接微信。')
if __name__=='__main__':main()
