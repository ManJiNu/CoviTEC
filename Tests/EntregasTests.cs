using ConviTEC.DataStructures;
using ConviTEC.Messaging;
using ConviTEC.Services.Delivery;
using ConviTEC.Services.Orders;
using ConviTEC.Services.Sales;
using Xunit;

namespace ConviTEC.Tests;

/// <summary>Pruebas de la red de distribución (Dijkstra real), las entregas y las ventas.</summary>
public class EntregasTests
{
    private sealed class AlmacenConsultaFalso : IConsultaPedidos
    {
        private readonly ListaEnlazada<Pedido> _pendientes = new();
        private readonly ListaEnlazada<Pedido> _historial = new();

        public void Agregar(Pedido pedido)
        {
            _historial.AgregarAlFinal(pedido);
            if (pedido.Estado == EstadoPedido.PendienteEntrega) _pendientes.AgregarAlFinal(pedido);
        }

        public Pedido[] Pendientes() => _pendientes.ToArray();
        public Pedido[] Historial() => _historial.ToArray();

        public bool MarcarEntregado(string idPedido, DateTime fechaEntrega)
        {
            if (!_pendientes.TryBuscar(p => p.Id == idPedido, out Pedido? pedido)) return false;
            _pendientes.Eliminar(p => p.Id == idPedido);
            pedido.Estado = EstadoPedido.Entregado;
            pedido.FechaEntrega = fechaEntrega;
            return true;
        }
    }

    private static RedDistribucion CrearRed()
    {
        string? archivo = RedDistribucion.BuscarArchivoRutas(AppContext.BaseDirectory);
        Assert.NotNull(archivo);
        return new RedDistribucion(archivo!);
    }

    private static Pedido NuevoPedido(string id, string destino, decimal monto, EstadoPedido estado = EstadoPedido.PendienteEntrega,
                                      string codigo = "A001", int cantidad = 1, int tiempo = 10)
    {
        return new Pedido
        {
            Id = id,
            Destino = destino,
            Estado = estado,
            TiempoTrasladoMin = tiempo,
            Items = new[]
            {
                new ItemPedido { Codigo = codigo, Cantidad = cantidad, PrecioUnitario = monto / cantidad, SedeOrigen = "Alajuela" }
            }
        };
    }

    private static ServicioEntregas CrearServicio(AlmacenConsultaFalso almacen, string sede = "Alajuela")
    {
        var opciones = new OpcionesMensajeria { SedeLocal = sede, Sedes = new[] { "Liberia", "Alajuela", "SanJose", "Limon" } };
        return new ServicioEntregas(opciones, CrearRed(), almacen);
    }

    // ---------- Red y Dijkstra ----------

    [Fact]
    public void Dijkstra_CalculaLosTiemposMinimosDelGrafo()
    {
        RedDistribucion red = CrearRed();
        Assert.Equal(20, red.Camino("Alajuela", "Heredia").Minutos);
        Assert.Equal(35, red.Camino("Alajuela", "San José").Minutos);
        Assert.Equal(140, red.Camino("Alajuela", "Turrialba").Minutos);
        Assert.Equal(215, red.Camino("Alajuela", "Limón").Minutos);
        Assert.Equal(65, red.Camino("Liberia", "Cañas").Minutos);

        string[] camino = red.Camino("Alajuela", "Turrialba").Ciudades;
        Assert.Equal(new[] { "Alajuela", "San José", "Cartago", "Paraíso", "Turrialba" }, camino);
    }

    [Fact]
    public void Guanacaste_EsUnComponenteAislado()
    {
        RedDistribucion red = CrearRed();
        Assert.False(red.Camino("Liberia", "Heredia").Alcanzable);
        Assert.False(red.Camino("Alajuela", "Cañas").Alcanzable);
        Assert.False(red.Camino("Alajuela", "Narnia").Alcanzable);
    }

    [Fact]
    public void ResolverCiudad_IgnoraTildesMayusculasYEspacios()
    {
        RedDistribucion red = CrearRed();
        Assert.Equal("San José", red.ResolverCiudad("SanJose"));
        Assert.Equal("Limón", red.ResolverCiudad("limon"));
        Assert.Equal("Cañas", red.ResolverCiudad("CANAS"));
        Assert.Null(red.ResolverCiudad("Narnia"));
        Assert.Null(red.ResolverCiudad("   "));
    }

    [Fact]
    public void RutasReales_VerificaDestinosYExplicaElRechazo()
    {
        var rutas = new RutasReales(CrearRed());

        ResultadoRuta ok = rutas.Verificar("Liberia", "canas");
        Assert.True(ok.Alcanzable);
        Assert.Equal(65, ok.Minutos);
        Assert.Equal("Cañas", ok.Destino);

        ResultadoRuta aislado = rutas.Verificar("Liberia", "Heredia");
        Assert.False(aislado.Alcanzable);
        Assert.Contains("Guanacaste", aislado.Motivo);

        Assert.False(rutas.Verificar("Alajuela", "Narnia").Alcanzable);
        Assert.Equal("Heredia", rutas.Verificar("Alajuela", "heredia").Destino);
    }

    // ---------- Entregas ----------

    [Fact]
    public void Recorrido_EntregaSiempreEnElDestinoMasCercanoYRegistraElTiempoTotal()
    {
        var almacen = new AlmacenConsultaFalso();
        almacen.Agregar(NuevoPedido("P1", "Turrialba", 3000));
        almacen.Agregar(NuevoPedido("P2", "Heredia", 1000));
        almacen.Agregar(NuevoPedido("P3", "San José", 2000));
        ServicioEntregas servicio = CrearServicio(almacen);

        ResultadoEntrega primera = servicio.SiguienteEntrega();
        Assert.True(primera.HuboEntrega);
        Assert.Equal("Heredia", primera.Destino);
        Assert.Equal(20, primera.MinutosTramo);
        Assert.False(primera.Finalizado);

        ResultadoEntrega segunda = servicio.SiguienteEntrega();
        Assert.Equal("San José", segunda.Destino);
        Assert.Equal(20, segunda.MinutosTramo);

        ResultadoEntrega tercera = servicio.SiguienteEntrega();
        Assert.Equal("Turrialba", tercera.Destino);
        Assert.Equal(105, tercera.MinutosTramo);
        Assert.True(tercera.Finalizado);
        Assert.Equal(145, tercera.MinutosAcumulados);

        Assert.Empty(almacen.Pendientes());
        RecorridoTerminado[] terminados = servicio.RecorridosTerminados();
        Assert.Single(terminados);
        Assert.Equal(145, terminados[0].Minutos);
        Assert.Equal(3, terminados[0].PedidosEntregados);
        Assert.Equal("Alajuela", servicio.Estado().Ubicacion);
    }

    [Fact]
    public void PedidosAlMismoDestino_SeEntreganEnUnaSolaVisita()
    {
        var almacen = new AlmacenConsultaFalso();
        almacen.Agregar(NuevoPedido("P1", "Heredia", 1000));
        almacen.Agregar(NuevoPedido("P2", "heredia", 500));
        ServicioEntregas servicio = CrearServicio(almacen);

        ResultadoEntrega resultado = servicio.SiguienteEntrega();

        Assert.Equal(2, resultado.PedidosEntregados.Length);
        Assert.True(resultado.Finalizado);
        Assert.Equal(20, resultado.MinutosAcumulados);
    }

    [Fact]
    public void RecorridoCompleto_EntregaTodosLosPedidosAlcanzables()
    {
        var almacen = new AlmacenConsultaFalso();
        almacen.Agregar(NuevoPedido("P1", "Limón", 5000));
        almacen.Agregar(NuevoPedido("P2", "Cartago", 1500));
        ServicioEntregas servicio = CrearServicio(almacen);

        ResultadoEntrega[] pasos = servicio.RecorridoCompleto();

        Assert.Equal(2, pasos.Length);
        Assert.Equal("Cartago", pasos[0].Destino);
        Assert.Equal("Limón", pasos[1].Destino);
        Assert.True(pasos[1].Finalizado);
        Assert.Empty(almacen.Pendientes());
    }

    [Fact]
    public void SinPedidosPendientes_NoHayEntrega()
    {
        ServicioEntregas servicio = CrearServicio(new AlmacenConsultaFalso());

        ResultadoEntrega resultado = servicio.SiguienteEntrega();

        Assert.False(resultado.HuboEntrega);
        Assert.False(resultado.Finalizado);
        Assert.Empty(servicio.Candidatos());
    }

    [Fact]
    public void Candidatos_MuestranElTiempoDesdeLaUbicacionActual()
    {
        var almacen = new AlmacenConsultaFalso();
        almacen.Agregar(NuevoPedido("P1", "Heredia", 1000));
        almacen.Agregar(NuevoPedido("P2", "Turrialba", 1000));
        ServicioEntregas servicio = CrearServicio(almacen);

        Candidato[] candidatos = servicio.Candidatos();

        Assert.Equal(2, candidatos.Length);
        Assert.Equal(20, candidatos[0].Minutos);
        Assert.Equal(140, candidatos[1].Minutos);
    }

    [Fact]
    public void SedeDeLiberia_SoloEntregaDentroDeGuanacaste()
    {
        var almacen = new AlmacenConsultaFalso();
        almacen.Agregar(NuevoPedido("P1", "Cañas", 1000));
        almacen.Agregar(NuevoPedido("P2", "Heredia", 1000)); // inalcanzable desde Liberia
        ServicioEntregas servicio = CrearServicio(almacen, "Liberia");

        ResultadoEntrega resultado = servicio.SiguienteEntrega();

        Assert.True(resultado.HuboEntrega);
        Assert.Equal("Cañas", resultado.Destino);
        Assert.True(resultado.Finalizado);
        Assert.Single(almacen.Pendientes()); // queda el pedido sin ruta
    }

    // ---------- Ventas ----------

    [Fact]
    public void Ventas_ProductoEstrellaYPeoresPedidos()
    {
        var almacen = new AlmacenConsultaFalso();
        // Entregados: P1 rinde 1000 / 10 = 100; P2 rinde 3000 / 100 = 30
        almacen.Agregar(NuevoPedido("P1", "Heredia", 1000, EstadoPedido.Entregado, "A001", 1, 10));
        almacen.Agregar(NuevoPedido("P2", "Limón", 3000, EstadoPedido.Entregado, "A002", 3, 100));
        almacen.Agregar(NuevoPedido("P3", "Heredia", 9000, EstadoPedido.Cancelado, "A003", 1, 10)); // no es una venta
        almacen.Agregar(NuevoPedido("P4", "Heredia", 7000, EstadoPedido.PendienteEntrega, "A003", 1, 10)); // aún no entregado
        var ventas = new ServicioVentas(almacen);

        Assert.Equal(2, ventas.Ventas().Length);

        ProductoVendido[] ranking = ventas.RankingProductos();
        Assert.Equal(2, ranking.Length);
        Assert.Equal("A002", ranking[0].Codigo);
        Assert.Equal(3, ranking[0].Unidades);
        Assert.Equal(3000m, ranking[0].Ingresos);

        PedidoRendimiento[] peores = ventas.PeoresPedidos();
        Assert.Equal("P2", peores[0].Id);
        Assert.Equal(30m, peores[0].Rendimiento);
        Assert.Equal("P1", peores[1].Id);
    }

    [Fact]
    public void Ventas_SinPedidosEntregados_DevuelveColeccionesVacias()
    {
        var ventas = new ServicioVentas(new AlmacenConsultaFalso());

        Assert.Empty(ventas.Ventas());
        Assert.Empty(ventas.RankingProductos());
        Assert.Empty(ventas.PeoresPedidos());
    }
}
