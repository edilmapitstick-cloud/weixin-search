using System;
using System.Linq;
using System.Threading;
using System.IO;
using System.Text;
using System.Windows.Automation;
using System.Collections.Generic;
partial class Survey{
 static List<IntPtr> frames=new List<IntPtr>();
 static string ClassOf(IntPtr h){var b=new StringBuilder(128);GetClassName(h,b,128);return b.ToString();}
 static int OwnerOf(IntPtr h){int p;GetWindowThreadProcessId(h,out p);return p;}
 static bool Has(IntPtr h,string cls){
 return AutomationElement.FromHandle(h).FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ClassNameProperty,cls))!=null;
 }
 static string Shape(bool attached,bool direct,bool hostType,bool hostParent,bool unique){
 if(!attached)return "页面挂在其他窗口下，不能移动共享容器";
 if(direct)return "网页直接属于顶层窗口，没有 V6 所需的中间子窗口";
 if(!hostType||!hostParent)return "中间窗口类型或父子关系不符合 V6";
 if(!unique)return "中间窗口包含多个网页";
 return "结构匹配";
 }
 class Route{
 public IntPtr shell,host,view;
 public int sp,hp,vp;
 public int[] field;
 public bool Same(){
 return OwnerOf(shell)==sp&&OwnerOf(host)==hp&&OwnerOf(view)==vp&&
 GetAncestor(view,1)==host&&shell!=host&&host!=view
 &&ClassOf(shell)=="Chrome_WidgetWin_0"
 &&ClassOf(host)=="Chrome_WidgetWin_0"&&ClassOf(view)=="Chrome_RenderWidgetHostHWND";

 }
 }
 static Route Identify(){
 var candidates=frames.Where(h=>IsWindowVisible(h)&&Has(h,"DiscoverDetachWindowTitleBar")&&Has(h,"search")).ToArray();
 if(candidates.Length!=1)throw new Exception("需要一个独立搜一搜窗口。");
 var shell=candidates[0];
 var fields=Nodes(shell).Where(e=>e.Current.ControlType==ControlType.Edit&&e.Current.ClassName!="OmniboxViewViews"&&e.Current.HelpText.Contains("搜")).ToArray();
 if(fields.Length!=1)throw new Exception("搜索框无法唯一识别。");
 var field=fields[0].GetRuntimeId();
 var matches=views.Distinct().Where(h=>field.Contains(unchecked((int)h.ToInt64()))&&Has(h,"search")&&Nodes(h).Any(z=>z.GetRuntimeId().SequenceEqual(field))).ToArray();
 if(matches.Length!=1)throw new Exception("无法把独立搜索框与网页唯一对应。");
 var v=matches[0];var t=GetAncestor(v,1);
 var reason=Shape(GetAncestor(v,2)==shell,t==shell,hosts.Contains(t),GetAncestor(t,1)==shell,views.Distinct().Count(h=>GetAncestor(h,1)==t)==1);
 Console.WriteLine("独立搜一搜，最小化="+IsIconic(shell)+"，"+reason);
 if(reason!="结构匹配")return null;
 var r=new Route{shell=shell,host=t,view=v,sp=OwnerOf(shell),hp=OwnerOf(t),vp=OwnerOf(v),field=field};
 if(!r.Same()||!ids.Contains(r.hp)||!ids.Contains(r.vp))throw new Exception("窗口身份变化。");
 return r;
 }
 static Route CheckTwice(){
 var a=Identify();if(a==null)return null;
 Thread.Sleep(450);var b=Identify();
 if(b==null||!a.Same()||a.shell!=b.shell||a.host!=b.host||a.view!=b.view||!a.field.SequenceEqual(b.field))throw new Exception("前后两次窗口结构不一致。");
 return a;
 }
 static void Diagnose(){
 try{if(CheckTwice()!=null)Console.WriteLine("结构初检通过，未移动窗口，未测试输入。");}
 catch(Exception e){Console.WriteLine("检查停止。"+e.Message);Environment.ExitCode=1;}
 }
}
