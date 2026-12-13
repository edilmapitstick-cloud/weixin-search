"""Interactive launcher. No WeChat interaction until a task is chosen."""
import os,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parent
os.chdir(root)
jobs={'2':['collect_batch.py','tips'],'3':['collect_batch.py','cards'],
      '4':['collect_batch.py','resume'],'5':['collect_batch.py','stop'],
      '6':['report.py'],'8':['selftest.py'],'a':['details.py'],'b':['watch.py']}
def main():
    if sys.argv[1:]==['--check']:
        print('Launcher OK')
        return
    while True:
        print("""
微信搜一搜  |  托盘采集
先在微信主窗口打开内嵌搜一搜，选好范围，清空输入框，收进托盘。
采集时请暂停使用电脑微信。需要中止时另开本菜单选 5。

  1  编辑关键词          2  采集下拉词
  3  采集文章卡片        4  继续上批
  5  安全停止            6  生成选题台
  7  打开结果目录        8  离线自检
  9  编辑详情标题        A  读取已打开文章
  B  监听上批文章        0  退出
""")
        choice=input('请选择 > ').strip().lower()
        if choice=='0':return
        if choice in ('1','9'):
            os.startfile(str(root/('关键词.txt' if choice=='1' else '详情标题.txt')))
        elif choice=='7':os.startfile(str(root))
        elif choice in jobs:
            if choice in ('2','3','4'):
                if input('确认微信已准备好并允许执行本批搜索？输入 Y 继续 > ').strip().lower()!='y':continue
            rc=subprocess.run([sys.executable,'-u',*jobs[choice]]).returncode
            if rc:print('操作未完成，请核对上方提示。')
        else:print('无效选项。')
if __name__=='__main__':main()
