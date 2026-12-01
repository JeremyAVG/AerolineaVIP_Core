# CLAUDE.md — Aerolínea VIP (AerolineaVIP_Core) · Segundo Parcial · Primera Entrega

Guía para el asistente de IA que trabaje en este repo. Responde en español informal y concreto. Equipo: Jeremy Vilaña y Amaro Caiza (el número de grupo para la portada es el de la carpeta de Drive). Para el trabajo pendiente lee `HANDOFF_AMARO.md`.

## Qué es
Sistema web **monolítico ASP.NET Core 9 MVC** (Razor, Bootstrap 5, jQuery) para compra, reserva y administración de pasajes de una aerolínea VIP (3 Embraer Phenom 300E, **7 asientos por vuelo**).
- **SQL Server** → solo identidad (ASP.NET Core Identity), BD `Core_AerolineaVipIdentity`.
- **MongoDB** (driver oficial `MongoDB.Driver`, sin EF) → todos los datos operacionales, BD `AerolineaVIP_MongoBD`, 11 colecciones.
- Separación estricta: nada de negocio en SQL; nada de usuarios/roles en Mongo.
- **Todo async/await** (restricción RT-09). Prohibido `.Result`, `.Wait()`, `Find(...).ToList()` síncrono.

## Entrega
Parte I: **martes 1/dic/2026 07:00**. Se suben a la carpeta de Drive del grupo (`PRIMERA ENTREGA - PROYECTO SEGUNDO PARCIAL - GRUPO Nro XX`): **1 ZIP** (proyecto sin `bin/ obj/ packages/ .vs/ .git`, con `database/`) y **1 PDF** (portada «Primera Entrega — Segundo Parcial» con el número de grupo que diga la carpeta de Drive y los nombres completos + evaluación de DP-01 a DP-15). Repo de GitHub público con commits de ambos.

## Los 16 puntos obligatorios del ZIP — estado
Sí: 2 superusuario, 3 administrador, 4 roles, 5 usuarios iniciales, 6 asignación de roles (todo por código), 8 login usuario+contraseña, 9 registro con selección de rol, 12 dos BD con scripts en `database/`, 15 gestión de roles, 16 async en todo.
Parcial: 1 Home con diseño propio, 7 CRUD con scaffolding, 10 las 21 interfaces, 11 mapa de navegación, 13 login Google (código listo, faltan claves).
No: 14 Dashboard (pantalla 17).

## Arquitectura y convenciones
```
database/                 Core_AerolineaVipIdentity.sql, Init_MongoDB_AerolineaVIP.js (ambos idempotentes)
AerolineaVIP_Core/
  Data/Colecciones.cs     NOMBRES de colecciones (un solo lugar)
  Data/AerolineaMongoContext.cs   enlaza colecciones con modelos
  Models/Entidad.cs       atributos y mapeo BSON            ┐ por colección,
  Models/Entidad_PARTIAL.cs  [ModelMetadataType], validaciones y lógica ┘ SIN ViewModels
  Models/RolesSistema.cs  constantes de roles
  Services/               IdentitySeeder, CuentaService, RolesService, VuelosService, PasajerosService
  Controllers/            delgados: reciben la solicitud y llaman a servicios
  Areas/Identity/Pages/   Login/Registro (Razor Pages scaffold, en español)
```
- Lógica en `Services/` o en `Entidad_PARTIAL.cs`; **nunca** en controladores ni en vistas.
- Modelos Mongo: `[BsonIgnoreExtraElements]`, `_id` como `string` con `[BsonRepresentation(BsonType.ObjectId)]`, decimales con `Decimal128`, propiedades en minúscula como en los documentos.
- Vistas: `@using Espacio` y `@model Tipo` en **líneas separadas**; sin cálculos en la vista.
- Todo POST con `[ValidateAntiForgeryToken]`; autorización **en el servidor** con `[Authorize(Roles = RolesSistema.X)]`.
- Validación en cliente (jQuery unobtrusive) **y** servidor (`ModelState.IsValid`).
- Código en español, simple, nivel de estudiante de 6º semestre.

## Roles y usuarios de prueba
Roles: **Superusuario, Administrador, Counter, Pasajero** (constantes en `RolesSistema`).
`superusuario/Super#2026` · `admin01/Admin#2026` · `counter01/Counter#2026` · `pasajero01/Pasajero#2026`.
El registro público **solo** crea Pasajero (validado en `CuentaService`). Un Administrador no puede dar/quitar Superusuario ni Administrador (`RolesService`). Los usuarios de proveedor externo (Google) quedan como Pasajero.

## Reglas de negocio vigentes (resumen)
- Máx. **7 asientos** por vuelo (validador `numeroAsiento 1..7` + índice único `ux_asiento_activo_por_vuelo`).
- Sin sobreventa: el servidor **revalida** la disponibilidad al guardar y captura la clave duplicada de Mongo (`MongoWriteException`) para avisar "asiento no disponible" sin exponer el error técnico.
- Una reserva no está pagada por existir: el pago aprobado es una operación aparte (`Compra.EstaPagada`). Pagos **simulados**; tarjeta que termina en `0000` se rechaza.
- Un vuelo solo en los días de la frecuencia de la ruta (`Ruta.OperaEnFecha`). Rutas: UIO→GYE (mar/jue/sáb), UIO→MEC (lun/mié/vie), UIO→GPS (domingo, con escalas).
- Mensajes de error sin detalles internos (nada de stack traces ni nombres de colecciones).
- **Fuera de alcance ahora:** auditoría, bloqueos de concurrencia, pruebas XUnit (2ª entrega), despliegue IIS/Linux (Tercer Parcial), pagos reales.

## Secretos
Todo en `dotnet user-secrets` (cadena SQL, cadena Mongo, `Authentication:Google:ClientId/ClientSecret`). `appsettings.json` solo ejemplos. **Jamás** commitear contraseñas ni claves.

## Colecciones Mongo (11) y cómo se relacionan con las 14 del enunciado
`catalogos, aeropuertos, rutas (+frecuencias), aeronaves (+modelo, asientos), vuelos, pasajeros, itinerarios (+tramos), reservas, asignaciones (+checkIn), compras (+pagos, comprobantes), datosEmisor`.
Quedan **embebidos** TramoItinerario, CheckIn, Pago y Comprobante; Auditoría está fuera de alcance. Sin triggers ni FK: la integridad la dan los validadores `$jsonSchema` y los índices únicos parciales del script (`ux_asiento_activo_por_vuelo`, `ux_pasajero_activo_por_vuelo`, `ux_aeronave_fecha_hora`, `ux_vuelo_ruta_frecuencia_fecha`, `ux_codigo_reserva`, `ux_compra_vigente_por_reserva`, `ux_clave_idempotencia`, `ux_numero_comprobante`, `ux_codigo_operacion_pago`).

## Pendientes
- **Reemplazar los scripts de `database/` por los oficiales del docente si aparecen.** Las Instrucciones dicen que `Core_AerolineaVipIdentity.sql` e `Init_MongoDB_AerolineaVIP.js` los entrega el docente; el grupo los está pidiendo. Los actuales son versiones propias con esos nombres. Si llegan los oficiales: copiarlos a `database/`, ajustar `Colecciones.cs` + `AerolineaMongoContext.cs` + modelos (los `[BsonIgnoreExtraElements]` evitan roturas) y reescribir la justificación 11 vs 14.
- Reparto vigente: **Amaro termina TODO lo que falta**, por prioridad: dashboard (MOD-12), login con Google (cada quien con sus propias claves en user-secrets), Home y mapa de navegación, CRUD completos, flujo de compra (búsqueda, asientos, reserva, pago, check-in, comprobantes), PDF (DP-01..15) y ZIP final. Siempre `git pull` antes de `git push`. Límite: **martes 1/dic/2026 07:00**. Detalle, presupuesto de tiempo y checklist de entrega en `HANDOFF_AMARO.md`.
- Confirmar con el docente si además del ZIP y el PDF piden PPT (el Enunciado sec. 15 lo menciona).

## Comandos
```
dotnet build AerolineaVIP_Core.slnx
dotnet run --project AerolineaVIP_Core --launch-profile https      # https://localhost:7207
mongosh --file database\Init_MongoDB_AerolineaVIP.js
dotnet dotnet-ef migrations script --idempotent --project AerolineaVIP_Core    # herramienta local en dotnet-tools.json
```
