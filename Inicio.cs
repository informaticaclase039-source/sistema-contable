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
 if(File.Exists(Path.Combine(home,"actualizacion.log")))File.Delete(Path.Combine(home,"actualizacion.log"));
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
 const string Url="https://github.com/informaticaclase039-source/sistema-contable/releases/";
 static byte[] Descargar(string ruta,int limite){
 var req=(System.Net.HttpWebRequest)System.Net.WebRequest.Create(Url+ruta);
 req.UserAgent="GALIA-Actualizador/1";req.Timeout=6000;req.ReadWriteTimeout=6000;
 var reloj=Stopwatch.StartNew();
 using(var response=req.GetResponse())
 using(var s=response.GetResponseStream())
 using(var datos=new MemoryStream()){
 if(response.ResponseUri.Scheme!="https")throw new IOException("Se requiere HTTPS");
 var buffer=new byte[16384];int n;
 while((n=s.Read(buffer,0,buffer.Length))>0){
 if(datos.Length+n>limite||reloj.ElapsedMilliseconds>20000)throw new IOException("Descarga cancelada");
 datos.Write(buffer,0,n);
 }
 return datos.ToArray();
 }
 }
 static Version Validar(string manifiesto,out string hash){
 string[] campos=manifiesto.Trim().Split('|');
 if(campos.Length!=3)throw new InvalidDataException("Formato de actualización");
 using(var rsa=new RSACryptoServiceProvider())
 using(var lector=new StreamReader(typeof(Inicio).Assembly.GetManifestResourceStream("clave-publica.txt"))){
 rsa.PersistKeyInCsp=false;
 rsa.ImportCspBlob(Convert.FromBase64String(lector.ReadToEnd()));
 byte[] datos=System.Text.Encoding.ASCII.GetBytes(campos[0]+"|"+campos[1]);
 if(!rsa.VerifyData(datos,"SHA256",Convert.FromBase64String(campos[2])))throw new InvalidDataException("Firma inválida");
 }
 hash=campos[1];return new Version(campos[0]);
 }
 static void Remoto(){
 System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
 string hash;
 Version nueva=Validar(System.Text.Encoding.ASCII.GetString(Descargar("latest/download/galia.txt",4096)),out hash);
 if(File.Exists(app)&&System.Reflection.AssemblyName.GetAssemblyName(app).Version>=nueva)return;
 byte[] bytes=Descargar("download/v"+nueva.ToString(3)+"/GALIA.exe",32*1024*1024);
 using(var sha=SHA256.Create())if(Convert.ToBase64String(sha.ComputeHash(bytes))!=hash)throw new InvalidDataException("Archivo incorrecto");
 try{
 File.WriteAllBytes(temp,bytes);
 if(Hash(temp)!=hash||System.Reflection.AssemblyName.GetAssemblyName(temp).Version!=nueva)throw new InvalidDataException("Versión incorrecta");
 Aplicar();
 }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}

