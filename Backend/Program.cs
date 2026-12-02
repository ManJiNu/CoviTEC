using System.Text.Json.Serialization;
using ConviTEC.Messaging;
using ConviTEC.Models;
using ConviTEC.Services.Inventory;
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

// Carpeta de datos del proyecto (Data/) y carpeta donde esta sede guarda su estado: Data/estado/<sede>/
string? archivoRutas = builder.Configuration["Distribucion:ArchivoRutas"]
                       ?? RedDistribucion.BuscarArchivoRutas(builder.Environment.ContentRootPath)
                       ?? RedDistribucion.BuscarArchivoRutas(AppContext.BaseDirectory);
if (archivoRutas == null)
    throw new InvalidOperationException("No se encontró Data/rutas.json. Indique la ruta con --Distribucion:ArchivoRutas=<archivo>.");
string carpetaDatos = Path.GetDirectoryName(Path.GetFullPath(archivoRutas))!;
string carpetaEstado = builder.Configuration["Persistencia:Carpeta"]
                       ?? Path.Combine(carpetaDatos, "estado", opciones.SedeLocal);

// Catálogo de productos (árbol AVL) cargado desde Data/Productos.json; es el mismo archivo en todas las sedes.
string archivoProductos = builder.Configuration["Catalogo:Archivo"] ?? Path.Combine(carpetaDatos, "Productos.json");
var catalogo = Catalogo.CargarDesdeJson(archivoProductos);
builder.Services.AddSingleton(catalogo);
builder.Services.AddSingleton<ICatalogo>(catalogo);

// Inventario local: se recupera de Data/estado/<sede>/inventario.json; la primera vez arranca con
// las existencias de Data/InventarioInicial.json (si la sede aparece ahí) y 0 en el resto de productos.
LineaProducto[] iniciales = InventarioInicial.Leer(Path.Combine(carpetaDatos, "InventarioInicial.json"), opciones.SedeLocal);
var inventarioLocal = new InventarioLocal(Path.Combine(carpetaEstado, "inventario.json"), iniciales);
string[] codigosCatalogo = new string[catalogo.Count];
Producto[] productosCatalogo = catalogo.ObtenerTodos();
for (int i = 0; i < productosCatalogo.Length; i++) codigosCatalogo[i] = productosCatalogo[i].Codigo;
inventarioLocal.AsegurarProductos(codigosCatalogo);
builder.Services.AddSingleton<IInventarioLocal>(inventarioLocal);
builder.Services.AddSingleton<IAdministradorInventario>(inventarioLocal);
builder.Services.AddSingleton<IInventarioGlobal, InventarioGlobal>();

// Pedidos pendientes e historial: se recuperan de Data/estado/<sede>/pedidos.json.
var almacen = new AlmacenPedidos(Path.Combine(carpetaEstado, "pedidos.json"));
builder.Services.AddSingleton<IAlmacenPedidos>(almacen);
builder.Services.AddSingleton<IConsultaPedidos>(almacen);

// Red de distribución real (grafo de Persona 2 + Dijkstra): lee Data/rutas.json.
builder.Services.AddSingleton(new RedDistribucion(archivoRutas));
builder.Services.AddSingleton<IRutas, RutasReales>();

builder.Services.AddSingleton<ManejadorSede>();
builder.Services.AddSingleton<ServicioPedidos>();
builder.Services.AddSingleton(sp => new ServicioEntregas(
    opciones, sp.GetRequiredService<RedDistribucion>(), sp.GetRequiredService<IConsultaPedidos>(),
    Path.Combine(carpetaEstado, "entregas.json")));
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
app.MapInventario();

app.Run();
