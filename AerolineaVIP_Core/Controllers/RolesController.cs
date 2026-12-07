using System.Security.Claims;
using AerolineaVIP_Core.Models;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AerolineaVIP_Core.Controllers
{
    // MOD-11: solo Superusuario y Administrador (se valida en el servidor, no solo ocultando el menu)
    [Authorize(Roles = RolesSistema.SuperYAdmin)]
    public class RolesController : Controller
    {
        private readonly RolesService _roles;

        private readonly CuentaService _cuentas;

        public RolesController(RolesService roles, CuentaService cuentas)
        {
            _roles = roles;
            _cuentas = cuentas;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Conteo = await _roles.ContarUsuariosPorRolAsync();
            return View(await _roles.ListarRolesAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(string nombre)
        {
            Informar(await _roles.CrearRolAsync(nombre), "Rol creado correctamente.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(string id)
        {
            Informar(await _roles.EliminarRolAsync(id), "Rol eliminado correctamente.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(string id, string nombre)
        {
            Informar(await _roles.EditarRolAsync(id, nombre), "Rol actualizado.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearUsuario(string nombre, string correo, string clave)
        {
            var (resultado, _) = await _cuentas.RegistrarAsync(nombre, correo, clave, RolesSistema.Pasajero);
            Informar(resultado, "Cuenta de pasajero creada. Puede administrar sus roles.");
            return RedirectToAction(nameof(Usuarios));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarUsuario(string id, string nombre, string correo)
        {
            Informar(await _roles.EditarUsuarioAsync(id, nombre, correo, EsSuperusuario()), "Cuenta actualizada.");
            return RedirectToAction(nameof(Usuarios));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarUsuario(string id)
        {
            var actor = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            Informar(await _roles.EliminarUsuarioAsync(id, actor, EsSuperusuario()), "Cuenta eliminada.");
            return RedirectToAction(nameof(Usuarios));
        }

        public async Task<IActionResult> Usuarios()
        {
            var usuarios = await _roles.ListarUsuariosAsync();
            ViewBag.RolesPorUsuario = await _roles.RolesPorUsuarioAsync(usuarios);
            return View(usuarios);
        }

        public async Task<IActionResult> Asignar(string id)
        {
            var usuario = await _roles.BuscarUsuarioAsync(id);
            if (usuario == null)
            {
                return NotFound();
            }
            await CargarAsignacionAsync(usuario);
            return View(usuario);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Asignar(string id, string rol)
        {
            Informar(await _roles.AsignarRolAsync(id, rol, EsSuperusuario()), "Rol asignado correctamente.");
            return RedirectToAction(nameof(Asignar), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Revocar(string id, string rol)
        {
            var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            Informar(await _roles.RevocarRolAsync(id, rol, EsSuperusuario(), actorId), "Rol revocado correctamente.");
            return RedirectToAction(nameof(Asignar), new { id });
        }

        private bool EsSuperusuario()
        {
            return User.IsInRole(RolesSistema.Superusuario);
        }

        private async Task CargarAsignacionAsync(IdentityUser usuario)
        {
            var actuales = await _roles.RolesDeUsuarioAsync(usuario);
            var asignables = await _roles.RolesAsignablesAsync(EsSuperusuario());
            ViewBag.RolesActuales = actuales;
            ViewBag.RolesDisponibles = asignables.Where(r => !actuales.Contains(r)).ToList();
        }

        private void Informar(IdentityResult resultado, string exito)
        {
            if (resultado.Succeeded)
            {
                TempData["Exito"] = exito;
            }
            else
            {
                TempData["Error"] = string.Join(" ", resultado.Errors.Select(e => e.Description));
            }
        }
    }
}
