using System;
using System.Linq;
using System.Windows.Automation;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
partial class Survey{
 [DllImport("oleacc.dll")]static extern int AccessibleObjectFromWindow(IntPtr h,uint id,ref Guid g,[MarshalAs(UnmanagedType.Interface)]out Accessibility.IAccessible a);
 static string PublicUrl(string raw){
 Uri u;
 if(!Uri.TryCreate(raw,UriKind.Absolute,out u)||u.Scheme!="https"||u.Host!="mp.weixin.qq.com")return "";
 if(Regex.IsMatch(u.AbsolutePath,@"^/s/[A-Za-z0-9_-]{10,60}$"))return "https://mp.weixin.qq.com"+u.AbsolutePath;
 if(u.AbsolutePath!="/s")return "";
 var fields=new List<string>();
 foreach(string k in new[]{"__biz","mid","idx","sn"}){
 var arr=u.Query.TrimStart('?').Split('&').Where(z=>z.StartsWith(k+"=",StringComparison.Ordinal)).ToArray();
 if(arr.Length!=1)return "";
 var value=Uri.UnescapeDataString(arr[0].Substring(k.Length+1));
 if(!Regex.IsMatch(value,k=="__biz"?@"^[A-Za-z0-9+/=_-]{4,100}$":k=="sn"?@"^[a-fA-F0-9]{16,64}$":@"^[0-9]{1,24}$"))return "";
 fields.Add(k+"="+Uri.EscapeDataString(value));
 }
 return "https://mp.weixin.qq.com/s?"+string.Join("&",fields);
 }
 static void Extract(){
 int count=0;
 var names=new HashSet<string>(File.ReadAllLines("详情标题.txt").Select(z=>z.Trim()).Where(z=>z!=""));
 if(names.Count==0){Console.WriteLine("请先在详情标题.txt填写文章完整标题");return;}
 var lines=new List<string>();
 foreach(var h in views.Distinct()){
 try{
 var g=typeof(Accessibility.IAccessible).GUID;Accessibility.IAccessible a;
 if(AccessibleObjectFromWindow(h,0xfffffffc,ref g,out a)!=0||a==null)continue;
 var title=(a.get_accName(0)??"").Trim();
 if(!names.Contains(title))continue;
 var link=PublicUrl(a.get_accValue(0)??"");if(link=="")continue;
 var n=Nodes(h);
 if(!n.Any(e=>e.Current.AutomationId=="activity-name"&&e.Current.Name.Trim()==title))continue;
 Func<string,string> field=id=>n.Where(e=>e.Current.AutomationId==id).Select(e=>e.Current.Name).FirstOrDefault()??"";
 Func<string,string> metric=cl=>n.Where(e=>e.Current.ClassName.Split(' ').Contains(cl)).Select(e=>e.Current.Name).FirstOrDefault()??"";
 var meta=n.TakeWhile(e=>e.Current.AutomationId!="js_content").Select(e=>e.Current.Name.Trim()).Where(s=>s.Length>0).ToList();
 var date=meta.FirstOrDefault(s=>Regex.IsMatch(s,@"^\d{4}年\d{1,2}月\d{1,2}日"))??"";
 var by=meta.IndexOf("原创");
 var author=by>=0&&by+1<meta.Count&&meta[by+1]!=field("js_name")&&meta[by+1]!=date?meta[by+1]:"";
 var body=n.FirstOrDefault(e=>e.Current.AutomationId=="js_content");
 var size=body==null?"":body.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text)).Cast<AutomationElement>().Sum(e=>e.Current.Name.Length).ToString();
 if(PublicUrl(a.get_accValue(0)??"")!=link)continue;
 var values=new[]{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),title,field("js_name"),author,date,by>=0?"原创":"",field("js_ip_wording_wrp"),field("js_read_area3"),metric("sns_praise_btn"),metric("sns_share_btn"),metric("sns_love_btn"),field("js_ting_heard"),size,link};
 if(!lines.Any(l=>l.Contains(link))){lines.Add(string.Join(",",values.Select(Csv)));count++;Console.WriteLine("已匹配 "+title);}
 }catch(Exception){Console.WriteLine("一个页面尚未就绪");}}
 if(count>0){lines.Insert(0,"采集时间,标题,公众号,署名候选,页面发布时间,原创标记,页面地区,阅读,赞,分享,推荐,听过,正文可读文本字符数,精简链接");File.WriteAllLines("详情_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".csv",lines,new System.Text.UTF8Encoding(true));}
 else Console.WriteLine("未匹配到已载入的文章，请检查标题和详情页。");
 }
}
