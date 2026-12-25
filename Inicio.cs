using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Security.Cryptography;
using System.Windows.Forms;

class Inicio {
 static string home=AppDomain.CurrentDomain.BaseDirectory;
 static string app=Path.Combine(home,"GALIA.App.exe");
 static string temp=Path.Combine(home,"GALIA.Nueva.exe");
 static string estado=Path.Combine(home,"version.local");
 static string q(string v){return "\""+v+"\"";}
 static void Ejecutar(string exe,string args){
 var info=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=home};
 using(var proceso=Process.Start(info)){
 if(!proceso.WaitForExit(45000)){proceso.Kill();throw new Exception("Tiempo agotado en "+exe);}
 if(proceso.ExitCode!=0)throw new Exception("Falló "+exe+" ("+proceso.ExitCode+")");
 }
 }
 static string Hash(string archivo){
 using(var sha=SHA256.Create())using(var entrada=File.OpenRead(archivo))return Convert.ToBase64String(sha.ComputeHash(entrada));
 }
 static void Aplicar(){
 Ejecutar(temp,"prueba");
 if(File.Exists(app))File.Replace(temp,app,app+".anterior");else File.Move(temp,app);
 }
 static void Local(string dir){
 string cs=Path.Combine(dir,"GALIA.cs"),ico=Path.Combine(dir,"GALIA.ico");
 string id=Hash(cs)+Hash(ico);
 if(File.Exists(estado)&&File.Exists(app)&&File.ReadAllText(estado)==id+Hash(app))return;
 string csc=Path.Combine(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(),"csc.exe");
 Ejecutar(csc,"/nologo /target:winexe /win32icon:"+q(ico)+" /out:"+q(temp)+" "+q(cs));
 if(id!=Hash(cs)+Hash(ico))throw new Exception("El proyecto cambió durante la compilación.");
 Aplicar();
 File.WriteAllText(estado,id+Hash(app));
 }
 static bool Actualizar(){
 try{
 using(var l=File.Open(Path.Combine(home,"actualizando.lock"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
 string dev=Path.Combine(home,"proyecto.local");
 if(File.Exists(dev))Local(File.ReadAllText(dev).Trim());
 else Remoto();
 }
 return true;
 }catch(Exception e){
 try{File.WriteAllText(Path.Combine(home,"actualizacion.log"),DateTime.Now+" "+e.Message);}catch{}
 return false;
 }
 }
 [STAThread] static int Main(string[] args){
 bool ok=Actualizar();
 if(args.Length==1&&args[0]=="comprobar")return ok?0:1;
 try{
 using(var p=Process.Start(app)){p.WaitForExit();}
 if(File.Exists(Path.Combine(home,"proyecto.local")))Actualizar();
 return 0;
 }catch(Exception e){MessageBox.Show(e.Message,"GALIA");return 2;}
 }
 static void Remoto(){}
}
