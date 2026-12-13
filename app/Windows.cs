using System;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using System.Collections.Generic;
partial class Survey {
 public delegate bool CB(IntPtr h,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumWindows(CB c,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, CB c,IntPtr l);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
 [DllImport("user32.dll")] static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")] static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Box b);
 struct Box {public int l,t,r,b;}
 static HashSet<int> ids=new HashSet<int>();
 static bool Look(IntPtr h,IntPtr parent){
 int id;GetWindowThreadProcessId(h,out id);
 if(!ids.Contains(id))return true;
 var s=new StringBuilder(256);GetClassName(h,s,256);
 if(parent==IntPtr.Zero&&s.ToString()=="Chrome_WidgetWin_0")frames.Add(h);
 Box b;GetWindowRect(h,out b);
 {if(s.ToString()=="Chrome_WidgetWin_0"&&parent!=IntPtr.Zero)hosts.Add(h);
 if(s.ToString()=="Chrome_RenderWidgetHostHWND")Inspect(h,b.r-b.l,b.b-b.t); if(parent==IntPtr.Zero)EnumChildWindows(h,Look,h);}
 return true;}
 static void Main(string[] args){
 if(args.Length==1&&args[0]=="--selftest"){
  if(Shape(false,false,true,true,true)=="结构匹配"||Shape(true,true,false,false,true)=="结构匹配"||Shape(true,false,true,true,true)!="结构匹配"||PublicUrl("https://example.invalid/s/0123456789")!=""||PublicUrl("https://mp.weixin.qq.com/s/0123456789?extra=1")!="https://mp.weixin.qq.com/s/0123456789"){Environment.ExitCode=2;return;}
  Console.WriteLine("Collector self-test OK");return;
 }
 if(args.Length==8&&args[0]=="--guard"){Guard(args);return;}SetProcessDPIAware();var f=GetForegroundWindow();var c=GetClipboardSequenceNumber();
 foreach(var n in new[]{"Weixin","WeChatAppEx"})foreach(var p in Process.GetProcessesByName(n)) ids.Add(p.Id);
 bool own;
 using(var mutex=new System.Threading.Mutex(true,@"Local\WeixinCardCollectorV2",out own)){
 if(!own){Console.WriteLine("已有采集器运行");Environment.ExitCode=1;return;}
 EnumWindows(Look,IntPtr.Zero);if(args.Length==1&&args[0]=="--check-detached"){Diagnose();return;}if(args.Length==1&&args[0]=="--detail"){Extract();return;}Run();}
}




}
