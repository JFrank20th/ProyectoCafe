# Windows env vars (ProyectoCafe)

Recomendado: configurar secrets como variables de entorno de usuario/máquina en lugar de commitear valores.

Ejemplos (PowerShell):

- `setx Database__ConnectionString 'Server=tcp:databasesqlcoffee.database.windows.net,1433;Initial Catalog=coffee.dev;Persist Security Info=False;User ID=coffeeadmin;Password=<tu-password>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'`
- `setx Auth__Jwt__SigningKey "<clave aleatoria de al menos 32 bytes>"`
- `setx NEXT_PUBLIC_PROYECTOCAFE_API_URL "http://localhost:5000"`

Generar una clave de firma aleatoria (compatible con Windows PowerShell 5.1 y PowerShell 7):

```powershell
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 48
$rng.GetBytes($bytes)
$rng.Dispose()
$key = [Convert]::ToBase64String($bytes)
setx Auth__Jwt__SigningKey $key
Remove-Variable rng, bytes, key
```

En desarrollo también puedes usar `dotnet user-secrets` (no requiere reiniciar la sesión).
Genera la clave primero en una variable temporal compatible con PowerShell 5.1:

```powershell
Set-Location -Path "c:\ProyectoCafe\server\api\ProyectoCafe.API"
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 48
$rng.GetBytes($bytes)
$rng.Dispose()
$key = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Auth:Jwt:SigningKey" $key
Remove-Variable rng, bytes, key
```

La API no arranca si `Auth:Jwt:SigningKey` falta, es un valor provisional o si
`Auth:Users` está configurado fuera de Development.
