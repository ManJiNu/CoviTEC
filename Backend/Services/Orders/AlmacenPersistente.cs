using ConviTEC.DataStructures;
using ConviTEC.Persistence;

namespace ConviTEC.Services.Orders;

/// <summary>
/// Almacén de pedidos de la sede: cola de pendientes de entrega e historial de todos los pedidos.
/// Ambos son listas enlazadas. Cada cambio se guarda en un archivo JSON y se recuperan al arrancar
/// (reglas 15 y 16). Es seguro entre hilos.
/// </summary>
public sealed class AlmacenPersistente : IAlmacenPedidos, IConsultaPedidos
{
    /// <summary>Forma del archivo en disco.</summary>
    public sealed class Estado
    {
        public Pedido[] Pendientes { get; set; } = Array.Empty<Pedido>();
        public Pedido[] Historial { get; set; } = Array.Empty<Pedido>();
    }

    private readonly object _candado = new();
    private readonly ListaEnlazada<Pedido> _pendientes = new();
    private readonly ListaEnlazada<Pedido> _historial = new();
    private readonly string? _archivo;

    /// <param name="archivo">Archivo donde se guarda el estado (null = solo en memoria, útil en pruebas).</param>
    public AlmacenPersistente(string? archivo)
    {
        _archivo = archivo;
        if (archivo != null && ArchivoJson.TryCargar(archivo, out Estado? guardado) && guardado != null)
        {
            foreach (Pedido pedido in guardado.Historial ?? Array.Empty<Pedido>())
                _historial.AgregarAlFinal(pedido);

            // Un pedido pendiente debe ser el MISMO objeto que aparece en el historial,
            // para que al entregarlo el historial también quede como "Entregado".
            foreach (Pedido pendiente in guardado.Pendientes ?? Array.Empty<Pedido>())
            {
                Pedido pedido = pendiente;
                if (_historial.TryBuscar(p => p.Id == pendiente.Id, out Pedido? igual)) pedido = igual;
                else _historial.AgregarAlFinal(pedido);
                _pendientes.AgregarAlFinal(pedido);
            }
        }
    }

    public void EncolarPendiente(Pedido pedido)
    {
        lock (_candado)
        {
            if (!_pendientes.Contiene(p => p.Id == pedido.Id)) _pendientes.AgregarAlFinal(pedido);
            Guardar();
        }
    }

    public void RegistrarHistorial(Pedido pedido)
    {
        lock (_candado)
        {
            if (!_historial.Contiene(p => p.Id == pedido.Id)) _historial.AgregarAlFinal(pedido);
            Guardar();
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

            // Por seguridad, el registro del historial también se actualiza si fuera otro objeto.
            if (_historial.TryBuscar(p => p.Id == idPedido, out Pedido? enHistorial) && !ReferenceEquals(enHistorial, pedido))
            {
                enHistorial.Estado = EstadoPedido.Entregado;
                enHistorial.FechaEntrega = fechaEntrega;
            }

            Guardar();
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

    private void Guardar()
    {
        if (_archivo == null) return;
        try
        {
            ArchivoJson.Guardar(_archivo, new Estado { Pendientes = _pendientes.ToArray(), Historial = _historial.ToArray() });
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"[pedidos] No se pudo guardar {_archivo}: {ex.Message}");
        }
    }
}
