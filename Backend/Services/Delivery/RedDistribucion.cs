using System.Globalization;
using System.Text;
using Backend.Algorithms;

namespace ConviTEC.Services.Delivery;

/// <summary>Camino de tiempo mínimo entre dos ciudades. Ciudades incluye origen, puntos intermedios y destino.</summary>
public sealed record CaminoMinimo(bool Alcanzable, int Minutos, string[] Ciudades);

/// <summary>
/// Red de distribución: carga el grafo desde el archivo JSON (Grafo y Ruta, Persona 2) y calcula
/// caminos mínimos con el Dijkstra propio (Persona 2). Cada consulta usa su propia instancia de Dijkstra,
/// así que se puede llamar desde varias solicitudes a la vez.
/// </summary>
public sealed class RedDistribucion
{
    private readonly string[] _ciudades;
    private readonly int[,] _matriz;

    public RedDistribucion(string archivoRutas)
    {
        if (!File.Exists(archivoRutas))
            throw new FileNotFoundException($"No se encontró el archivo de rutas: {archivoRutas}");

        Ruta[] rutas = new Ruta().obtenerRuta(archivoRutas);
        var grafo = new Grafo();
        grafo.obtenerCiudades(rutas);
        grafo.crearMatriz(rutas);
        _ciudades = grafo.obtenerVertices();
        _matriz = grafo.obtenerMatriz();
    }

    public string[] Ciudades => (string[])_ciudades.Clone();

    /// <summary>Busca Data/rutas.json subiendo por las carpetas padre; null si no existe.</summary>
    public static string? BuscarArchivoRutas(string carpetaInicial)
    {
        DirectoryInfo? carpeta = new DirectoryInfo(carpetaInicial);
        while (carpeta != null)
        {
            string candidato = Path.Combine(carpeta.FullName, "Data", "rutas.json");
            if (File.Exists(candidato)) return candidato;
            carpeta = carpeta.Parent;
        }
        return null;
    }

    /// <summary>Clave para comparar nombres sin importar tildes, mayúsculas ni espacios ("SanJose" = "San José").</summary>
    public static string Clave(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "";
        string descompuesto = texto.Normalize(NormalizationForm.FormD);
        var resultado = new StringBuilder();
        foreach (char c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) resultado.Append(char.ToLowerInvariant(c));
        }
        return resultado.ToString();
    }

    /// <summary>Nombre exacto de la ciudad en el grafo, o null si no existe.</summary>
    public string? ResolverCiudad(string? nombre)
    {
        string clave = Clave(nombre);
        if (clave.Length == 0) return null;
        for (int i = 0; i < _ciudades.Length; i++)
        {
            if (Clave(_ciudades[i]) == clave) return _ciudades[i];
        }
        return null;
    }

    /// <summary>Camino de menor tiempo entre dos ciudades (Dijkstra). No alcanzable si no hay conexión o no existen.</summary>
    public CaminoMinimo Camino(string origen, string destino)
    {
        int iOrigen = IndiceDe(origen);
        int iDestino = IndiceDe(destino);
        if (iOrigen < 0 || iDestino < 0) return NoAlcanzable();

        var dijkstra = new Dijkstra(_matriz);
        dijkstra.calcularDijkstra(iOrigen);
        int distancia = dijkstra.obtenerDistancia(iDestino);
        if (distancia == int.MaxValue) return NoAlcanzable();

        int[] indices = dijkstra.obtenerCamino(iDestino);
        string[] nombres = new string[indices.Length];
        for (int i = 0; i < indices.Length; i++) nombres[i] = _ciudades[indices[i]];
        return new CaminoMinimo(true, distancia, nombres);
    }

    private int IndiceDe(string nombre)
    {
        string clave = Clave(nombre);
        if (clave.Length == 0) return -1;
        for (int i = 0; i < _ciudades.Length; i++)
        {
            if (Clave(_ciudades[i]) == clave) return i;
        }
        return -1;
    }

    private static CaminoMinimo NoAlcanzable() => new(false, 0, Array.Empty<string>());
}
