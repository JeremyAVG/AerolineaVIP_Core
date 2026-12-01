using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP_Core.Controllers;

[Authorize(Roles = RolesSistema.Pasajero + "," + RolesSistema.PersonalInterno)]
public class ReservasController(ReservasService reservas, VuelosService vuelos, CuentaService cuentas) : Controller
{
    private string Titular => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool Personal => User.IsInRole(RolesSistema.Superusuario) || User.IsInRole(RolesSistema.Administrador) || User.IsInRole(RolesSistema.Counter);
    private bool Administrador => User.IsInRole(RolesSistema.Superusuario) || User.IsInRole(RolesSistema.Administrador);

    // Pantallas 13 y 20: consulta de reservas con filtros (el personal ve todas; el pasajero solo las suyas)
    public async Task<IActionResult> Index(string? estado, DateTime? desde, DateTime? hasta, string? codigo, string? documento)
    {
        ViewBag.Estado = estado; ViewBag.Desde = desde?.ToString("yyyy-MM-dd"); ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");
        ViewBag.Codigo = codigo; ViewBag.Documento = documento; ViewBag.Personal = Personal;
        return View(await reservas.ListarAsync(Titular, Personal, estado, desde, hasta, codigo, Personal ? documento : null));
    }

    // DP-13: el personal reserva por un cliente existente (cuenta con rol Pasajero); el pasajero reserva para sí mismo
    private async Task<(string? Id, string? Error)> ResolverTitularAsync(string? cliente)
    {
        if (!Personal) return (Titular, null);
        var usuario = await cuentas.BuscarClienteAsync(cliente);
        return usuario == null ? (null, "Indique el correo o usuario de una cuenta de cliente (rol Pasajero) existente.") : (usuario.Id, null);
    }

    public async Task<IActionResult> Create(string vueloId)
    {
        var vuelo = await vuelos.ObtenerDetalleAsync(vueloId);
        if (vuelo == null) return NotFound();
        ViewBag.Personal = Personal;
        return View(vuelo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Required] string vueloId, [Range(1, 7)] int asiento, [Required, StringLength(20, MinimumLength = 5)] string documento,
        [Required, StringLength(80)] string nombres, [Required, StringLength(80)] string apellidos, [EmailAddress] string? correo, string? cliente)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revise asiento, documento, nombres, apellidos y correo.";
            return RedirectToAction(nameof(Create), new { vueloId });
        }
        var (titular, error) = await ResolverTitularAsync(cliente);
        if (titular == null) { TempData["Error"] = error; return RedirectToAction(nameof(Create), new { vueloId }); }
        var resultado = await reservas.CrearAsync(titular, vueloId, asiento, documento, nombres, apellidos, correo);
        TempData[resultado.Id == null ? "Error" : "Exito"] = resultado.Mensaje;
        return resultado.Id == null ? RedirectToAction(nameof(Create), new { vueloId }) : RedirectToAction(nameof(Details), new { id = resultado.Id });
    }

    // DP-09: selección de asiento para un itinerario completo con escalas
    public async Task<IActionResult> CreateItinerario(string itinerarioId)
    {
        var (itinerario, lista, libres) = await reservas.DisponibilidadItinerarioAsync(itinerarioId);
        if (itinerario == null) return NotFound();
        ViewBag.Vuelos = lista; ViewBag.Libres = libres; ViewBag.Personal = Personal;
        return View(itinerario);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateItinerario([Required] string itinerarioId, [Range(1, 7)] int asiento, [Required, StringLength(20, MinimumLength = 5)] string documento,
        [Required, StringLength(80)] string nombres, [Required, StringLength(80)] string apellidos, [EmailAddress] string? correo, string? cliente)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revise asiento, documento, nombres, apellidos y correo.";
            return RedirectToAction(nameof(CreateItinerario), new { itinerarioId });
        }
        var (titular, error) = await ResolverTitularAsync(cliente);
        if (titular == null) { TempData["Error"] = error; return RedirectToAction(nameof(CreateItinerario), new { itinerarioId }); }
        var resultado = await reservas.CrearItinerarioAsync(titular, itinerarioId, asiento, documento, nombres, apellidos, correo);
        TempData[resultado.Id == null ? "Error" : "Exito"] = resultado.Mensaje;
        return resultado.Id == null ? RedirectToAction(nameof(CreateItinerario), new { itinerarioId }) : RedirectToAction(nameof(Details), new { id = resultado.Id });
    }

    // Pantalla 9: añadir pasajero a una reserva pendiente
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AgregarPasajero([Required] string id, [Range(1, 7)] int asiento, [Required, StringLength(20, MinimumLength = 5)] string documento,
        [Required, StringLength(80)] string nombres, [Required, StringLength(80)] string apellidos, [EmailAddress] string? correo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revise asiento, documento, nombres, apellidos y correo del pasajero adicional.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var (ok, mensaje) = await reservas.AgregarPasajeroAsync(id, Titular, Personal, asiento, documento, nombres, apellidos, correo);
        TempData[ok ? "Exito" : "Error"] = mensaje;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Pantallas 10 y 12: confirmación de reserva / compra
    public async Task<IActionResult> Details(string id)
    {
        var reserva = await reservas.ObtenerAsync(id, Titular, Personal);
        if (reserva == null) return NotFound();
        var asignaciones = await reservas.AsignacionesAsync(id);
        var (vuelosPorId, pasajerosPorId) = await reservas.DetalleAsignacionesAsync(asignaciones);
        ViewData["Asignaciones"] = asignaciones;
        ViewData["Vuelos"] = vuelosPorId;
        ViewData["Pasajeros"] = pasajerosPorId;
        ViewData["Compra"] = await reservas.CompraAsync(id);
        ViewData["PuedeOperar"] = reserva.usuarioId == Titular || Personal;
        ViewData["Personal"] = Personal;
        ViewData["AsientosLibres"] = reserva.estado == "PENDIENTE" ? await reservas.AsientosLibresAsync(asignaciones) : new List<int>();
        return View(reserva);
    }

    // Pantalla 11: pago simulado (titular o personal que asiste al cliente)
    public async Task<IActionResult> Pago(string id)
    {
        var reserva = await reservas.ObtenerAsync(id, Titular, Personal);
        if (reserva == null) return NotFound();
        var compra = await reservas.CompraAsync(id);
        ViewData["Total"] = compra?.estado == "PENDIENTE" ? compra.importe
            : (await reservas.AsignacionesAsync(id)).Where(a => a.estado == "PENDIENTE").Sum(a => a.importeTramo);
        return View(reserva);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Pago(string id, [Required, RegularExpression("[0-9]{4}")] string ultimosCuatro, [Required, StringLength(100)] string titular)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Ingrese cuatro dígitos ficticios y el nombre del titular.";
            return RedirectToAction(nameof(Pago), new { id });
        }
        var mensaje = await reservas.PagarAsync(id, Titular, Personal, ultimosCuatro, titular);
        TempData[mensaje.StartsWith("Compra confirmada") ? "Exito" : "Error"] = mensaje;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Pantalla 14: cancelación
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(string id)
    {
        var mensaje = await reservas.CancelarAsync(id, Titular, Personal, User.IsInRole(RolesSistema.Counter), Administrador);
        TempData[mensaje.StartsWith("Reserva") ? "Exito" : "Error"] = mensaje;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Pantalla 15: check-in
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(string id)
    {
        var mensaje = await reservas.CheckInAsync(id, Titular, Personal);
        TempData[mensaje.StartsWith("Check-in completado") ? "Exito" : "Error"] = mensaje;
        return RedirectToAction(nameof(Details), new { id });
    }

    // DP-12: anulación excepcional de un check-in, solo personal interno
    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = RolesSistema.PersonalInterno)]
    public async Task<IActionResult> AnularCheckIn(string id, string asignacionId)
    {
        var mensaje = await reservas.AnularCheckInAsync(id, asignacionId);
        TempData[mensaje.StartsWith("Check-in anulado") ? "Exito" : "Error"] = mensaje;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Pantalla 16: comprobante académico imprimible
    public async Task<IActionResult> Comprobante(string id)
    {
        var reserva = await reservas.ObtenerAsync(id, Titular, Personal);
        if (reserva == null) return NotFound();
        var compra = await reservas.CompraAsync(id);
        if (compra == null || compra.comprobantes.Count == 0) return NotFound();
        var asignaciones = await reservas.AsignacionesAsync(id);
        var (vuelosPorId, pasajerosPorId) = await reservas.DetalleAsignacionesAsync(asignaciones);
        ViewData["Reserva"] = reserva;
        ViewData["Asignaciones"] = asignaciones.Where(a => a.estado != "LIBERADA").ToList();
        ViewData["Vuelos"] = vuelosPorId;
        ViewData["Pasajeros"] = pasajerosPorId;
        ViewData["Emisor"] = await reservas.EmisorAsync();
        return View(compra);
    }
}
