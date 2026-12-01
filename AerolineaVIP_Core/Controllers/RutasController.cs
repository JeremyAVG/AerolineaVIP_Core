using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Bson;

namespace AerolineaVIP_Core.Controllers;

[Authorize(Roles = RolesSistema.SuperYAdmin)]
public class RutasController : Controller
{
    private readonly AdministracionService _admin;
    
    public RutasController(AdministracionService admin) { _admin = admin; }
    public async Task<IActionResult> Index() => View(await _admin.RutasAsync());
    public async Task<IActionResult> Details(string id) { var dato = await _admin.RutaAsync(id); return dato == null ? NotFound() : View(dato); }
    private async Task CargarAsync() { ViewBag.Aeropuertos = new SelectList(await _admin.AeropuertosAsync(), "_id", "Texto"); await Task.CompletedTask; }

    
    public async Task<IActionResult> Create() { await CargarAsync(); return View(new Ruta { origen = new(), destino = new(), frecuencias = new() { new() { diaSemana = 1, horaSalida = "08:00", horaLlegada = "09:00", activa = true } } }); }

    [HttpPost, ValidateAntiForgeryToken]
    
    public async Task<IActionResult> Create([Bind("_id,origen,destino,tarifaReferencial,activa,frecuencias")] Ruta dato) => await Guardar(dato, true);

    
    public async Task<IActionResult> Edit(string id) { var dato = await _admin.RutaAsync(id); if (dato == null) return NotFound(); await CargarAsync(); return View(dato); }

    [HttpPost, ValidateAntiForgeryToken]
    
    public async Task<IActionResult> Edit(string id, [Bind("_id,origen,destino,tarifaReferencial,activa,frecuencias")] Ruta dato)
    {
        if (id != dato._id || !ObjectId.TryParse(id, out _)) return BadRequest();
        return await Guardar(dato, false);
    }

    private async Task<IActionResult> Guardar(Ruta dato, bool nuevo)
    {
        if (ModelState.IsValid)
        {
            try { await _admin.GuardarRutaAsync(dato, nuevo); TempData["Exito"] = "Registro guardado."; return RedirectToAction(nameof(Index)); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }
        await CargarAsync();
        return View(nuevo ? "Create" : "Edit", dato);
    }

    
    public async Task<IActionResult> Delete(string id) { var dato = await _admin.RutaAsync(id); return dato == null ? NotFound() : View(dato); }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var dato = await _admin.RutaAsync(id);
        if (dato == null) return NotFound();
        try { await _admin.EliminarRutaAsync(id); TempData["Exito"] = "Registro eliminado."; return RedirectToAction(nameof(Index)); }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); return View("Delete", dato); }
    }
}
