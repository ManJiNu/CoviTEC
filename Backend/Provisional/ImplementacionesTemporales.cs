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
    private string[] _resPedido = Array.Empty<string>();
    private string[] _resCodigo = Array.Empty<string>();
    private int[] _resCantidad = Array.Empty<int>();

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
            Array.Resize(ref _resPedido, _resPedido.Length + 1); _resPedido[^1] = idPedido;
            Array.Resize(ref _resCodigo, _resCodigo.Length + 1); _resCodigo[^1] = codigoProducto;
            Array.Resize(ref _resCantidad, _resCantidad.Length + 1); _resCantidad[^1] = cantidad;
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
            for (int k = 0; k < _resPedido.Length; k++)
            {
                if (_resPedido[k] != idPedido) continue;
                int i = Indice(_resCodigo[k]);
                if (i >= 0) _existencias[i] -= _resCantidad[k];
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
        for (int k = 0; k < _resCodigo.Length; k++) if (_resCodigo[k] == codigo) total += _resCantidad[k];
        return total;
    }

    private void QuitarReservas(string idPedido)
    {
        string[] p = Array.Empty<string>(); string[] c = Array.Empty<string>(); int[] n = Array.Empty<int>();
        for (int k = 0; k < _resPedido.Length; k++)
        {
            if (_resPedido[k] == idPedido) continue;
            Array.Resize(ref p, p.Length + 1); p[^1] = _resPedido[k];
            Array.Resize(ref c, c.Length + 1); c[^1] = _resCodigo[k];
            Array.Resize(ref n, n.Length + 1); n[^1] = _resCantidad[k];
        }
        _resPedido = p; _resCodigo = c; _resCantidad = n;
    }
}

/// <summary>Reemplaza a IInventarioGlobal (Persona 1).</summary>
public sealed class GlobalTemporal : IInventarioGlobal
{
    private readonly object _candado = new();
    private string[] _sedes = Array.Empty<string>();
    private string[] _codigos = Array.Empty<string>();
    private int[] _cantidades = Array.Empty<int>();

    public int Existencia(string sede, string codigoProducto)
    {
        lock (_candado)
        {
            for (int i = 0; i < _sedes.Length; i++)
                if (_sedes[i] == sede && _codigos[i] == codigoProducto) return _cantidades[i];
            return 0;
        }
    }

    public void Actualizar(string sede, string codigoProducto, int cantidad)
    {
        lock (_candado)
        {
            for (int i = 0; i < _sedes.Length; i++)
            {
                if (_sedes[i] != sede || _codigos[i] != codigoProducto) continue;
                _cantidades[i] = cantidad;
                return;
            }
            Array.Resize(ref _sedes, _sedes.Length + 1); _sedes[^1] = sede;
            Array.Resize(ref _codigos, _codigos.Length + 1); _codigos[^1] = codigoProducto;
            Array.Resize(ref _cantidades, _cantidades.Length + 1); _cantidades[^1] = cantidad;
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
public sealed class AlmacenTemporal : IAlmacenPedidos
{
    private readonly object _candado = new();
    private Pedido[] _pendientes = Array.Empty<Pedido>();
    private Pedido[] _historial = Array.Empty<Pedido>();

    public void EncolarPendiente(Pedido pedido)
    {
        lock (_candado)
        {
            Array.Resize(ref _pendientes, _pendientes.Length + 1);
            _pendientes[^1] = pedido;
        }
    }

    public void RegistrarHistorial(Pedido pedido)
    {
        lock (_candado)
        {
            Array.Resize(ref _historial, _historial.Length + 1);
            _historial[^1] = pedido;
        }
    }

    public Pedido[] Pendientes()
    {
        lock (_candado) return (Pedido[])_pendientes.Clone();
    }

    public Pedido[] Historial()
    {
        lock (_candado) return (Pedido[])_historial.Clone();
    }
}
