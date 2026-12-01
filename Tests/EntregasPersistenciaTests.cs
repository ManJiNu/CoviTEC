using ConviTEC.Messaging;
using ConviTEC.Services.Delivery;
using ConviTEC.Services.Orders;
using Xunit;

namespace ConviTEC.Tests;

/// <summary>El recorrido en curso y los recorridos terminados sobreviven a un reinicio de la sede.</summary>
public sealed class EntregasPersistenciaTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "convitec-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, true);
    }

    private static RedDistribucion CrearRed()
    {
        string? archivo = RedDistribucion.BuscarArchivoRutas(AppContext.BaseDirectory);
        Assert.NotNull(archivo);
        return new RedDistribucion(archivo!);
    }

    private static Pedido NuevoPedido(string id, string destino) => new()
    {
        Id = id,
        Destino = destino,
        Estado = EstadoPedido.PendienteEntrega,
        Items = new[] { new ItemPedido { Codigo = "A001", Cantidad = 1, PrecioUnitario = 1000m, SedeOrigen = "Alajuela" } }
    };

    private static ServicioEntregas Crear(AlmacenPedidos almacen, string archivo)
    {
        var opciones = new OpcionesMensajeria { SedeLocal = "Alajuela", Sedes = new[] { "Liberia", "Alajuela", "SanJose", "Limon" } };
        return new ServicioEntregas(opciones, CrearRed(), almacen, archivo);
    }

    [Fact]
    public void El_recorrido_en_curso_se_recupera_al_reiniciar()
    {
        string pedidos = Path.Combine(_carpeta, "pedidos.json");
        string entregas = Path.Combine(_carpeta, "entregas.json");
        var almacen = new AlmacenPedidos(pedidos);
        foreach (Pedido p in new[] { NuevoPedido("P1", "Heredia"), NuevoPedido("P2", "Turrialba") })
        {
            almacen.EncolarPendiente(p);
            almacen.RegistrarHistorial(p);
        }

        ServicioEntregas primero = Crear(almacen, entregas);
        ResultadoEntrega paso = primero.SiguienteEntrega();
        Assert.Equal("Heredia", paso.Destino);

        // "Reinicio" de la sede: objetos nuevos sobre los mismos archivos.
        var almacen2 = new AlmacenPedidos(pedidos);
        ServicioEntregas segundo = Crear(almacen2, entregas);

        EstadoRecorrido estado = segundo.Estado();
        Assert.Equal("Heredia", estado.Ubicacion);
        Assert.Equal(20, estado.MinutosAcumulados);
        Assert.True(estado.EnCurso);
        Assert.Equal(1, estado.Pendientes);

        ResultadoEntrega ultimo = segundo.SiguienteEntrega();
        Assert.Equal("Turrialba", ultimo.Destino);
        Assert.True(ultimo.Finalizado);
        Assert.Single(segundo.RecorridosTerminados());
    }

    [Fact]
    public void Los_recorridos_terminados_se_recuperan_al_reiniciar()
    {
        string pedidos = Path.Combine(_carpeta, "pedidos.json");
        string entregas = Path.Combine(_carpeta, "entregas.json");
        var almacen = new AlmacenPedidos(pedidos);
        Pedido pedido = NuevoPedido("P1", "Heredia");
        almacen.EncolarPendiente(pedido);
        almacen.RegistrarHistorial(pedido);
        ServicioEntregas primero = Crear(almacen, entregas);
        Assert.True(primero.SiguienteEntrega().Finalizado);

        ServicioEntregas segundo = Crear(new AlmacenPedidos(pedidos), entregas);

        RecorridoTerminado[] terminados = segundo.RecorridosTerminados();
        Assert.Single(terminados);
        Assert.Equal(20, terminados[0].Minutos);
        Assert.Equal(1, terminados[0].PedidosEntregados);
        Assert.Equal("Alajuela", segundo.Estado().Ubicacion);
        Assert.False(segundo.Estado().EnCurso);
    }

    [Fact]
    public void Sin_archivo_guardado_arranca_desde_la_sede()
    {
        ServicioEntregas servicio = Crear(new AlmacenPedidos(null), Path.Combine(_carpeta, "entregas.json"));

        Assert.Equal("Alajuela", servicio.Estado().Ubicacion);
        Assert.Empty(servicio.RecorridosTerminados());
    }
}
