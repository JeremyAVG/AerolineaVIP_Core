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
    Services/                   IdentitySeeder, CuentaService, RolesService, VuelosService, PasajerosService,
                                ReservasService, AdministracionService, DashboardService, InicioService,
                                CorreoSimuladoService
    Controllers/                solo reciben la solicitud y llaman a los servicios
```
Reglas: sin ViewModels; vistas sin lógica; `[ValidateAntiForgeryToken]` en todo POST; autorización con `[Authorize(Roles = ...)]` en el servidor.

## Mapa de navegación (punto 11)

El menú se arma con `User.IsInRole(...)`, pero la seguridad real está en el servidor (`[Authorize(Roles = ...)]`): escribir la URL a mano no da acceso.

```
Público (sin sesión)
├── Inicio (Home/Index) ─ buscador origen/destino/fecha/pasajeros
├── Buscar vuelos (Vuelos/Index) ─ filtros, limpiar filtros, vuelos e itinerarios con escalas
│   └── Detalle y disponibilidad de asientos (Vuelos/Details) ─ "Seleccionar" pide iniciar sesión
├── Iniciar sesión (Identity/Account/Login) ─ usuario + contraseña, Google si está configurado
│   └── Recuperación de acceso (ForgotPassword → ResetPassword)
└── Registrarse (Identity/Account/Register) ─ solo rol Pasajero

Pasajero ─ menú "Mis viajes"
├── Selección de vuelo y asiento (Reservas/Create) o de itinerario (Reservas/CreateItinerario)
├── Reserva / confirmación de compra (Reservas/Details) ─ añadir pasajero, pagar, check-in, cancelar
├── Pago simulado (Reservas/Pago)
├── Mis reservas con filtros (Reservas/Index: todas · pendientes de pago · check-in y comprobantes)
└── Comprobante académico imprimible (Reservas/Comprobante)

Counter ─ menú "Asistencia"
├── Nueva reserva asistida (Vuelos → Reservas/Create con "cliente titular")
├── Consulta de reservas y check-in (Reservas/Index: filtro por código y documento; anular check-in)
├── Pago simulado por el cliente (Reservas/Pago)
└── Pasajeros: consultar, registrar y actualizar (Pasajeros/Index, Create, Edit)

Administrador y Superusuario ─ menú "Administración" (además de "Asistencia")
├── Dashboard (Dashboard/Index) ─ indicadores y compras con filtros de fecha y estado
├── Vuelos · Itinerarios · Aeronaves (con vuelos asignados) · Aeropuertos · Rutas ─ CRUD
├── Pasajeros (incluye eliminar) · Reservas · Catálogos · Datos del emisor
├── Usuarios y asignación de roles (Roles/Usuarios, Roles/Asignar) · Roles (Roles/Index)
└── Consultas y reportes (Dashboard/Reportes) ─ agrupación por ruta/vuelo/estado/día y exportación CSV
```
Un Administrador no puede dar ni quitar los roles Superusuario o Administrador; eso solo lo hace el Superusuario.

## Las 21 pantallas del enunciado (11.4.5)

| N.º | Pantalla | Ruta |
|---|---|---|
| 1 | Página de inicio | `Home/Index` |
| 2 | Inicio de sesión | `Identity/Account/Login` |
| 3 | Registro de usuarios | `Identity/Account/Register` |
| 4 | Recuperación de acceso | `Identity/Account/ForgotPassword` → `ResetPassword` (correo simulado) |
| 5 | Búsqueda de vuelos | `Vuelos/Index` (formulario) y buscador del Home |
| 6 | Resultados y horarios | `Vuelos/Index` (vuelos e itinerarios con escalas) |
| 7 | Consulta de disponibilidad | `Vuelos/Details` (actualizar disponibilidad) |
| 8 | Selección de vuelo y asiento | `Reservas/Create`, `Reservas/CreateItinerario` |
| 9 | Registro de datos del pasajero | mismos formularios + "Añadir pasajero" en `Reservas/Details` |
| 10 | Reserva de pasajes | `Reservas/Details` (estado PENDIENTE) |
| 11 | Proceso de compra y pago | `Reservas/Pago` |
| 12 | Confirmación de compra | `Reservas/Details` (estado CONFIRMADA) |
| 13 | Consulta de reservas | `Reservas/Index` (filtros por estado, fecha y código) |
| 14 | Gestión de reservas y cancelaciones | `Reservas/Details` → POST `Cancelar` |
| 15 | Check-in | `Reservas/Details` → POST `CheckIn` (y `AnularCheckIn` para personal) |
| 16 | Visualización de comprobantes | `Reservas/Comprobante` (imprimir o guardar como PDF desde el navegador) |
| 17 | Panel del administrador | `Dashboard/Index` |
| 18 | Administración de vuelos e itinerarios | `Vuelos`, `Itinerarios`, `Rutas` |
| 19 | Administración de aeronaves | `Aeronaves` (detalle con vuelos asignados) |
| 20 | Gestión de usuarios, pasajeros y reservas | `Roles/Usuarios`, `Pasajeros`, `Reservas/Index` |
| 21 | Consultas y reportes administrativos | `Dashboard/Reportes` + `Dashboard/ExportarCsv` |

## Reglas de negocio implementadas

- **Asientos:** 7 por vuelo (1D, 2D, 2I, 3D, 3I, 4D, 4I). El servidor revalida al guardar y los índices únicos `ux_asiento_activo_por_vuelo` / `ux_pasajero_activo_por_vuelo` impiden la sobreventa aunque dos personas confirmen a la vez.
- **Reserva (DP-07):** retención hasta lo que ocurra primero entre 24 horas o 2 horas antes de la primera salida; las vencidas se liberan al consultar.
- **Itinerarios (DP-09/DP-10):** los tramos del domingo solo se venden como itinerario completo; el pasajero ocupa el mismo asiento en cada tramo. Al guardar un itinerario se exige continuidad de aeropuertos, al menos 60 minutos de conexión y la misma aeronave.
- **Programación (DP-03):** una aeronave necesita 60 minutos de preparación entre la llegada de un vuelo y la siguiente salida.
- **Pago (DP-06):** solo los últimos 4 dígitos ficticios y el titular; `0000` se rechaza. No se piden ni guardan número completo, vencimiento ni código de seguridad.
- **Comprobantes (DP-05):** confirmación `CONF-<código>`, factura académica secuencial `ACAD-000001` y nota de crédito `NC-...` al cancelar una compra pagada. Llevan los datos del emisor y la leyenda de que no tienen validez tributaria.
- **Cancelación (DP-08):** pendiente sin costo; pagada hasta 24 horas antes con reembolso simulado del 80 %; el 100 % por vuelo cancelado lo gestiona un Administrador; no se cancela con check-in hecho.
- **Check-in (DP-12):** entre 24 horas y 1 hora antes de cada tramo, con pago aprobado. El personal localiza la reserva por código o documento y puede anular un check-in registrado por error.
- **Counter (DP-13):** reserva y paga por un cliente que ya tiene cuenta con rol Pasajero (nunca a nombre de personal interno), registra y actualiza pasajeros, hace check-in y cancela reservas pendientes. No administra vuelos, aeronaves, catálogos, usuarios ni roles.
- **Catálogos:** los estados del sistema no se borran ni cambian de código (la lógica depende de ellos); solo se amplían los tipos de documento y las marcas de tarjeta, y no se borra un código en uso.

## Recuperación de acceso (correo simulado)

No hay servidor de correo en el entorno académico. `CorreoSimuladoService` guarda cada mensaje como `.html` en `AerolineaVIP_Core/App_Data/CorreosSimulados/` (carpeta excluida de git). Para probar: **¿Olvidó su contraseña?** → escribir el correo o el usuario → abrir el último archivo de esa carpeta → seguir el enlace → poner la nueva contraseña.

## Datos para una demostración nueva

El script de Mongo conserva la programación histórica de octubre y noviembre de 2026. Para reservar hay que crear vuelos futuros: entrar como Administrador → **Administración → Vuelos → Crear vuelo**, elegir una fecha que coincida con una frecuencia de la ruta (UIO→GYE mar/jue/sáb y domingo 09:00; UIO→MEC lun/mié/vie; GYE↔GPS domingo) y una aeronave disponible. Para vender a Galápagos: crear los tramos del domingo con la misma aeronave y luego **Itinerarios → Crear** con esos tramos en orden.

## Comprobación (1 de diciembre de 2026)

- `dotnet build AerolineaVIP_Core.slnx`: 0 errores, 0 advertencias.
- SQL Server: conexión, migraciones, 4 roles y usuarios iniciales verificados con `sqlcmd`. MongoDB: las 11 colecciones con datos.
- Pruebas HTTP automatizadas (`pruebas/pruebas_http.py`) contra la app en ejecución (login real con token antifalsificación, formularios reales): **85 de 85 correctas**. Cubren búsqueda, disponibilidad, reserva, sobreventa, añadir pasajero, pago rechazado y aprobado, importe en servidor, comprobante y factura secuencial, check-in y su anulación, cancelación con 80 % y nota de crédito, itinerario dominical, asistencia del Counter, aislamiento entre clientes, permisos de los 4 roles, recuperación de acceso de punta a punta, reportes y CSV, y el CRUD de catálogos y del emisor.
- Las pruebas de Codex (seguridad, CRUD y CRUD adicional) se repitieron sin regresiones.
- El log del servidor no registró excepciones durante las pruebas.

## Pendientes y límites conocidos

- **Google (punto 13):** el código está listo pero faltan las credenciales de cada integrante en user-secrets; el login federado **no se ha probado** con Google real.
- **Correo real:** la recuperación funciona con correo simulado (archivo local), no con SMTP.
- **Atomicidad entre colecciones:** cancelar o pagar actualiza varios documentos sin transacción distribuida; si falla a mitad, se requiere revisión manual (fuera de alcance: concurrencia avanzada).
- **Continuidad aeroportuaria de la aeronave entre vuelos (DP-03)** y **plan semanal automático de la flota (DP-02):** no implementados; la asignación de aeronave es manual.
- **Comprobante en PDF:** se obtiene con "Imprimir / guardar como PDF" del navegador; no hay generación de PDF en el servidor.
- **Pruebas en navegador:** las verificaciones son peticiones HTTP reales sobre las páginas; no se hizo una revisión visual automatizada de la responsividad.
- Confirmación docente del diseño de 11 colecciones frente a las 14 entidades; auditoría, XUnit, despliegue y pagos reales quedan fuera de esta entrega.
