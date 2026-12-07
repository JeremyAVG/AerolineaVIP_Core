using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    [ModelMetadataType(typeof(Pasajero.Metadata))]
    public partial class Pasajero
    {
        [BsonIgnore, ValidateNever]
        public List<ViajePasajero> Viajes { get; set; } = new();

        [BsonIgnore, ValidateNever]
        public string NombreCompleto => nombres + " " + apellidos;

        [BsonIgnore, ValidateNever]
        public string DocumentoTexto => tipoDocumento.descripcion + ": " + numeroDocumento;

        [BsonIgnore, ValidateNever]
        public string FechaNacimientoTexto => fechaNacimiento == null ? "No registrada" : fechaNacimiento.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        [BsonIgnore, ValidateNever]
        public string EdadTexto => CalcularEdad() == null ? "—" : CalcularEdad() + " años";

        [BsonIgnore, ValidateNever]
        public string CorreoTexto => string.IsNullOrWhiteSpace(correo) ? "—" : correo;

        [BsonIgnore, ValidateNever]
        public string TelefonoTexto => string.IsNullOrWhiteSpace(telefono) ? "—" : telefono;

        [BsonIgnore, ValidateNever]
        public string RegistroTexto => fechaRegistro.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

        private int? CalcularEdad()
        {
            if (fechaNacimiento == null)
            {
                return null;
            }
            var hoy = DateTime.Today;
            var edad = hoy.Year - fechaNacimiento.Value.Year;
            if (fechaNacimiento.Value.Date > hoy.AddYears(-edad))
            {
                edad--;
            }
            return edad;
        }

        // Une las asignaciones del pasajero con los datos del vuelo (referencia vueloId)
        public void CalcularViajes(IEnumerable<Asignacion> asignaciones, IEnumerable<Vuelo> vuelos)
        {
            var vuelosPorId = vuelos.ToDictionary(v => v._id);

            Viajes = asignaciones
                .Where(a => vuelosPorId.ContainsKey(a.vueloId))
                .Select(a => new ViajePasajero
                {
                    VueloId = a.vueloId,
                    Fecha = vuelosPorId[a.vueloId].fechaOperacion,
                    FechaTexto = vuelosPorId[a.vueloId].FechaTexto,
                    Ruta = vuelosPorId[a.vueloId].RutaTexto,
                    Asiento = a.numeroAsiento,
                    ImporteTexto = "$ " + a.importeTramo.ToString("N2", CultureInfo.InvariantCulture),
                    Estado = a.estado
                })
                .OrderBy(v => v.Fecha)
                .ToList();
        }

        public bool DatosDeReservaValidos()
        {
            var datos = new Metadata
            {
                numeroDocumento = numeroDocumento,
                nombres = nombres,
                apellidos = apellidos,
                correo = correo
            };
            return Validator.TryValidateObject(datos, new ValidationContext(datos), null, true);
        }

        public class Metadata
        {
            [Required(ErrorMessage = "El número de documento es obligatorio.")]
            [StringLength(20, MinimumLength = 5, ErrorMessage = "El documento debe tener entre 5 y 20 caracteres.")]
            [Display(Name = "Número de documento")]
            public string numeroDocumento { get; set; } = default!;

            [Required(ErrorMessage = "Los nombres son obligatorios.")]
            [StringLength(80, ErrorMessage = "Máximo 80 caracteres.")]
            [Display(Name = "Nombres")]
            public string nombres { get; set; } = default!;

            [Required(ErrorMessage = "Los apellidos son obligatorios.")]
            [StringLength(80, ErrorMessage = "Máximo 80 caracteres.")]
            [Display(Name = "Apellidos")]
            public string apellidos { get; set; } = default!;

            [DataType(DataType.Date)]
            [Display(Name = "Fecha de nacimiento")]
            public DateTime? fechaNacimiento { get; set; }

            [StringLength(200, ErrorMessage = "El correo admite hasta 200 caracteres.")]
            [EmailAddress(ErrorMessage = "Ingrese un correo válido.")]
            [Display(Name = "Correo")]
            public string? correo { get; set; }

            [Phone(ErrorMessage = "Ingrese un teléfono válido.")]
            [Display(Name = "Teléfono")]
            public string? telefono { get; set; }

            [Display(Name = "Fecha de registro")]
            public DateTime fechaRegistro { get; set; }
        }
    }

    public class ViajePasajero
    {
        public string VueloId { get; set; } = "";
        public DateTime Fecha { get; set; }
        public string FechaTexto { get; set; } = "";
        public string Ruta { get; set; } = "";
        public int Asiento { get; set; }
        public string ImporteTexto { get; set; } = "";
        public string Estado { get; set; } = "";
    }
}
