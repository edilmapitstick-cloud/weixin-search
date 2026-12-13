using System;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Collections.Generic;
partial class Survey {
 static List<IntPtr> views=new List<IntPtr>();
 static void Inspect(IntPtr h,int width,int height){views.Add(h);}
 static AutomationElement[] Nodes(IntPtr h){return AutomationElement.FromHandle(h).FindAll(TreeScope.Descendants,Condition.TrueCondition).Cast<AutomationElement>().ToArray();}
 static AutomationElement BoxFor(AutomationElement[] nodes){
 if(!nodes.Any(x=>x.Current.ClassName=="search"))return null;
 if(!nodes.Any(x=>x.Current.Name=="搜一搜")&&!ResultPage(nodes))return null;
 return nodes.SingleOrDefault(x=>x.Current.ControlType==ControlType.Edit && x.Current.HelpText.Contains("搜"));
 }
 static volatile bool changed=false;
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool PostMessage(IntPtr h,int m,int w,int l); [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr v); [DllImport("user32.dll")] static extern bool SetProcessDPIAware(); [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr v,ref System.Drawing.Point p);  static bool Front(){
    int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
    return ids.Contains(pid)||(stage!=IntPtr.Zero&&GetForegroundWindow()==stage);
 }
 static void Send(IntPtr v,IntPtr t,int msg,int key,int data){
    if(changed||!Stable()||Front()||!Valid(v,t)||!PostMessage(t,msg,key,data))throw new Exception("微信窗口状态变化，停止操作");
 }
 static void FocusSearch(IntPtr v,IntPtr t,AutomationElement box){
    Send(v,t,6,1,0);Thread.Sleep(120);
    Send(v,t,7,0,0);Thread.Sleep(200);
    for(int i=0;i<12;i++){
       if(changed||Front()||!Stable())throw new Exception("焦点状态变化");
       if(box.Current.HasKeyboardFocus)return;
       Send(v,t,256,9,0xf0001);Send(v,t,257,9,unchecked((int)0xc00f0001));Thread.Sleep(120);
    }
    throw new Exception("未定位到搜索输入框");
 }
 static bool ResultPage(AutomationElement[] n){
 return n.Any(e=>e.Current.ClassName.Contains("search_head-logo"))&&n.Any(e=>e.Current.ClassName=="article__title-text")&&n.Any(e=>e.Current.ControlType==ControlType.Edit&&e.Current.HelpText.Contains("文章"));
 }
 static void ClearOurQuery(IntPtr v,IntPtr t,string key){
 var ns=Nodes(v);if(!ResultPage(ns))throw new Exception("文章结果页变化");
 var box=BoxFor(ns);var val=(ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern);
 if(val.Current.Value!=key)throw new Exception("查询词已变化");
 FocusSearch(v,t,box);
 Send(v,t,256,35,1);Send(v,t,257,35,1);Thread.Sleep(200);
 for(int i=key.Length;i>0;i--){
 if(!box.Current.HasKeyboardFocus||val.Current.Value!=key.Substring(0,i))throw new Exception("搜索框内容变化，停止清空");
 Send(v,t,256,8,1);Send(v,t,257,8,1);Thread.Sleep(140);
 }
 if(val.Current.Value!="")throw new Exception("搜索词未清空");
 Thread.Sleep(500);
 }
 static string Csv(string s){
    if(System.Text.RegularExpressions.Regex.IsMatch(s,@"^\s*[=+@-]"))s="'"+s;
    return "\""+s.Replace("\"","\"\"")+"\"";
 }
  static void Article(IntPtr v,IntPtr t,string key,System.IO.StreamWriter output){
   var ns=Nodes(v);
   var box=BoxFor(ns);
   if(box==null||((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).Current.Value!="")throw new Exception("搜一搜首页未就绪");
   var previous=Titles(ns);
   if(!ResultPage(ns)&&!ns.Any(e=>e.Current.Name=="文章"&&e.Current.ClassName.EndsWith("selected")))throw new Exception("请在搜一搜首页选择文章分类后再收进托盘");
   var vp=(ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern);
   if(vp.Current.Value!="")throw new Exception("搜索框非空");
   FocusSearch(v,t,box);
   foreach(char k in key){if(!box.Current.HasKeyboardFocus)throw new Exception("搜索框失焦");Send(v,t,258,k,1);Thread.Sleep(70);}
   Thread.Sleep(500);
   if(vp.Current.Value!=key)throw new Exception("输入中断");
   if(!box.Current.HasKeyboardFocus||vp.Current.Value!=key)throw new Exception("搜索框已失焦");Send(v,t,256,13,0x1c0001);Send(v,t,257,13,unchecked((int)0xc01c0001));
   Thread.Sleep(2200);
   for(int i=0;i<8;i++){
     ns=Nodes(v);
     if(ResultPage(ns)&&!previous.SequenceEqual(Titles(ns)))break;
     Thread.Sleep(450);
   }
   var titles=ns.Where(e=>e.Current.ClassName=="article__title-text").Select(e=>e.Current.Name).ToArray();
   if(!ResultPage(ns)||titles.SequenceEqual(previous)||titles.Length==0||((ValuePattern)ns.Single(e=>e.Current.ControlType==ControlType.Edit).GetCurrentPattern(ValuePattern.Pattern)).Current.Value!=key)throw new Exception("未验证文章结果，请检查微信");
   try{if(!tray)Mount(t);Cards(v,t,Nodes(v));}finally{if(!tray)Unmount();}Thread.Sleep(500);ns=Nodes(v);for(int i=0;i<titles.Length;i++)output.WriteLine("{0},{1},{2},{3}",DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),Csv(key),i+1,Csv(titles[i]));
   output.Flush(); Console.WriteLine("{0} | {1} 篇",key,titles.Length);
   ClearOurQuery(v,t,key);
 }
 static bool StopRequested(){return System.IO.File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"STOP.flag"));} static void Run(){
    try{
    var args=Environment.GetCommandLineArgs().Skip(1).ToArray();
    bool article=args.FirstOrDefault()=="--articles";if(article)args=args.Skip(1).ToArray(); var words=args.Length>0?args:System.IO.File.ReadAllLines("关键词.txt");
    if(frames.Any(h=>IsWindowVisible(h)&&Has(h,"DiscoverDetachWindowTitleBar")&&Has(h,"search")))throw new Exception("检测到独立搜一搜，旧版自动采集仅用于内嵌搜一搜。");
    var matches=views.Where(h=>Has(h,"search")&&BoxFor(Nodes(h))!=null).ToArray();
    if(matches.Length!=1||Front())throw new Exception("请打开唯一的搜一搜首页或文章结果页，清空搜索框后最小化或收进托盘。");
    Microsoft.Win32.SystemEvents.SessionSwitch+=(s,e)=>{if(e.Reason==Microsoft.Win32.SessionSwitchReason.SessionLock)changed=true;};Console.CancelKeyPress+=(s,e)=>{e.Cancel=true;changed=true;}; var v=matches[0];var t=Resolve(v);if(!mini&&!tray)throw new Exception("需要最小化");var watch=new Thread(()=>{while(true){if((Front()||!Stable())&&!changed){changed=true;Console.WriteLine("检测到前台或窗口状态变化，已停止输入。");}Thread.Sleep(3);}});watch.IsBackground=true;watch.Start();
    Prepare(v,t);
    var path=(article?"文章_":"下拉词_")+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".csv";
    using(var output=new System.IO.StreamWriter(path,false,new System.Text.UTF8Encoding(true))){
    output.WriteLine(article?"时间,搜索词,页面顺序,文章标题":"采集时间,种子词,顺序,联想词,耗时毫秒,搜索范围");
    foreach(var keyword in words.Select(s=>s.Trim()).Where(s=>s.Length>0).Distinct()){
      if(changed||StopRequested())throw new Exception("停止采集");if(keyword.Length>40||keyword.Any(ch=>char.IsControl(ch)||char.IsSurrogate(ch)))throw new Exception("请使用40字以内的普通关键词");
      if(article){Article(v,t,keyword,output);if(changed)throw new Exception("窗口状态变化，停止");if(!stopAfter)System.IO.File.AppendAllText("done.txt",keyword+Environment.NewLine);if(stopAfter)break;continue;} var box=BoxFor(Nodes(v));if(box==null)throw new Exception("未找到搜索框");
      var vp=(ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern);
      if(vp.Current.Value!=""||vp.Current.IsReadOnly)throw new Exception("请清空搜索框");
      var scope=ResultPage(Nodes(v))?"文章":Nodes(v).Where(x=>x.Current.ClassName.EndsWith("selected")).Select(x=>x.Current.Name).FirstOrDefault()??"未知";
      var f=GetForegroundWindow();var c=GetClipboardSequenceNumber();
      var sw=Stopwatch.StartNew();
      FocusSearch(v,t,box);
      if(vp.Current.Value!=""||BoxFor(Nodes(v))==null)throw new Exception("搜索框变化");
      foreach(char k in keyword){if(!box.Current.HasKeyboardFocus)throw new Exception("搜索框失焦");Send(v,t,258,k,1);Thread.Sleep(65);}
      Thread.Sleep(480);
      string[] rows=new string[0];
      for(int i=0;i<16;i++){
        if(changed||vp.Current.Value!=keyword)throw new Exception("输入中断，请检查微信");
        var ns=Nodes(v);
        var next=ns.Where(e=>e.Current.ControlType==ControlType.Button&&e.Current.ClassName.Contains("line__item")).Select(e=>e.Current.Name.Trim()).Where(s=>s.Length>0).ToArray();
        if(next.Any(s=>s.IndexOf(keyword,StringComparison.OrdinalIgnoreCase)>=0)&&rows.SequenceEqual(next))break;
        rows=next; Thread.Sleep(240);
        if(i==15)rows=new string[0];
      }
      var elapsed=sw.ElapsedMilliseconds;
      Console.WriteLine("{0} | {1} 条 | {2} ms | 前台起止一致 {3} | 剪贴板一致 {4}",keyword,rows.Length,elapsed,f==GetForegroundWindow(),c==GetClipboardSequenceNumber());
      for(int i=0;i<rows.Length;i++){
         Console.WriteLine(rows[i]);output.WriteLine("{0},{1},{2},{3},{4},{5}",DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),Csv(keyword),i+1,Csv(rows[i]),elapsed,Csv(scope));
      }
      output.Flush();
      if(vp.Current.Value!=keyword||BoxFor(Nodes(v))==null)throw new Exception("页面变化");
      for(int j=keyword.Length;j>0;j--){
        if(!box.Current.HasKeyboardFocus||vp.Current.Value!=keyword.Substring(0,j))throw new Exception("停止清空，搜索框内容已变化");
        Send(v,t,256,8,1);Send(v,t,257,8,1);Thread.Sleep(110);
      }
      if(vp.Current.Value!="")throw new Exception("未清空");Thread.Sleep(350);
      if(rows.Length==0)throw new Exception("未验证到稳定的联想列表，请检查页面");
      System.IO.File.AppendAllText("done.txt",keyword+Environment.NewLine);Thread.Sleep(1200);
    }}
    Console.WriteLine("已保存 "+path);
    }catch(Exception e){Console.WriteLine(e.Message);Environment.ExitCode=1;}finally{Unmount();Finish();}
 }
}
