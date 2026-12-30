sealed partial class Vault {
 Panel shield;
 TextBox resume;
 Label warning;
 void SuspendDraft(){
  if(!unlocked||IsDisposed||shield!=null)return;
  Mask();code.Text="";
  shield=new Panel{Dock=DockStyle.Fill,BackColor=Color.White};
  foreach(Control child in Controls)child.Enabled=false;
  Controls.Add(shield);shield.BringToFront();
  shield.Controls.Add(new Label{Text="已锁定 · 输入主密码继续编辑",Bounds=new Rectangle(30,110,490,38),ForeColor=navy});
  resume=new TextBox{UseSystemPasswordChar=true,Bounds=new Rectangle(30,162,484,32)};
  warning=new Label{ForeColor=Color.Firebrick,Bounds=new Rectangle(30,210,490,56)};
  var go=new Button{Text="继续编辑",Bounds=new Rectangle(334,290,180,42)};
  shield.Controls.AddRange([resume,warning,go]);
  go.Click+=delegate{ResumeDraft();};AcceptButton=go;resume.Focus();Tick();
 }
 void ResumeDraft(){
  if(Environment.TickCount64>=expires){Close();return;}
  bool ok=resume.Text==password.Text;resume.Clear();
  if(!ok){warning.Text="主密码错误，请重试。";resume.Focus();return;}
  AcceptButton=null;shield.Dispose();shield=null;
  foreach(Control child in Controls)child.Enabled=true;
  Tick();seed.Focus();
 }
}
