# Matriz de casos de prueba

Aerolínea VIP · Grupo 05 · Segunda Entrega del Segundo Parcial. Casos del enunciado corregido §13.7 y datos §13.7.1. Se aplica la prioridad del instructivo de la segunda entrega, que marca CP-001 como crítica.

| ID | Requisito | Escenario | Prioridad | Precondición y datos | Pasos | Resultado esperado |
| --- | --- | --- | --- | --- | --- | --- |
| CP-001 | RF-001 | Registro válido | Crítica | Correo ficticio nuevo y formulario de registro | Registrar una cuenta con campos válidos y comprobar el rol asignado | Cuenta creada con rol Pasajero |
| CP-002 | RF-002 | Inicio de sesión válido | Crítica | Cuentas aisladas de los cuatro roles | Enviar credenciales válidas y abrir el área de cada perfil | La sesión abre el área autorizada |
| CP-003 | RF-002, RF-005 | Credenciales incorrectas | Crítica | Cuenta aislada y contraseña incorrecta | Intentar inicio de sesión y abrir una operación protegida | Acceso denegado sin detalles sensibles |
| CP-004 | RF-005 | Acceso administrativo indebido | Crítica | Sesión real de Pasajero | Abrir el dashboard por URL directa | Redirección a acceso denegado |
| CP-005 | RF-009 | Búsqueda por origen, destino y fecha | Alta | UIO–MEC lunes y miércoles y vuelo en sentido inverso | Buscar UIO–MEC en la fecha del lunes | Coinciden origen, destino y fecha |
| CP-006 | RF-011 | Día de operación no válido | Crítica | Ruta UIO–GYE de martes, jueves y sábado | Intentar programarla y encontrarla el miércoles | El servidor rechaza el alta y la búsqueda no presenta el vuelo |
| CP-007 | RF-010, RF-012 | Verificación de horarios | Alta | UIO–GYE de 14:00 a 15:00 Ecuador continental | Consultar el detalle del vuelo | Sentido y hora local correctos |
| CP-008 | RF-013, RF-052 | Viaje a Galápagos con escala | Crítica | AV-01 y cuatro vuelos del domingo con conexión en GYE | Consultar la programación y seleccionar la ida UIO–GPS | Cuatro tramos ordenados en la programación y dos en la ida |
| CP-009 | RF-017 | Límite de siete asientos | Crítica | Un Phenom 300E con siete asientos completos | Solicitar un octavo asiento | Se conserva un máximo de siete asignaciones |
| CP-010 | RF-018, RF-019 | Asignación de aeronave | Crítica | AV-01 con vuelo previo en el mismo horario | Programar otro vuelo simultáneo en la misma aeronave | Alta rechazada por conflicto de programación |
| CP-011 | RF-020, RF-047 | Aeronave no disponible | Crítica | AV-03 con estado NO_DISPONIBLE | Intentar programarla y vender un vuelo asignado a ella | El alta y la venta se rechazan |
| CP-012 | RF-021, RF-022 | Asiento ya ocupado | Crítica | Vuelo con asiento 1 ocupado | Intentar adquirir el mismo asiento con otro pasajero | Segunda asignación rechazada |
| CP-013 | RF-050 | Solicitudes concurrentes | Crítica | Dos clientes ficticios y solo el asiento 7 libre | Enviar ambas solicitudes y comprobar el índice único | Una sola reserva ocupa el asiento |
| CP-014 | RF-024 | Datos obligatorios del pasajero | Alta | Pasajero sin apellidos | Intentar confirmar el registro en la reserva | Error de validación y ninguna asignación nueva |
| CP-015 | RF-025, RF-026 | Creación de reserva | Crítica | Vuelo elegible y pasajero ficticio | Seleccionar el asiento y confirmar | Código RV, estado pendiente, vigencia y asignación persistidos |
| CP-016 | RF-027 | Consulta de reservas propias | Alta | Una reserva propia y una ajena en el mismo vuelo | Listar y consultar con la identidad del primer titular | Solo se puede obtener la reserva propia |
| CP-017 | RF-029, RF-030 | Compra con pago aprobado | Crítica | Reserva elegible y dígitos ficticios 1234 | Pagar y consultar reserva, compra, asignaciones y comprobantes | Pago aprobado, compra pagada y reserva confirmada por USD 450 |
| CP-018 | RF-030 | Pago rechazado | Crítica | Reserva elegible y dígitos ficticios 0000 | Pagar y consultar los estados | Intento rechazado, reserva pendiente y sin comprobante de venta |
| CP-019 | RF-032 | Cancelación | Alta | Compra por USD 450 con más de 24 horas de anticipación | Cancelar y volver a solicitar el asiento | Asiento liberado, nota de crédito y reembolso simulado de USD 360 |
| CP-020 | RF-035, RF-036 | Check-in válido | Alta | Compra pagada, asiento confirmado y salida dentro de la ventana | Registrar check-in y repetir la solicitud | Un registro completado que no se sobrescribe |
| CP-021 | RF-035, RF-036 | Check-in no autorizado | Crítica | Reserva ajena o pendiente de pago | Intentar registrar check-in | Operación denegada y sin cambio de estado |
| CP-022 | RF-031, RF-033 | Consulta de comprobante | Alta | Compra aprobada con check-in del titular | Consultar como titular y como otro usuario | Datos de factura y check-in para el titular, acceso ajeno denegado |
| CP-023 | RF-038, RF-039 | Asistencia desde Counter | Alta | Counter autenticado y cuenta de cliente en SQL aislado | Reservar para el cliente y consultar la auditoría | Titularidad del cliente y registro del actor Counter |
| CP-024 | RF-043, RF-044 | Gestión administrativa | Alta | Aeronave AV-02 y dos estados de prueba | Guardar un estado permitido y enviar un estado ajeno al catálogo | Solo se conserva el cambio permitido |
| CP-025 | RF-045, RF-046 | Reporte de ocupación | Media | MEC–UIO con un asiento confirmado y pago de USD 450 | Comparar reporte agrupado y detalle del vuelo con MongoDB | Una reserva, un asiento ocupado y seis disponibles |
| CP-026 | RF-048 | Integridad referencial | Crítica | Identificador ObjectId sin vuelo correspondiente | Intentar reservar y consultar persistencia | No se crea reserva ni asignación |
| CP-027 | RF-051 | Validación en servidor | Crítica | Formulario protegido, asiento válido y documento omitido | Enviar POST directamente con antifalsificación válida | MVC muestra el error y la persistencia queda sin cambios |
| CP-028 | RF-034 | Solicitud repetida | Crítica | Una reserva con dos envíos del pago aprobado | Enviar el pago al mismo tiempo y revisar la compra | Una compra, un pago aprobado y una factura |
| CP-029 | RNF-009 | Diseño adaptable | Alta | Edge en 1440×900, 820×1080 y 390×844 | Usar formularios y navegación en los tres tamaños | El flujo es utilizable y los datos esenciales siguen visibles |
| CP-030 | RNF-017 | Accesibilidad básica | Media | Interfaz en español y navegador con teclado | Revisar foco, etiquetas y controles principales | Controles con etiquetas y foco alcanzable por teclado |
| CP-031 | RNF-013 | Restauración de respaldo | Crítica | Copia BSON de reserva y asignación ficticias en entorno aislado | Restaurar los documentos en una base nueva y compararlos | Se recuperan los datos esperados y su referencia |
| CP-032 | RF-049 | Trazabilidad | Alta | Reserva creada por un actor Counter ficticio mediante servicio real | Consultar el evento persistido | Evento con actor, fecha, operación, entidad y resultado |

## Pruebas unitarias conceptuales

| ID | Regla comprobada |
| --- | --- |
| PU-01 | Capacidad máxima de siete asientos de una aeronave |
| PU-02 | Fecha compatible con el día de operación de la ruta |
| PU-03 | Continuidad aeroportuaria entre tramos |
| PU-04 | Existencia del asiento en la distribución autorizada |
| PU-05 | Transiciones de reserva permitidas por el modelo |
| PU-06 | Un pago rechazado no vuelve pagada una compra |
| PU-07 | El permiso de dashboard depende del rol |
| PU-08 | MVC aplica los campos obligatorios y el formato de correo definidos en Pasajero.Metadata |


## Verificaciones complementarias sobre la aplicación congelada

Estas verificaciones amplían la evidencia de las políticas del grupo. Los identificadores DP y RG conservan su significado en las fichas originales y no reemplazan los 32 casos académicos.

| Decisión | Datos y operación | Resultado esperado |
| --- | --- | --- |
| DP-02 / RG-03 a RG-05 | Escenario hipotético con AV-01, UIO–GYE martes a las 09:00 y otro UIO–GYE a las 14:00 sin regreso | El segundo vuelo se rechaza porque la aeronave permanece en GYE |
| DP-03 / RG-06 y RG-07 | Regreso GYE–UIO con 59 o 60 minutos, más salida del siguiente día desde UIO | Rechazar 59 minutos y salida sin enlace. Aceptar 60 minutos y el calendario enlazado |
| DP-07 / RG-16 a RG-18 | Reserva pendiente en MongoDB aislado, con vencimiento adelantado para activar la consulta | Aplicar el límite de vigencia, pasar la reserva a EXPIRADA, liberar el asiento e impedir el pago |
| DP-08 / RG-21 | Pago aprobado y cancelación aérea. Solicitud del titular y luego del administrador | Solo el administrador procesa el 100 %, reversa el pago, emite nota de crédito y libera el asiento |
| DP-08 / RG-20 | Reserva pagada y escritura de asignación rechazada en la base aislada | La cancelación es atómica. El rechazo conserva la reserva y asignación confirmadas y la compra pagada |
| MOD-01 · Credenciales de demostración | Inicio por HTTPS con superusuario, admin01, counter01 y pasajero01. Consulta de los roles en SQL Server aislado | Las cuatro cuentas ingresan con su rol esperado. [Evidencia sin claves](Evidencias/Verificacion-Cuentas.json) |
| MOD-13 · Google OAuth | Inicio de sesión real por HTTPS con el almacén de secretos de Visual Studio y callback `/signin-google` | Identity vincula la cuenta externa y le asigna únicamente Pasajero. [Evidencia](Evidencias/Google-Identity.json) |
| MOD-10 · ADM-01, ADM-02 y ADM-13 | Crear, editar y eliminar una cuenta ficticia en Identity aislado | Consultar la cuenta con su rol y cambios. Tras eliminarla, su consulta individual devuelve 404 |
| MOD-11 · ADM-03 a ADM-08 | Crear, consultar, renombrar, asignar, retirar y eliminar un rol adicional | Rechazar el nombre duplicado y la eliminación con usuarios asignados. Eliminar el rol una vez retirado |
| MOD-10 y MOD-11 · ADM-09 a ADM-12 | Solicitudes con sesiones de Administrador, Superusuario y Pasajero | Rechazar la escalada de rol, proteger los roles y cuentas esenciales y denegar las operaciones administrativas de Pasajero |


El resultado consolidado está en el [informe de resultados](Informe_Resultados.md). Se contabiliza cada CP una sola vez. El [primer intento administrativo](Evidencias/Administracion-Intento-Original.json) se conserva como verificación complementaria.
