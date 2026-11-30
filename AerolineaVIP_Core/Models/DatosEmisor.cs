using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    // Coleccion "datosEmisor": un solo documento con los datos del emisor de comprobantes
    [BsonIgnoreExtraElements]
    public partial class DatosEmisor
    {
        [Key]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string _id { get; set; } = default!;
        public int idSql { get; set; } = default!;
        public string nombreComercial { get; set; } = default!;
        public string identificacion { get; set; } = default!;
        public string direccion { get; set; } = default!;
        public string? telefono { get; set; }
        public string? correo { get; set; }
        public string leyendaComprobante { get; set; } = default!;
    }
}
