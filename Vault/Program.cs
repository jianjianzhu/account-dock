using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using System.Net.Mail;
using System.Text.Json;
using OtpNet;

record Entry(string Seed,string Recovery);
sealed partial class Vault:Form {
 static readonly string Data=Path.Combine(AppContext.BaseDirectory,"..","Data");
 readonly Guid id;
 readonly string file;
 readonly string master;
 static readonly Entry Marker=new("AccountDock.Master.v1","");
 readonly TextBox password=new(), repeat=new(), seed=new(), recovery=new();
 readonly Label error=new(),code=new(),remain=new();
 readonly System.Windows.Forms.Timer timer=new(){Interval=250};
 readonly ProgressBar bar=new(){Maximum=30};
 DateTime hideAt;
 bool unlocked,showing;
 long expires;
 Button reveal;
 readonly Color navy=Color.FromArgb(25,41,68),blue=Color.FromArgb(31,92,198);
 static byte[] Derive(string pw,byte[] salt)=>Rfc2898DeriveBytes.Pbkdf2(pw,salt,600000,HashAlgorithmName.SHA256,32);
 static byte[] Pack(Entry item,string pw,Guid id){
  byte[] salt=RandomNumberGenerator.GetBytes(16),entropy=Derive(pw,salt),raw=JsonSerializer.SerializeToUtf8Bytes(item);
  try{
   var enc=ProtectedData.Protect(raw,entropy.Concat(id.ToByteArray()).ToArray(),DataProtectionScope.CurrentUser);
   return salt.Concat(enc).ToArray();
  }finally{CryptographicOperations.ZeroMemory(raw);CryptographicOperations.ZeroMemory(entropy);}
 }
 static Entry Unpack(byte[] bytes,string pw,Guid id){
  if(bytes.Length<32||bytes.Length>32768)throw new InvalidDataException();
  var entropy=Derive(pw,bytes[..16]);
  try{
   var raw=ProtectedData.Unprotect(bytes[16..],entropy.Concat(id.ToByteArray()).ToArray(),DataProtectionScope.CurrentUser);
   try{return JsonSerializer.Deserialize<Entry>(raw);}finally{CryptographicOperations.ZeroMemory(raw);}
  }finally{CryptographicOperations.ZeroMemory(entropy);}
 }
 static string Normalize(string text){
  string v=string.Concat(text.Where(c=>!char.IsWhiteSpace(c)&&c!='-')).ToUpperInvariant().TrimEnd('=');
  if(v.Length==0)return "";
  if(v.Length<16||v.Length>128||v.Any(c=>!"ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".Contains(c)))throw new FormatException();
  var bytes=Base32Encoding.ToBytes(v);
  try{if(Base32Encoding.ToString(bytes).TrimEnd('=')!=v)throw new FormatException();}finally{CryptographicOperations.ZeroMemory(bytes);}
  return v;
 }
 static string Generate(string normalized,DateTime time){
  var bytes=Base32Encoding.ToBytes(normalized);
  try{return new Totp(bytes,step:30,mode:OtpHashMode.Sha1,totpSize:6).ComputeTotp(time);}
  finally{CryptographicOperations.ZeroMemory(bytes);}
 }
 T Put<T>(T c,int x,int y,int w,int h) where T:Control{
  c.SetBounds(x,y,w,h);Controls.Add(c);return c;
 }
 Label TextAt(string s,int x,int y,int w,int h)=>Put(new Label{Text=s,ForeColor=navy,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false},x,y,w,h);
 Button Btn(string s,int x,int y,int w,Action fn,bool primary=false){
  var b=Put(new Button{Text=s,FlatStyle=FlatStyle.Flat,BackColor=primary?blue:Color.FromArgb(232,240,254),ForeColor=primary?Color.White:navy},x,y,w,37);
  b.FlatAppearance.BorderSize=0;
  b.Click+=delegate{try{fn();}catch{error.Text="操作失败，请检查文件权限或重新打开。";}};return b;
 }
 void Mask(){
  showing=false;seed.UseSystemPasswordChar=recovery.UseSystemPasswordChar=true;
  if(reveal!=null)reveal.Text="显示 10 秒";
 }
 void Tick(){
  CheckClip();if(!unlocked)return;
  if(Environment.TickCount64>=expires){Close();return;}
  if(shield!=null){warning.Text="草稿仅在内存中保留，"+((expires-Environment.TickCount64+999)/1000)+" 秒后关闭。"+(warning.Text.Contains("错误")?" 主密码错误。":"");return;}
  if(showing&&DateTime.UtcNow>=hideAt)Mask();
  var now=DateTimeOffset.UtcNow;
  int left=30-(int)(now.ToUnixTimeSeconds()%30);
  try{
   var v=Normalize(seed.Text);
   code.Text=v==""?"— — — — — —":Generate(v,now.UtcDateTime);
   remain.Text=v==""?"尚未设置密钥":left+" 秒后更新";
   bar.Value=v==""?0:left;
  }catch{code.Text="··· ···";remain.Text="请检查密钥";bar.Value=0;}
 }
 void SaveEntry(){
  error.ForeColor=Color.Firebrick;error.Text="";
  string key;
  try{key=Normalize(seed.Text);}catch{error.Text="请输入 Base32 密钥，不能使用 OAuth 令牌或二维码链接。";return;}
  string mail=recovery.Text.Trim();
  if(mail!=""&&(!MailAddress.TryCreate(mail,out var parsed)||parsed.Address!=mail||!parsed.Host.Contains('.'))){error.Text="辅助邮箱格式不正确。";return;}
  if(key==""&&mail==""){error.Text="请至少填写一项。";return;}
  byte[] bytes=Pack(new Entry(key,mail),password.Text,id);
  string tmp=file+"."+Guid.NewGuid().ToString("N");
  File.WriteAllBytes(tmp,bytes);
  if(File.Exists(file))File.Replace(tmp,file,file+".bak");else File.Move(tmp,file);
  seed.Text=key;recovery.Text=mail;Mask();error.ForeColor=Color.DarkGreen;error.Text="已加密保存到本机。";Tick();
 }
 void Unlock(bool fresh){
  error.Text="";
  if(fresh&&(password.Text.Trim().Length<6||password.Text!=repeat.Text)){error.Text="主密码至少 6 个字符，两次输入须一致。";return;}
  Entry record;
  try{
   if(fresh&&!File.Exists(master)){
    if(Directory.EnumerateFiles(Path.GetDirectoryName(master),"*.vault").Any()){
     error.Text="存在旧版记录。请先恢复原配置，不会覆盖已有数据。";return;
    }
    string tmp=master+"."+Guid.NewGuid().ToString("N");
    try{
     File.WriteAllBytes(tmp,Pack(Marker,password.Text,Guid.Empty));
     File.Move(tmp,master);
    }finally{File.Delete(tmp);}
   }
   if(Unpack(File.ReadAllBytes(master),password.Text,Guid.Empty)!=Marker)throw new CryptographicException();
   record=File.Exists(file)?Unpack(File.ReadAllBytes(file),password.Text,id):new Entry("","");
  }
  catch(CryptographicException){password.Clear();repeat.Clear();error.Text="主密码错误或记录不可解密。请重试。";return;}
  catch{error.Text="无法读取或创建主密码配置，请重新打开验证器。";return;}
  repeat.Clear();password.Visible=false;
  foreach(Control c in Controls.Cast<Control>().ToArray())if(c.Top>=90&&c!=error)c.Visible=false;
  AcceptButton=null;
  TextAt("动态验证码",24,100,110,40);
  Put(code,124,91,166,55);code.Font=new Font("Consolas",26,FontStyle.Bold);code.ForeColor=blue;
  Btn("复制",292,99,80,()=>{Tick();if(code.Text.Length==6&&code.Text.All(char.IsAsciiDigit)){CopyOtp(code.Text);error.ForeColor=Color.DarkGreen;error.Text="验证码已复制，15 秒后尝试清除。";}});
  Put(remain,382,111,164,32);Put(bar,24,151,500,6);
  TextAt("2FA 密钥",24,184,106,33);Put(seed,133,186,391,30);
  TextAt("辅助邮箱",24,236,106,33);Put(recovery,133,238,391,30);
  seed.MaxLength=256;recovery.MaxLength=254;
  Mask();seed.Text=record.Seed;recovery.Text=record.Recovery;
  TextAt("支持 Google 常用的 Base32 密钥，SHA-1、6 位、30 秒。\n只修改本地记录。替换前请保留原始密钥或恢复码。",24,278,510,54);
  reveal=Btn("显示 10 秒",24,346,138,()=>{if(showing){Mask();return;}hideAt=DateTime.UtcNow.AddSeconds(10);seed.UseSystemPasswordChar=recovery.UseSystemPasswordChar=false;showing=true;reveal.Text="立即隐藏";});
  Btn("锁定并关闭",178,346,140,Close);
  Btn("保存到本机",338,346,186,SaveEntry,true);
  TextAt("切出即锁定，解锁起 3 分钟后关闭并丢弃未保存内容。",24,429,510,35);
  unlocked=true;expires=Environment.TickCount64+180000;Tick();timer.Start();
  seed.Focus();
 }
 Vault(Guid account,string name,string folder=null){
  id=account;file=Path.Combine(folder??Data,id.ToString("N")+".vault");
  Text="Account Dock · 本地验证器";Font=new Font("Microsoft YaHei UI",10);BackColor=Color.White;
  ClientSize=new Size(550,480);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
  master=Path.Combine(folder??Data,"master.dat");
  bool fresh=!File.Exists(master);
  TextAt("2FA 与辅助邮箱",24,15,510,42).Font=new Font(Font.FontFamily,16,FontStyle.Bold);
  TextAt(name,24,57,500,30);
  TextAt(fresh?"创建主密码 · 所有账号共用，只需设置一次":"输入主密码 · 所有账号共用",24,107,510,35);
  TextAt("主密码",24,155,110,33);Put(password,143,157,380,30);password.UseSystemPasswordChar=true;
  if(fresh){TextAt("再次输入",24,205,110,33);Put(repeat,143,207,380,30);repeat.UseSystemPasswordChar=true;}
  TextAt(fresh?"至少 6 个字符，请勿使用 Google 密码。\n点击创建后即生效，主密码无法找回。":"输入本机账号中心的主密码，查看或填写此账号的 2FA 和辅助邮箱。",24,252,500,65);
  AcceptButton=Btn(fresh?"创建并解锁":"解锁",338,346,186,()=>Unlock(fresh),true);
  Put(error,24,389,510,39);error.ForeColor=Color.Firebrick;
  timer.Tick+=delegate{Tick();};
  Deactivate+=delegate{if(shield!=null)resume.Clear();else SuspendDraft();};
  FormClosed+=delegate{unlocked=false;timer.Dispose();password.Clear();repeat.Clear();seed.Clear();recovery.Clear();code.Text="";};
 }
 static int Test(){
  var g=Guid.NewGuid();string pw=RandomNumberGenerator.GetInt32(100000,1000000).ToString();
  var v=Normalize(Base32Encoding.ToString(Encoding.ASCII.GetBytes("12345678901234567890")));
  if(Generate(v,DateTime.UnixEpoch.AddSeconds(59))!="287082")return 3;
  var e=new Entry(v,"test@example.invalid");var b=Pack(e,pw,g);
  if(Unpack(b,pw,g)!=e)return 4;
  try{Unpack(b,pw+"x",g);return 5;}catch(CryptographicException){}
  try{Unpack(b,pw,Guid.NewGuid());return 6;}catch(CryptographicException){}
  try{Normalize("1//bad");return 7;}catch(FormatException){}
  string dir=Directory.CreateTempSubdirectory("AccountDockTest").FullName;
  string testPath=Path.Combine(dir,g.ToString("N")+".vault");
  try{
   using(var create=new Vault(g,"Test",dir)){
    create.password.Text=create.repeat.Text=pw[..5];create.Unlock(true);
    if(create.unlocked||File.Exists(create.master))return 14;
    create.password.Text=create.repeat.Text=pw;create.Unlock(true);
    create.seed.Text=v;create.recovery.Text=e.Recovery;create.SaveEntry();
    if(create.code.Text.Length!=6||!create.seed.UseSystemPasswordChar||!create.recovery.UseSystemPasswordChar)return 8;
   }
   using(var read=new Vault(g,"Test",dir)){
    read.password.Text=pw;read.Unlock(false);
    if(!read.unlocked||read.seed.Text!=v||read.recovery.Text!=e.Recovery)return 9;
    read.recovery.Text="draft@example.invalid";read.SuspendDraft();read.Tick();
    if(read.code.Text!=""||read.seed.Enabled)return 15;
    read.resume.Text="bad";read.ResumeDraft();if(read.shield==null)return 16;
    read.resume.Text=pw;read.ResumeDraft();
    if(read.shield!=null||!read.seed.Enabled||read.recovery.Text!="draft@example.invalid")return 17;
   }
   var other=Guid.NewGuid();
   using(var second=new Vault(other,"Second",dir)){
    second.password.Text=pw+"bad";second.Unlock(false);
    if(second.unlocked)return 10;
    second.password.Text=pw;second.Unlock(false);
    if(!second.unlocked||second.seed.Text!=""||second.recovery.Text!="")return 11;
    second.recovery.Text="other@example.invalid";second.SaveEntry();
   }
   using(var read=new Vault(other,"Second",dir)){
    read.password.Text=pw;read.Unlock(false);
    if(!read.unlocked||read.recovery.Text!="other@example.invalid"||read.seed.Text!="")return 12;
   }
   if(Unpack(File.ReadAllBytes(testPath),pw,g)!=e)return 13;
   CheckPortable(dir,g,pw,e);
   File.Delete(Path.Combine(dir,other.ToString("N")+".vault"));
  }finally{File.Delete(testPath);File.Delete(Path.Combine(dir,"master.dat"));Directory.Delete(dir);}
  return 0;
 }
 [STAThread] static int Main(string[] args){
  try{
   if(args.Length==1&&args[0]=="--test")return Test();
   using var guard=new Mutex(true,"Local\\AccountDock_Vault_Transfer",out bool available);
   if(!available){MessageBox.Show("请先关闭其他验证器或备份窗口。");return 1;}
   if(args.Length==1&&args[0]=="--change-password")return ChangePassword();
   if(args.Length==1&&(args[0]=="--backup"||args[0]=="--restore"))return Transfer(args[0]=="--restore");
   if(args.Length!=1||!Guid.TryParseExact(args[0],"N",out var id))return 1;
   using var mutex=new Mutex(true,"Local\\AccountDockVault_"+id.ToString("N"),out bool first);
   if(!first){MessageBox.Show("此账号验证器已打开，请查看任务栏。");return 0;}
   var bytes=ProtectedData.Unprotect(File.ReadAllBytes(Path.Combine(Data,"accounts.dat")),null,DataProtectionScope.CurrentUser);
   var item=XElement.Parse(Encoding.UTF8.GetString(bytes)).Elements("account").Single(a=>(Guid)a.Attribute("id")==id&&(bool)a.Attribute("hidden")==false);
   ApplicationConfiguration.Initialize();
   Application.Run(new Vault(id,(string)item.Attribute("name")+"    "+(string)item.Attribute("email")));
   guard.ReleaseMutex();mutex.ReleaseMutex();
   while(clip!=0){CheckClip();Thread.Sleep(150);}
   return 0;
  }catch{if(!args.Contains("--test"))MessageBox.Show("无法打开此账号的本地验证器。");return 2;}
 }
}
