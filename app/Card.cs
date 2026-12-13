using System;
using System.Drawing;
using System.Linq;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading;
using System.IO;
partial class Survey{
 [DllImport("user32.dll",SetLastError=true)]static extern bool PrintWindow(IntPtr h,IntPtr dc,uint f);
 static bool stopAfter; static void Cards(IntPtr v,IntPtr t,AutomationElement[] ns){
 if(!Stable()||!Valid(v,t))throw new Exception("网页不可用");
 var key=((ValuePattern)ns.Single(e=>e.Current.ControlType==ControlType.Edit).GetCurrentPattern(ValuePattern.Pattern)).Current.Value;
 var folder="cards_"+DateTime.Now.ToString("yyyyMMdd_HHmmss");Directory.CreateDirectory(folder);
 File.AppendAllText("pending.txt",folder+Environment.NewLine);var seen=new HashSet<int>();
 using(var wr=new StreamWriter(folder+"/index.csv",false,new System.Text.UTF8Encoding(true))){
 wr.AutoFlush=true;wr.WriteLine("keyword,rank,title,file,top,base,thumb");
 try{
 int total=Titles(ns).Length;int stale=0; for(int page=0;page<30;page++){int before=seen.Count;
 Box b;GetWindowRect(t,out b);
 var rows=ns.Where(x=>x.Current.ClassName.Contains("search_list_item")).ToArray();
 if(rows.Length==0||!Valid(v,t)||Front()||changed)throw new Exception("页面已变化");if(StopRequested()){stopAfter=true;break;}
 using(var im=new Bitmap(b.r-b.l,b.b-b.t,System.Drawing.Imaging.PixelFormat.Format24bppRgb)){
 using(var g=Graphics.FromImage(im)){var dc=g.GetHdc();try{if(!PrintWindow(t,dc,2))throw new Exception("未捕获画面");}finally{g.ReleaseHdc(dc);}}
 for(int i=0;i<Math.Min(total,rows.Length);i++){
 var r=rows[i].Current.BoundingRectangle;var y=(int)r.Top-b.t;var x=(int)r.Left-b.l;
 
 if(y<140||x<0||r.Width<150||r.Height<65||x+r.Width>im.Width+1||y+r.Height>im.Height+1||seen.Contains(i))continue;
 var title=rows[i].FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ClassNameProperty,"article__title-text"));if(title==null)continue;
 var tr=title.Current.BoundingRectangle;
 using(var crop=im.Clone(new Rectangle(x,y,Math.Min(im.Width-x,(int)r.Width),Math.Min(im.Height-y,(int)r.Height)),im.PixelFormat)){
 var colors=new HashSet<int>();for(int xx=5;xx<crop.Width;xx+=7)for(int yy=5;yy<crop.Height;yy+=5)colors.Add(crop.GetPixel(xx,yy).ToArgb());if(colors.Count<8)continue;string file=(i+1)+".png";crop.Save(folder+"/"+file,System.Drawing.Imaging.ImageFormat.Png);seen.Add(i);
 wr.WriteLine("{0},{1},{2},{3},{4},{5},{6}",Csv(key),i+1,Csv(title.Current.Name),file,tr.Top-r.Top,tr.Bottom-r.Top,rows[i].Current.ClassName.Contains("article-thumb"));
 }}}
 stale=before==seen.Count?stale+1:0;if(seen.Count>=total)break;if(stale>=2){stopAfter=true;break;}
 
 int xy=((b.l+220)&65535)|((b.t+420)<<16);Send(v,t,512,0,220+(420<<16));Thread.Sleep(80);Send(v,t,522,-360<<16,xy);Thread.Sleep(720);ns=Nodes(v); if(page==0&&ns.First(q=>q.Current.ClassName.Contains("search_list_item")).Current.BoundingRectangle.Y-b.t>200){Console.WriteLine("fallback");for(int k=0;k<7;k++){Send(v,t,256,40,1);Send(v,t,257,40,1);Thread.Sleep(40);}Thread.Sleep(580);ns=Nodes(v);}
 }if(seen.Count<total)stopAfter=true;}finally{Console.WriteLine("完整卡片 "+seen.Count);if(!changed)Jump(v,t,36);}
 }}
}

