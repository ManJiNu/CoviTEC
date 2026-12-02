using ConviTEC.DataStructures;

namespace ConviTEC.Messaging;

/// <summary>Red simulada en memoria para pruebas y desarrollo sin RabbitMQ.</summary>
public sealed class RedEnMemoria
{
    private readonly ListaEnlazada<BusEnMemoria> _buses = new();

    public BusEnMemoria CrearBus(string sedeLocal, string[] todasLasSedes)
    {
        var bus = new BusEnMemoria(this, sedeLocal, todasLasSedes);
        _buses.AgregarAlFinal(bus);
        return bus;
    }

    internal Task EntregarAsync(Mensaje mensaje)
    {
        foreach (BusEnMemoria bus in _buses)
        {
            if (bus.SedeLocal == mensaje.Destino) return bus.RecibirAsync(mensaje);
        }
        throw new InvalidOperationException($"Sede desconocida: {mensaje.Destino}");
    }
}

public sealed class BusEnMemoria : IBusMensajes
{
    private readonly RedEnMemoria _red;
    private readonly string[] _todas;
    private Func<Mensaje, Task>? _manejador;

    internal BusEnMemoria(RedEnMemoria red, string sedeLocal, string[] todas)
    {
        _red = red;
        SedeLocal = sedeLocal;
        _todas = todas;
    }

    public string SedeLocal { get; }

    /// <summary>Si es true, los mensajes dirigidos a esta sede se pierden (simula una sede caída).</summary>
    public bool Caida { get; set; }

    public string[] OtrasSedes
    {
        get
        {
            var resultado = new ListaEnlazada<string>();
            foreach (string s in _todas)
            {
                if (s != SedeLocal) resultado.AgregarAlFinal(s);
            }
            return resultado.ToArray();
        }
    }

    public Task IniciarAsync(Func<Mensaje, Task> manejador, CancellationToken ct = default)
    {
        _manejador = manejador;
        return Task.CompletedTask;
    }

    public Task EnviarAsync(Mensaje mensaje, CancellationToken ct = default) => _red.EntregarAsync(mensaje);

    internal Task RecibirAsync(Mensaje mensaje)
    {
        if (Caida || _manejador == null) return Task.CompletedTask;
        return _manejador(mensaje);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
