using Microsoft.AspNetCore.Identity.UI.Services;

namespace AerolineaVIP_Core.Services
{
    // Pantalla 4 (recuperación de acceso): envío de correo SIMULADO para el entorno académico.
    // No hay servidor SMTP: cada mensaje se guarda como archivo .html en App_Data/CorreosSimulados
    // (carpeta excluida de git). El contenido del correo no se escribe en el log.
    public class CorreoSimuladoService : IEmailSender
    {
        private readonly string _carpeta;
        private readonly ILogger<CorreoSimuladoService> _logger;

        public CorreoSimuladoService(IWebHostEnvironment entorno, ILogger<CorreoSimuladoService> logger)
        {
            _carpeta = Path.Combine(entorno.ContentRootPath, "App_Data", "CorreosSimulados");
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            Directory.CreateDirectory(_carpeta);
            var archivo = Path.Combine(_carpeta, DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N")[..8] + ".html");
            var contenido = "<!doctype html><meta charset=\"utf-8\"><title>" + System.Net.WebUtility.HtmlEncode(subject) + "</title>"
                + "<p><b>Para:</b> " + System.Net.WebUtility.HtmlEncode(email) + "</p><p><b>Asunto:</b> " + System.Net.WebUtility.HtmlEncode(subject) + "</p><hr>" + htmlMessage;
            await File.WriteAllTextAsync(archivo, contenido);
            _logger.LogInformation("Correo simulado guardado en {Archivo}", Path.GetFileName(archivo));
        }
    }
}
