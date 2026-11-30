using ConviTEC.Services.Delivery;
using ConviTEC.Services.Sales;

namespace ConviTEC.Services.Orders;

/// <summary>Endpoints de distribución (Dijkstra), ventas y estadísticas que usa el frontend.</summary>
public static class EntregasEndpoints
{
    public static void MapEntregas(this WebApplication app)
    {
        // Estado del vehículo y destinos pendientes con el tiempo mínimo calculado por Dijkstra desde la ubicación actual.
        app.MapGet("/api/entregas/estado", (ServicioEntregas entregas) =>
            Results.Json(new { estado = entregas.Estado(), candidatos = entregas.Candidatos() }));

        // Entrega en el destino pendiente más cercano y actualiza la ubicación.
        app.MapPost("/api/entregas/siguiente", (ServicioEntregas entregas) =>
            Results.Json(entregas.SiguienteEntrega()));

        // Repite la siguiente entrega hasta terminar los pedidos alcanzables.
        app.MapPost("/api/entregas/recorrido", (ServicioEntregas entregas) =>
            Results.Json(entregas.RecorridoCompleto()));

        app.MapGet("/api/recorridos", (ServicioEntregas entregas) =>
            Results.Json(entregas.RecorridosTerminados()));
    }

    public static void MapVentas(this WebApplication app)
    {
        app.MapGet("/api/ventas", (ServicioVentas ventas) => Results.Json(ventas.Ventas()));

        app.MapGet("/api/producto-estrella", (ServicioVentas ventas) =>
        {
            ProductoVendido[] ranking = ventas.RankingProductos();
            return Results.Json(new { estrella = ranking.Length > 0 ? ranking[0] : null, ranking });
        });

        app.MapGet("/api/peores-pedidos", (ServicioVentas ventas) => Results.Json(ventas.PeoresPedidos()));
    }
}
