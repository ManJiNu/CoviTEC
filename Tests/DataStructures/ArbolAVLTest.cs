using ConviTEC.DataStructures;
using Xunit;

namespace ConviTEC.Tests;

public class ArbolAvlTests
{
    private static ArbolAvl<int, string> CrearConClaves(params int[] claves)
    {
        var arbol = new ArbolAvl<int, string>();
        foreach (int clave in claves) arbol.Insertar(clave, "v" + clave);
        return arbol;
    }

    // ---------- Casos básicos ----------

    [Fact]
    public void ArbolNuevo_EstaVacio()
    {
        var arbol = new ArbolAvl<int, string>();

        Assert.True(arbol.EstaVacio);
        Assert.Equal(0, arbol.Count);
        Assert.Equal(0, arbol.Altura);
        Assert.Empty(arbol.Claves());
        Assert.Empty(arbol.Valores());
    }

    [Fact]
    public void Insertar_YObtener_DevuelveElValor()
    {
        var arbol = new ArbolAvl<string, decimal>();
        arbol.Insertar("A001", 1500m);
        arbol.Insertar("A002", 800m);

        Assert.True(arbol.TryObtener("A002", out decimal precio));
        Assert.Equal(800m, precio);
        Assert.Equal(2, arbol.Count);
    }

    [Fact]
    public void TryObtener_ClaveInexistente_DevuelveFalse()
    {
        var arbol = CrearConClaves(10, 20);

        Assert.False(arbol.TryObtener(99, out _));
        Assert.False(arbol.Contiene(99));
    }

    [Fact]
    public void TryObtener_ArbolVacio_DevuelveFalse()
    {
        var arbol = new ArbolAvl<int, string>();

        Assert.False(arbol.TryObtener(1, out _));
    }

    // ---------- Duplicados y actualización ----------

    [Fact]
    public void Insertar_ClaveDuplicada_DevuelveFalseYNoCambiaNada()
    {
        var arbol = new ArbolAvl<int, string>();
        Assert.True(arbol.Insertar(5, "original"));

        Assert.False(arbol.Insertar(5, "otro"));

        Assert.Equal(1, arbol.Count);
        arbol.TryObtener(5, out string? valor);
        Assert.Equal("original", valor);
    }

    [Fact]
    public void Actualizar_ClaveExistente_CambiaElValor()
    {
        var arbol = CrearConClaves(1, 2, 3);

        Assert.True(arbol.Actualizar(2, "nuevo"));

        arbol.TryObtener(2, out string? valor);
        Assert.Equal("nuevo", valor);
        Assert.Equal(3, arbol.Count);
    }

    [Fact]
    public void Actualizar_ClaveInexistente_DevuelveFalse()
    {
        var arbol = CrearConClaves(1, 2, 3);

        Assert.False(arbol.Actualizar(99, "x"));
        Assert.Equal(3, arbol.Count);
    }

    // ---------- Orden y balanceo ----------

    [Fact]
    public void Claves_SeEntreganOrdenadas_AunqueSeInsertenDesordenadas()
    {
        var arbol = CrearConClaves(50, 20, 70, 10, 30, 60, 80, 25, 35);

        Assert.Equal(new[] { 10, 20, 25, 30, 35, 50, 60, 70, 80 }, arbol.Claves());
    }

    [Fact]
    public void Valores_SiguenElOrdenDeLasClaves()
    {
        var arbol = CrearConClaves(3, 1, 2);

        Assert.Equal(new[] { "v1", "v2", "v3" }, arbol.Valores());
    }

    [Fact]
    public void RotacionSimpleDerecha_AlInsertarDescendente()
    {
        var arbol = CrearConClaves(3, 2, 1);

        Assert.Equal(2, arbol.Altura);
        Assert.Equal(new[] { 1, 2, 3 }, arbol.Claves());
    }

    [Fact]
    public void RotacionSimpleIzquierda_AlInsertarAscendente()
    {
        var arbol = CrearConClaves(1, 2, 3);

        Assert.Equal(2, arbol.Altura);
        Assert.Equal(new[] { 1, 2, 3 }, arbol.Claves());
    }

    [Fact]
    public void RotacionDobleIzquierdaDerecha()
    {
        var arbol = CrearConClaves(3, 1, 2);

        Assert.Equal(2, arbol.Altura);
        Assert.Equal(new[] { 1, 2, 3 }, arbol.Claves());
    }

    [Fact]
    public void RotacionDobleDerechaIzquierda()
    {
        var arbol = CrearConClaves(1, 3, 2);

        Assert.Equal(2, arbol.Altura);
        Assert.Equal(new[] { 1, 2, 3 }, arbol.Claves());
    }

    [Fact]
    public void InsertarMilClavesAscendentes_MantieneAlturaLogaritmica()
    {
        var arbol = new ArbolAvl<int, int>();
        for (int i = 1; i <= 1000; i++) arbol.Insertar(i, i);

        Assert.Equal(1000, arbol.Count);
        // Un árbol sin balancear tendría altura 1000; un AVL tiene como máximo ~14.
        Assert.True(arbol.Altura <= 14, "Altura inesperada: " + arbol.Altura);
    }

    // ---------- Eliminación ----------

    [Fact]
    public void Eliminar_Hoja_FuncionaCorrectamente()
    {
        var arbol = CrearConClaves(20, 10, 30);

        Assert.True(arbol.Eliminar(10));

        Assert.Equal(new[] { 20, 30 }, arbol.Claves());
        Assert.Equal(2, arbol.Count);
    }

    [Fact]
    public void Eliminar_NodoConUnHijo_FuncionaCorrectamente()
    {
        var arbol = CrearConClaves(20, 10, 30, 5);

        Assert.True(arbol.Eliminar(10));

        Assert.Equal(new[] { 5, 20, 30 }, arbol.Claves());
    }

    [Fact]
    public void Eliminar_NodoConDosHijos_FuncionaCorrectamente()
    {
        var arbol = CrearConClaves(50, 20, 70, 10, 30, 60, 80);

        Assert.True(arbol.Eliminar(50));

        Assert.Equal(new[] { 10, 20, 30, 60, 70, 80 }, arbol.Claves());
        Assert.False(arbol.Contiene(50));
        Assert.Equal(6, arbol.Count);
    }

    [Fact]
    public void Eliminar_ClaveInexistente_DevuelveFalse()
    {
        var arbol = CrearConClaves(1, 2, 3);

        Assert.False(arbol.Eliminar(99));
        Assert.Equal(3, arbol.Count);
    }

    [Fact]
    public void Eliminar_ArbolVacio_DevuelveFalse()
    {
        var arbol = new ArbolAvl<int, string>();

        Assert.False(arbol.Eliminar(1));
    }

    [Fact]
    public void Eliminar_TodoUnoPorUno_DejaElArbolVacio()
    {
        var arbol = CrearConClaves(5, 3, 8, 1, 4, 7, 9);

        foreach (int clave in new[] { 5, 3, 8, 1, 4, 7, 9 })
        {
            Assert.True(arbol.Eliminar(clave));
        }

        Assert.True(arbol.EstaVacio);
        Assert.Equal(0, arbol.Altura);
    }

    [Fact]
    public void EliminarMuchas_MantieneOrdenYBalanceo()
    {
        var arbol = new ArbolAvl<int, int>();
        for (int i = 1; i <= 200; i++) arbol.Insertar(i, i);

        for (int i = 1; i <= 200; i += 2) Assert.True(arbol.Eliminar(i)); // quita los impares

        Assert.Equal(100, arbol.Count);
        int[] claves = arbol.Claves();
        for (int i = 0; i < claves.Length; i++) Assert.Equal((i + 1) * 2, claves[i]);
        Assert.True(arbol.Altura <= 10, "Altura inesperada: " + arbol.Altura);
    }

    [Fact]
    public void Limpiar_DejaElArbolVacio()
    {
        var arbol = CrearConClaves(1, 2, 3);

        arbol.Limpiar();

        Assert.True(arbol.EstaVacio);
        Assert.False(arbol.Contiene(1));
    }

    // ---------- Entradas inválidas ----------

    [Fact]
    public void ClaveNula_LanzaExcepcion()
    {
        var arbol = new ArbolAvl<string, int>();

        Assert.Throws<ArgumentNullException>(() => arbol.Insertar(null!, 1));
        Assert.Throws<ArgumentNullException>(() => arbol.TryObtener(null!, out _));
        Assert.Throws<ArgumentNullException>(() => arbol.Eliminar(null!));
    }
}