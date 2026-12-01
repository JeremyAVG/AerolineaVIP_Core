using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Bson;

namespace AerolineaVIP_Core.Controllers;

[Authorize(Roles = RolesSistema.SuperYAdmin)]
public class ItinerariosController : Controller
{
    private readonly AdministracionService _admin;
    
    public ItinerariosController(AdministracionService admin) { _admin = admin; }
    public async Task<IActionResult> Index() => View(await _admin.ItinerariosAsync());
    public async Task<IActionResult> Details(string id) { var dato = await _admin.ItinerarioAsync(id); return dato == null ? NotFound() : View(dato); }
    private async Task CargarAsync() { ViewBag.Vuelos = await _admin.VuelosAsync(); await Task.CompletedTask; }

    
    public async Task<IActionResult> Create() { await CargarAsync(); return View(new Itinerario { estado = "ACTIVO", tramos = new() { new() } }); }

    [HttpPost, ValidateAntiForgeryToken]
    
    public async Task<IActionResult> Create([Bind("_id,referencia,nombre,estado,tramos")] Itinerario dato) => await Guardar(dato, true);

    
    public async Task<IActionResult> Edit(string id) { var dato = await _admin.ItinerarioAsync(id); if (dato == null) return NotFound(); await CargarAsync(); return View(dato); }

    [HttpPost, ValidateAntiForgeryToken]
    
    public async Task<IActionResult> Edit(string id, [Bind("_id,referencia,nombre,estado,tramos")] Itinerario dato)
    {
        if (id != dato._id || !ObjectId.TryParse(id, out _)) return BadRequest();
        return await Guardar(dato, false);
    }

    private async Task<IActionResult> Guardar(Itinerario dato, bool nuevo)
    {
        if (ModelState.IsValid)
        {
            try { await _admin.GuardarItinerarioAsync(dato, nuevo); TempData["Exito"] = "Registro guardado."; return RedirectToAction(nameof(Index)); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }
        await CargarAsync();
        return View(nuevo ? "Create" : "Edit", dato);
    }

    
    public async Task<IActionResult> Delete(string id) { var dato = await _admin.ItinerarioAsync(id); return dato == null ? NotFound() : View(dato); }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var dato = await _admin.ItinerarioAsync(id);
        if (dato == null) return NotFound();
        try { await _admin.EliminarItinerarioAsync(id); TempData["Exito"] = "Registro eliminado."; return RedirectToAction(nameof(Index)); }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); return View("Delete", dato); }
    }
}
