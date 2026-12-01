using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(VueloMetadata))]
    public partial class Vuelo
    {
        // RT-01: maximo 7 asientos por vuelo
        public const int CapacidadMaximaPorVuelo = 7;

        private static readonly string[] Dias = { "", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo" };

        [BsonIgnore, ValidateNever]
        public int AsientosOcupados { get; set; }

        [BsonIgnore, ValidateNever]
        public List<AsientoVuelo> Asientos { get; set; } = new();

        [BsonIgnore, ValidateNever]
        public decimal Precio => ruta.tarifaReferencial;

        [BsonIgnore, ValidateNever]
        public string PrecioTexto => "$ " + Precio.ToString("N2", CultureInfo.InvariantCulture);

        [BsonIgnore, ValidateNever]
        public string RutaTexto => ruta.origen.codigoIATA + " → " + ruta.destino.codigoIATA;

        [BsonIgnore, ValidateNever]
        public string OrigenTexto => ruta.origen.nombre + " (" + ruta.origen.localidad + ")";

        [BsonIgnore, ValidateNever]
        public string DestinoTexto => ruta.destino.nombre + " (" + ruta.destino.localidad + ")";

        [BsonIgnore, ValidateNever]
        public string FechaTexto => fechaOperacion.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        [BsonIgnore, ValidateNever]
        public string DiaTexto => frecuencia.diaSemana >= 1 && frecuencia.diaSemana <= 7 ? Dias[frecuencia.diaSemana] : "";

        [BsonIgnore, ValidateNever]
        public string HorarioTexto => Hora(frecuencia.horaSalida) + " - " + Hora(frecuencia.horaLlegada);

        [BsonIgnore, ValidateNever]
        public bool TieneAeronave => aeronave != null;

        [BsonIgnore, ValidateNever]
        public string AeronaveTexto => aeronave == null ? "Sin aeronave asignada" : aeronave.matricula + " · " + aeronave.fabricante + " " + aeronave.modelo;

        [BsonIgnore, ValidateNever]
        public int? Capacidad => aeronave?.capacidadAsientos;

        [BsonIgnore, ValidateNever]
        public int? AsientosDisponibles => aeronave == null ? null : Math.Max(0, aeronave.capacidadAsientos - AsientosOcupados);

        [BsonIgnore, ValidateNever]
        public string DisponibilidadTexto => AsientosDisponibles == null ? "Sin aeronave" : AsientosDisponibles + " de " + Capacidad;

        [BsonIgnore, ValidateNever]
        public string ClaseDisponibilidad => AsientosDisponibles == null ? "text-bg-secondary" : AsientosDisponibles == 0 ? "text-bg-danger" : "text-bg-success";

        // Las frecuencias se expresan en hora continental de Ecuador (UTC-5)
        [BsonIgnore, ValidateNever]
        public DateTime SalidaUtc => DateTime.SpecifyKind(fechaOperacion.Date.Add(TimeSpan.Parse(frecuencia.horaSalida, CultureInfo.InvariantCulture)).AddHours(5), DateTimeKind.Utc);

        // DP-07: se reserva hasta dos horas antes de la salida, con asientos libres y vuelo habilitado
        [BsonIgnore, ValidateNever]
        public bool AdmiteReserva => (estado == "PROGRAMADO" || estado == "CONFIRMADO") && AsientosDisponibles > 0 && SalidaUtc.AddHours(-2) > DateTime.UtcNow;

        // DP-09: los vuelos del domingo solo se venden dentro de un itinerario
        [BsonIgnore, ValidateNever]
        public bool EsTramoDominical => frecuencia.diaSemana == 7;

        // Precio total de un itinerario: suma de tarifas de sus tramos (DP-04)
        public static string PrecioTotalTexto(IEnumerable<Vuelo> tramos) => "$ " + tramos.Sum(v => v.Precio).ToString("N2", CultureInfo.InvariantCulture);

        private static string Hora(string hora)
        {
            return hora.Length >= 5 ? hora.Substring(0, 5) : hora;
        }

        // Cuenta cuantos asientos ocupa cada vuelo y lo asigna a cada vuelo de la lista
        public static void CalcularOcupacion(IEnumerable<Vuelo> vuelos, IEnumerable<Asignacion> asignacionesQueOcupan)
        {
            var ocupadosPorVuelo = asignacionesQueOcupan
                .GroupBy(a => a.vueloId)
                .ToDictionary(g => g.Key, g => g.Count());

            foreach (var vuelo in vuelos)
            {
                vuelo.AsientosOcupados = ocupadosPorVuelo.GetValueOrDefault(vuelo._id, 0);
            }
        }

        // Arma el listado de asientos de la aeronave marcando los ocupados
        public void CalcularAsientos(Aeronave? aeronaveCompleta, IEnumerable<Asignacion> asignacionesQueOcupan)
        {
            var numerosOcupados = asignacionesQueOcupan
                .Where(a => a.vueloId == _id)
                .Select(a => a.numeroAsiento)
                .ToHashSet();

            AsientosOcupados = numerosOcupados.Count;
            Asientos = aeronaveCompleta == null
                ? new List<AsientoVuelo>()
                : aeronaveCompleta.asientos
                    .OrderBy(a => a.numeroAsiento)
                    .Select(a => new AsientoVuelo
                    {
                        Codigo = a.codigo,
                        Ubicacion = a.ubicacion,
                        Ocupado = numerosOcupados.Contains(a.numeroAsiento)
                    })
                    .ToList();
        }
    }

    public class VueloMetadata
    {
        [Required(ErrorMessage = "La fecha del vuelo es obligatoria.")]
        [DataType(DataType.Date)]
        [Display(Name = "Fecha")]
        public DateTime fechaOperacion { get; set; }

        [Required(ErrorMessage = "El estado es obligatorio.")]
        [Display(Name = "Estado")]
        public string estado { get; set; } = default!;
    }

    public class AsientoVuelo
    {
        public string Codigo { get; set; } = "";
        public string Ubicacion { get; set; } = "";
        public bool Ocupado { get; set; }
        public string EstadoTexto => Ocupado ? "Ocupado" : "Disponible";
        public string ClaseEstado => Ocupado ? "text-bg-danger" : "text-bg-success";
    }
}
