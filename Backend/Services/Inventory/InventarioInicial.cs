using ConviTEC.Messaging;
using ConviTEC.Persistence;

namespace ConviTEC.Services.Inventory;

/// <summary>
/// Existencias con las que arranca cada sede la PRIMERA vez (cuando todavía no tiene archivo de estado).
/// Se lee de Data/InventarioInicial.json: [ { "sede": "Liberia", "lineas": [ { "codigo": "A001", "cantidad": 10 } ] } ]
/// </summary>
public static class InventarioInicial
{
    public sealed class ExistenciasDeSede
    {
        public string Sede { get; set; } = "";
        public LineaProducto[] Lineas { get; set; } = Array.Empty<LineaProducto>();
    }

    /// <summary>Líneas de la sede indicada; vacío si el archivo no existe o la sede no aparece.</summary>
    public static LineaProducto[] Leer(string archivo, string sede)
    {
        if (!ArchivoJson.TryCargar(archivo, out ExistenciasDeSede[]? sedes) || sedes == null)
            return Array.Empty<LineaProducto>();

        foreach (ExistenciasDeSede candidata in sedes)
        {
            if (string.Equals(candidata.Sede, sede, StringComparison.OrdinalIgnoreCase))
                return candidata.Lineas ?? Array.Empty<LineaProducto>();
        }
        return Array.Empty<LineaProducto>();
    }
}
