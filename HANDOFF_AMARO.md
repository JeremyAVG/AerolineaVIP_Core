# HANDOFF — Bloque 2 (Amaro)

> **Actualización 1/dic/2026 (después de la entrega de las 07:00):** el trabajo de este handoff quedó terminado en la rama `amaro/finalizacion-segundo-parcial`. El estado vigente de los 16 puntos, las 21 pantallas, el mapa de navegación y los pendientes reales está en `README.md` y `CLAUDE.md`; las tablas de estado de abajo son históricas.


Jeremy dejó la **base** lista (Bloque 1). **Amaro termina TODO lo que falta** sobre ella y hace **sus propios commits** (el docente pide commits de todos los integrantes).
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
| `superusuario` | Superusuario | `[configurar localmente]` |
| `admin01` | Administrador | `[configurar localmente]` |
| `counter01` | Counter | `[configurar localmente]` |
| `pasajero01` | Pasajero | `[configurar localmente]` |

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
| 13 | Login federado (Google) | Parcial (código listo; cada quien crea sus propias claves) |
| 14 | Dashboard | **No** |
| 15 | Gestión de roles | **Sí** |
| 16 | async/await en todo | **Sí** |

## 6. TUS TAREAS (Amaro): todo lo que falta, por prioridad

**Cambio de plan: Amaro termina TODO lo que falta** (Home, navegación, dashboard, Google, CRUD, flujo de compra, PDF y ZIP final). Jeremy dejó hecha la base (Bloque 1) y queda como apoyo/revisión.
**Hora límite de la Parte I: martes 1/dic/2026, 07:00** (ZIP + PDF ya subidos a la carpeta de Drive del grupo).

### Reglas de trabajo
- Trabaja en tu rama y **haz `git pull` antes de cada `git push`**:
  ```
  git checkout -b amaro/bloque2          # una sola vez
  # ... trabajas y haces commits (uno por tarea, mensaje descriptivo) ...
  git pull --rebase origin amaro/bloque2 # SIEMPRE antes del push (si la rama aún no existe en GitHub, omite este paso)
  git push -u origin amaro/bloque2       # y luego: git push
  ```
  Cuando algo esté probado, intégralo a `main` (PR o `git checkout main && git pull && git merge amaro/bloque2 && git push`). El **ZIP final se arma desde `main`** actualizado.
- Un commit por tarea; compila (`dotnet build`) y prueba con los 4 usuarios antes de pasar a la siguiente.
- Si el tiempo no alcanza, **lo que no esté listo no se deja a medias**: es mejor un punto completo que tres a medias.

### Presupuesto de tiempo (ajusta a tu hora de inicio)
| Bloque | Qué | Tiempo aprox. |
|---|---|---|
| A | Tareas 1–3 (puntos rápidos) | ~1 h 30 |
| B | Tarea 4 (CRUD) | ~2 h |
| C | Tarea 5 (flujo de compra) | lo que alcance, **hasta las 05:00** |
| D | Tarea 6 (PDF) | ~1 h 15 (puedes avanzarlo en paralelo mientras compila/pruebas) |
| E | Tarea 7 (ZIP + Drive) | **desde las 06:00**, ~45 min |
Regla dura: **a las 06:00 se deja de programar** y se empaqueta. Si a las 05:00 el flujo de compra está a medias, termina solo lo que ya funciona de punta a punta (búsqueda → asientos → reserva) y documenta el resto como pendiente en el PDF.

### Tareas en orden de prioridad (lo que más puntos da primero)

1. **Dashboard — punto 14, MOD-12, pantalla 17 (es el único punto en "No").** `DashboardController` + `DashboardService`, `[Authorize(Roles = RolesSistema.SuperYAdmin)]`. Tarjetas con accesos funcionales a Vuelos, Pasajeros, Roles, Aeronaves, Reportes, y 3–4 indicadores reales desde Mongo (vuelos programados, ocupación, reservas activas, compras recientes). Ya existe `AerolineaMongoContext` con las 11 colecciones.
2. **Login con Google — punto 13, MOD-13 (~15 min).** El código ya está hecho; **crea tus propias claves** en tu Google Cloud siguiendo los pasos del `README.md` (sección "Login con Google"; redirect URI `https://localhost:7207/signin-google`) y guárdalas en **TUS user-secrets**:
   ```
   dotnet user-secrets set "Authentication:Google:ClientId" "<tu id>"       # desde la carpeta AerolineaVIP_Core\AerolineaVIP_Core
   dotnet user-secrets set "Authentication:Google:ClientSecret" "<tu secreto>"
   ```
   Prueba el flujo completo con el perfil `https` (la cuenta nueva queda con rol Pasajero). **Nunca** subas las claves al repo.
3. **Home con diseño propio (punto 1) y mapa de navegación (punto 11).** Portar el diseño del 1er parcial (azul oscuro + dorado, buscador origen/destino/fecha/pasajeros) a `Views/Home/Index.cshtml` y `Views/Shared/_Layout.cshtml`. Menú por área y rol según el Enunciado 11.4.2: público (login, registro, consulta de itinerarios) · pasajero (reservas, compras, check-in, comprobantes) · counter (consulta, asistencia) · administración (vuelos, aeronaves, usuarios/reservas, reportes, **roles**, dashboard). Usa `User.IsInRole(...)`; el menú actual ya filtra Pasajeros y Roles.
4. **CRUD con scaffolding — punto 7.** Aeropuertos, rutas, aeronaves, vuelos, pasajeros (y catálogos si da tiempo). Patrón: `Servicio` con `FindAsync/InsertOneAsync/ReplaceOneAsync/DeleteOneAsync` + controlador `[Authorize(Roles = SuperYAdmin)]` + vistas Index/Create/Edit/Details/Delete con el layout del proyecto. El **Administrador tiene acceso limitado** (no gestiona roles Superusuario/Administrador); Superusuario ve todo. Los modelos ya traen validaciones en `Entidad_PARTIAL.cs`. Antes de borrar, valida referencias (no borrar un aeropuerto usado por rutas/vuelos).
5. **Flujo de compra del pasajero — punto 10 (la parte grande).** En este orden: 5 búsqueda → 6 resultados (reusar `Vuelos/Index`) → 7 disponibilidad de asientos (ya existe `Vuelo.CalcularAsientos`) → 8 selección de vuelo y asiento → 9 datos del pasajero → 10 confirmar reserva → 11 pago simulado → 12 confirmación → 13 mis reservas → 14 cancelación → 15 check-in → 16 comprobantes. Luego, si hay tiempo: 18–21 (admin: reportes) y 4 (recuperación de acceso).
   - Máximo 7 asientos por vuelo; el servidor **revalida** la disponibilidad al guardar.
   - El índice único `ux_asiento_activo_por_vuelo` evita el doble asiento: captura `MongoWriteException` por clave duplicada y muestra "el asiento ya no está disponible" (sin error técnico).
   - Pago simulado: tarjeta que termina en `0000` se rechaza; una reserva no está pagada hasta que exista un pago APROBADO (`Compra.EstaPagada`). Guarda solo marca, últimos 4 dígitos y titular. Estados y códigos están en `catalogos`.
6. **PDF de documentación (obligatorio).**
   - **Portada:** título del proyecto, subtítulo «Primera Entrega — Segundo Parcial», institución, carrera, asignatura, docente, **«Grupo XX» con el número que diga la carpeta de Drive del grupo** (`PRIMERA ENTREGA - PROYECTO SEGUNDO PARCIAL - GRUPO Nro XX`) y los **nombres completos de los dos integrantes**; lugar Ecuador; fecha 1 de diciembre de 2026 (la entrega se extendió).
   - **Sección 3.2:** evaluación de **DP-01 a DP-15**, una por una: resumen de la política propuesta en el 1er parcial, resultado observado al implementarla (¿se cumplió? ¿se ajustó?) e impacto en el diseño. **No inventar resultados:** reporta solo lo que de verdad se implementó; lo demás va como "ajustado / trasladado a servicio de dominio / no implementado en esta entrega". Fuente de las políticas: `Documentacion_Primera_Entrega_BORRADOR.pdf` del 1er parcial (87 págs, fichas DP) y el repo del 1er parcial.
   - Incluye la justificación de **11 colecciones vs 14** (`CLAUDE.md`, sección de colecciones).
7. **ZIP final y subida a Drive (desde las 06:00).** Sigue el checklist de entrega de abajo.

### Para qué sirve cada documento
`CLAUDE.md` = reglas y arquitectura (dáselo a tu IA primero). `README.md` = puesta en marcha y pasos de Google. Este archivo = qué hacer y en qué orden.

## 7. Reglas que no se negocian
- `async/await` en todo acceso a datos; sin `.Result` ni `.Wait()`.
- La lógica va en `Services/` (o en `Entidad_PARTIAL.cs`), **no** en controladores ni en vistas.
- Por colección: `Entidad.cs` (atributos/mapeo BSON) + `Entidad_PARTIAL.cs` (metadata, validaciones y lógica). **Sin ViewModels.**
- `[ValidateAntiForgeryToken]` en todo POST; `[Authorize(Roles = ...)]` en el servidor (no basta ocultar botones).
- Nombres de colecciones solo en `Data/Colecciones.cs`; modelos con `[BsonIgnoreExtraElements]`.
- **Nunca** subir secretos (contraseñas de SQL, ClientSecret, etc.). Vistas: `@using` y `@model` en líneas separadas.
- No es alcance de esta entrega: auditoría, bloqueos de concurrencia, pruebas XUnit (van en la 2ª entrega), despliegue.

## 8. CHECKLIST DE ENTREGA (límite: martes 1/dic/2026, 07:00)
Marca cada casilla antes de subir.

**ZIP del proyecto**
- [ ] Armado desde `main` actualizado (`git checkout main && git pull`) y compila: `dotnet build AerolineaVIP_Core.slnx` → 0 errores.
- [ ] Probados los 4 usuarios (`superusuario`, `admin01`, `counter01`, `pasajero01`) y el registro público (solo Pasajero).
- [ ] **Sin `bin/`, `obj/`, `.vs/` ni `packages/`** (tampoco `.git`, `*.user` ni `secrets.json`). Forma rápida (desde la raíz del repo):
  `git archive --format=zip --output=..\AerolineaVIP_Core_Grupo.zip HEAD` (solo incluye lo versionado, que ya excluye bin/obj/.vs).
- [ ] La carpeta **`database/` está dentro del ZIP con los 2 scripts**: `Core_AerolineaVipIdentity.sql` e `Init_MongoDB_AerolineaVIP.js`.
- [ ] **Sin secretos**: ni `appsettings` con contraseñas, ni ClientId/ClientSecret de Google.
- [ ] El ZIP se **descomprime sin errores** (pruébalo en otra carpeta) y se ve la solución, el proyecto y `database/`.

**PDF de documentación**
- [ ] **Portada** con «Primera Entrega — Segundo Parcial», **«Grupo XX» (número según la carpeta de Drive del grupo)** y los **nombres completos** de los dos integrantes.
- [ ] **DP-01 a DP-15** evaluadas una por una (política, resultado observado, impacto), sin inventar resultados.
- [ ] Justificación de 11 colecciones vs 14.
- [ ] El PDF **abre correctamente**.

**GitHub**
- [ ] Repo público con commits de **ambos** integrantes (`git log --format='%an' | sort | uniq -c`).

**Subida a Google Drive**
- [ ] Verifica que estás en la carpeta correcta: **`PRIMERA ENTREGA - PROYECTO SEGUNDO PARCIAL - GRUPO Nro XX`** (con el número de TU grupo; no la de otro grupo).
- [ ] **Sube ambos archivos** (el ZIP y el PDF) dentro de esa carpeta.
- [ ] Comprueba que **ambos se ven y se abren** desde Drive antes de las **07:00**.
