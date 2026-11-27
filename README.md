# ZOOM Envíos Widget

Widget de escritorio para Windows que permite consultar varias guías ZOOM, ver sus movimientos y recibir avisos cuando cambian. Aplicación independiente, desarrollada por Ciro Nava. No es una aplicación oficial ni está certificada por ZOOM.

## Uso gratuito

Este software se ofrece sin costo bajo la [licencia MIT](LICENSE). Cualquier persona, organización o la propia empresa ZOOM puede usarlo, copiarlo, modificarlo y distribuirlo, incluso en proyectos comerciales, conservando el aviso de licencia. No se cobra por esta autorización.

La licencia corresponde a este código. El acceso a las API, las condiciones del servicio y las marcas de ZOOM dependen de sus respectivos titulares. Publicar el software no constituye una autorización de acceso a producción ni una certificación de ZOOM.

## Funciones

- Varias guías o referencias con nombres personalizados.
- Actualización cada cinco minutos, configurable entre uno y sesenta.
- Historial de movimientos y exportación a texto.
- Avisos de cambios, pausa por envío y filtros.
- Ventana siempre visible, posición guardada y bandeja del sistema.
- Persistencia local del último resultado cuando falla la conexión.
- Dos servicios de rastreo documentados: `consultaTrackingWs` y `getInfoTracking`.

## Descargar y abrir

Descarga el ZIP para Windows x64 desde [Releases](https://github.com/foxciro/zoom-envios-widget/releases). Extrae su contenido y abre `ZoomWidget.exe`. La versión portátil incluye .NET; no requiere Node ni Python.

Agrega tu propia guía en la aplicación. No se incluyen guías personales, credenciales ni una configuración de producción.

Arrastra el encabezado para mover la ventana. El botón `—` la oculta y continúa el monitoreo; haz doble clic en el icono de la bandeja para volver. `×` cierra la aplicación y detiene las consultas. La computadora debe estar encendida y la app abierta; los avisos también dependen de Windows.

## Configurar el acceso a ZOOM

El ambiente predeterminado es **de pruebas**:

| Modalidad | URL documentada | Parámetros GET |
| --- | --- | --- |
| Pública | `https://qa.zoom.red/consultaTrackingWs` | `tipo_busqueda=1`, `numero`, `web=1` |
| De cliente | `https://sandbox.zoom.red/baaszoom/public/canguroazul/getInfoTracking` | `tipo_busqueda=1` (guía) o `2` (referencia), `codigo`, `codigo_cliente` |

En la modalidad pública se usa siempre `tipo_busqueda=1` para envíos; el valor 2 de ese servicio corresponde a MTCN y no se utiliza.

**Estado al 27 de noviembre de 2026:** el host público de QA no resolvió desde el equipo de pruebas. Se verificó una consulta HTTPS del ejemplo publicado para `getInfoTracking` en sandbox. Esto no demuestra acceso a producción ni el estado de envíos reales.

Solicita a ZOOM la URL vigente, los límites de consulta y la confirmación del proceso de certificación aplicable. En Ajustes, introduce únicamente una URL HTTPS oficial proporcionada por ZOOM. La confirmación de certificación de producción debe marcarse después de que ZOOM la otorgue. No se cambia de ambiente automáticamente.

La app realiza consultas secuenciales, sin solapamiento ni reintentos inmediatos, con espera de hasta 20 segundos por solicitud. El intervalo mínimo de un minuto es una decisión del software y debe ajustarse a los límites que indique ZOOM.

## Datos locales

Guías, configuración e historial se guardan en `%LOCALAPPDATA%\ZoomWidget\settings.json`. No hay servidor propio ni telemetría. Las consultas van directamente a ZOOM mediante HTTPS. El archivo local no está cifrado; utiliza una cuenta de Windows propia. No publiques ese archivo ni fotografías de etiquetas.

Los campos desconocidos de JSON se ignoran. Se distinguen `COD_000`, usado como éxito en los ejemplos de Postman, y `CODE_000`, descrito como información inexistente en el artículo. El primer resultado establece la base para avisos posteriores.

## Compilar y comprobar

Requiere Windows y .NET SDK 9.

```powershell
dotnet build src/ZoomWidget.csproj -c Release
dotnet publish src/ZoomWidget.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o dist
$test = Start-Process dist/ZoomWidget.exe -ArgumentList '--self-test', 'tests' -Wait -PassThru
if ($test.ExitCode -ne 0) { throw 'Fallaron las comprobaciones' }
```

El resultado se escribe en `tests/test-results.txt`. Los fixtures son datos sintéticos y prueban el formato de respuesta, sin etiquetas o información personal. La opción adicional `--live` consulta exclusivamente la guía y el código de cliente de ejemplo publicados por ZOOM en su documentación; requiere conexión a internet.

El ejecutable publicado no tiene firma de editor. El código fuente permite inspeccionar y compilar la aplicación.

## Documentación y solicitud

- [Documentación oficial de las API ZOOM](https://zoom.red/api-documentacion-zoom-envios/).
- [Colección pública de Postman enlazada por ZOOM](https://documenter.getpostman.com/view/6789630/S1Zz6V2v).
- [Borrador para consultar autorización y certificación](docs/solicitud-zoom.md).

No se ha enviado una solicitud en nombre del autor ni se ha obtenido aprobación de ZOOM.
