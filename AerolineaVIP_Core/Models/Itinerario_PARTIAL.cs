using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(Itinerario.Metadata))]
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

        public static bool ConexionGalapagosValida(IReadOnlyList<Vuelo> vuelos, int minutosConexion)
        {
            if (vuelos.Count != 2 || vuelos.Any(v => !v.EsTramoDominical || !v.HorarioValido || v.aeronave == null))
                return false;

            var primero = vuelos[0];
            var segundo = vuelos[1];
            var origen = primero.ruta.origen.codigoIATA;
            var destino = segundo.ruta.destino.codigoIATA;
            return (origen, destino) is ("UIO", "GPS") or ("GPS", "UIO") &&
                primero.ruta.destino.codigoIATA == "GYE" && segundo.ruta.origen.codigoIATA == "GYE" &&
                primero.ruta.destino.aeropuertoId == segundo.ruta.origen.aeropuertoId &&
                primero.fechaOperacion.Date == segundo.fechaOperacion.Date &&
                primero.aeronave!.aeronaveId == segundo.aeronave!.aeronaveId &&
                segundo.SalidaUtc >= primero.LlegadaUtc.AddMinutes(minutosConexion);
        }

        public class Metadata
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
}
