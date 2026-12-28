using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Printing;
using System.Xml.Serialization;
using System.Globalization;

[assembly:System.Reflection.AssemblyVersion("0.2.19.0")] public class Item {
 public string Codigo,Producto;
 public int Stock,Tasa;
 public decimal Costo,Precio;
}
public class Linea {
 public string Cuenta;
 public decimal Debe,Haber;
}
public class Pago {
 public int Nº;
 public DateTime Fecha;
 public string Cliente,Tipo,Medio;
 public decimal Monto;
}
public class MovimientoStock {
 public string Codigo,Producto,Motivo,Usuario;
 public int Cambio,Saldo;
 public decimal Costo;
 public MovimientoStock(){}
 public MovimientoStock(Item i,int cambio,int saldo,string motivo,string usuario){
 Codigo=i.Codigo;Producto=i.Producto;Cambio=cambio;Saldo=saldo;Costo=i.Costo;Motivo=motivo;Usuario=usuario;
 }
}
public class Operacion {
 public List<MovimientoStock> Existencias=new List<MovimientoStock>();
 public string Cliente="",Medio="";
 public decimal Credito,Abono;
 public int VentaOrigen;
 public DateTime Fecha=DateTime.Now;
 public string Concepto,Detalle="";
 public List<Linea> Diario=new List<Linea>();
 public void Mover(string cuenta,decimal valor){
 if(valor!=0) Diario.Add(new Linea{Cuenta=cuenta,Debe=Math.Max(valor,0),Haber=Math.Max(-valor,0)});
 }
}
public class Usuario {
 public string Nombre;
 public bool Administrador,Desactivado;
 public byte[] Sal,Huella;
 public byte[] Recuperacion;
 public static string CodigoNuevo(){
 var bytes=new byte[20];
 using(var rng=System.Security.Cryptography.RandomNumberGenerator.Create())rng.GetBytes(bytes);
 string valor=BitConverter.ToString(bytes).Replace("-","");
 return string.Join("-",Enumerable.Range(0,5).Select(i=>valor.Substring(i*8,8)));
 }
 public static byte[] HuellaCodigo(string codigo){
 string limpio=codigo.Trim().Replace("-","").Replace(" ","").ToUpperInvariant();
 if(!System.Text.RegularExpressions.Regex.IsMatch(limpio,@"\A[A-F0-9]{40}\z"))return null;
 using(var sha=System.Security.Cryptography.SHA256.Create())return sha.ComputeHash(System.Text.Encoding.ASCII.GetBytes(limpio));
 }
 public bool AceptaCodigo(byte[] valor){
 if(Desactivado||Recuperacion==null||valor==null||valor.Length!=Recuperacion.Length)return false;
 int diferencia=0;
 for(int i=0;i<valor.Length;i++)diferencia|=Recuperacion[i]^valor[i];
 return diferencia==0;
 }
 static byte[] Derivar(string clave,byte[] sal){
 using(var k=new System.Security.Cryptography.Rfc2898DeriveBytes(clave,sal,600000,System.Security.Cryptography.HashAlgorithmName.SHA256))return k.GetBytes(32);
 }
 public static Usuario Crear(string nombre,string clave,bool admin){
 if(string.IsNullOrWhiteSpace(nombre)||string.IsNullOrWhiteSpace(clave)||clave.Length<10)throw new Exception("Ingrese un usuario y una contraseña de al menos 10 caracteres.");
 var u=new Usuario{Nombre=nombre.Trim(),Administrador=admin,Sal=new byte[16]};
 using(var rng=System.Security.Cryptography.RandomNumberGenerator.Create())rng.GetBytes(u.Sal);
 u.Huella=Derivar(clave,u.Sal);return u;
 }
 public bool Verificar(string clave){
 var prueba=Derivar(clave,Sal);
 if(Huella.Length!=prueba.Length)return false;
 int diferencia=0;
 for(int i=0;i<prueba.Length;i++)diferencia|=prueba[i]^Huella[i];
 return diferencia==0;
 }
}
public class Contacto{
 public string Nombre="",RTN="",Telefono="",Correo="",Ciudad="",Direccion="";
 public bool Coincide(string texto){
 return new[]{Nombre,RTN,Telefono,Correo,Ciudad,Direccion}.Any(v=>(v??"").IndexOf(texto,StringComparison.OrdinalIgnoreCase)>=0);
 }
}
public class Tarea {
 public string Id=Guid.NewGuid().ToString(),Tipo,Detalle,Contacto,Producto,Estado="Pendiente";
 public DateTime Fecha;
 public int Unidades;
 public decimal Importe;
}
public class Datos {
 public List<Tarea> Tareas=new List<Tarea>();
 public string Rubro="",Herramientas;
 public List<Contacto> Clientes=new List<Contacto>(),Proveedores=new List<Contacto>();
 public List<Contacto> Directorio(bool proveedores){return proveedores?Proveedores:Clientes;}
 public void GuardarContacto(bool proveedor,Contacto anterior,Contacto nuevo){
 var lista=Directorio(proveedor);
 if(string.IsNullOrWhiteSpace(nuevo.Nombre))throw new Exception("Ingrese el nombre.");
 if(nuevo.RTN!=""&&!System.Text.RegularExpressions.Regex.IsMatch(nuevo.RTN,@"\A[0-9]{14}\z"))throw new Exception("El RTN debe tener 14 dígitos o quedar vacío.");
 if(nuevo.RTN!=""&&lista.Any(x=>x!=anterior&&x.RTN==nuevo.RTN))throw new Exception("Ya existe un registro con ese RTN.");
 if(anterior==null)lista.Add(nuevo);else lista[lista.IndexOf(anterior)]=nuevo;
 }
 public List<Usuario> Usuarios=new List<Usuario>();
 public Usuario Buscar(string nombre){return Usuarios.FirstOrDefault(u=>string.Equals(u.Nombre,nombre.Trim(),StringComparison.OrdinalIgnoreCase));}
 public string Empresa="",RTN="",Ciudad="",Telefono="";
 public List<Item> Items=new List<Item>();
 public List<Operacion> Movimientos=new List<Operacion>();
 public static decimal Imp(Item i,int n){return Math.Round(i.Precio*n*i.Tasa/100,2,MidpointRounding.AwayFromZero);}
 public static string Texto(Item i,int n){
 return i.Producto+"\n"+n+" x "+i.Precio.ToString("N2")+"   ISV "+(i.Tasa==0?"exento":i.Tasa+"%")+" L "+Imp(i,n).ToString("N2")+"\n";
 }
 public void Registrar(Operacion o){
 if(o.Diario.Count<2 || o.Diario.Sum(x=>x.Debe-x.Haber)!=0)throw new Exception("Revise los importes del asiento.");
 Movimientos.Add(o);
 }
 public decimal Saldo(int numero){
 var venta=Movimientos[numero-1];
 return venta.Credito-Movimientos.Where(x=>x.VentaOrigen==numero).Sum(x=>x.Abono);
 }
 public void Cobrar(int numero,decimal monto,string medio){
 var venta=Movimientos[numero-1];
 decimal saldo=Saldo(numero);
 if(monto<=0||monto!=Math.Round(monto,2)||monto>saldo||venta.Credito<=0)throw new Exception("Revise el monto. Saldo pendiente L "+saldo.ToString("N2"));
 if(medio!="Efectivo"&&medio!="Transferencia")throw new Exception("Seleccione el medio de pago.");
 var o=new Operacion{Concepto="Cobranza · Venta #"+numero+" · "+venta.Cliente,Cliente=venta.Cliente,Abono=monto,VentaOrigen=numero,Medio=medio};
 o.Detalle=Empresa+"\nRTN "+RTN+"\nRECIBO DE COBRO\nVenta #"+numero+"\nCliente "+o.Cliente+"\n"+medio+" L "+monto.ToString("N2")+"\nSaldo pendiente L "+(saldo-monto).ToString("N2");
 o.Mover(medio=="Efectivo"?"Caja":"Bancos",monto);o.Mover("Cuentas por cobrar",-monto);Registrar(o);
 }
 public static DateTime InicioPeriodo(DateTime fecha,int periodo){
 if(periodo==0)return fecha.Date;
 return new DateTime(fecha.Year,periodo==1?fecha.Month:periodo==2?1+3*((fecha.Month-1)/3):1,1);
 }
 public static DateTime FinPeriodo(DateTime inicio,int periodo){
 return periodo==0?inicio.AddDays(1):inicio.AddMonths(periodo==1?1:periodo==2?3:12);
 }
 public List<Pago> Cobros(DateTime fecha,int periodo){
 var inicio=InicioPeriodo(fecha,periodo);var fin=FinPeriodo(inicio,periodo);
 var pagos=new List<Pago>();
 for(int k=0;k<Movimientos.Count;k++){
 var o=Movimientos[k];if(o.Fecha<inicio||o.Fecha>=fin)continue;
 bool abono=o.Abono>0;
 if(!abono&&(o.Concepto!="Venta de contado"||string.IsNullOrEmpty(o.Detalle)))continue;
 var monto=abono?o.Abono:o.Diario.Where(l=>l.Cuenta=="Caja").Sum(l=>l.Debe);
 if(monto>0)pagos.Add(new Pago{Nº=k+1,Fecha=o.Fecha,Cliente=abono?o.Cliente:"Venta de contado",Tipo=abono?"Cobranza #"+o.VentaOrigen:"Contado",Medio=abono?o.Medio:"Efectivo",Monto=monto});
 }
 return pagos.OrderBy(p=>p.Fecha).ToList();
 }
 public void AjustarStock(string codigo,int unidades,bool entrada,string motivo,string usuario,int reservado=0){
 var i=Items.Single(x=>x.Codigo==codigo);
 if(unidades<=0||string.IsNullOrWhiteSpace(motivo))throw new Exception("Indique unidades positivas y el motivo.");
 if(!entrada&&unidades>i.Stock-reservado)throw new Exception("Existencia insuficiente. Disponible: "+i.Stock);
 int cambio=entrada?unidades:-unidades;
 int saldo=checked(i.Stock+cambio);
 var o=new Operacion{Concepto=(entrada?"Entrada":"Salida")+" · "+unidades+" × "+i.Producto+" · "+motivo};
 o.Existencias.Add(new MovimientoStock(i,cambio,saldo,motivo,usuario));
 o.Mover("Inventario",cambio*i.Costo);
 o.Mover(entrada?"Sobrantes de inventario":"Pérdidas de inventario",-cambio*i.Costo);
 Registrar(o);i.Stock=saldo;
 }
 public void Venta(Dictionary<string,int> cesta,Contacto cliente=null,string usuario=""){
 var o=new Operacion{Concepto="Venta de contado",Detalle=Empresa+"\nRTN "+RTN+"\n"};
 decimal baseV=0,isv=0,costo=0;
 foreach(var par in cesta){
 var i=Items.Single(x=>x.Codigo==par.Key);
 int n=par.Value;
 if(n<=0||i.Stock<n)throw new Exception("Existencia insuficiente para "+i.Producto);
 baseV+=n*i.Precio; isv+=Imp(i,n); costo+=n*i.Costo;
 o.Existencias.Add(new MovimientoStock(i,-n,i.Stock-n,cliente==null?"Venta de contado":"Venta a crédito",usuario));
 o.Detalle+=Texto(i,n);
 }
 o.Detalle+="Subtotal L "+baseV.ToString("N2")+"\nISV L "+isv.ToString("N2")+"\nTOTAL L "+(baseV+isv).ToString("N2");
 if(cliente!=null){
 o.Cliente=cliente.Nombre+(string.IsNullOrWhiteSpace(cliente.RTN)?"":" · "+cliente.RTN);
 o.Credito=baseV+isv;o.Concepto="Venta a crédito · "+o.Cliente;
 o.Detalle="VENTA A CRÉDITO\nCliente "+o.Cliente+"\n"+o.Detalle;
 }
 o.Mover(cliente==null?"Caja":"Cuentas por cobrar",baseV+isv); o.Mover("Ventas",-baseV); o.Mover("ISV por pagar",-isv);
 o.Mover("Costo de ventas",costo);o.Mover("Inventario",-costo);
 Registrar(o);
 foreach(var par in cesta)Items.Single(x=>x.Codigo==par.Key).Stock-=par.Value;
 }
 static XmlSerializer xml=new XmlSerializer(typeof(Datos));
 public static Datos Leer(string file){using(var s=File.OpenRead(file))return (Datos)xml.Deserialize(s);}
 public void Guardar(string file){
 using(var s=File.Create(file+".tmp")){xml.Serialize(s,this);s.Flush(true);}
 if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
 }
}
class App:Form {
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CeibaHN","Datos");
 static string file=Path.Combine(dir,"libros.xml");
 Datos d;
 Dictionary<string,int> cesta=new Dictionary<string,int>();
 class Modulos:TabControl{
 public override Rectangle DisplayRectangle{get{return ClientRectangle;}}
 protected override void WndProc(ref Message m){
 if(m.Msg==0x1328&&!DesignMode){m.Result=(IntPtr)1;return;}
 base.WndProc(ref m);
 }
 }
 Panel lateral; Button perfil;
 Label caja,valorStock,titulo,contador;
 TextBox filtro;
 static Color azul=Color.FromArgb(16,32,57),fondo=Color.FromArgb(240,244,249),gris=Color.FromArgb(77,98,122);
 static Label TextoUI(Control padre,string texto,int x,int y,int w,int h,float size,Color color,bool negrita=false){
 var l=new Label{Text=texto,Left=x,Top=y,Width=w,Height=h,AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",size,negrita?FontStyle.Bold:FontStyle.Regular),ForeColor=color};
 padre.Controls.Add(l);return l;
 }
 Label importe,impuesto; void PuntoVenta(FlowLayoutPanel barra,TextBox cantidad){
 var pagina=barra.Parent;
 var botones=barra.Controls.OfType<Button>().ToArray();
 var entrada=new Panel{Dock=DockStyle.Top,Height=104,BackColor=Color.White};
 var pie=new Panel{Dock=DockStyle.Bottom,Height=114,BackColor=azul};
 var lista=new Panel{Dock=DockStyle.Top,Height=58,BackColor=fondo};
 pie.Paint+=(s,e)=>{
 using(var acento=new SolidBrush(Color.FromArgb(66,222,189)))e.Graphics.FillRectangle(acento,0,Px(20),Px(4),Px(74));
 };
 carrito.DataBindingComplete+=(s,e)=>{
 if(carrito.Columns.Count!=6)return;
 carrito.Columns[0].HeaderText="Código";
 int[] anchos={95,193,94,95,80,104};
 for(int j=0;j<6;j++){
 var col=carrito.Columns[j];col.FillWeight=anchos[j];
 if(j>=3)col.DefaultCellStyle.Format="N2";
 }
 carrito.Columns[5].DefaultCellStyle.ForeColor=verde;
 };

 carrito.Paint+=(s,e)=>{
 if(carrito.Rows.Count!=0||carrito.Height<Px(112))return;
 int centro=(carrito.Height+carrito.ColumnHeadersHeight)/2;
 var formato=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter;
 if(carrito.Height>=Px(175)){
 using(var glifo=new Font("Segoe MDL2 Assets",23))
 TextRenderer.DrawText(e.Graphics,"\uE7BF",glifo,new Rectangle(0,centro-Px(52),carrito.Width,Px(40)),verde,formato);
 }
 using(var letra=new Font("Segoe UI",12,FontStyle.Bold))
 TextRenderer.DrawText(e.Graphics,"Carrito vacío",letra,new Rectangle(0,centro-Px(9),carrito.Width,Px(26)),azul,formato);
 TextRenderer.DrawText(e.Graphics,"Escanea un producto o escribe su código y presiona Enter.",fuente,new Rectangle(0,centro+Px(16),carrito.Width,Px(24)),gris,formato);
 };
 carrito.Resize+=(s,e)=>carrito.Invalidate();
 TextoUI(lista,"Detalle de venta",0,8,210,40,13,azul,true);
 var imprimir=botones[4];imprimir.AutoSize=false;lista.Controls.Add(imprimir);imprimir.Padding=Padding.Empty;imprimir.SetBounds(lista.Width-206,9,206,39);
 imprimir.Anchor=AnchorStyles.Right|AnchorStyles.Top;imprimir.BackColor=Color.FromArgb(221,241,240);imprimir.ForeColor=verde;
 lista.Controls.Add(imprimir);
 cantidad.TextAlign=HorizontalAlignment.Center;botones[0].Text="+  Agregar";botones[1].Text="−  Quitar línea";var fila=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Padding=new Padding(13,10,13,10)};
 fila.RowStyles.Add(new RowStyle(SizeType.Percent,100));fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
 foreach(int ancho in new[]{100,114,140})fila.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,ancho));
 entrada.Controls.Add(fila);
 for(int i=0;i<2;i++){
 var campo=i==0?scan:cantidad;
 var grupo=new Panel{Dock=DockStyle.Fill,Margin=new Padding(6,0,6,0)};
 var etiqueta=TextoUI(grupo,i==0?"Código de barras":"Cantidad",0,0,150,27,10,gris,true);
 var marco=new Panel{Dock=DockStyle.Top,Height=41,Padding=new Padding(10,8,8,4),BackColor=fondo};
 campo.AccessibleName=etiqueta.Text;campo.Font=new Font("Segoe UI",13);campo.BorderStyle=BorderStyle.None;
 campo.BackColor=fondo;campo.Dock=DockStyle.Fill;
 campo.Enter+=(s,e)=>marco.BackColor=campo.BackColor=Color.FromArgb(218,246,239);
 campo.Leave+=(s,e)=>marco.BackColor=campo.BackColor=fondo;
 marco.Controls.Add(campo);grupo.Controls.Add(marco);etiqueta.Dock=DockStyle.Top;etiqueta.SendToBack();
 fila.Controls.Add(grupo,i,0);
 var btn=botones[i];btn.AutoSize=false;btn.Dock=DockStyle.Fill;btn.Margin=new Padding(5,27,5,16);
 btn.Padding=Padding.Empty;fila.Controls.Add(btn,i+2,0);
 }
 botones[1].BackColor=Color.FromArgb(255,237,236);botones[1].ForeColor=Color.FromArgb(163,47,45);
 TextoUI(pie,"TOTAL A COBRAR",20,13,240,22,9,Color.FromArgb(122,230,207),true);
 importe=TextoUI(pie,"",18,34,255,40,19,Color.White,true);
 impuesto=TextoUI(pie,"",21,76,260,22,10,Color.LightSteelBlue);
 total.Visible=false;pie.Controls.Add(total);
 for(int i=2;i<=3;i++){
 var b=botones[i];b.AutoSize=false;pie.Controls.Add(b);b.SetBounds(pie.Width-(i==2?198:389),31,178,52);
 b.Padding=Padding.Empty;b.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 if(i==3){b.BackColor=Color.FromArgb(38,68,96);b.FlatAppearance.BorderSize=1;b.FlatAppearance.BorderColor=Color.FromArgb(98,141,168);}
 pie.Controls.Add(b);
 }
 pagina.Controls.Remove(barra);barra.Dispose();
 pagina.Controls.Add(lista);pagina.Controls.Add(entrada);pagina.Controls.Add(pie);
 }
 void Cabecera(Usuario usuario){
 BackColor=fondo;ForeColor=azul;
 lateral=new Panel{Dock=DockStyle.Left,Width=185,BackColor=azul};
 var logo=new Panel{Width=185,Height=76,BackColor=azul};
 logo.Paint+=(s,e)=>{
 var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 g.ScaleTransform(escalaUI,escalaUI);g.TranslateTransform(-5,-8);g.ScaleTransform(.69f,.69f);DibujarMarca(g);
 };
 lateral.Controls.Add(logo);
 TextoUI(logo,"GALIA",57,14,123,31,17,Color.White,true);
 TextoUI(logo,"CONTABILIDAD",60,45,122,16,8,Color.FromArgb(113,228,208),true);
 logo.SendToBack();
 lateral.Controls.Add(new Panel{Left=18,Top=76,Width=149,Height=1,BackColor=Color.FromArgb(51,75,99)});
 TextoUI(lateral,"EMPRESA",17,86,155,20,8,Color.LightSteelBlue,true);
 resumen=TextoUI(lateral,"",16,105,155,30,12,Color.White,true);
 string persona=usuario==null?"Administrador":usuario.Nombre;
 string rol=usuario==null||usuario.Administrador?"Administrador":"Operador";
 perfil=new Button{Name="perfilUsuario",AccessibleName="Configuración de "+persona,AccessibleDescription=rol,Dock=DockStyle.Bottom,Height=94,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,TabIndex=20};
 perfil.FlatAppearance.BorderSize=0;
 perfil.FlatAppearance.MouseOverBackColor=Color.FromArgb(28,67,87);
 lateral.Controls.Add(perfil);
 perfil.Click+=(s,e)=>tabs.SelectedIndex=tabs.TabCount-1;
 perfil.Paint+=(s,e)=>{
 var g=e.Graphics;
 bool activo=tabs.SelectedIndex==tabs.TabCount-1;
 var menta=Color.FromArgb(113,237,209);
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var borde=new SolidBrush(activo?menta:Color.FromArgb(51,75,99))){
 g.FillRectangle(borde,0,0,perfil.Width,Px(1));
 if(activo)g.FillRectangle(borde,0,0,Px(4),perfil.Height);
 }
 var avatar=new Rectangle(Px(12),Px(12),Px(36),Px(36));
 using(var pincel=new SolidBrush(verde))g.FillEllipse(pincel,avatar);
 var estilo=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
 using(var letra=new Font("Segoe UI",11,FontStyle.Bold))
 using(var nombre=new Font("Segoe UI",10,FontStyle.Bold))
 using(var detalle=new Font("Segoe UI",9))
 using(var icono=new Font("Segoe MDL2 Assets",11)){
 TextRenderer.DrawText(g,string.IsNullOrWhiteSpace(persona)?"G":StringInfo.GetNextTextElement(persona).ToUpperInvariant(),letra,avatar,Color.White,estilo|TextFormatFlags.HorizontalCenter);
 TextRenderer.DrawText(g,persona,nombre,new Rectangle(Px(53),Px(8),Px(126),Px(23)),Color.White,estilo);
 TextRenderer.DrawText(g,rol,detalle,new Rectangle(Px(53),Px(30),Px(126),Px(21)),Color.LightSteelBlue,estilo);
 TextRenderer.DrawText(g,"\uE713",icono,new Rectangle(Px(12),Px(55),Px(36),Px(30)),menta,estilo|TextFormatFlags.HorizontalCenter);
 TextRenderer.DrawText(g,"Configuración",nombre,new Rectangle(Px(53),Px(55),Px(130),Px(30)),menta,estilo);
 }
 };
 var cab=new Panel{Dock=DockStyle.Top,Height=78,BackColor=Color.White};
 cab.Controls.Add(new Panel{Dock=DockStyle.Bottom,Height=1,BackColor=Color.FromArgb(221,229,237)});
 TextoUI(cab,"GALIA   /   "+(string.IsNullOrWhiteSpace(d.Rubro)?"CONTABILIDAD":d.Rubro.ToUpperInvariant()),24,9,316,20,8,verde,true).BackColor=Color.Transparent;
 titulo=TextoUI(cab,"",21,25,330,42,17,azul,true);titulo.BackColor=Color.Transparent;
 for(int i=0;i<2;i++){
 var tarjeta=new Panel{Left=cab.Width-360+i*174,Top=10,Width=164,Height=56,BackColor=fondo,Anchor=AnchorStyles.Top|AnchorStyles.Right};
 cab.Controls.Add(tarjeta);
 var acento=i==0?verde:gris;
 tarjeta.Controls.Add(new Panel{Dock=DockStyle.Left,Width=3,BackColor=acento});
 TextoUI(tarjeta,i==0?"CAJA":"INVENTARIO",12,6,146,18,8,acento,true);
 var valor=TextoUI(tarjeta,"",10,21,152,29,12,azul,true);
 if(i==0){caja=valor;if(d.Herramientas!=null&&!d.Herramientas.Split(',').Contains("Inventario"))tarjeta.Left+=174;}else{
 valorStock=valor;
 if(d.Herramientas!=null&&!d.Herramientas.Split(',').Contains("Inventario"))tarjeta.Visible=false;
 }
 }
 Controls.Add(cab);Controls.Add(lateral);
 }
 class EstiloSector{
 public string Titulo,Icono;
 public int[] Prioridad;
 public EstiloSector(string titulo,string icono,params int[] prioridad){Titulo=titulo;Icono=icono;Prioridad=prioridad;}
 }
 static readonly Dictionary<string,EstiloSector> portadas=new Dictionary<string,EstiloSector>{
 {"tienda",new EstiloSector("Punto de venta","\uE7BF",0,13,14)},
 {"distribucion",new EstiloSector("Despacho y cartera","\uE7B8",12,14,13)},
 {"cocina",new EstiloSector("Sala y cocina","\uED56",7,10,0)},
 {"reservas",new EstiloSector("Disponibilidad y reservas","\uE787",7,15,4)},
 {"servicios",new EstiloSector("Agenda de proyectos","\uE821",8,6,15)},
 {"salud",new EstiloSector("Agenda de atención","\uE95E",6,4,2)},
 {"belleza",new EstiloSector("Agenda del salón","\uE8C6",6,0,11)},
 {"obras",new EstiloSector("Control de obras","\uE90F",8,15,11)},
 {"industria",new EstiloSector("Planta y suministros","\uE713",10,13,11)},
 {"campo",new EstiloSector("Producción en campo","\uE81E",10,16,11)},
 {"taller",new EstiloSector("Recepción de taller","\uE90F",9,16,15)},
 {"rutas",new EstiloSector("Rutas y flota","\uE804",12,16,4)},
 {"formacion",new EstiloSector("Actividades y agenda","\uE716",6,8,4)},
 {"general",new EstiloSector("Resumen de actividad","\uE80F",0,1,2)}
 };
 static readonly string[] simbolos={"\uE7BF","\uE7B8","\uE8A5","\uE9D2","\uE716","\uE7C1","\uE787","\uE823","\uE821","\uE90F","\uE713","\uE8CC","\uE804","\uE7BA","\uE8C7","\uE8A1","\uE90F"};
 string Indicador(int i){
 switch(i){
 case 0:return d.Movimientos.Count(o=>o.Fecha.Date==DateTime.Today&&(o.Concepto=="Venta de contado"||o.Credito>0))+" ventas hoy";
 case 1:return d.Items.Count+" productos";
 case 2:return d.Movimientos.Count(o=>o.Fecha.Date==DateTime.Today)+" asientos hoy";
 case 3:return d.Movimientos.SelectMany(o=>o.Diario).Select(l=>l.Cuenta).Distinct(StringComparer.OrdinalIgnoreCase).Count()+" cuentas";
 case 4:return d.Clientes.Count+" clientes";
 case 5:return d.Proveedores.Count+" proveedores";
 case 13:return d.Items.Count(x=>x.Stock<=0)+" sin stock";
 case 14:return "L "+d.Movimientos.Select((o,k)=>o.Credito>0?d.Saldo(k+1):0).Sum().ToString("N2");
 default:int cantidad=d.Tareas.Count(t=>t.Tipo==herramientas[i]&&t.Estado=="Pendiente");return cantidad+(cantidad==1?" pendiente":" pendientes");
 }
 }
 void InicioSector(){
 if(string.IsNullOrWhiteSpace(d.Rubro))return;
 var estilo=portadas[Tema(d.Rubro).Sector];
 var visibles=estilo.Prioridad.Concat(Enumerable.Range(0,herramientas.Length)).Distinct()
 .Where(i=>tabs.TabPages.Cast<TabPage>().Any(p=>p.Text==paginas[i])).ToArray();
 var inicio=new TabPage("Inicio"){BackColor=fondo,Padding=new Padding(22,18,22,18)};
 var anteriores=tabs.TabPages.Cast<TabPage>().ToArray();
 tabs.TabPages.Clear();tabs.TabPages.Add(inicio);tabs.TabPages.AddRange(anteriores);
 var lienzo=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=4,BackColor=fondo};
 inicio.Controls.Add(lienzo);
 for(int i=0;i<3;i++)lienzo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.33f));
 foreach(int alto in new[]{100,118,44})lienzo.RowStyles.Add(new RowStyle(SizeType.Absolute,alto));
 lienzo.RowStyles.Add(new RowStyle(SizeType.Percent,100));
 var banda=new Panel{Dock=DockStyle.Fill,BackColor=verde,Margin=new Padding(5,0,5,10)};
 lienzo.Controls.Add(banda,0,0);lienzo.SetColumnSpan(banda,3);
 banda.Paint+=(s,e)=>{
 var g=e.Graphics;
 using(var brocha=new System.Drawing.Drawing2D.LinearGradientBrush(banda.ClientRectangle,verde,azul,0f))
 g.FillRectangle(brocha,banda.ClientRectangle);
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var pluma=new Pen(Color.FromArgb(40,Color.White),2))
 for(int r=45;r<=155;r+=18)g.DrawEllipse(pluma,banda.Width-Px(69+r),Px(45-r),Px(2*r),Px(2*r));
 };
 var sello=TextoUI(banda,estilo.Icono,18,0,54,88,25,Color.White);sello.Font=new Font("Segoe MDL2 Assets",25);sello.BackColor=Color.Transparent;
 TextoUI(banda,estilo.Titulo,78,11,445,37,18,Color.White,true).BackColor=Color.Transparent;
 TextoUI(banda,d.Rubro+"   /   "+d.Empresa,80,48,500,26,10,Color.White).BackColor=Color.Transparent;
 var tarjetas=new List<Button>();
 foreach(int index in visibles.Take(3)){
 int i=index;
 var boton=new Button{Dock=DockStyle.Fill,Margin=new Padding(5,4,5,6),BackColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,AccessibleName=herramientas[i]};
 boton.FlatAppearance.BorderColor=Mezcla(Color.White,verde,20);
 boton.FlatAppearance.MouseOverBackColor=Mezcla(Color.White,verde,7);
 boton.Paint+=(s,e)=>{
 var g=e.Graphics;
 using(var icono=new Font("Segoe MDL2 Assets",13))
 using(var texto=new Font("Segoe UI",10,FontStyle.Bold))
 using(var numero=new Font("Segoe UI",14,FontStyle.Bold)){
 TextRenderer.DrawText(g,simbolos[i],icono,new Point(Px(12),Px(16)),verde);
 TextRenderer.DrawText(g,herramientas[i],texto,new Point(Px(41),Px(15)),verde);
 TextRenderer.DrawText(g,(string)boton.Tag,numero,new Rectangle(Px(11),Px(44),boton.Width-Px(18),Px(45)),azul,TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter);
 }
 };
 boton.Click+=(s,e)=>tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().First(p=>p.Text==paginas[i]);
 lienzo.Controls.Add(boton,tarjetas.Count,1);tarjetas.Add(boton);
 }
 var encabezado=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",12,FontStyle.Bold),ForeColor=azul};
 lienzo.Controls.Add(encabezado,0,2);lienzo.SetColumnSpan(encabezado,3);
 var agenda=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,BorderStyle=BorderStyle.None,HeaderStyle=ColumnHeaderStyle.Nonclickable,ForeColor=azul,Margin=new Padding(5)};
 lienzo.Controls.Add(agenda,0,3);lienzo.SetColumnSpan(agenda,3);
 agenda.Columns.Add("Fecha",150);agenda.Columns.Add("Herramienta",145);agenda.Columns.Add("Detalle",330);
 agenda.Resize+=(s,e)=>agenda.Columns[2].Width=Math.Max(100,agenda.ClientSize.Width-agenda.Columns[0].Width-agenda.Columns[1].Width-24);
 agenda.ItemActivate+=(s,e)=>{if(agenda.SelectedItems.Count>0)tabs.SelectedTab=(TabPage)agenda.SelectedItems[0].Tag;};
 Action actualizar=()=>{
 for(int i=0;i<tarjetas.Count;i++){tarjetas[i].Tag=Indicador(visibles[i]);tarjetas[i].Invalidate();}
 agenda.Items.Clear();
 var pendientes=d.Tareas.Where(t=>t.Estado=="Pendiente"&&visibles.Contains(Array.IndexOf(herramientas,t.Tipo))).OrderBy(t=>t.Fecha).ToList();
 encabezado.Text=pendientes.Count>0?"Agenda pendiente   ·   "+pendientes.Count:"Herramientas disponibles";
 foreach(var t in pendientes){
 var fila=agenda.Items.Add(t.Fecha.ToString("dd/MM/yyyy HH:mm"));
 fila.SubItems.Add(t.Tipo);fila.SubItems.Add(t.Detalle);
 fila.Tag=tabs.TabPages.Cast<TabPage>().First(p=>p.Text==t.Tipo);
 if(t.Fecha.Date<DateTime.Today)fila.ForeColor=Color.Firebrick;
 }
 if(pendientes.Count==0)foreach(int i in visibles){
 var fila=agenda.Items.Add("Abrir  →");fila.ForeColor=verde;
 fila.SubItems.Add(herramientas[i]);fila.SubItems.Add(Indicador(i));
 fila.Tag=tabs.TabPages.Cast<TabPage>().First(p=>p.Text==paginas[i]);
 }
 };
 inicio.Enter+=(s,e)=>actualizar();actualizar();
 }
 void Navegacion(){
 var nombres=new List<string>();
 var iconos=new List<string>();

 foreach(TabPage pagina in tabs.TabPages){
 if(pagina.Text=="Configuración")continue;
 if(pagina.Text=="Inicio"){nombres.Add("Inicio");iconos.Add("\uE80F");continue;}
 int indice=Array.IndexOf(paginas,pagina.Text);
 nombres.Add(indice<0?"Empresa":herramientas[indice]);
 iconos.Add(indice<0?"\uE821":simbolos[indice]);
 }
  var menu=new Panel{Left=0,Top=142,Width=185,Height=Math.Max(80,lateral.Height-240),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left,AutoScroll=true,BackColor=azul};
 lateral.Controls.Add(menu);
 perfil.BringToFront();
 Action ajustarMenu=()=>menu.Height=Math.Max(Px(50),lateral.ClientSize.Height-perfil.Height-menu.Top-Px(4));
 lateral.SizeChanged+=(s,e)=>ajustarMenu();Shown+=(s,e)=>ajustarMenu();
 var botones=new List<Button>();
 for(int i=0;i<nombres.Count;i++){
 int pos=i;
 var b=new Button{AccessibleName=nombres[i],Left=3,Top=i*47,Width=160,Height=44,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,TabStop=true,BackColor=azul};
 b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(36,58,88);
 b.Paint+=(s,e)=>{
 bool actual=tabs.SelectedIndex==pos;
 if(actual)using(var marca=new SolidBrush(Color.FromArgb(109,244,211)))e.Graphics.FillRectangle(marca,0,Px(6),Px(4),Px(32)); var color=actual?Color.White:Color.FromArgb(202,217,237);
 using(var glyph=new Font("Segoe MDL2 Assets",12))
 using(var font=new Font("Segoe UI",10,FontStyle.Bold)){
 TextRenderer.DrawText(e.Graphics,iconos[pos],glyph,new Point(Px(12),Px(13)),actual?Color.White:Mezcla(Color.White,verde,38));
 TextRenderer.DrawText(e.Graphics,nombres[pos],font,new Point(Px(43),Px(11)),color);
 }
 };
 b.Click+=(s,e)=>tabs.SelectedIndex=pos;
 botones.Add(b);menu.Controls.Add(b);
 }
 Action refrescar=()=>{
 perfil.BackColor=tabs.SelectedIndex==tabs.TabCount-1?verde:azul;perfil.Invalidate();
 titulo.Text=tabs.TabPages[Math.Max(0,tabs.SelectedIndex)].Text;
 for(int i=0;i<botones.Count;i++){botones[i].BackColor=i==tabs.SelectedIndex?verde:azul;botones[i].Invalidate();}
 };
 tabs.SelectedIndexChanged+=(s,e)=>refrescar();Shown+=(s,e)=>refrescar();refrescar();
 }
 void DisenoInventario(FlowLayoutPanel anterior,Control[] controles){
 var pagina=anterior.Parent;
 var botones=anterior.Controls.OfType<Button>().ToArray();
 var tarjeta=new Panel{Dock=DockStyle.Top,Height=254,BackColor=Color.White};
 var campos=new TableLayoutPanel{Dock=DockStyle.Top,ColumnCount=4,RowCount=2,Height=140,Padding=new Padding(10,0,10,0)};
 foreach(int n in new[]{24,31,19,26})campos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,n));
 for(int i=0;i<2;i++)campos.RowStyles.Add(new RowStyle(SizeType.Percent,50));
 string[] etiquetasCampos={"Código","Producto","Unidades","Costo unitario (L)","Ganancia / costo (%)","Precio sin ISV (L)","ISV","Precio final"};
 for(int i=0;i<controles.Length;i++){
 var c=controles[i];
 var bloque=new Panel{Dock=DockStyle.Fill,Margin=new Padding(8,3,8,5),Padding=new Padding(0,0,0,2),TabIndex=i};
 var l=new Label{Text=etiquetasCampos[i],Dock=DockStyle.Top,Height=24,Font=new Font("Segoe UI",9,FontStyle.Bold),ForeColor=gris};
 c.Dock=DockStyle.Fill;c.AccessibleName=etiquetasCampos[i];
 if(c is Label){
 c.AutoSize=false;c.BackColor=Color.FromArgb(222,248,241);c.Font=new Font("Segoe UI",12,FontStyle.Bold);
 ((Label)c).TextAlign=ContentAlignment.MiddleCenter;((Label)c).AutoEllipsis=true;
 }else if(c is TextBox){
 var box=(TextBox)c;box.BorderStyle=BorderStyle.None;
 var marco=new Panel{Dock=DockStyle.Fill,BackColor=Color.FromArgb(246,248,251),Padding=new Padding(8,7,8,3)};
 box.BackColor=marco.BackColor;box.ForeColor=azul;
 marco.Paint+=(s,e)=>ControlPaint.DrawBorder(e.Graphics,marco.ClientRectangle,box.Focused?verde:Color.FromArgb(209,221,232),ButtonBorderStyle.Solid);
 box.Enter+=(s,e)=>marco.Invalidate();box.Leave+=(s,e)=>marco.Invalidate();
 marco.Controls.Add(box);bloque.Controls.Add(marco);
 }else c.Font=new Font("Segoe UI",12);
 if(!(c is TextBox))bloque.Controls.Add(c);
 bloque.Controls.Add(l);campos.Controls.Add(bloque,i%4,i/4);
 }
 var encabezado=new Panel{Dock=DockStyle.Top,Height=48};
 TextoUI(encabezado,"Registro de productos",16,7,238,34,13,azul,true);
 var acciones=new FlowLayoutPanel{Dock=DockStyle.Top,Height=60,Padding=new Padding(15,6,0,0)};
 botones[0].Text="Registrar producto";botones[1].Text="Registrar compra";foreach(var btn in botones)btn.Size=btn.PreferredSize;
 botones[1].BackColor=Mezcla(Color.White,verde,10);botones[1].ForeColor=verde;
 acciones.Controls.AddRange(botones);
 tarjeta.Controls.Add(acciones);tarjeta.Controls.Add(campos);tarjeta.Controls.Add(encabezado);
 var busqueda=new Panel{Dock=DockStyle.Top,Height=66,BackColor=fondo};
 contador=TextoUI(busqueda,"Productos",0,13,240,40,13,azul,true);
 var buscar=TextoUI(busqueda,"Buscar",busqueda.Width-311,13,60,40,10,gris);
 filtro=new TextBox{Left=busqueda.Width-249,Top=21,Width=248,AccessibleName="Buscar por código o producto",BorderStyle=BorderStyle.FixedSingle};
 filtro.Anchor=buscar.Anchor=AnchorStyles.Top|AnchorStyles.Right;busqueda.Controls.Add(filtro);
 filtro.TextChanged+=(s,e)=>ListarProductos();
 pagina.Controls.Remove(anterior);anterior.Dispose();
 var area=new Panel{Dock=DockStyle.Fill};
 var menu=new TableLayoutPanel{Dock=DockStyle.Top,Height=53,RowCount=1,ColumnCount=4,Padding=new Padding(0,0,0,10)};
 pagina.Controls.Add(area);pagina.Controls.Add(menu);
 string[] nombres={"Productos","Entradas","Salidas","Historial"};
 var vistas=new Panel[4];var opciones=new Button[4];var cargar=new Action[4];
 for(int k=0;k<4;k++){
 int indice=k;
 menu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
 var opcion=new Button{Text=nombres[k],Name="seccion"+k,Dock=DockStyle.Fill,Margin=new Padding(0,0,k==3?0:4,0),Font=new Font(fuente,FontStyle.Bold),Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat};
 opcion.FlatAppearance.BorderSize=0;
 opciones[k]=opcion;menu.Controls.Add(opcion,k,0);
 vistas[k]=new Panel{Dock=DockStyle.Fill,Visible=k==0,Name="vista"+k};
 area.Controls.Add(vistas[k]);
 opcion.Click+=(s,e)=>seleccionarSeccion(indice);
 }
 vistas[0].Controls.Add(productos);vistas[0].Controls.Add(busqueda);
 cargar[0]=()=>{};
 for(int k=1;k<4;k++){
 var listar=HistorialStock(vistas[k],k==3?0:k);
 var formulario=k==3?(Action)(()=>{}):AjusteUI(vistas[k],k==1);
 cargar[k]=()=>{formulario();listar();};
 }
 vistas[1].Controls.Add(tarjeta); tarjeta.SendToBack();
 var ajusteEntrada=vistas[1].Controls["ajusteEntrada"];
 var alternarEntrada=new Button{Name="alternarEntrada",FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,BackColor=Mezcla(Color.White,verde,10),ForeColor=verde,Width=202,Height=34,Font=new Font(fuente,FontStyle.Bold)};
 alternarEntrada.FlatAppearance.BorderSize=0;
 Action<bool> mostrarRegistro=registro=>{
 ajusteEntrada.Visible=!registro;
 tarjeta.Visible=registro;
 var padre=registro?encabezado:ajusteEntrada;
 padre.Controls.Add(alternarEntrada);
 alternarEntrada.SetBounds(padre.Width-Px(220),Px(7),Px(202),Px(34));
 alternarEntrada.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 alternarEntrada.Text=registro?"Ajuste por sobrante":"Registro de productos";
 alternarEntrada.BringToFront();
 };
 alternarEntrada.Click+=(s,e)=>mostrarRegistro(!tarjeta.Visible);
 seleccionarSeccion=indice=>{
 if(indice==1)mostrarRegistro(true);
 for(int k=0;k<4;k++){
 bool activa=k==indice;
 vistas[k].Visible=activa;
 opciones[k].BackColor=activa?verde:Color.White;
 opciones[k].ForeColor=activa?Color.White:azul;
 }
 actualizarSeccion=cargar[indice];actualizarSeccion();
 };
 seleccionarSeccion(0);
 productos.Paint+=(s,e)=>{
 if(productos.Rows.Count==0&&productos.Height>75)TextRenderer.DrawText(e.Graphics,d.Items.Count==0?"Aquí aparecerán los productos que registres.":"Sin resultados para esta búsqueda.",fuente,new Rectangle(0,43,productos.Width,productos.Height-43),gris,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
 };
 }
 void ListarProductos(){
 string q=filtro.Text.Trim();
 var lista=d.Items.Where(i=>(i.Codigo??"").IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||(i.Producto??"").IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).Select(i=>new{i.Codigo,i.Producto,i.Stock,i.Costo,i.Precio,ISV=i.Tasa==0?"Exento":i.Tasa+"%"}).ToList();
 productos.DataSource=lista;
 contador.Text="Productos   ·   "+lista.Count;
 if(productos.Columns.Count>0){
 productos.Columns[0].HeaderText="Código";productos.Columns[1].FillWeight=175;
 productos.Columns[3].HeaderText="Costo (L)";productos.Columns[4].HeaderText="Precio (L)";
 foreach(DataGridViewColumn c in productos.Columns)if(c.ValueType==typeof(decimal)){c.DefaultCellStyle.Format="N2";c.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;}
 }
 }
 TabControl tabs=new Modulos{Dock=DockStyle.Fill,SizeMode=TabSizeMode.Fixed,ItemSize=new Size(1,1),Multiline=true};
 DataGridView productos,diario,balance,carrito;
 TextBox scan;
 Label total,resumen;
 static Font fuente=new Font("Segoe UI",10);
 static Color verde=Color.FromArgb(0,119,102);
 void OrdenarEstacion(FlowLayoutPanel barra, int columnas=0){
 var pagina=barra.Parent;
 var campos=barra.Controls.OfType<TextBox>().ToArray();
 var botones=barra.Controls.OfType<Button>().ToArray();
 var pie=barra.Controls.OfType<Label>().LastOrDefault(x=>x.Text.Length>36);
 var basePanel=new Panel{Dock=DockStyle.Top,BackColor=Color.White,Padding=new Padding(16,10,16,10)};
 var botonesPanel=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,WrapContents=false};
 float dpi;using(var g=Graphics.FromHwnd(IntPtr.Zero))dpi=g.DpiX;
 foreach(Button b in botones){
 bool principal=b.Text.StartsWith("Nuevo")||b.Text.StartsWith("Registrar")||b.Text=="Guardar";
 bool rojo=b.Text=="Cancelar";
 b.AutoSize=false;b.Padding=Padding.Empty;b.Font=new Font("Segoe UI",9.5f,FontStyle.Bold);
 b.Size=new Size(Math.Max(84,(int)Math.Ceiling(TextRenderer.MeasureText(b.Text,b.Font).Width*96f/dpi)+26),36);
 b.Margin=new Padding(0,5,8,5);
 b.BackColor=principal?verde:rojo?Color.FromArgb(255,241,242):Color.FromArgb(240,244,249);
 b.ForeColor=principal?Color.White:rojo?Color.Firebrick:azul;
 b.FlatAppearance.MouseOverBackColor=principal?Mezcla(verde,azul,20):rojo?Color.MistyRose:Mezcla(Color.White,verde,15);
 botonesPanel.Controls.Add(b);
 }
 int alto=20;
 if(columnas>0){
 int filas=(campos.Length+columnas-1)/columnas;
 var rejilla=new TableLayoutPanel{ColumnCount=columnas,RowCount=filas,Height=filas*72,Dock=DockStyle.Top};
 for(int k=0;k<columnas;k++)rejilla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,columnas==4?new float[]{33,24,24,19}[k]:50));
 for(int k=0;k<filas;k++)rejilla.RowStyles.Add(new RowStyle(SizeType.Percent,100f/filas));
 for(int i=0;i<campos.Length;i++){
 var t=campos[i];
 var etiqueta=(Label)barra.Controls[barra.Controls.IndexOf(t)-1];
 var bloque=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0,0,12,10)};
 etiqueta.AutoSize=false;etiqueta.Dock=DockStyle.Top;etiqueta.Height=26;etiqueta.ForeColor=gris;etiqueta.Font=new Font("Segoe UI",9,FontStyle.Bold);
 if(etiqueta.Text=="L")etiqueta.Text="Importe (L)";
 var borde=new Panel{Dock=DockStyle.Fill,BackColor=Color.FromArgb(245,248,251),Padding=new Padding(9,7,8,4)};
 borde.Paint+=(s,e)=>ControlPaint.DrawBorder(e.Graphics,borde.ClientRectangle,t.Focused?verde:Color.FromArgb(216,225,236),ButtonBorderStyle.Solid);
 t.Enter+=(s,e)=>borde.Invalidate();t.Leave+=(s,e)=>borde.Invalidate();
 t.BorderStyle=BorderStyle.None;t.BackColor=borde.BackColor;t.ForeColor=azul;t.Dock=DockStyle.Fill;
 borde.Controls.Add(t);bloque.Controls.Add(borde);bloque.Controls.Add(etiqueta);rejilla.Controls.Add(bloque,i%columnas,i/columnas);
 }
 basePanel.Controls.Add(rejilla);alto+=rejilla.Height;
 }
 if(pie!=null){
 pie.AutoSize=false;pie.Dock=DockStyle.Top;pie.Height=30;pie.ForeColor=gris;pie.Font=new Font("Segoe UI",9);pie.AutoEllipsis=true;pie.TextAlign=ContentAlignment.MiddleLeft;
 basePanel.Controls.Add(pie);pie.SendToBack();alto+=30;
 }
 foreach(Control c in barra.Controls.Cast<Control>().ToArray()){
 c.Margin=new Padding(4,12,10,4);
 if(c is TextBox)c.Width=200;
 botonesPanel.Controls.Add(c);
 }
 if(botonesPanel.Controls.Count>0){
 basePanel.Controls.Add(botonesPanel);botonesPanel.SendToBack();if(pie!=null)pie.SendToBack();alto+=46;
 }
 basePanel.Height=alto;
 pagina.Controls.Remove(barra);barra.Dispose();
 pagina.Controls.Add(new Panel{Dock=DockStyle.Top,Height=14,BackColor=fondo});
 pagina.Controls.Add(basePanel);
 }
 FlowLayoutPanel Pagina(string nombre,out DataGridView grid){
 var page=new TabPage(nombre){BackColor=fondo,Padding=new Padding(22,18,22,18)};
 tabs.TabPages.Add(page);
 var barra=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(0,6,0,12)};
 grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,ColumnHeadersHeight=38,EnableHeadersVisualStyles=false};
 grid.RowTemplate.Height=42;grid.ColumnHeadersHeight=40;
 grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.GridColor=fondo;
 grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
 grid.ColumnHeadersDefaultCellStyle.Font=new Font("Segoe UI",9,FontStyle.Bold);
  grid.ColumnHeadersDefaultCellStyle.ForeColor=azul;
 grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=Color.FromArgb(227,235,245);
 grid.ColumnHeadersDefaultCellStyle.SelectionForeColor=azul;
 grid.DefaultCellStyle.Font=new Font("Segoe UI",10);
 grid.DefaultCellStyle.ForeColor=azul;
 grid.AllowUserToResizeRows=false;
 grid.DataBindingComplete+=(sender,args)=>{
 foreach(DataGridViewColumn col in ((DataGridView)sender).Columns){
 if(nombre=="Diario"){
 col.FillWeight=new float[]{60,127,150,158,100,100}[col.Index];
 if(col.Index==0)col.HeaderCell.Style.Padding=Padding.Empty;
 if(col.ValueType==typeof(DateTime))col.DefaultCellStyle.Format="dd/MM/yy HH:mm";
 }
 if(col.ValueType==typeof(decimal)||col.ValueType==typeof(int)){
 col.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
 col.HeaderCell.Style.Alignment=DataGridViewContentAlignment.MiddleRight;
 }
 }
 };
 grid.DefaultCellStyle.Padding=new Padding(6,0,6,0);
 grid.DefaultCellStyle.SelectionForeColor=verde;
 grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(226,233,242);
 grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(248,250,253);
 grid.DefaultCellStyle.SelectionBackColor=Mezcla(Color.White,verde,9);
 page.Controls.Add(grid);page.Controls.Add(barra);return barra;
 }
 static Label Rotulo(Control p,string s){
 var l=new Label{Text=s,AutoSize=true,Margin=new Padding(6,9,4,6)};p.Controls.Add(l);return l;
 }
 static TextBox Campo(Control p,string s,int w){
 Rotulo(p,s);var t=new TextBox{Width=w,Margin=new Padding(3,6,6,4)};p.Controls.Add(t);return t;
 }
 static void Boton(Control p,string s,Action a){
 bool secundario=s=="Crear usuarios"||s=="Crear empresa"||s=="Cancelar";var b=new Button{Text=s,AutoSize=true,FlatStyle=FlatStyle.Flat,BackColor=secundario?Color.FromArgb(226,242,241):verde,ForeColor=secundario?verde:Color.White,Padding=new Padding(7,2,7,2)};
 b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;b.Font=new Font("Segoe UI",10,FontStyle.Bold);b.Padding=new Padding(12,5,12,5);b.Click+=(x,y)=>Intentar(a);p.Controls.Add(b);
 }
 static void Intentar(Action a){try{a();}catch(Exception e){MessageBox.Show(e.Message,"GALIA | Revise la operación");}}
 void Confirmar(Action a){
 try{a();d.Guardar(file);}catch{d=Datos.Leer(file);throw;}
 Actualizar();
 }
 static bool Monto(string texto,out decimal v){
 return decimal.TryParse(texto.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)&&v>=0&&v<=999999999&&v==Math.Round(v,2);
 }
 static decimal Dinero(TextBox t){
 decimal v;if(!Monto(t.Text,out v)||v==0)throw new Exception("Ingrese un monto positivo con hasta dos decimales, sin separador de miles.");return v;
 }
 static int Cant(TextBox t){
 int n;if(!int.TryParse(t.Text,out n)||n<=0)throw new Exception("Ingrese una cantidad entera positiva.");return n;
 }
 static string Req(TextBox t){if(t.Text.Trim()=="")throw new Exception("Complete los campos requeridos.");return t.Text.Trim();}
 string operador;
 float escalaUI=1f;
 int Px(int valor){return (int)Math.Round(valor*escalaUI);}
 static float EscalarVentana(Form ventana){
 float k;
 using(var g=Graphics.FromHwnd(IntPtr.Zero))k=g.DpiX/96f;
 if(k==1f)return k;
 ventana.AutoScaleMode=AutoScaleMode.None;
 var minimo=ventana.MinimumSize;
 ventana.MinimumSize=Size.Empty;
 ventana.Scale(new SizeF(k,k));
 ventana.MinimumSize=new Size((int)(minimo.Width*k),(int)(minimo.Height*k));
 AjustarTablas(ventana,k);
 return k;
 }
 static void AjustarTablas(Control padre,float k){
 foreach(Control hijo in padre.Controls){
 var tabla=hijo as DataGridView;
 if(tabla!=null){
 tabla.ColumnHeadersHeight=(int)Math.Round(tabla.ColumnHeadersHeight*k);
 tabla.RowTemplate.Height=(int)Math.Round(tabla.RowTemplate.Height*k);
 foreach(DataGridViewRow fila in tabla.Rows)fila.Height=tabla.RowTemplate.Height;
 }else AjustarTablas(hijo,k);
 }
 }
 static DialogResult MostrarDialogo(Form dialogo,Form padre){
 EscalarVentana(dialogo);
 return dialogo.ShowDialog(padre);
 }
 App(Usuario activo=null){
 AutoScaleMode=AutoScaleMode.None;
 operador=activo==null?"Prueba":activo.Nombre;
 d=Datos.Leer(file);
 verde=Tema(d.Rubro).Acento;
 azul=Mezcla(verde,Color.FromArgb(16,29,49),90);
 fondo=Color.FromArgb(241,245,249);
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="GALIA 0.2.19 | Piloto · Sin emisión fiscal · RTN "+d.RTN;Font=fuente;Size=new Size(1150,730);MinimumSize=new Size(920,640);StartPosition=FormStartPosition.CenterScreen;
 Controls.Add(tabs);
 Cabecera(activo);
 var v=Pagina("Ventas",out carrito);
 scan=Campo(v,"Código de barras",175);var unidades=Campo(v,"Cantidad",55);unidades.Text="1";
 Action agregar=()=>{
 var i=d.Items.FirstOrDefault(z=>z.Codigo==Req(scan));
 if(i==null)throw new Exception("Código desconocido. Registre el producto en Inventario.");
 int n=checked(Cant(unidades)+(cesta.ContainsKey(i.Codigo)?cesta[i.Codigo]:0));
 if(n>i.Stock)throw new Exception("Disponible en inventario: "+i.Stock);
 cesta[i.Codigo]=n;scan.Clear();unidades.Text="1";Actualizar();scan.Focus();
 };
 scan.KeyDown+=(x,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Intentar(agregar);scan.SelectAll();}};
 Boton(v,"Agregar",agregar);
 Boton(v,"Quitar línea",()=>{if(carrito.CurrentRow!=null)cesta.Remove((string)carrito.CurrentRow.Cells[0].Value);Actualizar();scan.Focus();});
 Boton(v,"Cobrar en efectivo",()=>{
 if(cesta.Count==0)return;
 if(MessageBox.Show(total.Text+"\n¿Registrar el cobro?","Venta interna",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 var copia=new Dictionary<string,int>(cesta);
 Confirmar(()=>d.Venta(copia,null,operador));cesta.Clear();Actualizar();scan.Focus();
 });
 Boton(v,"Vender a crédito",()=>{
 if(cesta.Count==0)throw new Exception("Agregue productos a la venta.");
 if(d.Clientes.Count==0)throw new Exception("Registre primero un cliente en Clientes.");
 FlowLayoutPanel panel;
 using(var f=Dialogo("Venta a crédito",250,out panel)){
 var clientes=d.Clientes.OrderBy(x=>x.Nombre).ToList();
 var lista=new ComboBox{Width=460,DropDownStyle=ComboBoxStyle.DropDownList};
 foreach(var c in clientes)lista.Items.Add(c.Nombre+"   "+c.RTN+"   "+c.Telefono);
 panel.Controls.Add(lista);panel.SetFlowBreak(lista,true);
 var monto=Rotulo(panel,total.Text);panel.SetFlowBreak(monto,true);
 Boton(panel,"Confirmar venta a crédito",()=>{
 if(lista.SelectedIndex<0)throw new Exception("Seleccione el cliente.");
 var cliente=clientes[lista.SelectedIndex];
 Confirmar(()=>d.Venta(cesta,cliente,operador));cesta.Clear();Actualizar();f.DialogResult=DialogResult.OK;
 });
 MostrarDialogo(f,this);
 }
 scan.Focus();
 });
 Boton(v,"Imprimir última venta",()=>Imprimir(d.Movimientos.FindLastIndex(z=>(z.Concepto=="Venta de contado"||z.Credito>0)&&z.Detalle!="")));
 v.SetFlowBreak(v.Controls[v.Controls.Count-1],true);
 total=Rotulo(v,"");total.Font=new Font("Segoe UI",15,FontStyle.Bold);total.ForeColor=verde;PuntoVenta(v,unidades);
 var p=Pagina("Inventario",out productos);
 var cod=Campo(p,"Código",145);var nombre=Campo(p,"Producto",190);var cant=Campo(p,"Unidades",60);
 var costo=Campo(p,"Costo unitario",90);p.SetFlowBreak(costo,true);
 var recargo=Campo(p,"Ganancia sobre costo (%)",70);
 var precio=Campo(p,"Precio sin ISV",100);
 costo.Name="costo";recargo.Name="recargo";precio.Name="precio";
 Rotulo(p,"ISV");var tasa=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=95,Name="tasa"};tasa.Items.AddRange(new object[]{"15%","18%","Exento"});p.Controls.Add(tasa);
 var final=Rotulo(p,"");final.Name="final";final.ForeColor=verde;p.SetFlowBreak(final,true);
 int[] tasas={15,18,0};
 Action mostrar=()=>{
 final.Text="—";
 if(tasa.SelectedIndex<0)return;
 decimal valor;
 if(!Monto(precio.Text,out valor)||valor==0)return;
 var producto=new Item{Precio=valor,Tasa=tasas[tasa.SelectedIndex]};
 final.Text="L "+(valor+Datos.Imp(producto,1)).ToString("N2");
 };
 Action calcular=()=>{
 bool automatico=recargo.Text.Trim()!="";
 if(!automatico){if(precio.ReadOnly)precio.Clear();precio.ReadOnly=false;return;}
 precio.ReadOnly=true;
 decimal baseCosto,porcentaje;
 if(!Monto(recargo.Text,out porcentaje)||!Monto(costo.Text,out baseCosto)||baseCosto==0){precio.Clear();return;}
 decimal venta=Math.Round(baseCosto*(1+porcentaje/100m),2,MidpointRounding.AwayFromZero);
 precio.Text=venta>999999999?"":venta.ToString("F2",CultureInfo.InvariantCulture);
 };
 costo.TextChanged+=(x,y)=>calcular();recargo.TextChanged+=(x,y)=>calcular();
 precio.TextChanged+=(x,y)=>mostrar();tasa.SelectedIndexChanged+=(x,y)=>mostrar();mostrar();
 Boton(p,"Alta inicial contra capital",()=>{
 if(precio.ReadOnly&&precio.Text=="")throw new Exception("Revise el costo y la ganancia. Use un porcentaje no negativo con hasta dos decimales o déjelo vacío para ingresar el precio manualmente.");if(tasa.SelectedIndex<0)throw new Exception("Seleccione el tratamiento del ISV.");
 var i=new Item{Codigo=Req(cod),Producto=Req(nombre),Stock=Cant(cant),Costo=Dinero(costo),Precio=Dinero(precio),Tasa=tasas[tasa.SelectedIndex]};
 if(d.Items.Any(z=>z.Codigo==i.Codigo))throw new Exception("Código existente.");
 Confirmar(()=>{d.Items.Add(i);Entrada(i,i.Stock,"Capital");});
 recargo.Clear();cod.Clear();nombre.Clear();costo.Clear();precio.Clear();cant.Clear();tasa.SelectedIndex=-1;
 });
 Boton(p,"Comprar por código y unidades",()=>{
 var i=d.Items.FirstOrDefault(z=>z.Codigo==Req(cod));if(i==null)throw new Exception("Ingrese un código registrado.");
 int n=Cant(cant);
 if(MessageBox.Show("Compra en efectivo sin crédito fiscal de "+n+" × "+i.Producto+" por L "+(i.Costo*n).ToString("N2")+" al costo registrado. ¿Continuar?","Compra",MessageBoxButtons.YesNo)==DialogResult.Yes)
 Confirmar(()=>{i.Stock=checked(i.Stock+n);Entrada(i,n,"Caja");});
 });
 DisenoInventario(p,new Control[]{cod,nombre,cant,costo,recargo,precio,tasa,final});
 var j=Pagina("Diario",out diario);
 Boton(j,"Cobranza",Cobranza);
 Boton(j,"Reporte de cobros",ReporteCobros);
 Boton(j,"Imprimir recibo o venta",()=>{if(diario.CurrentRow!=null)Imprimir((int)diario.CurrentRow.Cells[0].Value-1);});
 j.SetFlowBreak(j.Controls[j.Controls.Count-1],true);
 var concepto=Campo(j,"Concepto",180);var debe=Campo(j,"Debe",135);var haber=Campo(j,"Haber",135);var importe=Campo(j,"L",90);
 Boton(j,"Registrar asiento",()=>{
 var o=new Operacion{Concepto=Req(concepto)};string a=Req(debe),b=Req(haber);
 if(a.Equals(b,StringComparison.OrdinalIgnoreCase)||new[]{a,b}.Any(z=>z.Equals("Inventario",StringComparison.OrdinalIgnoreCase)))throw new Exception("Use cuentas distintas. Inventario se gestiona desde su módulo.");
 o.Mover(a,Dinero(importe));o.Mover(b,-Dinero(importe));Confirmar(()=>d.Registrar(o));importe.Clear();concepto.Clear();
 });

 var r=Pagina("Balance de comprobación",out balance);Rotulo(r,"Saldos acumulados en lempiras · Todas las operaciones");
 DataGridView vacio;var config=Pagina("Empresa y respaldo",out vacio);vacio.Hide();
 if(activo!=null)Text+=" · "+activo.Nombre;
 if(activo==null||activo.Administrador){
 var empresa=Campo(config,"Nombre de la empresa",270);empresa.Text=d.Empresa;var rtn=Campo(config,"RTN",160);rtn.Text=d.RTN;rtn.ReadOnly=d.RTN.Length==14;config.SetFlowBreak(rtn,true);
 var ciudad=Campo(config,"Ciudad",230);ciudad.Text=d.Ciudad;
 var telefono=Campo(config,"Teléfono",180);telefono.Text=d.Telefono;config.SetFlowBreak(telefono,true);
 Boton(config,"Guardar",()=>{
 if(!System.Text.RegularExpressions.Regex.IsMatch(rtn.Text,"^[0-9]{14}$"))throw new Exception("Ingrese 14 dígitos de RTN.");
 Confirmar(()=>{d.Empresa=Req(empresa);d.RTN=rtn.Text;d.Ciudad=ciudad.Text.Trim();d.Telefono=telefono.Text.Trim();});rtn.ReadOnly=true;
 });
 Boton(config,"Rubro y herramientas",()=>{
 var cambios=new Datos{Rubro=d.Rubro,Herramientas=d.Herramientas};
 if(!Asistente(cambios,false))return;
 Confirmar(()=>{d.Rubro=cambios.Rubro;d.Herramientas=cambios.Herramientas;});
 MessageBox.Show("La selección se aplicará al volver a abrir la empresa.","GALIA");
 });
 Boton(config,"Crear empresa",()=>{
 if(NuevaEmpresa()!=null)MessageBox.Show("Empresa creada. Cierre y vuelva a abrir GALIA para seleccionarla.","GALIA");
 });
 Boton(config,"Crear respaldo",()=>{using(var s=new SaveFileDialog{Filter="Libros XML|*.xml",FileName="GALIA-"+d.RTN+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".xml"})if(s.ShowDialog()==DialogResult.OK)File.Copy(file,s.FileName,false);});
 Rotulo(config,"Uso interno · No emite facturas fiscales. Datos locales en "+file);
 }else{tabs.TabPages.RemoveAt(4);}
 DirectorioUI(false);DirectorioUI(true);Operaciones();Preferencias(activo);AplicarHerramientas();
 foreach(TabPage seccion in tabs.TabPages){
 var herramientasUI=seccion.Controls.OfType<FlowLayoutPanel>().FirstOrDefault();
 if(herramientasUI!=null&&seccion.Text!="Configuración")OrdenarEstacion(herramientasUI,seccion.Text=="Diario"?4:seccion.Text=="Empresa y respaldo"?2:0);
 }
 InicioSector();
 tabs.SelectedIndex=0;Navegacion();Actualizar();if(d.Empresa==""&&tabs.TabPages.Cast<TabPage>().Any(x=>x.Text=="Empresa y respaldo"))tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().First(x=>x.Text=="Empresa y respaldo");
 tabs.SelectedIndexChanged+=(s,e)=>{if(tabs.SelectedTab!=null&&tabs.SelectedTab.Text=="Ventas")scan.Focus();};escalaUI=EscalarVentana(this);
 }
 bool salirSesion;
 void DirectorioUI(bool proveedor){
 string tipo=proveedor?"proveedor":"cliente";
 DataGridView tabla;
 var barra=Pagina(proveedor?"Proveedores":"Clientes",out tabla);
 var buscar=Campo(barra,"Buscar",195);buscar.Name=proveedor?"buscarProveedores":"buscarClientes";
 tabla.Name=proveedor?"proveedores":"clientes";
 var visibles=new List<Contacto>();
 Action listar=()=>{
 visibles=d.Directorio(proveedor).Where(c=>c.Coincide(buscar.Text.Trim())).OrderBy(c=>c.Nombre).ToList();
 tabla.DataSource=visibles.Select(c=>new{c.Nombre,c.RTN,Teléfono=c.Telefono,c.Ciudad,c.Correo,Dirección=c.Direccion}).ToList();
 if(tabla.Columns.Count>0){tabla.Columns[0].FillWeight=150;tabla.Columns[4].FillWeight=140;}
 };
 buscar.TextChanged+=(s,e)=>listar();
 Action<bool> editar=modificar=>{
 Contacto anterior=null;
 if(modificar){
 if(tabla.CurrentRow==null)throw new Exception("Seleccione un "+tipo+".");
 anterior=visibles[tabla.CurrentRow.Index];
 }
 var c=anterior??new Contacto();
 FlowLayoutPanel panel;
 using(var f=Dialogo((modificar?"Editar ":"Nuevo ")+tipo,405,out panel)){
 var nombre=Fila(panel,"Nombre o razón social");nombre.Text=c.Nombre;
 var rtn=Fila(panel,"RTN (opcional)");rtn.Text=c.RTN;
 var tel=Fila(panel,"Teléfono");tel.Text=c.Telefono;
 var correo=Fila(panel,"Correo electrónico");correo.Text=c.Correo;
 var ciudad=Fila(panel,"Ciudad");ciudad.Text=c.Ciudad;
 var direccion=Fila(panel,"Dirección");direccion.Text=c.Direccion;
 Boton(panel,"Guardar "+tipo,()=>{
 var nuevo=new Contacto{Nombre=Req(nombre),RTN=rtn.Text.Trim(),Telefono=tel.Text.Trim(),Correo=correo.Text.Trim(),Ciudad=ciudad.Text.Trim(),Direccion=direccion.Text.Trim()};
 int indice=anterior==null?-1:d.Directorio(proveedor).IndexOf(anterior);
 var original=indice<0?null:anterior;
 if(modificar&&original==null){listar();f.Close();throw new Exception("Seleccione nuevamente el registro.");}
 d.GuardarContacto(proveedor,original,nuevo);try{d.Guardar(file);}
 catch{d=Datos.Leer(file);listar();f.Close();throw;}
 buscar.Clear();listar();f.DialogResult=DialogResult.OK;
 });
 MostrarDialogo(f,this);
 }
 };
 Boton(barra,"Nuevo "+tipo,()=>editar(false));
 Boton(barra,"Editar",()=>editar(true));
 tabla.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0)Intentar(()=>editar(true));};
 tabla.Paint+=(s,e)=>{if(tabla.Rows.Count==0)TextRenderer.DrawText(e.Graphics,buscar.Text.Length>0?"Sin coincidencias.":"Agrega tu primer "+tipo+" para comenzar.",fuente,new Rectangle(0,55,tabla.Width,64),gris,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
 listar();
 }
 static void MostrarCodigo(string usuario,string codigo){
 FlowLayoutPanel panel;
 using(var f=Dialogo("Código de recuperación",290,out panel)){
 var info=Rotulo(panel,"Cuenta de "+usuario+"\nGuarda este código en un lugar privado. Solo se muestra ahora.");
 panel.SetFlowBreak(info,true);
 var caja=new TextBox{Text=codigo,ReadOnly=true,Width=455,Font=new Font("Consolas",11),Margin=new Padding(6,14,3,14)};
 panel.Controls.Add(caja);panel.SetFlowBreak(caja,true);
 Boton(panel,"Ya guardé el código",()=>f.DialogResult=DialogResult.OK);
 EscalarVentana(f);f.ShowDialog();
 }
 }
 void GenerarCodigo(string cuenta,string destino){
 FlowLayoutPanel panel;
 using(var f=Dialogo("Generar código de recuperación",300,out panel)){
 var info=Rotulo(panel,"Para "+destino+" · El código anterior quedará invalidado.\nConfirma tu contraseña para continuar.");
 panel.SetFlowBreak(info,true);
 var clave=Fila(panel,"Tu contraseña",true);
 Boton(panel,"Generar código",()=>{
 var actual=d.Buscar(cuenta);var receptor=d.Buscar(destino);
 if(actual==null||actual.Desactivado||!actual.Verificar(clave.Text))throw new Exception("Contraseña incorrecta.");
 if(receptor==null||receptor.Desactivado|| (actual!=receptor&&(!actual.Administrador||receptor.Administrador)))throw new Exception("Selecciona tu cuenta o un operador activo.");
 string codigo=Usuario.CodigoNuevo();
 Confirmar(()=>receptor.Recuperacion=Usuario.HuellaCodigo(codigo));
 f.DialogResult=DialogResult.OK;MostrarCodigo(destino,codigo);
 });
 MostrarDialogo(f,this);
 }
 }
 static Usuario Restablecer(Datos datos,string ruta,string codigo,string clave){
 var huella=Usuario.HuellaCodigo(codigo);
 var anterior=datos.Usuarios.SingleOrDefault(u=>u.AceptaCodigo(huella));
 if(anterior==null)throw new Exception("El código no es válido para esta empresa o ya se utilizó.");
 var nuevo=Usuario.Crear(anterior.Nombre,clave,anterior.Administrador);
 int pos=datos.Usuarios.IndexOf(anterior);
 datos.Usuarios[pos]=nuevo;
 try{datos.Guardar(ruta);}catch{datos.Usuarios[pos]=anterior;throw;}
 return nuevo;
 }
 static string Recuperar(Datos datos,string ruta){
 FlowLayoutPanel panel;
 using(var f=Dialogo("Recuperar usuario y contraseña",385,out panel)){
 var info=Rotulo(panel,"Empresa · "+datos.Empresa+"\nUsa el código personal generado en Configuración.\nSi eres operador y no lo tienes, solicítalo al administrador.");
 panel.SetFlowBreak(info,true);
 var codigo=Fila(panel,"Código personal",true);
 var clave=Fila(panel,"Nueva contraseña",true);
 var repetir=Fila(panel,"Confirmar contraseña",true);
 var ayuda=Rotulo(panel,"Usa al menos 10 caracteres. El código se consumirá al guardar.");
 panel.SetFlowBreak(ayuda,true);
 string nombre=null;
 Boton(panel,"Cancelar",()=>f.DialogResult=DialogResult.Cancel);
 Boton(panel,"Restablecer contraseña",()=>{
 if(clave.Text!=repetir.Text)throw new Exception("Las contraseñas no coinciden.");
 nombre=Restablecer(datos,ruta,Req(codigo),clave.Text).Nombre;
 f.DialogResult=DialogResult.OK;
 });
 EscalarVentana(f);return f.ShowDialog()==DialogResult.OK?nombre:null;
 }
 }
 void CambiarClave(string cuenta){
 FlowLayoutPanel panel;
 using(var f=Dialogo("Cambiar mi contraseña",290,out panel)){
 var actual=Fila(panel,"Contraseña actual",true);
 var clave=Fila(panel,"Nueva contraseña",true);
 var repetir=Fila(panel,"Confirmar contraseña",true);
 Boton(panel,"Guardar cambios",()=>{
 var u=d.Buscar(cuenta);
 if(u==null||!u.Verificar(actual.Text))throw new Exception("Contraseña actual incorrecta.");
 if(clave.Text!=repetir.Text)throw new Exception("Las contraseñas no coinciden.");
 var nuevo=Usuario.Crear(cuenta,clave.Text,u.Administrador);
 Confirmar(()=>d.Usuarios[d.Usuarios.IndexOf(u)]=nuevo);
 f.DialogResult=DialogResult.OK;
 });
 if(MostrarDialogo(f,this)==DialogResult.OK)MessageBox.Show("Contraseña actualizada.","GALIA");
 }
 }
 static Version UltimaVersion(){
 System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
 var req=(System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://github.com/informaticaclase039-source/sistema-contable/releases/latest/download/galia.txt");
 req.UserAgent="GALIA";req.Timeout=8000;req.ReadWriteTimeout=8000;
 using(var res=req.GetResponse())using(var lector=new StreamReader(res.GetResponseStream())){
 var datos=new char[1024];int n=lector.ReadBlock(datos,0,datos.Length);
 return new Version(new string(datos,0,n).Split('|')[0]);
 }
 }
 void Preferencias(Usuario activo){
 bool admin=activo==null||activo.Administrador;
 string cuenta=activo==null?"Prueba":activo.Nombre;
 var pagina=new TabPage("Configuración"){BackColor=fondo,AutoScroll=false,Padding=new Padding(18)};
 tabs.TabPages.Add(pagina);
 var columnas=new Panel{Dock=DockStyle.Fill,AutoScroll=true};int y=0;
 pagina.Controls.Add(columnas);
 Func<string,int,Panel> tarjeta=(texto,alto)=>{
 var panel=new Panel{Left=0,Top=y,Width=610,Height=alto,BackColor=Color.White,Margin=new Padding(0,0,0,12)};
 TextoUI(panel,texto,16,9,560,30,13,azul,true);
 columnas.Controls.Add(panel);y+=alto+10;return panel;
 };
 var usuarios=tarjeta("Cuentas de usuario",admin?201:110);
 var acciones=new FlowLayoutPanel{Left=13,Top=admin?144:48,Width=600,Height=54};
 usuarios.Controls.Add(acciones);
 if(admin){
 var lista=new ListBox{Left=18,Top=46,Width=570,Height=92,BorderStyle=BorderStyle.FixedSingle,IntegralHeight=false};
 usuarios.Controls.Add(lista);
 Action cargar=()=>{
 lista.Items.Clear();
 foreach(var u in d.Usuarios)lista.Items.Add(u.Nombre+"    ·    "+(u.Administrador?"Administrador":"Operador")+(u.Desactivado?"    ·    Inactivo":""));
 };
 cargar();
 Boton(acciones,"Crear usuario",()=>{
 var nuevo=Acceso(d,true);if(nuevo==null)return;
 Confirmar(()=>d.Usuarios.Add(nuevo));cargar();
 });
 Boton(acciones,"Activar / desactivar",()=>{
 if(lista.SelectedIndex<0)throw new Exception("Seleccione una cuenta.");
 var u=d.Usuarios[lista.SelectedIndex];
 if(u==d.Buscar(cuenta))throw new Exception("No puede desactivar su propia cuenta.");
 if(MessageBox.Show((u.Desactivado?"¿Activar a ":"¿Desactivar a ")+u.Nombre+"?","GALIA",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 Confirmar(()=>u.Desactivado=!u.Desactivado);cargar();
 });
 }
 Boton(acciones,"Cambiar mi contraseña",()=>CambiarClave(cuenta));
 var seguridad=tarjeta("Recuperación de acceso",128);
 TextoUI(seguridad,"Guarda un código para recuperar tu usuario y cambiar tu contraseña.",16,39,580,25,10,gris);
 var codigos=new FlowLayoutPanel{Left=13,Top=68,Width=585,Height=54};seguridad.Controls.Add(codigos);
 Boton(codigos,"Generar mi código",()=>GenerarCodigo(cuenta,cuenta));
 if(admin)Boton(codigos,"Código para operador",()=>{
 var lista=usuarios.Controls.OfType<ListBox>().Single();
 if(lista.SelectedIndex<0||d.Usuarios[lista.SelectedIndex].Administrador)throw new Exception("Selecciona un operador en Cuentas de usuario.");
 GenerarCodigo(cuenta,d.Usuarios[lista.SelectedIndex].Nombre);
 });
 var actualizaciones=tarjeta("Actualizaciones",120);
 var version=typeof(App).Assembly.GetName().Version;
 var estado=TextoUI(actualizaciones,"Versión instalada  "+version.ToString(3),16,39,582,27,10,gris);
 var consulta=new FlowLayoutPanel{Left=13,Top=69,Width=585,Height=53};actualizaciones.Controls.Add(consulta);
 Boton(consulta,"Buscar actualizaciones",async ()=>{
 consulta.Enabled=false;estado.Text="Consultando GitHub…";
 try{
 var nueva=await System.Threading.Tasks.Task.Run(()=>UltimaVersion());
 if(!IsDisposed)estado.Text=nueva>version?"Versión "+nueva.ToString(3)+" disponible. Cierre y abra GALIA para instalarla.":"GALIA "+version.ToString(3)+" está actualizado.";
 }catch{if(!IsDisposed)estado.Text="No se pudo consultar GitHub. Compruebe su conexión.";}
 finally{if(!IsDisposed)consulta.Enabled=true;}
 });
 var sesion=tarjeta("Sesión   ·   "+cuenta,98);
 var fin=new FlowLayoutPanel{Left=13,Top=44,Width=565,Height=54};sesion.Controls.Add(fin);
 Boton(fin,"Cerrar sesión",()=>{
 if(MessageBox.Show(cesta.Count>0?"Hay una venta sin cobrar. ¿Descartarla y cerrar sesión?":"¿Cerrar sesión y volver al inicio?","GALIA",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 salirSesion=true;Close();
 });
 foreach(var boton in columnas.Controls.OfType<Panel>().SelectMany(x=>x.Controls.OfType<FlowLayoutPanel>()).SelectMany(x=>x.Controls.OfType<Button>())){
 boton.Padding=new Padding(9,3,9,3);boton.Font=new Font("Segoe UI",9.5f,FontStyle.Bold);
 if(boton.Text=="Crear usuario"||boton.Text=="Generar mi código")continue;
 boton.ForeColor=boton.Text=="Cerrar sesión"?Color.Firebrick:azul;
 boton.BackColor=boton.Text=="Cerrar sesión"?Color.MistyRose:fondo;
 }
 foreach(var listaCuentas in usuarios.Controls.OfType<ListBox>())listaCuentas.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top;
 columnas.Resize+=(s,e)=>{foreach(Control c in columnas.Controls)c.Width=Math.Max(610,columnas.ClientSize.Width-22);};
 }
 Action<int> seleccionarSeccion; Action actualizarSeccion;
 Action AjusteUI(Panel pagina,bool entrada){
 string tipo=entrada?"Entrada":"Salida";
 var panel=new Panel{Name="ajuste"+tipo,Dock=DockStyle.Top,Height=202,BackColor=Color.White};
 pagina.Controls.Add(panel);
 TextoUI(panel,"Registrar "+tipo.ToLower(),14,6,230,32,13,azul,true);
 TextoUI(panel,entrada?"Ajuste por sobrante":"Ajuste por pérdida o merma",258,8,entrada?180:350,30,10,gris);
 TextoUI(panel,"Producto",15,43,300,21,9,gris,true);
 TextoUI(panel,"Unidades",360,43,105,21,9,gris,true);
 TextoUI(panel,"Motivo",15,106,230,21,9,gris,true);
 var lista=new ComboBox{Left=18,Top=67,Width=326,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=480,Name="producto"+tipo};
 var unidades=new TextBox{Left=363,Top=67,Width=90,Text="1",Name="unidades"+tipo};
 var motivo=new TextBox{Left=18,Top=130,Width=435,MaxLength=140,Name="motivo"+tipo};
 panel.Controls.AddRange(new Control[]{lista,unidades,motivo});
 var stock=TextoUI(panel,"",15,161,330,30,9,gris);
 var previo=TextoUI(panel,"",349,161,320,30,9,verde,true);
 var productosOrdenados=new Item[0];
 var accion=new FlowLayoutPanel{Left=470,Top=112,Width=192,Height=52};
 panel.Controls.Add(accion);
 Action refrescar=()=>{
 if(lista.SelectedIndex<0)return;
 var i=productosOrdenados[lista.SelectedIndex];
 stock.Text="Existencia actual: "+i.Stock+"    ·    Costo unitario L "+i.Costo.ToString("N2");
 int n;
 if(!int.TryParse(unidades.Text,out n)||n<=0){previo.Text="Ingrese unidades enteras positivas.";return;}
 long saldo=(long)i.Stock+(entrada?n:-n);
 previo.Text=saldo<0?"Existencia insuficiente.":saldo>int.MaxValue?"Cantidad demasiado alta.":"Saldo final: "+saldo+" unidades    ·    Valor L "+(i.Costo*n).ToString("N2");
 };
 lista.SelectedIndexChanged+=(s,e)=>refrescar();unidades.TextChanged+=(s,e)=>refrescar();

 Boton(accion,"Registrar "+tipo.ToLower(),()=>{
 if(lista.SelectedIndex<0)throw new Exception("Seleccione un producto.");
 var i=productosOrdenados[lista.SelectedIndex];int n=Cant(unidades);string detalle=Req(motivo);
 int reservado;cesta.TryGetValue(i.Codigo,out reservado);
 if(!entrada&&n>i.Stock-reservado)throw new Exception("Disponible para salida: "+(i.Stock-reservado)+". En venta pendiente: "+reservado+".");
 if(entrada&&n>int.MaxValue-i.Stock)throw new Exception("Cantidad demasiado alta.");
 if(MessageBox.Show(tipo+" de "+n+" × "+i.Producto+"\n"+detalle+"\n"+previo.Text+"\n¿Confirmar movimiento?", "GALIA",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 Confirmar(()=>d.AjustarStock(i.Codigo,n,entrada,detalle,operador,reservado));
 motivo.Clear();unidades.Text="1";unidades.SelectAll();unidades.Focus();
 });
 if(!entrada)accion.Controls[0].BackColor=Color.FromArgb(166,62,46);
 return ()=>{
 string codigo=lista.SelectedIndex<0?null:productosOrdenados[lista.SelectedIndex].Codigo;
 lista.BeginUpdate();lista.Items.Clear();
 productosOrdenados=d.Items.OrderBy(x=>x.Producto).ToArray();
 foreach(var x in productosOrdenados)lista.Items.Add(x.Codigo+"   ·   "+x.Producto);
 lista.SelectedIndex=Array.FindIndex(productosOrdenados,x=>x.Codigo==codigo);
 lista.EndUpdate();accion.Enabled=productosOrdenados.Length>0;refrescar();
 };
 }
 Action HistorialStock(Panel f,int modo){
 var barra=new FlowLayoutPanel{Dock=DockStyle.Top,Height=modo==1?49:59,Padding=new Padding(0,6,0,0)};
 var buscar=Campo(barra,"Buscar",245);
 var tipo=new ComboBox{Width=153,DropDownStyle=ComboBoxStyle.DropDownList,Margin=new Padding(6)};
 tipo.Items.AddRange(new object[]{"Todos","Entradas","Salidas"});tipo.SelectedIndex=modo;if(modo==0)barra.Controls.Add(tipo);
 var resumenStock=new Label{Dock=DockStyle.Bottom,Height=modo==1?29:45,ForeColor=verde,Font=new Font(fuente,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft};
 var tabla=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,ColumnHeadersHeight=38,EnableHeadersVisualStyles=false,RowTemplate={Height=36}};
 tabla.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(227,235,245);
 tabla.DefaultCellStyle.SelectionBackColor=Color.FromArgb(220,246,241);tabla.DefaultCellStyle.SelectionForeColor=verde;
 tabla.AlternatingRowsDefaultCellStyle.BackColor=fondo;
 f.Controls.Add(tabla);f.Controls.Add(barra);f.Controls.Add(resumenStock);
 tabla.Name="movimientos"+modo;
 string impresion="";
 Action listar=()=>{
 string q=buscar.Text.Trim();
 var filas=d.Movimientos.SelectMany((o,k)=>o.Existencias.Select(m=>new{Nº=k+1,o.Fecha,Movimiento=m})).Reverse().Where(x=>{
 var m=x.Movimiento;
 return (tipo.SelectedIndex==0||(tipo.SelectedIndex==1?m.Cambio>0:m.Cambio<0))&&new[]{m.Codigo,m.Producto,m.Motivo,m.Usuario}.Any(t=>(t??"").IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0);
 }).Select(x=>new{x.Nº,Fecha=x.Fecha.ToString("dd/MM/yyyy HH:mm"),Código=x.Movimiento.Codigo,x.Movimiento.Producto,Entrada=Math.Max(0,x.Movimiento.Cambio),Salida=Math.Max(0,-x.Movimiento.Cambio),x.Movimiento.Saldo,x.Movimiento.Motivo,x.Movimiento.Usuario,x.Movimiento.Costo}).ToList();
 tabla.DataSource=filas;
 if(tabla.Columns.Count>0&&modo!=0)tabla.Columns[modo==1?"Salida":"Entrada"].Visible=false;
 resumenStock.Text=modo!=0?filas.Count+" movimientos   ·   "+tipo.Text+": "+filas.Sum(x=>(long)x.Entrada+x.Salida)+" unidades":filas.Count+" movimientos   ·   Entradas: "+filas.Sum(x=>(long)x.Entrada)+" unidades   ·   Salidas: "+filas.Sum(x=>(long)x.Salida)+" unidades";
 impresion=d.Empresa+" · HISTORIAL DE INVENTARIO\n"+tipo.Text+"   "+q+"\n"+resumenStock.Text+"\n\n"+string.Join("\n\n",filas.Select(x=>"#"+x.Nº+"  "+x.Fecha+"  "+x.Código+"  "+x.Producto+"\nEntrada "+x.Entrada+"   Salida "+x.Salida+"   Saldo "+x.Saldo+"   Costo L "+x.Costo.ToString("N2")+"\n"+x.Motivo+" · "+x.Usuario));
 };
 buscar.TextChanged+=(s,e)=>listar();tipo.SelectedIndexChanged+=(s,e)=>listar();
 Boton(barra,"Imprimir",()=>ImprimirTexto(impresion));return listar; } void Entrada(Item i,int n,string contra){
 var o=new Operacion{Concepto=(contra=="Caja"?"Compra ":"Apertura ")+n+" × "+i.Producto};
 o.Existencias.Add(new MovimientoStock(i,n,i.Stock,contra=="Caja"?"Compra":"Apertura",operador));
 o.Mover("Inventario",i.Costo*n);o.Mover(contra,-i.Costo*n);d.Registrar(o);
 }
 void Actualizar(){
 var filas=d.Movimientos.SelectMany((o,k)=>o.Diario.Select(l=>new{Nº=k+1,o.Fecha,o.Concepto,l.Cuenta,l.Debe,l.Haber})).ToList();
 diario.DataSource=filas.OrderByDescending(z=>z.Nº).ToList();
 balance.DataSource=filas.GroupBy(z=>z.Cuenta,StringComparer.OrdinalIgnoreCase).Select(g=>new{Cuenta=g.Key,Debe=g.Sum(x=>x.Debe),Haber=g.Sum(x=>x.Haber),Deudor=Math.Max(0,g.Sum(x=>x.Debe-x.Haber)),Acreedor=Math.Max(0,g.Sum(x=>x.Haber-x.Debe))}).ToList();
 ListarProductos();
 var lineas=d.Items.Where(i=>cesta.ContainsKey(i.Codigo)).Select(i=>new{i.Codigo,i.Producto,Unidades=cesta[i.Codigo],i.Precio,ISV=Datos.Imp(i,cesta[i.Codigo]),Total=i.Precio*cesta[i.Codigo]+Datos.Imp(i,cesta[i.Codigo])}).ToList();
 carrito.DataSource=lineas;
 foreach(var grid in new[]{productos,diario,balance,carrito})foreach(DataGridViewColumn c in grid.Columns)if(c.ValueType==typeof(decimal)){c.DefaultCellStyle.Format="N2";c.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;}
 importe.Text="L "+lineas.Sum(x=>x.Total).ToString("N2");impuesto.Text="ISV incluido L "+lineas.Sum(x=>x.ISV).ToString("N2");total.Text="Total "+importe.Text+"      "+impuesto.Text;
 resumen.Text=d.Empresa==""?"Mi empresa":d.Empresa;caja.Text="L "+filas.Where(x=>string.Equals(x.Cuenta,"Caja",StringComparison.OrdinalIgnoreCase)).Sum(x=>x.Debe-x.Haber).ToString("N2");valorStock.Text="L "+d.Items.Sum(x=>x.Costo*x.Stock).ToString("N2");
 }
 void Cobranza(){
 var pendientes=d.Movimientos.Select((o,i)=>new{Venta=o,Numero=i+1}).Where(x=>x.Venta.Credito>0&&d.Saldo(x.Numero)>0).ToList();
 if(pendientes.Count==0){MessageBox.Show("No hay saldos pendientes. Use Vender a crédito en Ventas para registrar una cuenta por cobrar.","Cobranza");return;}
 FlowLayoutPanel panel;
 using(var f=Dialogo("Cobranza",375,out panel)){
 var lista=new ComboBox{Width=470,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=640};
 foreach(var x in pendientes)lista.Items.Add("#"+x.Numero+"   "+x.Venta.Fecha.ToString("dd/MM/yyyy")+"   "+x.Venta.Cliente);
 panel.Controls.Add(lista);panel.SetFlowBreak(lista,true);
 var saldo=Rotulo(panel,"Seleccione la venta pendiente");saldo.ForeColor=verde;panel.SetFlowBreak(saldo,true);
 var monto=Fila(panel,"Importe a cobrar (L)");
 var medio=new ComboBox{Width=190,DropDownStyle=ComboBoxStyle.DropDownList};
 medio.Items.AddRange(new object[]{"Efectivo","Transferencia"});medio.SelectedIndex=0;
 Rotulo(panel,"Medio de pago");panel.Controls.Add(medio);panel.SetFlowBreak(medio,true);
 lista.SelectedIndexChanged+=(s,e)=>{
 var valor=d.Saldo(pendientes[lista.SelectedIndex].Numero);
 saldo.Text="Saldo pendiente L "+valor.ToString("N2");monto.Text=valor.ToString("F2",CultureInfo.InvariantCulture);
 };
 var ayuda=Rotulo(panel,"Para un abono parcial, cambie el importe.");panel.SetFlowBreak(ayuda,true);
 Boton(panel,"Registrar cobro",()=>{
 if(lista.SelectedIndex<0)throw new Exception("Seleccione una venta.");
 var x=pendientes[lista.SelectedIndex];decimal valor=Dinero(monto);
 if(valor>d.Saldo(x.Numero))throw new Exception("El importe supera el saldo pendiente.");
 if(MessageBox.Show("¿Registrar L "+valor.ToString("N2")+" de "+x.Venta.Cliente+" por "+medio.Text+"?","Confirmar cobro",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 Confirmar(()=>d.Cobrar(x.Numero,valor,medio.Text));f.DialogResult=DialogResult.OK;
 });
 if(MostrarDialogo(f,this)==DialogResult.OK&&MessageBox.Show("Cobro registrado. ¿Imprimir recibo?","GALIA",MessageBoxButtons.YesNo)==DialogResult.Yes)Imprimir(d.Movimientos.Count-1);
 }
 }
 void ReporteCobros(){
 using(var f=new Form{Text="GALIA | Reporte de cobros",Font=fuente,ClientSize=new Size(924,540),MinimumSize=new Size(850,460),StartPosition=FormStartPosition.CenterParent,BackColor=fondo,Padding=new Padding(16),Icon=Icon}){
 var arriba=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(0,0,0,8)};
 var periodo=new ComboBox{Width=120,DropDownStyle=ComboBoxStyle.DropDownList};
 periodo.Items.AddRange(new object[]{"Diario","Mensual","Trimestral","Anual"});periodo.SelectedIndex=0;
 var fecha=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy",Width=130,MaxDate=DateTime.Today};
 var tipo=new ComboBox{Width=175,DropDownStyle=ComboBoxStyle.DropDownList};
 tipo.Items.AddRange(new object[]{"Todos los cobros","Solo cobranza","Solo contado"});tipo.SelectedIndex=0;
 arriba.Controls.AddRange(new Control[]{periodo,fecha,tipo});
 var info=new Label{Dock=DockStyle.Top,Height=46,ForeColor=azul,Font=new Font(fuente,FontStyle.Bold)};
 var tabla=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,RowHeadersVisible=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,ColumnHeadersHeight=36,RowTemplate={Height=34}};
 tabla.EnableHeadersVisualStyles=false;
 tabla.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(227,235,245);
 tabla.ColumnHeadersDefaultCellStyle.ForeColor=azul;
 tabla.DefaultCellStyle.SelectionBackColor=Color.FromArgb(220,246,241);
 tabla.DefaultCellStyle.SelectionForeColor=verde;
 tabla.AlternatingRowsDefaultCellStyle.BackColor=fondo;
 tabla.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;tabla.GridColor=fondo;
 var totales=new Label{Dock=DockStyle.Bottom,Height=54,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",11,FontStyle.Bold),ForeColor=verde};
 f.Controls.Add(tabla);f.Controls.Add(totales);f.Controls.Add(info);f.Controls.Add(arriba);
 List<Pago> pagos=null;
 Action consultar=()=>{
 int p=periodo.SelectedIndex;var inicio=Datos.InicioPeriodo(fecha.Value,p);
 var fin=Datos.FinPeriodo(inicio,p).AddDays(-1);
 pagos=d.Cobros(fecha.Value,p).Where(x=>tipo.SelectedIndex==0||(tipo.SelectedIndex==1?x.Tipo!="Contado":x.Tipo=="Contado")).ToList();
 info.Text=periodo.Text+"   ·   "+inicio.ToString("dd/MM/yyyy")+" al "+fin.ToString("dd/MM/yyyy")+"   ·   "+tipo.Text+"   ·   "+pagos.Count+(pagos.Count==1?" registro":" registros");
 tabla.DataSource=pagos.Select(x=>new{x.Nº,Fecha=x.Fecha.ToString("dd/MM/yyyy HH:mm"),x.Cliente,x.Tipo,x.Medio,Importe=x.Monto}).ToList();
 if(tabla.Columns.Count==6){
 tabla.Columns[0].FillWeight=40;tabla.Columns[1].FillWeight=130;tabla.Columns[2].FillWeight=165;
 tabla.Columns[5].DefaultCellStyle.Format="N2";tabla.Columns[5].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
 }
 decimal contado=pagos.Where(x=>x.Tipo=="Contado").Sum(x=>x.Monto),totalPagos=pagos.Sum(x=>x.Monto);
 totales.Text="Cobranza L "+(totalPagos-contado).ToString("N2")+"      Contado L "+contado.ToString("N2")+"      Total L "+totalPagos.ToString("N2");
 };
 periodo.SelectedIndexChanged+=(s,e)=>consultar();fecha.ValueChanged+=(s,e)=>consultar();tipo.SelectedIndexChanged+=(s,e)=>consultar();
 Boton(arriba,"Imprimir reporte",()=>ImprimirTexto("GALIA · REPORTE DE COBROS\n"+d.Empresa+" · RTN "+d.RTN+"\n"+info.Text+"\n\n"+string.Join("\n",pagos.Select(x=>"#"+x.Nº+"  "+x.Fecha.ToString("dd/MM/yyyy HH:mm")+"  "+x.Cliente+"  "+x.Tipo+"  "+x.Medio+"  L "+x.Monto.ToString("N2")))+"\n\n"+totales.Text));
 Boton(arriba,"Imprimir recibo",()=>{if(tabla.CurrentRow!=null)Imprimir((int)tabla.CurrentRow.Cells[0].Value-1);});
 consultar();MostrarDialogo(f,this);
 }
 }
 void Imprimir(int k){
 if(k<0||d.Movimientos[k].Detalle=="")throw new Exception("Seleccione una venta o un cobro en el diario.");
 var o=d.Movimientos[k];string texto="GALIA · CONTROL INTERNO #"+(k+1)+"\nSIN VALOR FISCAL\n"+o.Fecha.ToString("dd/MM/yyyy HH:mm")+"\n"+o.Detalle;
 ImprimirTexto(texto);
 }
 static void PrepararImpresion(PrintDocument doc,string texto,Font fuenteDoc){
 string pendiente=texto;
 doc.BeginPrint+=(s,e)=>pendiente=texto;
 doc.PrintPage+=(s,e)=>{
 var papel=e.PageSettings.PrintableArea;
 var area=new RectangleF(15,15,papel.Width-30,papel.Height-30);
 if(area.Width<=0||area.Height<=0)throw new Exception("Revise el tamaño del papel.");
 int n,lineas;
 e.Graphics.MeasureString(pendiente,fuenteDoc,area.Size,StringFormat.GenericDefault,out n,out lineas);
 if(n<=0)throw new Exception("Revise el tamaño del papel.");
 e.Graphics.DrawString(pendiente.Substring(0,n),fuenteDoc,Brushes.Black,area);
 pendiente=pendiente.Substring(n);e.HasMorePages=pendiente.Length>0;
 };
 }
 void ImprimirTexto(string texto){
 if(string.IsNullOrWhiteSpace(texto))throw new Exception("No hay contenido para imprimir.");
 using(var doc=new PrintDocument{DocumentName="GALIA · "+texto.Split('\n')[0].Trim()})
 using(var tipo=new Font("Arial",9))
 using(var ventana=new Form{Text="GALIA | Vista previa de impresión",Icon=Icon,StartPosition=FormStartPosition.CenterParent,Size=new Size(990,740),MinimumSize=new Size(730,460),Font=fuente,BackColor=fondo}){
 PrepararImpresion(doc,texto,tipo);
 var vista=new PrintPreviewControl{Dock=DockStyle.Fill,Document=doc,AutoZoom=true,UseAntiAlias=true,BackColor=Color.FromArgb(71,88,110)};
 var barra=new FlowLayoutPanel{Dock=DockStyle.Top,Height=62,Padding=new Padding(8,7,0,0),WrapContents=false,BackColor=Color.White};
 ventana.Controls.Add(vista);ventana.Controls.Add(barra);
 int paginas=0;
 var numero=new Label{Width=110,Height=40,TextAlign=ContentAlignment.MiddleCenter,ForeColor=azul,Text="Preparando…"};
 Boton(barra,"Anterior",()=>vista.StartPage=Math.Max(0,vista.StartPage-1));
 barra.Controls.Add(numero);
 Boton(barra,"Siguiente",()=>{if(vista.StartPage+1<paginas)vista.StartPage++;});
 var zoom=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=112,Margin=new Padding(8,10,8,0)};
 zoom.Items.AddRange(new object[]{"Página","75 %","100 %","125 %","150 %","200 %"});zoom.SelectedIndex=0;
 zoom.SelectedIndexChanged+=(s,e)=>{
 if(zoom.SelectedIndex==0)vista.AutoZoom=true;
 else vista.Zoom=new double[]{1,.75,1,1.25,1.5,2}[zoom.SelectedIndex];
 };
 barra.Controls.Add(zoom);
 Boton(barra,"Imprimir…",()=>{
 using(var dlg=new PrintDialog{Document=doc,UseEXDialog=true}){
 if(dlg.ShowDialog(ventana)!=DialogResult.OK)return;
 doc.Print();ventana.Close();
 }
 });
 Boton(barra,"Cerrar",()=>ventana.Close());
 var acciones=barra.Controls.OfType<Button>().ToArray();
 ventana.CancelButton=acciones[3];
 Action actualizar=()=>{
 acciones[0].Enabled=vista.StartPage>0;
 acciones[1].Enabled=vista.StartPage+1<paginas;
 acciones[2].Enabled=paginas>0;
 if(paginas>0)numero.Text="Pág. "+(vista.StartPage+1)+" de "+paginas;
 };
 vista.StartPageChanged+=(s,e)=>actualizar();
 doc.BeginPrint+=(s,e)=>paginas=0;
 doc.PrintPage+=(s,e)=>paginas++;
 doc.EndPrint+=(s,e)=>{if(!ventana.IsDisposed&&ventana.IsHandleCreated)ventana.BeginInvoke(actualizar);};
 actualizar();MostrarDialogo(ventana,Form.ActiveForm??this);
 }
 }
 static string Libro(string raiz,string id){
 if(!System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[0-9]{14}\z"))throw new Exception("El RTN debe tener 14 dígitos.");
 return Path.Combine(raiz,id,"libros.xml");
 }
 static TextBox Fila(Control p,string titulo,bool clave=false){
 var etiqueta=Rotulo(p,titulo);
 etiqueta.AutoSize=false;etiqueta.Size=new Size(174,27);
 var t=new TextBox{Width=275,UseSystemPasswordChar=clave,Margin=new Padding(3,6,3,6)};
 p.Controls.Add(t);((FlowLayoutPanel)p).SetFlowBreak(t,true);return t;
 }
 static Form Dialogo(string titulo,int alto,out FlowLayoutPanel panel){
 var f=new Form{Text="GALIA | "+titulo,ClientSize=new Size(537,alto),StartPosition=FormStartPosition.CenterScreen,Font=fuente,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)};
 panel=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20,12,12,12),AutoScroll=true};
 f.Controls.Add(panel);
 Encabezado(panel,titulo);
 return f;
 }
 static void Encabezado(FlowLayoutPanel panel,string titulo){
 var l=Rotulo(panel,titulo);l.ForeColor=verde;l.Font=new Font("Segoe UI",14,FontStyle.Bold);
 panel.SetFlowBreak(l,true);
 }
 static TextBox CampoAcceso(Form f,string titulo,int y,bool secreto,int orden){
 TextoUI(f,titulo,34,y,370,24,10,azul,true);
 var borde=new Panel{Left=34,Top=y+28,Width=406,Height=46,BackColor=Color.FromArgb(205,217,233),TabIndex=orden};
 f.Controls.Add(borde);
 var caja=new Panel{Left=1,Top=1,Width=404,Height=44,BackColor=Color.White};
 borde.Controls.Add(caja);
 var icono=TextoUI(caja,secreto?"\uE72E":"\uE77B",14,0,31,44,13,gris);
 icono.Font=new Font("Segoe MDL2 Assets",13);
 var campo=new TextBox{AccessibleName=titulo,Name=titulo,Left=48,Top=11,Width=340,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",12),ForeColor=azul,UseSystemPasswordChar=secreto,TabIndex=0};
 caja.Controls.Add(campo);
 campo.Enter+=(s,e)=>borde.BackColor=icono.ForeColor=verde;
 campo.Leave+=(s,e)=>{borde.BackColor=Color.FromArgb(205,217,233);icono.ForeColor=gris;};
 caja.Click+=(s,e)=>campo.Focus();icono.Click+=(s,e)=>campo.Focus();
 return campo;
 }
 static Usuario Acceso(Datos datos,bool crear,string ruta=null){
 var anterior=EscalaSelector(new IntPtr(-2));
 try{return FormularioAcceso(datos,crear,ruta);}finally{if(anterior!=IntPtr.Zero)EscalaSelector(anterior);}
 }
 static Usuario FormularioAcceso(Datos datos,bool crear,string ruta=null){
 bool primero=datos.Usuarios.Count==0;
 crear=crear||primero;
 string titulo=primero?"Crear administrador":crear?"Crear usuario":"Iniciar sesión";
 int pie=crear?508:ruta==null?390:426;
 using(var f=new Form{Text="GALIA  |  "+titulo,Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),AutoScaleMode=AutoScaleMode.None,ClientSize=new Size(474,pie+86),StartPosition=FormStartPosition.CenterScreen,Font=fuente,BackColor=fondo,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
 var banda=new Panel{Width=474,Height=110,BackColor=azul};
 banda.Paint+=Portada;f.Controls.Add(banda);
 TextoUI(f,titulo,31,123,412,40,18,azul,true);
 var empresa=TextoUI(f,datos.Empresa,33,164,222,28,11,verde,true);
 var rtn=TextoUI(f,"RTN  "+datos.RTN,257,164,184,28,10,gris);
 rtn.TextAlign=ContentAlignment.MiddleRight;
 var nombre=CampoAcceso(f,"Usuario",205,false,0);
 var clave=CampoAcceso(f,"Contraseña",293,true,1);
 if(!crear&&ruta!=null){
 var enlace=new LinkLabel{Text="¿Olvidaste tu usuario o contraseña?",Left=34,Top=379,Width=406,Height=38,LinkColor=verde,TextAlign=ContentAlignment.MiddleRight,TabIndex=2};
 enlace.LinkClicked+=(s,e)=>Intentar(()=>{
 string recuperado=Recuperar(datos,ruta);
 if(recuperado==null)return;
 nombre.Text=recuperado;clave.Clear();clave.Focus();
 MessageBox.Show("Tu usuario es "+recuperado+". Ingresa con tu nueva contraseña.","GALIA");
 });
 f.Controls.Add(enlace);
 }
 var repetir=crear?CampoAcceso(f,"Confirmar contraseña",378,true,2):null;
 var admin=new CheckBox{Text="Administrador",AutoSize=true,Left=301,Top=467,ForeColor=azul,TabIndex=3};
 if(crear){
 TextoUI(f,"Usa al menos 10 caracteres.",34,461,254,31,10,gris);
 if(!primero)f.Controls.Add(admin);
 }
 var panel=new Panel{Left=34,Top=pie,Width=406,Height=48,TabIndex=4};
 f.Controls.Add(panel);

 Usuario elegido=null;
 Boton(panel,crear?"Crear usuario":"Ingresar",()=>{
 var actual=datos.Buscar(Req(nombre));
 if(crear){
 if(actual!=null)throw new Exception("El usuario ya existe en esta empresa.");
 if(clave.Text!=repetir.Text)throw new Exception("Las contraseñas no coinciden.");
 elegido=Usuario.Crear(nombre.Text,clave.Text,primero||admin.Checked);
 }else{
 if(actual==null||actual.Desactivado||!actual.Verificar(clave.Text)){clave.Clear();throw new Exception("Usuario o contraseña incorrectos.");}
 elegido=actual;
 }
 f.DialogResult=DialogResult.OK;
 });
 f.AcceptButton=(Button)panel.Controls[panel.Controls.Count-1];
 var enviar=(Button)f.AcceptButton;
 enviar.AutoSize=false;enviar.Dock=DockStyle.Fill;enviar.Padding=Padding.Empty;
 enviar.Font=new Font("Segoe UI",11,FontStyle.Bold);enviar.Text=crear?"Crear usuario    →":"Ingresar    →";
 enviar.FlatAppearance.MouseOverBackColor=Color.FromArgb(0,99,90);
 using(var pantalla=Graphics.FromHwnd(IntPtr.Zero)){
 float escala=pantalla.DpiX/96f;
 if(escala!=1f)f.Scale(new SizeF(escala,escala));
 }
 f.ActiveControl=nombre;
 return f.ShowDialog()==DialogResult.OK?elegido:null;
 }
 }
 static readonly string[] herramientas={"Ventas","Inventario","Diario","Balance","Clientes","Proveedores","Citas","Reservas","Proyectos","Órdenes","Producción","Compras","Entregas","Reposición","Cobranza","Cotizaciones","Mantenimiento"};
 static readonly string[] paginas=herramientas.Select(x=>x=="Balance"?"Balance de comprobación":x).ToArray();
 class Perfil{
 public Color Acento;
 public string Lista;
 public string Sector;
 public Perfil(int color,string sector,string lista){Sector=sector;Acento=Color.FromArgb(255,Color.FromArgb(color));Lista=lista;}
 }
 static readonly Dictionary<string,Perfil> rubros=new Dictionary<string,Perfil>(StringComparer.OrdinalIgnoreCase){
 {"Comercio minorista",new Perfil(0x006D82,"tienda","Ventas,Inventario,Diario,Clientes,Proveedores,Compras,Reposición,Cobranza")},
 {"Supermercados",new Perfil(0x006D82,"tienda","Ventas,Inventario,Diario,Clientes,Proveedores,Compras,Reposición,Cobranza")},
 {"Pulperías y abarroterías",new Perfil(0x006D82,"tienda","Ventas,Inventario,Diario,Clientes,Proveedores,Compras,Reposición,Cobranza")},
 {"Tiendas de ropa",new Perfil(0x006D82,"tienda","Ventas,Inventario,Diario,Clientes,Proveedores,Compras,Reposición,Cobranza")},
 {"Librerías y papelerías",new Perfil(0x006D82,"tienda","Ventas,Inventario,Diario,Clientes,Proveedores,Compras,Reposición,Cobranza")},
 {"Farmacias",new Perfil(0x006D82,"tienda","Ventas,Inventario,Diario,Clientes,Proveedores,Compras,Reposición,Cobranza")},
 {"Ferreterías",new Perfil(0x006D82,"tienda","Ventas,Inventario,Diario,Clientes,Proveedores,Compras,Reposición,Cobranza")},
 {"Comercio mayorista",new Perfil(0x2557A0,"distribucion","Ventas,Inventario,Diario,Balance,Clientes,Proveedores,Compras,Entregas,Reposición,Cobranza,Cotizaciones")},
 {"Distribución",new Perfil(0x2557A0,"distribucion","Ventas,Inventario,Diario,Balance,Clientes,Proveedores,Compras,Entregas,Reposición,Cobranza,Cotizaciones")},
 {"Importación y exportación",new Perfil(0x2557A0,"distribucion","Ventas,Inventario,Diario,Balance,Clientes,Proveedores,Compras,Entregas,Reposición,Cobranza,Cotizaciones")},
 {"Comercio electrónico",new Perfil(0x2557A0,"distribucion","Ventas,Inventario,Diario,Balance,Clientes,Proveedores,Compras,Entregas,Reposición,Cobranza,Cotizaciones")},
 {"Restaurantes y cafeterías",new Perfil(0xA34320,"cocina","Ventas,Inventario,Diario,Balance,Clientes,Proveedores,Reservas,Producción,Compras")},
 {"Panaderías y reposterías",new Perfil(0xA34320,"cocina","Ventas,Inventario,Diario,Balance,Clientes,Proveedores,Reservas,Producción,Compras")},
 {"Catering y eventos",new Perfil(0xA34320,"cocina","Ventas,Inventario,Diario,Balance,Clientes,Proveedores,Reservas,Producción,Compras")},
 {"Hoteles y hospedajes",new Perfil(0x8B3861,"reservas","Diario,Balance,Clientes,Reservas,Cotizaciones")},
 {"Turismo y excursiones",new Perfil(0x8B3861,"reservas","Diario,Balance,Clientes,Reservas,Cotizaciones")},
 {"Alquiler de vehículos",new Perfil(0x8B3861,"reservas","Diario,Balance,Clientes,Reservas,Cotizaciones")},
 {"Salones de eventos",new Perfil(0x8B3861,"reservas","Diario,Balance,Clientes,Reservas,Cotizaciones")},
 {"Servicios profesionales",new Perfil(0x64419A,"servicios","Diario,Balance,Clientes,Citas,Proyectos,Cotizaciones")},
 {"Consultoría",new Perfil(0x64419A,"servicios","Diario,Balance,Clientes,Citas,Proyectos,Cotizaciones")},
 {"Servicios legales",new Perfil(0x64419A,"servicios","Diario,Balance,Clientes,Citas,Proyectos,Cotizaciones")},
 {"Despachos contables",new Perfil(0x64419A,"servicios","Diario,Balance,Clientes,Citas,Proyectos,Cotizaciones")},
 {"Arquitectura",new Perfil(0x64419A,"servicios","Diario,Balance,Clientes,Citas,Proyectos,Cotizaciones")},
 {"Desarrollo de software",new Perfil(0x64419A,"servicios","Diario,Balance,Clientes,Citas,Proyectos,Cotizaciones")},
 {"Publicidad y diseño",new Perfil(0x64419A,"servicios","Diario,Balance,Clientes,Citas,Proyectos,Cotizaciones")},
 {"Clínicas médicas",new Perfil(0x00756B,"salud","Diario,Balance,Clientes,Citas")},
 {"Odontología",new Perfil(0x00756B,"salud","Diario,Balance,Clientes,Citas")},
 {"Psicología",new Perfil(0x00756B,"salud","Diario,Balance,Clientes,Citas")},
 {"Fisioterapia",new Perfil(0x00756B,"salud","Diario,Balance,Clientes,Citas")},
 {"Servicios veterinarios",new Perfil(0x00756B,"salud","Diario,Balance,Clientes,Citas")},
 {"Salones de belleza",new Perfil(0x9B326A,"belleza","Ventas,Inventario,Clientes,Proveedores,Citas,Compras")},
 {"Barberías",new Perfil(0x9B326A,"belleza","Ventas,Inventario,Clientes,Proveedores,Citas,Compras")},
 {"Spa y estética",new Perfil(0x9B326A,"belleza","Ventas,Inventario,Clientes,Proveedores,Citas,Compras")},
 {"Construcción",new Perfil(0x8A5511,"obras","Inventario,Diario,Balance,Clientes,Proveedores,Proyectos,Compras,Cotizaciones")},
 {"Ingeniería civil",new Perfil(0x8A5511,"obras","Inventario,Diario,Balance,Clientes,Proveedores,Proyectos,Compras,Cotizaciones")},
 {"Instalaciones eléctricas",new Perfil(0x8A5511,"obras","Inventario,Diario,Balance,Clientes,Proveedores,Proyectos,Compras,Cotizaciones")},
 {"Bienes raíces",new Perfil(0x8A5511,"obras","Inventario,Diario,Balance,Clientes,Proveedores,Proyectos,Compras,Cotizaciones")},
 {"Manufactura",new Perfil(0x465B89,"industria","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Reposición")},
 {"Industria textil",new Perfil(0x465B89,"industria","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Reposición")},
 {"Carpintería",new Perfil(0x465B89,"industria","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Reposición")},
 {"Metalurgia",new Perfil(0x465B89,"industria","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Reposición")},
 {"Imprentas",new Perfil(0x465B89,"industria","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Reposición")},
 {"Agricultura y ganadería",new Perfil(0x367029,"campo","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Mantenimiento")},
 {"Caficultura",new Perfil(0x367029,"campo","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Mantenimiento")},
 {"Pesca y acuicultura",new Perfil(0x367029,"campo","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Mantenimiento")},
 {"Avicultura",new Perfil(0x367029,"campo","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Mantenimiento")},
 {"Viveros",new Perfil(0x367029,"campo","Inventario,Diario,Balance,Clientes,Proveedores,Producción,Compras,Mantenimiento")},
 {"Talleres mecánicos",new Perfil(0xAD332C,"taller","Ventas,Inventario,Clientes,Proveedores,Órdenes,Compras,Reposición,Cotizaciones,Mantenimiento")},
 {"Reparación de celulares",new Perfil(0xAD332C,"taller","Ventas,Inventario,Clientes,Proveedores,Órdenes,Compras,Reposición,Cotizaciones,Mantenimiento")},
 {"Soporte técnico",new Perfil(0xAD332C,"taller","Ventas,Inventario,Clientes,Proveedores,Órdenes,Compras,Reposición,Cotizaciones,Mantenimiento")},
 {"Refrigeración",new Perfil(0xAD332C,"taller","Ventas,Inventario,Clientes,Proveedores,Órdenes,Compras,Reposición,Cotizaciones,Mantenimiento")},
 {"Transporte y logística",new Perfil(0x305D72,"rutas","Diario,Balance,Clientes,Proveedores,Entregas,Mantenimiento")},
 {"Mensajería y paquetería",new Perfil(0x305D72,"rutas","Diario,Balance,Clientes,Proveedores,Entregas,Mantenimiento")},
 {"Transporte de pasajeros",new Perfil(0x305D72,"rutas","Diario,Balance,Clientes,Proveedores,Entregas,Mantenimiento")},
 {"Educación y academias",new Perfil(0x574587,"formacion","Diario,Balance,Clientes,Citas,Proyectos")},
 {"Gimnasios y deportes",new Perfil(0x574587,"formacion","Diario,Balance,Clientes,Citas,Proyectos")},
 {"Organizaciones sin fines de lucro",new Perfil(0x574587,"formacion","Diario,Balance,Clientes,Citas,Proyectos")},
 {"Otro",new Perfil(0x007766,"general","Ventas,Inventario,Diario,Balance,Clientes,Proveedores")},
 };
 static Perfil Tema(string nombre){
 Perfil p;
 return rubros.TryGetValue((nombre??"").Trim(),out p)?p:rubros["Otro"];
 }
 static Color Mezcla(Color a,Color b,int porcentaje){
 int otro=100-porcentaje;
 return Color.FromArgb((a.R*otro+b.R*porcentaje)/100,(a.G*otro+b.G*porcentaje)/100,(a.B*otro+b.B*porcentaje)/100);
 }
 static readonly Dictionary<string,string[]> requiere=new Dictionary<string,string[]>{
 {"Ventas",new[]{"Inventario"}},{"Citas",new[]{"Clientes"}},{"Reservas",new[]{"Clientes"}},
 {"Proyectos",new[]{"Clientes"}},{"Órdenes",new[]{"Clientes","Inventario"}},
 {"Producción",new[]{"Inventario"}},{"Compras",new[]{"Proveedores","Inventario"}},
 {"Entregas",new[]{"Clientes"}},{"Reposición",new[]{"Inventario"}},
 {"Cobranza",new[]{"Diario","Clientes"}},{"Cotizaciones",new[]{"Clientes"}}
 };
 static void Dependencias(HashSet<string> seleccion,string nombre,bool activo){
 if(activo){
 seleccion.Add(nombre);
 if(requiere.ContainsKey(nombre))foreach(string padre in requiere[nombre])Dependencias(seleccion,padre,true);
 }else{
 seleccion.Remove(nombre);
 foreach(var par in requiere.Where(x=>x.Value.Contains(nombre)))Dependencias(seleccion,par.Key,false);
 }
 }
 void AplicarHerramientas(){
 if(d.Herramientas==null)return;
 var seleccion=d.Herramientas.Split(',');
 foreach(TabPage pagina in tabs.TabPages.Cast<TabPage>().ToArray()){
 int i=Array.IndexOf(paginas,pagina.Text);
 if(i>=0&&!seleccion.Contains(herramientas[i])){
 tabs.TabPages.Remove(pagina);
 Disposed+=(s,e)=>pagina.Dispose();
 }
 }
 }
 static readonly string[] campos={"Motivo de la cita","Mesa, habitación o recurso","Proyecto y alcance","Equipo y trabajo solicitado","Lote de producción","Referencia de compra","Destino y guía","","","Producto o servicio","Activo y tarea"};
 void Operaciones(){
 if(d.Herramientas==null)return;
 foreach(string tipo in herramientas.Skip(6).Where(x=>d.Herramientas.Split(',').Contains(x)))PanelOperacion(tipo);
 }
 void PanelOperacion(string tipo){
 DataGridView tabla;
 var barra=Pagina(tipo,out tabla);
 var pagina=tabla.Parent;
 if(tipo=="Reposición"){
 var limite=new NumericUpDown{Maximum=1000000,Value=5,Width=90,Margin=new Padding(5,8,5,5)};
 Rotulo(barra,"Existencias iguales o inferiores a");barra.Controls.Add(limite);
 Action listar=()=>tabla.DataSource=d.Items.Where(i=>i.Stock<=limite.Value).OrderBy(i=>i.Stock).Select(i=>new{i.Codigo,i.Producto,i.Stock,i.Costo}).ToList();
 limite.ValueChanged+=(s,e)=>listar();pagina.Enter+=(s,e)=>listar();listar();return;
 }
 if(tipo=="Cobranza"){
 Action listar=()=>tabla.DataSource=d.Movimientos.Select((v,i)=>new{Venta=i+1,v.Cliente,v.Fecha,v.Credito,Saldo=v.Credito>0?d.Saldo(i+1):0}).Where(x=>x.Saldo>0).ToList();
 Boton(barra,"Registrar abono",()=>{Cobranza();listar();});
 Boton(barra,"Reporte de cobros",ReporteCobros);pagina.Enter+=(s,e)=>listar();listar();return;
 }
 string campo=campos[Array.IndexOf(herramientas,tipo)-6];
 var abiertos=new CheckBox{Text="Solo pendientes",AutoSize=true,Margin=new Padding(10,10,6,6)};
 Action refrescar=()=>{
 tabla.DataSource=d.Tareas.Where(x=>x.Tipo==tipo&&(!abiertos.Checked||x.Estado=="Pendiente")).OrderBy(x=>x.Fecha)
 .Select(x=>new{x.Id,x.Fecha,x.Detalle,x.Contacto,x.Producto,x.Unidades,x.Importe,x.Estado}).ToList();
 if(tabla.Columns.Count==0)return;
 tabla.Columns["Id"].Visible=false;
 tabla.Columns["Fecha"].DefaultCellStyle.Format="dd/MM/yyyy HH:mm";
 tabla.Columns["Fecha"].FillWeight=184;
 tabla.Columns["Estado"].FillWeight=130;
 tabla.Columns["Unidades"].HeaderText="Uds.";
 tabla.Columns["Unidades"].FillWeight=62;
 tabla.Columns["Detalle"].FillWeight=160;
 tabla.Columns["Importe"].DefaultCellStyle.Format="N2";
 tabla.Columns["Contacto"].Visible=tipo!="Producción"&&tipo!="Mantenimiento";
 tabla.Columns["Producto"].Visible=tabla.Columns["Unidades"].Visible=ConProducto(tipo);
 };
 tabla.CellFormatting+=(s,e)=>{
 if(e.ColumnIndex<0||tabla.Columns[e.ColumnIndex].Name!="Estado")return;
 var estadoFila=Convert.ToString(e.Value);
 var tinta=estadoFila=="Completado"?Color.FromArgb(16,112,76):estadoFila=="Cancelado"?Color.Firebrick:Color.FromArgb(140,83,12);
 e.CellStyle.ForeColor=e.CellStyle.SelectionForeColor=tinta;
 e.CellStyle.BackColor=e.CellStyle.SelectionBackColor=Mezcla(Color.White,tinta,9);
 e.CellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
 };
 tabla.Paint+=(s,e)=>{if(tabla.Rows.Count==0)TextRenderer.DrawText(e.Graphics,"Sin registros para mostrar",fuente,new Rectangle(0,Px(65),tabla.Width,Px(40)),gris,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
 Boton(barra,"Nuevo registro",()=>{NuevaTarea(tipo,campo);refrescar();});
 Action<string> estado=valor=>{
 if(tabla.CurrentRow==null)throw new Exception("Seleccione un registro.");
 var tarea=d.Tareas.Single(x=>x.Id==(string)tabla.CurrentRow.Cells["Id"].Value);
 Confirmar(()=>tarea.Estado=valor);refrescar();
 };
 Boton(barra,"Completar",()=>estado("Completado"));Boton(barra,"Cancelar",()=>estado("Cancelado"));Boton(barra,"Reabrir",()=>estado("Pendiente"));
 barra.Controls.Add(abiertos);abiertos.CheckedChanged+=(s,e)=>refrescar();
 barra.SetFlowBreak(abiertos,true);
 Rotulo(barra,campo+"  ·  Planificación en L. No modifica existencias ni genera asientos.");
 pagina.Enter+=(s,e)=>refrescar();refrescar();
 }
 static bool ConProducto(string tipo){return tipo=="Producción"||tipo=="Compras"||tipo=="Órdenes";}
 void NuevaTarea(string tipo,string campo){
 FlowLayoutPanel panel;
 using(var f=Dialogo(tipo+" · Nuevo registro",440,out panel)){
 var descripcion=Fila(panel,campo);
 Rotulo(panel,"Fecha y hora");
 var fecha=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy HH:mm",Width=230};
 panel.Controls.Add(fecha);panel.SetFlowBreak(fecha,true);
 var contacto=new ComboBox{Width=290,DropDownStyle=ComboBoxStyle.DropDownList};
 bool compra=tipo=="Compras",cliente=tipo!="Producción"&&tipo!="Mantenimiento"&&!compra;
 if(cliente||compra){
 Rotulo(panel,compra?"Proveedor":"Cliente");
 contacto.Items.AddRange(d.Directorio(compra).Select(x=>x.Nombre).ToArray());
 if(contacto.Items.Count==0)throw new Exception(compra?"Agregue un proveedor en Proveedores.":"Agregue un cliente en Clientes.");
 panel.Controls.Add(contacto);panel.SetFlowBreak(contacto,true);
 }
 var producto=new ComboBox{Width=300,DropDownStyle=ComboBoxStyle.DropDownList};
 var cantidad=new NumericUpDown{Minimum=1,Maximum=1000000};
 if(ConProducto(tipo)){
 Rotulo(panel,tipo=="Órdenes"?"Repuesto opcional":"Producto");
 producto.Items.AddRange(d.Items.Select(i=>i.Codigo+" · "+i.Producto).ToArray());
 if(producto.Items.Count==0&&tipo!="Órdenes")throw new Exception("Agregue un producto en Inventario.");
 panel.Controls.Add(producto);panel.SetFlowBreak(producto,true);
 Rotulo(panel,"Unidades");panel.Controls.Add(cantidad);panel.SetFlowBreak(cantidad,true);
 }
 var importe=Fila(panel,"Importe previsto (L)");importe.Text="0";
 Boton(panel,"Guardar",()=>{
 if((cliente||compra)&&contacto.SelectedIndex<0)throw new Exception("Seleccione el contacto.");
 if(ConProducto(tipo)&&tipo!="Órdenes"&&producto.SelectedIndex<0)throw new Exception("Seleccione el producto.");
 decimal monto;
 if(!decimal.TryParse(importe.Text,out monto)||monto<0||monto!=Math.Round(monto,2))throw new Exception("Revise el importe.");
 var tarea=new Tarea{Tipo=tipo,Detalle=Req(descripcion),Fecha=fecha.Value,Contacto=contacto.Text,Producto=producto.Text,Unidades=producto.SelectedIndex<0?0:(int)cantidad.Value,Importe=monto};
 Confirmar(()=>d.Tareas.Add(tarea));f.DialogResult=DialogResult.OK;
 });
 MostrarDialogo(f,this);
 }
 }
 static bool Asistente(Datos datos,bool nueva){
 FlowLayoutPanel panel;
 using(var f=Dialogo(nueva?"2 de 2 · Rubro y herramientas":"Rubro y herramientas",536,out panel)){
 var texto=Rotulo(panel,"Elige el rubro de la empresa o escribe uno propio.");
 panel.SetFlowBreak(texto,true);
 var rubro=new ComboBox{Width=455,MaxLength=90,Text=datos.Rubro,Margin=new Padding(6)};
 rubro.Items.AddRange(rubros.Keys.OrderBy(x=>x).ToArray());panel.Controls.Add(rubro);panel.SetFlowBreak(rubro,true);
 rubro.AutoCompleteMode=AutoCompleteMode.SuggestAppend;rubro.AutoCompleteSource=AutoCompleteSource.ListItems;
 var muestra=Rotulo(panel,"");muestra.AutoSize=false;muestra.Size=new Size(455,38);muestra.ForeColor=Color.White;muestra.TextAlign=ContentAlignment.MiddleLeft;panel.SetFlowBreak(muestra,true);
 var nota=Rotulo(panel,"Al quitar un requisito se desactivan sus herramientas.");
 panel.SetFlowBreak(nota,true);
 var listaPanel=new FlowLayoutPanel{Width=470,Height=255,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};
 panel.Controls.Add(listaPanel);panel.SetFlowBreak(listaPanel,true);
 string[] detalle={"Registrar ventas","Productos y existencias","Asientos contables","Saldos por cuenta","Directorio de clientes","Directorio de proveedores","Agendar atención","Mesas, habitaciones y recursos","Plazos y presupuesto","Trabajos y repuestos","Planificar lotes","Pedidos a proveedores","Destinos y guías","Alertas de existencias bajas","Saldos y abonos","Presupuestos por cliente","Programar revisiones"};
 var opciones=new List<CheckBox>();
 bool cambiando=false;
 Action<HashSet<string>> pintar=seleccion=>{
 cambiando=true;
 var color=Tema(rubro.Text).Acento;
 muestra.BackColor=color;muestra.Text="    "+(rubro.Text.Trim()==""?"GALIA":rubro.Text)+"   ·   "+seleccion.Count+" herramientas";
 for(int i=0;i<opciones.Count;i++){
 var op=opciones[i];op.Checked=seleccion.Contains(herramientas[i]);
 op.BackColor=op.Checked?Mezcla(Color.White,color,13):Color.FromArgb(245,247,250);
 op.ForeColor=op.Checked?color:azul;
 }
 cambiando=false;
 };
 Func<HashSet<string>> actuales=()=>new HashSet<string>(herramientas.Where((h,i)=>opciones[i].Checked));
 for(int i=0;i<herramientas.Length;i++){
 string h=herramientas[i];
 string requisito=requiere.ContainsKey(h)?"\r\nRequiere "+string.Join(" y ",requiere[h]):"";
 var opcion=new CheckBox{Text=h+"   ·   "+detalle[i]+requisito,Width=427,Height=requisito==""?36:54,Padding=new Padding(8,0,0,0),Cursor=Cursors.Hand};
 listaPanel.Controls.Add(opcion);opciones.Add(opcion);
 opcion.CheckedChanged+=(s,e)=>{
 if(cambiando)return;
 var conjunto=actuales();Dependencias(conjunto,h,opcion.Checked);pintar(conjunto);
 };
 }
 pintar(new HashSet<string>((datos.Herramientas??rubros["Otro"].Lista).Split(',')));
 rubro.TextChanged+=(s,e)=>{
 Perfil p;
 if(rubros.TryGetValue(rubro.Text.Trim(),out p))pintar(new HashSet<string>(p.Lista.Split(',')));
 else pintar(actuales());
 };
 Boton(panel,"Sugerir",()=>pintar(new HashSet<string>(Tema(rubro.Text).Lista.Split(','))));
 Boton(panel,nueva?"Atrás":"Cancelar",()=>f.DialogResult=DialogResult.Cancel);
 Boton(panel,nueva?"Crear empresa":"Guardar selección",()=>{
 string actividad=rubro.Text.Trim();
 if(actividad=="")throw new Exception("Indique el rubro de la empresa.");
 var lista=herramientas.Where((h,i)=>opciones[i].Checked).ToArray();
 if(lista.Length==0)throw new Exception("Seleccione al menos una herramienta.");
 if(nueva&&MessageBox.Show("¿Crear "+datos.Empresa+" con RTN "+datos.RTN+"? El RTN quedará fijo.","Confirmar",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 datos.Rubro=actividad;datos.Herramientas=string.Join(",",lista);f.DialogResult=DialogResult.OK;
 });
 EscalarVentana(f);return f.ShowDialog()==DialogResult.OK;
 }
 }
 static string NuevaEmpresa(){
 FlowLayoutPanel panel;
 using(var f=Dialogo("1 de 2 · Datos de la empresa",490,out panel)){
 var nombre=Fila(panel,"Nombre de la empresa");
 var rtn=Fila(panel,"RTN");rtn.MaxLength=14;
 var ciudad=Fila(panel,"Ciudad");
 var telefono=Fila(panel,"Teléfono");
 Encabezado(panel,"Usuario administrador");
 var usuario=Fila(panel,"Usuario");
 var clave=Fila(panel,"Contraseña",true);
 var repetir=Fila(panel,"Confirmar contraseña",true);
 var ayuda=Rotulo(panel,"Contraseña de al menos 10 caracteres.");panel.SetFlowBreak(ayuda,true);
 string creada=null;
 Boton(panel,"Siguiente: rubro y herramientas",()=>{
 string id=Req(rtn),nueva=Libro(dir,id),original=Path.Combine(dir,"libros.xml");
 var datos=new Datos{RTN=id,Empresa=Req(nombre),Ciudad=ciudad.Text.Trim(),Telefono=telefono.Text.Trim()};
 if(File.Exists(nueva)||(File.Exists(original)&&Datos.Leer(original).RTN==id))throw new Exception("Este RTN ya existe.");
 if(clave.Text!=repetir.Text)throw new Exception("Las contraseñas no coinciden.");
 datos.Usuarios.Add(Usuario.Crear(Req(usuario),clave.Text,true));
 if(!Asistente(datos,true))return;
 Directory.CreateDirectory(Path.GetDirectoryName(nueva));
 using(var l=File.Open(nueva+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
 if(File.Exists(nueva))throw new Exception("La empresa ya existe.");
 datos.Guardar(nueva);
 }
 creada=nueva;f.DialogResult=DialogResult.OK;
 });
 EscalarVentana(f);return f.ShowDialog()==DialogResult.OK?creada:null;
 }
 }
 static string Mostrar(string valor){return string.IsNullOrWhiteSpace(valor)?"—":valor;}
 static DataGridView Empresas(string raiz){
 var tabla=new DataGridView{ReadOnly=true,MultiSelect=false,RowHeadersVisible=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,GridColor=Color.FromArgb(225,235,235),ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,EnableHeadersVisualStyles=false,ColumnHeadersHeight=42,RowTemplate={Height=46}};
 tabla.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(232,243,242);
 tabla.ColumnHeadersDefaultCellStyle.ForeColor=verde;
 tabla.ColumnHeadersDefaultCellStyle.Font=new Font(fuente,FontStyle.Bold);
 tabla.DefaultCellStyle.SelectionBackColor=verde;
 tabla.DefaultCellStyle.SelectionForeColor=Color.White;
 tabla.DefaultCellStyle.Padding=new Padding(6,0,0,0);
 string[] titulos={"Nombre de la empresa","RTN","Ciudad","Teléfono"};
 for(int i=0;i<4;i++)tabla.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=titulos[i],FillWeight=new[]{34,23,23,20}[i],SortMode=DataGridViewColumnSortMode.NotSortable});
 var rutas=new List<string>{Path.Combine(raiz,"libros.xml")};
 foreach(string carpeta in Directory.GetDirectories(raiz)){
 string id=Path.GetFileName(carpeta);
 if(System.Text.RegularExpressions.Regex.IsMatch(id,@"^[0-9]{14}$"))rutas.Add(Libro(raiz,id));
 }
 foreach(string ruta in rutas){
 if(!File.Exists(ruta))continue;
 int fila;
 try{var d=Datos.Leer(ruta);fila=tabla.Rows.Add(Mostrar(d.Empresa),Mostrar(d.RTN),Mostrar(d.Ciudad),Mostrar(d.Telefono));}
 catch{fila=tabla.Rows.Add("No se pudo leer el libro",Path.GetFileName(Path.GetDirectoryName(ruta)),"—","—");}
 tabla.Rows[fila].Tag=ruta;
 }
 return tabla;
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr SetThreadDpiAwarenessContext(IntPtr valor);
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,EntryPoint="SendMessageW")] static extern IntPtr PistaBusqueda(IntPtr h,int msg,IntPtr w,string texto);
 static IntPtr EscalaSelector(IntPtr valor){
 try{return SetThreadDpiAwarenessContext(valor);}catch(EntryPointNotFoundException){return IntPtr.Zero;}
 }
 static void EnEscalaOriginal(IntPtr anterior,Action accion){
 var actual=anterior==IntPtr.Zero?IntPtr.Zero:EscalaSelector(anterior);
 try{accion();}finally{if(actual!=IntPtr.Zero)EscalaSelector(actual);}
 }
 static bool Elegir(){
 var anterior=EscalaSelector(new IntPtr(-2));
 try{return ElegirEmpresa(anterior);}finally{if(anterior!=IntPtr.Zero)EscalaSelector(anterior);}
 }
 static void Portada(object sender,PaintEventArgs e){
 var panel=(Panel)sender;
 var g=e.Graphics;
 FondoOndas(panel,g);
 g.ScaleTransform(panel.Height/132f,panel.Height/132f);
 DibujarMarca(g);
 DibujarNombre(g);
 }
 static void FondoOndas(Panel panel,Graphics g,bool principal=false){
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 g.ScaleTransform(panel.Width/880f,panel.Height/132f);
 using(var degradado=new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0,0),new Point(880,100),principal?azul:Color.FromArgb(10,21,49),principal?verde:Color.FromArgb(15,73,99)))
 g.FillRectangle(degradado,0,0,882,134);
 if(principal){g.TranslateTransform(90,0);g.ScaleTransform(.67f,1);}for(int i=0;i<34;i++){
 using(var linea=new Pen(Color.FromArgb(35+i*3,50,224,206),.8f))
 g.DrawBezier(linea,320,155+i*2,540,143-i*4,600,10+i*5,900,-44+i*3);
 }
 g.ResetTransform();
 }
 static void DibujarMarca(Graphics g){
 using(var anillo=new Pen(Color.White,5)){
 anillo.StartCap=anillo.EndCap=System.Drawing.Drawing2D.LineCap.Round;
 g.DrawArc(anillo,34,42,46,46,2,309);g.DrawLine(anillo,80,66,59,66);
 }
 using(var luz=new SolidBrush(Color.FromArgb(75,239,200))){
 for(int i=0;i<3;i++)g.FillRectangle(luz,60+i*8,58-i*5,6,5+i*5);
 }
 }
 static void DibujarNombre(Graphics g){
 using(var marca=new Font("Segoe UI",28,FontStyle.Bold,GraphicsUnit.Pixel))
 using(var sub=new Font("Segoe UI",15,GraphicsUnit.Pixel)){
 g.DrawString("GALIA",marca,Brushes.White,96,35);
 g.DrawString("Contabilidad empresarial",sub,Brushes.LightSteelBlue,98,73);
 }
 }
 static string ArchivarEmpresa(string raiz,string ruta,Usuario administrador){
 if(administrador==null||!administrador.Administrador)throw new Exception("Solo un administrador puede eliminar empresas.");
 string carpeta=Path.Combine(raiz,"Eliminadas",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(carpeta);
 string destino=Path.Combine(carpeta,"libros.xml");
 bool respaldo=File.Exists(ruta+".bak");
 if(respaldo)File.Move(ruta+".bak",destino+".bak");
 try{File.Move(ruta,destino);}
 catch{if(respaldo)File.Move(destino+".bak",ruta+".bak");throw;}
 return destino;
 }
 static string EliminarEmpresa(string ruta){
 FileStream bloqueo;
 try{bloqueo=File.Open(ruta+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);}
 catch(IOException){throw new Exception("No se pudo bloquear la empresa. Si está abierta, ciérrela e intente de nuevo.");}
 using(bloqueo){
 var datos=Datos.Leer(ruta);
 if(datos.Usuarios.Count==0)throw new Exception("Abra la empresa y configure su administrador antes de eliminarla.");
 var administrador=Acceso(datos,false);
 if(administrador==null)return null;
 if(!administrador.Administrador)throw new Exception("Solo un administrador puede eliminar empresas.");
 string mensaje="¿Eliminar la empresa "+datos.Empresa+" (RTN "+datos.RTN+")?\n\nSe quitará de la lista. Sus usuarios y datos se conservarán en un respaldo local.";
 if(MessageBox.Show(mensaje,"GALIA | Eliminar empresa",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return null;
 return ArchivarEmpresa(dir,ruta,administrador);
 }
 }
 static bool ElegirEmpresa(IntPtr anterior){
 using(var lista=Empresas(dir)){
 if(lista.Rows.Count==0){EnEscalaOriginal(anterior,()=>file=NuevaEmpresa());return file!=null;}
 using(var f=new Form{Text="GALIA  |  Empresas",AutoScaleMode=AutoScaleMode.None,ClientSize=new Size(880,496),StartPosition=FormStartPosition.CenterScreen,Font=fuente,BackColor=fondo,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
 f.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 float factor;
 using(var pantalla=Graphics.FromHwnd(IntPtr.Zero))factor=pantalla.DpiX/96f;
 var banda=new Panel{Width=880,Height=132,BackColor=azul};f.Controls.Add(banda);
 banda.Paint+=Portada;
 TextoUI(f,"Selecciona una empresa",26,146,395,38,17,azul,true);
 var estado=TextoUI(f,"",28,184,395,24,10,gris);
 var marco=new Panel{Left=488,Top=158,Width=362,Height=42,BackColor=Color.White};
 f.Controls.Add(marco);
 var lupa=TextoUI(marco,"\uE721",13,0,30,42,12,verde);
 lupa.Font=new Font("Segoe MDL2 Assets",12);
 var buscar=new TextBox{Left=45,Top=10,Width=304,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",11),ForeColor=azul,AccessibleName="Buscar por empresa, RTN o ciudad"};
 marco.Controls.Add(buscar);
 f.Shown+=(s,e)=>PistaBusqueda(buscar.Handle,0x1501,IntPtr.Zero,"Buscar por empresa, RTN o ciudad");
 lista.SetBounds(30,222,820,181);f.Controls.Add(lista);
 var tinta=Color.FromArgb(12,82,82);
 var claro=Color.FromArgb(218,246,240);
 var encabezado=lista.ColumnHeadersDefaultCellStyle;
 encabezado.BackColor=encabezado.SelectionBackColor=Color.FromArgb(224,233,244);
 encabezado.ForeColor=encabezado.SelectionForeColor=Color.FromArgb(53,74,105);
 encabezado.Font=new Font("Segoe UI",9,FontStyle.Bold);
 lista.ColumnHeadersHeight=(int)(39*factor);
 lista.DefaultCellStyle.SelectionBackColor=claro;
 lista.DefaultCellStyle.SelectionForeColor=tinta;
 lista.DefaultCellStyle.ForeColor=azul;
 lista.DefaultCellStyle.Padding=new Padding((int)(12*factor),0,0,0);
 lista.Columns[0].DefaultCellStyle.Font=new Font(fuente,FontStyle.Bold);
 lista.Columns[0].DefaultCellStyle.Padding=new Padding((int)(54*factor),0,0,0);
 lista.Columns[0].HeaderText="Empresa";
 lista.AllowUserToResizeColumns=false;
 foreach(DataGridViewRow fila in lista.Rows)fila.Height=(int)(47*factor);
 lista.CellPainting+=(s,e)=>{
 if(e.RowIndex<0||e.ColumnIndex!=0)return;
 e.Paint(e.CellBounds,DataGridViewPaintParts.All & ~DataGridViewPaintParts.Focus);
 var r=e.CellBounds;
 var g=e.Graphics;var antes=g.Save();
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 var elegido=(e.State&DataGridViewElementStates.Selected)!=0;
 using(var color=new SolidBrush(elegido?verde:Color.FromArgb(222,231,244))){
 if(elegido)g.FillRectangle(color,r.Left,r.Top,4*factor,r.Height);
 int lado=(int)(30*factor);
 var avatar=new Rectangle(r.Left+(int)(14*factor),r.Top+(r.Height-lado)/2,lado,lado);
 g.FillEllipse(color,avatar);
 var nombre=Convert.ToString(e.Value).Trim();
 if(nombre.Length>0)TextRenderer.DrawText(g,StringInfo.GetNextTextElement(nombre).ToUpperInvariant(),e.CellStyle.Font,avatar,elegido?Color.White:azul,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
 }
 g.Restore(antes);e.Handled=true;
 };
 var abrir=new Button{Text="Abrir empresa    →",FlatStyle=FlatStyle.Flat,BackColor=verde,ForeColor=Color.White,Left=645,Top=424,Width=205,Height=46,Font=new Font("Segoe UI",11,FontStyle.Bold)};
 abrir.FlatAppearance.BorderSize=0;abrir.Cursor=Cursors.Hand;abrir.Click+=(s,e)=>{if(lista.CurrentRow==null||!lista.CurrentRow.Visible)return;file=(string)lista.CurrentRow.Tag;f.DialogResult=DialogResult.OK;};
 var acciones=new FlowLayoutPanel{Left=27,Top=421,Width=590,Height=64};
 f.Controls.Add(acciones);

 Boton(acciones,"Crear empresa",()=>EnEscalaOriginal(anterior,()=>{
 var creada=NuevaEmpresa();
 if(creada!=null){file=creada;f.DialogResult=DialogResult.OK;}
 }));
 Boton(acciones,"Crear usuarios",()=>EnEscalaOriginal(anterior,()=>{
 if(lista.CurrentRow==null)throw new Exception("Seleccione una empresa.");
 string ruta=(string)lista.CurrentRow.Tag;
 using(var bloqueo=File.Open(ruta+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
 var datos=Datos.Leer(ruta);
 var administrador=Acceso(datos,false);
 if(administrador==null)return;
 if(!administrador.Administrador)throw new Exception("Solo un administrador puede crear usuarios.");
 if(datos.Usuarios.Count==0)datos.Usuarios.Add(administrador);
 else{
 var usuario=Acceso(datos,true);
 if(usuario==null)return;
 datos.Usuarios.Add(usuario);
 }
 datos.Guardar(ruta);
 MessageBox.Show("Usuario creado para "+datos.Empresa+".","GALIA");
 }
 }));
 Action filtrar=null;
 Boton(acciones,"Eliminar empresa",()=>EnEscalaOriginal(anterior,()=>{
 var fila=lista.CurrentRow;
 if(fila==null||!fila.Visible||!fila.Selected)throw new Exception("Seleccione una empresa.");
 string destino=EliminarEmpresa((string)fila.Tag);
 if(destino==null)return;
 lista.Rows.Remove(fila);filtrar();
 MessageBox.Show("Empresa eliminada de la lista. Respaldo guardado en\n"+destino,"GALIA");
 }));
 foreach(Button btn in acciones.Controls){
 btn.AutoSize=false;btn.Size=new Size(168,46);btn.BackColor=Color.White;btn.ForeColor=azul;
 btn.FlatAppearance.BorderSize=1;btn.FlatAppearance.BorderColor=Color.FromArgb(205,218,233);
 btn.FlatAppearance.MouseOverBackColor=claro;btn.Padding=Padding.Empty;
 if(btn==acciones.Controls[2]){
 btn.ForeColor=Color.Firebrick;btn.FlatAppearance.BorderColor=Color.FromArgb(229,177,177);
 btn.FlatAppearance.MouseOverBackColor=Color.MistyRose;
 }
 }
 f.Controls.Add(abrir);f.AcceptButton=abrir;
 lista.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0)abrir.PerformClick();};
 lista.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;abrir.PerformClick();}};
 filtrar=()=>{
 string q=buscar.Text.Trim();
 lista.CurrentCell=null;
 DataGridViewRow primera=null;int n=0;
 foreach(DataGridViewRow fila in lista.Rows){
 fila.Visible=fila.Cells.Cast<DataGridViewCell>().Any(c=>Convert.ToString(c.Value).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0);
 if(fila.Visible){if(primera==null)primera=fila;n++;}
 }
 if(primera!=null)lista.CurrentCell=primera.Cells[0];
 abrir.Enabled=acciones.Controls[1].Enabled=acciones.Controls[2].Enabled=n>0;
 estado.Text=lista.Rows.Count==0?"No hay empresas. Seleccione Crear empresa para comenzar.":n==0?"Sin coincidencias. Prueba con otro término.":n==1?"1 empresa disponible":n+" empresas disponibles";
 };
 buscar.TextChanged+=(s,e)=>filtrar();
 f.Shown+=(s,e)=>{filtrar();lista.Focus();};
 if(factor!=1f)f.Scale(new SizeF(factor,factor));
 return f.ShowDialog()==DialogResult.OK;
 }
 }
 }
 [STAThread] static int Main(string[] args){

 if(args.Length>0&&args[0]=="prueba"){
 try{
 var ajuste=new Datos();
 ajuste.Items.Add(new Item{Codigo="M",Producto="Muestra",Costo=12.25m,Stock=4});
 ajuste.AjustarStock("M",3,true,"Conteo","Prueba");
 if(ajuste.Items[0].Stock!=7||ajuste.Movimientos[0].Diario[0].Debe!=36.75m)return 31;
 ajuste.AjustarStock("M",5,false,"Merma","Prueba");
 if(ajuste.Items[0].Stock!=2||ajuste.Movimientos[1].Diario[0].Haber!=61.25m)return 32;
 foreach(int n in new[]{0,-1,3,2}){
 try{ajuste.AjustarStock("M",n,false,"Prueba","Prueba",n==2?1:0);return 33;}catch(InvalidOperationException){return 34;}catch(Exception){}
 }
 if(ajuste.Items[0].Stock!=2||ajuste.Movimientos.Count!=2||ajuste.Movimientos[1].Existencias.Single().Cambio!=-5)return 35;
 var pruebaCobro=new Datos();
 pruebaCobro.Items.Add(new Item{Codigo="A",Producto="Artículo",Costo=50,Precio=100,Tasa=15,Stock=2});
 var pedido=new Dictionary<string,int>{{"A",1}};
 pruebaCobro.Venta(pedido,new Contacto{Nombre="Cliente"});
 var fechaPrueba=new DateTime(2024,3,31,23,59,59);
 pruebaCobro.Movimientos[0].Fecha=fechaPrueba.AddMonths(-2);
 if(pruebaCobro.Saldo(1)!=115||pruebaCobro.Cobros(fechaPrueba,3).Count!=0)return 25;
 pruebaCobro.Cobrar(1,15,"Efectivo");pruebaCobro.Movimientos[1].Fecha=fechaPrueba.AddMonths(-1);
 pruebaCobro.Cobrar(1,40,"Transferencia");pruebaCobro.Movimientos[2].Fecha=fechaPrueba;
 if(pruebaCobro.Saldo(1)!=60||pruebaCobro.Movimientos[2].Diario[0].Cuenta!="Bancos")return 26;
 try{pruebaCobro.Cobrar(1,61,"Efectivo");return 27;}catch(Exception ex){if(!ex.Message.Contains("Saldo pendiente"))return 28;}
 pruebaCobro.Cobrar(1,60,"Efectivo");pruebaCobro.Movimientos[3].Fecha=fechaPrueba.AddSeconds(1);
 pruebaCobro.Venta(pedido);pruebaCobro.Movimientos[4].Fecha=new DateTime(2025,1,1);
 if(pruebaCobro.Saldo(1)!=0||pruebaCobro.Cobros(fechaPrueba,0).Sum(x=>x.Monto)!=40||pruebaCobro.Cobros(fechaPrueba,1).Count!=1||pruebaCobro.Cobros(fechaPrueba,2).Sum(x=>x.Monto)!=55||pruebaCobro.Cobros(fechaPrueba,3).Sum(x=>x.Monto)!=115||pruebaCobro.Cobros(new DateTime(2025,1,1),0).Single().Tipo!="Contado")return 29;
 if(pruebaCobro.Movimientos.SelectMany(o=>o.Diario).Where(l=>l.Cuenta=="Cuentas por cobrar").Sum(l=>l.Debe-l.Haber)!=0)return 30;
 var datos=new Datos();var cestaTest=new Dictionary<string,int>();
 foreach(int t in new[]{0,15,18}){var i=new Item{Codigo="00"+t,Producto="Producto "+t,Precio=10,Costo=4,Tasa=t,Stock=3};datos.Items.Add(i);cestaTest.Add(i.Codigo,2);}
 datos.Venta(cestaTest);
 if(datos.Movimientos[0].Diario[0].Debe!=66.60m||datos.Movimientos[0].Diario[3].Debe!=24)return 2;
 try{datos.Venta(cestaTest);return 3;}catch(InvalidOperationException){return 4;}catch(Exception e){if(!e.Message.StartsWith("Existencia"))return 5;}
 var raiz=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());var path=Libro(raiz,"00000000000001");var otro=Libro(raiz,"00000000000002");Directory.CreateDirectory(Path.GetDirectoryName(path));Directory.CreateDirectory(Path.GetDirectoryName(otro));new Datos().Guardar(otro);datos.Empresa="Prueba";datos.RTN="00000000000001";datos.Ciudad="Copán";datos.Telefono="0000-0000";datos.GuardarContacto(false,null,new Contacto{Nombre="Ana",RTN="00000000000010"});
 datos.GuardarContacto(true,null,new Contacto{Nombre="Proveedor A",RTN="00000000000010"});
 datos.GuardarContacto(false,datos.Clientes[0],new Contacto{Nombre="Ana Pérez",RTN="00000000000010",Ciudad="Copán"});
 try{datos.GuardarContacto(false,null,new Contacto{Nombre="Duplicado",RTN="00000000000010"});return 22;}catch(Exception ex){if(!ex.Message.Contains("RTN"))return 23;}
 datos.Usuarios.Add(Usuario.Crear("Prueba","ejemplo de prueba",true));
 datos.Guardar(path);datos.Guardar(path);
 var contactos=Datos.Leer(path);if(contactos.Movimientos[0].Existencias.Count!=3||contactos.Movimientos[0].Existencias.Any(x=>x.Cambio!=-2||x.Saldo!=1))return 36;if(contactos.Clientes.Count!=1||!contactos.Clientes[0].Coincide("pÉREZ")||contactos.Proveedores.Single().Nombre!="Proveedor A"||Datos.Leer(otro).Clientes.Count!=0)return 24;
 var registro=Datos.Leer(path).Buscar(" prueba ");
 if(registro==null||!registro.Administrador||!registro.Verificar("ejemplo de prueba")||registro.Verificar("incorrecta")||File.ReadAllText(path).Contains("ejemplo de prueba"))return 18;
 if(Datos.Leer(otro).Buscar("Prueba")!=null)return 19;
 if(Datos.Leer(otro).Items.Count!=0)return 9;Application.EnableVisualStyles();
 using(var tabla=Empresas(raiz)){
 if(tabla.Rows.Count!=2||tabla.Columns.Count!=4)return 16;
 var fila=tabla.Rows.Cast<DataGridViewRow>().Single(z=>(string)z.Tag==path);
 if((string)fila.Cells[0].Value!="Prueba"||(string)fila.Cells[1].Value!=datos.RTN||(string)fila.Cells[2].Value!="Copán"||(string)fila.Cells[3].Value!="0000-0000")return 17;
 }
 var ensayo=Datos.Leer(otro);
 var operadorPrueba=Usuario.Crear("Operador","contraseña de prueba",false);
 string token=Usuario.CodigoNuevo();
 operadorPrueba.Recuperacion=Usuario.HuellaCodigo(token);
 ensayo.Usuarios.Add(operadorPrueba);ensayo.Guardar(otro);
 if(File.ReadAllText(otro).Contains(token)||operadorPrueba.AceptaCodigo(Usuario.HuellaCodigo(Usuario.CodigoNuevo())))return 43;
 operadorPrueba.Desactivado=true;
 if(operadorPrueba.AceptaCodigo(Usuario.HuellaCodigo(token)))return 44;
 var cambio=Restablecer(Datos.Leer(otro),otro,token.ToLowerInvariant(),"contraseña nueva");
 if(cambio.Nombre!="Operador"||cambio.Administrador||!cambio.Verificar("contraseña nueva"))return 45;
 if(Datos.Leer(otro).Buscar("Operador").AceptaCodigo(Usuario.HuellaCodigo(token)))return 46;
 File.Delete(otro+".bak");
 File.Delete(otro);var rec=Datos.Leer(path);file=path;using(var ui=new App()){var handle=ui.Handle;foreach(TabPage page in ui.tabs.TabPages){ui.tabs.SelectedTab=page;var h=page.Handle;}var c=ui.Controls.Find("costo",true)[0];var r=ui.Controls.Find("recargo",true)[0];var pr=(TextBox)ui.Controls.Find("precio",true)[0];var t=(ComboBox)ui.Controls.Find("tasa",true)[0];var f=ui.Controls.Find("final",true)[0];
c.Text="100";r.Text="30";t.SelectedIndex=0;
if(!pr.ReadOnly||pr.Text!="130.00"||!f.Text.EndsWith(149.50m.ToString("N2")))return 10;
t.SelectedIndex=1;if(!f.Text.EndsWith(153.40m.ToString("N2")))return 11;
t.SelectedIndex=2;c.Text="10,05";r.Text="10";if(pr.Text!="11.06"||!f.Text.EndsWith(11.06m.ToString("N2")))return 12;
r.Text="-1";if(pr.Text!="")return 13;
r.Text="0";if(pr.Text!="10.05")return 14;
r.Text="";pr.Text="20";c.Text="12";if(pr.ReadOnly||pr.Text!="20")return 15;
ui.filtro.Text="0015";if(ui.productos.Rows.Count!=1)return 21;ui.filtro.Clear();ui.cesta.Add("0015",1);ui.Actualizar();if(ui.carrito.DataSource==null||ui.tabs.TabCount!=8)return 8;}using(var normal=new App(new Usuario{Nombre="Operador"})){if(normal.tabs.TabCount!=7||normal.tabs.TabPages[6].Text!="Configuración")return 20;}
 rec.Rubro="Servicios profesionales";rec.Herramientas=rubros[rec.Rubro].Lista;rec.Guardar(path);
 if(Datos.Leer(path).Rubro!=rec.Rubro)return 22;
 using(var parcial=new App(new Usuario{Nombre="Operador"})){
 var handle=parcial.Handle;
 if(!parcial.tabs.TabPages.Cast<TabPage>().Select(p=>p.Text).SequenceEqual(new[]{"Inicio","Diario","Balance de comprobación","Clientes","Citas","Proyectos","Cotizaciones","Configuración"}))return 23;
 }
 foreach(var perfil in rubros.Values){
 if(!portadas.ContainsKey(perfil.Sector))return 37;
 var sugeridas=perfil.Lista.Split(',');
 if(sugeridas.Except(herramientas).Any())return 31;
 foreach(var regla in requiere)if(sugeridas.Contains(regla.Key)&&regla.Value.Except(sugeridas).Any())return 32;
 }
 foreach(var regla in requiere){
 var pruebaSeleccion=new HashSet<string>();
 Dependencias(pruebaSeleccion,regla.Key,true);
 if(regla.Value.Except(pruebaSeleccion).Any())return 33;
 Dependencias(pruebaSeleccion,regla.Value[0],false);
 if(pruebaSeleccion.Contains(regla.Key))return 34;
 }
 rec.Herramientas=string.Join(",",herramientas);
 rec.Rubro="Construcción";
 rec.Tareas.Add(new Tarea{Tipo="Compras",Detalle="Material",Importe=120,Fecha=DateTime.Today});
 rec.Guardar(path);
 if(Datos.Leer(path).Tareas.Single().Importe!=120)return 35;
 using(var completa=new App()){
 var handle=completa.Handle;
 if(completa.tabs.TabCount!=herramientas.Length+3||verde!=Tema(rec.Rubro).Acento)return 36;
 foreach(TabPage page in completa.tabs.TabPages){completa.tabs.SelectedTab=page;var h=page.Handle;}
 }
 rec.Herramientas="Proveedores";rec.Guardar(path);
 using(var admin=new App()){if(admin.tabs.TabCount!=4||admin.tabs.TabPages[2].Text!="Proveedores")return 24;}
 try{ArchivarEmpresa(raiz,path,new Usuario());return 38;}catch(Exception ex){if(!ex.Message.Contains("administrador"))return 39;}
 if(!File.Exists(path))return 40;
 string copia=ArchivarEmpresa(raiz,path,registro);
 if(File.Exists(path)||!File.Exists(copia+".bak")||Datos.Leer(copia).RTN!=rec.RTN)return 41;
 using(var vacia=Empresas(raiz)){if(vacia.Rows.Count!=0)return 42;}
 File.Delete(copia);File.Delete(copia+".bak");Directory.Delete(Path.GetDirectoryName(copia));Directory.Delete(Path.Combine(raiz,"Eliminadas"));
 Directory.Delete(Path.GetDirectoryName(path));Directory.Delete(Path.GetDirectoryName(otro));Directory.Delete(raiz);
 return rec.Items.All(i=>i.Stock==1)&&rec.Movimientos.Count==1?0:6;
 }catch{return 7;}
 }
 CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("es-HN");
 Application.EnableVisualStyles();
 try{Directory.CreateDirectory(dir);while(Elegir()){
 using(var bloqueo=File.Open(file+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
 if(!File.Exists(file))throw new IOException("No se encontró el libro seleccionado.");
 var datos=Datos.Leer(file);
 var activo=Acceso(datos,false,file);
 if(activo==null)return 0;
 if(datos.Usuarios.Count==0){datos.Usuarios.Add(activo);datos.Guardar(file);}
 if(activo.Recuperacion==null&&MessageBox.Show("¿Generar ahora un código personal para recuperar tu usuario y contraseña? También puedes hacerlo después en Configuración.","GALIA | Recuperación de acceso",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){
 string codigo=Usuario.CodigoNuevo();activo.Recuperacion=Usuario.HuellaCodigo(codigo);
 datos.Guardar(file);MostrarCodigo(activo.Nombre,codigo);
 }
 using(var app=new App(activo)){Application.Run(app);if(!app.salirSesion)break;}}}
 }catch(Exception e){MessageBox.Show(e.Message,"GALIA | Compruebe si ya está abierto");return 1;}
 return 0;
 }
}



















