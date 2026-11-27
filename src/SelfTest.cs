using System.IO;
namespace ZoomWidget;
public static class SelfTest
{
 public static int Run(string[] args)
 {
  var log=new List<string>();
  void Check(bool condition,string name){if(!condition)throw new Exception(name);log.Add("OK "+name);}
  void Reject(Action action,string name){try{action();}catch{log.Add("OK "+name);return;}throw new Exception(name);}
  try
  {
   var s=new Settings();Api.Validate(s);
   var uri=Api.Build(s,new Shipment{Code="1234567890"});Check(uri.Query=="?tipo_busqueda=1&numero=1234567890&web=1","Parámetros del servicio público");
   Reject(()=>Api.ValidateCode("x&web=0"),"Rechaza parámetros inyectados");Reject(()=>Api.ValidateCode(new string('x',41)),"Límite 40 caracteres");Reject(()=>Api.ValidateCode(""),"Guía vacía");
   Reject(()=>Api.Validate(new Settings{Endpoint="http://qa.zoom.red/consultaTrackingWs"}),"Exige HTTPS");
   Reject(()=>Api.Validate(new Settings{Endpoint="https://zoom.red.evil.com/consultaTrackingWs",ProductionCertified=true}),"Restringe dominios");
   Reject(()=>Api.Validate(new Settings{Endpoint="https://zoom.red/consultaTrackingWs"}),"Exige certificación de producción");
   Reject(()=>Api.Validate(new Settings{Minutes=0}),"Intervalo inválido");
   Reject(()=>Api.Validate(new Settings{ClientApi=true,Endpoint="https://sandbox.zoom.red/baaszoom/public/canguroazul/getInfoTracking"}),"Exige código de cliente");
   var client=new Settings{ClientApi=true,ClientCode="407940",Endpoint="https://sandbox.zoom.red/baaszoom/public/canguroazul/getInfoTracking"};
   Check(Api.Build(client,new Shipment{Code="ABC123",SearchType=2}).Query.Contains("tipo_busqueda=2&codigo=ABC123&codigo_cliente=407940"),"Referencia API cliente");
   string folder=args.Length>1?args[1]:".";
   var c=Api.Parse(File.ReadAllText(Path.Combine(folder,"tracking-example.json")),true,"71090585");Check(c.Events.Count==8 && c.Status=="ENTREGADO AL CLIENTE","Fixture de API cliente y orden");
   var p=Api.Parse(File.ReadAllText(Path.Combine(folder,"public-example.json")),false,"1000242115");Check(p.Events.Count==3 && p.Route=="CARACAS → MARACAIBO" && p.Status=="FALLA DE ENLACE","Fixture público con historial anidado");
   Reject(()=>Api.Parse("{\"codrespuesta\":\"CODE_000\",\"mensaje\":\"NO EXISTE\"}",false,"1"),"CODE_000 no se confunde con COD_000");
   Reject(()=>Api.Parse("{\"codrespuesta\":\"COD_000\",\"entidadRespuesta\":null}",false,"1"),"Respuesta vacía");
   Reject(()=>Api.Parse("{\"codrespuesta\":\"COD_000\",\"entidadRespuesta\":{\"error\":\"No existe\"}}",false,"1"),"Error anidado");
   Reject(()=>Api.Parse("<html>Error</html>",false,"1"),"Respuesta no JSON");
   if(args.Contains("--live")){var live=Api.Fetch(client,new Shipment{Code="71090585"}).GetAwaiter().GetResult();Check(live.Events.Count>0,"HTTPS real con ejemplo oficial de sandbox");}
   File.WriteAllLines(Path.Combine(folder,"test-results.txt"),log);return 0;
  }
  catch(Exception ex){log.Add("FAIL "+ex);File.WriteAllLines("test-failure.txt",log);return 1;}
 }
}
