using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(Catalogo.Metadata))]
    public partial class Catalogo
    {
        [BsonIgnore]
        public string Texto => codigo + " - " + descripcion;

        // Un estado de asignacion ocupa asiento si el catalogo lo indica (PENDIENTE y CONFIRMADA)
        [BsonIgnore]
        public bool OcupaAsiento => ocupaInventario == true;

        // Catálogos que el administrador puede ampliar. Los estados (reserva, vuelo, asignación, pago...)
        // son fijos porque las reglas de negocio dependen de sus códigos.
        public static readonly string[] TiposExtensibles = { "TipoDocumentoIdentidad", "MarcaTarjeta" };

        [BsonIgnore]
        public bool EsExtensible => TiposExtensibles.Contains(tipo);

        [BsonIgnore]
        public string ActivoTexto => activo == false || activa == false ? "Inactivo" : "Activo";

        public class Metadata
        {
            [Required(ErrorMessage = "El tipo es obligatorio.")]
            [StringLength(40, ErrorMessage = "Máximo 40 caracteres.")]
            [Display(Name = "Tipo")]
            public string tipo { get; set; } = default!;

            [Required(ErrorMessage = "El código es obligatorio.")]
            [StringLength(40, ErrorMessage = "Máximo 40 caracteres.")]
            [RegularExpression(@"^[A-Z0-9_]+$", ErrorMessage = "Use mayúsculas, números y guion bajo.")]
            [Display(Name = "Código")]
            public string codigo { get; set; } = default!;

            [Required(ErrorMessage = "La descripción es obligatoria.")]
            [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
            [Display(Name = "Descripción")]
            public string descripcion { get; set; } = default!;
        }
    }
}
