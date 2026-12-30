using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;

partial class Lite {
 static Color Hex(string s)=>ColorTranslator.FromHtml("#"+s);
 Color rail=>Hex(dark?"262522":"EFEEE7");
 Color highlight=>Hex(dark?"57392E":"F5DDCE");
 Color accentText=>Hex(dark?"F5AE8E":"933F22");
 Color stroke=>Hex(dark?"484640":"E4E1D8");
 static void Surface(Graphics g,Control c,int radius,Color fill,Color edge){
  g.Clear(c.Parent?.BackColor??fill);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using var path=new GraphicsPath();
  path.AddRoundedRectangle(new Rectangle(1,1,c.Width-2,c.Height-2),new Size(radius,radius));
  using var brush=new SolidBrush(fill);
  using var pen=new Pen(edge);
  g.FillPath(brush,path);g.DrawPath(pen,path);
 }
 sealed class SoftButton:Button {
  bool over;
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   var fill=over?ControlPaint.Dark(BackColor,.06f):BackColor;
   if(over&&BackColor.GetBrightness()<.34)fill=ControlPaint.Light(BackColor,.16f);
   Surface(e.Graphics,this,8,fill,Focused&&ShowFocusCues?ForeColor:fill);
   bool left=TextAlign==ContentAlignment.MiddleLeft;
   TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(left?12:0,0,Width-(left?16:0),Height),
    Enabled?ForeColor:SystemColors.GrayText,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|(left?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter));
  }
 }
 sealed class Tile:Panel {
  public Color Edge;
  public Tile(){DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){Surface(e.Graphics,this,15,BackColor,Edge);base.OnPaint(e);}
 }
 sealed class Avatar:Label {
  protected override void OnPaint(PaintEventArgs e){
   Surface(e.Graphics,this,40,BackColor,BackColor);
   TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPrefix);
  }
 }
 sealed class Metric:Label {
  public Color Dot;
  public Color Edge;
  public Metric(){DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){
   Surface(e.Graphics,this,12,BackColor,Edge);
   var split=Text.LastIndexOf(' ');
   if(split<0)return;
   using var brush=new SolidBrush(Dot);
   e.Graphics.FillEllipse(brush,15,Height/2-4,9,9);
   using var font=new Font(Font.FontFamily,10);
   using var number=new Font("Segoe UI",16,FontStyle.Bold);
   TextRenderer.DrawText(e.Graphics,Text[..split].Trim(),font,new Rectangle(31,0,104,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
   TextRenderer.DrawText(e.Graphics,Text[(split+1)..],number,new Rectangle(119,0,51,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.Right);
  }
 }
 void AccountTile(XElement a,int index){
  int w=compact?770:378;
  var p=new Tile{BackColor=paper,Edge=stroke};
  Put(area,p,compact?0:index%2*392,compact?index*107:index/2*216,w,compact?97:204);
  string name=V(a,"name"),mail=V(a,"email"),group=V(a,"group"),note=V(a,"note");
  string meta=(group==""?"未分组":group)+(note==""?"":"   ·   "+note);
  bool hidden=Flag(a,"hidden"),fav=Flag(a,"fav");
  int hue=data.Elements("account").TakeWhile(item=>item!=a).Count()%4;
  var badge=new Avatar{Text=name==""?"G":System.Globalization.StringInfo.GetNextTextElement(name).ToUpperInvariant(),Font=new Font(Font.FontFamily,14,FontStyle.Bold),ForeColor=Hex(new[]{"843F28","345D51","514B79","78531B"}[hue])};
  Put(p,badge,17,17,42,42);
  badge.BackColor=Hex(new[]{"F4D9CA","D6E7E0","E2DFF2","F7E8C3"}[hue]);badge.TextAlign=ContentAlignment.MiddleCenter;
  string secondary=mail==""||mail.Equals(name,StringComparison.OrdinalIgnoreCase)?meta:mail;
  var heading=Txt(p,name,70,12,compact?260:245,26,11,mainText,true);
  var subtitle=Txt(p,secondary,70,38,compact?260:245,23,9,second);
  if(mail!=""){
   var copy=secondary==meta?heading:subtitle;
   copy.Cursor=Cursors.Hand;
   copy.Click+=delegate{try{Clipboard.SetText(mail);notice.Text="邮箱已复制";}catch{notice.Text="剪贴板正忙，请重试。";}};
  }
  string stateText=StateOf(a),plan=Plans(a),tags=V(a,"tags");
  Color status=stateText=="正常"?Hex(dark?"A4D8BE":"39715B"):stateText=="未标记"?second:accentText;
  Txt(p,stateText+"   ·   安全 "+Score(a)+"/6"+(tags==""?"":"   ·   "+tags),17,compact?63:68,compact?303:345,22,9,status);
  Txt(p,plan==""?"暂无订阅":plan,compact?340:17,compact?10:92,compact?358:344,23,9,a.Elements("plan").Any(Soon)?accentText:second);
  if(secondary!=meta)Txt(p,meta,compact?340:17,compact?32:116,compact?350:343,21,9,second);
  Button action(string label,int x,int y,int width,Action fn,bool primary=false){
   var b=B(p,label,x,y,width,32,primary,fn);
   if(!primary){b.BackColor=tint;b.ForeColor=mainText;}
   return b;
  }
  if(!hidden){
   var star=action(fav?"★":"☆",w-51,12,34,()=>Toggle(a,"fav"));
   star.BackColor=paper;star.ForeColor=fav?Hex("D97757"):second;star.Font=new Font("Segoe UI Symbol",14);
  }
  int y=compact?54:154,x=compact?334:16;
  action("详情",x,y,50,()=>Details(a));
  int count=a.Elements("site").Count();
  action(count==0?"关联网站":"网站 "+count,x+56,y,76,()=>Sites(a));
  if(!hidden)action(compact?"2FA / 辅助邮箱":"2FA",x+138,y,compact?122:49,()=>OpenVault(a)).AccessibleName="2FA 与辅助邮箱";
  action(hidden?"恢复":"打开账号",w-150,y,90,()=>{if(hidden)Toggle(a,"hidden");else Open(a,0);},true);
  var menu=new ContextMenuStrip();p.Disposed+=delegate{menu.Dispose();};
  void option(string label,Action fn)=>menu.Items.Add(label,null,delegate{try{fn();}catch(Exception e){MessageBox.Show(e.Message);}});
  option("编辑账号",()=>Edit(a));
  if(mail!="")option("复制邮箱",()=>{Clipboard.SetText(mail);notice.Text="邮箱已复制";});
  if(!hidden){
   menu.Items.Add(new ToolStripSeparator());
   option("打开 GitHub",()=>OpenSite(a,"GitHub"));
   string[] labels={"Google 账号","Google Play","Gemini","云端硬盘","YouTube","Google Cloud","AI Studio"};
   for(int i=0;i<labels.Length;i++){int n=i;option(labels[i],()=>Open(a,n));}
   menu.Items.Add(new ToolStripSeparator());option("归档",()=>Toggle(a,"hidden"));
  }
  Button more=null;more=action("···",w-54,y,38,()=>menu.Show(more,0,more.Height));more.AccessibleName="更多";more.Font=new Font(Font.FontFamily,12,FontStyle.Bold);
 }
}
