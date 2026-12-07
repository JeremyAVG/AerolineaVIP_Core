using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Bson;

namespace AerolineaVIP_Core.Controllers;

[Authorize(Roles = RolesSistema.SuperYAdmin)]
public class VuelosController : Controller
{
    private readonly AdministracionService _admin;
    private readonly VuelosService _vuelos;
    private readonly InicioService _inicio;
    public VuelosController(AdministracionService admin, VuelosService vuelos, InicioService inicio) { _admin = admin; _vuelos = vuelos; _inicio = inicio; }
    // Pantallas 5 y 6: búsqueda pública de vuelos e itinerarios con escalas
    [AllowAnonymous]
    public async Task<IActionResult> Index(string? origen, string? destino, DateTime? fecha, int pasajeros = 1)
    {
        ViewBag.Aeropuertos = await _inicio.AeropuertosAsync();
        ViewBag.Origen = origen; ViewBag.Destino = destino; ViewBag.Fecha = fecha?.ToString("yyyy-MM-dd"); ViewBag.Pasajeros = pasajeros;
        if (!ModelState.IsValid || pasajeros < 1 || pasajeros > 7)
        {
            ModelState.AddModelError("", "Revise la fecha y seleccione entre 1 y 7 pasajeros.");
            ViewBag.Itinerarios = new List<(Itinerario, List<Vuelo>, int)>();
            return View(new List<Vuelo>());
        }
        ViewBag.Itinerarios = (await _vuelos.BuscarItinerariosAsync(origen, destino, fecha)).Where(i => i.Disponibles >= pasajeros).ToList();
        if (fecha?.DayOfWeek == DayOfWeek.Sunday)
        {
            ViewBag.OperacionDominical = (await _vuelos.BuscarItinerariosAsync(null, null, fecha))
                .SelectMany(i => i.Vuelos).DistinctBy(v => v._id).OrderBy(v => v.SalidaUtc).ToList();
        }
        return View(await _vuelos.BuscarAsync(origen, destino, fecha, pasajeros));
    }
    [AllowAnonymous] public async Task<IActionResult> Details(string id) { var dato = await _vuelos.ObtenerDetalleAsync(id); return dato == null ? NotFound() : View(dato); }
    private async Task CargarAsync() { ViewBag.Rutas = new SelectList(await _admin.RutasAsync(), "_id", "RutaTexto"); ViewBag.Aeronaves = new SelectList(await _admin.AeronavesAsync(), "_id", "matricula"); ViewBag.RutasCompletas = await _admin.RutasAsync(); await Task.CompletedTask; }

    
    public async Task<IActionResult> Create() { await CargarAsync(); return View(new Vuelo { fechaOperacion = DateTime.Today, estado = "PROGRAMADO" }); }

    [HttpPost, ValidateAntiForgeryToken]
    
    public async Task<IActionResult> Create([Bind("_id,fechaOperacion,estado")] Vuelo dato, string rutaId, string aeronaveId, int frecuenciaId) => await Guardar(dato, true, rutaId, aeronaveId, frecuenciaId);

    
    public async Task<IActionResult> Edit(string id) { var dato = await _admin.VueloAsync(id); if (dato == null) return NotFound(); await CargarAsync(); return View(dato); }

    [HttpPost, ValidateAntiForgeryToken]
    
    public async Task<IActionResult> Edit(string id, [Bind("_id,fechaOperacion,estado")] Vuelo dato, string rutaId, string aeronaveId, int frecuenciaId)
    {
        if (id != dato._id || !ObjectId.TryParse(id, out _)) return BadRequest();
        return await Guardar(dato, false, rutaId, aeronaveId, frecuenciaId);
    }

    private async Task<IActionResult> Guardar(Vuelo dato, bool nuevo, string rutaId, string aeronaveId, int frecuenciaId)
    {
        if (ModelState.IsValid)
        {
            try { await _admin.GuardarVueloAsync(dato, rutaId, aeronaveId, frecuenciaId, nuevo); TempData["Exito"] = "Registro guardado."; return RedirectToAction(nameof(Index)); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }
        await CargarAsync();
        return View(nuevo ? "Create" : "Edit", dato);
    }

    
    public async Task<IActionResult> Delete(string id) { var dato = await _admin.VueloAsync(id); return dato == null ? NotFound() : View(dato); }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var dato = await _admin.VueloAsync(id);
        if (dato == null) return NotFound();
        try { await _admin.EliminarVueloAsync(id); TempData["Exito"] = "Registro eliminado."; return RedirectToAction(nameof(Index)); }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); return View("Delete", dato); }
    }
}
