using System.Diagnostics.CodeAnalysis;

namespace ConviTEC.DataStructures;

/// <summary>
/// Árbol AVL (árbol binario de búsqueda auto-balanceado) implementado desde cero.
/// Guarda pares clave-valor, sin claves repetidas. Búsqueda, inserción y eliminación en O(log n).
/// No usa colecciones del lenguaje. No es seguro entre hilos: quien lo use debe protegerlo con lock.
/// </summary>
public sealed class ArbolAvl<TClave, TValor> where TClave : IComparable<TClave>
{
    private sealed class Nodo
    {
        public TClave Clave;
        public TValor Valor;
        public Nodo? Izquierdo;
        public Nodo? Derecho;
        public int Altura = 1;

        public Nodo(TClave clave, TValor valor)
        {
            Clave = clave;
            Valor = valor;
        }
    }

    private Nodo? _raiz;

    /// <summary>Cantidad de elementos.</summary>
    public int Count { get; private set; }

    public bool EstaVacio => Count == 0;

    /// <summary>Altura del árbol (0 si está vacío). Sirve para comprobar el balanceo.</summary>
    public int Altura => AlturaDe(_raiz);

    /// <summary>Inserta un par clave-valor. Devuelve false (sin cambiar nada) si la clave ya existe.</summary>
    public bool Insertar(TClave clave, TValor valor)
    {
        ArgumentNullException.ThrowIfNull(clave);

        bool insertado = false;
        _raiz = InsertarEn(_raiz, clave, valor, ref insertado);
        if (insertado) Count++;
        return insertado;
    }

    /// <summary>Busca el valor de una clave. false si no existe o el árbol está vacío.</summary>
    public bool TryObtener(TClave clave, [MaybeNullWhen(false)] out TValor valor)
    {
        ArgumentNullException.ThrowIfNull(clave);

        Nodo? nodo = BuscarNodo(clave);
        if (nodo == null)
        {
            valor = default;
            return false;
        }

        valor = nodo.Valor;
        return true;
    }

    public bool Contiene(TClave clave)
    {
        ArgumentNullException.ThrowIfNull(clave);
        return BuscarNodo(clave) != null;
    }

    /// <summary>Reemplaza el valor de una clave existente. false si la clave no existe.</summary>
    public bool Actualizar(TClave clave, TValor valor)
    {
        ArgumentNullException.ThrowIfNull(clave);

        Nodo? nodo = BuscarNodo(clave);
        if (nodo == null) return false;

        nodo.Valor = valor;
        return true;
    }

    /// <summary>Elimina una clave. false si no existe.</summary>
    public bool Eliminar(TClave clave)
    {
        ArgumentNullException.ThrowIfNull(clave);

        bool eliminado = false;
        _raiz = EliminarEn(_raiz, clave, ref eliminado);
        if (eliminado) Count--;
        return eliminado;
    }

    public void Limpiar()
    {
        _raiz = null;
        Count = 0;
    }

    /// <summary>Claves en orden ascendente, en un arreglo nativo.</summary>
    public TClave[] Claves()
    {
        var claves = new TClave[Count];
        var valores = new TValor[Count];
        int i = 0;
        RecorrerEnOrden(_raiz, claves, valores, ref i);
        return claves;
    }

    /// <summary>Valores en el orden ascendente de sus claves, en un arreglo nativo.</summary>
    public TValor[] Valores()
    {
        var claves = new TClave[Count];
        var valores = new TValor[Count];
        int i = 0;
        RecorrerEnOrden(_raiz, claves, valores, ref i);
        return valores;
    }

    // ---------- Búsqueda ----------

    private Nodo? BuscarNodo(TClave clave)
    {
        Nodo? actual = _raiz;
        while (actual != null)
        {
            int comparacion = clave.CompareTo(actual.Clave);
            if (comparacion == 0) return actual;
            actual = comparacion < 0 ? actual.Izquierdo : actual.Derecho;
        }
        return null;
    }

    // ---------- Inserción y eliminación ----------

    private static Nodo InsertarEn(Nodo? nodo, TClave clave, TValor valor, ref bool insertado)
    {
        if (nodo == null)
        {
            insertado = true;
            return new Nodo(clave, valor);
        }

        int comparacion = clave.CompareTo(nodo.Clave);
        if (comparacion < 0) nodo.Izquierdo = InsertarEn(nodo.Izquierdo, clave, valor, ref insertado);
        else if (comparacion > 0) nodo.Derecho = InsertarEn(nodo.Derecho, clave, valor, ref insertado);
        else return nodo; // clave duplicada: no se inserta

        return Balancear(nodo);
    }

    private static Nodo? EliminarEn(Nodo? nodo, TClave clave, ref bool eliminado)
    {
        if (nodo == null) return null;

        int comparacion = clave.CompareTo(nodo.Clave);
        if (comparacion < 0)
        {
            nodo.Izquierdo = EliminarEn(nodo.Izquierdo, clave, ref eliminado);
        }
        else if (comparacion > 0)
        {
            nodo.Derecho = EliminarEn(nodo.Derecho, clave, ref eliminado);
        }
        else
        {
            eliminado = true;

            // Con 0 o 1 hijo, el hijo (o null) toma su lugar.
            if (nodo.Izquierdo == null) return nodo.Derecho;
            if (nodo.Derecho == null) return nodo.Izquierdo;

            // Con 2 hijos: se copia el sucesor (mínimo del subárbol derecho) y se elimina de allí.
            Nodo sucesor = Minimo(nodo.Derecho);
            nodo.Clave = sucesor.Clave;
            nodo.Valor = sucesor.Valor;
            bool ignorado = false;
            nodo.Derecho = EliminarEn(nodo.Derecho, sucesor.Clave, ref ignorado);
        }

        return Balancear(nodo);
    }

    private static Nodo Minimo(Nodo nodo)
    {
        while (nodo.Izquierdo != null) nodo = nodo.Izquierdo;
        return nodo;
    }

    // ---------- Balanceo AVL ----------

    private static int AlturaDe(Nodo? nodo)
    {
        return nodo == null ? 0 : nodo.Altura;
    }

    private static void ActualizarAltura(Nodo nodo)
    {
        nodo.Altura = 1 + Math.Max(AlturaDe(nodo.Izquierdo), AlturaDe(nodo.Derecho));
    }

    /// <summary>Positivo: más pesado a la izquierda. Negativo: más pesado a la derecha.</summary>
    private static int FactorDeBalance(Nodo? nodo)
    {
        return nodo == null ? 0 : AlturaDe(nodo.Izquierdo) - AlturaDe(nodo.Derecho);
    }

    private static Nodo RotarDerecha(Nodo y)
    {
        Nodo x = y.Izquierdo!;
        y.Izquierdo = x.Derecho;
        x.Derecho = y;
        ActualizarAltura(y);
        ActualizarAltura(x);
        return x;
    }

    private static Nodo RotarIzquierda(Nodo x)
    {
        Nodo y = x.Derecho!;
        x.Derecho = y.Izquierdo;
        y.Izquierdo = x;
        ActualizarAltura(x);
        ActualizarAltura(y);
        return y;
    }

    private static Nodo Balancear(Nodo nodo)
    {
        ActualizarAltura(nodo);
        int factor = FactorDeBalance(nodo);

        if (factor > 1)
        {
            // Caso izquierda-derecha: primero se rota el hijo izquierdo.
            if (FactorDeBalance(nodo.Izquierdo) < 0) nodo.Izquierdo = RotarIzquierda(nodo.Izquierdo!);
            return RotarDerecha(nodo);
        }

        if (factor < -1)
        {
            // Caso derecha-izquierda: primero se rota el hijo derecho.
            if (FactorDeBalance(nodo.Derecho) > 0) nodo.Derecho = RotarDerecha(nodo.Derecho!);
            return RotarIzquierda(nodo);
        }

        return nodo;
    }

    // ---------- Recorrido ----------

    private static void RecorrerEnOrden(Nodo? nodo, TClave[] claves, TValor[] valores, ref int i)
    {
        if (nodo == null) return;

        RecorrerEnOrden(nodo.Izquierdo, claves, valores, ref i);
        claves[i] = nodo.Clave;
        valores[i] = nodo.Valor;
        i++;
        RecorrerEnOrden(nodo.Derecho, claves, valores, ref i);
    }
}