# Aerolínea VIP — AerolineaVIP_Core

Sistema web monolítico (ASP.NET Core 9 MVC, Razor, Bootstrap, jQuery) para la compra, reserva y administración de pasajes de una aerolínea VIP. Segundo Parcial · Grupo 5.

- **SQL Server** (`Core_AerolineaVipIdentity`): solo identidad (ASP.NET Core Identity: usuarios y roles).
- **MongoDB** (`AerolineaVIP_MongoBD`): todos los datos operacionales (11 colecciones).
- Todo el acceso a datos es **async/await**. La lógica va en `Services/`, no en los controladores.

## Requisitos
.NET 9 SDK, SQL Server (instancia local), MongoDB 6+ y `mongosh`.

## Puesta en marcha (clon limpio)
1. **Identidad (opcional):** la app crea la BD y aplica las migraciones sola al arrancar. Si prefieres hacerlo a mano:
   `sqlcmd -S . -E -C -I -i database\Core_AerolineaVipIdentity.sql`
2. **MongoDB:** `mongosh --file database\Init_MongoDB_AerolineaVIP.js` (idempotente: se puede repetir sin perder datos).
3. **Secretos** (desde la carpeta `AerolineaVIP_Core\AerolineaVIP_Core`). `appsettings.json` solo trae valores de ejemplo, nunca contraseñas:
   ```
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=Core_AerolineaVipIdentity;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
   dotnet user-secrets set "MongoDb:ConnectionString" "mongodb://localhost:27017"
   ```
   (con SQL con usuario/contraseña: `User Id=...;Password=...` en lugar de `Trusted_Connection=True`).
4. **Ejecutar:** `dotnet run --project AerolineaVIP_Core --launch-profile https` → https://localhost:7207

## Usuarios iniciales (se crean por código al arrancar)
| Usuario | Rol | Contraseña |
|---|---|---|
| `superusuario` | Superusuario | `Super#2026` |
| `admin01` | Administrador | `Admin#2026` |
| `counter01` | Counter | `Counter#2026` |
| `pasajero01` | Pasajero | `Pasajero#2026` |

Roles: **Superusuario, Administrador, Counter, Pasajero**. El registro público solo crea **Pasajero** (validado en el servidor).

## Login con Google (MOD-13)
Se activa solo si hay claves en user-secrets; sin ellas el botón aparece deshabilitado y la app arranca igual.
1. https://console.cloud.google.com → crear proyecto → **APIs y servicios → Pantalla de consentimiento de OAuth** (tipo *Externo*; añadir tu correo y el de Amaro como *usuarios de prueba*).
2. **Credenciales → Crear credenciales → ID de cliente de OAuth → Aplicación web**. En *URI de redireccionamiento autorizados* poner `https://localhost:7207/signin-google`.
3. Copiar el *ID de cliente* y el *Secreto* y guardarlos:
   ```
   dotnet user-secrets set "Authentication:Google:ClientId" "<ID de cliente>"
   dotnet user-secrets set "Authentication:Google:ClientSecret" "<secreto>"
   ```
4. Ejecutar con el perfil `https` (puerto 7207). Cada integrante crea sus propias claves; **nunca** se suben al repo.

## Estructura
```
AerolineaVIP_Core/
  database/                     Core_AerolineaVipIdentity.sql, Init_MongoDB_AerolineaVIP.js
  AerolineaVIP_Core/
    Data/Colecciones.cs         nombres de colecciones Mongo (un solo lugar)
    Data/AerolineaMongoContext.cs
    Models/Entidad.cs           atributos y mapeo BSON
    Models/Entidad_PARTIAL.cs   metadata, validaciones y lógica
    Services/                   IdentitySeeder, CuentaService, RolesService, VuelosService, PasajerosService
    Controllers/                solo reciben la solicitud y llaman a los servicios
```
Reglas: sin ViewModels; vistas sin lógica; `[ValidateAntiForgeryToken]` en todo POST; autorización con `[Authorize(Roles = ...)]` en el servidor.

## Pendiente
- Reemplazar los scripts de `database/` por los oficiales del docente si aparecen (el nuestro tiene 11 colecciones; ver justificación en la documentación).
- CRUD completos, pantallas del flujo de reserva/compra/check-in, dashboard y área de counter (Bloque 2).
