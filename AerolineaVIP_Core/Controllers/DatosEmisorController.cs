using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP_Core.Controllers;

// DP-05: datos del emisor que aparecen en los comprobantes académicos (un solo documento)
[Authorize(Roles = RolesSistema.SuperYAdmin)]
public class DatosEmisorController(AdministracionService admin) : Controller
{
    public async Task<IActionResult> Index() { var dato = await admin.EmisorAsync(); return dato == null ? NotFound() : View(dato); }

    public async Task<IActionResult> Edit() { var dato = await admin.EmisorAsync(); return dato == null ? NotFound() : View(dato); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("_id,nombreComercial,identificacion,direccion,telefono,correo,leyendaComprobante")] DatosEmisor dato)
    {
        if (ModelState.IsValid)
        {
            try { await admin.GuardarEmisorAsync(dato); TempData["Exito"] = "Datos del emisor guardados."; return RedirectToAction(nameof(Index)); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
        }
        return View(dato);
    }
}
