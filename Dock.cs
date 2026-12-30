using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Xml.Linq;
using System.Security.Cryptography;
using System.Text;

partial class Lite:Form {
 static string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Data");
 static string file {get{return Path.Combine(root,"accounts.dat");}}
 XElement data=new XElement("accounts");
 static string[] urls={"https://myaccount.google.com/","https://play.google.com/","https://gemini.google.com/","https://drive.google.com/","https://www.youtube.com/","https://console.cloud.google.com/","https://aistudio.google.com/"};
 static XElement Read(){
  return XElement.Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser)));
 }
 static void Save(XElement x){
  Directory.CreateDirectory(root);
  string tmp=file+Guid.NewGuid().ToString("N");
  File.WriteAllBytes(tmp,ProtectedData.Protect(Encoding.UTF8.GetBytes(x.ToString()),null,DataProtectionScope.CurrentUser));
  if(File.Exists(file))File.Replace(tmp,file,file+".bak");else File.Move(tmp,file);
 }
 static ProcessStartInfo Browser(Guid id,int i){
  var exe=new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.LocalApplicationData}
   .Select(p=>Path.Combine(Environment.GetFolderPath(p),"Google","Chrome","Application","chrome.exe")).FirstOrDefault(File.Exists);
  if(exe==null)throw new Exception("未找到 Chrome");
  string dir=Path.Combine(profiles,id.ToString("N"));
  return new ProcessStartInfo(exe,"--user-data-dir=\""+dir+"\" --no-first-run --no-default-browser-check --new-window "+urls[i]){UseShellExecute=false};
 }
 static void Put(Control f,Control c,int x,int y,int w,int h){
  c.SetBounds(x,y,w,h);f.Controls.Add(c);
 }
 TextBox search=new TextBox();
 Panel area=new Panel{AutoScroll=true};
 ComboBox groups=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
 Label title=new Label(),stats=new Label();
 bool compact=false,busy=false;
 int mode;
 Button[] tabs=new Button[3];
 Color ink=Color.FromArgb(25,41,68),muted=Color.FromArgb(83,103,131),blue=Color.FromArgb(35,90,199);
 string[] names={"全部账号","我的收藏","已归档"};
 static string V(XElement a,string key){return (string)a.Attribute(key)??"";}
 static bool Flag(XElement a,string key){return V(a,key)=="true";}
 Label Txt(Control p,string s,int x,int y,int w,int h,float size,Color color,bool bold=false){
  var l=new Label{Text=s,Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft};
  Put(p,l,x,y,w,h);return l;
 }
 Button B(Control p,string s,int x,int y,int w,int h,bool main,Action act){
  var b=new Button{Text=s,Cursor=Cursors.Hand,BackColor=main?blue:Color.FromArgb(239,244,253),ForeColor=main?Color.White:ink,FlatStyle=FlatStyle.Flat};
  b.FlatAppearance.BorderSize=0;b.Click+=delegate{try{act();}catch(Exception e){MessageBox.Show(p.FindForm(),e.Message,"操作未完成");}};
  Put(p,b,x,y,w,h);return b;
 }
 static string profiles=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GoogleLite","Profiles");
 static void OpenVault(XElement a){
  if(Flag(a,"hidden"))return;
  var app=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Vault","AccountVault.exe");
  Process.Start(new ProcessStartInfo(app,((Guid)a.Attribute("id")).ToString("N")){UseShellExecute=true});
 }
 void Open(XElement a,int n){
  if(Flag(a,"hidden"))return;
  Process.Start(Browser((Guid)a.Attribute("id"),n));
 }
 void Commit(XElement a){
  var next=new XElement(data);
  next.Elements().Where(r=>V(r,"id")==V(a,"id")).Remove();
  if(V(a,"email")!=""&&next.Elements().Any(r=>String.Equals(V(r,"email"),V(a,"email"),StringComparison.OrdinalIgnoreCase)))throw new Exception("此邮箱已存在，请检查全部账号和归档。");
  next.Add(new XElement(a)); Save(next);data=next;
 }
 void Toggle(XElement a,string key){
  var r=new XElement(a);r.SetAttributeValue(key,!Flag(a,key));Commit(r);RefreshGroups();
 }
 void Edit(XElement old){
  bool fresh=old==null;
  var a=fresh?new XElement("account",new XAttribute("id",Guid.NewGuid()),new XAttribute("hidden",false)):new XElement(old);
  using(var f=new Form{Text=fresh?"添加 Google 账号":"编辑本地标签",Font=Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(490,350),MaximizeBox=false,MinimizeBox=false,BackColor=Color.White}){
   string[] keys={"email","name","group","note"};
   var boxes=new TextBox[4];
   for(int i=0;i<4;i++){
    Txt(f,new[]{"邮箱地址","显示名称","分组","备注"}[i],22,21+i*47,85,30,10,ink);
    boxes[i]=new TextBox{Text=V(a,keys[i]),MaxLength=i==0?254:i==3?180:40};
    Put(f,boxes[i],110,23+i*47,350,30);
   }
   Txt(f,fresh?"地址仅作本地标签。请在打开的 Google 页面登录同一邮箱。":"修改标签不会切换 Chrome 中已登录的账号。",22,210,440,55,10,muted);
   f.CancelButton=B(f,"取消",200,285,95,40,false,()=>f.Close());
   f.AcceptButton=B(f,fresh?"保存并打开 Google":"保存",305,285,155,40,true,()=>{
    string mail=boxes[0].Text.Trim();
    if((fresh||mail!="")&&!System.Text.RegularExpressions.Regex.IsMatch(mail,@"^[^@\s<>]+@[^@\s<>]+\.[^@\s<>]+$"))throw new Exception("请填写完整的 Google 邮箱地址。");
    if(!String.Equals(mail,V(a,"email"),StringComparison.OrdinalIgnoreCase)&&File.Exists(Path.Combine(root,((Guid)a.Attribute("id")).ToString("N")+".vault")))throw new Exception("此配置已绑定本地验证器，请另建账号以免混用。");
    if(a.Elements("site").Any()&&!String.Equals(mail,V(a,"email"),StringComparison.OrdinalIgnoreCase))throw new Exception("修改邮箱之前请先移除旧邮箱的网站记录，或另建账号。");
    for(int i=0;i<4;i++)a.SetAttributeValue(keys[i],boxes[i].Text.Trim());
    if(V(a,"name")=="")a.SetAttributeValue("name",mail.Split('@')[0]);
    if(V(a,"name")=="")throw new Exception("请填写显示名称。");
    Commit(a);f.Close();busy=true;search.Clear();groups.SelectedIndex=0;busy=false;
    if(fresh)mode=0;RefreshGroups();if(fresh)ResetFilters();if(fresh)Open(a,0);
   });
   f.BackColor=paper;Style(f);f.ShowDialog(this);
  }
 }
 void RefreshGroups(){
  busy=true;string keep=groups.Text;groups.Items.Clear();groups.Items.Add("全部分组");
  foreach(string g in data.Elements().Select(a=>V(a,"group")).Where(g=>g!="").Distinct().OrderBy(g=>g))groups.Items.Add(g);
  groups.SelectedIndex=Math.Max(0,groups.Items.IndexOf(keep));
  string prev=tags.Text;tags.Items.Clear();tags.Items.Add("全部标签");
  foreach(string t in data.Elements().SelectMany(Tags).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(t=>t))tags.Items.Add(t);
  tags.SelectedIndex=Math.Max(0,tags.Items.IndexOf(prev));busy=false;Render();
 }
 void Render(){
  if(busy)return;
  var all=data.Elements().ToArray();
  for(int i=0;i<3;i++){
   tabs[i].BackColor=i==mode?blue:ink;
   tabs[i].Text="    "+names[i]+"    "+all.Count(a=>Flag(a,"hidden")==(i==2)&&(i!=1||Flag(a,"fav")));
  }
  Dashboard(all);
  var rows=all.Where(a=>Matches(a)&&Flag(a,"hidden")==(mode==2)&&(mode!=1||Flag(a,"fav"))&&(groups.SelectedIndex==0||V(a,"group")==groups.Text)&&((Summary(a)+" "+Plans(a)+" "+StateOf(a)).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0||a.Attributes().Where(t=>t.Name!="id"&&t.Name!="hidden"&&t.Name!="fav").Any(t=>t.Value.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0))).OrderByDescending(a=>Flag(a,"fav")).ThenBy(a=>V(a,"name")).ToArray();
  if(order.SelectedIndex==1)rows=rows.OrderBy(a=>V(a,"name")).ToArray();
  if(order.SelectedIndex==2)rows=rows.OrderBy(Nearest).ToArray();
  if(order.SelectedIndex==3)rows=rows.OrderBy(Score).ToArray();
  visibleAccounts=rows;
  title.Text=names[mode]+"   /   "+rows.Length;
  stats.Text=all.Count(a=>!Flag(a,"hidden"))+" 个在用配置";
  area.SuspendLayout();area.AutoScrollPosition=Point.Empty;
  while(area.Controls.Count>0)area.Controls[0].Dispose();
  if(rows.Length==0){
   Txt(area,all.Length==0?"添加第一个 Google 账号":"这里没有符合条件的邮箱",20,70,620,50,17,ink,true);
   Txt(area,all.Length==0?"点击右上角添加账号，然后在 Chrome 中完成 Google 登录。":"可以切换分类、清空搜索或更换分组。",20,122,650,34,10,muted);
  }
  int k=0;
  foreach(var a in rows){
   var p=new Panel{BackColor=paper};int w=compact?770:378;
   Put(area,p,compact?0:k%2*392,compact?k*134:k/2*226,w,compact?123:215);k++;
   string name=V(a,"name"),mail=V(a,"email"),group=V(a,"group");
   var badge=Txt(p,name.Length==0?"G":System.Globalization.StringInfo.GetNextTextElement(name),14,14,42,42,14,blue,true);
   badge.BackColor=Color.FromArgb(228,238,255);badge.TextAlign=ContentAlignment.MiddleCenter;
   Txt(p,name,66,8,compact?255:236,28,11,ink,true);
   var mailLink=Txt(p,mail==""?"旧版配置 · 可编辑邮箱标签":mail,66,36,compact?150:238,26,9,muted);
   if(mail!=""){if(!compact)B(p,"复制",307,39,54,26,false,()=>{Clipboard.SetText(mail);notice.Text="邮箱已复制";});mailLink.Cursor=Cursors.Hand;mailLink.Click+=delegate{try{Clipboard.SetText(mail);notice.Text="邮箱已复制";}catch{notice.Text="剪贴板正忙，请重试。";}};}
   Txt(p,(group==""?"未分组":group)+"    ·    "+(V(a,"note")==""?"暂无备注":V(a,"note")),compact?330:16,compact?8:62,compact?188:345,27,9,muted);
   var detail=B(p,"详情",compact?693:288,compact?82:80,compact?63:73,32,false,()=>Details(a));
   string plan=Plans(a);
   var statusText=StateOf(a)+" · 安全 "+Score(a)+"/6"+(V(a,"tags")==""?"":" · "+V(a,"tags"));
   var stateLabel=Txt(p,statusText,compact?15:16,compact?82:85,compact?306:268,24,9,mainText,true);
   stateLabel.Tag=StateOf(a);
   var planLabel=Txt(p,plan==""?"暂无订阅":plan,compact?326:16,compact?82:108,compact?360:343,24,9,second);
   planLabel.Tag=a.Elements("plan").Any(Soon)?"due":"";
   string summary=Summary(a);
   var link=B(p,summary==""?"＋ 关联网站":"网站 "+a.Elements("site").Count()+" · "+summary,compact?425:16,compact?42:131,compact?99:202,30,false,()=>Sites(a));
   link.AutoEllipsis=true;link.TextAlign=ContentAlignment.MiddleLeft;
   bool hidden=Flag(a,"hidden");
   if(!hidden)B(p,Flag(a,"fav")?"★":"☆",w-50,compact?3:6,36,30,false,()=>Toggle(a,"fav")).ForeColor=Flag(a,"fav")?Color.DarkOrange:muted;
   int x=compact?532:16,y=compact?39:165;
   B(p,hidden?"恢复":"打开账号",x,y,92,34,true,()=>{if(hidden)Toggle(a,"hidden");else Open(a,0);});
   B(p,"编辑",x+100,y,58,34,false,()=>Edit(a));
   if(!hidden){
    B(p,compact?"2FA / 辅助":"2FA 与辅助邮箱",compact?221:225,compact?42:131,compact?101:136,30,false,()=>OpenVault(a));
    B(p,"归档",x+166,y,58,34,false,()=>Toggle(a,"hidden"));
    var menu=new ContextMenuStrip();p.Disposed+=delegate{menu.Dispose();};
    string[] labels={"Google 账号","Google Play","Gemini","云端硬盘","YouTube","Google Cloud","AI Studio"};
    for(int i=0;i<labels.Length;i++){int n=i;menu.Items.Add(labels[i],null,delegate{try{Open(a,n);}catch(Exception e){MessageBox.Show(e.Message);}});}
    Button more=null;more=B(p,"更多 ▾",compact?330:250,compact?42:y,compact?87:110,32,false,()=>menu.Show(more,0,more.Height));
   }
  }
  foreach(Control card in area.Controls){
   if(card is Panel){Style(card);card.BackColor=paper;
    foreach(Control c in card.Controls){
     if(c is Label&&c.Top==36)c.ForeColor=dark?Color.LightSkyBlue:blue;
     if(c is Label&&c.Width==42){c.BackColor=tint;c.ForeColor=dark?Color.LightSkyBlue:blue;}
     if((string)c.Tag=="正常")c.ForeColor=dark?Color.Aquamarine:Color.SeaGreen;
     if(new[]{"需要验证","异常","停用","due"}.Contains((string)c.Tag))c.ForeColor=dark?Color.Gold:Color.FromArgb(165,68,0);
     if(c.Text=="★")c.ForeColor=Color.DarkOrange;
    }
   }else card.ForeColor=mainText;
  }
  area.ResumeLayout(true);
 }
 Lite(){
  if(File.Exists(file))data=Read();
  else if(File.Exists(legacy)){
   data=XElement.Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(legacy),null,DataProtectionScope.CurrentUser)));
   data=new XElement("accounts",data.Elements("account").Select(a=>new XElement("account",a.Attributes().Where(t=>new[]{"id","email","name","note","group","hidden","fav"}.Contains(t.Name.LocalName)))));
   Save(data);
  }
  Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); Text="Account Dock 2.0 · Google 账号中心";Font=new Font("Microsoft YaHei UI",10);
  StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  DoubleBuffered=true;ClientSize=new Size(1020,665);BackColor=Color.FromArgb(244,247,252);
  var side=new Panel{BackColor=ink};Put(this,side,0,0,180,665);
  Txt(side,"Account Dock",18,20,158,38,14,Color.White,true);
  Txt(side,"个人账号中心    2.0",21,57,156,24,9,Color.LightSteelBlue);
  Put(side,stats,21,85,150,30);stats.ForeColor=Color.LightSteelBlue;
  for(int i=0;i<3;i++){int n=i;var t=B(side,"",12,139+i*54,156,46,true,()=>{mode=n;ResetFilters();});tabs[i]=t;t.TextAlign=ContentAlignment.MiddleLeft;}
  B(side,"导出关联 CSV",12,394,156,38,false,()=>ExportSites(visibleAccounts));
  B(side,"扩展安装说明",12,439,156,38,false,()=>Process.Start("notepad.exe","\""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"说明.txt")+"\""));
  B(side,"打开扩展目录",12,529,156,38,false,()=>Process.Start("explorer.exe","\""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Extension")+"\""));
  Txt(side,"本机加密存储",23,584,150,28,10,Color.White,true);
  Txt(side,"由 Chrome 管理登录",23,613,155,28,9,Color.LightSteelBlue);
  Put(this,title,208,24,345,44);title.Font=new Font(Font.FontFamily,17,FontStyle.Bold);title.ForeColor=ink;
  Button layout=null;layout=B(this,"列表视图",746,24,104,40,false,()=>{compact=!compact;layout.Text=compact?"卡片视图":"列表视图";Render();});
  B(this,"＋ 添加账号",862,24,118,40,true,()=>Edit(null));
  Put(this,area,208,188,805,430);Tools(side);
  search.TextChanged+=delegate{Render();};groups.SelectedIndexChanged+=delegate{Render();};RefreshGroups();
 }
 static string legacy=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GmailDesk","accounts.dat");
 [STAThread] static int Main(string[] args){
  bool test=args.Contains("--test");
  try{
   Application.EnableVisualStyles();
   if(test){SiteTest();
    root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
    legacy=Path.Combine(root,"none");using(var l=new Lite()){
     var id=Guid.NewGuid();
     var a=XElement.Parse("<account name='测试' group='个人' note='备注' hidden='false'/>");
     a.SetAttributeValue("id",id);a.SetAttributeValue("tags","工作,开发");a.SetAttributeValue("state","需要验证");
     a.Add(new XElement("plan",new XAttribute("service","Demo"),new XAttribute("due",DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"))));
     l.Commit(a);l.RefreshGroups();l.tags.SelectedIndex=1;l.state.SelectedIndex=7;
     if(l.visibleAccounts.Length!=1||l.metrics[3].Text.EndsWith("0"))return 15;
     l.state.SelectedIndex=2;if(l.visibleAccounts.Length!=0)return 16;l.ResetFilters();if(args.Contains("--preview")){
      l.Commit(new XElement("account",new XAttribute("id",Guid.NewGuid()),new XAttribute("name","个人账号"),new XAttribute("email","personal@example.com"),new XAttribute("group","个人"),new XAttribute("state","正常"),new XAttribute("tags","日常, 视频"),new XAttribute("checks","111110"),new XAttribute("hidden",false),new XAttribute("fav",true)));
      l.dark=true;l.ApplyTheme();l.RefreshGroups();
      l.StartPosition=FormStartPosition.Manual;l.Location=new Point(-5000,-5000);l.ShowInTaskbar=false;l.Show();Application.DoEvents();using(var img=new Bitmap(l.Width,l.Height)){l.DrawToBitmap(img,new Rectangle(0,0,l.Width,l.Height));img.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview.png"));}l.Close();File.Delete(file);File.Delete(file+".bak");Directory.Delete(root);return 0;}l.dark=true;l.ApplyTheme();l.Render();
     l.RefreshGroups();l.compact=true;l.search.Text="测试";l.Render();if(l.area.Controls.Count!=1)return 6;var cmd=Browser(id,1);
     if(cmd.Arguments==Browser(Guid.NewGuid(),1).Arguments)return 2;
     a=new XElement(a);a.SetAttributeValue("name","改名");a.SetAttributeValue("hidden",true);l.Commit(a);
     var b=Read().Elements().Single();
     if((string)b.Attribute("name")!="改名"||!(bool)b.Attribute("hidden")||Browser((Guid)b.Attribute("id"),1).Arguments!=cmd.Arguments)return 3;
     b.SetAttributeValue("hidden",false);l.Commit(b);
     if((bool)Read().Elements().Single().Attribute("hidden"))return 4;
    }
    File.Delete(file);File.Delete(file+".bak");Directory.Delete(root);return 0;
   }
   bool first;
   using(var m=new System.Threading.Mutex(true,"Local\\AccountDock_01",out first)){
    if(!first){if(FocusExisting())return 0;MessageBox.Show("管理器已在运行，请从任务栏打开。");return 0;}
    Application.Run(new Lite());
   }
   return 0;
  }catch(Exception e){if(!test)MessageBox.Show(e.Message,"启动失败");return 1;}
 }
}
