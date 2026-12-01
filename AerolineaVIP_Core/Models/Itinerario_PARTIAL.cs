using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(ItinerarioMetadata))]
    public partial class Itinerario
    {
        [BsonIgnore, ValidateNever]
        public bool EstaActivo => estado == "ACTIVO";

        [BsonIgnore, ValidateNever]
        public int CantidadTramos => tramos.Count;

        // RF-052: los tramos se muestran siempre en su orden correcto
        public List<TramoItinerario> TramosOrdenados()
        {
            return tramos.OrderBy(t => t.orden).ToList();
        }

        // PU-03: la conexion es valida si el destino de un tramo coincide con el origen del siguiente
        public bool TieneContinuidad(IReadOnlyDictionary<string, Vuelo> vuelosPorId)
        {
            var ordenados = TramosOrdenados();
            for (var i = 0; i < ordenados.Count - 1; i++)
            {
                if (!vuelosPorId.TryGetValue(ordenados[i].vueloId, out var actual) ||
                    !vuelosPorId.TryGetValue(ordenados[i + 1].vueloId, out var siguiente))
                {
                    return false;
                }
                if (actual.ruta.destino.aeropuertoId != siguiente.ruta.origen.aeropuertoId)
                {
                    return false;
                }
            }
            return true;
        }
    }

    public class ItinerarioMetadata
    {
        [Required(ErrorMessage = "La referencia es obligatoria.")]
        [StringLength(30, ErrorMessage = "Máximo 30 caracteres.")]
        [Display(Name = "Referencia")]
        public string referencia { get; set; } = default!;

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(120, ErrorMessage = "Máximo 120 caracteres.")]
        [Display(Name = "Nombre")]
        public string nombre { get; set; } = default!;

        [Required(ErrorMessage = "El estado es obligatorio.")]
        [Display(Name = "Estado")]
        public string estado { get; set; } = default!;
    }
}
