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

## Primera entrega: alcance implementado y comprobación

Home y estilos recuperados del primer parcial (commit `64c381562d18afffe32d6fa02e6ad3d559ca0ea8`), búsqueda pública por origen/destino/fecha/cantidad y navegación por roles. El dashboard y `Dashboard/Reportes` consultan indicadores y compras reales de MongoDB; solo acceden Superusuario y Administrador.

CRUD MongoDB con Index/Create/Edit/Details/Delete: Aeropuertos, Aeronaves, Rutas (frecuencias embebidas), Vuelos, Pasajeros e Itinerarios (tramos embebidos). Los borrados validan referencias; los vuelos validan frecuencia, disponibilidad y solapamiento de aeronave. La flota está limitada a tres Phenom 300E de siete asientos.

`Reservas/Index` reúne reservas, compras, cancelación, check-in y comprobantes. La reserva individual revalida vuelo, pasajero y asiento en servidor; la titularidad procede de Identity. El pago usa **solo cuatro dígitos ficticios**: `0000` rechaza y otro valor aprueba. No se solicitan ni guardan PAN completo ni CVV. El comprobante imprimible es exclusivamente académico. El check-in requiere pago aprobado y entre 24 y 1 horas antes de la salida; la retención vence a las 24 horas o dos horas antes de salir. La cancelación pagada hasta 24 horas antes simula devolución del 80 %; un administrador gestiona el 100 % por vuelo cancelado.

Verificado localmente el 1 de diciembre de 2026: restauración y compilación C#/Razor; conexión y migración SQL Server; scripts SQL/Mongo idempotentes; login de cuatro usuarios; registro público y rechazo de rol elevado; dashboard/reportes restringidos; seis listados administrativos; CRUD de aeropuerto y bloqueo de borrado referenciado; restricciones de acceso directo a los CRUD.

### Datos para una demostración nueva

El script conserva la programación histórica original de noviembre de 2026 y es idempotente. Para reservar en una instalación nueva, ingrese como Administrador, abra **Administración → Vuelos → Crear**, seleccione una fecha futura que corresponda a una frecuencia activa y una aeronave disponible. Luego busque esa fecha e ingrese como Pasajero. No se puede comprar un vuelo que ya salió. Las pruebas locales añadieron dos vuelos de diciembre mediante el CRUD; los datos de ejecución no forman parte del ZIP.

### Pendientes y límites conocidos

- Google: implementación preparada; faltan credenciales privadas y prueba OAuth real.
- Recuperación por correo: páginas Identity presentes, pendiente configurar un emisor de correo real; no se considera recuperación completa.
- Reservas de grupos y compra completa de conexiones/itinerarios multitramos; actualmente se reserva un pasajero y un vuelo por operación. El flujo dominical se bloquea hasta disponer del itinerario completo.
- CRUD de catálogos y datos del emisor; informes administrativos más detallados; asistencia completa del Counter y gestión integral de usuarios.
- Tiempo de preparación de 60 minutos entre vuelos y validación de conexión en la misma aeronave.
- Confirmación docente del diseño de once colecciones frente a las catorce entidades; auditoría excluida en esta entrega. Los scripts del grupo son los disponibles y se incluyen en `database/`.
- No se han realizado pruebas formales XUnit, despliegue ni pagos reales, según el alcance solicitado.
