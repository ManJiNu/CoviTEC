using ConviTEC.DataStructures;
using ConviTEC.Messaging;
using ConviTEC.Services.Orders;

namespace ConviTEC.Provisional;

// PROVISIONAL: implementaciones en memoria para poder arrancar las sedes mientras las Personas 1 y 2
// entregan las reales. Cuando existan, se borra esta carpeta y se cambian los registros en Program.cs.
// No persisten datos: al reiniciar la sede vuelven a los valores iniciales.

/// <summary>Reemplaza a IInventarioLocal (Persona 1).</summary>
public sealed class InventarioTemporal : IInventarioLocal
{
    private readonly object _candado = new();
    private readonly string[] _codigos = { "A001", "A002", "A003" };
    private readonly int[] _existencias;
    private readonly ListaEnlazada<Reserva> _reservas = new();

    private sealed class Reserva
    {
        public string IdPedido = "";
        public string Codigo = "";
        public int Cantidad;
    }

    private InventarioTemporal(int[] existencias)
    {
        _existencias = existencias;
    }

    /// <summary>Existencias iniciales distintas por sede, para poder probar pedidos entre sedes.</summary>
    public static InventarioTemporal ParaSede(string sede)
    {
        int[] existencias = sede switch
        {
            "Liberia" => new[] { 10, 0, 5 },
            "Alajuela" => new[] { 5, 10, 0 },
            "SanJose" => new[] { 0, 20, 10 },
            "Limon" => new[] { 8, 0, 0 },
            _ => new[] { 5, 5, 5 }
        };
        return new InventarioTemporal(existencias);
    }

    public int Disponible(string codigoProducto)
    {
        lock (_candado)
        {
            int i = Indice(codigoProducto);
            return i < 0 ? 0 : _existencias[i] - Reservado(codigoProducto);
        }
    }

    public bool Reservar(string idPedido, string codigoProducto, int cantidad)
    {
        lock (_candado)
        {
            int i = Indice(codigoProducto);
            if (i < 0 || _existencias[i] - Reservado(codigoProducto) < cantidad) return false;
            _reservas.AgregarAlFinal(new Reserva { IdPedido = idPedido, Codigo = codigoProducto, Cantidad = cantidad });
            return true;
        }
    }

    public void LiberarReservas(string idPedido)
    {
        lock (_candado) QuitarReservas(idPedido);
    }

    public bool ConfirmarReservas(string idPedido)
    {
        lock (_candado)
        {
            foreach (Reserva r in _reservas)
            {
                if (r.IdPedido != idPedido) continue;
                int i = Indice(r.Codigo);
                if (i >= 0) _existencias[i] -= r.Cantidad;
            }
            QuitarReservas(idPedido);
            return true;
        }
    }

    public LineaProducto[] Snapshot()
    {
        lock (_candado)
        {
            var resultado = new LineaProducto[_codigos.Length];
            for (int i = 0; i < _codigos.Length; i++)
                resultado[i] = new LineaProducto { Codigo = _codigos[i], Cantidad = _existencias[i] };
            return resultado;
        }
    }

    private int Indice(string codigo)
    {
        for (int i = 0; i < _codigos.Length; i++) if (_codigos[i] == codigo) return i;
        return -1;
    }

    private int Reservado(string codigo)
    {
        int total = 0;
        foreach (Reserva r in _reservas) if (r.Codigo == codigo) total += r.Cantidad;
        return total;
    }

    private void QuitarReservas(string idPedido)
    {
        while (_reservas.Eliminar(r => r.IdPedido == idPedido)) { }
    }
}

/// <summary>Reemplaza a IInventarioGlobal (Persona 1).</summary>
public sealed class GlobalTemporal : IInventarioGlobal
{
    private readonly object _candado = new();
    private readonly ListaEnlazada<Entrada> _entradas = new();

    private sealed class Entrada
    {
        public string Sede = "";
        public string Codigo = "";
        public int Cantidad;
    }

    public int Existencia(string sede, string codigoProducto)
    {
        lock (_candado)
        {
            return _entradas.TryBuscar(e => e.Sede == sede && e.Codigo == codigoProducto, out Entrada? entrada)
                ? entrada.Cantidad : 0;
        }
    }

    public void Actualizar(string sede, string codigoProducto, int cantidad)
    {
        lock (_candado)
        {
            if (_entradas.TryBuscar(e => e.Sede == sede && e.Codigo == codigoProducto, out Entrada? entrada))
                entrada.Cantidad = cantidad;
            else
                _entradas.AgregarAlFinal(new Entrada { Sede = sede, Codigo = codigoProducto, Cantidad = cantidad });
        }
    }
}

/// <summary>Reemplaza a ICatalogo (Persona 1).</summary>
public sealed class CatalogoTemporal : ICatalogo
{
    public bool TryObtenerPrecio(string codigoProducto, out decimal precio)
    {
        switch (codigoProducto)
        {
            case "A001": precio = 800m; return true;
            case "A002": precio = 1200m; return true;
            case "A003": precio = 2500m; return true;
            default: precio = 0m; return false;
        }
    }
}

/// <summary>Reemplaza a IRutas (Persona 2): Liberia solo alcanza Cañas; el resto alcanza todo en 60 minutos.</summary>
public sealed class RutasTemporales : IRutas
{
    public ResultadoRuta Verificar(string sedeOrigen, string destino)
    {
        bool esCanas = destino.Equals("Cañas", StringComparison.OrdinalIgnoreCase)
                    || destino.Equals("Canas", StringComparison.OrdinalIgnoreCase);

        if (sedeOrigen == "Liberia" && !esCanas)
            return new ResultadoRuta(false, 0, $"{destino} no es alcanzable desde Liberia: Guanacaste es un componente aislado.");

        return new ResultadoRuta(true, 60, "");
    }
}

/// <summary>Reemplaza a IAlmacenPedidos (Persona 1).</summary>
public sealed class AlmacenTemporal : IAlmacenPedidos, IConsultaPedidos
{
    private readonly object _candado = new();
    private readonly ListaEnlazada<Pedido> _pendientes = new();
    private readonly ListaEnlazada<Pedido> _historial = new();

    public void EncolarPendiente(Pedido pedido)
    {
        lock (_candado)
        {
            _pendientes.AgregarAlFinal(pedido);
        }
    }

    public void RegistrarHistorial(Pedido pedido)
    {
        lock (_candado)
        {
            _historial.AgregarAlFinal(pedido);
        }
    }

    public bool MarcarEntregado(string idPedido, DateTime fechaEntrega)
    {
        lock (_candado)
        {
            if (!_pendientes.TryBuscar(p => p.Id == idPedido, out Pedido? pedido)) return false;
            _pendientes.Eliminar(p => p.Id == idPedido);
            pedido.Estado = EstadoPedido.Entregado;
            pedido.FechaEntrega = fechaEntrega;
            return true;
        }
    }

    public Pedido[] Pendientes()
    {
        lock (_candado) return _pendientes.ToArray();
    }

    public Pedido[] Historial()
    {
        lock (_candado) return _historial.ToArray();
    }
}
