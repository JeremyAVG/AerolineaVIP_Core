#nullable disable

using System.ComponentModel.DataAnnotations;
using AerolineaVIP_Core.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AerolineaVIP_Core.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly CuentaService _cuentaService;
        private readonly ILogger<RegisterModel> _logger;

        public RegisterModel(SignInManager<IdentityUser> signInManager, CuentaService cuentaService, ILogger<RegisterModel> logger)
        {
            _signInManager = signInManager;
            _cuentaService = cuentaService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        // Roles que el visitante puede elegir (lo decide el servidor)
        public List<SelectListItem> RolesDisponibles { get; set; } = new();

        public class InputModel
        {
            [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
            [StringLength(50, MinimumLength = 3, ErrorMessage = "El usuario debe tener entre 3 y 50 caracteres.")]
            [RegularExpression(@"^[A-Za-z0-9._-]+$", ErrorMessage = "Use solo letras, números, punto, guion y guion bajo.")]
            [Display(Name = "Usuario")]
            public string UserName { get; set; }

            [Required(ErrorMessage = "El correo es obligatorio.")]
            [EmailAddress(ErrorMessage = "Ingrese un correo válido.")]
            [Display(Name = "Correo electrónico")]
            public string Email { get; set; }

            [Required(ErrorMessage = "La contraseña es obligatoria.")]
            [StringLength(100, ErrorMessage = "La contraseña debe tener al menos {2} caracteres.", MinimumLength = 8)]
            [DataType(DataType.Password)]
            [Display(Name = "Contraseña")]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Confirmar contraseña")]
            [Compare("Password", ErrorMessage = "La contraseña y su confirmación no coinciden.")]
            public string ConfirmPassword { get; set; }

            [Required(ErrorMessage = "Seleccione un rol.")]
            [Display(Name = "Rol")]
            public string Rol { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;
            await CargarAsync();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            await CargarAsync();

            if (ModelState.IsValid)
            {
                // La validacion del rol la hace el servicio en el servidor
                var (resultado, usuario) = await _cuentaService.RegistrarAsync(Input.UserName, Input.Email, Input.Password, Input.Rol);

                if (resultado.Succeeded && usuario != null)
                {
                    _logger.LogInformation("Cuenta creada con rol Pasajero.");
                    await _signInManager.SignInAsync(usuario, isPersistent: false);
                    return LocalRedirect(returnUrl);
                }

                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return Page();
        }

        private async Task CargarAsync()
        {
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            RolesDisponibles = _cuentaService.RolesDeRegistroPublico()
                .Select(r => new SelectListItem(r, r))
                .ToList();
        }
    }
}
