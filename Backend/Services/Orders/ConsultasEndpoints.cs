using ConviTEC.DataStructures;
using ConviTEC.Messaging;
using ConviTEC.Models;
using ConviTEC.Services.Inventory;

namespace ConviTEC.Services.Orders;

/// <summary>Consulta de pedidos para el frontend. La implementa el almacén de pedidos (Persona 1).</summary>
public interface IConsultaPedidos
{
    /// <summary>Pedidos aceptados que aún no se han entregado.</summary>
    Pedido[] Pendientes();

    /// <summary>Todos los pedidos registrados en la sede, sea cual sea su estado.</summary>
    Pedido[] Historial();

    /// <summary>Quita el pedido de los pendientes y lo marca como entregado (venta realizada). false si no estaba pendiente.</summary>
    bool MarcarEntregado(string idPedido, DateTime fechaEntrega);
}

/// <summary>Endpoints de solo lectura que usa el frontend web de la sede.</summary>
public static class ConsultasEndpoints
{
    public static void MapConsultas(this WebApplication app)
    {
        // Inventario local con precios: [ { codigo, cantidad, disponible, precio } ]
        app.MapGet("/api/inventario", (IInventarioLocal inventario, Catalogo catalogo) =>
        {
            var filas = new ListaEnlazada<object>();
            foreach (LineaProducto linea in inventario.Snapshot())
            {
                catalogo.TryObtenerPrecio(linea.Codigo, out decimal precio);
                catalogo.TryObtener(linea.Codigo, out Producto? info);
                filas.AgregarAlFinal(new
                {
                    codigo = linea.Codigo,
                    nombre = info?.Nombre ?? "",
                    categoria = info?.Categoria ?? "",
                    descripcion = info?.Descripcion ?? "",
                    cantidad = linea.Cantidad,
                    disponible = inventario.Disponible(linea.Codigo),
                    precio
                });
            }
            return Results.Json(filas.ToArray());
        });

        // Catálogo global: cada producto con su existencia en todas las sedes (según la copia local del inventario global).
        app.MapGet("/api/catalogo-global", (OpcionesMensajeria opciones, IInventarioLocal inventario,
                                            IInventarioGlobal global, Catalogo catalogo) =>
        {
            var productos = new ListaEnlazada<object>();
            foreach (LineaProducto linea in inventario.Snapshot())
            {
                catalogo.TryObtenerPrecio(linea.Codigo, out decimal precio);
                catalogo.TryObtener(linea.Codigo, out Producto? info);
                var existencias = new ListaEnlazada<object>();
                foreach (string sede in opciones.Sedes)
                {
                    int cantidad = sede == opciones.SedeLocal ? linea.Cantidad : global.Existencia(sede, linea.Codigo);
                    existencias.AgregarAlFinal(new { sede, cantidad });
                }
                productos.AgregarAlFinal(new { codigo = linea.Codigo, nombre = info?.Nombre ?? "", categoria = info?.Categoria ?? "", precio, existencias = existencias.ToArray() });
            }
            return Results.Json(new { sedes = opciones.Sedes, productos = productos.ToArray() });
        });

        app.MapGet("/api/pendientes", (IConsultaPedidos pedidos) => Results.Json(pedidos.Pendientes()));
        app.MapGet("/api/historial", (IConsultaPedidos pedidos) => Results.Json(pedidos.Historial()));
    }
}
