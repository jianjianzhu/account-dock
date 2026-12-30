using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using System.Text.Json;
using System.Runtime.InteropServices;

sealed partial class Vault {
 record Bundle(string Xml,Dictionary<Guid,Entry> Secrets);
 static byte[] Seal(Bundle value,string password){
  byte[] plain=JsonSerializer.SerializeToUtf8Bytes(value);
  var salt=RandomNumberGenerator.GetBytes(16);var nonce=RandomNumberGenerator.GetBytes(12);
  byte[] key=Derive(password,salt),tag=new byte[16],cipher=new byte[plain.Length];
  try{
   using var aes=new AesGcm(key,16);
   aes.Encrypt(nonce,plain,cipher,tag,"AD02"u8);
   return [.."AD02"u8,..salt,..nonce,..tag,..cipher];
  }finally{CryptographicOperations.ZeroMemory(key);CryptographicOperations.ZeroMemory(plain);}
 }
 static Bundle OpenBundle(byte[] raw,string password){
  if(raw.Length<49||!raw.AsSpan(0,4).SequenceEqual("AD02"u8))throw new InvalidDataException();
  byte[] key=Derive(password,raw[4..20]),plain=new byte[raw.Length-48];
  try{
   using var aes=new AesGcm(key,16);
   aes.Decrypt(raw.AsSpan(20,12),raw.AsSpan(48),raw.AsSpan(32,16),plain,"AD02"u8);
   return JsonSerializer.Deserialize<Bundle>(plain);
  }finally{CryptographicOperations.ZeroMemory(key);CryptographicOperations.ZeroMemory(plain);}
 }
 static void CheckMaster(string dir,string pw){
  var path=Path.Combine(dir,"master.dat");
  if(File.Exists(path)){
   if(Unpack(File.ReadAllBytes(path),pw,Guid.Empty)!=Marker)throw new CryptographicException();
  }else if(Directory.Exists(dir)&&Directory.EnumerateFiles(dir,"*.vault").Any())throw new InvalidDataException();
 }
 static Bundle Gather(string dir,string pw){
  CheckMaster(dir,pw);
  string xml=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(Path.Combine(dir,"accounts.dat")),null,DataProtectionScope.CurrentUser));
  var secrets=new Dictionary<Guid,Entry>();
  foreach(var f in Directory.EnumerateFiles(dir,"*.vault")){
   Guid id=Guid.ParseExact(Path.GetFileNameWithoutExtension(f),"N");
   secrets.Add(id,Unpack(File.ReadAllBytes(f),pw,id));
  }
  return new Bundle(xml,secrets);
 }
 static string Restore(string dir,Bundle bundle,string pw){
  XElement xml=XElement.Parse(bundle.Xml);
  if(xml.Name!="accounts"||xml.Elements().Any(x=>x.Name!="account"||x.Attribute("hidden")==null||x.Attribute("name")==null))throw new InvalidDataException();
  var ids=xml.Elements().Select(x=>(Guid)x.Attribute("id")).ToArray();
  if(ids.Distinct().Count()!=ids.Length||bundle.Secrets.Keys.Except(ids).Any())throw new InvalidDataException();
  if(bundle.Secrets.Count>0&&pw.Trim().Length<6)throw new ApplicationException("恢复验证器记录需要至少 6 个字符的本机主密码。");
  string next=dir+".staging-"+Guid.NewGuid().ToString("N"),old=dir+".old-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
  Directory.CreateDirectory(next);
  foreach(var setting in new[]{"theme.txt","browser.txt"}){
   var path=Path.Combine(dir,setting);
   if(File.Exists(path))File.Copy(path,Path.Combine(next,setting));
  }
  File.WriteAllBytes(Path.Combine(next,"accounts.dat"),ProtectedData.Protect(Encoding.UTF8.GetBytes(bundle.Xml),null,DataProtectionScope.CurrentUser));
  if(bundle.Secrets.Count>0||File.Exists(Path.Combine(dir,"master.dat")))File.WriteAllBytes(Path.Combine(next,"master.dat"),Pack(Marker,pw,Guid.Empty));
  foreach(var pair in bundle.Secrets)File.WriteAllBytes(Path.Combine(next,pair.Key.ToString("N")+".vault"),Pack(pair.Value,pw,pair.Key));
  var verify=Gather(next,pw);
  if(verify.Xml!=bundle.Xml||verify.Secrets.Count!=bundle.Secrets.Count||bundle.Secrets.Any(x=>verify.Secrets[x.Key]!=x.Value))throw new InvalidDataException();
  bool existed=Directory.Exists(dir);
  if(existed)Directory.Move(dir,old);
  try{Directory.Move(next,dir);}catch{if(existed)Directory.Move(old,dir);throw;}
  return existed?old:"";
 }
 static int Transfer(bool restore){
  ApplicationConfiguration.Initialize();
  using var dialog=restore?(FileDialog)new OpenFileDialog():new SaveFileDialog{FileName="AccountDock-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".adbackup"};
  dialog.Filter="Account Dock 加密备份|*.adbackup";
  if(dialog.ShowDialog()!=DialogResult.OK)return 0;
  var dir=Path.GetFullPath(Data);
  string path=Path.GetFullPath(dialog.FileName);
  if(path.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||(!restore&&File.Exists(path))){
   MessageBox.Show("请选择 Data 目录以外的位置，导出时请使用新文件名。");return 0;
  }
  using var form=new Form{Text=restore?"恢复加密备份":"创建加密备份",ClientSize=new Size(540,375),Font=new Font("Microsoft YaHei UI",10),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
  void Add(Control c,int x,int y,int w,int h){c.SetBounds(x,y,w,h);form.Controls.Add(c);}
  bool current=File.Exists(Path.Combine(dir,"master.dat"));
  Add(new Label{Text=restore?"恢复会替换本机清单和验证器记录，原数据保留为加密副本。若是新电脑，请设置新的本机主密码（至少 6 位）。":"包含全部账号、订阅、网站、辅助邮箱和 2FA 密钥，不包含浏览器 登录状态。请设置独立备份密码（至少 12 位），遗失无法恢复。"},22,20,495,75);
  TextBox Field(string label,int y){Add(new Label{Text=label},22,y+3,168,32);var t=new TextBox{UseSystemPasswordChar=true};Add(t,196,y,315,30);return t;}
  var master=Field(current?"当前本机主密码":restore?"新本机主密码":"未设置本机主密码",100);
  master.Enabled=current||restore;
  var pass=Field("备份密码",149);
  var again=Field(restore?"确认新本机主密码":"确认备份密码",198);
  again.Enabled=!restore||!current;
  var hint=new Label{ForeColor=Color.Firebrick};Add(hint,22,242,495,62);
  var go=new Button{Text=restore?"检查并恢复":"创建备份"};Add(go,343,312,168,40);form.AcceptButton=go;
  bool done=false;
  go.Click+=delegate{
   try{
    if(!restore&&(pass.Text.Trim().Length<12||pass.Text!=again.Text||pass.Text==master.Text))throw new ApplicationException("请两次输入相同的独立备份密码，至少 12 个字符。");
    if(restore&&!current&&(master.Text!=again.Text||master.Text.Trim().Length<6))throw new ApplicationException("请两次输入相同的新本机主密码，至少 6 个字符。");
    go.Enabled=false;form.UseWaitCursor=true;hint.Text="正在验证，请稍候…";form.Refresh();
    if(restore){
     CheckMaster(dir,master.Text);
     if(new FileInfo(path).Length>64*1024*1024)throw new InvalidDataException();
     var bundle=OpenBundle(File.ReadAllBytes(path),pass.Text);
     int count=XElement.Parse(bundle.Xml).Elements().Count();
     if(MessageBox.Show(form,"将用备份中的 "+count+" 个账号和 "+bundle.Secrets.Count+" 条验证器记录替换当前数据。继续？","确认恢复",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     var prev=Restore(dir,bundle,master.Text);
     MessageBox.Show(form,"已恢复。"+(prev==""?"":"原数据保留在 "+prev));
    }else{
     var bundle=Gather(dir,master.Text);
     var encrypted=Seal(bundle,pass.Text);
     if(encrypted.Length>64*1024*1024)throw new InvalidDataException();
     if(OpenBundle(encrypted,pass.Text).Xml!=bundle.Xml)throw new InvalidDataException();
     using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){stream.Write(encrypted);stream.Flush(true);}
     MessageBox.Show(form,"已创建加密备份，含 "+bundle.Secrets.Count+" 条验证器记录。请将备份和密码分开保管。");
    }
    done=true;form.Close();
   }catch(ApplicationException ex){hint.Text=ex.Message;}
    catch(CryptographicException){hint.Text="密码不正确或数据无法解密。";}
    catch{hint.Text="无法完成操作，请检查文件、权限和磁盘空间。";}
    finally{if(!form.IsDisposed){go.Enabled=true;form.UseWaitCursor=false;}}
  };
  form.ShowDialog();return done?0:1;
 }
 static void CheckPortable(string temp,Guid id,string pw,Entry e){
  string dir=Path.Combine(temp,"migration");
  var b=new Bundle("<accounts><account name=\"Sample\" hidden=\"false\" id=\""+id+"\"/></accounts>",new(){{id,e}});
  var sealedData=Seal(b,pw);
  try{OpenBundle(sealedData,pw+"bad");throw new InvalidDataException();}catch(CryptographicException){}
  var loaded=OpenBundle(sealedData,pw);
  sealedData[^1]^=1;
  try{OpenBundle(sealedData,pw);throw new InvalidDataException();}catch(CryptographicException){}
  Restore(dir,loaded,pw+"new");
  if(Gather(dir,pw+"new").Secrets[id]!=e)throw new InvalidDataException();
  var backup=Path.Combine(dir,id.ToString("N")+".vault.bak");
  File.Copy(backup[..^4],backup);File.WriteAllText(Path.Combine(dir,"theme.txt"),"dark");
  try{Rekey(dir,"wrong",pw);throw new InvalidDataException();}catch(CryptographicException){}
  if(Rekey(dir,pw+"new",pw)!=""||Gather(dir,pw).Secrets[id]!=e||Unpack(File.ReadAllBytes(backup),pw,id)!=e||File.ReadAllText(Path.Combine(dir,"theme.txt"))!="dark")throw new InvalidDataException();
  try{CheckMaster(dir,pw+"new");throw new InvalidDataException();}catch(CryptographicException){}
  foreach(var path in Directory.GetFiles(dir))File.Delete(path);
  Directory.Delete(dir);
 }
 [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
 static uint clip;
 static long clearTime;
 static void CopyOtp(string value){
  if(value.Length!=6||!value.All(char.IsAsciiDigit))return;
  var obj=new DataObject();
  obj.SetText(value);
  obj.SetData("ExcludeClipboardContentFromMonitorProcessing",new MemoryStream(new byte[4]));
  Clipboard.SetDataObject(obj,true);
  clip=GetClipboardSequenceNumber();clearTime=Environment.TickCount64+15000;
 }
 static void CheckClip(){
  if(clip==0||Environment.TickCount64<clearTime)return;
  try{if(GetClipboardSequenceNumber()==clip)Clipboard.Clear();clip=0;}catch{if(Environment.TickCount64>clearTime+2000)clip=0;}
 }
}
