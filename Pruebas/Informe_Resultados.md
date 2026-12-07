# Informe de resultados de pruebas

Aerolínea VIP · Grupo 05 · Fase 5 del segundo parcial.

Aplicación evaluada en el commit de cierre de Fase 4 **cf4d66da554a5a72f66e731f6103b18244ba7e07**. Árbol de aplicación **b74f31d63ef5ca99f55737067d2af7f740871a03**.

Final de la ejecución registrado por VSTest: 2026-12-06T20:21:27.9140076-05:00. SDK .NET 9.0.321; ejecución en .NET 9.0.23; xUnit v3 con adaptador VSTest 3.1.5.

## Resultado

- XUnit ejecutó 42 entradas: 36 correctas, 0 fallidas y 6 omitidas. PU-01 a PU-08 se aprobaron, con tres combinaciones en PU-04.
- Los 32 CP tuvieron 26 aprobados por el runner y 6 omitidos. La revisión completa deja 25 APROBADOS y 7 PENDIENTES porque CP-029 necesita el flujo autenticado en navegador.
- De 19 críticos, 14 APROBADOS y 5 PENDIENTES (CP-001, CP-002, CP-003, CP-004 y CP-027). Falta cumplir la condición de validez del instructivo.
- El servicio MongoDB respondió y las pruebas mutaron exclusivamente bases aisladas. SQL Server arrancado en Windows rechazó la conexión del entorno con un error de SChannel; tampoco se dispuso de una cadena SQL aislada autorizada.
- El servidor web redirigió HTTP a HTTPS con 307. El cliente recibió ECONNRESET durante la negociación TLS de Kestrel, por lo que las evidencias visuales se obtuvieron por HTTP local.
- El proyecto de aplicación compiló sin errores. La solución con XUnit compiló con 28 advertencias xUnit1051 sobre el uso de CancellationToken en las pruebas, sin errores.
- [Captura de VSTest](Evidencias/VSTest-Fase5.png) · [listado de casos del runner](Evidencias/VSTest-Casos.png) · [medidas en Edge y resultado del navegador](Evidencias/navegador.json). La captura procede del informe HTML nativo de VSTest. Los originales del runner conservan sus metadatos del host y se guardan localmente.

## Casos del enunciado

Los escenarios, precondiciones y pasos se consultan en la [matriz de casos](Matriz_Casos.md). El commit anterior se aplica a las 32 filas.

| ID | Requisito | Escenario | Prioridad | Datos | Esperado | Obtenido | Estado y evidencia |
| --- | --- | --- | --- | --- | --- | --- | --- |
| CP-001 | RF-001 | Registro válido | Crítica | Correo ficticio nuevo y formulario de registro | Cuenta creada con rol Pasajero | VSTest omitió el escenario. Falta una instancia SQL Server aislada de Identity. | **PENDIENTE** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-002 | RF-002 | Inicio de sesión válido | Crítica | Cuentas aisladas de los cuatro roles | La sesión abre el área autorizada | VSTest omitió los cuatro inicios de sesión. La pantalla de login sí respondió durante la comprobación preliminar. | **PENDIENTE** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-003 | RF-002, RF-005 | Credenciales incorrectas | Crítica | Cuenta aislada y contraseña incorrecta | Acceso denegado sin detalles sensibles | VSTest omitió el escenario porque requiere una cuenta real en SQL Server. | **PENDIENTE** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-004 | RF-005 | Acceso administrativo indebido | Crítica | Sesión real de Pasajero | Redirección a acceso denegado | VSTest omitió la sesión real de Pasajero. PU-07 sí denegó el dashboard según la política MVC. | **PENDIENTE** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-005 | RF-009 | Búsqueda por origen, destino y fecha | Alta | UIO–MEC lunes y miércoles y vuelo en sentido inverso | Coinciden origen, destino y fecha | La búsqueda devolvió el vuelo de lunes UIO–MEC con el origen, destino y fecha indicados. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-006 | RF-011 | Día de operación no válido | Crítica | Ruta UIO–GYE de martes, jueves y sábado | El servidor rechaza el alta y la búsqueda no presenta el vuelo | El alta del miércoles fue rechazada y la búsqueda del día no devolvió vuelos de esa ruta. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-007 | RF-010, RF-012 | Verificación de horarios | Alta | UIO–GYE de 14:00 a 15:00 Ecuador continental | Sentido y hora local correctos | El detalle devolvió UIO–GYE, 14:00–15:00 en Ecuador continental y salida 19:00 UTC. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-008 | RF-013, RF-052 | Viaje a Galápagos con escala | Crítica | AV-01 y cuatro vuelos del domingo con conexión en GYE | Cuatro tramos ordenados en la programación y dos en la ida | Cuatro tramos en orden, ida comercial de dos tramos y siete asientos disponibles. La reserva directa del primer tramo fue rechazada. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-009 | RF-017 | Límite de siete asientos | Crítica | Un Phenom 300E con siete asientos completos | Se conserva un máximo de siete asignaciones | Se persistieron siete asignaciones. La solicitud del asiento 8 fue rechazada. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-010 | RF-018, RF-019 | Asignación de aeronave | Crítica | AV-01 con vuelo previo en el mismo horario | Alta rechazada por conflicto de programación | Guardado rechazado por el conflicto con la operación previa de la misma avioneta. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-011 | RF-020, RF-047 | Aeronave no disponible | Crítica | AV-03 con estado NO_DISPONIBLE | El alta y la venta se rechazan | El alta fue rechazada. El vuelo asociado tampoco apareció como vendible ni admitió reserva. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-012 | RF-021, RF-022 | Asiento ya ocupado | Crítica | Vuelo con asiento 1 ocupado | Segunda asignación rechazada | La segunda petición obtuvo rechazo por indisponibilidad del asiento. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-013 | RF-050 | Solicitudes concurrentes | Crítica | Dos clientes ficticios y solo el asiento 7 libre | Una sola reserva ocupa el asiento | Una solicitud obtuvo el asiento 7. MongoDB también rechazó una inserción duplicada directa en el índice único. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-014 | RF-024 | Datos obligatorios del pasajero | Alta | Pasajero sin apellidos | Error de validación y ninguna asignación nueva | Con apellidos ausentes se obtuvo mensaje de validación y ninguna asignación nueva. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-015 | RF-025, RF-026 | Creación de reserva | Crítica | Vuelo elegible y pasajero ficticio | Código RV, estado pendiente, vigencia y asignación persistidos | Se persistieron un código RV, una reserva pendiente con expiración y una asignación al vuelo. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-016 | RF-027 | Consulta de reservas propias | Alta | Una reserva propia y una ajena en el mismo vuelo | Solo se puede obtener la reserva propia | El titular vio su reserva y la consulta de una reserva ajena devolvió ausencia. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-017 | RF-029, RF-030 | Compra con pago aprobado | Crítica | Reserva elegible y dígitos ficticios 1234 | Pago aprobado, compra pagada y reserva confirmada por USD 450 | Compra pagada por USD 450; pago APROBADO, factura emitida y estados CONFIRMADA en reserva y asignación. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-018 | RF-030 | Pago rechazado | Crítica | Reserva elegible y dígitos ficticios 0000 | Intento rechazado, reserva pendiente y sin comprobante de venta | Pago RECHAZADO para 0000, sin documento de venta y reserva todavía PENDIENTE. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-019 | RF-032 | Cancelación | Alta | Compra por USD 450 con más de 24 horas de anticipación | Asiento liberado, nota de crédito y reembolso simulado de USD 360 | Cancelación persistida, nota de crédito, USD 360 de reembolso y asiento reutilizado. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-020 | RF-035, RF-036 | Check-in válido | Alta | Compra pagada, asiento confirmado y salida dentro de la ventana | Un registro completado que no se sobrescribe | Se persistió un único check-in COMPLETADO. La repetición conservó el registro original. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-021 | RF-035, RF-036 | Check-in no autorizado | Crítica | Reserva ajena o pendiente de pago | Operación denegada y sin cambio de estado | El check-in ajeno y el de reserva pendiente fueron denegados; la asignación ajena quedó sin check-in. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-022 | RF-031, RF-033 | Consulta de comprobante | Alta | Compra aprobada con check-in del titular | Datos de factura y check-in para el titular, acceso ajeno denegado | El controlador obtuvo el comprobante persistido y el check-in para el titular. La consulta ajena devolvió 404. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-023 | RF-038, RF-039 | Asistencia desde Counter | Alta | Counter autenticado y cuenta de cliente en SQL aislado | Titularidad del cliente y registro del actor Counter | VSTest omitió el recorrido autenticado. CP-032 sí confirmó el registro del actor en el servicio real con MongoDB. | **PENDIENTE** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-024 | RF-043, RF-044 | Gestión administrativa | Alta | Aeronave AV-02 y dos estados de prueba | Solo se conserva el cambio permitido | AV-02 conservó el estado autorizado. Un valor ajeno al catálogo fue rechazado por el servicio. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-025 | RF-045, RF-046 | Reporte de ocupación | Media | MEC–UIO con un asiento confirmado y pago de USD 450 | Una reserva, un asiento ocupado y seis disponibles | La fila del reporte concordó con una reserva, un pasajero, USD 450 y seis asientos disponibles. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-026 | RF-048 | Integridad referencial | Crítica | Identificador ObjectId sin vuelo correspondiente | No se crea reserva ni asignación | El identificador de vuelo inexistente no produjo reserva ni asignación. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-027 | RF-051 | Validación en servidor | Crítica | Formulario protegido, asiento válido y documento omitido | MVC muestra el error y la persistencia queda sin cambios | VSTest omitió el POST autenticado. PU-08 verificó la metadata en MVC y CP-014 comprobó el rechazo del alta en el servicio. | **PENDIENTE** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-028 | RF-034 | Solicitud repetida | Crítica | Una reserva con dos envíos del pago aprobado | Una compra, un pago aprobado y una factura | De dos solicitudes de pago, una se aprobó. Una compra, un pago aprobado y una factura quedaron en MongoDB. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-029 | RNF-009 | Diseño adaptable | Alta | Edge en 1440×900, 820×1080 y 390×844 | El flujo es utilizable y los datos esenciales siguen visibles | La parte XUnit y el flujo público en Edge aprobaron en tres tamaños. Falta revisar las pantallas autenticadas de reserva y check-in. | **PENDIENTE** · [VSTest y Edge](Evidencias/navegador.json) |
| CP-030 | RNF-017 | Accesibilidad básica | Media | Interfaz en español y navegador con teclado | Controles con etiquetas y foco alcanzable por teclado | La salida Razor tiene etiquetas asociadas; con teclado se alcanzó un control de enfoque en las tres ventanas de Edge. | **APROBADO** · [VSTest y Edge](Evidencias/navegador.json) |
| CP-031 | RNF-013 | Restauración de respaldo | Crítica | Copia BSON de reserva y asignación ficticias en entorno aislado | Se recuperan los datos esperados y su referencia | Se restauraron desde un archivo BSON una reserva y una asignación en otra base MongoDB, conservando campos y referencia. El ejercicio cubre MongoDB. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |
| CP-032 | RF-049 | Trazabilidad | Alta | Reserva creada por un actor Counter ficticio mediante servicio real | Evento con actor, fecha, operación, entidad y resultado | Se persistieron actor, fecha, operación RESERVAR, entidad Reserva y resultado APROBADO. | **APROBADO** · [Captura de VSTest](Evidencias/VSTest-Fase5.png) |

## Alcance de la restauración

CP-031 recuperó dos documentos operacionales y su relación desde un respaldo BSON en una base de pruebas nueva. La restauración de una base completa de SQL Server y los objetivos de recuperación de DP-14 quedan pendientes.

## Repetir la ejecución

Con .NET SDK 9 y MongoDB, ejecute desde la carpeta de la solución:

```powershell
dotnet restore AerolineaVIP_Core.slnx
dotnet build AerolineaVIP_Core.slnx -c Release --no-restore
dotnet test AerolineaVIP_Core.slnx -c Release --no-build --results-directory TestResults --logger "trx;LogFileName=Fase5.trx" --logger "html;LogFileName=Fase5.html"
```

La prueba utiliza MongoDB local o la conexión de AEROLINEAVIP_MONGO_PRUEBAS. Para habilitar los seis casos de Identity, configure AEROLINEAVIP_SQL_PRUEBAS con una conexión local válida cuyo nombre de base comience por AerolineaVIP_Pruebas_. La aplicación ejecutará las migraciones y las pruebas crearán cuentas ficticias con claves efímeras. En Visual Studio, abra **Prueba → Explorador de pruebas**, seleccione **Ejecutar todas** y capture el resumen junto con los casos críticos omitidos o rechazados.
