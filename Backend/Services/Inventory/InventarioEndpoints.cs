using ConviTEC.Messaging;
using ConviTEC.Services.Orders;

namespace ConviTEC.Services.Inventory;

/// <summary>Cuerpo de POST /api/inventario/agregar.</summary>
public sealed class SolicitudAgregarUnidades
{
    public string Codigo { get; set; } = "";
    public int Cantidad { get; set; }
}

public static class InventarioEndpoints
{
    public static void MapInventario(this WebApplication app)
    {
        // Ingreso de unidades al inventario de ESTA sede. Cuerpo: { "codigo": "A001", "cantidad": 5 }
        // Después de guardar, se avisa a las demás sedes para que actualicen su copia global.
        app.MapPost("/api/inventario/agregar", async (SolicitudAgregarUnidades? solicitud, Catalogo catalogo,
            IAdministradorInventario inventario, ManejadorSede manejador) =>
        {
            if (solicitud == null)
                return Results.Json(new { ok = false, motivo = "Solicitud vacía." }, statusCode: 400);
            if (!catalogo.TryObtener(solicitud.Codigo, out _))
                return Results.Json(new { ok = false, motivo = $"El producto '{solicitud.Codigo}' no existe en el catálogo." }, statusCode: 404);
            if (!inventario.AgregarUnidades(solicitud.Codigo, solicitud.Cantidad, out string motivo))
                return Results.Json(new { ok = false, motivo }, statusCode: 400);

            await manejador.PublicarInventarioAsync();
            return Results.Json(new { ok = true, motivo = "" });
        });

        // Catálogo de productos: nombre, descripción, categoría y precio. ?categoria=Bebidas filtra.
        app.MapGet("/api/catalogo", (string? categoria, Catalogo catalogo) =>
            Results.Json(string.IsNullOrWhiteSpace(categoria) ? catalogo.ObtenerTodos() : catalogo.ObtenerPorCategoria(categoria)));
    }
}
