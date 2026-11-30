using System.Text.RegularExpressions;
using AerolineaVIP_Core.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AerolineaVIP_Core.Services
{
    // MOD-11: gestion de roles. Toda la logica y las reglas estan aqui;
    // el controlador solo recibe la solicitud y muestra el resultado.
    public class RolesService
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<IdentityUser> _userManager;

        public RolesService(RoleManager<IdentityRole> roleManager, UserManager<IdentityUser> userManager)
        {
            _roleManager = roleManager;
            _userManager = userManager;
        }

        public async Task<List<IdentityRole>> ListarRolesAsync()
        {
            return await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        }

        public async Task<Dictionary<string, int>> ContarUsuariosPorRolAsync()
        {
            var conteo = new Dictionary<string, int>();
            foreach (var rol in await ListarRolesAsync())
            {
                var usuarios = await _userManager.GetUsersInRoleAsync(rol.Name!);
                conteo[rol.Name!] = usuarios.Count;
            }
            return conteo;
        }

        public async Task<IdentityResult> CrearRolAsync(string? nombre)
        {
            nombre = nombre?.Trim();
            if (string.IsNullOrWhiteSpace(nombre) || !Regex.IsMatch(nombre, @"^[A-Za-zÁÉÍÓÚáéíóúÑñ ]{3,30}$"))
            {
                return Fallo("NombreInvalido", "El nombre del rol debe tener entre 3 y 30 letras.");
            }
            if (await _roleManager.RoleExistsAsync(nombre))
            {
                return Fallo("RolDuplicado", "Ya existe un rol con ese nombre.");
            }
            return await _roleManager.CreateAsync(new IdentityRole(nombre));
        }

        public async Task<IdentityResult> EliminarRolAsync(string? id)
        {
            var rol = id == null ? null : await _roleManager.FindByIdAsync(id);
            if (rol == null)
            {
                return Fallo("RolNoExiste", "El rol no existe.");
            }
            if (RolesSistema.EsRolBase(rol.Name))
            {
                return Fallo("RolBase", "Los roles base del sistema no se pueden eliminar.");
            }
            var usuarios = await _userManager.GetUsersInRoleAsync(rol.Name!);
            if (usuarios.Count > 0)
            {
                return Fallo("RolConUsuarios", "No se puede eliminar un rol que tiene usuarios asignados.");
            }
            return await _roleManager.DeleteAsync(rol);
        }

        public async Task<List<IdentityUser>> ListarUsuariosAsync()
        {
            return await _userManager.Users.OrderBy(u => u.UserName).ToListAsync();
        }

        public async Task<Dictionary<string, IList<string>>> RolesPorUsuarioAsync(IEnumerable<IdentityUser> usuarios)
        {
            var mapa = new Dictionary<string, IList<string>>();
            foreach (var usuario in usuarios)
            {
                mapa[usuario.Id] = await _userManager.GetRolesAsync(usuario);
            }
            return mapa;
        }

        public async Task<IdentityUser?> BuscarUsuarioAsync(string? id)
        {
            return id == null ? null : await _userManager.FindByIdAsync(id);
        }

        public async Task<IList<string>> RolesDeUsuarioAsync(IdentityUser usuario)
        {
            return await _userManager.GetRolesAsync(usuario);
        }

        // Roles que el actor puede entregar: el Administrador no puede dar Superusuario ni Administrador
        public async Task<List<string>> RolesAsignablesAsync(bool actorEsSuperusuario)
        {
            var todos = (await ListarRolesAsync()).Select(r => r.Name!).ToList();
            if (actorEsSuperusuario)
            {
                return todos;
            }
            return todos.Where(r => r != RolesSistema.Superusuario && r != RolesSistema.Administrador).ToList();
        }

        public async Task<IdentityResult> AsignarRolAsync(string? usuarioId, string? rol, bool actorEsSuperusuario)
        {
            var usuario = await BuscarUsuarioAsync(usuarioId);
            if (usuario == null)
            {
                return Fallo("UsuarioNoExiste", "El usuario no existe.");
            }
            if (string.IsNullOrWhiteSpace(rol) || !await _roleManager.RoleExistsAsync(rol))
            {
                return Fallo("RolNoExiste", "El rol no existe.");
            }
            var permitido = await PuedeGestionarAsync(usuario, rol, actorEsSuperusuario);
            if (permitido != null)
            {
                return permitido;
            }
            if (await _userManager.IsInRoleAsync(usuario, rol))
            {
                return Fallo("YaTieneRol", "El usuario ya tiene ese rol.");
            }
            return await _userManager.AddToRoleAsync(usuario, rol);
        }

        public async Task<IdentityResult> RevocarRolAsync(string? usuarioId, string? rol, bool actorEsSuperusuario, string actorId)
        {
            var usuario = await BuscarUsuarioAsync(usuarioId);
            if (usuario == null)
            {
                return Fallo("UsuarioNoExiste", "El usuario no existe.");
            }
            if (string.IsNullOrWhiteSpace(rol) || !await _userManager.IsInRoleAsync(usuario, rol))
            {
                return Fallo("NoTieneRol", "El usuario no tiene ese rol.");
            }
            var permitido = await PuedeGestionarAsync(usuario, rol, actorEsSuperusuario);
            if (permitido != null)
            {
                return permitido;
            }
            if (rol == RolesSistema.Superusuario)
            {
                if (usuario.Id == actorId)
                {
                    return Fallo("AutoRevocacion", "No puede quitarse a sí mismo el rol de Superusuario.");
                }
                var superusuarios = await _userManager.GetUsersInRoleAsync(RolesSistema.Superusuario);
                if (superusuarios.Count <= 1)
                {
                    return Fallo("UltimoSuper", "Debe existir al menos un Superusuario.");
                }
            }
            return await _userManager.RemoveFromRoleAsync(usuario, rol);
        }

        // Devuelve null si se permite; si no, el motivo del rechazo
        private async Task<IdentityResult?> PuedeGestionarAsync(IdentityUser usuario, string rol, bool actorEsSuperusuario)
        {
            if (actorEsSuperusuario)
            {
                return null;
            }
            if (rol == RolesSistema.Superusuario || rol == RolesSistema.Administrador)
            {
                return Fallo("SoloSuper", "Solo un Superusuario puede asignar o quitar los roles Superusuario y Administrador.");
            }
            if (await _userManager.IsInRoleAsync(usuario, RolesSistema.Superusuario))
            {
                return Fallo("UsuarioProtegido", "Un Administrador no puede modificar a un Superusuario.");
            }
            return null;
        }

        private static IdentityResult Fallo(string codigo, string descripcion)
        {
            return IdentityResult.Failed(new IdentityError { Code = codigo, Description = descripcion });
        }
    }
}
