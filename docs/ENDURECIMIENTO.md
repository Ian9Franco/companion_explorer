# Qué endurecí y cómo lo compruebo

Escribí esto después de cerrar el loopback, el actualizador, el acceso a archivos, la ventana, los modelos, la clave del proveedor, el catálogo y la marca. El comportamiento de producto que no era endurecimiento lo dejé como estaba: sin variable, la marca es Companion; los modelos siguen junto a la app; el GET de ajustes no devuelve la clave; el footer no lo toqué.

El bind sigue siendo `http://127.0.0.1:5080` (`Program.cs` y `appsettings.json`). `AllowedHosts` sigue siendo `localhost;127.0.0.1`. CORS no ganó orígenes ni `Access-Control-Allow-Private-Network`. Las consultas del catálogo siguen parametrizadas.

## 1. El núcleo ya no atiende a cualquiera

Antes, cualquier proceso de la máquina —y un formulario o un `<img>` de una página— podía llamar a `127.0.0.1:5080`. CORS no frena a curl ni a un POST simple.

Ahora el Host genera 32 bytes, los guarda en `%LocalAppData%\CompanionExplorer\api.token` con permiso solo para el usuario, y se los pasa al proceso del API por el entorno de ese proceso, no por la línea de comandos. El middleware exige `Authorization: Bearer` en todas las rutas, `/health` incluido. La comparación hashea los dos lados y usa tiempo constante. Si el token no está bien formado (64 hex), el núcleo no arranca.

La cookie `ce_media` es `SameSite=Strict` y `HttpOnly`. La emite el Host. Alcanza para `GET` y `HEAD`, que es como el visor pide imágenes y video. Un `POST` con solo la cookie responde 401, así un formulario ciego no descarga el instalador ni escribe la clave.

Como `https://companion.local` y `http://127.0.0.1` son sitios distintos, el navegador no manda esa cookie en un `<img>`. Por eso el Host, además, agrega el encabezado en cada pedido del WebView hacia el puerto 5080. El script de arranque deja `window.__COMPANION_TOKEN` solo si el documento es `companion.local`, `localhost` o `127.0.0.1`. Las URLs de `/file` y `/thumb` no llevan el token en la query.

Si el puerto ya responde y no conoce el token, el Host no se engancha. Muestra el error y sale. Antes, un 200 en `/health` le alcanzaba para tratar a ese proceso como el núcleo.

En desarrollo, `dotnet run` está en Development y crea el mismo archivo. `npm run dev` levanta un proxy en `127.0.0.1:5081` que lee el archivo y pone el encabezado. El valor no entra en `NEXT_PUBLIC_*`.

**Cómo lo compruebo.** `dotnet test` cubre `ApiTokenTests`: sin token, `/health`, `/file`, `/folders`, `/libraries`, `/brain/settings` y el POST del instalador son 401. La cookie autoriza `/health` y no autoriza el POST. Con el bearer, `/brand` dice `companion`. Un `Host: evil.example` es 400. Un preflight de `https://evil.example` no trae `Access-Control-Allow-Private-Network` ni `Access-Control-Allow-Origin`. Sin token y en Production, el host de prueba ni siquiera arranca.

A mano, con el API ya corriendo:

```powershell
Invoke-WebRequest http://127.0.0.1:5080/health -UseBasicParsing
# 401

$tok = Get-Content "$env:LOCALAPPDATA\CompanionExplorer\api.token"
Invoke-RestMethod http://127.0.0.1:5080/health -Headers @{ Authorization = "Bearer $tok" }
```

## 2. El actualizador ejecuta un solo exe, y firmado

Antes tomaba el primer asset cuyo nombre contenía `Setup` y terminaba en `.exe`, lo escribía en temp con ese nombre y lo lanzaba con `UseShellExecute` y `/SILENT /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS`. La respuesta incluía la ruta.

Ahora el nombre tiene que ser exactamente `CompanionExplorer-Setup.exe`. Un `..\` o un `OtherSetup.exe` no sirve. La URL tiene que ser `https` y el host, después de cada redirect, uno de `github.com`, `objects.githubusercontent.com` o `release-assets.githubusercontent.com`. La descarga va a un archivo temporal de nombre aleatorio, con tope de 512 MB.

Para lanzar el exe hace falta **una** de estas dos cosas: que el release traiga `CompanionExplorer-Setup.exe.sha256` y el hash del archivo descargado coincida (el workflow de release lo publica junto al instalador), **o** que en Windows la firma Authenticode tenga cadena válida y el publicador `Ian9Franco`. Si no hay `.sha256` en el release y el exe no está firmado, rechazo con un mensaje claro y no llamo a `Process.Start`. Si hay `.sha256` pero no coincide, también rechazo.

El proceso del instalador no hereda el token, la API key, `COMPANION_DATA_DIR`, `COMPANION_INSTALL_DIR` ni las variables de la ventana. `UseShellExecute` queda en false. La respuesta es `{ "started": true }`.

**Cómo lo compruebo.** `HardeningRulesTests` rechaza los nombres y las URLs que no corresponden, arma el `ProcessStartInfo` sin las variables secretas, y cubre `InstallerLaunchPolicy`. `WindowsInstallerTrust` sobre un exe sin firma devuelve false. No hay un test que lance el instalador de verdad.

## 3. Archivos, miniaturas y UNC

`/file` y `/thumb` ya no leen cualquier ruta que el proceso pueda abrir. Primero descarto `\\.\` y `\\?\`. Si la ruta es `\\equipo\...` y ese equipo no fue aprobado en esta sesión, respondo 403 con `unc-approval-required` y no llego a `File.Exists` ni a enumerar el recurso. Así un pedido anónimo —que ya cae en el 401— y uno autenticado que solo repite el query string no disparan SMB.

La UI, cuando el usuario pulsa «Conectar», hace `POST /network/approve` con el nombre del equipo y recién ahí vuelve a pedir la carpeta. Catalogar la raíz de un disco o un UNC sin `"confirm": true` responde 409 y no encola el escaneo. El diálogo de la app reintenta con la confirmación.

Un archivo se sirve si está en el catálogo o bajo una biblioteca o una carpeta abierta en la sesión. Si es un enlace, miro el destino y aplico la misma regla al destino: un symlink que sale de la biblioteca no se indexa y no se sirve. Los placeholders cuyo destino no se puede leer como enlace siguen en el escaneo.

Los errores de carpeta ya no copian `ex.Message` al cliente.

El SVG no se devuelve como miniatura (204, sin leerlo como documento). En `/file`, un SVG lleva `Content-Disposition` de descarga, `nosniff` y `Content-Security-Policy: sandbox; default-src 'none'; script-src 'none'`. «Abrir original» ya no es un `target="_blank"` hacia el API: en la ventana, un mensaje `open-file` abre el medio con el shell, y solo si la extensión es de imagen, video o audio. En el navegador de desarrollo se baja a un blob y se abre ese blob, no el origen del API.

El extractor del shell pide la miniatura solo con `SIIGBF_THUMBNAILONLY`. Skia no decodifica si el lado pasa de 16384 o si el bitmap pasa de 40 megapíxeles.

Al arrancar, un rescan automático se saltea las bibliotecas UNC. Las de disco local se siguen reencolando, salvo `COMPANION_SCAN_ON_START=false`.

**Cómo lo compruebo.** `ApiTokenTests` pide `/file` de un jpg que nadie abrió y recibe 403, y `GET /folders` de `\\evil\share` recibe 403 con el código, sin haber aprobado el equipo. `CatalogTests` indexa `100%_real.jpg` y `o'hara.jpg` sin que `%` ni `_` se coman el resto, y un symlink hacia afuera de la biblioteca no aparece en el catálogo.

## 4. La ventana

La navegación se cancela si no es `https://companion.local`, `about:blank`, o —solo en desarrollo— `http://localhost` o `http://127.0.0.1`. `http://127.0.0.1:5080/...` no entra, así un SVG del API no se vuelve documento de la ventana. Las ventanas nuevas se cancelan.

`postMessage` se ignora si el origen no está en esa lista. `quit-for-update` solo cierra si el origen es `companion.local` o, con el modo de desarrollo, localhost. `COMPANION_WEB_URL` se ignora salvo que además esté `COMPANION_DEV_WEB=1` y el URL sea localhost. El mapeo de `out/` es `DenyCors`. DevTools queda apagado salvo ese interruptor. El perfil de WebView2 vive en `%LocalAppData%\CompanionExplorer\webview`.

El proceso del API no hereda el entorno completo. Se queda con lo que .NET necesita para arrancar, la marca ya validada, el token, y las variables de datos y de proveedor que el núcleo sí usa. El instalador, en el paso 2, no las recibe.

**Cómo lo compruebo.** `HardeningRulesTests` cubre la lista de navegación y el origen de `quit-for-update`. La ventana en sí no corre en este Linux; el código está en `MainWindow.xaml.cs` y `ApiLifetime.cs`.

## 5. Modelos junto a la app

Siguen en `{instalación}/models/`, no en AppData. `COMPANION_INSTALL_DIR` tiene que existir. La caminata hacia arriba ya no acepta una carpeta `models/` cualquiera: hace falta `Start-Companion.bat`, `CompanionExplorer.Host.exe`, o el `.sln` junto al manifest.

No bajo un archivo si el id o el nombre no es un solo segmento, si la URL no es `https`, o si falta un SHA-256 de 64 hex. Cada redirect tiene que seguir en el host original o en la lista corta (GitHub y Hugging Face). El temporal se borra si el hash no cierra. `OnnxBundleEmbedder` no crea una sesión si el hash del manifest no coincide con el archivo. El manifest del repo sigue con URL y hash vacíos, así que hoy no se descarga nada. Cuando se completen, tienen que venir los dos campos juntos.

**Cómo lo compruebo.** `HardeningRulesTests` rechaza `../CompanionExplorer.Api.exe`, un segmento con barra, un SHA vacío y un `http://`.

## 6. La clave del proveedor

El GET sigue sin devolverla. Saqué `settingsPath` de esa respuesta y `modelsDirectory` del estado, para no publicar rutas locales. El tooltip del modo cerebro muestra el mensaje, no el directorio.

En Windows la clave se cifra con DPAPI del usuario y la entropía fija `CompanionExplorer.BrainSecret.v1`. Eso no protege de otro proceso del mismo usuario: DPAPI no da para más, y no lo prometo. Fuera de Windows `SaveApiKey` lanza y no escribe `brain.provider.key` ni el `.aes` de al lado, que era la clave en claro. `ClearApiKey` borra los dos archivos si quedaron.

**Cómo lo compruebo.** `BrainSecretStoreTests` y `BrainConfigurationServiceTests` cubren el rechazo fuera de Windows y que el JSON de la vista no contiene `providerApiKey`, `settingsPath` ni el valor `sk-local-test`. `GET /brain/settings` en `ApiTokenTests` tampoco los trae.

## 7. El catálogo

Las consultas no las reescribí. Al crear el directorio de datos y `catalog.db`, ajusto el ACL al usuario actual (en Linux, modo `0700` / `0600`). `COMPANION_DATA_DIR` en UNC o bajo `C:\Users\Public` aborta el arranque. No cifré la base.

**Cómo lo compruebo.** `HardeningRulesTests` rechaza `\\servidor\datos` y, en Linux, el modo del directorio queda solo para el usuario. El LIKE está en `CatalogTests`.

## 8. Marca

Sin variable, o con vacío, es `companion`. `fanger` solo si `COMPANION_BRAND` es esa palabra (da igual la mayúscula). Otro id no arma un `Path.Combine`: el arranque falla. El host y el API usan el mismo `BrandSelection` y el mismo `BrandRoots`. Un `brands/` suelto más arriba en el disco no gana: el padre tiene que ser el repo o la instalación.

**Cómo lo compruebo.** `BrandStoreTests`: el default es companion, `Fanger` carga fanger, y `otro`, `fanger/..` y `../companion` lanzan antes de salir de la carpeta.

## Suite

```bash
dotnet test tests/CompanionExplorer.Core.Tests/CompanionExplorer.Core.Tests.csproj -c Release
cd frontend && npm run lint
```

En esta pasada la suite .NET quedó en verde (90 pruebas) y `tsc --noEmit` también. El Host no lo compilé acá: el proyecto es `net9.0-windows` y esta máquina es Linux.
