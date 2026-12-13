using System;
using System.Threading;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
partial class Survey{
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetParent(IntPtr child,IntPtr parent);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
 [DllImport("user32.dll")]static extern bool AreDpiAwarenessContextsEqual(IntPtr c,IntPtr d);
 [DllImport("user32.dll")]static extern int MapWindowPoints(IntPtr a,IntPtr b,ref Point p,uint n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateWindowEx(int ex,string cls,string name,uint style,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr module,IntPtr param);
 [DllImport("user32.dll")]static extern IntPtr GetWindowDpiAwarenessContext(IntPtr h); static IntPtr stage,web;
 static Point offset;
 static System.Diagnostics.Process guard;
 static void Guard(string[] args){
    var owner=System.Diagnostics.Process.GetProcessById(int.Parse(args[1]));
    if(owner.MainModule.FileName!=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName)return;
    web=(IntPtr)long.Parse(args[2]);root=(IntPtr)long.Parse(args[3]);
    offset=new Point(int.Parse(args[4]),int.Parse(args[5]));
    if(GetAncestor(web,1)!=root)return;
    int wp,rp;GetWindowThreadProcessId(web,out wp);GetWindowThreadProcessId(root,out rp);
    SetThreadDpiAwarenessContext(GetWindowDpiAwarenessContext(web));
    stage=CreateWindowEx(0x08000080,"STATIC","Search render",0x86000000,SystemInformation.VirtualScreen.Left-5000,10,int.Parse(args[6]),int.Parse(args[7]),IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
    if(stage==IntPtr.Zero)return;
    ShowWindowAsync(stage,8);
    Console.WriteLine(stage.ToInt64());Console.Out.Flush();
    var timer=new System.Windows.Forms.Timer();timer.Interval=150;
    timer.Tick+=(sender,ev)=>{
       if(!owner.HasExited)return;
       int w,r;GetWindowThreadProcessId(web,out w);GetWindowThreadProcessId(root,out r);
       if(w==wp&&r==rp&&GetAncestor(web,1)==stage){
          SetParent(web,root);
          if(GetAncestor(web,1)==stage)return;
          if(GetAncestor(web,1)==root)SetWindowPos(web,IntPtr.Zero,offset.X,offset.Y,0,0,0x15);
       }
       timer.Stop();Application.ExitThread();
    };
    timer.Start();Application.Run();
 }
 static void Mount(IntPtr t){
 if(!Stable()||GetAncestor(t,1)!=root||Front()||changed)throw new Exception("不是预期的搜索窗口");
 Box b;GetWindowRect(t,out b);offset=new Point();MapWindowPoints(t,root,ref offset,1);
 var dpi=GetWindowDpiAwarenessContext(t);
 if(stage==IntPtr.Zero){
    var me=System.Diagnostics.Process.GetCurrentProcess();
    var start=new System.Diagnostics.ProcessStartInfo(me.MainModule.FileName,String.Format("--guard {0} {1} {2} {3} {4} {5} {6}",me.Id,t,root,offset.X,offset.Y,b.r-b.l,b.b-b.t));
    start.UseShellExecute=false;start.CreateNoWindow=true;start.RedirectStandardOutput=true;
    guard=System.Diagnostics.Process.Start(start);
    var hello=guard.StandardOutput.ReadLineAsync();
    long number; if(!hello.Wait(5000)||!long.TryParse(hello.Result,out number))throw new Exception("后台保护进程启动失败");
    stage=(IntPtr)number;
    if(stage==IntPtr.Zero||!AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(stage),dpi))throw new Exception("绘制环境不匹配");
    Thread.Sleep(150);
 }
 if(guard.HasExited)throw new Exception("保护进程已退出");
 web=t;
 if(!Stable()||changed||GetAncestor(t,1)!=root)throw new Exception("窗口有变");
 SetParent(t,stage);
 
 if(GetAncestor(t,1)!=stage)throw new Exception("未能建立后台绘制窗口");
 SetWindowPos(t,IntPtr.Zero,0,0,b.r-b.l,b.b-b.t,0x54);
 Thread.Sleep(900);
 }
 static void Unmount(){
 if(web!=IntPtr.Zero&&stage!=IntPtr.Zero&&GetAncestor(web,1)==stage){
 for(int i=0;i<3&&GetAncestor(web,1)==stage;i++){SetParent(web,root);Thread.Sleep(100);}
 if(GetAncestor(web,1)==root)SetWindowPos(web,IntPtr.Zero,offset.X,offset.Y,0,0,0x15);
 Console.WriteLine("搜一搜已归位 = "+(GetAncestor(web,1)==root));
 }
 }
}
