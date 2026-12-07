using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(Compra.Metadata))]
    public partial class Compra
    {
        [BsonIgnore]
        public string ImporteTexto => "$ " + importe.ToString("N2", CultureInfo.InvariantCulture);

        // RT-04: una compra solo esta pagada si existe un pago APROBADO (la existencia de la reserva no basta)
        [BsonIgnore]
        public bool TienePagoAprobado => pagos.Any(p => p.estado == "APROBADO");

        [BsonIgnore]
        public bool EstaPagada => estado == "PAGADA" && TienePagoAprobado;

        // DP-06: el pago simulado se rechaza si la tarjeta termina en 0000
        public static bool PagoSimuladoRechazado(string ultimosCuatroDigitos)
        {
            return ultimosCuatroDigitos == "0000";
        }

        public static decimal CalcularImporte(IEnumerable<Asignacion> asignaciones) =>
            asignaciones.Where(a => a.OcupaAsiento).Sum(a => a.importeTramo);

        public static decimal CalcularReembolso(decimal importe, bool vueloCancelado) =>
            decimal.Round(importe * (vueloCancelado ? 1m : .8m), 2);

        public class Metadata
        {
            [Range(0.01, 1000000, ErrorMessage = "El importe debe ser mayor que cero.")]
            [Display(Name = "Importe")]
            public decimal importe { get; set; }

            [Required(ErrorMessage = "La moneda es obligatoria.")]
            [Display(Name = "Moneda")]
            public string moneda { get; set; } = default!;

            [Required(ErrorMessage = "El estado es obligatorio.")]
            [Display(Name = "Estado")]
            public string estado { get; set; } = default!;

            [Required(ErrorMessage = "La clave de idempotencia es obligatoria.")]
            [Display(Name = "Clave de idempotencia")]
            public string claveIdempotencia { get; set; } = default!;

            [Display(Name = "Fecha de compra")]
            public DateTime fechaCompra { get; set; }
        }
    }
}
