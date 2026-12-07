using AerolineaVIP_Core.Models;
using Microsoft.AspNetCore.Identity;

namespace AerolineaVIP_Core.Services
{
    // Crea por codigo los roles y los usuarios iniciales al arrancar la aplicacion.
    // Es idempotente: si ya existen, no los duplica ni les cambia la contrasena.
    public class IdentitySeeder
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<IdentitySeeder> _logger;
        private readonly IConfiguration _configuracion;

        private static readonly (string Usuario, string Correo, string Rol)[] UsuariosIniciales =
        {
            ("superusuario", "superusuario@aerolineavip.com", RolesSistema.Superusuario),
            ("admin01",      "admin01@aerolineavip.com", RolesSistema.Administrador),
            ("counter01",    "counter01@aerolineavip.com", RolesSistema.Counter),
            ("pasajero01",   "pasajero01@aerolineavip.com", RolesSistema.Pasajero)
        };

        public IdentitySeeder(RoleManager<IdentityRole> roleManager, UserManager<IdentityUser> userManager, ILogger<IdentitySeeder> logger, IConfiguration configuracion)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _logger = logger;
            _configuracion = configuracion;
        }

        public async Task SembrarAsync()
        {
            await SembrarRolesAsync();
            await SembrarUsuariosAsync();
        }

        private async Task SembrarRolesAsync()
        {
            foreach (var rol in RolesSistema.Todos)
            {
                if (await _roleManager.RoleExistsAsync(rol))
                {
                    continue;
                }
                var resultado = await _roleManager.CreateAsync(new IdentityRole(rol));
                RegistrarErrores(resultado, "rol " + rol);
            }
        }

        private async Task SembrarUsuariosAsync()
        {
            foreach (var (usuario, correo, rol) in UsuariosIniciales)
            {
                var clave = _configuracion["UsuariosIniciales:" + usuario];
                if (string.IsNullOrWhiteSpace(clave) || await _userManager.FindByNameAsync(usuario) != null)
                    continue;

                var nuevo = new IdentityUser { UserName = usuario, Email = correo, EmailConfirmed = true };
                var creado = await _userManager.CreateAsync(nuevo, clave);
                RegistrarErrores(creado, "usuario " + usuario);
                if (!creado.Succeeded) continue;

                var asignado = await _userManager.AddToRoleAsync(nuevo, rol);
                if (!asignado.Succeeded)
                {
                    await _userManager.DeleteAsync(nuevo);
                    RegistrarErrores(asignado, "asignación de " + usuario + " al rol " + rol);
                }
            }
        }

        public static bool EsCuentaInicial(string? usuario, string? correo) =>
            UsuariosIniciales.Any(cuenta =>
                string.Equals(cuenta.Usuario, usuario, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cuenta.Correo, correo, StringComparison.OrdinalIgnoreCase));

        private void RegistrarErrores(IdentityResult resultado, string que)
        {
            if (!resultado.Succeeded)
            {
                _logger.LogError("No se pudo crear {Que}: {Errores}", que, string.Join("; ", resultado.Errors.Select(e => e.Description)));
            }
        }
    }
}
