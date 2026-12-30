using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;
using System.Globalization;

partial class Lite {
 static readonly string[] States={"未标记","正常","需要验证","异常","停用"};
 static readonly string[] Safety={"已核对辅助邮箱","已确认两步验证","已核对恢复手机号","已离线保存恢复码","已检查第三方授权","已检查最近登录设备"};
 static string StateOf(XElement a){return States.Contains(V(a,"state"))?V(a,"state"):States[0];}
 static DateTime Due(XElement a){
  DateTime d;return DateTime.TryParseExact(V(a,"due"),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d)?d:DateTime.MaxValue;
 }
 static bool Soon(XElement a){return Due(a)>=DateTime.Today&&Due(a)<=DateTime.Today.AddDays(7);}
 static string PlanText(XElement a){
  var d=Due(a);int days=(d-DateTime.Today).Days;
  return V(a,"service")+" · "+(d==DateTime.MaxValue?"无到期日":d.ToString("yyyy-MM-dd")+" "+(days<0?"已过期":days==0?"今天到期":days+" 天"));
 }
 static string[] Tags(XElement a){return V(a,"tags").Split(new[]{',','，','、',';','；'},StringSplitOptions.RemoveEmptyEntries).Select(t=>t.Trim()).Where(t=>t!="").Distinct(StringComparer.OrdinalIgnoreCase).ToArray();}
 static int Score(XElement a){return V(a,"checks").Count(x=>x=='1');}
 static string Plans(XElement a){return string.Join("  /  ",a.Elements("plan").OrderBy(Due).Select(PlanText));}
 static DateTime Nearest(XElement a){return a.Elements("plan").Select(Due).DefaultIfEmpty(DateTime.MaxValue).Min();}
 readonly Tile searchBox=new Tile();
 static ComboBox Choice(){return new ComboBox{FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList};}
 ComboBox tags=Choice(),order=Choice(),state=Choice();
 Label[] metrics=new Label[4];
 Label notice=new Label();
 bool dark;
 Panel sidebar;
 Button theme;
 string prefs{get{return Path.Combine(root,"theme.txt");}}
 Color canvas{get{return dark?Color.FromArgb(31,30,28):Color.FromArgb(250,249,245);}}
 Color paper{get{return dark?Color.FromArgb(46,45,42):Color.White;}}
 Color mainText{get{return dark?Color.WhiteSmoke:ink;}}
 Color second{get{return dark?Hex("C0BDB4"):muted;}}
 Color tint{get{return dark?Hex("403F3A"):Hex("F2F1EC");}}
 void Style(Control parent){
  foreach(Control c in parent.Controls){
   if(c==sidebar)continue;
   if(c is Button){if(c.BackColor!=blue){c.BackColor=tint;c.ForeColor=mainText;}}
   else if(c is ComboBox||c is TextBox||c is ListView||c is CheckedListBox){c.BackColor=paper;c.ForeColor=mainText;}
   else if(c is Label){c.ForeColor=mainText;}
   else if(c is Panel)c.BackColor=paper;
   if(c.HasChildren)Style(c);
  }
 }
 void ApplyTheme(){
  BackColor=canvas;Style(this);area.BackColor=canvas;
  sidebar.BackColor=rail;
  foreach(var label in sidebar.Controls.OfType<Label>())label.ForeColor=label.Top<50?mainText:second;
  foreach(var box in new[]{groups,tags,state,order})box.FlatStyle=FlatStyle.Flat;
  searchBox.Edge=stroke;searchBox.BackColor=paper;
  search.PlaceholderText="账号、网站或订阅";
  foreach(var c in sidebar.Controls.OfType<Button>().Where(x=>!tabs.Contains(x))){c.BackColor=rail;c.ForeColor=mainText;c.TextAlign=ContentAlignment.MiddleLeft;}
  theme.Text=dark?"切换浅色":"切换深色";
  foreach(var m in metrics){m.BackColor=paper;m.ForeColor=mainText;((Metric)m).Edge=stroke;}
  notice.ForeColor=second;
 }
 void ResetFilters(){
  busy=true;search.Clear();groups.SelectedIndex=tags.SelectedIndex=state.SelectedIndex=0;busy=false;Render();
 }
 void Dashboard(XElement[] all){
  var active=all.Where(a=>!Flag(a,"hidden")).ToArray();
  var alerts=active.SelectMany(a=>a.Elements("plan").Where(Soon).Select(p=>V(a,"name")+" · "+PlanText(p))).ToArray();
  metrics[0].Text="在用    "+active.Length;
  metrics[1].Text="正常    "+active.Count(a=>StateOf(a)=="正常");
  metrics[2].Text="需关注    "+active.Count(a=>Array.IndexOf(States,StateOf(a))>=2);
  metrics[3].Text="7 天内到期    "+alerts.Length;
  metrics[3].ForeColor=alerts.Length>0?(dark?Color.Gold:Color.FromArgb(162,73,0)):mainText;
  notice.Text=alerts.Length==0?"状态及安全清单由你标记。点击邮箱复制，点击「···」编辑或归档。":"到期提醒   "+string.Join("   /   ",alerts);
  notice.AccessibleDescription=string.Join(Environment.NewLine,alerts);
 }
 void Tools(Panel side){
  sidebar=side;dark=File.Exists(prefs)&&File.ReadAllText(prefs)=="dark";
  for(int i=0;i<4;i++){
   int n=i;
   metrics[i]=new Metric{Dot=Hex(new[]{"827DBD","629987","D97757","C39A42"}[i])};Put(this,metrics[i],208+i*196,76,185,52);
   metrics[i].TextAlign=ContentAlignment.MiddleCenter;
   metrics[i].Cursor=Cursors.Hand;
   metrics[i].Click+=delegate{mode=0;ResetFilters();state.SelectedIndex=new[]{0,2,6,7}[n];};
  }
  search.AccessibleName="搜索账号、网站或订阅";
  Put(this,searchBox,208,139,200,34);search.BorderStyle=BorderStyle.None;Txt(searchBox,"搜索",9,4,40,26,9,muted);Put(searchBox,search,51,7,138,22);
  foreach(var box in new[]{groups,tags,state,order}){
   box.DrawMode=DrawMode.OwnerDrawFixed;box.ItemHeight=24;
   box.DrawItem+=(sender,e)=>{
    bool selected=(e.State&DrawItemState.Selected)!=0;
    using var brush=new SolidBrush(selected?highlight:paper);e.Graphics.FillRectangle(brush,e.Bounds);
    var rect=e.Bounds;rect.X+=4;rect.Width-=5;
    TextRenderer.DrawText(e.Graphics,e.Index<0?box.Text:box.Items[e.Index].ToString(),Font,rect,selected?accentText:mainText,TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
   };
  }
  Put(this,groups,419,141,122,31);
  Put(this,tags,551,141,121,31);
  Put(this,state,682,141,127,31);
  Put(this,order,819,141,110,31);
  state.Items.Add("全部状态");state.Items.AddRange(States);state.Items.AddRange(new[]{"需关注","7 天内到期","已过期"});
  order.Items.AddRange(new[]{"收藏优先","按名称","到期优先","安全待办"});
  state.SelectedIndex=order.SelectedIndex=0;
  B(this,"重置",936,141,56,32,false,()=>{order.SelectedIndex=0;ResetFilters();});
  tags.SelectedIndexChanged+=delegate{Render();};state.SelectedIndexChanged+=delegate{Render();};order.SelectedIndexChanged+=delegate{Render();};
  B(side,"加密备份",12,304,156,38,false,()=>Transfer("--backup"));
  B(side,"恢复备份",12,349,156,38,false,()=>Transfer("--restore"));
  theme=B(side,"切换深色",12,588,156,36,false,()=>{
   dark=!dark;Directory.CreateDirectory(root);File.WriteAllText(prefs,dark?"dark":"light");ApplyTheme();Render();
  });
  Put(this,notice,208,623,785,34);notice.AutoEllipsis=true;notice.TextAlign=ContentAlignment.MiddleLeft;
  notice.Cursor=Cursors.Hand;notice.Click+=delegate{mode=0;ResetFilters();state.SelectedIndex=7;};
  var clock=new Timer{Interval=60000};var day=DateTime.Today;
  clock.Tick+=delegate{if(day!=DateTime.Today){day=DateTime.Today;Render();}};clock.Start();FormClosed+=delegate{clock.Dispose();};
  ApplyTheme();
 }
 async void Transfer(string command){
  bool restore=command=="--restore";
  if(!Enabled)return;
  if(!restore&&!File.Exists(file)){MessageBox.Show("请先添加账号。");return;}
  try{
   Enabled=false;
   var app=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Vault","AccountVault.exe");
   using(var p=Process.Start(new ProcessStartInfo(app,command){UseShellExecute=false})){
    await System.Threading.Tasks.Task.Run(()=>p.WaitForExit());
   }
   if(restore&&File.Exists(file)){data=Read();mode=0;RefreshGroups();ResetFilters();}
  }catch{MessageBox.Show("无法完成操作。请确认验证器已安装并关闭其他验证器窗口。");}
  finally{Enabled=true;Activate();}
 }
 bool Matches(XElement a){
  int n=state.SelectedIndex;
  if(tags.SelectedIndex>0&&!Tags(a).Contains(tags.Text,StringComparer.OrdinalIgnoreCase))return false;
  if(n>0&&n<=5&&StateOf(a)!=States[n-1])return false;
  if(n==6&&Array.IndexOf(States,StateOf(a))<2)return false;
  if(n==7&&!a.Elements("plan").Any(Soon))return false;
  if(n==8&&!a.Elements("plan").Any(p=>Due(p)<DateTime.Today))return false;
  return true;
 }
 void Details(XElement row){
  var a=new XElement(row);
  using(var f=new Form{Text="账号详情 · "+V(a,"name"),BackColor=paper,Font=Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(800,576)}){
   Txt(f,"状态",20,14,55,36,10,ink,true);
   var status=Choice();status.Items.AddRange(States);status.SelectedItem=StateOf(a);Put(f,status,78,19,140,32);
   Txt(f,"标签",244,14,60,36,10,ink,true);
   var tag=new TextBox{Text=V(a,"tags"),MaxLength=140};Put(f,tag,302,19,475,30);
   Txt(f,"多个标签用逗号分隔",302,50,430,25,9,muted);
   Txt(f,"订阅与续费",20,78,300,36,12,ink,true);
   var list=new ListBox();Put(f,list,20,118,449,140);list.BackColor=paper;list.ForeColor=mainText;
   var svc=new TextBox{MaxLength=50};var price=new TextBox{MaxLength=24};
   var start=new DateTimePicker{Format=DateTimePickerFormat.Short,ShowCheckBox=true,Checked=false};
   var end=new DateTimePicker{Format=DateTimePickerFormat.Short,Value=DateTime.Today.AddMonths(1)};
   var auto=new CheckBox{Text="自动续费",ForeColor=mainText};
   Txt(f,"服务名称",20,261,190,25,9,ink);Txt(f,"价格（含币种）",250,261,213,25,9,ink);
   Put(f,svc,20,289,215,30);Put(f,price,250,289,219,30);
   Txt(f,"购买日（可选）",20,323,200,25,9,ink);Txt(f,"到期或续费日",250,323,210,25,9,ink);
   Put(f,start,20,352,215,30);Put(f,end,250,352,219,30);Put(f,auto,20,390,155,30);
   Action reload=()=>{list.Items.Clear();foreach(var p in a.Elements("plan"))list.Items.Add(PlanText(p)+"  "+V(p,"price")+(Flag(p,"renew")?"  续费":""));svc.Clear();price.Clear();auto.Checked=start.Checked=false;end.Value=DateTime.Today.AddMonths(1);};
   reload();
   list.SelectedIndexChanged+=delegate{
    if(list.SelectedIndex<0)return;var p=a.Elements("plan").ElementAt(list.SelectedIndex);
    svc.Text=V(p,"service");price.Text=V(p,"price");end.Value=Due(p);auto.Checked=Flag(p,"renew");
    DateTime when;start.Checked=DateTime.TryParse(V(p,"start"),out when);if(start.Checked)start.Value=when;
   };
   Action<bool> add=update=>{
    if(svc.Text.Trim()==""||(start.Checked&&start.Value.Date>end.Value.Date))throw new Exception("请填写服务名，并检查购买日与到期日。");
    var p=new XElement("plan",new XAttribute("service",svc.Text.Trim()),new XAttribute("price",price.Text.Trim()),new XAttribute("start",start.Checked?start.Value.ToString("yyyy-MM-dd"):""),new XAttribute("due",end.Value.ToString("yyyy-MM-dd")),new XAttribute("renew",auto.Checked));
    if(update){if(list.SelectedIndex<0)throw new Exception("请先选择订阅。");a.Elements("plan").ElementAt(list.SelectedIndex).ReplaceWith(p);}else a.Add(p);
    reload();
   };
   B(f,"添加订阅",20,432,135,35,false,()=>add(false));
   B(f,"更新选中",164,432,141,35,false,()=>add(true));
   B(f,"移除选中",315,432,154,35,false,()=>{if(list.SelectedIndex>=0){a.Elements("plan").ElementAt(list.SelectedIndex).Remove();reload();}});
   Txt(f,"安全检查 · 手动核对",495,78,288,36,12,ink,true);
   var checks=new CheckedListBox{CheckOnClick=true,BorderStyle=BorderStyle.None,IntegralHeight=false};
   Put(f,checks,498,122,271,193);
   for(int i=0;i<Safety.Length;i++)checks.Items.Add(Safety[i],V(a,"checks").PadRight(6,'0')[i]=='1');
   B(f,"打开 Google 安全检查",495,322,275,38,false,()=>{
    var cmd=Browser((Guid)a.Attribute("id"),0);cmd.Arguments=cmd.Arguments.Replace(urls[0],"https://myaccount.google.com/security-checkup");Process.Start(cmd);
   });
   Txt(f,"勾选仅用于记录，不会更改 Google 安全设置。请勿在标签中填写密钥或恢复码。",495,372,270,90,9,muted);
   Txt(f,"订阅请先添加或更新，再保存。到期前 7 天在程序内提醒。",20,490,459,65,9,muted);
   f.CancelButton=B(f,"取消",495,505,112,40,false,()=>f.Close());
   B(f,"保存详情",620,505,150,40,true,()=>{
    if(svc.Text.Trim()!=""&&list.SelectedIndex<0)throw new Exception("请先点击添加订阅，或清空服务名称。");
    if(list.SelectedIndex>=0)add(true);
    a.SetAttributeValue("tags",tag.Text);a.SetAttributeValue("tags",string.Join(", ",Tags(a)));
    a.SetAttributeValue("state",status.Text);
    a.SetAttributeValue("checks",string.Concat(Enumerable.Range(0,6).Select(i=>checks.GetItemChecked(i)?"1":"0")));
    Commit(a);f.Close();RefreshGroups();
   });
   Style(f);f.ShowDialog(this);
  }
 }
}
