using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using ConviTEC.DataStructures;
using ConviTEC.Models;
using ConviTEC.Services.Orders;

namespace ConviTEC.Services.Inventory;

/// <summary>
/// Catálogo de productos organizado en un árbol AVL por código: búsqueda por código en O(log n)
/// y recorrido ordenado sin necesidad de ordenar después.
/// Es seguro entre hilos (las operaciones toman un candado).
/// </summary>
public sealed class Catalogo : ICatalogo
{
    private readonly ArbolAvl<string, Producto> _productos = new();
    private readonly object _candado = new();

    public int Count
    {
        get
        {
            lock (_candado) return _productos.Count;
        }
    }

    /// <summary>
    /// Agrega un producto. false si ya existe un producto con ese código (no se modifica nada).
    /// Lanza ArgumentException si el código está vacío o el precio es negativo.
    /// </summary>
    public bool Agregar(Producto producto)
    {
        ArgumentNullException.ThrowIfNull(producto);
        if (string.IsNullOrWhiteSpace(producto.Codigo))
            throw new ArgumentException("El código del producto es obligatorio.", nameof(producto));
        if (producto.Precio < 0)
            throw new ArgumentException("El precio no puede ser negativo.", nameof(producto));

        lock (_candado)
        {
            return _productos.Insertar(producto.Codigo, producto);
        }
    }

    /// <summary>Busca un producto por código. false si el código no existe o es vacío.</summary>
    public bool TryObtener(string codigo, [MaybeNullWhen(false)] out Producto producto)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            producto = null;
            return false;
        }

        lock (_candado)
        {
            return _productos.TryObtener(codigo, out producto);
        }
    }

    public bool TryObtenerPrecio(string codigoProducto, out decimal precio)
    {
        if (TryObtener(codigoProducto, out Producto? producto))
        {
            precio = producto.Precio;
            return true;
        }

        precio = 0;
        return false;
    }

    /// <summary>Todos los productos, ordenados por código.</summary>
    public Producto[] ObtenerTodos()
    {
        lock (_candado)
        {
            return _productos.Valores();
        }
    }

    /// <summary>Productos de una categoría (sin distinguir mayúsculas), ordenados por código. Vacío si no hay ninguno.</summary>
    public Producto[] ObtenerPorCategoria(string categoria)
    {
        var encontrados = new ListaEnlazada<Producto>();
        if (string.IsNullOrWhiteSpace(categoria)) return encontrados.ToArray();

        foreach (Producto producto in ObtenerTodos())
        {
            if (string.Equals(producto.Categoria, categoria, StringComparison.OrdinalIgnoreCase))
                encontrados.AgregarAlFinal(producto);
        }

        return encontrados.ToArray();
    }

    /// <summary>
    /// Carga el catálogo desde un archivo JSON con un arreglo de productos.
    /// Si un código aparece repetido se conserva el primero. Lanza FileNotFoundException si el archivo
    /// no existe, JsonException si el JSON es inválido e InvalidDataException si algún producto es inválido.
    /// </summary>
    public static Catalogo CargarDesdeJson(string ruta)
    {
        if (string.IsNullOrWhiteSpace(ruta))
            throw new ArgumentException("La ruta del archivo es obligatoria.", nameof(ruta));
        if (!File.Exists(ruta))
            throw new FileNotFoundException("No se encontró el archivo de productos.", ruta);

        string texto = File.ReadAllText(ruta);
        var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        Producto[] productos = JsonSerializer.Deserialize<Producto[]>(texto, opciones) ?? Array.Empty<Producto>();

        var catalogo = new Catalogo();
        for (int i = 0; i < productos.Length; i++)
        {
            try
            {
                catalogo.Agregar(productos[i]);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException($"Producto #{i + 1} inválido: {ex.Message}", ex);
            }
        }

        return catalogo;
    }
}