using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using MongoDB.Driver;

namespace AerolineaVIP_Core.Services;

public class InicioService(AerolineaMongoContext context)
{
    public async Task<List<Aeropuerto>> AeropuertosAsync() =>
        await context.Aeropuertos.Find(Builders<Aeropuerto>.Filter.Empty).SortBy(a => a.localidad).ToListAsync();
}
