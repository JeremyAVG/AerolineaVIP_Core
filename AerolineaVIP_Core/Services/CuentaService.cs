using AerolineaVIP_Core.Models;
using Microsoft.AspNetCore.Identity;

namespace AerolineaVIP_Core.Services
{
    // Reglas de creacion de cuentas publicas. La validacion del rol se hace AQUI (servidor):
    // aunque alguien altere el formulario, un visitante solo puede quedar como Pasajero.
    public class CuentaService
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<CuentaService> _logger;

        public CuentaService(UserManager<IdentityUser> userManager, ILogger<CuentaService> logger)
        {
            _userManager = userManager;
            _logger = logger;
        }

        // Roles que un visitante puede elegir en el registro (solo Pasajero)
        public IReadOnlyList<string> RolesDeRegistroPublico()
        {
            return new[] { RolesSistema.RolRegistroPublico };
        }

        public async Task<(IdentityResult Resultado, IdentityUser? Usuario)> RegistrarAsync(string usuario, string correo, string clave, string? rolSolicitado)
        {
            if (!string.Equals(rolSolicitado, RolesSistema.RolRegistroPublico, StringComparison.Ordinal))
            {
                _logger.LogWarning("Intento de registro publico con rol no permitido: {Rol}", rolSolicitado);
                return (IdentityResult.Failed(new IdentityError { Code = "RolNoPermitido", Description = "El registro publico solo permite el rol Pasajero." }), null);
            }

            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(clave))
                return (IdentityResult.Failed(new IdentityError { Description = "Usuario, correo y contraseña son obligatorios." }), null);

            if (IdentitySeeder.EsCuentaInicial(usuario, correo))
                return (IdentityResult.Failed(new IdentityError { Description = "El nombre de usuario o correo no está disponible." }), null);

            var nuevo = new IdentityUser { UserName = usuario, Email = correo };
            var creado = await _userManager.CreateAsync(nuevo, clave);
            if (!creado.Succeeded)
            {
                return (creado, null);
            }

            // El rol se asigna con la constante del servidor, nunca con lo que llego del formulario
            var asignado = await _userManager.AddToRoleAsync(nuevo, RolesSistema.RolRegistroPublico);
            if (!asignado.Succeeded)
            {
                await _userManager.DeleteAsync(nuevo);
                return (asignado, null);
            }

            return (IdentityResult.Success, nuevo);
        }

        // DP-13: el Counter reserva por un cliente EXISTENTE. Se busca por correo o usuario y
        // solo se acepta una cuenta con rol Pasajero (nunca personal interno).
        public async Task<IdentityUser?> BuscarClienteAsync(string? correoOUsuario)
        {
            if (string.IsNullOrWhiteSpace(correoOUsuario)) return null;
            var texto = correoOUsuario.Trim();
            var usuario = await _userManager.FindByEmailAsync(texto) ?? await _userManager.FindByNameAsync(texto);
            if (usuario == null || !await _userManager.IsInRoleAsync(usuario, RolesSistema.Pasajero)) return null;
            if ((await _userManager.GetRolesAsync(usuario)).Any(rol => rol is RolesSistema.Superusuario or RolesSistema.Administrador or RolesSistema.Counter)) return null;
            return usuario;
        }

        // Cuentas creadas con un proveedor externo (Google): tambien quedan como Pasajero
        public async Task<IdentityResult> AsignarRolPublicoAsync(IdentityUser usuario)
        {
            if (await _userManager.IsInRoleAsync(usuario, RolesSistema.RolRegistroPublico))
            {
                return IdentityResult.Success;
            }
            return await _userManager.AddToRoleAsync(usuario, RolesSistema.RolRegistroPublico);
        }
    }
}
