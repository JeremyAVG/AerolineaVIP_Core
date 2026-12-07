using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(Aeronave.Metadata))]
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
            return EstaDisponible && modelo.capacidadAsientos == CapacidadMaxima &&
                asientos.Count == CapacidadMaxima &&
                asientos.Select(a => a.numeroAsiento).Distinct().Count() == CapacidadMaxima &&
                asientos.All(a => Asignacion.AsientoValido(a.numeroAsiento));
        }

        public class Metadata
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
}
