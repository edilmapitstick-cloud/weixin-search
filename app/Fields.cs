using System;
using System.Linq;
using System.Windows.Automation;
using System.Threading;
using System.Runtime.InteropServices;
using System.IO;
partial class Survey{
 static string[] Titles(AutomationElement[] ns){return ns.Where(e=>e.Current.ClassName=="article__title-text").Select(e=>e.Current.Name).ToArray();}
 static AutomationElement[] Jump(IntPtr v,IntPtr t,int code){
 Send(v,t,256,code,1);Send(v,t,257,code,1);Thread.Sleep(code==35?2300:850);return Nodes(v);
 }
}