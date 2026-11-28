using ConviTEC.Services.Orders;

namespace ConviTEC.Messaging;

/// <summary>
/// Tarea de fondo de cada sede: se conecta a RabbitMQ (con reintentos), sincroniza el inventario global
/// y vigila la expiración de reservas mientras la aplicación está corriendo.
/// </summary>
public sealed class ServicioMensajeria : BackgroundService
{
    private const int IntentosMaximos = 10;

    private readonly IBusMensajes _bus;
    private readonly ManejadorSede _manejador;
    private readonly ILogger<ServicioMensajeria> _log;
    private readonly IHostApplicationLifetime _vida;

    public ServicioMensajeria(IBusMensajes bus, ManejadorSede manejador,
        ILogger<ServicioMensajeria> log, IHostApplicationLifetime vida)
    {
        _bus = bus;
        _manejador = manejador;
        _log = log;
        _vida = vida;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        for (int intento = 1; ; intento++)
        {
            try
            {
                _log.LogInformation("Sede {Sede}: conectando a RabbitMQ (intento {Intento}/{Max})...",
                    _bus.SedeLocal, intento, IntentosMaximos);

                // Cada intento tiene un límite de tiempo para que una conexión colgada no pase inadvertida.
                using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
                limite.CancelAfter(TimeSpan.FromSeconds(10));
                await _bus.IniciarAsync(_manejador.ProcesarAsync, limite.Token);
                break;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                _log.LogWarning("No se pudo conectar a RabbitMQ (intento {Intento}/{Max}): {Mensaje}",
                    intento, IntentosMaximos, ex.Message);

                if (intento >= IntentosMaximos)
                {
                    _log.LogCritical("La sede {Sede} no pudo conectarse a RabbitMQ. Revise Host, Usuario y Contrasena en appsettings.",
                        _bus.SedeLocal);
                    _vida.StopApplication();
                    return;
                }
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }

        _log.LogInformation("Sede {Sede} conectada a RabbitMQ.", _bus.SedeLocal);
        await _manejador.SincronizarInventarioAsync();
        await _manejador.EjecutarExpiracionAsync(ct);
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        await base.StopAsync(ct);
        await _bus.DisposeAsync();
    }
}
