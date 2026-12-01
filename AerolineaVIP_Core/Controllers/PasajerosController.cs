using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Bson;

namespace AerolineaVIP_Core.Controllers;

[Authorize(Roles = RolesSistema.PersonalInterno)]
public class PasajerosController : Controller
{
    private readonly AdministracionService _admin;
    private readonly PasajerosService _pasajeros;
    public PasajerosController(AdministracionService admin, PasajerosService pasajeros) { _admin = admin; _pasajeros = pasajeros; }
    public async Task<IActionResult> Index() => View(await _pasajeros.ListarAsync());
    public async Task<IActionResult> Details(string id) { var dato = await _pasajeros.ObtenerDetalleAsync(id); return dato == null ? NotFound() : View(dato); }
    private async Task CargarAsync() { ViewBag.Tipos = new SelectList(await _admin.TiposDocumentoAsync(), "codigo", "descripcion"); await Task.CompletedTask; }

    [Authorize(Roles = RolesSistema.PersonalInterno)]
    public async Task<IActionResult> Create() { await CargarAsync(); return View(new Pasajero()); }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = RolesSistema.PersonalInterno)]
    public async Task<IActionResult> Create([Bind("_id,numeroDocumento,nombres,apellidos,fechaNacimiento,correo,telefono")] Pasajero dato, string tipoDocumentoCodigo) => await Guardar(dato, true, tipoDocumentoCodigo);

    [Authorize(Roles = RolesSistema.PersonalInterno)]
    public async Task<IActionResult> Edit(string id) { var dato = await _admin.PasajeroAsync(id); if (dato == null) return NotFound(); await CargarAsync(); return View(dato); }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = RolesSistema.PersonalInterno)]
    public async Task<IActionResult> Edit(string id, [Bind("_id,numeroDocumento,nombres,apellidos,fechaNacimiento,correo,telefono")] Pasajero dato, string tipoDocumentoCodigo)
    {
        if (id != dato._id || !ObjectId.TryParse(id, out _)) return BadRequest();
        return await Guardar(dato, false, tipoDocumentoCodigo);
    }

    private async Task<IActionResult> Guardar(Pasajero dato, bool nuevo, string tipoDocumentoCodigo)
    {
        if (ModelState.IsValid)
        {
            try { await _admin.GuardarPasajeroAsync(dato, tipoDocumentoCodigo, nuevo); TempData["Exito"] = "Registro guardado."; return RedirectToAction(nameof(Index)); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }
        await CargarAsync();
        return View(nuevo ? "Create" : "Edit", dato);
    }

    [Authorize(Roles = RolesSistema.SuperYAdmin)]
    public async Task<IActionResult> Delete(string id) { var dato = await _admin.PasajeroAsync(id); return dato == null ? NotFound() : View(dato); }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Roles = RolesSistema.SuperYAdmin)]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var dato = await _admin.PasajeroAsync(id);
        if (dato == null) return NotFound();
        try { await _admin.EliminarPasajeroAsync(id); TempData["Exito"] = "Registro eliminado."; return RedirectToAction(nameof(Index)); }
        catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); return View("Delete", dato); }
    }
}
