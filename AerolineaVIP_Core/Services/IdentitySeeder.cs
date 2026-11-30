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

        private static readonly (string Usuario, string Correo, string Clave, string Rol)[] UsuariosIniciales =
        {
            ("superusuario", "superusuario@aerolineavip.com", "Super#2026",    RolesSistema.Superusuario),
            ("admin01",      "admin01@aerolineavip.com",      "Admin#2026",    RolesSistema.Administrador),
            ("counter01",    "counter01@aerolineavip.com",    "Counter#2026",  RolesSistema.Counter),
            ("pasajero01",   "pasajero01@aerolineavip.com",   "Pasajero#2026", RolesSistema.Pasajero)
        };

        public IdentitySeeder(RoleManager<IdentityRole> roleManager, UserManager<IdentityUser> userManager, ILogger<IdentitySeeder> logger)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _logger = logger;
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
            foreach (var (usuario, correo, clave, rol) in UsuariosIniciales)
            {
                var existente = await _userManager.FindByNameAsync(usuario);
                if (existente == null)
                {
                    existente = new IdentityUser { UserName = usuario, Email = correo, EmailConfirmed = true };
                    var creado = await _userManager.CreateAsync(existente, clave);
                    if (!creado.Succeeded)
                    {
                        RegistrarErrores(creado, "usuario " + usuario);
                        continue;
                    }
                }

                if (!await _userManager.IsInRoleAsync(existente, rol))
                {
                    var asignado = await _userManager.AddToRoleAsync(existente, rol);
                    RegistrarErrores(asignado, "asignacion de " + usuario + " al rol " + rol);
                }
            }
        }

        private void RegistrarErrores(IdentityResult resultado, string que)
        {
            if (!resultado.Succeeded)
            {
                _logger.LogError("No se pudo crear {Que}: {Errores}", que, string.Join("; ", resultado.Errors.Select(e => e.Description)));
            }
        }
    }
}
