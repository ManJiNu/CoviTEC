using ConviTEC.DataStructures;
using ConviTEC.Services.Orders;

namespace ConviTEC.Services.Inventory;

/// <summary>
/// Copia local de las existencias de TODAS las sedes (se alimenta con mensajes de las otras sedes).
/// Estructura: un árbol AVL por sede (código de producto -> cantidad), y un AVL externo sede -> árbol.
/// Las cantidades son absolutas: Actualizar fija el valor, no lo suma, por eso repetir un mensaje es inofensivo.
/// No se persiste: se reconstruye al arrancar pidiendo el inventario a las demás sedes.
/// Es seguro entre hilos (las operaciones toman un candado).
/// </summary>
public sealed class InventarioGlobal : IInventarioGlobal
{
    private readonly ArbolAvl<string, ArbolAvl<string, int>> _porSede = new();
    private readonly object _candado = new();

    /// <summary>Existencia de un producto en una sede. 0 si la sede o el producto no se conocen.</summary>
    public int Existencia(string sede, string codigoProducto)
    {
        if (string.IsNullOrWhiteSpace(sede) || string.IsNullOrWhiteSpace(codigoProducto)) return 0;

        lock (_candado)
        {
            if (!_porSede.TryObtener(sede, out ArbolAvl<string, int>? existencias)) return 0;
            return existencias.TryObtener(codigoProducto, out int cantidad) ? cantidad : 0;
        }
    }

    /// <summary>
    /// Fija la existencia de un producto en una sede (crea la sede o el producto si no existían).
    /// Lanza ArgumentException si la sede o el código están vacíos, y ArgumentOutOfRangeException si la cantidad es negativa.
    /// </summary>
    public void Actualizar(string sede, string codigoProducto, int cantidad)
    {
        if (string.IsNullOrWhiteSpace(sede))
            throw new ArgumentException("La sede es obligatoria.", nameof(sede));
        if (string.IsNullOrWhiteSpace(codigoProducto))
            throw new ArgumentException("El código del producto es obligatorio.", nameof(codigoProducto));
        if (cantidad < 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La existencia no puede ser negativa.");

        lock (_candado)
        {
            ArbolAvl<string, int>? existencias;
            if (!_porSede.TryObtener(sede, out existencias))
            {
                existencias = new ArbolAvl<string, int>();
                _porSede.Insertar(sede, existencias);
            }

            if (!existencias.Actualizar(codigoProducto, cantidad))
                existencias.Insertar(codigoProducto, cantidad);
        }
    }
}