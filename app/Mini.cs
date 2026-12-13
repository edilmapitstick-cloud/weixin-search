using System;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Linq;
using System.Collections.Generic;
partial class Survey {
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,int flags);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
 static IntPtr root, opened;
 static bool mini,tray;
 static bool Stable(){return root!=IntPtr.Zero&&IsWindowVisible(root)!=tray&&IsIconic(root)==mini;}

 static List<IntPtr> hosts=new List<IntPtr>();
 static bool Valid(IntPtr v,IntPtr t){
    return GetParent(v)==t && (GetAncestor(t,2)==root||(stage!=IntPtr.Zero&&GetAncestor(t,2)==stage)) && Stable() && IsWindowVisible(v);
 }
 static IntPtr Resolve(IntPtr v){
    var r=BoxFor(Nodes(v)).Current.BoundingRectangle;
    var candidates=hosts.Where(h=>{
        Box a;
        return GetWindowRect(h,out a)&&a.l<=r.Left&&a.r>=r.Right&&a.t<=r.Top&&a.b>=r.Bottom
          &&(IsIconic(GetAncestor(h,2))||h==GetParent(v)||!IsWindowVisible(v));
    }).ToArray();
    if(candidates.Length!=1)throw new Exception("无法唯一识别搜一搜子窗口，请重新打开搜一搜再试");
    var t=candidates[0];
    root=GetAncestor(t,2);
    mini=IsIconic(root);tray=!IsWindowVisible(root);
    if(root==IntPtr.Zero||root==t||Front())throw new Exception("请保持微信在后台");
    return t;
 }
 static void Prepare(IntPtr v,IntPtr t){
    Console.WriteLine("微信主窗口最小化 = "+mini);
    if(tray){
       Console.WriteLine("托盘模式");
       opened=t;Mount(t);
       for(int i=0;i<12&&!Valid(v,t);i++)Thread.Sleep(100);
    }
    if(!IsWindowVisible(t)&&GetAncestor(t,2)==root&&IsIconic(root)==mini&&!Front()){
       // SW_SHOWNA only for the embedded web view. Never show the top-level window.
       opened=t;
       ShowWindowAsync(t,8);
       Thread.Sleep(550);
       for(int i=0;i<12&&!Valid(v,t);i++)Thread.Sleep(100);
    }
    if(!Valid(v,t)||BoxFor(Nodes(v))==null||changed)throw new Exception("搜一搜未就绪，已停止");
 }
 static void Finish(){
    if(opened!=IntPtr.Zero&&GetAncestor(opened,2)==root&&IsIconic(root)==mini&&!Front()){
       ShowWindowAsync(opened,0);Thread.Sleep(250);
    }
    if(root!=IntPtr.Zero)Console.WriteLine("结束时主窗口可见标记 = "+IsWindowVisible(root));if(root!=IntPtr.Zero)Console.WriteLine("结束时最小化 = {0}，检测到微信前置或最小化状态变化 = {1}",IsIconic(root),changed);
 }
}
