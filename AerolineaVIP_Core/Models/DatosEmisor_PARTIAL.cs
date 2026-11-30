using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(DatosEmisorMetadata))]
    public partial class DatosEmisor
    {
        [BsonIgnore]
        public string Encabezado => nombreComercial + " · " + identificacion;
    }

    public class DatosEmisorMetadata
    {
        [Required(ErrorMessage = "El nombre comercial es obligatorio.")]
        [StringLength(120)]
        [Display(Name = "Nombre comercial")]
        public string nombreComercial { get; set; } = default!;

        [Required(ErrorMessage = "La identificación es obligatoria.")]
        [StringLength(20)]
        [Display(Name = "Identificación")]
        public string identificacion { get; set; } = default!;

        [Required(ErrorMessage = "La dirección es obligatoria.")]
        [StringLength(200)]
        [Display(Name = "Dirección")]
        public string direccion { get; set; } = default!;

        [EmailAddress(ErrorMessage = "Ingrese un correo válido.")]
        [Display(Name = "Correo")]
        public string? correo { get; set; }

        [Required(ErrorMessage = "La leyenda del comprobante es obligatoria.")]
        [Display(Name = "Leyenda del comprobante")]
        public string leyendaComprobante { get; set; } = default!;
    }
}
