using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Xml.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
partial class Lite {
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int mode);
 static bool FocusExisting(){
  foreach(var p in Process.GetProcessesByName("AccountDock")){
   if(p.Id!=Process.GetCurrentProcess().Id&&p.MainWindowHandle!=IntPtr.Zero&&p.MainModule.FileName==Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AccountDock.exe")){
    ShowWindow(p.MainWindowHandle,9);SetForegroundWindow(p.MainWindowHandle);return true;
   }
  }
  return false;
 }
 public class Input{ public string op{get;set;} public string id{get;set;} public int service{get;set;} }
 public static object Dispatch(Input req){
  if(req.op=="manage"){
   if(!FocusExisting())Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AccountDock.exe"));
   return new{ok=true};
  }
  var rows=(File.Exists(file)?Read():new XElement("accounts")).Elements("account").Where(a=>!Flag(a,"hidden")).ToArray();
  if(req.op=="list")return new{ok=true,items=rows.OrderByDescending(a=>Flag(a,"fav")).ThenBy(a=>V(a,"name")).Select(a=>new{id=V(a,"id"),name=V(a,"name"),email=V(a,"email"),group=V(a,"group"),fav=Flag(a,"fav"),sites=Summary(a),tags=V(a,"tags"),state=StateOf(a),plans=Plans(a),soon=a.Elements("plan").Any(Soon),score=Score(a)}).ToArray()};
  if((req.op!="open"&&req.op!="vault")||req.service<0||req.service>=urls.Length)return new{ok=false};
  var row=rows.SingleOrDefault(a=>V(a,"id")==req.id);
  if(row==null)return new{ok=false};
  if(req.op=="vault"){OpenVault(row);return new{ok=true};}
  Process.Start(Browser((Guid)row.Attribute("id"),req.service));return new{ok=true};
 }
}
class Bridge{
 public static int Main(string[] args){
  if(args.Length==0||args[0]!="chrome-extension://jmpbndkfeomeppgnaaibiblkeponmfek/")return 2;
  var json=new JavaScriptSerializer();object response;
  try{
   using(var r=new BinaryReader(Console.OpenStandardInput())){
    int size=r.ReadInt32();if(size<1||size>2048)return 3;
    var buf=r.ReadBytes(size);if(buf.Length!=size)return 4;
    response=Lite.Dispatch(json.Deserialize<Lite.Input>(Encoding.UTF8.GetString(buf)));
   }
  }catch{response=new{ok=false};}
  using(var output=new BinaryWriter(Console.OpenStandardOutput())){
   var b=Encoding.UTF8.GetBytes(json.Serialize(response));output.Write(b.Length);output.Write(b);
  }
  return 0;
 }
}
