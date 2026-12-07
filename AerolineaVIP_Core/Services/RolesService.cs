using AerolineaVIP_Core.Data;
using MongoDB.Driver;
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
        private readonly AerolineaMongoContext _mongo;

        public RolesService(RoleManager<IdentityRole> roleManager, UserManager<IdentityUser> userManager, AerolineaMongoContext mongo)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _mongo = mongo;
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

        public async Task<IdentityResult> EditarRolAsync(string id, string? nombre)
        {
            var rol = await _roleManager.FindByIdAsync(id);
            if (rol == null) return Fallo("RolNoExiste", "El rol no existe.");
            if (RolesSistema.EsRolBase(rol.Name)) return Fallo("RolBase", "Los roles base conservan su nombre.");
            nombre = nombre?.Trim();
            if (string.IsNullOrWhiteSpace(nombre) || !Regex.IsMatch(nombre, @"^[A-Za-zÁÉÍÓÚáéíóúÑñ ]{3,30}$"))
                return Fallo("NombreInvalido", "El nombre del rol debe tener entre 3 y 30 letras.");

            var asignados = await _userManager.GetUsersInRoleAsync(rol.Name!);
            rol.Name = nombre;
            var resultado = await _roleManager.UpdateAsync(rol);
            if (resultado.Succeeded)
                foreach (var usuario in asignados) await _userManager.UpdateSecurityStampAsync(usuario);
            return resultado;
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

        public async Task<IdentityResult> EditarUsuarioAsync(string id, string? nombre, string? correo, bool actorEsSuperusuario)
        {
            var usuario = await BuscarUsuarioAsync(id);
            if (usuario == null) return Fallo("UsuarioNoExiste", "El usuario no existe.");
            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(correo))
                return Fallo("DatosObligatorios", "Ingrese nombre de usuario y correo.");
            if (IdentitySeeder.EsCuentaInicial(usuario.UserName, usuario.Email) || IdentitySeeder.EsCuentaInicial(nombre, correo))
                return Fallo("CuentaInicial", "Los datos de las cuentas iniciales se gestionan en la configuración.");
            var permiso = await PuedeGestionarAsync(usuario, RolesSistema.Pasajero, actorEsSuperusuario);
            if (permiso != null) return permiso;

            if (!string.Equals(usuario.Email, correo.Trim(), StringComparison.OrdinalIgnoreCase))
                usuario.EmailConfirmed = false;
            usuario.UserName = nombre.Trim();
            usuario.Email = correo.Trim();
            return await _userManager.UpdateAsync(usuario);
        }

        public async Task<IdentityResult> EliminarUsuarioAsync(string id, string actorId, bool actorEsSuperusuario)
        {
            var usuario = await BuscarUsuarioAsync(id);
            if (usuario == null) return Fallo("UsuarioNoExiste", "El usuario no existe.");
            if (usuario.Id == actorId || IdentitySeeder.EsCuentaInicial(usuario.UserName, usuario.Email) ||
                await _userManager.IsInRoleAsync(usuario, RolesSistema.Superusuario))
                return Fallo("UsuarioProtegido", "La cuenta propia, inicial o de Superusuario está protegida.");
            var permiso = await PuedeGestionarAsync(usuario, RolesSistema.Pasajero, actorEsSuperusuario);
            if (permiso != null) return permiso;
            if (await _mongo.Reservas.Find(r => r.usuarioId == id).AnyAsync())
                return Fallo("UsuarioConReservas", "El usuario conserva reservas asociadas.");
            return await _userManager.DeleteAsync(usuario);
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
            var asignado = await _userManager.AddToRoleAsync(usuario, rol);
            if (asignado.Succeeded) await _userManager.UpdateSecurityStampAsync(usuario);
            return asignado;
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
            if (string.Equals(rol, RolesSistema.Superusuario, StringComparison.OrdinalIgnoreCase))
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
            var revocado = await _userManager.RemoveFromRoleAsync(usuario, rol);
            if (revocado.Succeeded) await _userManager.UpdateSecurityStampAsync(usuario);
            return revocado;
        }

        // Devuelve null si se permite; si no, el motivo del rechazo
        private async Task<IdentityResult?> PuedeGestionarAsync(IdentityUser usuario, string rol, bool actorEsSuperusuario)
        {
            if (actorEsSuperusuario)
            {
                return null;
            }
            if (string.Equals(rol, RolesSistema.Superusuario, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(rol, RolesSistema.Administrador, StringComparison.OrdinalIgnoreCase))
            {
                return Fallo("SoloSuper", "Solo un Superusuario puede asignar o quitar los roles Superusuario y Administrador.");
            }
            if (await _userManager.IsInRoleAsync(usuario, RolesSistema.Superusuario) ||
                await _userManager.IsInRoleAsync(usuario, RolesSistema.Administrador))
            {
                return Fallo("UsuarioProtegido", "Solo Superusuario puede modificar a otro usuario con privilegios administrativos.");
            }
            return null;
        }

        private static IdentityResult Fallo(string codigo, string descripcion)
        {
            return IdentityResult.Failed(new IdentityError { Code = codigo, Description = descripcion });
        }
    }
}
