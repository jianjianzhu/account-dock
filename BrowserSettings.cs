using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;

partial class Lite {
 static string BrowserFile => Path.Combine(root,"browser.txt");
 static readonly string[] Applications = {
  @"Google\Chrome\Application\chrome.exe",
  @"Microsoft\Edge\Application\msedge.exe",
  @"BraveSoftware\Brave-Browser\Application\brave.exe"
 };
 static string DetectBrowser() =>
  (from relative in Applications
   from folder in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.LocalApplicationData}
   select Path.Combine(Environment.GetFolderPath(folder),relative)).FirstOrDefault(File.Exists);
 static string BrowserPath() => File.Exists(BrowserFile)?File.ReadAllText(BrowserFile):DetectBrowser();
 static bool Supported(string path) => !string.IsNullOrEmpty(path)&&Path.IsPathFullyQualified(path)
  && !path.StartsWith(@"\\") && Applications.Any(p=>string.Equals(Path.GetFileName(p),Path.GetFileName(path),StringComparison.OrdinalIgnoreCase))
  && File.Exists(path);
 static ProcessStartInfo Browser(Guid id,int service){
  var path=BrowserPath();
  if(!Supported(path))throw new IOException("未找到可用浏览器，请打开「浏览器设置」重新选择。");
  return LaunchCommand(path,id,service);
 }
 static ProcessStartInfo LaunchCommand(string exe,Guid id,int service){
  string kind=Path.GetFileNameWithoutExtension(exe).ToLowerInvariant();
  string folder=kind=="chrome"?profiles:Path.Combine(profiles,kind);
  string dir=Path.Combine(folder,id.ToString("N"));
  return new ProcessStartInfo(exe,"--user-data-dir=\""+dir+"\" --no-first-run --no-default-browser-check --new-window "+urls[service]){UseShellExecute=false};
 }
 void BrowserSettings(){
  var choice=MessageBox.Show(this,"当前路径\n"+(BrowserPath()??"未找到浏览器")+
   "\n\n是  ·  选择 Chrome、Edge 或 Brave 程序\n否  ·  恢复自动检测\n\n只选择可信程序。不同浏览器使用独立目录，需要分别登录。",
   "浏览器设置",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Information);
  if(choice==DialogResult.Cancel)return;
  if(choice==DialogResult.No){File.Delete(BrowserFile);return;}
  using var dialog=new OpenFileDialog{Title="选择浏览器",Filter="Chrome / Edge / Brave|chrome.exe;msedge.exe;brave.exe"};
  if(dialog.ShowDialog(this)!=DialogResult.OK)return;
  if(!Supported(dialog.FileName)){MessageBox.Show(this,"请选择本机 chrome.exe、msedge.exe 或 brave.exe。");return;}
  Directory.CreateDirectory(root);
  var tmp=BrowserFile+"."+Guid.NewGuid().ToString("N");
  File.WriteAllText(tmp,dialog.FileName);
  File.Move(tmp,BrowserFile,true);
 }
}
