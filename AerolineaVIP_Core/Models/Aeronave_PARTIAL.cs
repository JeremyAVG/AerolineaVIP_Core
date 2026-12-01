using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(AeronaveMetadata))]
    public partial class Aeronave
    {
        [BsonIgnore, ValidateNever]
        public string AsientosTexto => string.Join(" · ", asientos.OrderBy(a => a.numeroAsiento).Select(a => a.codigo));

        // RT-01: la flota se limita a aeronaves de maximo 7 asientos
        public const int CapacidadMaxima = 7;

        [BsonIgnore, ValidateNever]
        public string ModeloTexto => modelo.fabricante + " " + modelo.nombre;

        [BsonIgnore, ValidateNever]
        public bool EstaDisponible => estado == "DISPONIBLE";

        // RF-020: una aeronave no disponible no se puede asignar a un vuelo
        public bool PuedeAsignarse()
        {
            return EstaDisponible && asientos.Count <= CapacidadMaxima;
        }
    }

    public class AeronaveMetadata
    {
        [Required(ErrorMessage = "La matrícula es obligatoria.")]
        [StringLength(20, ErrorMessage = "Máximo 20 caracteres.")]
        [Display(Name = "Matrícula")]
        public string matricula { get; set; } = default!;

        [Required(ErrorMessage = "El estado es obligatorio.")]
        [Display(Name = "Estado")]
        public string estado { get; set; } = default!;
    }
}
