namespace ConviTEC.Models;

/// <summary>
/// Producto del catálogo de ConviTEC: código único, nombre, descripción, categoría y precio de venta.
/// (No incluye existencias: esas viven en el inventario de cada sede.)
/// </summary>
public sealed class Producto
{
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Categoria { get; set; } = "";

    /// <summary>Precio de venta en colones.</summary>
    public decimal Precio { get; set; }
}