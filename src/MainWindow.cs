using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
namespace ZoomWidget;
public sealed class MainWindow : Window
{
 readonly Settings settings=Storage.Load();
 readonly StackPanel cards=new();
 readonly TextBlock summary=new(), footer=new();
 readonly Button refresh=new(){Content="↻  Actualizar"};
 readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(15)};
 readonly Forms.NotifyIcon tray=new();
 bool busy,exit;
 DateTimeOffset next=DateTimeOffset.Now;
 string filter="Todas";
 public MainWindow()
 {
  Title="Mis envíos · ZOOM Widget"; Width=430; Height=720; MinWidth=370; MinHeight=470;
  WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.CanResizeWithGrip; Background=Brush("#F4F7FB"); FontFamily=new FontFamily("Segoe UI"); FontSize=13;
  Topmost=settings.Topmost; WindowStartupLocation=WindowStartupLocation.CenterScreen;
  if(settings.Left>=0 && settings.Top>=0 && settings.Left<SystemParameters.VirtualScreenWidth-80 && settings.Top<SystemParameters.VirtualScreenHeight-80) {WindowStartupLocation=WindowStartupLocation.Manual;Left=settings.Left;Top=settings.Top;}
  var root=new DockPanel{Margin=new Thickness(20)}; Content=root;
  var header=new DockPanel{Margin=new Thickness(0,0,0,18)}; DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  var controls=new StackPanel{Orientation=Orientation.Horizontal}; DockPanel.SetDock(controls,Dock.Right);header.Children.Add(controls);
  controls.Children.Add(Btn("⚙",(_,_)=>OpenSettings(),"Ajustes"));
  controls.Children.Add(Btn("—",(_,_)=>{Hide();tray.ShowBalloonTip(2000,"ZOOM Widget","Sigo monitoreando desde la bandeja del sistema.",Forms.ToolTipIcon.Info);},"Ocultar en la bandeja"));
  controls.Children.Add(Btn("×",(_,_)=>Close(),"Salir"));
  var brand=new StackPanel();brand.Children.Add(Txt("ZOOM",24,true));brand.Children.Add(Txt("MONITOR DE ENVÍOS",10,false,"#667890"));header.Children.Add(brand);
  header.MouseLeftButtonDown+=(_,e)=>{if(e.ButtonState==MouseButtonState.Pressed && e.OriginalSource is TextBlock)DragMove();};
  var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
  var buttons=new DockPanel{Margin=new Thickness(0,12,0,8)};
  var add=Btn("＋ Agregar envío",(_,_)=>AddShipment()); add.Background=Brush("#F8C548");DockPanel.SetDock(add,Dock.Left);buttons.Children.Add(add);
  refresh.Click+=async(_,_)=>await RefreshAll(true);buttons.Children.Add(refresh);bottom.Children.Add(buttons);
  footer.FontSize=11;footer.Foreground=Brush("#667890");bottom.Children.Add(footer);
  var link=Btn("Documentación y acceso a producción ↗",(_,_)=>OpenUrl("https://zoom.red/api-documentacion-zoom-envios/"));link.FontSize=10;bottom.Children.Add(link);
  var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
  top.Children.Add(Txt("Mis envíos",28,true)); summary.Margin=new Thickness(0,4,0,10);top.Children.Add(summary);
  var filters=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10)};
  foreach(var f in new[]{"Todas","Activas","Pausadas"}) {var b=Btn(f,(_,_)=>{filter=f;Render();});b.FontSize=11;filters.Children.Add(b);} top.Children.Add(filters);
  root.Children.Add(new ScrollViewer{Content=cards,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  tray.Icon=System.Drawing.SystemIcons.Information;tray.Text="ZOOM Widget · Mis envíos";tray.Visible=true;
  var menu=new Forms.ContextMenuStrip();menu.Items.Add("Mostrar widget",null,(_,_)=>Dispatcher.Invoke(ShowWidget));menu.Items.Add("Actualizar",null,async(_,_)=>await Dispatcher.InvokeAsync(async()=>await RefreshAll(true)));menu.Items.Add("Salir",null,(_,_)=>Dispatcher.Invoke(()=>{exit=true;Close();}));tray.ContextMenuStrip=menu;
  tray.DoubleClick+=(_,_)=>Dispatcher.Invoke(ShowWidget);
  timer.Tick+=async(_,_)=>{if(DateTimeOffset.Now>=next)await RefreshAll(false);};timer.Start();
  Closing+=(_,_)=>{exit=true;timer.Stop();settings.Left=Left;settings.Top=Top;Save();tray.Dispose();};
  Loaded+=async(_,_)=>{if(Storage.LoadError.Length>0)MessageBox.Show(this,Storage.LoadError,"Configuración");Render();await RefreshAll(false);};
 }
 static SolidColorBrush Brush(string c)=>(SolidColorBrush)new BrushConverter().ConvertFromString(c)!;
 static TextBlock Txt(string text,double size=13,bool bold=false,string color="#142D50")=>new(){Text=text,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Foreground=Brush(color),TextWrapping=TextWrapping.Wrap};
 static Button Btn(string text,RoutedEventHandler action,string? tip=null){var b=new Button{Content=text,ToolTip=tip??text};b.Click+=action;return b;}
 void ShowWidget(){Show();WindowState=WindowState.Normal;Activate();}
 void Save(){try{Storage.Save(settings);}catch(Exception ex){footer.Text="No se pudo guardar: "+ex.Message;}}
 void Render()
 {
  cards.Children.Clear(); summary.Text=$"{settings.Shipments.Count} envíos guardados · {(settings.IsTest?"AMBIENTE DE PRUEBAS":"PRODUCCIÓN")}";
  summary.Foreground=Brush(settings.IsTest?"#97630A":"#24765D");
  var items=settings.Shipments.Where(s=>filter=="Todas" || (filter=="Pausadas"?s.Paused:!s.Paused)).ToList();
  if(items.Count==0)
  {
   var blank=new StackPanel{Margin=new Thickness(12,30,12,25)};
   blank.Children.Add(Txt("□",48,true,"#A2B4CA"));blank.Children.Add(Txt(settings.Shipments.Count==0?"Tus paquetes, a la vista":"No hay envíos en este filtro",21,true));
   blank.Children.Add(Txt("Agrega una guía para consultar su estado y recibir avisos cuando cambie.",14,false,"#667890"));
   if(settings.Shipments.Count==0)blank.Children.Add(Btn("Agregar una guía",(_,_)=>AddShipment()));
   cards.Children.Add(blank);
  }
  foreach(var s in items)
  {
   var stack=new StackPanel();var box=new Border{Background=Brush("#FFFFFF"),CornerRadius=new CornerRadius(14),Padding=new Thickness(16),Margin=new Thickness(0,0,0,12),BorderBrush=Brush("#E2E8F0"),BorderThickness=new Thickness(1),Child=stack};
   stack.Children.Add(Txt(s.Alias.Length>0?s.Alias:"Envío ZOOM",16,true));
   stack.Children.Add(Txt("# "+s.Code+(s.Paused?" · PAUSADO":""),12,false,"#667890"));
   var state=Txt(s.Status,14,true,s.Status.Contains("ENTREGADO",StringComparison.OrdinalIgnoreCase)?"#24765D":"#204F8B");state.Margin=new Thickness(0,14,0,6);stack.Children.Add(state);
   if(s.Route.Length>0)stack.Children.Add(Txt(s.Route,12));
   stack.Children.Add(Txt(s.Checked.HasValue?$"Consulta: {s.Checked.Value.ToLocalTime():dd/MM HH:mm}":"Aún no consultado",10,false,"#667890"));
   if(s.Source.Length>0 && s.Source!=settings.Profile)stack.Children.Add(Txt("Resultado de la configuración anterior. Actualiza para consultar el ambiente actual.",11,false,"#97630A"));
   if(s.Error.Length>0){var err=Txt(s.Error,12,false,"#AA4A30");err.Margin=new Thickness(0,8,0,0);stack.Children.Add(err);if(s.Checked.HasValue)stack.Children.Add(Txt("Se conserva el último resultado disponible.",10,false,"#97630A"));}
   var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,12,0,0)};
   row.Children.Add(Btn("Historial",(_,_)=>ShowHistory(s))); row.Children.Add(Btn(s.Paused?"Reanudar":"Pausar",(_,_)=>{s.Paused=!s.Paused;Save();Render();}));
   row.Children.Add(Btn("Copiar",(_,_)=>{System.Windows.Clipboard.SetText(s.Code);footer.Text="Guía copiada.";}));
   row.Children.Add(Btn("×",(_,_)=>{if(MessageBox.Show(this,"¿Quitar esta guía del widget?","Quitar envío",MessageBoxButton.YesNo)==MessageBoxResult.Yes){settings.Shipments.Remove(s);Save();Render();}},"Quitar envío"));stack.Children.Add(row);cards.Children.Add(box);
  }
  if(!busy)footer.Text=$"Cada {settings.Minutes} min · {(settings.Topmost?"Siempre visible":"Ventana normal")} · App independiente";
 }
 async Task RefreshAll(bool manual)
 {
  if(busy||exit)return;busy=true;refresh.IsEnabled=false;footer.Text="Consultando ZOOM…";
  try
  {
   Api.Validate(settings);
   foreach(var item in settings.Shipments.Where(s=>!s.Paused).ToList())
   {
    if(exit)break;
    try
    {
     var before=item.Fingerprint;var hadData=item.Checked.HasValue && item.Source==settings.Profile;
     var result=await Api.Fetch(settings,item);
     if(exit)break;
     item.Status=result.Status;item.Events=result.Events;item.Route=result.Route;item.Checked=DateTimeOffset.Now;item.Source=settings.Profile;item.Error="";
     if(hadData && before!=item.Fingerprint && settings.Notifications)tray.ShowBalloonTip(8000,"Cambio en "+(item.Alias.Length>0?item.Alias:item.Code),item.Status,Forms.ToolTipIcon.Info);
    }
    catch(Exception ex){item.Error=ex is TaskCanceledException?"ZOOM no respondió a tiempo. Se intentará en el siguiente ciclo.":ex is System.Net.Http.HttpRequestException?"No se pudo conectar con ZOOM. Revisa tu conexión y la URL del ambiente en Ajustes.":ex is System.Text.Json.JsonException?"ZOOM devolvió una respuesta que no es JSON válido.":ex.Message;}
   }
   if(!exit)Save();
  }
  catch(Exception ex){if(manual)MessageBox.Show(this,ex.Message,"Revisa los ajustes");footer.Text=ex.Message;}
  finally {busy=false;refresh.IsEnabled=true;next=DateTimeOffset.Now.AddMinutes(settings.Minutes);if(!exit)Render();}
 }
 Window Dialog(string title,int height=540)
 {
  return new Window{Title=title,Owner=this,Width=440,Height=height,MinWidth=380,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Brush("#F4F7FB"),FontFamily=FontFamily,FontSize=13,ShowInTaskbar=false};
 }
 void AddShipment(string code="",string alias="")
 {
  var dialog=Dialog("Agregar envío",430);var p=new StackPanel{Margin=new Thickness(24)};dialog.Content=p;
  p.Children.Add(Txt("Un nuevo envío",23,true));p.Children.Add(Txt("Número de guía o referencia"));var input=new System.Windows.Controls.TextBox{Text=code,MaxLength=40};p.Children.Add(input);
  p.Children.Add(Txt("Nombre para identificarlo (opcional)"));var name=new System.Windows.Controls.TextBox{Text=alias,MaxLength=80};p.Children.Add(name);
  var reference=new System.Windows.Controls.CheckBox{Content="Es una referencia (API de cliente)"};if(settings.ClientApi)p.Children.Add(reference);
  p.Children.Add(Txt(settings.IsTest?"Ambiente de pruebas: la respuesta puede no corresponder a tu envío real.":"La consulta se realizará en el ambiente configurado.",12,false,"#97630A"));
  p.Children.Add(Btn("Guardar y consultar",async(_,_)=>{try{string value=input.Text.Trim();Api.ValidateCode(value);int type=reference.IsChecked==true?2:1;if(settings.Shipments.Any(x=>x.Code==value&&x.SearchType==type))throw new ArgumentException("Esta guía ya está agregada.");settings.Shipments.Add(new Shipment{Code=value,Alias=name.Text.Trim(),SearchType=type});Save();dialog.Close();Render();await RefreshAll(true);}catch(Exception ex){MessageBox.Show(dialog,ex.Message,"Revisa la guía");}}));dialog.ShowDialog();
 }
 void ShowHistory(Shipment s)
 {
  var dialog=Dialog("Historial · "+s.Code,620);var p=new StackPanel{Margin=new Thickness(24)};dialog.Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  p.Children.Add(Txt(s.Alias.Length>0?s.Alias:s.Code,23,true));p.Children.Add(Txt("Guía "+s.Code+" · "+(settings.IsTest?"PRUEBAS":"PRODUCCIÓN"),12,false,"#97630A"));
  if(s.Events.Count==0)p.Children.Add(Txt("Aún no hay movimientos disponibles. Consulta la guía o revisa el ambiente en Ajustes."));
  foreach(var e in s.Events){var entry=new StackPanel{Margin=new Thickness(0,18,0,0)};entry.Children.Add(Txt("● "+e.Status,13,true));entry.Children.Add(Txt(e.Date,11,false,"#667890"));if(e.Office.Length>0)entry.Children.Add(Txt(e.Office,12));if(e.Note.Length>0)entry.Children.Add(Txt(e.Note,11,false,"#667890"));p.Children.Add(entry);}
  p.Children.Add(Btn("Exportar historial…",(_,_)=>{var save=new Microsoft.Win32.SaveFileDialog{Filter="Archivo de texto|*.txt",FileName="ZOOM-"+s.Code+".txt"};if(save.ShowDialog(dialog)==true){try{File.WriteAllText(save.FileName,$"ZOOM Widget · {s.Code}\n{s.Status}\nÚltima consulta: {s.Checked}\nOrigen: {s.Source.Split('|')[0]}\n\n"+string.Join("\n\n",s.Events.Select(e=>$"{e.Date}\n{e.Status}\n{e.Office}\n{e.Note}")));}catch(Exception ex){MessageBox.Show(dialog,ex.Message);}}}));dialog.ShowDialog();
 }
 void OpenSettings()
 {
  if(busy){MessageBox.Show(this,"Espera a que termine la consulta actual.");return;}
  var dialog=Dialog("Ajustes · ZOOM Widget",680);var p=new StackPanel{Margin=new Thickness(24)};dialog.Content=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  p.Children.Add(Txt("Tu widget, a tu manera",22,true));
  var client=new System.Windows.Controls.CheckBox{Content="Usar API de cliente (getInfoTracking)",IsChecked=settings.ClientApi};p.Children.Add(client);
  p.Children.Add(Txt("URL del servicio HTTPS"));var url=new System.Windows.Controls.TextBox{Text=settings.Endpoint};p.Children.Add(url);
  var hint=Txt("Público: https://qa.zoom.red/consultaTrackingWs\nCliente: https://sandbox.zoom.red/baaszoom/public/canguroazul/getInfoTracking",10,false,"#667890");p.Children.Add(hint);
  client.Click+=(_,_)=>{url.Text=client.IsChecked==true?"https://sandbox.zoom.red/baaszoom/public/canguroazul/getInfoTracking":"https://qa.zoom.red/consultaTrackingWs";};
  p.Children.Add(Txt("Código de cliente (solo API de cliente)"));var code=new System.Windows.Controls.TextBox{Text=settings.ClientCode,MaxLength=30};p.Children.Add(code);
  p.Children.Add(Txt("Actualizar cada cuántos minutos (1–60)"));var interval=new System.Windows.Controls.TextBox{Text=settings.Minutes.ToString(),MaxLength=2};p.Children.Add(interval);
  var pin=new System.Windows.Controls.CheckBox{Content="Mantener encima de otras ventanas",IsChecked=settings.Topmost};p.Children.Add(pin);
  var notify=new System.Windows.Controls.CheckBox{Content="Avisar cuando cambie un envío",IsChecked=settings.Notifications};p.Children.Add(notify);
  var certified=new System.Windows.Controls.CheckBox{Content="ZOOM certificó mi integración y me suministró esta URL de producción",IsChecked=settings.ProductionCertified};p.Children.Add(certified);
  p.Children.Add(Txt("El pase a producción requiere pruebas y certificación por ZOOM. No se incluyen credenciales de ejemplo. Tus guías se guardan solo en este equipo y se consultan directamente a ZOOM.",11,false,"#667890"));
  p.Children.Add(Btn("Guardar ajustes",(_,_)=>{try{if(!int.TryParse(interval.Text,out int min))throw new ArgumentException("El intervalo debe ser numérico.");var candidate=new Settings{Endpoint=url.Text.Trim().TrimEnd('/'),ClientApi=client.IsChecked==true,ClientCode=code.Text.Trim(),Minutes=min,ProductionCertified=certified.IsChecked==true};Api.Validate(candidate);settings.Endpoint=candidate.Endpoint;settings.ClientApi=candidate.ClientApi;settings.ClientCode=candidate.ClientCode;settings.Minutes=min;settings.ProductionCertified=candidate.ProductionCertified;settings.Topmost=pin.IsChecked==true;settings.Notifications=notify.IsChecked==true;Topmost=settings.Topmost;Save();next=DateTimeOffset.Now;Render();dialog.Close();}catch(Exception ex){MessageBox.Show(dialog,ex.Message,"Revisa los ajustes");}}));
  dialog.ShowDialog();
 }
 static void OpenUrl(string url){System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});}
}
