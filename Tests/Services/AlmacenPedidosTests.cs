using ConviTEC.Services.Orders;
using Xunit;

namespace ConviTEC.Tests;

/// <summary>Pruebas del almacén de pedidos persistente (reglas 15 y 16 del enunciado).</summary>
public sealed class AlmacenPedidosTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "convitec-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, true);
    }

    private string Archivo(string nombre) => Path.Combine(_carpeta, nombre);

    private static Pedido NuevoPedido(string id) => new()
    {
        Id = id,
        Destino = "Heredia",
        SedeRegistro = "Alajuela",
        Estado = EstadoPedido.PendienteEntrega,
        TiempoTrasladoMin = 20,
        Items = new[] { new ItemPedido { Codigo = "A001", Cantidad = 2, PrecioUnitario = 800m, SedeOrigen = "Alajuela" } }
    };

    [Fact]
    public void Pendientes_e_historial_se_recuperan_al_reiniciar()
    {
        string archivo = Archivo("pedidos.json");
        var primero = new AlmacenPedidos(archivo);
        Pedido a = NuevoPedido("P-1");
        Pedido b = NuevoPedido("P-2");
        primero.EncolarPendiente(a);
        primero.RegistrarHistorial(a);
        primero.EncolarPendiente(b);
        primero.RegistrarHistorial(b);

        var segundo = new AlmacenPedidos(archivo);

        Assert.Equal(2, segundo.Pendientes().Length);
        Assert.Equal(2, segundo.Historial().Length);
        Assert.Equal("P-1", segundo.Pendientes()[0].Id);
        Assert.Equal(1600m, segundo.Pendientes()[0].MontoTotal);
        Assert.Equal(EstadoPedido.PendienteEntrega, segundo.Pendientes()[0].Estado);
    }

    [Fact]
    public void Entregar_un_pedido_recuperado_actualiza_tambien_el_historial()
    {
        string archivo = Archivo("pedidos.json");
        var primero = new AlmacenPedidos(archivo);
        Pedido a = NuevoPedido("P-1");
        primero.EncolarPendiente(a);
        primero.RegistrarHistorial(a);

        var segundo = new AlmacenPedidos(archivo);
        DateTime ahora = new(2026, 12, 1, 10, 0, 0);
        Assert.True(segundo.MarcarEntregado("P-1", ahora));

        Assert.Empty(segundo.Pendientes());
        Assert.Equal(EstadoPedido.Entregado, segundo.Historial()[0].Estado);
        Assert.Equal(ahora, segundo.Historial()[0].FechaEntrega);

        var tercero = new AlmacenPedidos(archivo); // la entrega también quedó guardada
        Assert.Empty(tercero.Pendientes());
        Assert.Equal(EstadoPedido.Entregado, tercero.Historial()[0].Estado);
    }

    [Fact]
    public void MarcarEntregado_de_un_pedido_inexistente_devuelve_false()
    {
        var almacen = new AlmacenPedidos(null);

        Assert.False(almacen.MarcarEntregado("NO-EXISTE", DateTime.Now));
    }

    [Fact]
    public void No_se_duplican_pedidos_con_el_mismo_id()
    {
        var almacen = new AlmacenPedidos(null);
        Pedido a = NuevoPedido("P-1");

        almacen.EncolarPendiente(a);
        almacen.EncolarPendiente(a);
        almacen.RegistrarHistorial(a);
        almacen.RegistrarHistorial(a);

        Assert.Single(almacen.Pendientes());
        Assert.Single(almacen.Historial());
    }
}
