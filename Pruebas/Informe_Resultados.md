# Informe de resultados de pruebas

Aerolínea VIP · Grupo 05 · Fase 5 del segundo parcial.

Aplicación evaluada en el commit de cierre de Fase 4 **cf4d66da554a5a72f66e731f6103b18244ba7e07**. Árbol de aplicación **b74f31d63ef5ca99f55737067d2af7f740871a03**.

Final de la ejecución registrado por VSTest: 2026-12-06T20:21:27.9140076-05:00. SDK .NET 9.0.321; ejecución en .NET 9.0.23; xUnit v3 con adaptador VSTest 3.1.5.

## Ejecución original

- XUnit ejecutó 42 entradas: 36 correctas, 0 fallidas y 6 omitidas. PU-01 a PU-08 se aprobaron, con tres combinaciones en PU-04.
- Los 32 CP tuvieron 26 aprobados por el runner y 6 omitidos. La revisión completa deja 25 APROBADOS y 7 PENDIENTES porque CP-029 necesita el flujo autenticado en navegador.
- De 19 críticos, 14 APROBADOS y 5 PENDIENTES (CP-001, CP-002, CP-003, CP-004 y CP-027). Falta cumplir la condición de validez del instructivo.
- El servicio MongoDB respondió y las pruebas mutaron exclusivamente bases aisladas. SQL Server arrancado en Windows rechazó la conexión del entorno con un error de SChannel; tampoco se dispuso de una cadena SQL aislada autorizada.
- El servidor web redirigió HTTP a HTTPS con 307. El cliente recibió ECONNRESET durante la negociación TLS de Kestrel, por lo que las evidencias visuales se obtuvieron por HTTP local.
- El proyecto de aplicación compiló sin errores. La solución con XUnit compiló con 28 advertencias xUnit1051 sobre el uso de CancellationToken en las pruebas, sin errores.
- [Captura de VSTest](Evidencias/VSTest-Fase5.png) · [listado de casos del runner](Evidencias/VSTest-Casos.png) · [medidas en Edge y resultado del navegador](Evidencias/navegador.json). La captura procede del informe HTML nativo de VSTest. Los originales del runner conservan sus metadatos del host y se guardan localmente.

## Alcance de la restauración

CP-031 recuperó dos documentos operacionales y su relación desde un respaldo BSON en una base de pruebas nueva. La restauración de una base completa de SQL Server y los objetivos de recuperación de DP-14 quedan pendientes.

## Repetir la ejecución

Con .NET SDK 9 y MongoDB, ejecute desde la carpeta de la solución:

```powershell
dotnet restore AerolineaVIP_Core.slnx
dotnet build AerolineaVIP_Core.slnx -c Release --no-restore
dotnet test AerolineaVIP_Core.slnx -c Release --no-build --filter "FullyQualifiedName!~VerificacionesComplementarias" --results-directory TestResults --logger "trx;LogFileName=Fase5.trx" --logger "html;LogFileName=Fase5.html"
```

La prueba utiliza MongoDB local o la conexión de AEROLINEAVIP_MONGO_PRUEBAS. Para habilitar los seis casos de Identity, configure AEROLINEAVIP_SQL_PRUEBAS con una conexión local válida cuyo nombre de base comience por AerolineaVIP_Pruebas_. La aplicación ejecutará las migraciones y las pruebas crearán cuentas ficticias con claves efímeras. En Visual Studio, abra **Prueba → Explorador de pruebas**, seleccione **Ejecutar todas** y capture el resumen junto con los casos críticos omitidos o rechazados.

## Continuación de la verificación de Fase 5

Se mantuvo congelado el árbol de aplicación **b74f31d63ef5ca99f55737067d2af7f740871a03** del commit **cf4d66d**. Las 42 entradas de la ejecución original y sus evidencias se conservaron. La nueva compilación eliminó las 28 advertencias xUnit1051 mediante tokens de cancelación solo en el código de pruebas. Se obtuvo **0 advertencias y 0 errores**. Las pruebas web aplican la configuración antes de iniciar el host y verifican las dos bases seleccionadas. El subconjunto CP-029 y CP-030 volvió a aprobar su alcance público con el aislamiento reforzado.

### Verificaciones complementarias

VSTest ejecutó cinco pruebas adicionales: **4 aprobadas, 1 fallida**. [Resumen nativo de VSTest](Evidencias/VSTest-Complementarias.png) · [Fila de RG-20](Evidencias/VSTest-RG20.png).

| Verificación | Resultado obtenido | Estado |
| --- | --- | --- |
| DP-02 · Plan de AV-01 | El caso hipotético rechazó dos salidas consecutivas desde UIO sin regreso. Las frecuencias activas reales son ida a las 09:00 y regreso a UIO a las 14:00. La rotación diurna de AV-01 y AV-02 tiene 240 minutos en destino. La operación de AV-01 del domingo deja 60, 120 y 60 minutos entre tramos. AV-03 llega a GYE o MEC a las 20:00 y su siguiente operación parte de UIO. El catálogo no asigna un regreso a AV-03. Falta decidir y aprobar su reposición. | PENDIENTE para el plan; control del servidor APROBADO |
| DP-03 · Preparación y continuidad | Rechazó 59 minutos y una salida sin enlace al día siguiente. Aceptó 60 minutos exactos y el calendario enlazado. Las frecuencias diurnas y dominicales verificadas cumplen ese tiempo. En el código el valor es una constante, mientras la ficha propone que sea configurable. | APROBADO para controles probados; configuración PENDIENTE |
| DP-07 · Expiración | La consulta cambió la reserva a EXPIRADA, dejó la asignación LIBERADA, restituyó el séptimo asiento e impidió el pago. Se comprobaron ambos límites de vigencia. | APROBADO |
| DP-08 · Reembolsos | CP-019 verificó el 80 %. La prueba adicional verificó que solo un administrador procesara el 100 % por cancelación aérea y dejara compra anulada, pago reversado, nota de crédito y asignación cancelada. | APROBADO para porcentajes |
| DP-08 / RG-20 · Atomicidad | Al rechazar MongoDB la escritura de asignaciones, la reserva quedó CANCELADA. La asignación permaneció CONFIRMADA y la compra quedó PAGADA con el pago APROBADO. El rechazo fue inducido solo sobre la asignación del escenario aislado. | FALLIDO. Defecto confirmado de la aplicación congelada |

La regla RG-20 requiere conservar consistencia entre reserva, asientos, compra y pago. La prueba roja se conserva. Corregir la aplicación requiere autorización docente por la restricción de Fase 5. Para reevaluarla por separado, use el filtro **FullyQualifiedName~VerificacionesComplementarias** con la solución y el mismo entorno MongoDB aislado.

### Comprobación de entorno y alcance

- SQL Server 2019, instancia predeterminada **MSSQLSERVER**, servicio en ejecución. **SQL Browser** también estaba iniciado. La conexión original usa autenticación integrada a **Core_AerolineaVipIdentity**. La persona operadora confirmó consulta a master y que **AerolineaVIP_Pruebas_Grupo05** está ONLINE desde su perfil. El entorno restringido siguió fallando antes del login: **Microsoft.Data.SqlClient 0x80131904, número 20** al solicitar cifrado, **0x8009030E** en ODBC/SChannel y contexto **SSPI** no disponible con autenticación integrada. La verificación se realizó sin escribir en la base original.
- El perfil restringido carecía de un certificado ASP.NET Core válido. Kestrel redirigió HTTP con **307** y, aun cargando el certificado local de diagnóstico, SChannel falló con **0x8009030E** al obtener credenciales TLS. Este fallo de servidor HTTPS es independiente del inicio de sesión integrado de SQL Server. La URI OAuth esperada es **https://localhost:7207/signin-google**. El ejemplo de clase usa Microsoft y el proyecto usa Google con secretos locales.
- El instructivo exige **14 colecciones**, aunque el diagrama del enunciado en §11.1.2 enumera **13**: aeronaves, vuelos, rutas, aeropuertos, itinerarios, tramos, reservas, pasajeros, compras, pagos, checkIn, comprobantes y auditoría. El script inicial del grupo y el ejemplo de exposición materializan **11**, las mismas de la base original: aeronaves, vuelos, rutas, aeropuertos, itinerarios, reservas, pasajeros, compras, asignaciones, catalogos y datosEmisor. El código mapea esas 11 y **auditoria**, comprobada en una base aislada, para un total de 12 colecciones mapeadas. Tramos se guarda en **itinerarios.tramos**, pagos y comprobantes en **compras.pagos** y **compras.comprobantes**, y check-in en **asignaciones.checkIn**. Las cuatro entidades separadas del diagrama permanecen embebidas. El nombre requerido para una colección 14 y cualquier migración requieren aclaración y autorización docente.
- CP-031 / RNF-013 pide recuperar una copia controlada y comprobar datos. El caso no especifica dos motores. La muestra BSON restaurada cumple ese escenario de MongoDB. El plan de respaldo de ambos motores del §14.2, los objetivos RPO/RTO de DP-14 y el cumplimiento regulatorio de DP-15 pertenecen a despliegue o fuera del alcance de este parcial. No se comprobó una restauración SQL completa.
- Filtro de Identity ejecutado sobre SQL aislado desde el perfil Windows del usuario. Obtuvo **6 aprobadas y 0 fallidas**. [Resultados por caso del filtro](Evidencias/resultado-Identity.json).
- [Edge con HTTPS y cuentas académicas de prueba](Evidencias/navegador-autenticado.json). Los cuatro roles ingresaron; Pasajero no accedió al dashboard; Counter reservó para el titular; se verificaron pantallas de administración, reportes y roles. Se recorrieron pantallas protegidas en escritorio, tablet y móvil.
- **Credenciales académicas — APROBADO.** El 7 de diciembre, las cuatro cuentas de demostración iniciaron sesión en HTTPS y SQL Server confirmó los roles esperados en una base aislada. Las claves se incluyeron exclusivamente en la presentación privada. [Registro sin claves](Evidencias/Verificacion-Cuentas.json).
- **Google OAuth — APROBADO.** El 7 de diciembre, se completó el ingreso real por HTTPS con el cliente OAuth de prueba configurado en **Administrar secretos de usuario** de Visual Studio. Identity registró una cuenta vinculada a Google con el único rol **Pasajero** en una base SQL aislada. Se utilizó `https://localhost:7207/signin-google`. [Evidencia del verificador](Evidencias/Google-Identity.json).

### Verificación de los trece módulos

| Módulo | Resultado y alcance | Evidencia |
| --- | --- | --- |
| MOD-01 · Identidad y seguridad | **APROBADO.** Registro, acceso de los cuatro roles, rechazo de credenciales incorrectas y de acceso administrativo como Pasajero. | CP-001 a CP-004 y [cuentas de demostración](Evidencias/Verificacion-Cuentas.json) |
| MOD-02 · Consulta de itinerarios | **APROBADO** para búsqueda, calendario y escala dominical. La aprobación del plan de flota de DP-02 sigue pendiente. | CP-005 a CP-008 y controles de DP-02 y DP-03 |
| MOD-03 · Flota y disponibilidad | **APROBADO.** Siete asientos, rechazo de aeronave indisponible, conflictos de asignación y concurrencia. | CP-009 a CP-013 |
| MOD-04 · Pasajeros | **APROBADO.** Datos obligatorios en servidor y asociación de pasajero y reserva. | PU-08, CP-014, CP-015 y CP-027 |
| MOD-05 · Reservas | **FALLIDO** en atomicidad de cancelación de una reserva pagada por RG-20. Creación, titularidad, expiración, concurrencia y cancelación ordinaria aprobadas. | CP-012, CP-013, CP-015, CP-016, CP-019, DP-07 y [RG-20](Evidencias/VSTest-RG20.png) |
| MOD-06 · Compras y pagos | **APROBADO** para pago simulado aprobado, rechazado y repetido. RG-20 afecta la consistencia de la compra al cancelar una reserva pagada. | CP-017, CP-018 y CP-028 |
| MOD-07 · Check-in | **APROBADO.** Ventana, elegibilidad y registro por tramo verificados. | CP-020 y CP-021 |
| MOD-08 · Comprobantes | **APROBADO.** Factura y check-in persistidos y disponibles al titular. | CP-022 |
| MOD-09 · Counter | **APROBADO.** Counter autenticado reservó para el titular, quien pudo consultar su reserva. | CP-023 y [captura de asistencia](Evidencias/Counter-asistencia.png) |
| MOD-10 · Administración y reportes | **APROBADO.** Gestión de aeronave, reporte de ocupación y alta, consulta, edición y eliminación de una cuenta ficticia. | CP-024, CP-025, ADM-01, ADM-02, ADM-13 y [usuarios](Evidencias/Administracion-Usuarios.png) |
| MOD-11 · Gestión de roles | **APROBADO.** Alta, consulta, edición y eliminación de roles, asignación y revocación, protección de los roles esenciales y restricciones de privilegios. | ADM-03 a ADM-12, [rol asignado](Evidencias/Administracion-Rol-asignado.png) y [roles esenciales](Evidencias/Administracion-Roles-esenciales.png) |
| MOD-12 · Dashboard | **APROBADO.** Indicadores visibles para Administrador y acceso denegado a Pasajero. | CP-004 y [dashboard](Evidencias/Dashboard.png) |
| MOD-13 · Login federado | **APROBADO.** Ingreso real con Google y una cuenta vinculada con el único rol Pasajero. | [Google OAuth](Evidencias/Google-Identity.json) |

### Diagnóstico del primer intento de CRUD de usuarios y roles

El comprobador inicial marcó seis casos fallidos y siete pendientes por dependencia. [Resultado original íntegro](Evidencias/Administracion-Intento-Original.json). El programa reemplazó las excepciones de Playwright por un mensaje genérico. Los dos registros del servidor quedaron vacíos y el intento no guardó trazas HTTP ni una consulta de persistencia por operación. El proceso de PowerShell terminó al comprobar el código de salida de Node. Las operaciones sin resultado concluyente quedan pendientes de verificación funcional.

| Caso | Operación y punto de diagnóstico | Resultado del primer intento |
| --- | --- | --- |
| ADM-01 | Crear un usuario, consultar su registro y verificar el rol Pasajero. El comprobador exigía un único aviso y el layout y la vista de usuarios incluyen el mismo parcial `_Mensajes`. | **FALLIDO** en el comprobador. Se reprodujo el error de selección con dos avisos. El primer intento no aisló el punto exacto de la excepción. |
| ADM-03 | Crear un rol y luego intentar crearlo de nuevo. La vista de roles repite el mismo parcial y el comprobador buscaba un único aviso de creación o rechazo. | **FALLIDO** en el comprobador. Se reprodujo el error de selección con dos avisos. El primer intento no aisló el punto exacto de la excepción. |
| ADM-09 | Intentar asignar Superusuario y Administrador desde una sesión de Administrador. La primera escritura prevista era `POST /Roles/Asignar`. | **FALLIDO** en el comprobador. La API HTTP externa usaba la confianza TLS de Node. El intento carece de código HTTP para determinar si llegó al filtro de autorización o a Identity. |
| ADM-10 | Intentar renombrar y borrar los cuatro roles esenciales. La primera escritura prevista era `POST /Roles/Editar`. | **FALLIDO** en el comprobador. Sin código HTTP ni estado SQL por operación en el registro inicial. |
| ADM-11 | Intentar borrar la cuenta inicial y retirar el rol al propio Superusuario. La primera escritura prevista era `POST /Roles/EliminarUsuario`. | **FALLIDO** en el comprobador. Sin código HTTP ni estado SQL por operación en el registro inicial. |
| ADM-12 | Consultar `/Roles/Usuarios` e intentar `POST /Roles/Crear` desde una sesión de Pasajero. | **FALLIDO** en el comprobador. Sin código HTTP de la denegación en el registro inicial. |

Con un certificado local sintético se reprodujo el rechazo del cliente HTTP de Node antes de recibir respuesta. La revisión externa admite avisos duplicados, emite las solicitudes HTTPS desde la sesión de Edge y conserva métodos, rutas, estados HTTP y una consulta de Identity de solo lectura. La lógica de los controladores, sus filtros de rol y antiforgery, y las vistas permanecen en el árbol evaluado de `cf4d66d`.

### Resultado de la ejecución administrativa corregida

**13 APROBADOS, 0 FALLIDOS, 0 PENDIENTES.** La ejecución del 7 de diciembre usó `AerolineaVIP_Pruebas_Admin_29289e2643` en SQL Server y la base operacional aislada con el mismo nombre. [Verificación por caso](Evidencias/Administracion-Identity.json) · [Traza HTTPS](Evidencias/Administracion-HTTP.json) · [Consultas de solo lectura en SQL Server](Evidencias/Administracion-SQL.json).

La consulta de la primera base confirmó que el usuario `cierreusuario` y el rol `Consulta de prueba` ya se habían creado. La segunda ejecución contó 22 pares de avisos visibles. Esto confirma la duplicación de mensajes en la interfaz y explica por qué exigir un único aviso podía interrumpir ADM-01 y ADM-03 después de que el servidor ya había escrito. La duplicación visual quedó documentada y permanece en la versión congelada. Las excepciones originales de ADM-09 a ADM-12 quedaron sin detalle. Al usar HTTPS desde Edge, las cuatro operaciones comprobaron los controles de acceso previstos sin cambiar la aplicación.

La traza tiene 91 respuestas HTTP y 21 cancelaciones del seguimiento automático de redirecciones. Cada cancelación coincide con el destino de una respuesta 302 de su propio caso. El resultado se verificó con el mensaje de la aplicación, una consulta posterior o el destino de acceso denegado, según el escenario. La consulta final de SQL confirmó los cuatro roles y cuentas iniciales y la ausencia del usuario y el rol temporales.

| Caso | Resultado observado | Estado |
| --- | --- | --- |
| ADM-01 | Identity creó la cuenta ficticia y mostró el rol Pasajero. | **APROBADO** |
| ADM-02 | La nueva consulta devolvió los datos editados con el identificador original. | **APROBADO** |
| ADM-03 | Se creó un único rol y se rechazó la solicitud con nombre duplicado. | **APROBADO** |
| ADM-04 | El rol se consultó con el nombre nuevo y el mismo identificador. | **APROBADO** |
| ADM-05 | El rol adicional quedó asociado al usuario. [Captura](Evidencias/Administracion-Rol-asignado.png). | **APROBADO** |
| ADM-06 | El sistema rechazó borrar el rol mientras tenía un usuario asignado. | **APROBADO** |
| ADM-07 | Se retiró el rol adicional y el usuario conservó Pasajero. | **APROBADO** |
| ADM-08 | El rol sin asignaciones desapareció del listado y de la consulta final SQL. | **APROBADO** |
| ADM-09 | Desde Administrador se rechazaron ambas asignaciones elevadas. La cuenta conservó sus permisos. | **APROBADO** |
| ADM-10 | Se rechazaron el cambio de nombre y la eliminación de cada uno de los cuatro roles esenciales. [Captura](Evidencias/Administracion-Roles-esenciales.png). | **APROBADO** |
| ADM-11 | La cuenta inicial de Superusuario quedó protegida frente a la eliminación y el retiro de su propio rol. | **APROBADO** |
| ADM-12 | El GET y el POST de Pasajero redirigieron a `/Identity/Account/AccessDenied`. La consulta posterior confirmó que no se creó el rol. | **APROBADO** |
| ADM-13 | Tras eliminar al usuario ficticio, su consulta individual devolvió HTTP 404. [Captura](Evidencias/Administracion-Usuarios.png). | **APROBADO** |

### Estado actualizado de los casos académicos

**32 casos:** 32 APROBADOS, 0 FALLIDOS y 0 PENDIENTES. La prueba complementaria RG-20 se informa aparte.

**19 críticos:** 19 APROBADOS, 0 FALLIDOS y 0 PENDIENTES.

| ID | Requisito | Escenario | Prioridad | Datos | Esperado | Resultado obtenido | Estado y evidencia |
| --- | --- | --- | --- | --- | --- | --- | --- |
| CP-001 | RF-001 | Registro válido | Crítica | Correo ficticio nuevo y formulario de registro | Cuenta creada con rol Pasajero | MVC registró la cuenta en SQL Server aislado y asignó únicamente Pasajero, tras rechazar el rol elevado. | **APROBADO** · [Filtro de Identity](Evidencias/resultado-Identity.json) |
| CP-002 | RF-002 | Inicio de sesión válido | Crítica | Cuentas aisladas de los cuatro roles | La sesión abre el área autorizada | Identity admitió credenciales válidas de cada uno de los cuatro roles y abrió el área permitida. | **APROBADO** · [Filtro de Identity](Evidencias/resultado-Identity.json) |
| CP-003 | RF-002, RF-005 | Credenciales incorrectas | Crítica | Cuenta aislada y contraseña incorrecta | Acceso denegado sin detalles sensibles | Identity rechazó las credenciales incorrectas sin revelar información sensible. | **APROBADO** · [Filtro de Identity](Evidencias/resultado-Identity.json) |
| CP-004 | RF-005 | Acceso administrativo indebido | Crítica | Sesión real de Pasajero | Redirección a acceso denegado | La sesión del Pasajero recibió acceso denegado al abrir el dashboard. | **APROBADO** · [Filtro de Identity](Evidencias/resultado-Identity.json) |
| CP-005 | RF-009 | Búsqueda por origen, destino y fecha | Alta | UIO–MEC lunes y miércoles y vuelo en sentido inverso | Coinciden origen, destino y fecha | La búsqueda devolvió el vuelo de lunes UIO–MEC con el origen, destino y fecha indicados. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-006 | RF-011 | Día de operación no válido | Crítica | Ruta UIO–GYE de martes, jueves y sábado | El servidor rechaza el alta y la búsqueda no presenta el vuelo | El alta del miércoles fue rechazada y la búsqueda del día no devolvió vuelos de esa ruta. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-007 | RF-010, RF-012 | Verificación de horarios | Alta | UIO–GYE de 14:00 a 15:00 Ecuador continental | Sentido y hora local correctos | El detalle devolvió UIO–GYE, 14:00–15:00 en Ecuador continental y salida 19:00 UTC. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-008 | RF-013, RF-052 | Viaje a Galápagos con escala | Crítica | AV-01 y cuatro vuelos del domingo con conexión en GYE | Cuatro tramos ordenados en la programación y dos en la ida | Cuatro tramos en orden, ida comercial de dos tramos y siete asientos disponibles. La reserva directa del primer tramo fue rechazada. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-009 | RF-017 | Límite de siete asientos | Crítica | Un Phenom 300E con siete asientos completos | Se conserva un máximo de siete asignaciones | Se persistieron siete asignaciones. La solicitud del asiento 8 fue rechazada. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-010 | RF-018, RF-019 | Asignación de aeronave | Crítica | AV-01 con vuelo previo en el mismo horario | Alta rechazada por conflicto de programación | Guardado rechazado por el conflicto con la operación previa de la misma avioneta. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-011 | RF-020, RF-047 | Aeronave no disponible | Crítica | AV-03 con estado NO_DISPONIBLE | El alta y la venta se rechazan | El alta fue rechazada. El vuelo asociado tampoco apareció como vendible ni admitió reserva. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-012 | RF-021, RF-022 | Asiento ya ocupado | Crítica | Vuelo con asiento 1 ocupado | Segunda asignación rechazada | La segunda petición obtuvo rechazo por indisponibilidad del asiento. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-013 | RF-050 | Solicitudes concurrentes | Crítica | Dos clientes ficticios y solo el asiento 7 libre | Una sola reserva ocupa el asiento | Una solicitud obtuvo el asiento 7. MongoDB también rechazó una inserción duplicada directa en el índice único. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-014 | RF-024 | Datos obligatorios del pasajero | Alta | Pasajero sin apellidos | Error de validación y ninguna asignación nueva | Con apellidos ausentes se obtuvo mensaje de validación y ninguna asignación nueva. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-015 | RF-025, RF-026 | Creación de reserva | Crítica | Vuelo elegible y pasajero ficticio | Código RV, estado pendiente, vigencia y asignación persistidos | Se persistieron un código RV, una reserva pendiente con expiración y una asignación al vuelo. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-016 | RF-027 | Consulta de reservas propias | Alta | Una reserva propia y una ajena en el mismo vuelo | Solo se puede obtener la reserva propia | El titular vio su reserva y la consulta de una reserva ajena devolvió ausencia. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-017 | RF-029, RF-030 | Compra con pago aprobado | Crítica | Reserva elegible y dígitos ficticios 1234 | Pago aprobado, compra pagada y reserva confirmada por USD 450 | Compra pagada por USD 450; pago APROBADO, factura emitida y estados CONFIRMADA en reserva y asignación. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-018 | RF-030 | Pago rechazado | Crítica | Reserva elegible y dígitos ficticios 0000 | Intento rechazado, reserva pendiente y sin comprobante de venta | Pago RECHAZADO para 0000, sin documento de venta y reserva todavía PENDIENTE. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-019 | RF-032 | Cancelación | Alta | Compra por USD 450 con más de 24 horas de anticipación | Asiento liberado, nota de crédito y reembolso simulado de USD 360 | Cancelación persistida, nota de crédito, USD 360 de reembolso y asiento reutilizado. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-020 | RF-035, RF-036 | Check-in válido | Alta | Compra pagada, asiento confirmado y salida dentro de la ventana | Un registro completado que no se sobrescribe | Se persistió un único check-in COMPLETADO. La repetición conservó el registro original. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-021 | RF-035, RF-036 | Check-in no autorizado | Crítica | Reserva ajena o pendiente de pago | Operación denegada y sin cambio de estado | El check-in ajeno y el de reserva pendiente fueron denegados; la asignación ajena quedó sin check-in. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-022 | RF-031, RF-033 | Consulta de comprobante | Alta | Compra aprobada con check-in del titular | Datos de factura y check-in para el titular, acceso ajeno denegado | El controlador obtuvo el comprobante persistido y el check-in para el titular. La consulta ajena devolvió 404. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-023 | RF-038, RF-039 | Asistencia desde Counter | Alta | Counter autenticado y cuenta de cliente en SQL aislado | Titularidad del cliente y registro del actor Counter | Counter autenticado reservó a nombre del cliente y la auditoría identificó al actor Counter. | **APROBADO** · [Filtro de Identity](Evidencias/resultado-Identity.json) |
| CP-024 | RF-043, RF-044 | Gestión administrativa | Alta | Aeronave AV-02 y dos estados de prueba | Solo se conserva el cambio permitido | AV-02 conservó el estado autorizado. Un valor ajeno al catálogo fue rechazado por el servicio. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-025 | RF-045, RF-046 | Reporte de ocupación | Media | MEC–UIO con un asiento confirmado y pago de USD 450 | Una reserva, un asiento ocupado y seis disponibles | La fila del reporte concordó con una reserva, un pasajero, USD 450 y seis asientos disponibles. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-026 | RF-048 | Integridad referencial | Crítica | Identificador ObjectId sin vuelo correspondiente | No se crea reserva ni asignación | El identificador de vuelo inexistente no produjo reserva ni asignación. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-027 | RF-051 | Validación en servidor | Crítica | Formulario protegido, asiento válido y documento omitido | MVC muestra el error y la persistencia queda sin cambios | El POST autenticado sin documento fue rechazado en servidor. No se creó ninguna asignación. | **APROBADO** · [Filtro de Identity](Evidencias/resultado-Identity.json) |
| CP-028 | RF-034 | Solicitud repetida | Crítica | Una reserva con dos envíos del pago aprobado | Una compra, un pago aprobado y una factura | De dos solicitudes de pago, una se aprobó. Una compra, un pago aprobado y una factura quedaron en MongoDB. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-029 | RNF-009 | Diseño adaptable | Alta | Edge en 1440×900, 820×1080 y 390×844 | El flujo es utilizable y los datos esenciales siguen visibles | Inicio, búsqueda, reserva y pantalla de check-in bajo sesión real en tres tamaños. | **APROBADO** · [Navegador autenticado](Evidencias/navegador-autenticado.json) · [captura móvil](Evidencias/CheckIn-Movil.png) |
| CP-030 | RNF-017 | Accesibilidad básica | Media | Interfaz en español y navegador con teclado | Controles con etiquetas y foco alcanzable por teclado | La salida Razor tiene etiquetas asociadas; con teclado se alcanzó un control de enfoque en las tres ventanas de Edge. | **APROBADO** · [Edge público](Evidencias/navegador.json) · [VSTest](Evidencias/VSTest-Casos.png) |
| CP-031 | RNF-013 | Restauración de respaldo | Crítica | Copia BSON de reserva y asignación ficticias en entorno aislado | Se recuperan los datos esperados y su referencia | Se restauraron desde un archivo BSON una reserva y una asignación en otra base MongoDB, conservando campos y referencia. El ejercicio cubre MongoDB. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
| CP-032 | RF-049 | Trazabilidad | Alta | Reserva creada por un actor Counter ficticio mediante servicio real | Evento con actor, fecha, operación, entidad y resultado | Se persistieron actor, fecha, operación RESERVAR, entidad Reserva y resultado APROBADO. | **APROBADO** · [VSTest original](Evidencias/VSTest-Casos.png) |
