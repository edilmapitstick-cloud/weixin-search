from pathlib import Path
import csv
def merge(batch):
    rows={}
    for folder in sorted(batch.glob('cards_*')):
        p=folder/'文章卡片.csv'
        if not p.exists():continue
        with p.open(encoding='utf-8-sig') as f:
            group=list(csv.DictReader(f))
        if not group:continue
        for r in group:
            r['截图']=folder.name+'/'+r['截图']
        key=group[0]['关键词']
        if len(group)>=len(rows.get(key,[])):rows[key]=group
    records=[item for group in rows.values() for item in group]
    if not records:return
    for filename,selected in [('文章汇总.csv',records),('需要复核.csv',[r for r in records if '复核' in r['核对提示'] or '未合并' in r['核对提示']])]:
        with (batch/filename).open('w',encoding='utf-8-sig',newline='') as f:
            wr=csv.DictWriter(f,fieldnames=list(records[0]))
            wr.writeheader()
            wr.writerows(selected)
        print(filename,len(selected))
