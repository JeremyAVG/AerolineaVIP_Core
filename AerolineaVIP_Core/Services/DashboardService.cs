using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using MongoDB.Driver;

namespace AerolineaVIP_Core.Services;

public class DashboardService(AerolineaMongoContext context)
{
    public async Task<(Dictionary<string, decimal> Indicadores, List<Compra> Compras)> ObtenerAsync()
    {
        var vuelos = await context.Vuelos.Find(v => v.estado == "PROGRAMADO" || v.estado == "CONFIRMADO").ToListAsync();
        var ids = vuelos.Select(v => v._id).ToList();
        var asignaciones = await context.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.In(a => a.vueloId, ids));
        var capacidad = vuelos.Sum(v => v.aeronave?.capacidadAsientos ?? 0);
        var indicadores = new Dictionary<string, decimal>
        {
            ["Vuelos programados"] = vuelos.Count,
            ["Aeronaves disponibles"] = await context.Aeronaves.CountDocumentsAsync(a => a.estado == "DISPONIBLE"),
            ["Ocupación (%)"] = capacidad == 0 ? 0 : Math.Round(asignaciones.Count * 100m / capacidad, 1),
            ["Reservas activas"] = await context.Reservas.CountDocumentsAsync(r => r.estado == "PENDIENTE" || r.estado == "CONFIRMADA"),
            ["Compras últimos 7 días"] = await context.Compras.CountDocumentsAsync(c => c.fechaCompra >= DateTime.UtcNow.AddDays(-7))
        };
        var compras = await context.Compras.Find(Builders<Compra>.Filter.Empty).SortByDescending(c => c.fechaCompra).Limit(10).ToListAsync();
        return (indicadores, compras);
    }
}
