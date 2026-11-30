using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(CatalogoMetadata))]
    public partial class Catalogo
    {
        [BsonIgnore]
        public string Texto => codigo + " - " + descripcion;

        // Un estado de asignacion ocupa asiento si el catalogo lo indica (PENDIENTE y CONFIRMADA)
        [BsonIgnore]
        public bool OcupaAsiento => ocupaInventario == true;
    }

    public class CatalogoMetadata
    {
        [Required(ErrorMessage = "El tipo es obligatorio.")]
        [StringLength(40)]
        [Display(Name = "Tipo")]
        public string tipo { get; set; } = default!;

        [Required(ErrorMessage = "El código es obligatorio.")]
        [StringLength(40)]
        [RegularExpression(@"^[A-Z0-9_]+$", ErrorMessage = "Use mayúsculas, números y guion bajo.")]
        [Display(Name = "Código")]
        public string codigo { get; set; } = default!;

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(150)]
        [Display(Name = "Descripción")]
        public string descripcion { get; set; } = default!;
    }
}
