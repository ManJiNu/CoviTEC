using ConviTEC.DataStructures;
using ConviTEC.Messaging;
using ConviTEC.Persistence;
using ConviTEC.Services.Orders;

namespace ConviTEC.Services.Inventory;

/// <summary>Operación de administración del inventario: ingresar unidades nuevas a la sede.</summary>
public interface IAdministradorInventario
{
    /// <summary>Suma unidades a un producto. false (con el motivo) si la cantidad no es positiva.</summary>
    bool AgregarUnidades(string codigoProducto, int cantidad, out string motivo);
}

/// <summary>
/// Inventario de la sede local. Estructura: árbol AVL código de producto -> existencia (búsqueda O(log n)),
/// más una lista enlazada con las reservas activas de pedidos en curso.
/// Disponible = existencia - unidades reservadas. Las existencias se guardan en un archivo JSON cada vez
/// que cambian y se recuperan al arrancar; las reservas NO se guardan (expiran solas, así que perderlas
/// al reiniciar es inofensivo). Es seguro entre hilos.
/// </summary>
public sealed class InventarioLocal : IInventarioLocal, IAdministradorInventario
{
    private sealed class Reserva
    {
        public string IdPedido = "";
        public string Codigo = "";
        public int Cantidad;
    }

    private readonly object _candado = new();
    private readonly ArbolAvl<string, int> _existencias = new();
    private readonly ListaEnlazada<Reserva> _reservas = new();
    private readonly string? _archivo;

    /// <param name="archivo">Archivo donde se guarda el inventario (null = solo en memoria, útil en pruebas).</param>
    /// <param name="iniciales">Existencias con las que arranca si todavía no existe el archivo.</param>
    public InventarioLocal(string? archivo, LineaProducto[]? iniciales = null)
    {
        _archivo = archivo;

        if (archivo != null && ArchivoJson.TryCargar(archivo, out LineaProducto[]? guardadas) && guardadas != null)
        {
            Cargar(guardadas);
        }
        else if (iniciales != null)
        {
            Cargar(iniciales);
            Guardar();
        }
    }

    /// <summary>
    /// Garantiza que cada producto del catálogo exista en el inventario (con 0 si es nuevo), para que
    /// aparezca en pantalla y se le puedan agregar unidades.
    /// </summary>
    public void AsegurarProductos(string[] codigos)
    {
        lock (_candado)
        {
            bool cambio = false;
            foreach (string codigo in codigos)
            {
                if (string.IsNullOrWhiteSpace(codigo) || _existencias.Contiene(codigo)) continue;
                _existencias.Insertar(codigo, 0);
                cambio = true;
            }
            if (cambio) Guardar();
        }
    }

    public int Disponible(string codigoProducto)
    {
        if (string.IsNullOrWhiteSpace(codigoProducto)) return 0;
        lock (_candado)
        {
            if (!_existencias.TryObtener(codigoProducto, out int existencia)) return 0;
            return existencia - Reservado(codigoProducto);
        }
    }

    public bool Reservar(string idPedido, string codigoProducto, int cantidad)
    {
        if (cantidad <= 0 || string.IsNullOrWhiteSpace(codigoProducto)) return false;
        lock (_candado)
        {
            if (!_existencias.TryObtener(codigoProducto, out int existencia)) return false;
            if (existencia - Reservado(codigoProducto) < cantidad) return false;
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
            bool huboReservas = false;
            foreach (Reserva reserva in _reservas)
            {
                if (reserva.IdPedido != idPedido) continue;
                huboReservas = true;
                if (!_existencias.TryObtener(reserva.Codigo, out int existencia)) continue;
                _existencias.Actualizar(reserva.Codigo, Math.Max(0, existencia - reserva.Cantidad));
            }
            QuitarReservas(idPedido);
            if (huboReservas) Guardar();
            return huboReservas;
        }
    }

    public LineaProducto[] Snapshot()
    {
        lock (_candado) return ComoLineas();
    }

    public bool AgregarUnidades(string codigoProducto, int cantidad, out string motivo)
    {
        motivo = "";
        if (string.IsNullOrWhiteSpace(codigoProducto))
        {
            motivo = "Indique el código del producto.";
            return false;
        }
        if (cantidad <= 0)
        {
            motivo = "La cantidad debe ser mayor que cero.";
            return false;
        }

        lock (_candado)
        {
            if (_existencias.TryObtener(codigoProducto, out int actual))
            {
                if ((long)actual + cantidad > int.MaxValue)
                {
                    motivo = "La cantidad es demasiado grande.";
                    return false;
                }
                _existencias.Actualizar(codigoProducto, actual + cantidad);
            }
            else
            {
                _existencias.Insertar(codigoProducto, cantidad);
            }
            Guardar();
            return true;
        }
    }

    // ---------- Auxiliares (siempre bajo el candado) ----------

    private void Cargar(LineaProducto[] lineas)
    {
        foreach (LineaProducto linea in lineas)
        {
            if (string.IsNullOrWhiteSpace(linea.Codigo) || linea.Cantidad < 0) continue;
            if (!_existencias.Insertar(linea.Codigo, linea.Cantidad))
                _existencias.Actualizar(linea.Codigo, linea.Cantidad);
        }
    }

    private LineaProducto[] ComoLineas()
    {
        string[] codigos = _existencias.Claves();
        var lineas = new LineaProducto[codigos.Length];
        for (int i = 0; i < codigos.Length; i++)
        {
            _existencias.TryObtener(codigos[i], out int cantidad);
            lineas[i] = new LineaProducto { Codigo = codigos[i], Cantidad = cantidad };
        }
        return lineas;
    }

    private int Reservado(string codigo)
    {
        int total = 0;
        foreach (Reserva reserva in _reservas)
            if (reserva.Codigo == codigo) total += reserva.Cantidad;
        return total;
    }

    private void QuitarReservas(string idPedido)
    {
        while (_reservas.Eliminar(r => r.IdPedido == idPedido)) { }
    }

    private void Guardar()
    {
        if (_archivo == null) return;
        try
        {
            ArchivoJson.Guardar(_archivo, ComoLineas());
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"[inventario] No se pudo guardar {_archivo}: {ex.Message}");
        }
    }
}
