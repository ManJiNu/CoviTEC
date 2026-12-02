using ConviTEC.Services.Orders;

namespace ConviTEC.Services.Delivery;

/// <summary>Implementación real de IRutas: verifica la ruta sobre el grafo con Dijkstra.</summary>
public sealed class RutasReales : IRutas
{
    private readonly RedDistribucion _red;

    public RutasReales(RedDistribucion red)
    {
        _red = red;
    }

    public ResultadoRuta Verificar(string sedeOrigen, string destino)
    {
        string? origen = _red.ResolverCiudad(sedeOrigen);
        if (origen == null)
            return new ResultadoRuta(false, 0, $"La sede {sedeOrigen} no aparece en el mapa de distribución.");

        string? punto = _red.ResolverCiudad(destino);
        if (punto == null)
            return new ResultadoRuta(false, 0, $"El destino '{destino}' no existe en el mapa de distribución.");

        CaminoMinimo camino = _red.Camino(origen, punto);
        if (!camino.Alcanzable)
        {
            string nota = EsGuanacaste(origen) != EsGuanacaste(punto)
                ? " Guanacaste forma un componente aislado del grafo de entregas."
                : "";
            return new ResultadoRuta(false, 0, $"No existe una ruta desde {origen} hasta {punto}.{nota}");
        }

        return new ResultadoRuta(true, camino.Minutos, "", punto);
    }

    private static bool EsGuanacaste(string ciudad)
    {
        string clave = RedDistribucion.Clave(ciudad);
        return clave == "liberia" || clave == "canas";
    }
}
