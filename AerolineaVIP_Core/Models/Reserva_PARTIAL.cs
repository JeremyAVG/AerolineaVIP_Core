using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(Reserva.Metadata))]
    public partial class Reserva
    {
        [BsonIgnore]
        public string CodigoTexto => string.IsNullOrWhiteSpace(codigoReserva) ? "—" : codigoReserva;

        [BsonIgnore]
        public string CreacionTexto => fechaCreacion.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

        [BsonIgnore]
        public string ClaseEstado => estado switch
        {
            "CONFIRMADA" => "text-bg-success",
            "PENDIENTE" => "text-bg-warning",
            "CANCELADA" => "text-bg-danger",
            _ => "text-bg-secondary"
        };

        public static DateTime Vencimiento(DateTime creadaUtc, DateTime primeraSalidaUtc)
        {
            var limite = primeraSalidaUtc.AddHours(-2);
            var plazo = creadaUtc.AddHours(24);
            return limite < plazo ? limite : plazo;
        }

        // DP-07: una reserva pendiente vencida se considera expirada
        public bool EstaVencida(DateTime ahoraUtc)
        {
            return estado == "PENDIENTE" && fechaExpiracion != null && fechaExpiracion.Value <= ahoraUtc;
        }

        // PU-05: transiciones de estado permitidas
        public static bool TransicionPermitida(string actual, string nuevo)
        {
            return actual switch
            {
                "PENDIENTE" => nuevo is "CONFIRMADA" or "CANCELADA" or "EXPIRADA",
                "CONFIRMADA" => nuevo is "CANCELADA",
                _ => false
            };
        }

        public class Metadata
        {
            [Required(ErrorMessage = "El usuario titular es obligatorio.")]
            [Display(Name = "Titular")]
            public string usuarioId { get; set; } = default!;

            [Required(ErrorMessage = "El estado es obligatorio.")]
            [Display(Name = "Estado")]
            public string estado { get; set; } = default!;

            [Display(Name = "Código de reserva")]
            public string? codigoReserva { get; set; }

            [Display(Name = "Fecha de creación")]
            public DateTime fechaCreacion { get; set; }

            [Display(Name = "Expira")]
            public DateTime? fechaExpiracion { get; set; }
        }
    }
}
