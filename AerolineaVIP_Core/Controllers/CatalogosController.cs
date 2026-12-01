using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;

namespace AerolineaVIP_Core.Controllers;

// Punto 7: CRUD de catálogos (colección "catalogos"). Las reglas de qué se puede cambiar están en AdministracionService.
[Authorize(Roles = RolesSistema.SuperYAdmin)]
public class CatalogosController(AdministracionService admin) : Controller
{
    public async Task<IActionResult> Index(string? tipo)
    {
        ViewBag.Tipos = await admin.TiposCatalogoAsync();
        ViewBag.Tipo = tipo;
        return View(await admin.CatalogosAsync(tipo));
    }

    public async Task<IActionResult> Details(string id) { var dato = await admin.CatalogoAsync(id); return dato == null ? NotFound() : View(dato); }

    public IActionResult Create(string? tipo) => View(new Catalogo { tipo = Catalogo.TiposExtensibles.Contains(tipo) ? tipo! : Catalogo.TiposExtensibles[0], activo = true });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("tipo,codigo,descripcion,activo")] Catalogo dato) => await Guardar(dato, true);

    public async Task<IActionResult> Edit(string id) { var dato = await admin.CatalogoAsync(id); return dato == null ? NotFound() : View(dato); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, [Bind("_id,tipo,codigo,descripcion,activo")] Catalogo dato)
    {
        if (id != dato._id || !ObjectId.TryParse(id, out _)) return BadRequest();
        return await Guardar(dato, false);
    }

    private async Task<IActionResult> Guardar(Catalogo dato, bool nuevo)
    {
        if (ModelState.IsValid)
        {
            try { await admin.GuardarCatalogoAsync(dato, nuevo); TempData["Exito"] = "Registro guardado."; return RedirectToAction(nameof(Index), new { tipo = dato.tipo }); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }
        return View(nuevo ? "Create" : "Edit", dato);
    }

    public async Task<IActionResult> Delete(string id) { var dato = await admin.CatalogoAsync(id); return dato == null ? NotFound() : View(dato); }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var dato = await admin.CatalogoAsync(id);
        if (dato == null) return NotFound();
        try { await admin.EliminarCatalogoAsync(id); TempData["Exito"] = "Registro eliminado."; return RedirectToAction(nameof(Index), new { tipo = dato.tipo }); }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); return View("Delete", dato); }
    }
}
