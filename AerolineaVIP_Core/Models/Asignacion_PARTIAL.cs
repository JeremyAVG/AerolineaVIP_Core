using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(Asignacion.Metadata))]
    public partial class Asignacion
    {
        // Estados que ocupan un asiento (los mismos que usa el indice unico ux_asiento_activo_por_vuelo)
        public static readonly string[] EstadosActivos = { "PENDIENTE", "CONFIRMADA" };

        [BsonIgnore]
        public bool OcupaAsiento => EstadosActivos.Contains(estado);

        [BsonIgnore]
        public bool TieneCheckIn => checkIn != null && checkIn.estado == "COMPLETADO";

        [BsonIgnore]
        public string ImporteTexto => "$ " + importeTramo.ToString("N2", CultureInfo.InvariantCulture);

        // DP-11: distribución física del Phenom 300E (no existe 1I por la puerta)
        private static readonly string[] CodigosAsiento = { "", "1D", "2D", "2I", "3D", "3I", "4D", "4I" };

        public static string CodigoAsiento(int numero) => numero >= 1 && numero <= 7 ? CodigosAsiento[numero] : numero.ToString();

        [BsonIgnore]
        public string AsientoTexto => CodigoAsiento(numeroAsiento);

        [BsonIgnore]
        public string CheckInTexto => checkIn == null ? "Pendiente" : checkIn.estado == "COMPLETADO" ? "Completado" : "Anulado";

        // PU-04: el asiento debe existir en la aeronave (1 a 7)
        public static bool AsientoValido(int numeroAsiento)
        {
            return numeroAsiento >= 1 && numeroAsiento <= Vuelo.CapacidadMaximaPorVuelo;
        }

        public class Metadata
        {
            [Range(1, 7, ErrorMessage = "El asiento debe estar entre 1 y 7.")]
            [Display(Name = "Asiento")]
            public int numeroAsiento { get; set; }

            [Range(0, 100000, ErrorMessage = "El importe no es válido.")]
            [Display(Name = "Importe")]
            public decimal importeTramo { get; set; }

            [Required(ErrorMessage = "El estado es obligatorio.")]
            [Display(Name = "Estado")]
            public string estado { get; set; } = default!;
        }
    }
}
