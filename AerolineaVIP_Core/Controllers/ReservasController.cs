using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP_Core.Controllers;

[Authorize(Roles = RolesSistema.Pasajero + "," + RolesSistema.PersonalInterno)]
public class ReservasController(ReservasService reservas, VuelosService vuelos) : Controller
{
    private string Titular => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool Personal => User.IsInRole(RolesSistema.Superusuario) || User.IsInRole(RolesSistema.Administrador) || User.IsInRole(RolesSistema.Counter);

    public async Task<IActionResult> Index() => View(await reservas.ListarAsync(Titular, Personal));

    public async Task<IActionResult> Create(string vueloId)
    {
        var vuelo = await vuelos.ObtenerDetalleAsync(vueloId);
        return vuelo == null ? NotFound() : View(vuelo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Required] string vueloId, [Range(1, 7)] int asiento, [Required, StringLength(20, MinimumLength = 5)] string documento,
        [Required, StringLength(80)] string nombres, [Required, StringLength(80)] string apellidos, [EmailAddress] string? correo)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Revise asiento, documento, nombres, apellidos y correo.";
            return RedirectToAction(nameof(Create), new { vueloId });
        }
        var resultado = await reservas.CrearAsync(Titular, vueloId, asiento, documento, nombres, apellidos, correo);
        TempData[resultado.Id == null ? "Error" : "Exito"] = resultado.Mensaje;
        return resultado.Id == null ? RedirectToAction(nameof(Create), new { vueloId }) : RedirectToAction(nameof(Details), new { id = resultado.Id });
    }

    public async Task<IActionResult> Details(string id)
    {
        var reserva = await reservas.ObtenerAsync(id, Titular, Personal);
        if (reserva == null) return NotFound();
        ViewData["Asignaciones"] = await reservas.AsignacionesAsync(id);
        ViewData["Compra"] = await reservas.CompraAsync(id);
        ViewData["EsTitular"] = reserva.usuarioId == Titular;
        return View(reserva);
    }

    public async Task<IActionResult> Pago(string id)
    {
        var reserva = await reservas.ObtenerAsync(id, Titular, false);
        if (reserva == null) return NotFound();
        ViewData["Asignaciones"] = await reservas.AsignacionesAsync(id);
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
        TempData["Exito"] = await reservas.PagarAsync(id, Titular, ultimosCuatro, titular);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(string id)
    {
        TempData["Exito"] = await reservas.CancelarAsync(id, Titular, Personal, User.IsInRole(RolesSistema.Counter),
            User.IsInRole(RolesSistema.Superusuario) || User.IsInRole(RolesSistema.Administrador));
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(string id)
    {
        TempData["Exito"] = await reservas.CheckInAsync(id, Titular, Personal);
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Comprobante(string id)
    {
        var reserva = await reservas.ObtenerAsync(id, Titular, Personal);
        if (reserva == null) return NotFound();
        var compra = await reservas.CompraAsync(id);
        if (compra == null || compra.comprobantes.Count == 0) return NotFound();
        ViewData["Reserva"] = reserva;
        return View(compra);
    }
}
