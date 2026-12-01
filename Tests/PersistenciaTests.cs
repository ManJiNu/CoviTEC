using ConviTEC.Messaging;
using ConviTEC.Services.Inventory;
using ConviTEC.Services.Orders;
using Xunit;

namespace ConviTEC.Tests;

/// <summary>Pruebas del inventario local real y del almacén persistente (reglas 15 y 16 del enunciado).</summary>
public sealed class PersistenciaTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "convitec-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, true);
    }

    private string Archivo(string nombre) => Path.Combine(_carpeta, nombre);

    private static LineaProducto[] Lineas(params (string codigo, int cantidad)[] datos)
    {
        var resultado = new LineaProducto[datos.Length];
        for (int i = 0; i < datos.Length; i++)
            resultado[i] = new LineaProducto { Codigo = datos[i].codigo, Cantidad = datos[i].cantidad };
        return resultado;
    }

    // ---------- InventarioLocal ----------

    [Fact]
    public void Reservar_descuenta_del_disponible_pero_no_de_la_existencia()
    {
        var inv = new InventarioLocal(null, Lineas(("A001", 10)));

        Assert.True(inv.Reservar("P1", "A001", 4));
        Assert.Equal(6, inv.Disponible("A001"));
        Assert.Equal(10, inv.Snapshot()[0].Cantidad);
    }

    [Fact]
    public void Reservar_mas_de_lo_disponible_falla()
    {
        var inv = new InventarioLocal(null, Lineas(("A001", 5)));

        Assert.True(inv.Reservar("P1", "A001", 4));
        Assert.False(inv.Reservar("P2", "A001", 2));
        Assert.False(inv.Reservar("P3", "NOEXISTE", 1));
        Assert.False(inv.Reservar("P4", "A001", 0));
    }

    [Fact]
    public void Liberar_devuelve_el_disponible()
    {
        var inv = new InventarioLocal(null, Lineas(("A001", 5)));
        inv.Reservar("P1", "A001", 5);

        inv.LiberarReservas("P1");

        Assert.Equal(5, inv.Disponible("A001"));
    }

    [Fact]
    public void Confirmar_descuenta_la_existencia_y_quita_la_reserva()
    {
        var inv = new InventarioLocal(null, Lineas(("A001", 10), ("A002", 3)));
        inv.Reservar("P1", "A001", 4);
        inv.Reservar("P1", "A002", 3);

        Assert.True(inv.ConfirmarReservas("P1"));

        Assert.Equal(6, inv.Disponible("A001"));
        Assert.Equal(0, inv.Disponible("A002"));
        Assert.False(inv.ConfirmarReservas("P1")); // ya no quedan reservas
    }

    [Fact]
    public void AgregarUnidades_suma_y_valida()
    {
        var inv = new InventarioLocal(null, Lineas(("A001", 2)));

        Assert.True(inv.AgregarUnidades("A001", 5, out _));
        Assert.Equal(7, inv.Disponible("A001"));
        Assert.True(inv.AgregarUnidades("A009", 3, out _)); // producto nuevo en la sede
        Assert.Equal(3, inv.Disponible("A009"));

        Assert.False(inv.AgregarUnidades("A001", 0, out string motivo));
        Assert.False(string.IsNullOrEmpty(motivo));
        Assert.False(inv.AgregarUnidades("", 1, out _));
        Assert.False(inv.AgregarUnidades("A001", -3, out _));
    }

    [Fact]
    public void Snapshot_viene_ordenado_por_codigo()
    {
        var inv = new InventarioLocal(null, Lineas(("B", 1), ("A", 2), ("C", 3)));

        LineaProducto[] snapshot = inv.Snapshot();

        Assert.Equal(new[] { "A", "B", "C" }, new[] { snapshot[0].Codigo, snapshot[1].Codigo, snapshot[2].Codigo });
    }

    [Fact]
    public void AsegurarProductos_agrega_los_que_faltan_con_cero()
    {
        var inv = new InventarioLocal(null, Lineas(("A001", 4)));

        inv.AsegurarProductos(new[] { "A001", "A002" });

        Assert.Equal(4, inv.Disponible("A001"));
        Assert.Equal(2, inv.Snapshot().Length);
        Assert.Equal(0, inv.Disponible("A002"));
    }

    [Fact]
    public void El_inventario_se_recupera_al_reiniciar()
    {
        string archivo = Archivo("inventario.json");
        var primero = new InventarioLocal(archivo, Lineas(("A001", 10)));
        primero.AgregarUnidades("A001", 5, out _);
        primero.Reservar("P1", "A001", 3);
        primero.ConfirmarReservas("P1");

        // "Reinicio": un objeto nuevo sobre el mismo archivo. Los iniciales se ignoran porque ya hay estado.
        var segundo = new InventarioLocal(archivo, Lineas(("A001", 999)));

        Assert.Equal(12, segundo.Disponible("A001"));
    }

    [Fact]
    public void Un_archivo_dañado_no_tumba_el_arranque()
    {
        string archivo = Archivo("inventario.json");
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(archivo, "{ esto no es json");

        var inv = new InventarioLocal(archivo, Lineas(("A001", 7)));

        Assert.Equal(7, inv.Disponible("A001"));
    }

    [Fact]
    public void Lectura_de_inventario_inicial_por_sede()
    {
        Directory.CreateDirectory(_carpeta);
        string archivo = Archivo("InventarioInicial.json");
        File.WriteAllText(archivo,
            "[{\"sede\":\"Liberia\",\"lineas\":[{\"codigo\":\"A001\",\"cantidad\":10}]}," +
            "{\"sede\":\"Limon\",\"lineas\":[{\"codigo\":\"A002\",\"cantidad\":3}]}]");

        LineaProducto[] liberia = InventarioInicial.Leer(archivo, "Liberia");

        Assert.Single(liberia);
        Assert.Equal("A001", liberia[0].Codigo);
        Assert.Equal(10, liberia[0].Cantidad);
        Assert.Empty(InventarioInicial.Leer(archivo, "SanJose"));
        Assert.Empty(InventarioInicial.Leer(Archivo("noexiste.json"), "Liberia"));
    }

    // ---------- AlmacenPersistente ----------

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
        var primero = new AlmacenPersistente(archivo);
        Pedido a = NuevoPedido("P-1");
        Pedido b = NuevoPedido("P-2");
        primero.EncolarPendiente(a);
        primero.RegistrarHistorial(a);
        primero.EncolarPendiente(b);
        primero.RegistrarHistorial(b);

        var segundo = new AlmacenPersistente(archivo);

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
        var primero = new AlmacenPersistente(archivo);
        Pedido a = NuevoPedido("P-1");
        primero.EncolarPendiente(a);
        primero.RegistrarHistorial(a);

        var segundo = new AlmacenPersistente(archivo);
        DateTime ahora = new(2026, 12, 1, 10, 0, 0);
        Assert.True(segundo.MarcarEntregado("P-1", ahora));

        Assert.Empty(segundo.Pendientes());
        Assert.Equal(EstadoPedido.Entregado, segundo.Historial()[0].Estado);
        Assert.Equal(ahora, segundo.Historial()[0].FechaEntrega);

        var tercero = new AlmacenPersistente(archivo); // la entrega también quedó guardada
        Assert.Empty(tercero.Pendientes());
        Assert.Equal(EstadoPedido.Entregado, tercero.Historial()[0].Estado);
    }

    [Fact]
    public void MarcarEntregado_de_un_pedido_inexistente_devuelve_false()
    {
        var almacen = new AlmacenPersistente(null);

        Assert.False(almacen.MarcarEntregado("NO-EXISTE", DateTime.Now));
    }

    [Fact]
    public void No_se_duplican_pedidos_con_el_mismo_id()
    {
        var almacen = new AlmacenPersistente(null);
        Pedido a = NuevoPedido("P-1");

        almacen.EncolarPendiente(a);
        almacen.EncolarPendiente(a);
        almacen.RegistrarHistorial(a);
        almacen.RegistrarHistorial(a);

        Assert.Single(almacen.Pendientes());
        Assert.Single(almacen.Historial());
    }
}
