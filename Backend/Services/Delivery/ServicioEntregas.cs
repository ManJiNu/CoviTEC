using ConviTEC.DataStructures;
using ConviTEC.Messaging;
using ConviTEC.Persistence;
using ConviTEC.Services.Orders;

namespace ConviTEC.Services.Delivery;

/// <summary>Destino pendiente con el tiempo mínimo desde la ubicación actual del vehículo.</summary>
public sealed record Candidato(string Destino, int Minutos, int Pedidos, string[] Camino);

/// <summary>Resultado de pedir la siguiente entrega.</summary>
public sealed record ResultadoEntrega(
    bool HuboEntrega, bool Finalizado, string Mensaje, string Destino, int MinutosTramo,
    string[] Camino, string[] PedidosEntregados, int MinutosAcumulados, int PedidosRestantes);

public sealed record EstadoRecorrido(
    string Sede, string Ubicacion, int MinutosAcumulados, string[] Paradas, bool EnCurso, int Pendientes);

public sealed record RecorridoTerminado(
    DateTime Fecha, string Origen, int Minutos, string[] Paradas, int PedidosEntregados);

/// <summary>
/// Distribución de los pedidos pendientes de la sede. El vehículo sale de la sede y, en cada paso, Dijkstra calcula el
/// tiempo mínimo desde la ubicación actual hasta cada destino pendiente: se entrega en el más cercano (todos los pedidos
/// de ese destino en la misma visita), la ubicación pasa a ser ese destino y se vuelve a calcular. Al no quedar
/// destinos alcanzables se registra el tiempo total del recorrido.
/// </summary>
public sealed class ServicioEntregas
{
    private sealed class Grupo
    {
        public string Destino = "";
        public ListaEnlazada<Pedido> Pedidos = new();
        public CaminoMinimo Camino = new(false, 0, Array.Empty<string>());
    }

    /// <summary>Forma del archivo en disco (ubicación del vehículo, recorrido en curso y recorridos terminados).</summary>
    public sealed class EstadoGuardado
    {
        public string Ubicacion { get; set; } = "";
        public int Minutos { get; set; }
        public bool EnCurso { get; set; }
        public int Entregados { get; set; }
        public string[] Paradas { get; set; } = Array.Empty<string>();
        public RecorridoTerminado[] Terminados { get; set; } = Array.Empty<RecorridoTerminado>();
    }

    private readonly OpcionesMensajeria _opciones;
    private readonly RedDistribucion _red;
    private readonly IConsultaPedidos _pedidos;
    private readonly string? _archivo;

    private readonly object _candado = new();
    private string _ubicacion = "";
    private int _minutos;
    private bool _enCurso;
    private int _entregados;
    private readonly ListaEnlazada<string> _paradas = new();
    private readonly ListaEnlazada<RecorridoTerminado> _terminados = new();

    /// <param name="archivo">Archivo donde se guarda el estado de las entregas (null = solo en memoria, útil en pruebas).</param>
    public ServicioEntregas(OpcionesMensajeria opciones, RedDistribucion red, IConsultaPedidos pedidos, string? archivo = null)
    {
        _opciones = opciones;
        _red = red;
        _pedidos = pedidos;
        _archivo = archivo;
        Recuperar();
    }

    public EstadoRecorrido Estado()
    {
        lock (_candado)
        {
            return new EstadoRecorrido(
                CiudadSede(), _ubicacion.Length == 0 ? CiudadSede() : _ubicacion,
                _minutos, _paradas.ToArray(), _enCurso, _pedidos.Pendientes().Length);
        }
    }

    /// <summary>Destinos pendientes con su tiempo desde la ubicación actual (lo que Dijkstra calcula para elegir).</summary>
    public Candidato[] Candidatos()
    {
        lock (_candado)
        {
            string desde = _ubicacion.Length == 0 ? CiudadSede() : _ubicacion;
            var resultado = new ListaEnlazada<Candidato>();
            foreach (Grupo grupo in Agrupar(desde))
            {
                resultado.AgregarAlFinal(new Candidato(grupo.Destino, grupo.Camino.Minutos, grupo.Pedidos.Count, grupo.Camino.Ciudades));
            }
            return resultado.ToArray();
        }
    }

    public RecorridoTerminado[] RecorridosTerminados()
    {
        lock (_candado) return _terminados.ToArray();
    }

    /// <summary>Entrega en el destino pendiente más cercano a la ubicación actual.</summary>
    public ResultadoEntrega SiguienteEntrega()
    {
        lock (_candado) return Siguiente();
    }

    /// <summary>Repite la siguiente entrega hasta terminar los pedidos alcanzables.</summary>
    public ResultadoEntrega[] RecorridoCompleto()
    {
        lock (_candado)
        {
            var pasos = new ListaEnlazada<ResultadoEntrega>();
            while (true)
            {
                ResultadoEntrega paso = Siguiente();
                pasos.AgregarAlFinal(paso);
                if (!paso.HuboEntrega || paso.Finalizado) break;
            }
            return pasos.ToArray();
        }
    }

    // ---------- Lógica interna (siempre dentro del candado) ----------

    /// <summary>Un paso de entrega; el estado se guarda en disco al terminar.</summary>
    private ResultadoEntrega Siguiente()
    {
        ResultadoEntrega resultado = SiguienteInterno();
        Guardar();
        return resultado;
    }

    private ResultadoEntrega SiguienteInterno()
    {
        string sede = CiudadSede();
        if (_ubicacion.Length == 0) _ubicacion = sede;

        Grupo? mejor = null;
        foreach (Grupo grupo in Agrupar(_ubicacion))
        {
            if (mejor == null || grupo.Camino.Minutos < mejor.Camino.Minutos) mejor = grupo;
        }

        int pendientes = _pedidos.Pendientes().Length;
        if (mejor == null)
        {
            if (_enCurso)
            {
                int total = _minutos;
                Finalizar(sede);
                return Sin(true, $"Recorrido finalizado: tiempo total {total} minutos. Quedan {pendientes} pedidos sin ruta alcanzable.", total, pendientes);
            }
            string mensaje = pendientes == 0
                ? "No hay pedidos pendientes de entrega."
                : "Los pedidos pendientes no tienen una ruta alcanzable.";
            return Sin(false, mensaje, 0, pendientes);
        }

        var entregados = new ListaEnlazada<string>();
        DateTime ahora = DateTime.Now;
        foreach (Pedido pedido in mejor.Pedidos)
        {
            if (_pedidos.MarcarEntregado(pedido.Id, ahora)) entregados.AgregarAlFinal(pedido.Id);
        }
        if (entregados.Count == 0)
            return Sin(false, "No se pudo registrar la entrega de los pedidos.", _minutos, pendientes);

        if (!_enCurso)
        {
            _enCurso = true;
            _entregados = 0;
            _paradas.Limpiar();
            _paradas.AgregarAlFinal(_ubicacion);
        }
        for (int i = 1; i < mejor.Camino.Ciudades.Length; i++) _paradas.AgregarAlFinal(mejor.Camino.Ciudades[i]);
        _minutos += mejor.Camino.Minutos;
        _ubicacion = mejor.Destino;
        _entregados += entregados.Count;

        int acumulado = _minutos;
        int restantes = _pedidos.Pendientes().Length;
        bool finalizado = Agrupar(_ubicacion).Count == 0;
        string texto = $"Entrega en {mejor.Destino} ({mejor.Camino.Minutos} min).";
        if (finalizado)
        {
            Finalizar(sede);
            texto += $" Recorrido finalizado: tiempo total {acumulado} minutos.";
        }

        return new ResultadoEntrega(true, finalizado, texto, mejor.Destino, mejor.Camino.Minutos,
            mejor.Camino.Ciudades, entregados.ToArray(), acumulado, restantes);
    }

    /// <summary>Agrupa los pedidos pendientes por destino alcanzable desde "desde" (varios pedidos al mismo destino = una visita).</summary>
    private ListaEnlazada<Grupo> Agrupar(string desde)
    {
        var grupos = new ListaEnlazada<Grupo>();
        foreach (Pedido pedido in _pedidos.Pendientes())
        {
            string? destino = _red.ResolverCiudad(pedido.Destino);
            if (destino == null) continue;

            if (grupos.TryBuscar(g => g.Destino == destino, out Grupo? existente))
            {
                existente.Pedidos.AgregarAlFinal(pedido);
                continue;
            }

            CaminoMinimo camino = _red.Camino(desde, destino);
            if (!camino.Alcanzable) continue;

            var nuevo = new Grupo { Destino = destino, Camino = camino };
            nuevo.Pedidos.AgregarAlFinal(pedido);
            grupos.AgregarAlFinal(nuevo);
        }
        return grupos;
    }

    private void Finalizar(string sede)
    {
        _terminados.AgregarAlFinal(new RecorridoTerminado(DateTime.Now, sede, _minutos, _paradas.ToArray(), _entregados));
        _ubicacion = sede;
        _minutos = 0;
        _enCurso = false;
        _entregados = 0;
        _paradas.Limpiar();
    }

    /// <summary>Recupera el estado guardado. Si el archivo no existe o la ubicación ya no está en el mapa, empieza de cero.</summary>
    private void Recuperar()
    {
        if (_archivo == null || !ArchivoJson.TryCargar(_archivo, out EstadoGuardado? guardado) || guardado == null) return;

        string? ubicacion = _red.ResolverCiudad(guardado.Ubicacion);
        _ubicacion = ubicacion ?? "";
        _enCurso = guardado.EnCurso && ubicacion != null;
        _minutos = _enCurso ? guardado.Minutos : 0;
        _entregados = _enCurso ? guardado.Entregados : 0;
        if (_enCurso)
        {
            foreach (string parada in guardado.Paradas ?? Array.Empty<string>()) _paradas.AgregarAlFinal(parada);
        }
        foreach (RecorridoTerminado terminado in guardado.Terminados ?? Array.Empty<RecorridoTerminado>())
            _terminados.AgregarAlFinal(terminado);
    }

    private void Guardar()
    {
        if (_archivo == null) return;
        try
        {
            ArchivoJson.Guardar(_archivo, new EstadoGuardado
            {
                Ubicacion = _ubicacion,
                Minutos = _minutos,
                EnCurso = _enCurso,
                Entregados = _entregados,
                Paradas = _paradas.ToArray(),
                Terminados = _terminados.ToArray()
            });
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"[entregas] No se pudo guardar {_archivo}: {ex.Message}");
        }
    }

    private string CiudadSede() =>
        _red.ResolverCiudad(_opciones.SedeLocal)
        ?? throw new InvalidOperationException($"La sede {_opciones.SedeLocal} no aparece en el mapa de distribución.");

    /// <summary>Resultado sin ninguna entrega nueva (nada pendiente, nada alcanzable o recorrido recién terminado).</summary>
    private ResultadoEntrega Sin(bool finalizado, string mensaje, int acumulado, int restantes) =>
        new(false, finalizado, mensaje, "", 0, Array.Empty<string>(), Array.Empty<string>(), acumulado, restantes);
}
