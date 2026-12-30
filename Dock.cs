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
 static void Put(Control f,Control c,int x,int y,int w,int h){
  c.SetBounds(x,y,w,h);f.Controls.Add(c);
 }
 TextBox search=new TextBox();
 Panel area=new Panel{AutoScroll=true};
 ComboBox groups=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
 Label title=new Label(),stats=new Label();
 bool compact=true,busy=false;
 int mode;
 Button[] tabs=new Button[3];
 Color ink=Hex("302F2B"),muted=Hex("706E65"),blue=Hex("B45131");
 string[] names={"全部账号","我的收藏","已归档"};
 static string V(XElement a,string key){return (string)a.Attribute(key)??"";}
 static bool Flag(XElement a,string key){return V(a,key)=="true";}
 Label Txt(Control p,string s,int x,int y,int w,int h,float size,Color color,bool bold=false){
  var l=new Label{Text=s,Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft};
  Put(p,l,x,y,w,h);return l;
 }
 Button B(Control p,string s,int x,int y,int w,int h,bool main,Action act){
  var b=new SoftButton{Text=s,Cursor=Cursors.Hand,BackColor=main?blue:Color.FromArgb(239,244,253),ForeColor=main?Color.White:ink,FlatStyle=FlatStyle.Flat};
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
   Txt(f,fresh?"地址仅作本地标签。请在打开的 Google 页面登录同一邮箱。":"修改标签不会切换 浏览器 中已登录的账号。",22,210,440,55,10,muted);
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
   tabs[i].BackColor=i==mode?highlight:rail;
   tabs[i].ForeColor=i==mode?accentText:mainText;
   tabs[i].Text=names[i]+"    "+all.Count(a=>Flag(a,"hidden")==(i==2)&&(i!=1||Flag(a,"fav")));
  }
  Dashboard(all);
  var rows=all.Where(a=>Matches(a)&&Flag(a,"hidden")==(mode==2)&&(mode!=1||Flag(a,"fav"))&&(groups.SelectedIndex==0||V(a,"group")==groups.Text)&&((Summary(a)+" "+Plans(a)+" "+StateOf(a)).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0||a.Attributes().Where(t=>t.Name!="id"&&t.Name!="hidden"&&t.Name!="fav").Any(t=>t.Value.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0))).OrderByDescending(a=>Flag(a,"fav")).ThenBy(a=>V(a,"name")).ToArray();
  if(order.SelectedIndex==1)rows=rows.OrderBy(a=>V(a,"name")).ToArray();
  if(order.SelectedIndex==2)rows=rows.OrderBy(Nearest).ToArray();
  if(order.SelectedIndex==3)rows=rows.OrderBy(Score).ToArray();
  visibleAccounts=rows;
  title.Text=names[mode]+"  ·  "+rows.Length;
  stats.Text=all.Count(a=>!Flag(a,"hidden"))+" 个在用配置";
  area.SuspendLayout();area.AutoScrollPosition=Point.Empty;
  while(area.Controls.Count>0)area.Controls[0].Dispose();
  if(rows.Length==0){
   Txt(area,all.Length==0?"添加第一个 Google 账号":"这里没有符合条件的邮箱",20,70,620,50,17,ink,true);
   Txt(area,all.Length==0?"点击右上角添加账号，然后在 浏览器 中完成 Google 登录。":"可以切换分类、清空搜索或更换分组。",20,122,650,34,10,muted);
  }
  for(int i=0;i<rows.Length;i++)AccountTile(rows[i],i);
  area.ResumeLayout(true);
 }
 Lite(){
  if(File.Exists(file))data=Read();
  else if(File.Exists(legacy)){
   data=XElement.Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(legacy),null,DataProtectionScope.CurrentUser)));
   data=new XElement("accounts",data.Elements("account").Select(a=>new XElement("account",a.Attributes().Where(t=>new[]{"id","email","name","note","group","hidden","fav"}.Contains(t.Name.LocalName)))));
   Save(data);
  }
  Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); Text="Account Dock 2.1 · Google 账号中心";Font=new Font("Microsoft YaHei UI",10);
  StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  DoubleBuffered=true;ClientSize=new Size(1020,665);BackColor=Color.FromArgb(244,247,252);
  var side=new Panel{BackColor=ink};Put(this,side,0,0,180,665);
  Txt(side,"Account Dock",19,18,159,37,16,ink,true).Font=new Font("Georgia",15,FontStyle.Bold);
  Put(side,stats,21,56,150,26);
  Txt(side,"账号管理",22,96,130,24,9,muted);
  Txt(side,"数据工具",22,267,130,24,9,muted);
  Txt(side,"偏好设置",22,445,130,24,9,muted);
  for(int i=0;i<3;i++){int n=i;var t=B(side,"",12,126+i*43,156,39,true,()=>{mode=n;ResetFilters();});tabs[i]=t;t.TextAlign=ContentAlignment.MiddleLeft;}
  B(side,"导出关联 CSV",12,385,156,38,false,()=>ExportSites(visibleAccounts));
  B(side,"扩展安装说明",12,477,156,36,false,()=>Process.Start("notepad.exe","\""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"说明.txt")+"\""));
  B(side,"打开扩展目录",12,514,156,36,false,()=>Process.Start("explorer.exe","\""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Extension")+"\""));
  B(side,"浏览器设置",12,551,156,36,false,BrowserSettings);
  B(side,"修改主密码",12,625,156,34,false,()=>Transfer("--change-password"));
  Put(this,title,208,24,345,44);title.Font=new Font(Font.FontFamily,17,FontStyle.Bold);title.ForeColor=ink;
  Button layout=null;layout=B(this,"卡片视图",746,24,104,40,false,()=>{compact=!compact;layout.Text=compact?"卡片视图":"列表视图";Render();});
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
     var a=XElement.Parse("<account name='测试工作室' email='studio@example.com' group='开发' note='项目协作' hidden='false'/>");
     a.SetAttributeValue("id",id);a.SetAttributeValue("tags","工作,开发");a.SetAttributeValue("state","需要验证");
     a.Add(new XElement("plan",new XAttribute("service","Demo"),new XAttribute("due",DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"))));
     l.Commit(a);l.RefreshGroups();l.tags.SelectedIndex=1;l.state.SelectedIndex=7;
     if(l.visibleAccounts.Length!=1||l.metrics[3].Text.EndsWith("0"))return 15;
     l.state.SelectedIndex=2;if(l.visibleAccounts.Length!=0)return 16;l.ResetFilters();if(args.Contains("--preview")){
      l.Commit(new XElement("account",new XAttribute("id",Guid.NewGuid()),new XAttribute("name","个人账号"),new XAttribute("email","personal@example.com"),new XAttribute("group","个人"),new XAttribute("state","正常"),new XAttribute("tags","日常, 视频"),new XAttribute("checks","111110"),new XAttribute("hidden",false),new XAttribute("fav",true)));
      if(args.Contains("--list")){
       foreach(string mail in new[]{"design@example.com","operations@example.com"})
        l.Commit(new XElement("account",new XAttribute("id",Guid.NewGuid()),new XAttribute("name",mail),new XAttribute("email",mail),new XAttribute("group","工作"),new XAttribute("note","团队协作"),new XAttribute("hidden",false)));
      }
      l.dark=args.Contains("--dark");l.compact=args.Contains("--list");l.ApplyTheme();l.RefreshGroups();
      if(!l.compact)l.Controls.OfType<Button>().First(b=>b.Text=="卡片视图").Text="列表视图";
      l.StartPosition=FormStartPosition.Manual;l.Location=new Point(-5000,-5000);l.ShowInTaskbar=false;l.Show();Application.DoEvents();using(var img=new Bitmap(l.Width,l.Height)){l.DrawToBitmap(img,new Rectangle(0,0,l.Width,l.Height));img.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview.png"));}l.Close();File.Delete(file);File.Delete(file+".bak");Directory.Delete(root);return 0;}l.dark=true;l.ApplyTheme();l.Render();
     l.RefreshGroups();l.compact=true;l.search.Text="测试";l.Render();if(l.area.Controls.Count!=1)return 6;var cmd=LaunchCommand("chrome.exe",id,1);
     if(LaunchCommand("msedge.exe",id,1).Arguments==cmd.Arguments||LaunchCommand("brave.exe",id,1).Arguments==cmd.Arguments)return 17;
     if(cmd.Arguments==LaunchCommand("chrome.exe",Guid.NewGuid(),1).Arguments)return 2;
     a=new XElement(a);a.SetAttributeValue("name","改名");a.SetAttributeValue("hidden",true);l.Commit(a);
     var b=Read().Elements().Single();
     if((string)b.Attribute("name")!="改名"||!(bool)b.Attribute("hidden")||LaunchCommand("chrome.exe",(Guid)b.Attribute("id"),1).Arguments!=cmd.Arguments)return 3;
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
