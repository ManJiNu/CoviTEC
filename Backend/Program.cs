using System.Text.Json.Serialization;
using ConviTEC.Messaging;
using ConviTEC.Provisional;
using ConviTEC.Services.Delivery;
using ConviTEC.Services.Sales;
using ConviTEC.Services.Orders;

// Punto de entrada compartido (todos los integrantes). Cada sede es una instancia de este programa:
//   dotnet run --project Backend --urls http://localhost:5001 --Mensajeria:SedeLocal=Liberia
// Credenciales propias de cada computadora van en Backend/appsettings.Local.json (no se sube a Git).

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);
builder.Configuration.AddCommandLine(args); // la línea de comandos tiene prioridad sobre los archivos

OpcionesMensajeria opciones = builder.Configuration.GetSection("Mensajeria").Get<OpcionesMensajeria>()
                              ?? new OpcionesMensajeria();

if (string.IsNullOrWhiteSpace(opciones.SedeLocal))
    throw new InvalidOperationException("Falta Mensajeria:SedeLocal (Liberia, Alajuela, SanJose o Limon).");
if (Array.IndexOf(opciones.Sedes, opciones.SedeLocal) < 0)
    throw new InvalidOperationException($"La sede '{opciones.SedeLocal}' no está en Mensajeria:Sedes.");

builder.Services.AddSingleton(opciones);
builder.Services.AddSingleton<IBusMensajes>(new RabbitMqBus(opciones));

// PROVISIONAL (Personas 1 y 2): reemplazar por las implementaciones reales cuando existan.
builder.Services.AddSingleton<IInventarioLocal>(InventarioTemporal.ParaSede(opciones.SedeLocal));
builder.Services.AddSingleton<IInventarioGlobal, GlobalTemporal>();
builder.Services.AddSingleton<ICatalogo, CatalogoTemporal>();

// Red de distribución real (grafo de Persona 2 + Dijkstra): lee Data/rutas.json.
string? archivoRutas = builder.Configuration["Distribucion:ArchivoRutas"]
                       ?? RedDistribucion.BuscarArchivoRutas(builder.Environment.ContentRootPath)
                       ?? RedDistribucion.BuscarArchivoRutas(AppContext.BaseDirectory);
if (archivoRutas == null)
    throw new InvalidOperationException("No se encontró Data/rutas.json. Indique la ruta con --Distribucion:ArchivoRutas=<archivo>.");
builder.Services.AddSingleton(new RedDistribucion(archivoRutas));
builder.Services.AddSingleton<IRutas, RutasReales>();
builder.Services.AddSingleton<AlmacenTemporal>();
builder.Services.AddSingleton<IAlmacenPedidos>(sp => sp.GetRequiredService<AlmacenTemporal>());
builder.Services.AddSingleton<IConsultaPedidos>(sp => sp.GetRequiredService<AlmacenTemporal>());

builder.Services.AddSingleton<ManejadorSede>();
builder.Services.AddSingleton<ServicioPedidos>();
builder.Services.AddSingleton<ServicioEntregas>();
builder.Services.AddSingleton<ServicioVentas>();
builder.Services.AddHostedService<ServicioMensajeria>();

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

// Se crea desde el inicio para que ya esté escuchando las respuestas de reserva.
app.Services.GetRequiredService<ServicioPedidos>();

// Frontend web de la sede: Backend/wwwroot (index.html, estilos.css, app.js).
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => "ok");
app.MapPedidos();
app.MapConsultas();
app.MapEntregas();
app.MapVentas();

app.Run();
