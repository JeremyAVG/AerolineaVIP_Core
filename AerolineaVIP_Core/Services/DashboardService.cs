using System.Globalization;
using System.Text;
using AerolineaVIP_Core.Data;
using AerolineaVIP_Core.Models;
using MongoDB.Driver;

namespace AerolineaVIP_Core.Services;

// MOD-12 (pantalla 17) y pantalla 21: indicadores y reportes calculados en MongoDB, solo lectura
public class DashboardService(AerolineaMongoContext context)
{
    public static readonly string[] Agrupaciones = { "ruta", "vuelo", "estado", "dia" };

    private static DateTime Inicio(DateTime? fecha, int diasAtras) => DateTime.SpecifyKind((fecha ?? DateTime.UtcNow.Date.AddDays(-diasAtras)).Date, DateTimeKind.Utc);
    private static DateTime Fin(DateTime? fecha) => DateTime.SpecifyKind((fecha ?? DateTime.UtcNow.Date).Date.AddDays(1), DateTimeKind.Utc);

    public async Task<(Dictionary<string, decimal> Indicadores, List<Compra> Compras)> ObtenerAsync(DateTime? desde = null, DateTime? hasta = null, string? estadoCompra = null)
    {
        var inicio = Inicio(desde, 30); var fin = Fin(hasta);
        var hoy = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        var vuelos = await context.Vuelos.Find(v => (v.estado == "PROGRAMADO" || v.estado == "CONFIRMADO") && v.fechaOperacion >= hoy).ToListAsync();
        var ids = vuelos.Select(v => v._id).ToList();
        var asignaciones = await context.ObtenerAsignacionesQueOcupanAsync(Builders<Asignacion>.Filter.In(a => a.vueloId, ids));
        var capacidad = vuelos.Sum(v => v.aeronave?.capacidadAsientos ?? 0);
        var filtroCompras = Builders<Compra>.Filter.Gte(c => c.fechaCompra, inicio) & Builders<Compra>.Filter.Lt(c => c.fechaCompra, fin);
        if (!string.IsNullOrWhiteSpace(estadoCompra)) filtroCompras &= Builders<Compra>.Filter.Eq(c => c.estado, estadoCompra);
        var compras = await context.Compras.Find(filtroCompras).SortByDescending(c => c.fechaCompra).ToListAsync();
        var indicadores = new Dictionary<string, decimal>
        {
            ["Vuelos programados desde hoy"] = vuelos.Count,
            ["Aeronaves disponibles"] = await context.Aeronaves.CountDocumentsAsync(a => a.estado == "DISPONIBLE"),
            ["Ocupación próximos vuelos (%)"] = capacidad == 0 ? 0 : Math.Round(asignaciones.Count * 100m / capacidad, 1),
            ["Reservas activas"] = await context.Reservas.CountDocumentsAsync(r => r.estado == "PENDIENTE" || r.estado == "CONFIRMADA"),
            ["Compras en el periodo"] = compras.Count,
            ["Ventas pagadas (USD)"] = compras.Where(c => c.EstaPagada).Sum(c => c.importe)
        };
        return (indicadores, compras.Take(20).ToList());
    }

    // Pantalla 21: reporte agrupado por ruta, vuelo, estado de reserva o día de creación
    public async Task<List<(string Grupo, int Reservas, int Pasajeros, decimal Vendido, decimal Reembolsado)>> ReporteAsync(DateTime? desde, DateTime? hasta, string? agrupacion)
    {
        var inicio = Inicio(desde, 30); var fin = Fin(hasta);
        var criterio = Agrupaciones.Contains(agrupacion) ? agrupacion! : "ruta";
        var reservas = await context.Reservas.Find(r => r.fechaCreacion >= inicio && r.fechaCreacion < fin).ToListAsync();
        var idsReserva = reservas.Select(r => r._id).ToList();
        var asignaciones = await context.Asignaciones.Find(Builders<Asignacion>.Filter.In(a => a.reservaId, idsReserva)).ToListAsync();
        var compras = (await context.Compras.Find(Builders<Compra>.Filter.In(c => c.reservaId, idsReserva)).ToListAsync())
            .GroupBy(c => c.reservaId).ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.fechaCompra).First());
        var vuelos = (await context.Vuelos.Find(Builders<Vuelo>.Filter.In(v => v._id, asignaciones.Select(a => a.vueloId).Distinct())).ToListAsync()).ToDictionary(v => v._id);
        var reservaPorId = reservas.ToDictionary(r => r._id);

        string Clave(Asignacion a)
        {
            var v = vuelos.GetValueOrDefault(a.vueloId);
            var r = reservaPorId[a.reservaId];
            return criterio switch
            {
                "vuelo" => v == null ? "Sin vuelo" : v.FechaTexto + " " + v.RutaTexto + " " + v.HorarioTexto,
                "estado" => r.estado,
                "dia" => r.fechaCreacion.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                _ => v?.RutaTexto ?? "Sin vuelo"
            };
        }

        // Vendido: importe de tramos de reservas con pago aprobado vigente; reembolsado: proporcional al tramo
        decimal Vendido(Asignacion a) => compras.TryGetValue(a.reservaId, out var c) && c.EstaPagada ? a.importeTramo : 0m;
        decimal Reembolsado(Asignacion a) => compras.TryGetValue(a.reservaId, out var c) && c.importeReembolso > 0 && c.importe > 0
            ? decimal.Round(a.importeTramo * c.importeReembolso!.Value / c.importe, 2) : 0m;

        return asignaciones.GroupBy(Clave)
            .Select(g => (g.Key, g.Select(a => a.reservaId).Distinct().Count(), g.Count(a => a.estado != "LIBERADA" && a.estado != "CANCELADA"),
                g.Sum(Vendido), g.Sum(Reembolsado)))
            .OrderBy(f => f.Key).ToList();
    }

    public async Task<byte[]> ReporteCsvAsync(DateTime? desde, DateTime? hasta, string? agrupacion)
    {
        var filas = await ReporteAsync(desde, hasta, agrupacion);
        var csv = new StringBuilder("Grupo;Reservas;Pasajeros activos;Vendido USD;Reembolsado USD\n");
        foreach (var f in filas)
            csv.Append('"').Append(f.Grupo.Replace("\"", "\"\"")).Append("\";").Append(f.Reservas).Append(';').Append(f.Pasajeros).Append(';')
               .Append(f.Vendido.ToString("0.00", CultureInfo.InvariantCulture)).Append(';').Append(f.Reembolsado.ToString("0.00", CultureInfo.InvariantCulture)).Append('\n');
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }
}
