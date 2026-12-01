# HANDOFF — Bloque 2 (Amaro)

Jeremy dejó la **base** lista (Bloque 1). Tú continúas sobre ella y haces **tus propios commits** (el docente pide commits de todos los integrantes).
Entrega de la Parte I: **martes 1/dic/2026, 07:00** — ZIP + PDF en la carpeta de Drive del grupo.

## 1. Clonar y abrir
```
git clone https://github.com/JeremyAVG/AerolineaVIP_Core.git
cd AerolineaVIP_Core
git checkout -b amaro/bloque2        # trabaja en tu rama; haz git pull antes de cada git push
```
Requisitos: .NET 9 SDK, SQL Server (instancia local), MongoDB 6+ corriendo, `mongosh`. Abre `AerolineaVIP_Core.slnx` en Visual Studio.
Tu IA: abre la carpeta con tu asistente y dile que lea primero **`CLAUDE.md`** (reglas, arquitectura y estado del proyecto).

## 2. Secretos (user-secrets — nunca van al repo)
Desde la carpeta `AerolineaVIP_Core\AerolineaVIP_Core` (donde está el `.csproj`):
```
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=Core_AerolineaVipIdentity;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb://localhost:27017"
```
- Si tu SQL Server usa usuario y contraseña (o una instancia con nombre, ej. `.\SQL2019`), cambia `Server=...` y usa `User Id=...;Password=...` en vez de `Trusted_Connection=True`.
- Los secretos solo se leen en entorno **Development** (el perfil de `dotnet run` ya lo es).
- `appsettings.json` solo trae valores de ejemplo. **No pongas contraseñas ahí.**

## 3. Bases de datos (carpeta `database/`)
```
# Mongo (idempotente: se puede repetir sin perder datos)
mongosh --file database\Init_MongoDB_AerolineaVIP.js

# SQL Server / Identity (opcional: la app crea la BD y aplica migraciones sola al arrancar)
sqlcmd -S . -E -C -I -i database\Core_AerolineaVipIdentity.sql
```
(`-I` es obligatorio con sqlcmd por los índices filtrados.) Si hay scripts oficiales del docente, reemplazan a estos (ver `CLAUDE.md`, sección "Pendientes").

## 4. Correr
```
dotnet run --project AerolineaVIP_Core --launch-profile https      # https://localhost:7207
```
En el primer arranque se crean por código los roles y usuarios de prueba:

| Usuario | Rol | Contraseña |
|---|---|---|
| `superusuario` | Superusuario | `Super#2026` |
| `admin01` | Administrador | `Admin#2026` |
| `counter01` | Counter | `Counter#2026` |
| `pasajero01` | Pasajero | `Pasajero#2026` |

## 5. Estado de los 16 puntos del ZIP
| # | Punto | Estado |
|---|---|---|
| 1 | Home/Index con diseño propio | Parcial (Home simple; falta el diseño) |
| 2 | Superusuario por código | **Sí** |
| 3 | Administrador por código | **Sí** |
| 4 | Roles por código | **Sí** |
| 5 | Usuarios iniciales por código | **Sí** |
| 6 | Roles asignados por código | **Sí** |
| 7 | CRUD con scaffolding | Parcial (solo Listar/Detalle de vuelos y pasajeros) |
| 8 | Login usuario + contraseña | **Sí** |
| 9 | Registro con selección de rol | **Sí** (solo Pasajero, validado en servidor) |
| 10 | 21 interfaces | Parcial (hechas: 2 login, 3 registro, listado/detalle de vuelos) |
| 11 | Mapa de navegación | Parcial (menú por rol; faltan áreas) |
| 12 | Dos BD + scripts en `database/` | **Sí** |
| 13 | Login federado (Google) | Parcial (código listo; faltan las claves) |
| 14 | Dashboard | **No** |
| 15 | Gestión de roles | **Sí** |
| 16 | async/await en todo | **Sí** |

## 6. Reparto del trabajo y TUS TAREAS (Amaro), en orden de prioridad

**Jeremy se queda con:** Home con diseño propio (punto 1), mapa de navegación (punto 11), Dashboard MOD-12 / pantalla 17 (punto 14), login con Google (punto 13) y el **ZIP final** (con la revisión de cierre).
**Amaro hace:** CRUD completos (punto 7), pantallas del flujo de compra (parte grande del punto 10) y el **PDF** con DP-01 a DP-15.

Para no pisarse: Jeremy toca `Views/Home`, `Views/Shared/_Layout.cshtml`, `DashboardController/Service` y `Program.cs` (Google). Amaro crea controladores, servicios y vistas **nuevos** por entidad. Si necesitas cambiar `_Layout.cshtml` (menú), pídeselo a Jeremy para evitar conflictos.

### Cómo sincronizar (obligatorio)
```
git checkout main && git pull            # antes de empezar a trabajar
git checkout amaro/bloque2 && git merge main
# ... trabajas y haces commits (uno por tarea, mensaje descriptivo) ...
git pull --rebase origin amaro/bloque2   # SIEMPRE git pull antes de cada push
git push origin amaro/bloque2
```
**Haz `git pull` antes de cada `git push`.** Cuando algo esté probado, abre un Pull Request a `main` (o pídele a Jeremy que lo integre).

### Tareas, de más a menos puntos
Un commit por tarea; compila (`dotnet build`) y prueba antes de seguir.

1. **CRUD con scaffolding (punto 7).** Para: aeropuertos, rutas, aeronaves, vuelos, pasajeros (y catálogos si da tiempo). Patrón: `Servicio` con `FindAsync/InsertOneAsync/ReplaceOneAsync/DeleteOneAsync` + controlador `[Authorize(Roles = SuperYAdmin)]` + vistas Index/Create/Edit/Details/Delete con el layout del proyecto. El **Administrador tiene acceso limitado** (no gestiona roles Superusuario/Administrador; Superusuario ve todo). Los modelos ya traen validaciones en `Entidad_PARTIAL.cs`. Antes de borrar, valida referencias (no borrar un aeropuerto en uso por rutas/vuelos, etc.).
2. **Flujo de compra del pasajero (punto 10), en este orden:** 5 búsqueda de vuelos → 6 resultados (reusar `Vuelos/Index`) → 7 disponibilidad de asientos (ya existe `Vuelo.CalcularAsientos`) → 8 selección de vuelo y asiento → 9 datos del pasajero → 10 confirmar reserva → 11 pago simulado → 12 confirmación → 13 mis reservas → 14 cancelación → 15 check-in → 16 comprobantes.
   - Máximo 7 asientos por vuelo; el servidor **revalida** la disponibilidad al guardar.
   - El índice único `ux_asiento_activo_por_vuelo` ya evita el doble asiento: captura `MongoWriteException` por clave duplicada y muestra "el asiento ya no está disponible" (sin el error técnico).
   - Pago simulado: una tarjeta que termina en `0000` se rechaza; una reserva no está pagada hasta que exista un pago APROBADO (`Compra.EstaPagada`). Guarda solo marca, últimos 4 dígitos y titular.
   - Estados y códigos están en la colección `catalogos`.
3. **Pantallas administrativas 18–21 y pantalla 4 (recuperación de acceso)**, si alcanza el tiempo: reportes de ocupación y actividad comercial; área de Counter.
4. **PDF de documentación (obligatorio).** Portada: «Primera Entrega — Segundo Parcial», **Grupo 5** y los nombres completos de ambos integrantes. Sección 3.2: evaluación de **DP-01 a DP-15** (resumen de la política del 1er parcial, resultado observado al implementarla, impacto en el diseño). **No inventar resultados:** reportar solo lo que de verdad se implementó. Base: `Documentacion_Primera_Entrega_BORRADOR.pdf` del 1er parcial (fichas DP). Incluir la justificación de 11 colecciones vs 14 (`CLAUDE.md`). Pásale el PDF final a Jeremy para armar la entrega.

### Tareas de Jeremy (para que sepas qué NO hacer)
Home y diseño, mapa de navegación/menú, Dashboard (MOD-12), login con Google (claves), y el ZIP final + subida a Drive.

## 7. Reglas que no se negocian
- `async/await` en todo acceso a datos; sin `.Result` ni `.Wait()`.
- La lógica va en `Services/` (o en `Entidad_PARTIAL.cs`), **no** en controladores ni en vistas.
- Por colección: `Entidad.cs` (atributos/mapeo BSON) + `Entidad_PARTIAL.cs` (metadata, validaciones y lógica). **Sin ViewModels.**
- `[ValidateAntiForgeryToken]` en todo POST; `[Authorize(Roles = ...)]` en el servidor (no basta ocultar botones).
- Nombres de colecciones solo en `Data/Colecciones.cs`; modelos con `[BsonIgnoreExtraElements]`.
- **Nunca** subir secretos (contraseñas de SQL, ClientSecret, etc.). Vistas: `@using` y `@model` en líneas separadas.
- No es alcance de esta entrega: auditoría, bloqueos de concurrencia, pruebas XUnit (van en la 2ª entrega), despliegue.
