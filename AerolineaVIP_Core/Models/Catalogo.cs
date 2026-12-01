using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models
{
    // Coleccion "catalogos": estados, tipos, monedas, metodos de pago, etc. (campo "tipo")
    [BsonIgnoreExtraElements]
    public partial class Catalogo
    {
        [Key]
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string _id { get; set; } = default!;
        public string tipo { get; set; } = default!;
        public string codigo { get; set; } = default!;
        public string descripcion { get; set; } = default!;
        [BsonIgnoreIfNull] // el validador $jsonSchema no admite null en estos campos
        public bool? ocupaInventario { get; set; }
        [BsonIgnoreIfNull]
        public string? estadoVisual { get; set; }
        [BsonIgnoreIfNull]
        public bool? activo { get; set; }
        [BsonIgnoreIfNull]
        public bool? activa { get; set; }
        [BsonIgnoreIfNull]
        public int? longitudNumero { get; set; }
        [BsonIgnoreIfNull]
        public int? longitudCodigoSeguridad { get; set; }
        [BsonIgnoreIfNull]
        public string? prefijosReferencia { get; set; }
        [BsonIgnoreIfNull]
        public string? rutaLogo { get; set; }
    }
}
