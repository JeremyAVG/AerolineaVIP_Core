using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AerolineaVIP_Core.Models;

public class Auditoria
{
    [BsonId]
    public ObjectId _id { get; set; }
    public string actorId { get; set; } = "";
    [BsonRepresentation(BsonType.ObjectId)]
    public string entidadId { get; set; } = "";
    public string tipoEntidad { get; set; } = "";
    public string operacion { get; set; } = "";
    public string resultado { get; set; } = "";
    public DateTime fechaUtc { get; set; }
}
