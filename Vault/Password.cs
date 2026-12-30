using System.Security.Cryptography;

sealed partial class Vault {
 static string Rekey(string dir,string current,string next){
  if(next.Trim().Length<6||current==next)throw new ApplicationException("请输入不同的新密码，至少 6 个字符。");
  if(!File.Exists(Path.Combine(dir,"master.dat")))throw new ApplicationException("请先在验证器中创建主密码。");
  CheckMaster(dir,current);
  var source=new DirectoryInfo(dir);
  if(source.Attributes.HasFlag(FileAttributes.ReparsePoint)||source.EnumerateDirectories().Any())
   throw new ApplicationException("Data 含链接或子目录，请先检查目录。");
  string stage=dir+".new-"+Guid.NewGuid().ToString("N");
  string old=dir+".previous-"+Guid.NewGuid().ToString("N");
  var files=source.GetFiles();
  Directory.CreateDirectory(stage);
  try{
   foreach(var f in files){
    if(f.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException();
    string dest=Path.Combine(stage,f.Name);
    string name=f.Name.ToLowerInvariant();
    if(name!="master.dat"&&!name.EndsWith(".vault")&&!name.EndsWith(".vault.bak")){
     f.CopyTo(dest);continue;
    }
    Guid key=name=="master.dat"?Guid.Empty:Guid.ParseExact(name.Split('.')[0],"N");
    var value=Unpack(File.ReadAllBytes(f.FullName),current,key);
    File.WriteAllBytes(dest,Pack(value,next,key));
    if(Unpack(File.ReadAllBytes(dest),next,key)!=value)throw new CryptographicException();
   }
   CheckMaster(stage,next);
   Directory.Move(dir,old);
   try{Directory.Move(stage,dir);}catch{Directory.Move(old,dir);throw;}
  }finally{
   if(Directory.Exists(stage))Directory.Delete(stage,true);
  }
  try{
   foreach(var f in files)File.Delete(Path.Combine(old,f.Name));
   Directory.Delete(old);return "";
  }catch{return old;}
 }
 static int ChangePassword(){
  ApplicationConfiguration.Initialize();
  var dir=Path.GetFullPath(Data);
  if(!File.Exists(Path.Combine(dir,"master.dat"))){MessageBox.Show("请先在「2FA 与辅助邮箱」中创建主密码。");return 1;}
  using var form=new Form{Text="修改本机主密码",ClientSize=new Size(530,355),Font=new Font("Microsoft YaHei UI",10),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
  TextBox Field(string label,int y){
   form.Controls.Add(new Label{Text=label,Bounds=new Rectangle(24,y,145,35)});
   var field=new TextBox{UseSystemPasswordChar=true,Bounds=new Rectangle(177,y,325,32)};
   form.Controls.Add(field);return field;
  }
  var current=Field("当前主密码",28);
  var next=Field("新主密码",82);
  var again=Field("确认新主密码",136);
  var hint=new Label{Text="至少 6 个字符。所有验证器记录将重新加密。请勿使用 Google 密码。已有导出备份的密码保持不变。",Bounds=new Rectangle(24,192,478,76)};
  var go=new Button{Text="确认修改",Bounds=new Rectangle(330,282,172,42)};
  form.Controls.AddRange([hint,go]);form.AcceptButton=go;
  go.Click+=delegate{
   try{
    if(next.Text!=again.Text)throw new ApplicationException("两次输入的新密码不一致。");
    go.Enabled=false;form.UseWaitCursor=true;hint.Text="正在重新加密和验证，请勿关闭程序…";form.Refresh();
    string left=Rekey(dir,current.Text,next.Text);
    MessageBox.Show(form,"主密码已修改。"+(left==""?"":"请妥善清理仍使用旧密码的目录 "+left));
    form.DialogResult=DialogResult.OK;
   }catch(ApplicationException e){hint.Text=e.Message;}
    catch(CryptographicException){hint.Text="当前主密码错误或记录无法解密。";}
    catch{hint.Text="修改失败，请检查 Data 目录、文件权限与剩余空间。";}
    finally{go.Enabled=true;form.UseWaitCursor=false;}
  };
  return form.ShowDialog()==DialogResult.OK?0:1;
 }
}
