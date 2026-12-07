import os
# Pruebas funcionales y de seguridad por HTTP contra la app en ejecución (https://localhost:7207).
# Uso: con la app corriendo y mongosh en el PATH ->  python pruebas/pruebas_http.py
# Crea datos de prueba nuevos mediante la propia app (vuelos de diciembre de 2026, reservas, una cuenta
# "cliente<n>"); no borra datos. Al iniciar marca como CANCELADAS solo las reservas que dejó una
# ejecución anterior de este script en sus vuelos de prueba, para poder repetirlo.
# No sustituye a las pruebas XUnit (segunda entrega).
import urllib.request, urllib.parse, urllib.error, http.cookiejar, ssl, re, html, json, time, subprocess, glob, os, sys
from pathlib import Path

BASE = 'https://localhost:7207'
RAIZ = Path(__file__).resolve().parents[1]
resultados = []
fallos = 0

class Sesion:
    def __init__(self):
        self.jar = http.cookiejar.CookieJar()
        self.op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.jar),
                                              urllib.request.HTTPSHandler(context=ssl._create_unverified_context()))
    def req(self, path, data=None):
        url = path if path.startswith('http') else BASE + path
        try:
            r = self.op.open(url, None if data is None else urllib.parse.urlencode(data).encode(), timeout=30)
            return r.status, r.geturl(), html.unescape(r.read().decode('utf-8', 'replace')), r.headers
        except urllib.error.HTTPError as e:
            return e.code, e.geturl(), html.unescape(e.read().decode('utf-8', 'replace')), e.headers
    def token(self, s):
        return html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', s).group(1))
    def post_form(self, get_path, post_path, data):
        _, _, s, _ = self.req(get_path)
        data = dict(data); data['__RequestVerificationToken'] = self.token(s)
        return self.req(post_path, data)
    def login(self, usuario, clave):
        self.jar.clear()
        st, url, s, _ = self.post_form('/Identity/Account/Login', '/Identity/Account/Login', {'Input.UserName': usuario, 'Input.Password': clave})
        return st == 200 and '/Login' not in url

def check(nombre, ok, detalle=''):
    global fallos
    resultados.append({'prueba': nombre, 'correcto': bool(ok), 'detalle': detalle if not ok else ''})
    print(('OK   ' if ok else 'FALLA') + ' ' + nombre + ('' if ok else ' :: ' + detalle[:300]), flush=True)
    if not ok: fallos += 1

def mongo(js):
    r = subprocess.run(['mongosh', '--quiet', 'AerolineaVIP_MongoBD', '--eval', js], capture_output=True, text=True)
    return r.stdout.strip()

def alerta(s):
    m = re.search(r'class="alert alert-(success|danger)"[^>]*>([^<]+)<', s)
    return m.group(2).strip() if m else ''

def id_reserva(url):
    m = re.search(r'/Reservas/Details/([0-9a-f]{24})', url)
    return m.group(1) if m else None

RUTA_UIO_GYE = '6a0003000000000000000001'
RUTA_GYE_GPS = '6a0003000000000000000005'
RUTA_GPS_GYE = '6a0003000000000000000006'
AV1, AV2, AV3 = '6a0004000000000000000001', '6a0004000000000000000002', '6a0004000000000000000003'
sufijo = str(int(time.time()))[-6:]

def vuelo_id(ruta, fecha, frecuencia):
    return mongo(f'var v=db.vuelos.findOne({{"ruta.rutaId":ObjectId("{ruta}"),fechaOperacion:ISODate("{fecha}T00:00:00Z"),"frecuencia.idSql":{frecuencia}}});print(v?v._id.toString():"")')

# ---------------------------------------------------------------- administración: datos de prueba
admin = Sesion()
check('Login admin01', admin.login('admin01', os.environ['AEROLINEAVIP_CLAVE_ADMIN']))

def crear_vuelo(ruta, fecha, frecuencia, avion):
    existente = vuelo_id(ruta, fecha, frecuencia)
    if existente: return existente, 'existente'
    st, url, s, _ = admin.post_form('/Vuelos/Create', '/Vuelos/Create', {'fechaOperacion': fecha, 'estado': 'PROGRAMADO', 'rutaId': ruta, 'aeronaveId': avion, 'frecuenciaId': frecuencia})
    return vuelo_id(ruta, fecha, frecuencia), (re.search(r'validation-summary-errors[^>]*>.*?<li>([^<]+)', s, re.S) or [None, url])[1]

hoy19, info = crear_vuelo(RUTA_UIO_GYE, '2026-12-01', 3, AV1)
check('CRUD vuelos: crear vuelo hoy 19:00 UIO-GYE (AV-01)', bool(hoy19), info)
jue09, info = crear_vuelo(RUTA_UIO_GYE, '2026-12-03', 4, AV2)
check('CRUD vuelos: crear vuelo jueves 09:00 UIO-GYE (AV-02)', bool(jue09), info)
dom09, info = crear_vuelo(RUTA_UIO_GYE, '2026-12-06', 19, AV3)
dom11, info2 = crear_vuelo(RUTA_GYE_GPS, '2026-12-06', 20, AV3)
check('CRUD vuelos: crear tramos dominicales UIO-GYE y GYE-GPS (AV-03)', bool(dom09 and dom11), info + ' ' + info2)
dom15, info = crear_vuelo(RUTA_GPS_GYE, '2026-12-06', 21, AV2)
check('CRUD vuelos: crear GPS-GYE domingo con AV-02', bool(dom15), info)

# Repetibilidad: libera (marca CANCELADA, no borra) solo las reservas creadas por ejecuciones anteriores de ESTE script
# en los vuelos de prueba. Sus pasajeros tienen documento 17 + 6 dígitos + 0 + dígito.
print(mongo(f'''var vs=[ObjectId("{hoy19}"),ObjectId("{jue09}"),ObjectId("{dom09}"),ObjectId("{dom11}")];
var ps=db.pasajeros.find({{numeroDocumento:/^17[0-9]{{6}}0[0-9]$/}}).toArray().map(p=>p._id);
var rs=db.asignaciones.distinct("reservaId",{{vueloId:{{$in:vs}},pasajeroId:{{$in:ps}},estado:{{$in:["PENDIENTE","CONFIRMADA"]}}}});
db.asignaciones.updateMany({{reservaId:{{$in:rs}}}},{{$set:{{estado:"CANCELADA"}}}});
db.reservas.updateMany({{_id:{{$in:rs}}}},{{$set:{{estado:"CANCELADA"}}}});
print("reservas de prueba anteriores liberadas: "+rs.length)'''))

st, url, s, _ = admin.post_form('/Vuelos/Create', '/Vuelos/Create', {'fechaOperacion': '2026-12-02', 'estado': 'PROGRAMADO', 'rutaId': RUTA_UIO_GYE, 'aeronaveId': AV1, 'frecuenciaId': 3})
check('Regla de frecuencia: vuelo en día que la ruta no opera rechazado', 'no opera' in s or 'frecuencia' in s.lower() and '/Vuelos/Create' in url)

ref_ok = 'IT-PRUEBA-' + sufijo
st, url, s, _ = admin.post_form('/Itinerarios/Create', '/Itinerarios/Create', {'referencia': ref_ok, 'nombre': 'Quito - Galápagos prueba', 'estado': 'ACTIVO', 'tramos[0].vueloId': dom09, 'tramos[1].vueloId': dom11})
itin = mongo(f'var i=db.itinerarios.findOne({{referencia:"{ref_ok}"}});print(i?i._id.toString():"")')
check('DP-10: itinerario UIO-GYE-GPS con misma aeronave y 60 min de conexión se guarda', bool(itin), alerta(s))
st, url, s, _ = admin.post_form('/Itinerarios/Create', '/Itinerarios/Create', {'referencia': 'IT-MAL-' + sufijo, 'nombre': 'Aeronave distinta', 'estado': 'ACTIVO', 'tramos[0].vueloId': dom11, 'tramos[1].vueloId': dom15})
check('DP-10: itinerario con aeronaves distintas rechazado', 'misma aeronave' in s)

st, url, s, _ = admin.req('/Aeronaves/Details/' + AV1)
check('Pantalla 19: detalle de aeronave muestra asignaciones de vuelos', st == 200 and 'Asignaciones de vuelos' in s and '01/12/2026' in s)

# ---------------------------------------------------------------- búsqueda pública
anon = Sesion()
st, url, s, _ = anon.req('/Vuelos?origen=UIO&destino=GYE&fecha=2026-12-01&pasajeros=2')
check('Pantallas 5-6: búsqueda pública con filtros y limpiar filtros', st == 200 and 'Limpiar filtros' in s and hoy19 in s)
st, url, s, _ = anon.req('/Vuelos?origen=UIO&destino=GPS&fecha=2026-12-06')
check('DP-09: búsqueda dominical muestra itinerario con escalas', itin in s and 'Itinerarios con escalas' in s)
st, url, s, _ = anon.req('/Vuelos/Details/' + hoy19)
check('Pantalla 7: disponibilidad de asientos pública', st == 200 and 'Actualizar disponibilidad' in s and '1D' in s)
st, url, s, _ = anon.req('/Reservas/Create?vueloId=' + hoy19)
check('Reservar exige iniciar sesión', '/Login' in url)

# ---------------------------------------------------------------- flujo del pasajero
pas = Sesion()
check('Login pasajero01', pas.login('pasajero01', os.environ['AEROLINEAVIP_CLAVE_PASAJERO']))
pid = mongo(f'var n=0;var ocup=db.asignaciones.find({{vueloId:ObjectId("{hoy19}"),estado:{{$in:["PENDIENTE","CONFIRMADA"]}}}}).toArray().map(a=>a.numeroAsiento);for(var i=1;i<=7;i++)if(ocup.indexOf(i)<0){{n=i;break}};print(n)')
asiento = int(pid or 0)
check('Hay asiento libre en el vuelo de prueba', asiento > 0)
doc1 = '17' + sufijo + '01'
st, url, s, _ = pas.post_form('/Reservas/Create?vueloId=' + hoy19, '/Reservas/Create', {'vueloId': hoy19, 'asiento': asiento, 'numeroDocumento': doc1, 'nombres': 'Ana', 'apellidos': 'Prueba', 'correo': 'ana@example.invalid'})
r1 = id_reserva(url)
check('Pantallas 8-10: reserva creada en estado PENDIENTE', bool(r1) and 'PENDIENTE' in s, alerta(s))

st, url, s, _ = pas.post_form('/Reservas/Create?vueloId=' + hoy19, '/Reservas/Create', {'vueloId': hoy19, 'asiento': asiento, 'numeroDocumento': '17' + sufijo + '09', 'nombres': 'Otro', 'apellidos': 'Pasajero'})
check('Sin sobreventa: el mismo asiento se rechaza al guardar', 'no está disponible' in s or 'ya no' in s, alerta(s))

st, url, s, _ = pas.req('/Reservas/Details/' + r1)
libre = re.search(r'name="asiento" id="asiento".*?<option value="(\d)"', s, re.S)
check('Pantalla 9: formulario "Añadir pasajero" disponible', bool(libre))
doc2 = '17' + sufijo + '02'
st, url, s, _ = pas.post_form('/Reservas/Details/' + r1, '/Reservas/AgregarPasajero', {'id': r1, 'asiento': libre.group(1), 'numeroDocumento': doc2, 'nombres': 'Luis', 'apellidos': 'Prueba'})
check('Pantalla 9: segundo pasajero añadido a la reserva', 'Pasajero añadido' in s and 'Luis Prueba' in s, alerta(s))

st, url, s, _ = pas.post_form('/Reservas/Details/' + r1, '/Reservas/AgregarPasajero', {'id': r1, 'asiento': libre.group(1), 'numeroDocumento': '17' + sufijo + '03', 'nombres': 'X', 'apellidos': 'Y'})
check('Añadir pasajero en asiento ocupado rechazado', 'no está disponible' in s or 'ya no' in s, alerta(s))

st, url, s, _ = pas.post_form('/Reservas/Pago/' + r1, '/Reservas/Pago', {'id': r1, 'titular': 'Ana Prueba', 'ultimosCuatro': '0000'})
check('DP-06: pago simulado terminado en 0000 rechazado', 'rechazado' in s and 'PENDIENTE' in s, alerta(s))
st, url, s, _ = pas.post_form('/Reservas/Pago/' + r1, '/Reservas/Pago', {'id': r1, 'titular': 'Ana Prueba', 'ultimosCuatro': '4242'})
check('Pantallas 11-12: pago simulado aprobado confirma la reserva', 'Compra confirmada' in s and 'CONFIRMADA' in s, alerta(s))
guardado = mongo(f'var c=db.compras.findOne({{reservaId:ObjectId("{r1}"),estado:"PAGADA"}});print(JSON.stringify(c.pagos.map(p=>Object.keys(p))))')
check('Pago no almacena tarjeta completa ni código de seguridad', 'ultimosCuatroDigitos' in guardado and 'cvv' not in guardado.lower() and 'numeroTarjeta' not in guardado, guardado)
importe = mongo(f'print(db.compras.findOne({{reservaId:ObjectId("{r1}"),estado:"PAGADA"}}).importe.toString())')
check('DP-04: importe de compra = suma de tramos de 2 pasajeros calculada en servidor', importe in ('900', '900.00', '900.0'), importe)

st, url, s, _ = pas.req('/Reservas/Comprobante/' + r1)
check('Pantalla 16 / DP-05: comprobante con factura ACAD secuencial, confirmación y emisor', st == 200 and re.search(r'ACAD-\d{6}', s) is not None and 'CONF-RV-' in s and 'Ana' in s and 'Luis' in s)

st, url, s, _ = pas.post_form('/Reservas/Details/' + r1, '/Reservas/CheckIn', {'id': r1})
check('Pantalla 15: check-in dentro de la ventana 24 h - 1 h', 'Check-in completado' in s, alerta(s))
st, url, s, _ = pas.post_form('/Reservas/Details/' + r1, '/Reservas/Cancelar', {'id': r1})
check('Cancelación rechazada después del check-in', 'check-in completado' in s, alerta(s))

st, url, s, _ = pas.post_form('/Reservas/Details/' + r1, '/Reservas/AnularCheckIn', {'id': r1, 'asignacionId': '0' * 24})
check('Pasajero no puede anular check-in (solo personal)', 'AccessDenied' in url or st == 403)

# ---------------------------------------------------------------- DP-08 cancelación pagada con 80 %
st, url, s, _ = pas.post_form('/Reservas/Create?vueloId=' + jue09, '/Reservas/Create', {'vueloId': jue09, 'asiento': 7, 'numeroDocumento': doc1, 'nombres': 'Ana', 'apellidos': 'Prueba'})
r2 = id_reserva(url)
if not r2:
    st, url, s, _ = pas.post_form('/Reservas/Create?vueloId=' + jue09, '/Reservas/Create', {'vueloId': jue09, 'asiento': 6, 'numeroDocumento': doc1, 'nombres': 'Ana', 'apellidos': 'Prueba'})
    r2 = id_reserva(url)
check('Reserva para el jueves creada', bool(r2), alerta(s))
pas.post_form('/Reservas/Pago/' + r2, '/Reservas/Pago', {'id': r2, 'titular': 'Ana', 'ultimosCuatro': '1111'})
st, url, s, _ = pas.post_form('/Reservas/Details/' + r2, '/Reservas/Cancelar', {'id': r2})
check('Pantalla 14 / DP-08: cancelación pagada con reembolso simulado del 80 %', 'Reembolso exclusivamente simulado: USD 360.00' in s, alerta(s))
nc = mongo(f'var c=db.compras.findOne({{reservaId:ObjectId("{r2}")}});print(c.estado+" "+c.comprobantes.map(x=>x.tipo+":"+x.estado).join(","))')
check('DP-05: nota de crédito emitida y comprobantes anulados', nc.startswith('ANULADA') and 'NOTA_CREDITO:EMITIDO' in nc, nc)
libres = mongo(f'print(db.asignaciones.countDocuments({{reservaId:ObjectId("{r2}"),estado:"CANCELADA"}}))')
check('Asientos liberados al cancelar', libres == '1', libres)

# ---------------------------------------------------------------- DP-09 itinerario dominical
st, url, s, _ = pas.post_form('/Reservas/Create?vueloId=' + dom09, '/Reservas/Create', {'vueloId': dom09, 'asiento': 1, 'numeroDocumento': doc1, 'nombres': 'Ana', 'apellidos': 'Prueba'})
check('DP-09: tramo dominical aislado no se vende', 'itinerario completo' in s, alerta(s))
st, url, s, _ = pas.req('/Reservas/CreateItinerario?itinerarioId=' + itin)
asiento_it = re.search(r'name="asiento" id="asiento".*?<option value="(\d)"', s, re.S)
st, url, s, _ = pas.post_form('/Reservas/CreateItinerario?itinerarioId=' + itin, '/Reservas/CreateItinerario', {'itinerarioId': itin, 'asiento': asiento_it.group(1), 'numeroDocumento': doc1, 'nombres': 'Ana', 'apellidos': 'Prueba'})
r3 = id_reserva(url)
tramos = mongo(f'print(db.asignaciones.countDocuments({{reservaId:ObjectId("{r3}")}}))') if r3 else '0'
check('DP-09: reserva de itinerario crea una asignación por tramo con el mismo asiento', r3 and tramos == '2', alerta(s) + ' tramos=' + tramos)
st, url, s, _ = pas.post_form('/Reservas/Details/' + r3, '/Reservas/Cancelar', {'id': r3})
check('Cancelación de reserva pendiente sin costo (itinerario completo)', 'sin costo' in s, alerta(s))

# ---------------------------------------------------------------- filtros de consulta
st, url, s, _ = pas.req('/Reservas?estado=CONFIRMADA')
check('Pantalla 13: filtro por estado', st == 200 and 'Mis reservas' in s and 'CANCELADA</span>' not in s)

# ---------------------------------------------------------------- Counter
cnt = Sesion()
check('Login counter01', cnt.login('counter01', os.environ['AEROLINEAVIP_CLAVE_COUNTER']))
st, url, s, _ = cnt.req('/Reservas?documento=' + doc2)
check('DP-12: Counter localiza la reserva por documento del pasajero', r1 in s)
asig = mongo(f'print(db.asignaciones.findOne({{reservaId:ObjectId("{r1}"),"checkIn.estado":"COMPLETADO"}})._id.toString())')
st, url, s, _ = cnt.post_form('/Reservas/Details/' + r1, '/Reservas/AnularCheckIn', {'id': r1, 'asignacionId': asig})
check('DP-12: Counter anula un check-in registrado por error', 'Check-in anulado' in s, alerta(s))
st, url, s, _ = cnt.post_form('/Reservas/Details/' + r1, '/Reservas/CheckIn', {'id': r1})
check('Check-in se puede repetir después de la anulación', 'Check-in completado' in s, alerta(s))

st, url, s, _ = cnt.post_form('/Reservas/Create?vueloId=' + jue09, '/Reservas/Create', {'vueloId': jue09, 'cliente': 'admin01', 'asiento': 5, 'numeroDocumento': '17' + sufijo + '05', 'nombres': 'Rosa', 'apellidos': 'Asistida'})
check('DP-13: Counter no puede reservar a nombre de personal interno', 'cuenta de cliente' in s, alerta(s))
libre_jue = int(mongo(f'var ocup=db.asignaciones.find({{vueloId:ObjectId("{jue09}"),estado:{{$in:["PENDIENTE","CONFIRMADA"]}}}}).toArray().map(a=>a.numeroAsiento);for(var i=1;i<=7;i++)if(ocup.indexOf(i)<0){{print(i);break}}') or 0)
st, url, s, _ = cnt.post_form('/Reservas/Create?vueloId=' + jue09, '/Reservas/Create', {'vueloId': jue09, 'cliente': 'pasajero01', 'asiento': libre_jue, 'numeroDocumento': '17' + sufijo + '05', 'nombres': 'Rosa', 'apellidos': 'Asistida'})
r4 = id_reserva(url)
titular = mongo(f'print(db.reservas.findOne({{_id:ObjectId("{r4}")}}).usuarioId)') if r4 else ''
check('DP-13: reserva asistida queda a nombre del cliente', bool(r4) and titular != '' , alerta(s))
st, url, s, _ = pas.req('/Reservas/Details/' + r4)
check('DP-13: el cliente ve la reserva asistida en su cuenta', st == 200 and 'Rosa Asistida' in s)
st, url, s, _ = cnt.post_form('/Reservas/Pago/' + r4, '/Reservas/Pago', {'id': r4, 'titular': 'Rosa', 'ultimosCuatro': '5555'})
check('DP-13: Counter registra el pago simulado por el cliente', 'Compra confirmada' in s, alerta(s))
st, url, s, _ = cnt.post_form('/Reservas/Details/' + r4, '/Reservas/Cancelar', {'id': r4})
check('DP-08/13: Counter no cancela reservas pagadas', 'solamente puede cancelar reservas pendientes' in s, alerta(s))
st, url, s, _ = cnt.req('/Pasajeros/Create')
check('DP-13: Counter puede registrar pasajeros', st == 200 and 'AccessDenied' not in url)
st, url, s, _ = cnt.req('/Pasajeros/Delete/' + '6a0006000000000000000001')
check('Counter no puede eliminar pasajeros', 'AccessDenied' in url)
for ruta in ['/Dashboard', '/Dashboard/Reportes', '/Aeronaves', '/Vuelos/Create', '/Roles', '/Roles/Usuarios', '/Rutas/Create']:
    st, url, s, _ = cnt.req(ruta)
    check('Counter sin acceso a ' + ruta, 'AccessDenied' in url)

# ---------------------------------------------------------------- aislamiento entre clientes
otro = Sesion()
usuario = 'cliente' + sufijo
st, url, s, _ = otro.post_form('/Identity/Account/Register', '/Identity/Account/Register', {'Input.UserName': usuario, 'Input.Email': usuario + '@example.invalid', 'Input.Password': 'Prueba#2026', 'Input.ConfirmPassword': 'Prueba#2026', 'Input.Rol': 'Pasajero'})
check('Registro público como Pasajero', st == 200 and '/Register' not in url)
st, url, s, _ = otro.req('/Reservas/Details/' + r1)
check('Un cliente no ve reservas de otro (404)', st == 404)
st, url, s, _ = otro.post_form('/Reservas', '/Reservas/Cancelar', {'id': r4})
check('Un cliente no cancela reservas de otro', 'no admite cancelación' in s or st == 404, alerta(s))
for ruta in ['/Pasajeros', '/Dashboard', '/Aeronaves', '/Roles']:
    st, url, s, _ = otro.req(ruta)
    check('Pasajero sin acceso a ' + ruta, 'AccessDenied' in url)

# ---------------------------------------------------------------- recuperación de acceso
carpeta = RAIZ / 'AerolineaVIP_Core' / 'App_Data' / 'CorreosSimulados'
antes = set(glob.glob(str(carpeta / '*.html')))
rec = Sesion()
st, url, s, _ = rec.post_form('/Identity/Account/ForgotPassword', '/Identity/Account/ForgotPassword', {'Input.Email': usuario})
nuevos = sorted(set(glob.glob(str(carpeta / '*.html'))) - antes)
check('Pantalla 4: solicitud de recuperación por usuario genera correo simulado', 'ForgotPasswordConfirmation' in url and len(nuevos) == 1)
if nuevos:
    enlace = html.unescape(re.search(r"href='([^']+)'", Path(nuevos[0]).read_text(encoding='utf-8')).group(1))
    st, url, s, _ = rec.req(enlace)
    data = {'Input.Code': re.search(r'name="Input.Code"[^>]*value="([^"]+)"', s).group(1), 'Input.Email': usuario + '@example.invalid', 'Input.Password': 'Nueva#2026', 'Input.ConfirmPassword': 'Nueva#2026', '__RequestVerificationToken': rec.token(s)}
    st, url, s, _ = rec.req(enlace.split('?')[0], data)
    check('Pantalla 4: restablecimiento de contraseña con el enlace', 'ResetPasswordConfirmation' in url)
    check('Login con la nueva contraseña', rec.login(usuario, 'Nueva#2026'))

# ---------------------------------------------------------------- dashboard y reportes
for agr in ['ruta', 'vuelo', 'estado', 'dia', 'invalido']:
    st, url, s, _ = admin.req(f'/Dashboard/Reportes?desde=2026-11-01&hasta=2026-12-31&agrupacion={agr}')
    check('Pantalla 21: reporte agrupado por ' + agr, st == 200 and 'Consultas y reportes administrativos' in s)
st, url, s, h = admin.req('/Dashboard/ExportarCsv?desde=2026-11-01&hasta=2026-12-31&agrupacion=ruta')
check('Pantalla 21: exportación CSV', st == 200 and 'text/csv' in h.get('Content-Type', '') and 'Grupo;Reservas' in s)
st, url, s, _ = admin.req('/Dashboard?desde=2026-11-01&hasta=2026-12-31&estado=PAGADA')
check('Pantalla 17: dashboard con filtros de fecha y estado', st == 200 and 'Ventas pagadas' in s and 'Dashboard administrativo' in s)
st, url, s, _ = admin.req('/Reservas?documento=' + doc1)
check('Pantalla 20: administrador consulta reservas por documento', r1 in s and r2 in s)

# ---------------------------------------------------------------- CRUD catálogos y emisor (punto 7)
st, url, s, _ = admin.req('/Catalogos?tipo=EstadoReserva')
check('CRUD catálogos: listado filtrado por tipo', st == 200 and 'PENDIENTE' in s and 'CONFIRMADA' in s)
codigo = 'PRUEBA_' + sufijo
st, url, s, _ = admin.post_form('/Catalogos/Create', '/Catalogos/Create', {'tipo': 'TipoDocumentoIdentidad', 'codigo': codigo, 'descripcion': 'Documento de prueba', 'activo': 'true'})
cat_id = mongo(f'var c=db.catalogos.findOne({{tipo:"TipoDocumentoIdentidad",codigo:"{codigo}"}});print(c?c._id.toString():"")')
check('CRUD catálogos: crear código extensible', bool(cat_id), alerta(s))
st, url, s, _ = admin.post_form('/Catalogos/Edit/' + cat_id, '/Catalogos/Edit/' + cat_id, {'_id': cat_id, 'tipo': 'TipoDocumentoIdentidad', 'codigo': 'HACKEADO', 'descripcion': 'Documento editado', 'activo': 'false'})
editado = mongo(f'var c=db.catalogos.findOne({{_id:ObjectId("{cat_id}")}});print(c.codigo+"|"+c.descripcion+"|"+c.activo)')
check('CRUD catálogos: editar descripción sin permitir cambiar el código', editado == codigo + '|Documento editado|false', editado)
st, url, s, _ = admin.post_form('/Catalogos/Delete/' + cat_id, '/Catalogos/Delete/' + cat_id, {})
check('CRUD catálogos: eliminar código no utilizado', mongo(f'print(db.catalogos.countDocuments({{_id:ObjectId("{cat_id}")}}))') == '0')
st, url, s, _ = admin.post_form('/Catalogos/Create', '/Catalogos/Create', {'tipo': 'EstadoReserva', 'codigo': 'INVENTADO', 'descripcion': 'x', 'activo': 'true'})
check('CRUD catálogos: no se crean estados del sistema (formulario manipulado)', 'Solo se agregan' in s and mongo('print(db.catalogos.countDocuments({codigo:"INVENTADO"}))') == '0')
pend = mongo('print(db.catalogos.findOne({tipo:"EstadoReserva",codigo:"PENDIENTE"})._id.toString())')
st, url, s, _ = admin.post_form('/Catalogos/Delete/' + pend, '/Catalogos/Delete/' + pend, {})
check('CRUD catálogos: los estados del sistema no se eliminan', 'no se eliminan' in s and mongo(f'print(db.catalogos.countDocuments({{_id:ObjectId("{pend}")}}))') == '1')
cedula = mongo('print(db.catalogos.findOne({tipo:"TipoDocumentoIdentidad",codigo:"CEDULA"})._id.toString())')
st, url, s, _ = admin.post_form('/Catalogos/Delete/' + cedula, '/Catalogos/Delete/' + cedula, {})
check('CRUD catálogos: tipo de documento en uso no se elimina', 'registrado en pasajeros' in s)

original = json.loads(mongo('print(JSON.stringify(db.datosEmisor.findOne()))'))
emi_id = mongo('print(db.datosEmisor.findOne()._id.toString())')
datos = {'_id': emi_id, 'nombreComercial': original['nombreComercial'], 'identificacion': original['identificacion'], 'direccion': original['direccion'],
         'telefono': '022999999', 'correo': original.get('correo') or '', 'leyendaComprobante': original['leyendaComprobante']}
st, url, s, _ = admin.post_form('/DatosEmisor/Edit', '/DatosEmisor/Edit', datos)
check('Datos del emisor: edición guardada', '022999999' in s and 'Datos del emisor guardados' in s, alerta(s))
st, url, s, _ = pas.req('/Reservas/Comprobante/' + r1)
check('Datos del emisor: el comprobante muestra los datos editados', '022999999' in s)
datos['telefono'] = original.get('telefono') or ''
admin.post_form('/DatosEmisor/Edit', '/DatosEmisor/Edit', datos)
check('Datos del emisor: valor original restaurado', mongo('var t=db.datosEmisor.findOne().telefono;print(t===null?"null":t)') == (original.get('telefono') or 'null'))
st, url, s, _ = cnt.req('/Catalogos')
check('Counter sin acceso a /Catalogos', 'AccessDenied' in url)
st, url, s, _ = cnt.req('/DatosEmisor/Edit')
check('Counter sin acceso a /DatosEmisor/Edit', 'AccessDenied' in url)

# ---------------------------------------------------------------- errores sin detalles internos
st, url, s, _ = pas.req('/Reservas/Details/no-es-un-id')
check('Id inválido responde 404 sin detalles técnicos', st == 404 and 'Exception' not in s and 'Mongo' not in s)

(RAIZ / '.tmp').mkdir(exist_ok=True)
(RAIZ / '.tmp' / 'resultado-finalizacion.json').write_text(json.dumps({'fecha': time.strftime('%Y-%m-%d %H:%M'), 'total': len(resultados), 'fallos': fallos, 'pruebas': resultados}, ensure_ascii=False, indent=2), encoding='utf-8')
print(f'\nTOTAL {len(resultados)} · FALLOS {fallos}')
