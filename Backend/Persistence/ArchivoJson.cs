using System.Text.Json;
using System.Text.Json.Serialization;

namespace ConviTEC.Persistence;

/// <summary>
/// Lectura y escritura de archivos JSON para persistir el estado de la sede (reglas 15 y 16).
/// La escritura es atómica: se escribe un archivo temporal y luego se reemplaza el definitivo,
/// así un corte de luz a mitad de escritura no deja el archivo a medias.
/// </summary>
public static class ArchivoJson
{
    private static readonly JsonSerializerOptions Opciones = CrearOpciones();

    private static JsonSerializerOptions CrearOpciones()
    {
        var opciones = new JsonSerializerOptions { WriteIndented = true, PropertyNameCaseInsensitive = true };
        opciones.Converters.Add(new JsonStringEnumConverter());
        return opciones;
    }

    /// <summary>Guarda el valor en la ruta (crea la carpeta si hace falta).</summary>
    public static void Guardar<T>(string ruta, T valor)
    {
        string? carpeta = Path.GetDirectoryName(Path.GetFullPath(ruta));
        if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);

        string temporal = ruta + ".tmp";
        File.WriteAllText(temporal, JsonSerializer.Serialize(valor, Opciones));
        File.Move(temporal, ruta, overwrite: true);
    }

    /// <summary>
    /// Carga el valor. false si el archivo no existe, está vacío o tiene JSON inválido
    /// (en ese caso la sede arranca con estado inicial en lugar de caerse).
    /// </summary>
    public static bool TryCargar<T>(string ruta, out T? valor)
    {
        valor = default;
        try
        {
            if (!File.Exists(ruta)) return false;
            string texto = File.ReadAllText(ruta);
            if (string.IsNullOrWhiteSpace(texto)) return false;
            valor = JsonSerializer.Deserialize<T>(texto, Opciones);
            return valor != null;
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"[persistencia] Archivo dañado, se ignora: {ruta} ({ex.Message})");
            return false;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"[persistencia] No se pudo leer {ruta}: {ex.Message}");
            return false;
        }
    }
}
