using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Bson;

namespace AerolineaVIP_Core.Controllers;

[Authorize(Roles = RolesSistema.SuperYAdmin)]
public class AeropuertosController : Controller
{
    private readonly AdministracionService _admin;
    
    public AeropuertosController(AdministracionService admin) { _admin = admin; }
    public async Task<IActionResult> Index() => View(await _admin.AeropuertosAsync());
    public async Task<IActionResult> Details(string id) { var dato = await _admin.AeropuertoAsync(id); return dato == null ? NotFound() : View(dato); }
    private async Task CargarAsync() {  await Task.CompletedTask; }

    
    public async Task<IActionResult> Create() { await CargarAsync(); return View(new Aeropuerto()); }

    [HttpPost, ValidateAntiForgeryToken]
    
    public async Task<IActionResult> Create([Bind("_id,codigoIATA,nombre,localidad,activo")] Aeropuerto dato) => await Guardar(dato, true);

    
    public async Task<IActionResult> Edit(string id) { var dato = await _admin.AeropuertoAsync(id); if (dato == null) return NotFound(); await CargarAsync(); return View(dato); }

    [HttpPost, ValidateAntiForgeryToken]
    
    public async Task<IActionResult> Edit(string id, [Bind("_id,codigoIATA,nombre,localidad,activo")] Aeropuerto dato)
    {
        if (id != dato._id || !ObjectId.TryParse(id, out _)) return BadRequest();
        return await Guardar(dato, false);
    }

    private async Task<IActionResult> Guardar(Aeropuerto dato, bool nuevo)
    {
        if (ModelState.IsValid)
        {
            try { await _admin.GuardarAeropuertoAsync(dato, nuevo); TempData["Exito"] = "Registro guardado."; return RedirectToAction(nameof(Index)); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }
        await CargarAsync();
        return View(nuevo ? "Create" : "Edit", dato);
    }

    
    public async Task<IActionResult> Delete(string id) { var dato = await _admin.AeropuertoAsync(id); return dato == null ? NotFound() : View(dato); }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var dato = await _admin.AeropuertoAsync(id);
        if (dato == null) return NotFound();
        try { await _admin.EliminarAeropuertoAsync(id); TempData["Exito"] = "Registro eliminado."; return RedirectToAction(nameof(Index)); }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); return View("Delete", dato); }
    }
}
