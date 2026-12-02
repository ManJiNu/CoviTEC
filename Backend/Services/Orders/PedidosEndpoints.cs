using ConviTEC.Messaging;

namespace ConviTEC.Services.Orders;

/// <summary>Endpoints REST de pedidos (Persona 3). La Persona 4 puede moverlos a Controllers si prefiere.</summary>
public static class PedidosEndpoints
{
    public static void MapPedidos(this WebApplication app)
    {
        // Cuerpo: { "destino": "Heredia", "lineas": [ { "codigo": "A001", "cantidad": 2 } ] }
        // 200 si el pedido fue aceptado; 422 si fue rechazado o cancelado (con el motivo).
        app.MapPost("/api/pedidos", async (SolicitudPedido? solicitud, ServicioPedidos servicio, CancellationToken ct) =>
        {
            ResultadoPedido resultado = await servicio.RegistrarAsync(solicitud, ct);
            var cuerpo = new { aceptado = resultado.Aceptado, motivo = resultado.Motivo, pedido = resultado.Pedido };
            return resultado.Aceptado ? Results.Json(cuerpo) : Results.Json(cuerpo, statusCode: 422);
        });

        // Estado de la sede: útil para comprobar que arrancó y ver su inventario local.
        app.MapGet("/api/sede", (OpcionesMensajeria opciones, IInventarioLocal inventario) =>
            Results.Json(new { sede = opciones.SedeLocal, sedes = opciones.Sedes, inventario = inventario.Snapshot() }));
    }
}
