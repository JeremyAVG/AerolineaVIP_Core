using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(Aeropuerto.Metadata))]
    public partial class Aeropuerto
    {
        [BsonIgnore, ValidateNever]
        public string Texto => codigoIATA + " - " + nombre + " (" + localidad + ")";

        [BsonIgnore, ValidateNever]
        public string EstadoTexto => activo ? "Activo" : "Inactivo";

        // Resumen que se guarda dentro de rutas y vuelos
        public AeropuertoResumen ComoResumen()
        {
            return new AeropuertoResumen { aeropuertoId = _id, codigoIATA = codigoIATA, nombre = nombre, localidad = localidad };
        }

        public class Metadata
        {
            [Required(ErrorMessage = "El código IATA es obligatorio.")]
            [RegularExpression(@"^[A-Z]{3}$", ErrorMessage = "El código IATA debe tener 3 letras mayúsculas.")]
            [Display(Name = "Código IATA")]
            public string codigoIATA { get; set; } = default!;

            [Required(ErrorMessage = "El nombre es obligatorio.")]
            [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
            [Display(Name = "Nombre")]
            public string nombre { get; set; } = default!;

            [Required(ErrorMessage = "La localidad es obligatoria.")]
            [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
            [Display(Name = "Localidad")]
            public string localidad { get; set; } = default!;

            [Display(Name = "Activo")]
            public bool activo { get; set; }
        }
    }
}
