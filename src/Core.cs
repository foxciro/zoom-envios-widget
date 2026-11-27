using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace ZoomWidget;
public sealed class TrackEvent
{
 public string Status {get;set;} = "";
 public string Date {get;set;} = "";
 public string Office {get;set;} = "";
 public string Note {get;set;} = "";
 public string Identity {get;set;} = "";
}
public sealed class Shipment
{
 public string Code {get;set;} = "";
 public string Alias {get;set;} = "";
 public int SearchType {get;set;} = 1;
 public string Status {get;set;} = "Pendiente de consulta";
 public string Route {get;set;} = "";
 public string Error {get;set;} = "";
 public string Source {get;set;} = "";
 public DateTimeOffset? Checked {get;set;}
 public bool Paused {get;set;}
 public List<TrackEvent> Events {get;set;} = [];
 public string Fingerprint => Status+"|"+string.Join("|", Events.Select(e=>e.Identity));
}
public sealed class Settings
{
 public string Endpoint {get;set;} = "https://qa.zoom.red/consultaTrackingWs";
 public bool ClientApi {get;set;}
 public string ClientCode {get;set;} = "";
 public bool ProductionCertified {get;set;}
 public int Minutes {get;set;} = 5;
 public bool Topmost {get;set;} = true;
 public bool Notifications {get;set;} = true;
 public double Left {get;set;} = -1;
 public double Top {get;set;} = -1;
 public List<Shipment> Shipments {get;set;} = [];
 public string Profile => $"{Endpoint}|{ClientApi}|{ClientCode}";
 public bool IsTest => new Uri(Endpoint).Host is "qa.zoom.red" or "sandbox.zoom.red";
}
public static class Storage
{
 public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ZoomWidget");
 public static string FilePath => Path.Combine(Folder,"settings.json");
 public static string LoadError = "";
 public static Settings Load()
 {
  if(!File.Exists(FilePath)) return new Settings();
  try { var s=JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? throw new InvalidDataException(); Api.Validate(s); return s; }
  catch { LoadError="No se pudo leer la configuración guardada. El archivo original se conserva; revisa Ajustes antes de guardar."; return new Settings(); }
 }
 public static void Save(Settings s)
 {
  Directory.CreateDirectory(Folder);
  if(LoadError.Length>0 && File.Exists(FilePath)) { File.Copy(FilePath,FilePath+".backup-"+DateTime.Now.ToString("yyyyMMddHHmmss"),true); LoadError=""; }
  var temp=FilePath+".tmp"; File.WriteAllText(temp,JsonSerializer.Serialize(s,new JsonSerializerOptions{WriteIndented=true})); File.Move(temp,FilePath,true);
 }
}
public static class Api
{
 private static readonly HttpClient Http=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(20)};
 public static void Validate(Settings s)
 {
  if(!Uri.TryCreate(s.Endpoint,UriKind.Absolute,out var uri) || uri.Scheme!="https" || !(uri.Host=="zoom.red" || uri.Host.EndsWith(".zoom.red",StringComparison.OrdinalIgnoreCase)) || uri.UserInfo.Length>0 || uri.Query.Length>0 || uri.Fragment.Length>0 || !uri.IsDefaultPort)
   throw new ArgumentException("Usa una URL HTTPS de ZOOM, sin parámetros, usuario ni puerto personalizado.");
  if(!uri.AbsolutePath.EndsWith(s.ClientApi?"/getInfoTracking":"/consultaTrackingWs",StringComparison.Ordinal)) throw new ArgumentException("La ruta debe terminar en "+(s.ClientApi?"getInfoTracking":"consultaTrackingWs")+".");
  if(s.ClientApi && !Regex.IsMatch(s.ClientCode,@"^[0-9]{1,30}$")) throw new ArgumentException("La API de cliente exige un código de cliente numérico.");
  if(!s.IsTest && !s.ProductionCertified) throw new ArgumentException("Confirma la certificación y la URL de producción suministrada por ZOOM.");
  if(s.Minutes<1 || s.Minutes>60) throw new ArgumentException("El intervalo debe estar entre 1 y 60 minutos.");
 }
 public static void ValidateCode(string code) { if(!Regex.IsMatch(code,@"^[a-zA-Z0-9]{1,40}$")) throw new ArgumentException("Ingresa una guía o referencia alfanumérica de 1 a 40 caracteres."); }
 public static Uri Build(Settings s,Shipment item)
 {
  Validate(s); ValidateCode(item.Code);
  if(item.SearchType is not (1 or 2)) throw new ArgumentException("Tipo de búsqueda inválido.");
  string q=s.ClientApi?$"tipo_busqueda={item.SearchType}&codigo={Uri.EscapeDataString(item.Code)}&codigo_cliente={Uri.EscapeDataString(s.ClientCode)}":$"tipo_busqueda=1&numero={Uri.EscapeDataString(item.Code)}&web=1";
  return new Uri(s.Endpoint+"?"+q);
 }
 public static async Task<Shipment> Fetch(Settings s,Shipment item)
 {
  using var response=await Http.GetAsync(Build(s,item));
  if((int)response.StatusCode==429) throw new InvalidOperationException("ZOOM limita las consultas. Espera al siguiente ciclo.");
  response.EnsureSuccessStatusCode();
  var json=await response.Content.ReadAsStringAsync();
  if(json.Length>4_000_000) throw new InvalidOperationException("La respuesta de ZOOM supera el tamaño esperado.");
  return Parse(json,s.ClientApi,item.Code);
 }
 static JsonElement P(JsonElement e,string key) => e.ValueKind==JsonValueKind.Object && e.TryGetProperty(key,out var v)?v:default;
 static string S(JsonElement e,string key) {var v=P(e,key); return v.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null?"":v.ToString()=="null"?"":v.ToString();}
 static IEnumerable<JsonElement> Rows(JsonElement e) => e.ValueKind==JsonValueKind.Array?e.EnumerateArray():e.ValueKind==JsonValueKind.Object?[e]:[];
 public static Shipment Parse(string json,bool client,string code)
 {
  using var doc=JsonDocument.Parse(json); var root=doc.RootElement; var result=new Shipment{Code=code};
  string cod=S(root,"codrespuesta"), message=S(root,"mensaje");
  // COD_000 is success in the published collection; CODE_000 means not found in the article.
  if(cod!="COD_000") throw new InvalidOperationException($"ZOOM {cod}: {(message.Length>0?message:"Respuesta no reconocida")}");
  var body=P(root,"entidadRespuesta");
  if(S(body,"error").Length>0) throw new InvalidOperationException(S(body,"error"));
  if(client)
  {
   foreach(var row in Rows(body))
   {
    if(S(row,"descripcion_estatus").Length==0) continue;
    result.Events.Add(new TrackEvent{Status=S(row,"descripcion_estatus"),Date=(S(row,"fecha")+" "+S(row,"hora")).Trim(),Identity=$"{S(row,"codigo_estatus")}|{S(row,"fecha")}|{S(row,"hora")}|{S(row,"descripcion_estatus")}"});
   }
   result.Status=result.Events.FirstOrDefault()?.Status??"";
  }
  else
  {
   var infos=Rows(P(body,"infoZoom")).ToList();
   if(infos.Count>1) throw new InvalidOperationException("La referencia devuelve varias guías. Agrega cada número de guía por separado.");
   var info=infos.FirstOrDefault();
   result.Status=S(info,"descripcion_estatus");
   var origin=S(P(info,"origen"),"nombre"); var dest=S(P(info,"destino"),"nombre");
   result.Route=string.Join(" → ",new[]{origin,dest}.Where(x=>x.Length>0));
   foreach(var row in Rows(P(body,"traking")))
   {
    var status=P(row,"estatus"); string label=S(status,"nombreweb"); if(label.Length==0) label=S(status,"nombre");
    if(label.Length==0) continue;
    result.Events.Add(new TrackEvent{Status=label,Date=S(row,"fechahorareal"),Office=S(P(row,"oficina"),"nombre"),Note=S(row,"observacion"),Identity=S(row,"codtracking")+"|"+S(row,"codestatus")+"|"+label+"|"+S(row,"fechahorareal")});
   }
   if(result.Status.Length==0) result.Status=result.Events.FirstOrDefault()?.Status??"";
  }
  if(result.Status.Length==0) throw new InvalidOperationException("Sin información de rastreo para esta guía en este ambiente.");
  return result;
 }
}
