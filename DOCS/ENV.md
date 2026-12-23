# Variables de entorno (ProyectoCafe)

## Topología de despliegue

```mermaid
flowchart LR
    B[Navegador público] -->|HTTPS 443| W[pc-web<br/>Next.js :3000]
    W -->|Server Components/BFF<br/>HTTPS 443| A[pc-api<br/>.NET :8080]
    B2[Administrador] -->|HTTPS 443| P[pc-portal<br/>Next.js :3000]
    B2 -.->|mismo origen /api/backend<br/>cookies host-only| P
    P -->|BFF same-origin<br/>HTTPS 443| A
    A -->|TDS 1433| S[(Azure SQL<br/>coffee.dev<br/>free + auto-pause)]
    A -->|identidad administrada<br/>Storage Blob Data Contributor<br/>solo web-media| ST[(storagecoffedev<br/>StorageV2 / LRS / Hot<br/>solo web-media)]
    B -.->|HTTPS lectura anónima<br/>web-media (sin listado)| ST
    A -->|logs| LA[Log Analytics<br/>tope 0.1 GB/día]
    DH[Docker Hub público<br/>frank12th/pc-api<br/>frank12th/pc-portal<br/>frank12th/pc-web] -->|pull| P
    DH -->|pull| A
    DH -->|pull| W
```

| Contenedor | Imagen actual | Puerto interno | Compose local | Ingress ACA | Probes |
| --- | --- | --- | --- | --- | --- |
| `pc-api` | Docker Hub `frank12th/pc-api:<tag>` (`e5acf6c`) | `8080` | `localhost:5000` → `8080` | Externo `443` → `8080` | TCP `8080` (revisión actual); HTTP `GET /health` y `GET /health/ready` disponibles |
| `pc-portal` | Docker Hub `frank12th/pc-portal:<tag>` (`e5acf6c`) | `3000` | `localhost:3010` → `3000` | Externo `443` → `3000` | TCP `3000` |
| `pc-web` | Docker Hub `frank12th/pc-web:<tag>` (tag inmutable = commit; se publica desde Fase 1) | `3000` | `localhost:3020` → `3000` | Externo `443` → `3000` | Startup TCP `3000`; liveness/readiness HTTP `GET /api/health` en `3000` |
| Azure SQL | `databasesqlcoffee` / `coffee.dev` | `1433` | No aplica | No expuesto | Auto-pausa a verificar en el entorno (mín. documentado 15 min; la API lo valida en `/health/ready`) |

En el entorno productivo actual no hay ACR ni Key Vault. Las imágenes se
descargan de Docker Hub público, los secretos son secretos propios de Container
Apps y `storagecoffedev` se recreó en la Fase 2 como única excepción
autorizada de costo (`StorageV2` / `Standard_LRS` / `Hot`, solo contenedor
`web-media`, sin claves compartidas ni connection string; escritura exclusiva
de `pc-api` mediante identidad administrada de sistema con rol `Storage Blob
Data Contributor` acotado al contenedor). El procedimiento de despliegue y el
inventario de recursos están en
[`DESPLIEGUE-AZURE.md`](DESPLIEGUE-AZURE.md#despliegue-actual-con-docker-hub-entorno-0).

En Azure Container Apps las tres apps usan ingress externo. **Decisión CORR-02
(Vía A):** el navegador del Portal ya **no** llama directamente a `pc-api`;
consume el BFF same-origin de Next (`/api/backend/...`), que reenvía la petición
al backend con `Cookie`/`X-CSRF` y reescribe `Set-Cookie` sin `Domain`. Así
`pc_at`/`pc_csrf` quedan **host-only del host de `pc-portal`** y `pc-web` no
comparte host ni dominio de cookie. La allowlist CORS de `pc-api` se conserva
solo con el origen exacto de `pc-portal` (defensa en profundidad; `pc-web` nunca
se agrega). El navegador público de `pc-web` solo habla con su propio origen y
el servidor/BFF de Next llama a `pc-api` (`PC_WEB_API_URL`) sin reenviar cookies
de administración. El contenedor de la API no publica puertos fuera del ingress
de la plataforma. La plantilla Bicep que crea esta topología está en
[`../infra/README.md`](../infra/README.md).

## API

- `Database:ConnectionString` — connection string a SQL Server/Azure SQL. **No se commitea con credenciales**: en QA/PROD se configura mediante la variable de entorno `Database__ConnectionString` (Azure SQL Database). En Development puede definirse localmente con `dotnet user-secrets` o la misma variable de entorno. `appsettings.json` y `appsettings.Development.json` dejan el valor vacío para no versionar secretos.

### Secretos y credenciales

La API **no** incluye una `SigningKey` ni usuarios con contraseña por defecto. Si falta
la clave de firma, la clave es provisional o hay usuarios configurados fuera de
Development, la aplicación **falla al arrancar** antes de aceptar tráfico.

- `Auth:Jwt:SigningKey` — obligatoria, mínimo 32 bytes (256 bits) para HS256. No debe
  commitearse. Configúrala con la variable de entorno `Auth__Jwt__SigningKey` o con un
  gestor de secretos (Azure Key Vault, AWS Secrets Manager, Docker secrets, etc.).

Generar una clave aleatoria (PowerShell 5.1 o 7):

```powershell
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 48
$rng.GetBytes($bytes); $rng.Dispose()
$key = [Convert]::ToBase64String($bytes)
$env:Auth__Jwt__SigningKey = $key
Remove-Variable rng, bytes, key
```

En local (Development) se recomienda `dotnet user-secrets`, que guarda el valor fuera
del repositorio:

```powershell
Set-Location -Path "c:\ProyectoCafe\server\api\ProyectoCafe.API"
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 48
$rng.GetBytes($bytes); $rng.Dispose()
$key = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Auth:Jwt:SigningKey" $key
Remove-Variable rng, bytes, key
```

La sección `Auth:Users` solo se admite en Development y almacena exclusivamente
`PasswordHash` (PBKDF2-HMAC-SHA256). Nunca uses la propiedad `Password`: el arranque
falla si detecta contraseñas en texto plano. Las contraseñas se hashean con
`PasswordHasher` y los hashes antiguos se rehashean automáticamente al iniciar sesión.

Usuarios de prueba incluidos en `appsettings.Development.json` (solo Development, con
contraseñas fuertes y hasheadas):

| Email | Contraseña de desarrollo | Rol |
| --- | --- | --- |
| `admin@local` | `Admin.Dev#2026!Cafe` | Admin |
| `user@local` | `User.Dev#2026!Cafe` | User |

En QA/PROD no se siembra ningún usuario. Crea el primer administrador por un canal
seguro (por ejemplo, registrando la cuenta y activándola directamente en la base de
datos) y no reutilices las credenciales de Development. Al arrancar fuera de Development
también se revisa la base de datos y se aborta el inicio si `admin@local` o `user@local`
conservan las contraseñas históricas `admin`/`user`.

### Variables en Azure Container Apps (entorno actual)

El entorno desplegado en `rg-proyectocafe-prod` (`pc-api` y `pc-portal`) define
estas variables directamente en cada Container App. Los secretos son secretos
propios de la Container App (no hay Key Vault desplegado) y las variables usan
`secretRef` sin valores versionados. El FQDN público actual del environment es
`orangemushroom-7496c01d.centralus.azurecontainerapps.io`; para otro entorno o
dominio personalizado sustituye los FQDN y el dominio de cookie.

`pc-api`:

| Variable | Valor actual / origen |
| --- | --- |
| `Database__ConnectionString` | `secretRef` a `db-connection-string` (Azure SQL `databasesqlcoffee` / `coffee.dev`). |
| `Auth__Jwt__SigningKey` | `secretRef` a `jwt-signing-key` (clave HS256 de 64 caracteres). |
| `Auth__Cookie__Secure` | `true` |
| `Auth__Cookie__SameSite` | `Lax` (`None` solo si Portal y API están en sitios distintos). |
| `Auth__Cookie__Domain` | **Ausente/vacío (cookies host-only).** La plantilla Bicep ya no define esta variable. En producción el valor compartido `orangemushroom-7496c01d.centralus.azurecontainerapps.io` se retiró en CORR-04 (23/12/2026) con `az containerapp update --remove-env-vars Auth__Cookie__Domain` tras desplegar el Portal con BFF; revisión `pc-api--0000009` Healthy con la imagen `<SHA>` del pipeline. |
| `Cors__AllowedOrigins__0` | `https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io` (origen exacto del Portal; **nunca** `pc-web`). |
| `Storage__BlobServiceUri` | `https://storagecoffedev.blob.core.windows.net` (endpoint de datos; se autentica con la identidad administrada de sistema de `pc-api`). |
| `Storage__AccountName` | `storagecoffedev` (alternativa a `BlobServiceUri` para construir el endpoint). |
| `Storage__ContainerName` | `web-media` (lectura pública anónima sin listado). |
| `Storage__PublicBaseUrl` | `https://storagecoffedev.blob.core.windows.net/web-media` (URL pública base de variantes). |

`ASPNETCORE_ENVIRONMENT=Production` y `ASPNETCORE_URLS=http://+:8080` vienen
horneados en la imagen Docker; `Logging__LogLevel__Default` no está definido en
la app y toma `Information` de `appsettings.json`.

`pc-portal`:

| Variable | Valor actual / origen |
| --- | --- |
| `PROYECTOCAFE_API_URL` | `https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io` (URL de `pc-api` como fallback del servidor/BFF; el cliente del navegador usa `/api/backend/...` same-origin). |
| `PROYECTOCAFE_API_URL_INTERNAL` | `https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io` (misma URL; la usan middleware, Server Components y el route handler BFF). |
| `PROYECTOCAFE_AUTH_COOKIE_NAME` | `pc_at` |
| `APP_NAME` | `ProyectoCafe` en el entorno actual; el valor por defecto de marca en el código es `Grieta`. Cambiarlo crea una revisión nueva. |
| `PORTAL_PUBLIC_ORIGIN` | Opcional/recomendada: `https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io`; actualmente no está definida y el código usa su fallback. |
| `PROYECTOCAFE_SESSION_TIMEOUT_MS` | Opcional. Timeout en milisegundos de la validación de sesión del Portal contra `/api/v1/auth/me`; por defecto `5000`. Útil en entornos locales con latencia alta hacia Azure SQL. |
| `NEXT_TELEMETRY_DISABLED` | `1` (viene en la imagen Docker; no hace falta definirla en la app). |

`pc-web` (patrón runtime-config: la misma imagen sirve en local, QA y
producción; no se usan `NEXT_PUBLIC_*` para valores por entorno):

| Variable | Valor actual / origen |
| --- | --- |
| `PC_WEB_API_URL` | `https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io` (URL de `pc-api` usada **solo** por el servidor: Server Components/ISR y route handlers BFF). El navegador nunca la recibe ni llama directamente a la API. |
| `PC_WEB_PUBLIC_ORIGIN` | `https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io` (origen público para URLs absolutas/Open Graph/SEO). |
| `APP_NAME` | `Grieta Café` (por defecto en `Web/src/lib/runtime-config.ts`). En Compose es `${PC_WEB_APP_NAME:-Grieta Café}`. |
| `NEXT_TELEMETRY_DISABLED` | `1` (viene en la imagen Docker; no hace falta definirla en la app). |

`pc-web` no tiene secretos propios ni usa `Cors__AllowedOrigins`. Su origen no
se agrega a `pc-api`: la allowlist global de CORS sigue siendo exclusiva de
`pc-portal`.

`Cors__AllowedOrigins__0`, `Auth__Cookie__SameSite` y las URLs del Portal deben
ser coherentes con los dominios de las apps. La plantilla Bicep **no** define
`Auth__Cookie__Domain`: las cookies `pc_at`/`pc_csrf` se emiten host-only (sin
atributo `Domain`) y el BFF del Portal además elimina cualquier `Domain` que
llegara en `Set-Cookie`. Si se aplica la plantilla sin `portalPublicFqdn`,
`apiPublicFqdn` y `webPublicFqdn`, las apps usan los FQDN por defecto. El ejemplo
`infra/main.parameters.example.json` incluye los FQDN del entorno actual y no
incluye `cookieDomain`.

### Secretos en Azure Container Apps (entorno actual)

No hay Key Vault en el entorno $0. `pc-api` lee sus secretos como secretos
propios de Container Apps mediante `secretRef`; los valores no están en el
repositorio ni se inyectan en texto plano por variables.

| Secreto de Container App | Variable de la API | Uso |
| --- | --- | --- |
| `db-connection-string` | `Database__ConnectionString` | Cadena de Azure SQL (`databasesqlcoffee` / `coffee.dev`). |
| `jwt-signing-key` | `Auth__Jwt__SigningKey` | Clave HS256 de al menos 32 bytes. |

No existe `storage-connection-string` ni secreto de Storage en `pc-api`:
`AllowSharedKeyAccess` está en `false`, no se usan claves de cuenta y el acceso
a `web-media` es exclusivamente por identidad administrada de sistema
(`Storage Blob Data Contributor` con alcance al contenedor). No crear Key Vault
ni secretos adicionales para Storage.

Para actualizar o rotar un secreto sin exponerlo en logs:

```powershell
# Genera la clave en memoria; no la imprimas.
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 48
$rng.GetBytes($bytes); $rng.Dispose()
$newKey = [Convert]::ToBase64String($bytes)

az containerapp secret set -n pc-api -g rg-proyectocafe-prod `
  --secrets "jwt-signing-key=$newKey"
az containerapp revision copy -n pc-api -g rg-proyectocafe-prod `
  --from-revision (az containerapp revision list -n pc-api -g rg-proyectocafe-prod --query "[?properties.active].name | [0]" -o tsv) `
  --revision-suffix "jwtrot$(Get-Date -Format yyyyMMddHHmmss)"
Remove-Variable newKey, bytes, rng
```

`az containerapp secret set` advierte que la app debe reiniciarse; crear una
revisión nueva (como arriba) aplica el secreto actualizado. Rotar la clave JWT
invalida las sesiones existentes. Verifica después `GET /health/ready` = `200` y
ejecuta el smoke test.

> La plantilla `infra/main.bicep` y el job `deploy` de
> `.github/workflows/ci.yml` ya están alineados con Docker Hub y secretos propios
> de Container App. Las secciones históricas de Key Vault/ACR en
> [`DESPLIEGUE-AZURE.md`](DESPLIEGUE-AZURE.md) se conservan solo como referencia
> de la topología anterior.

### CORS

La API es la **única autoridad CORS** del sistema. El Portal (Next.js) no debe emitir
cabeceras `Access-Control-*`; hacerlo duplicaría o contradiría la respuesta de la API y
la autenticación por cookies dejaría de funcionar.

`pc-web` tampoco emite cabeceras CORS: su navegador solo habla con su propio
origen y las interacciones de cliente pasan por route handlers BFF de Next que
reenvían la petición desde el servidor a `pc-api` sin reenviar cookies de
administración (`pc_at`/`pc_csrf`). Por eso `pc-web` **nunca** se agrega a
`Cors__AllowedOrigins` de `pc-api`; la allowlist global sigue contenida solo con
`pc-portal` y cualquier prueba debe confirmar que un origen `pc-web` no recibe
`Access-Control-Allow-Origin` en endpoints administrativos.

- La política usa una allowlist de orígenes exactos (`esquema://host:puerto`). No se
  admite `*`: `Access-Control-Allow-Origin: *` es incompatible con
  `Access-Control-Allow-Credentials: true`.
- La API falla al arrancar si no hay orígenes configurados, si alguno contiene `*`, o
  si no es una URL absoluta `http`/`https` sin ruta, query ni fragmento.
- La configuración se resuelve una sola vez al iniciar. Los orígenes se normalizan
  (minúsculas y sin barra final) y se eliminan duplicados.

Desarrollo local (`appsettings.Development.json`):

```json
"Cors": {
  "AllowedOrigins": ["http://localhost:3010"]
}
```

QA/PROD (variables de entorno, sin recompilar la imagen):

```powershell
# Formato estándar de .NET (recomendado para varios orígenes)
$env:Cors__AllowedOrigins__0 = "https://portal.example.com"
$env:Cors__AllowedOrigins__1 = "https://admin.example.com"

# Alternativa: lista separada por comas o punto y coma
$env:CORS_ALLOWED_ORIGINS = "https://portal.example.com,https://admin.example.com"
```

> **Arquitectura actual (Vía A de CORR-02):** el Portal consume la API a través
> de su BFF same-origin `/api/backend/...`; por eso las cookies deben ser
> **host-only** (`Auth__Cookie__Domain` ausente o vacío). No configures un
> dominio padre común como `orangemushroom-7496c01d.centralus.azurecontainerapps.io`:
> abarcaría `pc-web` y volvería a exponer `pc_at`/`pc_csrf` al dominio público.
> Consulta la sección «Cookies de sesión y SameSite».

### Cookies de sesión y SameSite

La API emite `pc_at` (JWT, `HttpOnly`) y `pc_csrf` (legible por JS) con la misma
política de sitio y seguridad:

- `Auth:Cookie:SameSite` — `Lax` (por defecto), `Strict` o `None`. Un valor distinto
  hace fallar el arranque.
- `Auth:Cookie:Secure` — booleano opcional. Si no se define, es `true` fuera de
  Development y `false` en Development. En QA/PROD debe permanecer `true`.
- `Auth:Cookie:Domain` - opcional en la API, pero **debe omitirse/vaciarse en la
  arquitectura actual**: con el BFF same-origin del Portal las cookies quedan
  host-only del host del Portal (`Set-Cookie` sin `Domain`). Un dominio padre común
  compartido con `pc-web` está prohibido porque filtra la sesión al dominio público.
  El atributo `Domain` solo tendría sentido en un despliegue heredado sin BFF y con
  un dominio común que no incluya `pc-web`.
- `SameSite=None` exige `Secure=true` (explícito o por el valor por defecto del
  entorno); si no, la API falla al arrancar porque los navegadores rechazan esa
  combinación.
- Si algún despliegue heredado necesitara `Auth:Cookie:Domain`, debe ser un sufijo
  del host de la API y un dominio común que **no** abarque `pc-web`. No uses un
  sufijo público (por ejemplo, `com`) ni un dominio del que la API no sea
  subdominio. En la arquitectura actual con BFF el valor correcto es vacío/ausente.

Decisión según el dominio del Portal y de la API:

| Escenario | `SameSite` | `Secure` | `Domain` | Notas |
| --- | --- | --- | --- | --- |
| **Arquitectura actual: Portal con BFF same-origin `/api/backend` + cookies host-only** | `Lax` | `true` (QA/PROD) | **vacío/ausente** | **Recomendado y aplicado.** El navegador solo habla con el host del Portal; el BFF reenvía `Cookie`/`X-CSRF` a la API y elimina `Domain` de `Set-Cookie`. `pc_at`/`pc_csrf` no alcanzan `pc-web`. |
| Mismos hosts, sin subdominios separados (desarrollo con `localhost` / Docker Compose) | `Lax` | `false` en Development | vacío | Cookie host-only; funciona igual con el BFF del Portal. |
| Subdominios de administración sin BFF (heredado; **no usar si `pc-web` comparte el dominio padre**) | `Lax` | `true` (QA/PROD) | dominio común | Solo si el dominio público está en un dominio registrable distinto aprobado. En la topología actual está prohibido. |
| Aislamiento máximo sin enlaces externos que deban conservar la sesión | `Strict` | `true` (QA/PROD) | vacío/ausente | La cookie no se envía en navegaciones provenientes de otros sitios. |

```powershell
# Arquitectura actual (Vía A): cookies host-only + BFF same-origin en el Portal
$env:Auth__Cookie__SameSite = "Lax"
$env:Auth__Cookie__Secure = "true"
# No definas Auth__Cookie__Domain: el BFF elimina cualquier Domain y las cookies
# deben quedar limitadas al host de pc-portal.
```

### Forwarded headers (ingress/proxy)

La API procesa `X-Forwarded-For` y `X-Forwarded-Proto` antes de autenticación y CORS
(`UseForwardedHeaders`). Así `RemoteIpAddress` y `Request.Scheme` reflejan al cliente
y no al proxy. La configuración usa `ForwardLimit = 1`: solo se acepta el valor
**más a la derecha** de `X-Forwarded-For`.

- Azure Container Apps garantiza únicamente el valor derecho de `X-Forwarded-For`;
  los valores que añada el cliente a la izquierda no son confiables y se ignoran.
- Como el ingress de ACA no es loopback, la API confía en el proxy de la plataforma
  (`KnownProxies`/`KnownIPNetworks` vacíos). **Riesgo de spoofing:** si el contenedor
  es accesible directamente sin pasar por el ingress, un cliente podría falsificar
  esas cabeceras e influir en la IP usada por el rate limiting y en el esquema
  percibido. En la topología actual `pc-api` sí usa ingress externo porque el
  navegador llama directamente a la API; la protección consiste en no publicar el
  contenedor por ningún otro canal y en no desactivar el ingress esperando que el
  Portal haga de proxy (no lo hace). Si en el futuro publicas la API bajo el mismo
  origen del Portal, cambia a ingress interno con proxy inverso y actualiza a la vez
  CORS, cookies y `PROYECTOCAFE_API_URL`/`PROYECTOCAFE_API_URL_INTERNAL`.
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` es una alternativa soportada. Si está
  activo, la API no registra su middleware por segunda vez (evita aplicar el límite
  dos veces). No combines ambas opciones con proxies que no sanitizen las cabeceras.

### Health checks y probes de Azure Container Apps

- `GET /health` — **liveness**. Anónimo, no consulta la base de datos. Responde
  `200 {"status":"ok"}`.
- `GET /health/ready` — **readiness**. Anónimo, comprueba que la API puede abrir
  conexión con SQL Server. Responde `200 {"status":"Healthy"}` o
  `503 {"status":"Unhealthy"}`. No incluye descripciones, excepciones ni cadenas de
  conexión.

Probes recomendados en Azure Container Apps:

| App | Target port | Startup / Liveness | Readiness |
| --- | --- | --- | --- |
| `pc-api` | `8080` | HTTP `GET /health` en `8080` | HTTP `GET /health/ready` en `8080` |
| `pc-portal` | `3000` | TCP en `3000` | TCP en `3000` |
| `pc-web` | `3000` | HTTP `GET /api/health` en `3000` (startup TCP `3000`) | HTTP `GET /api/health` en `3000` |

La API usa `ASPNETCORE_URLS=http://+:8080`. El Portal y `pc-web` escuchan en
`3000`. `pc-web` expone `GET /api/health` propio (`200 {"status":"ok"}`,
dinámico, `no-store`) que no depende de `pc-api`. La plantilla
[`infra/main.bicep`](../infra/main.bicep) declara los tres probes
(`Startup`, `Liveness` y `Readiness`) con esos puertos. Mantén la readiness de la
API separada de la liveness para que un fallo temporal de SQL no reinicie el
contenedor.

> **Entorno actual:** las revisiones desplegadas de `pc-api` y `pc-portal`
> conservan probes **TCP** (`8080` y `3000`, respectivamente) con umbrales de
> startup/liveness/readiness. Los endpoints HTTP `GET /health` y
> `GET /health/ready` siguen disponibles y son la opción recomendada para
> readiness de la API si se migran los probes.

### Resiliencia SQL

`UseSqlServer` usa `EnableRetryOnFailure()`: EF Core reintenta automáticamente los
errores transitorios (cortes de red, timeouts, bloqueos) con espera exponencial. Las
transacciones explícitas se ejecutan dentro de `CreateExecutionStrategy()` para ser
compatibles con los reintentos. Un error no transitorio (por ejemplo, una validación
de negocio o una restricción única) no se reintenta.

- En el entorno actual la base es `databasesqlcoffee` / `coffee.dev` con **oferta
  gratuita** (`useFreeLimit=true`, `freeLimitExhaustionBehavior=AutoPause`) y
  auto-pausa a los 60 s. La primera conexión tras inactividad puede tardar en
  reanudar la base; con `minReplicas=0` en las Container Apps también hay cold
  start. Para el smoke test, precalienta `/health/ready` con timeout amplio o pasa
  `-TimeoutSec` mayor (p. ej. `120`).

- En desarrollo, la conexión se resuelve desde `Database__ConnectionString`
  (LocalDB o Azure SQL) o `dotnet user-secrets`; las pruebas siguen usando LocalDB
  y no dependen de Azure. `appsettings.json` y `appsettings.Development.json` no
  versionan la cadena.
- El esquema vigente se aplica con `tools/sqlserver-migrate-current.sql` mediante
  `scripts/db-migrate.ps1`. El script se genera con EF Core, es idempotente y
  sustituye al histórico `tools/sqlserver-create-current.sql`, que se conserva
  solo como referencia y no debe usarse para preparar una base.

#### Cadena de conexión de Azure SQL

Usa cifrado y validación de certificado en Azure SQL. No escribas la cadena en el
repositorio ni en la línea de comandos:

```text
Server=tcp:<servidor>.database.windows.net,1433;Database=<base>;
User ID=<usuario>;Password=<password>;Encrypt=True;TrustServerCertificate=False;
```

Con Microsoft Entra ID usa `Authentication=Active Directory Default` (o el método
que corresponda) en lugar de `User ID`/`Password`, y crea el usuario contenido en
SQL con los permisos DDL necesarios. Para desarrollo local con LocalDB:

```text
Server=(localdb)\MSSQLLocalDB;Database=ProyectoCafe.Dev;Trusted_Connection=True;TrustServerCertificate=True
```

### Migrar el esquema antes de desplegar

En `Production` la API **no** aplica migraciones (`MigrateAsync` solo se ejecuta
en Development). El esquema debe estar al día antes de desplegar una nueva
versión de `pc-api`.

> **Release de trazabilidad (fases 1–5):** aplica el script en una ventana de
> mantenimiento, con la API y el Portal sin tráfico y con un backup verificado.
> La migración retira columnas y endpoints de la versión anterior; el rollback
> seguro es restaurar el backup y desplegar las imágenes previas. No hay
> variables de entorno nuevas ni feature flag de bloqueo de lotes históricos en
> esta release. Procedimiento completo:
> [`PLAN-DESPLIEGUE-TRAZABILIDAD.md`](PLAN-DESPLIEGUE-TRAZABILIDAD.md).

En el entorno actual, `coffee.dev` tiene aplicadas las migraciones hasta
`20261202041126_AddVentasVendedoresComisionesYSnapshotCosto`, alineadas con el
commit `e5acf6c` y la imagen desplegada `frank12th/pc-api:e5acf6c`. La Fase 2
agrega la migración `20261222202607_AddWebSchema` (esquema `Web`) a
`tools/sqlserver-migrate-current.sql`; debe aplicarse con el procedimiento
idempotente antes de desplegar la imagen nueva de `pc-api` (por ejemplo en la
Fase 7 o en el job `deploy`). El script fue verificado localmente aplicándolo
dos veces seguidas sobre una base vacía: crea 8 tablas `Web` y no duplica
historial. Si despliegas una imagen nueva con cambios de esquema, aplica
primero este procedimiento.

En el entorno actual el job `deploy` de `.github/workflows/ci.yml` lee la cadena
desde el secreto propio `db-connection-string` de la Container App `pc-api`
(enmascarada en logs, sin Key Vault) y aplica automáticamente el script
idempotente con `azure/sql-action` antes de actualizar la API. El procedimiento
manual siguiente se mantiene para la primera puesta en marcha, entornos locales o
despliegues fuera del workflow. Configuración completa:
[`DESPLIEGUE-AZURE.md`](DESPLIEGUE-AZURE.md).

1. Genera el script oficial si cambió alguna migración (ya está versionado en
   `tools/sqlserver-migrate-current.sql`):

   ```powershell
   Set-Location -Path "c:\ProyectoCafe\server\api"
   dotnet ef migrations script --idempotent `
     --project ProyectoCafe.Infrastructure `
     --startup-project ProyectoCafe.API `
     --output ..\..\tools\sqlserver-migrate-current.sql
   ```

2. Define la cadena en la variable de entorno de la sesión. No la escribas en
   archivos versionados ni la pases como argumento de línea de comandos:

   ```powershell
   $env:Database__ConnectionString = "<cadena de Azure SQL>"
   ```

3. Aplica el script contra la base existente:

   ```powershell
   pwsh -File .\scripts\db-migrate.ps1
   ```

   El script crea/actualiza las tablas y los índices, y registra cada migración
   en `dbo.__EFMigrationsHistory`. Es idempotente: ejecutarlo dos veces no
   duplica objetos ni historial. En desarrollo, para una base LocalDB que aún
   no existe, añade `-CreateDatabaseIfMissing`.

4. Verifica el resultado y solo entonces despliega la nueva revisión de
   `pc-api`. Si el script falla, el despliegue debe detenerse.

Códigos de salida de `db-migrate.ps1`: `0` correcto, `2` cadena ausente o
inválida, `3` script no encontrado, `4` proveedor SQL no disponible, `5` error
SQL y `6` error inesperado. La cadena no se imprime en ningún caso.

> `db-migrate.ps1` usa autenticación SQL o integrada de Windows. Si tu cadena
> usa Microsoft Entra ID, aplica el mismo script con
> `sqlcmd -S <servidor> -d <base> --authentication-method <método> -b -i tools/sqlserver-migrate-current.sql`.

### Bootstrap de seguridad y réplicas

Al arrancar, la API asegura los roles base (`Admin`, `User`) y los permisos del
rol `Admin`. Esas siembras son idempotentes y toleran concurrencia: si otra
instancia inserta el mismo rol o permiso entre la lectura y la escritura, se
captura el error de índice único de SQL Server (`2601`/`2627`), se descarta el
estado local y se vuelve a leer (hasta tres intentos).

Como precaución adicional durante el primer despliegue o una actualización de
esquema, configura `pc-api` con `maxReplicas=1` en Azure Container Apps. Varias
réplicas no corrompen el bootstrap, pero el rate limiting de login es en memoria
y está pensado por instancia; hasta migrarlo a un almacén distribuido, una sola
réplica mantiene el comportamiento esperado. Puedes aumentarlas después de
validar el arranque. En el entorno actual `pc-api` usa `minReplicas=0` y
`maxReplicas=2`.

### Rate limiting de login

La API protege `POST /api/v1/auth/login` con ventanas deslizantes de intentos fallidos por IP y por email, además del bloqueo persistente existente (5 intentos fallidos → cuenta bloqueada 15 minutos). Los valores por defecto están en `appsettings.json`:

- `Auth:RateLimit:Enabled` — activa/desactiva el rate limiting en memoria (`true` por defecto).
- `Auth:RateLimit:IpMaxFailedAttempts` — intentos fallidos permitidos por IP (20).
- `Auth:RateLimit:IpWindowMinutes` — ventana de la IP en minutos (5).
- `Auth:RateLimit:UserMaxFailedAttempts` — intentos fallidos permitidos por email (10).
- `Auth:RateLimit:UserWindowMinutes` — ventana del email en minutos (15).
- `Auth:RateLimit:MaxTrackedKeys` — tope de claves en memoria para evitar crecimiento por emails aleatorios (10000).

Al superarse un límite se responde `429` con un mensaje genérico y cabecera `Retry-After`. Los intentos fallidos, bloqueos y rechazos por rate limit se registran con nivel `Warning` incluyendo IP y email enmascarado; nunca se registra la contraseña.

> El almacén es en memoria y por instancia. Si la API se despliega con varias réplicas, se debe sustituir `ILoginRateLimiter` por una implementación distribuida (por ejemplo Redis). Detrás de un proxy inverso, configura forwarded headers para que `RemoteIpAddress` refleje la IP real del cliente.

## Portal

- `NEXT_PUBLIC_PROYECTOCAFE_API_URL` - base URL del backend (ej: `http://localhost:5000`). Se usa en el cliente y como valor por defecto del servidor.
- `PROYECTOCAFE_API_URL` - **URL del backend para el servidor/BFF** (fallback de `PROYECTOCAFE_API_URL_INTERNAL`). Se inyecta en `window.__RUNTIME_ENV__` por compatibilidad, pero el cliente ya no la usa para llamar a la API: todas las peticiones del navegador pasan por `/api/backend/...` same-origin. En Docker/QA/PROD permite cambiar el destino sin recompilar la imagen.
- `PROYECTOCAFE_API_URL_INTERNAL` - **solo servidor**. URL que usan el middleware, los Server Components y el Route Handler BFF (`/api/backend/[...path]`) para validar la sesión y reenviar las peticiones a `pc-api`. Si no se define, se usa `PROYECTOCAFE_API_URL`. No se inyecta en `window.__RUNTIME_ENV__`.
- `PROYECTOCAFE_AUTH_COOKIE_NAME` - nombre de la cookie HttpOnly de sesión emitida por la API (`pc_at` por defecto).
- `APP_NAME` - **nombre visible de la marca** en UI, pestaña y metadatos. Por defecto y en QA/PROD: `Grieta`. No cambia el issuer/audience JWT, las cookies (`pc_at`, `pc_csrf`), las rutas de API ni los nombres de contenedores.
- `NEXT_PUBLIC_APP_NAME` - nombre a mostrar horneado en el build. Se usa como fallback de `APP_NAME` (build y local). En local: `Grieta`.
- `PORTAL_PUBLIC_ORIGIN` - origen público del Portal (por ejemplo `https://<portalFqdn>`). Se lee en runtime para construir las URLs absolutas de Open Graph y el manifest. En local: `http://localhost:3010`.

> **QA/PROD:** `APP_NAME` se inyecta en runtime, así que basta con definir
> `APP_NAME=Grieta` en `pc-portal` (Bicep, `az containerapp update` o Compose) y
> reiniciar la revisión; no hace falta reconstruir la imagen. La misma release
> debe llevar `APP_NAME=Grieta` para que la pestaña, el login, el sidebar, el
> footer y Open Graph coincidan. Verifica con `GET /login` que el HTML contiene
> `<title>Grieta — Gestión cafetalera</title>`.

### URL dual en Docker Compose

En una red de Compose, el navegador y el servidor del Portal no resuelven los
mismos nombres. Configura las dos variables con el mismo contenedor:

```yaml
environment:
  PROYECTOCAFE_API_URL: http://localhost:5000          # navegador
  PROYECTOCAFE_API_URL_INTERNAL: http://api:8080       # servidor del Portal
```

- El cliente del navegador solo llama a `/api/backend/...` en su propio origen
  (`http://localhost:3010` en local), sin CORS cross-origin. El route handler BFF
  del Portal usa las URLs del servidor para reenviar a la API.
- El servidor del Portal usa `http://api:8080`, el nombre del servicio en la red
  interna. Nunca publiques esta URL al cliente.
- Si faltan ambas, el servidor cae a `NEXT_PUBLIC_PROYECTOCAFE_API_URL` y, por
  último, a `http://localhost:5000`.

El archivo `compose.yaml` de la raíz ya aplica este reparto. Ver
[`DOCS/ARRANQUE-LOCAL.md`](ARRANQUE-LOCAL.md#5-levantar-api-y-portal-juntos-con-docker-compose-azure-sql).

### Sesión por cookie HttpOnly

- `POST /api/v1/auth/login` responde únicamente la información del usuario (`user`: email, nombre, roles y permisos) y entrega el JWT en la cookie `pc_at` con `HttpOnly`, `Secure` fuera de Development (configurable con `Auth:Cookie:Secure`) y `SameSite=Lax` por defecto (configurable con `Auth:Cookie:SameSite`).
- El token CSRF se entrega en la cookie legible `pc_csrf`; el Portal lo reenvía en la cabecera `X-CSRF` en cada petición no idempotente.
- `POST /api/v1/auth/refresh` renueva el JWT y rota el token CSRF. Requiere sesión válida y `X-CSRF`.
- `POST /api/v1/auth/logout` elimina ambas cookies, incluso si la sesión ya caducó.
- El navegador envía la cookie automáticamente a su propio host (`credentials: 'include'` sobre `/api/backend/...` same-origin). El BFF reenvía `Cookie` y `X-CSRF` a la API y elimina `Domain` de `Set-Cookie`, por lo que `pc_at`/`pc_csrf` quedan host-only del host del Portal. El JWT nunca se incluye en el body ni se guarda en `localStorage` o `sessionStorage`.
- El middleware del Portal (`src/middleware.ts`) lee `pc_at` del host del Portal (cookie host-only) y la valida contra la API; excluye `/api/backend/*` del guard de páginas para que login/registro lleguen al BFF y sea la API quien valide cada operación.

### Protección de rutas en el servidor

El Portal incluye `src/middleware.ts` (runtime Node.js de Next.js 15) que valida la cookie de sesión contra `GET /api/v1/auth/me` antes de renderizar cualquier página protegida:

- `login` y `register` son públicos; el resto requiere sesión válida (deny-by-default).
- `/administracion/usuarios` y `/administracion/roles` requieren además `Administracion.Usuarios:Ver` y `Administracion.Roles:Ver` respectivamente.
- Sin sesión en una página: redirección a `/login?returnUrl=<ruta original>`.
- Con sesión pero sin permiso: redirección a `/acceso-denegado`.
- Las peticiones a `/api/*` del Portal responden `401`/`403` en JSON (nunca redirigen al login).
- Si la API no responde o devuelve un error, la sesión se considera inválida (fail closed) y se limpia la cookie.

El guard del cliente (`AppShell`/`SessionGuard`) se mantiene como capa adicional. La API sigue siendo la autoridad final: revalida sesión, permisos, CSRF y estado del usuario en cada operación.

## Web pública (`pc-web`)

Aplicación Next.js 15 independiente en `Web/` (App Router, Tailwind, sin MUI y
sin dependencias de `Portal/`), desplegada como Container App `pc-web` en
`cae-proyectocafe-prod` con imagen pública
`frank12th/pc-web:<tag>` (Docker Hub, sin ACR) y `minReplicas=0`,
`maxReplicas=1`, `0.5 CPU / 1 Gi`, ingress externo `443 → 3000`.

Variables de runtime:

- `PC_WEB_API_URL` — URL base de `pc-api` leída solo en el servidor (Server
  Components/ISR y route handlers BFF). En Compose local: `http://api:8080`; en
  Azure: `https://pc-api.<defaultDomain>`. El navegador nunca la usa.
- `PC_WEB_PUBLIC_ORIGIN` — origen público de `pc-web` para URLs absolutas, Open
  Graph y metadatos (en local `http://localhost:3020`; en Azure
  `https://pc-web.<defaultDomain>`). Sin barra final.
- `APP_NAME` — nombre visible de la marca; por defecto `Grieta Café`. Se inyecta
  en `window.__RUNTIME_ENV__` desde `Web/src/app/layout.tsx` y se lee con
  `Web/src/lib/runtime-config.ts`; no se usan `NEXT_PUBLIC_*` para valores que
  cambian por entorno.
- `NEXT_TELEMETRY_DISABLED=1` viene en la imagen Docker.

Archivo local de ejemplo: `Web/.env.example`. En Docker Compose (`compose.yaml`)
el servicio `web` construye `./Web`, publica `3020:3000`, usa
`PC_WEB_API_URL=http://api:8080`, `PC_WEB_PUBLIC_ORIGIN=http://localhost:3020` y
`APP_NAME=Grieta Café`, y su healthcheck consulta
`http://127.0.0.1:3000/api/health`.

**BFF/CORS y aislamiento de sesión admin:**

- `pc-web` no emite CORS. El navegador público solo llama a su propio origen;
  las lecturas van por Server Components/ISR y las interacciones de cliente
  (`POST /orders`, consulta de pedido) por route handlers BFF de Next.
- `pc-web` nunca se agrega a `Cors__AllowedOrigins` de `pc-api` (la allowlist
  sigue solo con `pc-portal`) y no comparte cookies `pc_at`/`pc_csrf`. El BFF no
  reenvía la cabecera `Cookie` del navegador ni cookies de administración.
- CORR-02 (Vía A) añadió el BFF same-origin equivalente en `pc-portal`
  (`/api/backend/[...path]`) y cookies host-only, de modo que las cookies admin
  tampoco son válidas para el host `pc-web`.
- En un futuro dominio personalizado, el dominio público debe quedar aislado del
  dominio registrable del Portal/API de administración.

**Política de costos §3.3:** `minReplicas=0` obligatorio, `maxReplicas=1` en el
MVP, sin plan dedicado/workload profiles. La concesión gratuita de Container
Apps es compartida por suscripción; Log Analytics mantiene cuota `0.1 GB/día` y
retención 30 días; la única excepción de costo es `storagecoffedev` (creada en
Fase 2, límites en `DOCS/PLAN-PC-WEB.md` §3.3). Presupuesto mensual y estado de
alertas: [`DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`](WEB/ALERTAS-COSTOS-PENDIENTES.md).
Verificación/rollback y comandos de despliegue:
[`DESPLIEGUE-AZURE.md`](DESPLIEGUE-AZURE.md#web-pública-pc-web).

### Backend Web (`pc-api`)

La capa Web vive en el esquema `Web` y no escribe en las tablas operativas
(`Inventario`, `Ventas`, `Compras`, `Costos`) en el MVP.

- **Endpoints públicos anónimos** (fuera del catálogo de permisos, con rate
  limiting y sin CORS adicional): `GET /api/public/v1/site`,
  `GET /api/public/v1/products`, `GET /api/public/v1/products/{slug}`,
  `GET /api/public/v1/stories`, `GET /api/public/v1/stories/{slug}`,
  `POST /api/public/v1/orders` (cabecera `Idempotency-Key`, honeypot, límite de
  body 64 KB) y `GET /api/public/v1/orders/{code}` (cabecera `X-Order-Token`,
  `Cache-Control: no-store` y `Referrer-Policy: no-referrer`).
- **Endpoints administrativos** con cookie `pc_at`, CSRF y permisos
  `Web.Productos`, `Web.Historias`, `Web.Pedidos`, `Web.Medios` y
  `Web.Ajustes`: `/api/v1/web/products`, `/api/v1/web/stories`,
  `/api/v1/web/media/upload`, `/api/v1/web/orders` (estado, pago, nota interna,
  convertir en venta con `VentaId`) y `/api/v1/web/settings`.
- **Caché y rate limiting:** Output Caching nativo en memoria por réplica
  (política `PublicContent`, 90 s, variación por query, tags `products`,
  `stories`, `site`; invalidación por tag al publicar/editar/archivar). Sin
  Redis ni caché distribuida. Rate limiting nativo tras `UseForwardedHeaders`:
  `public-orders` (5/min y 20/hora por IP), `public-read` (120/min por IP) y
  `public-order-query` (10/min y 60/hora por IP). Configuración en
  `appsettings.json` (`Web:RateLimit`) y `Web:Orders:TokenLifetimeHours=720`
  para la expiración del token de consulta (se guarda solo su hash SHA-256).
- **Seguridad de pedidos:** recálculo de precios/totales en servidor, stock
  público reservado/descontado en transacción con bloqueo `UPDLOCK`/`ROWLOCK`
  y liberado una sola vez al cancelar, `Idempotency-Key` único con replay sin
  reentrega del token, honeypot, límite de body y logs sin PII ni token. El
  código público es aleatorio no secuencial.
- **Almacenamiento de medios:** `MediaService` valida MIME real, tamaño ≤ 8 MB
  y dimensiones/píxeles máximos (protección contra decompression bombs),
  elimina EXIF/XMP/IPTC, recodifica variantes 480/960/1600/2400 en WebP/AVIF
  (máximo 8 variantes) + JPEG OG 1200×630 y blurhash, no guarda originales y
  borra blobs/registros al reemplazar, despublicar o eliminar. Convención:
  `products/{slug}/{hash}-{ancho}.{ext}`, `stories/{slug}/{hash}-{ancho}.{ext}`,
  `og/{slug}.jpg`. `Cache-Control: public, max-age=31536000, immutable`.
- **Licencia de procesamiento de imágenes:** ImageSharp 3.2+/4.x exige una
  clave de licencia Six Labors en tiempo de compilación y no hay clave
  aprobada para el proyecto. Se usa la alternativa permisiva **Magick.NET
  Q8 AnyCPU 15.1.2 (Apache-2.0)**, compatible con el flujo descrito; si el
  negocio decide licenciar ImageSharp, se puede sustituir la implementación de
  `IImageProcessor` sin cambiar endpoints ni datos.
- **Storage:** `storagecoffedev` se administra con
  `scripts/setup-storage-web.ps1` (idempotente): `StorageV2`/`Standard_LRS`/
  `Hot`, `AllowSharedKeyAccess=false`, `allowBlobPublicAccess=true` solo para
  `web-media` (`publicAccess=Blob`, sin listado), sin versionado/snapshots/soft
  delete, lifecycle para `tmp/` (1 día), `orphans/` y `obsolete/` (7 días), e
  identidad `SystemAssigned` de `pc-api` con `Storage Blob Data Contributor`
  acotado al contenedor. Requiere `Microsoft.Authorization/roleAssignments/write`
  (Owner o User Access Administrator) para el rol. `infra/main.bicep` declara la
  identidad de `pc-api` y las variables `Storage__*`; la cuenta y el rol se
  crean con el script. No habilitar Defender for Storage, diagnostic settings,
  static website, CDN/Front Door, private endpoints, alertas de Azure Monitor
  sin aprobación, ni claves/connection strings.
- **Seed y pruebas:** `scripts/seed-web-demo.sql` inserta contenido de
  demostración idempotente (ajustes, producto con variante e historia). La
  migración `AddWebSchema` y el script SQL idempotente se validaron dos veces
  sobre base vacía; las pruebas cubren reglas, idempotencia, stock/sobreventa,
  tokens, caché, rate limiting, CORS, permisos, medios y ausencia de PII en logs.
