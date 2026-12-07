using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(Ruta.Metadata))]
    public partial class Ruta
    {
        private static readonly string[] Dias = { "", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo" };

        [BsonIgnore, ValidateNever]
        public string RutaTexto => origen.codigoIATA + " → " + destino.codigoIATA;

        [BsonIgnore, ValidateNever]
        public string TarifaTexto => "$ " + tarifaReferencial.ToString("N2", CultureInfo.InvariantCulture);

        [BsonIgnore, ValidateNever]
        public string DiasTexto => frecuencias.Count == 0
            ? "Sin frecuencias"
            : string.Join(", ", frecuencias.Where(f => f.activa).Select(f => f.diaSemana).Distinct().OrderBy(d => d).Select(NombreDia));

        // RT-02: un vuelo solo se programa en los dias autorizados por la frecuencia de la ruta
        public bool OperaEnFecha(DateTime fecha)
        {
            var dia = fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;
            return frecuencias.Any(f => f.activa && f.diaSemana == dia);
        }

        private static string NombreDia(int dia)
        {
            return dia >= 1 && dia <= 7 ? Dias[dia] : "";
        }

        public class Metadata
        {
            [Required(ErrorMessage = "La tarifa es obligatoria.")]
            [Range(0.01, 100000, ErrorMessage = "La tarifa debe ser mayor que cero.")]
            [Display(Name = "Tarifa referencial (USD)")]
            public decimal tarifaReferencial { get; set; }

            [Display(Name = "Activa")]
            public bool activa { get; set; }
        }
    }
}
