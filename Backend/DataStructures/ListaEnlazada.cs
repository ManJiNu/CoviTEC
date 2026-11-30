using System.Diagnostics.CodeAnalysis;

namespace ConviTEC.DataStructures;

/// <summary>
/// Lista enlazada simple implementada desde cero (no usa List&lt;T&gt; ni otras colecciones del lenguaje).
/// Permite elementos duplicados. No es segura entre hilos: quien la use debe protegerla con lock.
/// </summary>
public sealed class ListaEnlazada<T>
{
    private sealed class Nodo
    {
        public T Valor;
        public Nodo? Siguiente;

        public Nodo(T valor)
        {
            Valor = valor;
        }
    }

    private Nodo? _cabeza;
    private Nodo? _cola;

    /// <summary>Cantidad de elementos en la lista.</summary>
    public int Count { get; private set; }

    public bool EstaVacia => Count == 0;

    /// <summary>Agrega un elemento al final. O(1).</summary>
    public void AgregarAlFinal(T elemento)
    {
        var nodo = new Nodo(elemento);
        if (_cola == null)
        {
            _cabeza = nodo;
            _cola = nodo;
        }
        else
        {
            _cola.Siguiente = nodo;
            _cola = nodo;
        }
        Count++;
    }

    /// <summary>Agrega un elemento al inicio. O(1).</summary>
    public void AgregarAlInicio(T elemento)
    {
        var nodo = new Nodo(elemento) { Siguiente = _cabeza };
        _cabeza = nodo;
        _cola ??= nodo;
        Count++;
    }

    /// <summary>Busca el primer elemento que cumpla el criterio. false si no existe o la lista está vacía.</summary>
    public bool TryBuscar(Predicate<T> criterio, [MaybeNullWhen(false)] out T elemento)
    {
        ArgumentNullException.ThrowIfNull(criterio);

        for (Nodo? actual = _cabeza; actual != null; actual = actual.Siguiente)
        {
            if (criterio(actual.Valor))
            {
                elemento = actual.Valor;
                return true;
            }
        }

        elemento = default;
        return false;
    }

    public bool Contiene(Predicate<T> criterio)
    {
        return TryBuscar(criterio, out _);
    }

    /// <summary>Elimina el PRIMER elemento que cumpla el criterio. false si no existe.</summary>
    public bool Eliminar(Predicate<T> criterio)
    {
        ArgumentNullException.ThrowIfNull(criterio);

        Nodo? anterior = null;
        Nodo? actual = _cabeza;

        while (actual != null)
        {
            if (criterio(actual.Valor))
            {
                if (anterior == null) _cabeza = actual.Siguiente;
                else anterior.Siguiente = actual.Siguiente;

                if (actual == _cola) _cola = anterior;

                Count--;
                return true;
            }

            anterior = actual;
            actual = actual.Siguiente;
        }

        return false;
    }

    /// <summary>Quita y devuelve el primer elemento (uso tipo cola). false si la lista está vacía.</summary>
    public bool TryQuitarPrimero([MaybeNullWhen(false)] out T elemento)
    {
        if (_cabeza == null)
        {
            elemento = default;
            return false;
        }

        elemento = _cabeza.Valor;
        _cabeza = _cabeza.Siguiente;
        if (_cabeza == null) _cola = null;

        Count--;
        return true;
    }

    /// <summary>Devuelve el elemento en la posición indicada (base 0). Lanza ArgumentOutOfRangeException si no existe.</summary>
    public T ObtenerEn(int indice)
    {
        if (indice < 0 || indice >= Count)
            throw new ArgumentOutOfRangeException(nameof(indice), "Índice fuera de rango.");

        Nodo actual = _cabeza!;
        for (int i = 0; i < indice; i++) actual = actual.Siguiente!;
        return actual.Valor;
    }

    public void Limpiar()
    {
        _cabeza = null;
        _cola = null;
        Count = 0;
    }

    /// <summary>Copia los elementos a un arreglo nativo, en orden.</summary>
    public T[] ToArray()
    {
        var resultado = new T[Count];
        int i = 0;
        for (Nodo? actual = _cabeza; actual != null; actual = actual.Siguiente)
        {
            resultado[i++] = actual.Valor;
        }
        return resultado;
    }

    /// <summary>Permite usar foreach sin implementar IEnumerable (así no se habilita LINQ por accidente).</summary>
    public IEnumerator<T> GetEnumerator()
    {
        for (Nodo? actual = _cabeza; actual != null; actual = actual.Siguiente)
        {
            yield return actual.Valor;
        }
    }
}