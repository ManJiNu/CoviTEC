using ConviTEC.DataStructures;
using ConviTEC.Services.Orders;

namespace ConviTEC.Services.Sales;

public sealed record ProductoVendido(string Codigo, int Unidades, decimal Ingresos);

public sealed record PedidoRendimiento(
    string Id, DateTime? FechaEntrega, string Destino, decimal Monto, int TiempoTrasladoMin, decimal Rendimiento);

/// <summary>
/// Ventas de la sede: una venta es un pedido entregado. Calcula el producto estrella (mayores ingresos = unidades × precio)
/// y los pedidos de menor rendimiento (monto de venta / tiempo de traslado en minutos).
/// </summary>
public sealed class ServicioVentas
{
    private sealed class Acumulado
    {
        public string Codigo = "";
        public int Unidades;
        public decimal Ingresos;
    }

    private readonly IConsultaPedidos _pedidos;

    public ServicioVentas(IConsultaPedidos pedidos)
    {
        _pedidos = pedidos;
    }

    /// <summary>Pedidos entregados de la sede (historial de ventas).</summary>
    public Pedido[] Ventas()
    {
        var ventas = new ListaEnlazada<Pedido>();
        foreach (Pedido pedido in _pedidos.Historial())
        {
            if (pedido.Estado == EstadoPedido.Entregado) ventas.AgregarAlFinal(pedido);
        }
        return ventas.ToArray();
    }

    /// <summary>Productos vendidos ordenados por ingresos, de mayor a menor. El primero es el producto estrella.</summary>
    public ProductoVendido[] RankingProductos()
    {
        var acumulados = new ListaEnlazada<Acumulado>();
        foreach (Pedido pedido in Ventas())
        {
            foreach (ItemPedido item in pedido.Items)
            {
                if (!acumulados.TryBuscar(x => x.Codigo == item.Codigo, out Acumulado? fila))
                {
                    fila = new Acumulado { Codigo = item.Codigo };
                    acumulados.AgregarAlFinal(fila);
                }
                fila.Unidades += item.Cantidad;
                fila.Ingresos += item.Cantidad * item.PrecioUnitario;
            }
        }

        Acumulado[] filas = acumulados.ToArray();
        ProductoVendido[] ranking = new ProductoVendido[filas.Length];
        for (int i = 0; i < filas.Length; i++)
            ranking[i] = new ProductoVendido(filas[i].Codigo, filas[i].Unidades, filas[i].Ingresos);

        Ordenar(ranking, (a, b) => a.Ingresos > b.Ingresos);
        return ranking;
    }

    /// <summary>Pedidos entregados ordenados por rendimiento, de menor a mayor (los primeros son los peores).</summary>
    public PedidoRendimiento[] PeoresPedidos()
    {
        Pedido[] ventas = Ventas();
        PedidoRendimiento[] resultado = new PedidoRendimiento[ventas.Length];
        for (int i = 0; i < ventas.Length; i++)
        {
            Pedido pedido = ventas[i];
            decimal monto = pedido.MontoTotal;
            // Un pedido con 0 minutos de traslado (entrega en la propia sede) se mide como 1 minuto para no dividir entre cero.
            int tiempo = pedido.TiempoTrasladoMin > 0 ? pedido.TiempoTrasladoMin : 1;
            resultado[i] = new PedidoRendimiento(pedido.Id, pedido.FechaEntrega, pedido.Destino, monto,
                pedido.TiempoTrasladoMin, monto / tiempo);
        }

        Ordenar(resultado, (a, b) => a.Rendimiento < b.Rendimiento);
        return resultado;
    }

    /// <summary>Ordenamiento por inserción (estable); "antes" dice si a debe ir antes que b.</summary>
    private static void Ordenar<T>(T[] datos, Func<T, T, bool> antes)
    {
        for (int i = 1; i < datos.Length; i++)
        {
            T actual = datos[i];
            int j = i - 1;
            while (j >= 0 && antes(actual, datos[j]))
            {
                datos[j + 1] = datos[j];
                j--;
            }
            datos[j + 1] = actual;
        }
    }
}
