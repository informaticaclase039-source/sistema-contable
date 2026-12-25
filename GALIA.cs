using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Printing;
using System.Xml.Serialization;
using System.Globalization;

[assembly:System.Reflection.AssemblyVersion("0.2.4.0")] public class Item {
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
public class Datos {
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
 Panel lateral;
 Label caja,valorStock,titulo,contador;
 TextBox filtro;
 static Color azul=Color.FromArgb(14,29,57),fondo=Color.FromArgb(241,245,250),gris=Color.FromArgb(77,98,122);
 static Label TextoUI(Control padre,string texto,int x,int y,int w,int h,float size,Color color,bool negrita=false){
 var l=new Label{Text=texto,Left=x,Top=y,Width=w,Height=h,AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",size,negrita?FontStyle.Bold:FontStyle.Regular),ForeColor=color};
 padre.Controls.Add(l);return l;
 }
 void Cabecera(Usuario usuario){
 BackColor=fondo;ForeColor=azul;
 lateral=new Panel{Dock=DockStyle.Left,Width=185,BackColor=azul};
 lateral.Controls.Add(new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom,Left=18,Top=21,Width=34,Height=34});
 TextoUI(lateral,"GALIA",58,17,122,40,17,Color.White,true);
 TextoUI(lateral,"EMPRESA",17,87,155,20,8,Color.FromArgb(126,152,183),true);
 resumen=TextoUI(lateral,"",17,108,155,30,12,Color.White,true);
 var perfil=TextoUI(lateral,usuario==null?"Administrador":usuario.Nombre,17,lateral.Height-70,154,26,10,Color.White,true);
 perfil.Anchor=AnchorStyles.Left|AnchorStyles.Bottom;
 var rol=TextoUI(lateral,usuario==null||usuario.Administrador?"Administrador":"Operador",17,lateral.Height-44,155,20,9,Color.LightSteelBlue);
 rol.Anchor=perfil.Anchor;
 var cab=new Panel{Dock=DockStyle.Top,Height=82,BackColor=Color.White};
 titulo=TextoUI(cab,"",23,17,328,48,18,azul,true);
 for(int i=0;i<2;i++){
 int x=cab.Width-346+i*172;
 var tag=TextoUI(cab,i==0?"CAJA":"INVENTARIO",x,13,163,22,8,gris,true);
 var valor=TextoUI(cab,"",x,33,165,33,13,i==0?verde:azul,true);
 tag.Anchor=valor.Anchor=AnchorStyles.Top|AnchorStyles.Right;
 if(i==0)caja=valor;else valorStock=valor;
 }
 Controls.Add(cab);Controls.Add(lateral);
 }
 void Navegacion(){
 var nombres=new List<string>{"Ventas","Inventario","Diario","Balance","Empresa","Clientes","Proveedores","Configuración"};
 var iconos=new List<string>{"\uE7BF","\uE7B8","\uE8A5","\uE9D2","\uE80F","\uE716","\uE7C1","\uE713"};if(tabs.TabCount==7){nombres.RemoveAt(4);iconos.RemoveAt(4);}
 var botones=new List<Button>();
 for(int i=0;i<tabs.TabCount;i++){
 int pos=i;
 var b=new Button{AccessibleName=nombres[i],Left=10,Top=145+i*47,Width=165,Height=44,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,TabStop=true,BackColor=azul};
 b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(36,58,88);
 b.Paint+=(s,e)=>{
 bool actual=tabs.SelectedIndex==pos;
 var color=actual?Color.White:Color.FromArgb(202,217,237);
 using(var glyph=new Font("Segoe MDL2 Assets",12))
 using(var font=new Font("Segoe UI",10,FontStyle.Bold)){
 TextRenderer.DrawText(e.Graphics,iconos[pos],glyph,new Point(12,13),actual?Color.White:Color.Turquoise);
 TextRenderer.DrawText(e.Graphics,nombres[pos],font,new Point(43,11),color);
 }
 };
 b.Click+=(s,e)=>tabs.SelectedIndex=pos;
 botones.Add(b);lateral.Controls.Add(b);
 }
 Action refrescar=()=>{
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
 string[] nombres={"Código","Producto","Unidades","Costo unitario (L)","Ganancia / costo (%)","Precio sin ISV (L)","ISV","Precio final"};
 for(int i=0;i<controles.Length;i++){
 var c=controles[i];
 var bloque=new Panel{Dock=DockStyle.Fill,Margin=new Padding(8,3,8,5),Padding=new Padding(0,0,0,2),TabIndex=i};
 var l=new Label{Text=nombres[i],Dock=DockStyle.Top,Height=24,Font=new Font("Segoe UI",9,FontStyle.Bold),ForeColor=gris};
 c.Dock=DockStyle.Fill;c.AccessibleName=nombres[i];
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
 var movimientos=new FlowLayoutPanel{Width=368,Height=48,Top=1,Left=encabezado.Width-374,Anchor=AnchorStyles.Top|AnchorStyles.Right};
 Boton(movimientos,"+ Entrada",()=>AjusteUI(true));
 Boton(movimientos,"− Salida",()=>AjusteUI(false));
 Boton(movimientos,"Historial",HistorialStock);
 foreach(Button boton in movimientos.Controls){boton.AutoSize=false;boton.Size=new Size(114,38);boton.Padding=Padding.Empty;}
 movimientos.Controls[1].BackColor=Color.FromArgb(166,62,46);
 movimientos.Controls[2].BackColor=azul;
 encabezado.Controls.Add(movimientos);
 var acciones=new FlowLayoutPanel{Dock=DockStyle.Top,Height=60,Padding=new Padding(15,6,0,0)};
 botones[0].Text="Registrar producto";botones[1].Text="Registrar compra";foreach(var btn in botones)btn.Size=btn.PreferredSize;
 botones[1].BackColor=Color.FromArgb(224,243,240);botones[1].ForeColor=verde;
 acciones.Controls.AddRange(botones);
 tarjeta.Controls.Add(acciones);tarjeta.Controls.Add(campos);tarjeta.Controls.Add(encabezado);
 var busqueda=new Panel{Dock=DockStyle.Top,Height=66,BackColor=fondo};
 contador=TextoUI(busqueda,"Productos",0,13,240,40,13,azul,true);
 var buscar=TextoUI(busqueda,"Buscar",busqueda.Width-311,13,60,40,10,gris);
 filtro=new TextBox{Left=busqueda.Width-249,Top=21,Width=248,AccessibleName="Buscar por código o producto",BorderStyle=BorderStyle.FixedSingle};
 filtro.Anchor=buscar.Anchor=AnchorStyles.Top|AnchorStyles.Right;busqueda.Controls.Add(filtro);
 filtro.TextChanged+=(s,e)=>ListarProductos();
 pagina.Controls.Remove(anterior);anterior.Dispose();
 pagina.Controls.Add(busqueda);pagina.Controls.Add(tarjeta);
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
 static Color verde=Color.FromArgb(0,112,96);
 FlowLayoutPanel Pagina(string nombre,out DataGridView grid){
 var page=new TabPage(nombre){BackColor=fondo,Padding=new Padding(22,18,22,18)};
 tabs.TabPages.Add(page);
 var barra=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(0,6,0,12)};
 grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,ColumnHeadersHeight=38,EnableHeadersVisualStyles=false};
 grid.RowTemplate.Height=40;grid.ColumnHeadersHeight=42;
 grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.GridColor=fondo;
 grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
 grid.ColumnHeadersDefaultCellStyle.Font=new Font("Segoe UI",9,FontStyle.Bold);
 grid.ColumnHeadersDefaultCellStyle.ForeColor=gris;
 grid.DefaultCellStyle.Padding=new Padding(6,0,6,0);
 grid.DefaultCellStyle.SelectionForeColor=verde;
 grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(227,235,245);
 grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(245,249,248);
 grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(220,246,241);
 page.Controls.Add(grid);page.Controls.Add(barra);return barra;
 }
 static Label Rotulo(Control p,string s){
 var l=new Label{Text=s,AutoSize=true,Margin=new Padding(6,9,4,6)};p.Controls.Add(l);return l;
 }
 static TextBox Campo(Control p,string s,int w){
 Rotulo(p,s);var t=new TextBox{Width=w,Margin=new Padding(3,6,6,4)};p.Controls.Add(t);return t;
 }
 static void Boton(Control p,string s,Action a){
 var b=new Button{Text=s,AutoSize=true,FlatStyle=FlatStyle.Flat,BackColor=verde,ForeColor=Color.White,Padding=new Padding(7,2,7,2)};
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
 App(Usuario activo=null){
 operador=activo==null?"Prueba":activo.Nombre;
 d=Datos.Leer(file);
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="GALIA 0.2.4 | Piloto · Sin emisión fiscal · RTN "+d.RTN;Font=fuente;Size=new Size(1150,730);MinimumSize=new Size(920,640);StartPosition=FormStartPosition.CenterScreen;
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
 f.ShowDialog(this);
 }
 scan.Focus();
 });
 Boton(v,"Imprimir última venta",()=>Imprimir(d.Movimientos.FindLastIndex(z=>(z.Concepto=="Venta de contado"||z.Credito>0)&&z.Detalle!="")));
 v.SetFlowBreak(v.Controls[v.Controls.Count-1],true);
 total=Rotulo(v,"");total.Font=new Font("Segoe UI",15,FontStyle.Bold);total.ForeColor=verde;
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
 Boton(config,"Crear empresa",()=>{
 if(NuevaEmpresa()!=null)MessageBox.Show("Empresa creada. Cierre y vuelva a abrir GALIA para seleccionarla.","GALIA");
 });
 Boton(config,"Crear respaldo",()=>{using(var s=new SaveFileDialog{Filter="Libros XML|*.xml",FileName="GALIA-"+d.RTN+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".xml"})if(s.ShowDialog()==DialogResult.OK)File.Copy(file,s.FileName,false);});
 Rotulo(config,"Uso interno · No emite facturas fiscales. Datos locales en "+file);
 }else{tabs.TabPages.RemoveAt(4);}
 DirectorioUI(false);DirectorioUI(true);Preferencias(activo);
 tabs.SelectedIndex=0;Navegacion();Actualizar();if(d.Empresa==""&&tabs.TabCount==8)tabs.SelectedIndex=4;
 tabs.SelectedIndexChanged+=(s,e)=>{if(tabs.SelectedIndex==0)scan.Focus();};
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
 f.ShowDialog(this);
 }
 };
 Boton(barra,"Nuevo "+tipo,()=>editar(false));
 Boton(barra,"Editar",()=>editar(true));
 tabla.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0)Intentar(()=>editar(true));};
 tabla.Paint+=(s,e)=>{if(tabla.Rows.Count==0)TextRenderer.DrawText(e.Graphics,buscar.Text.Length>0?"Sin coincidencias.":"Agrega tu primer "+tipo+" para comenzar.",fuente,new Rectangle(0,55,tabla.Width,64),gris,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
 listar();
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
 if(f.ShowDialog(this)==DialogResult.OK)MessageBox.Show("Contraseña actualizada.","GALIA");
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
 var columnas=new Panel{Dock=DockStyle.Fill,AutoScroll=false};int y=0;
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
 columnas.Resize+=(s,e)=>{foreach(Control c in columnas.Controls)c.Width=Math.Max(610,columnas.ClientSize.Width-22);};
 }
 void AjusteUI(bool entrada){
 if(d.Items.Count==0)throw new Exception("Registre primero un producto.");
 string tipo=entrada?"Entrada":"Salida";
 FlowLayoutPanel panel;
 using(var f=Dialogo(tipo+" de inventario",440,out panel)){
 var productosOrdenados=d.Items.OrderBy(x=>x.Producto).ToArray();
 var lista=new ComboBox{Width=465,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=570};
 foreach(var x in productosOrdenados)lista.Items.Add(x.Codigo+"   ·   "+x.Producto);
 panel.Controls.Add(lista);panel.SetFlowBreak(lista,true);
 var stock=Rotulo(panel,"Seleccione el producto");panel.SetFlowBreak(stock,true);
 var unidades=Fila(panel,"Unidades");unidades.Text="1";
 var motivo=Fila(panel,"Motivo");motivo.MaxLength=140;
 var previo=Rotulo(panel,"");previo.ForeColor=verde;panel.SetFlowBreak(previo,true);
 var cuenta=Rotulo(panel,entrada?"Ajuste por sobrante. Para compras use Registrar compra.":"Ajuste por pérdida o merma. Para ventas use Ventas.");
 panel.SetFlowBreak(cuenta,true);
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
 if(productos.CurrentRow!=null)lista.SelectedIndex=Array.FindIndex(productosOrdenados,i=>i.Codigo==(string)productos.CurrentRow.Cells[0].Value);
 Boton(panel,"Registrar "+tipo.ToLower(),()=>{
 if(lista.SelectedIndex<0)throw new Exception("Seleccione un producto.");
 var i=productosOrdenados[lista.SelectedIndex];int n=Cant(unidades);string detalle=Req(motivo);
 int reservado;cesta.TryGetValue(i.Codigo,out reservado);
 if(!entrada&&n>i.Stock-reservado)throw new Exception("Disponible para salida: "+(i.Stock-reservado)+". En venta pendiente: "+reservado+".");
 if(entrada&&n>int.MaxValue-i.Stock)throw new Exception("Cantidad demasiado alta.");
 if(MessageBox.Show(tipo+" de "+n+" × "+i.Producto+"\n"+detalle+"\n"+previo.Text+"\n¿Confirmar movimiento?", "GALIA",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 Confirmar(()=>d.AjustarStock(i.Codigo,n,entrada,detalle,operador,reservado));
 f.DialogResult=DialogResult.OK;
 });
 f.ShowDialog(this);
 }
 }
 void HistorialStock(){
 using(var f=new Form{Text="GALIA | Historial de inventario",Font=fuente,ClientSize=new Size(1030,525),MinimumSize=new Size(800,430),StartPosition=FormStartPosition.CenterParent,BackColor=fondo,Padding=new Padding(16),Icon=Icon}){
 var barra=new FlowLayoutPanel{Dock=DockStyle.Top,Height=58};
 var buscar=Campo(barra,"Buscar",245);
 var tipo=new ComboBox{Width=153,DropDownStyle=ComboBoxStyle.DropDownList,Margin=new Padding(6)};
 tipo.Items.AddRange(new object[]{"Todos","Entradas","Salidas"});tipo.SelectedIndex=0;barra.Controls.Add(tipo);
 var resumenStock=new Label{Dock=DockStyle.Bottom,Height=45,ForeColor=verde,Font=new Font(fuente,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft};
 var tabla=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,ColumnHeadersHeight=38,EnableHeadersVisualStyles=false,RowTemplate={Height=36}};
 tabla.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(227,235,245);
 tabla.DefaultCellStyle.SelectionBackColor=Color.FromArgb(220,246,241);tabla.DefaultCellStyle.SelectionForeColor=verde;
 tabla.AlternatingRowsDefaultCellStyle.BackColor=fondo;
 f.Controls.Add(tabla);f.Controls.Add(barra);f.Controls.Add(resumenStock);
 var registros=d.Movimientos.SelectMany((o,k)=>o.Existencias.Select(m=>new{Nº=k+1,o.Fecha,Movimiento=m})).Reverse().ToList();
 string impresion="";
 Action listar=()=>{
 string q=buscar.Text.Trim();
 var filas=registros.Where(x=>{
 var m=x.Movimiento;
 return (tipo.SelectedIndex==0||(tipo.SelectedIndex==1?m.Cambio>0:m.Cambio<0))&&new[]{m.Codigo,m.Producto,m.Motivo,m.Usuario}.Any(t=>(t??"").IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0);
 }).Select(x=>new{x.Nº,Fecha=x.Fecha.ToString("dd/MM/yyyy HH:mm"),Código=x.Movimiento.Codigo,x.Movimiento.Producto,Entrada=Math.Max(0,x.Movimiento.Cambio),Salida=Math.Max(0,-x.Movimiento.Cambio),x.Movimiento.Saldo,x.Movimiento.Motivo,x.Movimiento.Usuario,x.Movimiento.Costo}).ToList();
 tabla.DataSource=filas;
 resumenStock.Text=filas.Count+" movimientos   ·   Entradas: "+filas.Sum(x=>(long)x.Entrada)+" unidades   ·   Salidas: "+filas.Sum(x=>(long)x.Salida)+" unidades";
 impresion=d.Empresa+" · HISTORIAL DE INVENTARIO\n"+tipo.Text+"   "+q+"\n"+resumenStock.Text+"\n\n"+string.Join("\n\n",filas.Select(x=>"#"+x.Nº+"  "+x.Fecha+"  "+x.Código+"  "+x.Producto+"\nEntrada "+x.Entrada+"   Salida "+x.Salida+"   Saldo "+x.Saldo+"   Costo L "+x.Costo.ToString("N2")+"\n"+x.Motivo+" · "+x.Usuario));
 };
 buscar.TextChanged+=(s,e)=>listar();tipo.SelectedIndexChanged+=(s,e)=>listar();
 Boton(barra,"Imprimir",()=>ImprimirTexto(impresion));listar();f.ShowDialog(this);
 }
 }
 void Entrada(Item i,int n,string contra){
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
 total.Text="Total L "+lineas.Sum(x=>x.Total).ToString("N2")+"      ISV incluido L "+lineas.Sum(x=>x.ISV).ToString("N2");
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
 if(f.ShowDialog(this)==DialogResult.OK&&MessageBox.Show("Cobro registrado. ¿Imprimir recibo?","GALIA",MessageBoxButtons.YesNo)==DialogResult.Yes)Imprimir(d.Movimientos.Count-1);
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
 consultar();f.ShowDialog(this);
 }
 }
 void Imprimir(int k){
 if(k<0||d.Movimientos[k].Detalle=="")throw new Exception("Seleccione una venta o un cobro en el diario.");
 var o=d.Movimientos[k];string texto="GALIA · CONTROL INTERNO #"+(k+1)+"\nSIN VALOR FISCAL\n"+o.Fecha.ToString("dd/MM/yyyy HH:mm")+"\n"+o.Detalle;
 ImprimirTexto(texto);
 }
 void ImprimirTexto(string texto){
 using(var doc=new PrintDocument())
 using(var dlg=new PrintDialog{Document=doc,UseEXDialog=true})
 using(var f=new Font("Arial",9)){
 if(dlg.ShowDialog()!=DialogResult.OK)return;
 doc.PrintPage+=(s,e)=>{
 var area=new RectangleF(5,5,e.PageSettings.PrintableArea.Width-10,e.PageSettings.PrintableArea.Height-10);
 int n,lineas;e.Graphics.MeasureString(texto,f,area.Size,StringFormat.GenericDefault,out n,out lineas);
 if(n<=0)throw new Exception("Revise el tamaño del papel.");
 e.Graphics.DrawString(texto.Substring(0,n),f,Brushes.Black,area);
 texto=texto.Substring(n);e.HasMorePages=texto.Length>0;
 };doc.Print();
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
 static Usuario Acceso(Datos datos,bool crear){
 bool primero=datos.Usuarios.Count==0;
 crear=crear||primero;
 FlowLayoutPanel panel;
 using(var f=Dialogo(primero?"Crear administrador":crear?"Crear usuarios":"Iniciar sesión",crear?365:245,out panel)){
 var negocio=Rotulo(panel,datos.Empresa+"  ·  "+datos.RTN);panel.SetFlowBreak(negocio,true);
 var nombre=Fila(panel,"Usuario");
 var clave=Fila(panel,"Contraseña",true);
 var repetir=crear?Fila(panel,"Confirmar contraseña",true):null;
 var admin=new CheckBox{Text="Administrador",AutoSize=true,Margin=new Padding(7)};
 if(crear){
 var ayuda=Rotulo(panel,"Contraseña de al menos 10 caracteres.");panel.SetFlowBreak(ayuda,true);
 if(!primero){panel.Controls.Add(admin);panel.SetFlowBreak(admin,true);}
 }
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
 return f.ShowDialog()==DialogResult.OK?elegido:null;
 }
 }
 static string NuevaEmpresa(){
 FlowLayoutPanel panel;
 using(var f=Dialogo("Crear empresa",490,out panel)){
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
 Boton(panel,"Crear empresa",()=>{
 string id=Req(rtn),nueva=Libro(dir,id),original=Path.Combine(dir,"libros.xml");
 var datos=new Datos{RTN=id,Empresa=Req(nombre),Ciudad=ciudad.Text.Trim(),Telefono=telefono.Text.Trim()};
 if(File.Exists(nueva)||(File.Exists(original)&&Datos.Leer(original).RTN==id))throw new Exception("Este RTN ya existe.");
 if(clave.Text!=repetir.Text)throw new Exception("Las contraseñas no coinciden.");
 datos.Usuarios.Add(Usuario.Crear(Req(usuario),clave.Text,true));
 if(MessageBox.Show("¿Crear empresa con RTN "+id+"? El RTN quedará fijo.","Confirmar",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 Directory.CreateDirectory(Path.GetDirectoryName(nueva));
 using(var l=File.Open(nueva+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
 if(File.Exists(nueva))throw new Exception("La empresa ya existe.");
 datos.Guardar(nueva);
 }
 creada=nueva;f.DialogResult=DialogResult.OK;
 });
 return f.ShowDialog()==DialogResult.OK?creada:null;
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
 static bool Elegir(){
 using(var lista=Empresas(dir)){
 if(lista.Rows.Count==0){file=NuevaEmpresa();return file!=null;}
 using(var f=new Form{Text="GALIA",ClientSize=new Size(800,335),StartPosition=FormStartPosition.CenterScreen,Font=fuente,BackColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
 f.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 f.Controls.Add(new PictureBox{Image=f.Icon.ToBitmap(),Left=22,Top=16,Width=36,Height=36,SizeMode=PictureBoxSizeMode.Zoom});
 f.Controls.Add(new Label{Text="GALIA",Left=65,Top=19,AutoSize=true,ForeColor=verde,Font=new Font("Segoe UI",16,FontStyle.Bold)});
 lista.SetBounds(22,68,756,185);f.Controls.Add(lista);
 var abrir=new Button{Text="Abrir empresa",FlatStyle=FlatStyle.Flat,BackColor=verde,ForeColor=Color.White,Left=604,Top=270,Width=174,Height=43,Font=new Font(fuente,FontStyle.Bold)};
 abrir.Click+=(s,e)=>{if(lista.CurrentRow==null)return;file=(string)lista.CurrentRow.Tag;f.DialogResult=DialogResult.OK;};
 var acciones=new FlowLayoutPanel{Left=19,Top=267,Width=550,Height=60};
 f.Controls.Add(acciones);
 Boton(acciones,"Crear empresa",()=>{
 var creada=NuevaEmpresa();
 if(creada!=null){file=creada;f.DialogResult=DialogResult.OK;}
 });
 Boton(acciones,"Crear usuarios",()=>{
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
 });
 f.Controls.Add(abrir);f.AcceptButton=abrir;
 lista.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0)abrir.PerformClick();};
 lista.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;abrir.PerformClick();}};
 f.Shown+=(s,e)=>{lista.CurrentCell=lista.Rows[0].Cells[0];lista.Focus();};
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
 File.Delete(otro);var rec=Datos.Leer(path);file=path;using(var ui=new App()){var handle=ui.Handle;foreach(TabPage page in ui.tabs.TabPages){ui.tabs.SelectedTab=page;var h=page.Handle;}var c=ui.Controls.Find("costo",true)[0];var r=ui.Controls.Find("recargo",true)[0];var pr=(TextBox)ui.Controls.Find("precio",true)[0];var t=(ComboBox)ui.Controls.Find("tasa",true)[0];var f=ui.Controls.Find("final",true)[0];
c.Text="100";r.Text="30";t.SelectedIndex=0;
if(!pr.ReadOnly||pr.Text!="130.00"||!f.Text.EndsWith(149.50m.ToString("N2")))return 10;
t.SelectedIndex=1;if(!f.Text.EndsWith(153.40m.ToString("N2")))return 11;
t.SelectedIndex=2;c.Text="10,05";r.Text="10";if(pr.Text!="11.06"||!f.Text.EndsWith(11.06m.ToString("N2")))return 12;
r.Text="-1";if(pr.Text!="")return 13;
r.Text="0";if(pr.Text!="10.05")return 14;
r.Text="";pr.Text="20";c.Text="12";if(pr.ReadOnly||pr.Text!="20")return 15;
ui.filtro.Text="0015";if(ui.productos.Rows.Count!=1)return 21;ui.filtro.Clear();ui.cesta.Add("0015",1);ui.Actualizar();if(ui.carrito.DataSource==null||ui.tabs.TabCount!=8)return 8;}using(var normal=new App(new Usuario{Nombre="Operador"})){if(normal.tabs.TabCount!=7||normal.tabs.TabPages[6].Text!="Configuración")return 20;}File.Delete(path);File.Delete(path+".bak");Directory.Delete(Path.GetDirectoryName(path));Directory.Delete(Path.GetDirectoryName(otro));Directory.Delete(raiz);
 return rec.Items.All(i=>i.Stock==1)&&rec.Movimientos.Count==1?0:6;
 }catch{return 7;}
 }
 CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("es-HN");
 Application.EnableVisualStyles();
 try{Directory.CreateDirectory(dir);while(Elegir()){
 using(var bloqueo=File.Open(file+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None)){
 if(!File.Exists(file))throw new IOException("No se encontró el libro seleccionado.");
 var datos=Datos.Leer(file);
 var activo=Acceso(datos,false);
 if(activo==null)return 0;
 if(datos.Usuarios.Count==0){datos.Usuarios.Add(activo);datos.Guardar(file);}
 using(var app=new App(activo)){Application.Run(app);if(!app.salirSesion)break;}}}
 }catch(Exception e){MessageBox.Show(e.Message,"GALIA | Compruebe si ya está abierto");return 1;}
 return 0;
 }
}


















