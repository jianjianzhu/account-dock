using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;

partial class Lite {
 static readonly Dictionary<string,string> domains=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
  {"github.com","GitHub"},{"gitlab.com","GitLab"},{"youtube.com","YouTube"},{"openai.com","ChatGPT"},{"chatgpt.com","ChatGPT"},{"anthropic.com","Claude"},{"claude.ai","Claude"},{"perplexity.ai","Perplexity"},{"vercel.com","Vercel"},{"cursor.com","Cursor"},{"cursor.sh","Cursor"},{"discord.com","Discord"},{"discordapp.com","Discord"},{"notion.so","Notion"},{"notion.com","Notion"},{"canva.com","Canva"},{"figma.com","Figma"},{"dropbox.com","Dropbox"},{"facebookmail.com","Facebook"},{"facebook.com","Facebook"},{"instagram.com","Instagram"},{"x.com","X"},{"twitter.com","X"},{"reddit.com","Reddit"},{"tiktok.com","TikTok"},{"netflix.com","Netflix"},{"amazon.com","Amazon"},{"ebay.com","eBay"},{"aliexpress.com","AliExpress"},{"spotify.com","Spotify"},{"linkedin.com","LinkedIn"},{"slack.com","Slack"},{"zoom.us","Zoom"},{"adobe.com","Adobe"},{"pinterest.com","Pinterest"},{"paypal.com","PayPal"},{"steampowered.com","Steam"},{"microsoft.com","Microsoft"}
 };
 static string[] Catalog(){return domains.Values.Concat(new[]{"Google Play","Google Drive","Google Cloud","Gemini"}).Distinct().OrderBy(x=>x).ToArray();}
 static string Canon(string n){
  n=n.Trim();
  if(n.Equals("OpenAI",StringComparison.OrdinalIgnoreCase))return "ChatGPT";
  if(n.Equals("Anthropic",StringComparison.OrdinalIgnoreCase))return "Claude";
  if(n.Equals("Twitter",StringComparison.OrdinalIgnoreCase))return "X";
  if(domains.ContainsKey(n))return domains[n];
  return Catalog().FirstOrDefault(x=>x.Equals(n,StringComparison.OrdinalIgnoreCase))??n;
 }
 static string Evidence(XElement s){
  return string.Join(" / ",new[]{Flag(s,"manual")?"手动确认":null,Flag(s,"google")?"Google 关联记录":null,Flag(s,"mail")?"邮件线索":null}.Where(x=>x!=null));
 }
 static string[] Recognize(string input){
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string line in input.Split('\n')){
   string n=Canon(line.Trim(' ','\r','\t','•','·','-'));
   if(Catalog().Contains(n))names.Add(n);
  }
  return names.OrderBy(n=>n).ToArray();
 }
 static string Summary(XElement a){
  return string.Join(" · ",a.Elements("site").Select(s=>V(s,"name")+(Flag(s,"manual")?" ✓":Flag(s,"google")?" (关联)":" (疑似)")));
 }
 static void Mark(XElement a,string name,string key){
  name=Canon(name);
  if(name.Length==0||name.Length>60||name.Any(char.IsControl)||name.Contains("@"))throw new Exception("请填写 1–60 字的网站名，不要输入邮箱。");
  var s=a.Elements("site").FirstOrDefault(x=>V(x,"name").Equals(name,StringComparison.OrdinalIgnoreCase));
  if(s==null){
   if(a.Elements("site").Count()>=150)throw new Exception("每个账号最多记录 150 个网站。");
   s=new XElement("site",new XAttribute("name",name));a.Add(s);
  }
  s.SetAttributeValue(key,true);
 }
 static string Decode(string s){
  return Regex.Replace(Regex.Replace(s,@"(?<=\?=)\s+(?==\?)",""),@"=\?([^? ]{1,32})\?([bBqQ])\?([^?]+)\?=",m=>{
   try{
    string v=m.Groups[3].Value;
    byte[] b=m.Groups[2].Value.ToUpperInvariant()=="B"?Convert.FromBase64String(v):Encoding.GetEncoding(28591).GetBytes(Regex.Replace(v.Replace('_',' '),"=([0-9a-fA-F]{2})",h=>((char)Convert.ToByte(h.Groups[1].Value,16)).ToString()));
    return Encoding.GetEncoding(m.Groups[1].Value).GetString(b);
   }catch{return "";}
  });
 }
 static string Detect(string from,string subject,string recipient,string email){
  if(from==""||subject==""||email=="")return null;
  if(!Regex.IsMatch(recipient,@"(?<![a-zA-Z0-9_.+@-])"+Regex.Escape(email)+@"(?![a-zA-Z0-9_.+@-])",RegexOptions.IgnoreCase))return null;
  string host;
  try{host=new MailAddress(from).Host.ToLowerInvariant();}catch{return null;}
  string title=Decode(subject);
  if(Regex.IsMatch(title,@"^\s*(re:|fw:|fwd:|转发|回复)",RegexOptions.IgnoreCase))return null;
  if(!Regex.IsMatch(title,@"\b(welcome to|welcome aboard|confirm your (email|account)|verify (your )?(email|account)|activate your account|complete (your )?(sign.?up|registration)|thanks for (joining|signing up))\b|欢迎(使用|加入|注册)|确认(您的|你的)?(邮箱|电子邮件)|验证(您的|你的)?(邮箱|电子邮件)|激活(您的|你的)?(账户|账号)|注册成功",RegexOptions.IgnoreCase))return null;
  if(host=="google.com"||host.EndsWith(".google.com",StringComparison.Ordinal)){
   return new[]{"YouTube","Google Play","Google Drive","Google Cloud","Gemini"}.FirstOrDefault(x=>title.IndexOf(x,StringComparison.OrdinalIgnoreCase)>=0);
  }
  foreach(var pair in domains)if(host==pair.Key||host.EndsWith("."+pair.Key,StringComparison.Ordinal))return pair.Value;
  return null;
 }
 static string[] Scan(string[] paths,string email,System.Threading.CancellationToken cancel){
  var found=new HashSet<string>();
  foreach(string path in paths){
   bool mbox=path.EndsWith(".mbox",StringComparison.OrdinalIgnoreCase);
   if(!mbox&&!path.EndsWith(".eml",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("仅支持 .eml 和 .mbox 文件。");
   using(var r=new StreamReader(path,Encoding.UTF8,true,65536)){
    var h=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    bool headers=true;string key="",line;int size=0;
    while((line=r.ReadLine())!=null){
     cancel.ThrowIfCancellationRequested();
     if(mbox&&line.StartsWith("From ",StringComparison.Ordinal)){h.Clear();key="";headers=true;size=0;continue;}
     if(!headers)continue;
     if(line==""){
      Func<string,string> get=k=>h.ContainsKey(k)?h[k]:"";
      string rcpt=get("Delivered-To");if(rcpt=="")rcpt=get("To");
      string site=Detect(get("From"),get("Subject"),rcpt,email);
      if(site!=null)found.Add(site);
      if(!mbox)break;
      headers=false;continue;
     }
     size+=line.Length+1;if(size>131072){headers=false;continue;}
     if(char.IsWhiteSpace(line[0])){if(key!="")h[key]+=" "+line.Trim();continue;}
     int i=line.IndexOf(':');key=i>0?line.Substring(0,i):"";
     if(!Regex.IsMatch(key,"^(From|Subject|To|Delivered-To)$",RegexOptions.IgnoreCase)||h.ContainsKey(key)){key="";continue;}
     h[key]=line.Substring(i+1).Trim();
    }
   }
  }
  return found.OrderBy(n=>n).ToArray();
 }
 static void ExportSites(XElement[] accounts){
  using(var f=new SaveFileDialog{Filter="CSV 表格|*.csv",FileName="账号关联网站.csv"}){
   if(f.ShowDialog()!=DialogResult.OK)return;
   Func<string,string> quote=t=>"\""+(Regex.IsMatch(t,@"^\s*[=+@-]|^[\r\n\t]")?"'":"")+t.Replace("\"","\"\"")+"\"";
   var lines=new List<string>{"账号,邮箱,分组,网站,依据"};
   foreach(var a in accounts)foreach(var s in a.Elements("site"))
    lines.Add(string.Join(",",new[]{V(a,"name"),V(a,"email"),V(a,"group"),V(s,"name"),Evidence(s)}.Select(quote)));
   if(lines.Count==1)throw new Exception("当前筛选范围内没有关联记录。");
   string tmp=f.FileName+"."+Guid.NewGuid().ToString("N");File.WriteAllLines(tmp,lines,new UTF8Encoding(true));
   if(File.Exists(f.FileName))File.Replace(tmp,f.FileName,f.FileName+"."+Guid.NewGuid().ToString("N")+".bak");else File.Move(tmp,f.FileName);
  }
 }
 XElement[] visibleAccounts=new XElement[0];
 static string SiteAddress(string label){
  string site=Canon(label);
  switch(site){
   case "GitHub":return "https://github.com/login";
   case "Google Play":return urls[1];
   case "Gemini":return urls[2];
   case "Google Drive":return urls[3];
   case "Google Cloud":return urls[5];
   case "ChatGPT":return "https://chatgpt.com/";
   case "Claude":return "https://claude.ai/";
   case "Facebook":return "https://www.facebook.com/";
   case "Steam":return "https://store.steampowered.com/";
  }
  foreach(var pair in domains)if(pair.Value==site)return "https://"+pair.Key+"/";
  throw new ArgumentException("请从下拉列表中选择支持的网站。自定义名称只能作为本机记录。");
 }
 static void OpenSite(XElement account,string label){
  var cmd=Browser((Guid)account.Attribute("id"),0);
  cmd.Arguments=cmd.Arguments.Replace(urls[0],SiteAddress(label));Process.Start(cmd);
 }
 void Sites(XElement original){
  var a=new XElement(original);
  using(var f=new Form{Text="关联网站 · "+V(a,"name"),Font=Font,ClientSize=new Size(754,570),BackColor=Color.White,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   var cancel=new System.Threading.CancellationTokenSource();
   f.FormClosed+=delegate{cancel.Cancel();};
   Txt(f,V(a,"email")+"   ·   打开网站后请在官网完成登录。保存关联仅记录到本机。",22,12,710,35,10,ink,true);
   Action<string> browse=url=>{
    var cmd=Browser((Guid)a.Attribute("id"),0);cmd.Arguments=cmd.Arguments.Replace(urls[0],url);Process.Start(cmd);
   };
   B(f,"查看 Google 授权",22,57,154,38,false,()=>browse("https://myaccount.google.com/connections"));
   B(f,"Gmail 导出页",186,57,145,38,false,()=>browse("https://takeout.google.com/"));
   var input=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,MaxLength=50000};
   Put(f,input,22,144,464,55);
   Txt(f,"粘贴 Google 关联页文字，识别单独成行的常见应用名。未识别的应用可在下方手动添加。",22,102,710,32,9,muted);
   var grid=new ListView{View=View.Details,FullRowSelect=true,HideSelection=false};
   grid.Columns.Add("网站",260);grid.Columns.Add("依据",416);Put(f,grid,22,273,710,191);
   var hint=Txt(f,"邮件分析仅匹配当前邮箱的发件域名与注册类主题。",22,466,710,32,9,muted);
   Action redraw=()=>{
    grid.Items.Clear();
    foreach(var s in a.Elements("site").OrderBy(x=>V(x,"name")))grid.Items.Add(new ListViewItem(new[]{V(s,"name"),Evidence(s)}){Tag=s});
    hint.Text=grid.Items.Count+" 个网站 · 双击已知网站可直接打开。登录后点「手动添加」和「保存关联」记录到本机。";
   };
   B(f,"识别关联名称",498,144,234,55,false,()=>{
    var copy=new XElement(a);
    var matches=Recognize(input.Text);
    foreach(var n in matches)Mark(copy,n,"google");
    a=copy;redraw();input.Clear();
    hint.Text="识别到 "+matches.Length+" 个应用。请核对结果，Google 关联不一定代表已注册。";
   });
   var name=new ComboBox{AutoCompleteMode=AutoCompleteMode.SuggestAppend,AutoCompleteSource=AutoCompleteSource.ListItems};
   name.Items.AddRange(Catalog());Put(f,name,22,222,170,32);name.Text="GitHub";
   B(f,"打开网站",199,216,115,38,true,()=>OpenSite(a,name.Text));
   grid.SelectedIndexChanged+=delegate{if(grid.SelectedItems.Count==1)name.Text=grid.SelectedItems[0].Text;};
   grid.DoubleClick+=delegate{if(grid.SelectedItems.Count==1)try{OpenSite(a,grid.SelectedItems[0].Text);}catch(Exception ex){MessageBox.Show(f,ex.Message);}};
   B(f,"手动添加",322,216,102,38,false,()=>{Mark(a,name.Text,"manual");redraw();name.Text="";});
   B(f,"确认选中",432,216,137,38,false,()=>{foreach(ListViewItem i in grid.SelectedItems)((XElement)i.Tag).SetAttributeValue("manual",true);redraw();});
   B(f,"移除选中",580,216,152,38,false,()=>{foreach(ListViewItem i in grid.SelectedItems)((XElement)i.Tag).Remove();redraw();});
   var save=B(f,"保存关联",568,508,164,40,true,()=>{Commit(a);f.Close();RefreshGroups();});
   f.CancelButton=B(f,"取消",436,508,116,40,false,()=>f.Close());
   Button import=null;
   import=B(f,"分析邮件文件",342,57,165,38,true,async ()=>{
    if(V(a,"email")==""){hint.Text="请先在账号编辑页面填写邮箱地址。";return;}
    using(var pick=new OpenFileDialog{Multiselect=true,Filter="解压后的 Gmail 邮件|*.mbox;*.eml"}){
     if(pick.ShowDialog(f)!=DialogResult.OK)return;
     var paths=pick.FileNames;var email=V(a,"email");
     import.Enabled=save.Enabled=false;hint.Text="正在本机分析，可点击取消退出…";
     try{
      var sites=await Task.Run(()=>Scan(paths,email,cancel.Token));
      if(f.IsDisposed)return;
      foreach(var n in sites)Mark(a,n,"mail");redraw();
      hint.Text="匹配 "+sites.Length+" 个网站，未匹配不代表未注册。核对后保存。";
     }catch(Exception e){if(!f.IsDisposed)hint.Text="分析中止："+e.Message;}
     finally{if(!f.IsDisposed)import.Enabled=save.Enabled=true;}
    }
   });
   B(f,"搜索注册邮件",518,57,214,38,false,()=>browse("https://mail.google.com/mail/u/0/#search/"+Uri.EscapeDataString("subject:{\"welcome to\" \"verify your email\" \"confirm your email\" 欢迎注册 欢迎使用 验证邮箱}")));
   redraw();f.BackColor=paper;Style(f);f.ShowDialog(this);
  }
 }
 static void SiteTest(){
  if(SiteAddress("github.com")!="https://github.com/login"||SiteAddress("github")!="https://github.com/login")throw new Exception();
  foreach(var item in Catalog())if(!Uri.TryCreate(SiteAddress(item),UriKind.Absolute,out var uri)||uri.Scheme!="https")throw new Exception();
  try{SiteAddress("github.com.example.invalid");throw new Exception();}catch(ArgumentException){}
  if(Recognize("Google 账号\r\nGitHub\nGitHub\nOpenAI\n个人信息\nfoo@example.org").Length!=2)throw new Exception();
  var a=new XElement("account");Mark(a,"github","google");Mark(a,"GitHub","mail");Mark(a,"GitHub","manual");
  if(a.Elements().Count()!=1||!Summary(a).Contains("✓"))throw new Exception();
  var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".mbox");
  try{
   File.WriteAllText(path,"From a\nFrom: hi@github.com\nTo: test@example.org\nSubject: =?UTF-8?Q?Welcome_to_GitHub?=\n\nSubject: Welcome to YouTube\nFrom b\nFrom: hi@google.com\nDelivered-To: test@example.org\nSubject: Welcome to YouTube\n\nok\n");
   if(Scan(new[]{path},"test@example.org",System.Threading.CancellationToken.None).Length!=2||Scan(new[]{path},"other@example.org",System.Threading.CancellationToken.None).Length!=0)throw new Exception();
   if(Detect("a@fakegithub.com","Welcome to GitHub","a@b.com","a@b.com")!=null)throw new Exception();
  }finally{File.Delete(path);}
 }
}
