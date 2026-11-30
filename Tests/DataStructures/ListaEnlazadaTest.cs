using ConviTEC.DataStructures;
using Xunit;

namespace ConviTEC.Tests;

public class ListaEnlazadaTests
{
    [Fact]
    public void ListaNueva_EstaVacia()
    {
        var lista = new ListaEnlazada<int>();

        Assert.True(lista.EstaVacia);
        Assert.Equal(0, lista.Count);
        Assert.Empty(lista.ToArray());
    }

    [Fact]
    public void AgregarAlFinal_MantieneElOrden()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);
        lista.AgregarAlFinal(2);
        lista.AgregarAlFinal(3);

        Assert.Equal(new[] { 1, 2, 3 }, lista.ToArray());
        Assert.Equal(3, lista.Count);
    }

    [Fact]
    public void AgregarAlInicio_PonePrimeroElNuevo()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(2);
        lista.AgregarAlInicio(1);

        Assert.Equal(new[] { 1, 2 }, lista.ToArray());
    }

    [Fact]
    public void TryBuscar_EncuentraElementoExistente()
    {
        var lista = new ListaEnlazada<string>();
        lista.AgregarAlFinal("A001");
        lista.AgregarAlFinal("A002");

        bool encontrado = lista.TryBuscar(x => x == "A002", out string? resultado);

        Assert.True(encontrado);
        Assert.Equal("A002", resultado);
    }

    [Fact]
    public void TryBuscar_ElementoInexistente_DevuelveFalse()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);

        Assert.False(lista.TryBuscar(x => x == 99, out _));
    }

    [Fact]
    public void TryBuscar_ListaVacia_DevuelveFalse()
    {
        var lista = new ListaEnlazada<int>();

        Assert.False(lista.TryBuscar(x => true, out _));
    }

    [Fact]
    public void Eliminar_PrimerElemento_ActualizaLaCabeza()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);
        lista.AgregarAlFinal(2);

        Assert.True(lista.Eliminar(x => x == 1));
        Assert.Equal(new[] { 2 }, lista.ToArray());
    }

    [Fact]
    public void Eliminar_UltimoElemento_PermiteSeguirAgregandoAlFinal()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);
        lista.AgregarAlFinal(2);

        Assert.True(lista.Eliminar(x => x == 2));
        lista.AgregarAlFinal(3);

        Assert.Equal(new[] { 1, 3 }, lista.ToArray());
    }

    [Fact]
    public void Eliminar_ElementoDelMedio_FuncionaCorrectamente()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);
        lista.AgregarAlFinal(2);
        lista.AgregarAlFinal(3);

        Assert.True(lista.Eliminar(x => x == 2));
        Assert.Equal(new[] { 1, 3 }, lista.ToArray());
        Assert.Equal(2, lista.Count);
    }

    [Fact]
    public void Eliminar_ElementoInexistente_DevuelveFalseYNoCambiaNada()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);

        Assert.False(lista.Eliminar(x => x == 99));
        Assert.Equal(1, lista.Count);
    }

    [Fact]
    public void Eliminar_ListaVacia_DevuelveFalse()
    {
        var lista = new ListaEnlazada<int>();

        Assert.False(lista.Eliminar(x => true));
    }

    [Fact]
    public void Duplicados_SeAceptan_YEliminarQuitaSoloElPrimero()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(5);
        lista.AgregarAlFinal(5);
        lista.AgregarAlFinal(5);

        Assert.True(lista.Eliminar(x => x == 5));

        Assert.Equal(2, lista.Count);
        Assert.Equal(new[] { 5, 5 }, lista.ToArray());
    }

    [Fact]
    public void TryQuitarPrimero_FuncionaComoCola()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);
        lista.AgregarAlFinal(2);

        Assert.True(lista.TryQuitarPrimero(out int primero));
        Assert.Equal(1, primero);
        Assert.True(lista.TryQuitarPrimero(out int segundo));
        Assert.Equal(2, segundo);
        Assert.True(lista.EstaVacia);
    }

    [Fact]
    public void TryQuitarPrimero_ListaVacia_DevuelveFalse()
    {
        var lista = new ListaEnlazada<int>();

        Assert.False(lista.TryQuitarPrimero(out _));
    }

    [Fact]
    public void AgregarDespuesDeVaciarConTryQuitarPrimero_Funciona()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);
        lista.TryQuitarPrimero(out _);

        lista.AgregarAlFinal(2);

        Assert.Equal(new[] { 2 }, lista.ToArray());
    }

    [Fact]
    public void ObtenerEn_IndiceValido_DevuelveElElemento()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(10);
        lista.AgregarAlFinal(20);

        Assert.Equal(20, lista.ObtenerEn(1));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void ObtenerEn_IndiceInvalido_LanzaExcepcion(int indice)
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(10);
        lista.AgregarAlFinal(20);

        Assert.Throws<ArgumentOutOfRangeException>(() => lista.ObtenerEn(indice));
    }

    [Fact]
    public void Limpiar_DejaLaListaVacia()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);
        lista.AgregarAlFinal(2);

        lista.Limpiar();

        Assert.True(lista.EstaVacia);
        Assert.Empty(lista.ToArray());
    }

    [Fact]
    public void Foreach_RecorreEnOrden()
    {
        var lista = new ListaEnlazada<int>();
        lista.AgregarAlFinal(1);
        lista.AgregarAlFinal(2);
        lista.AgregarAlFinal(3);

        int suma = 0;
        int ultimo = 0;
        foreach (int x in lista)
        {
            suma += x;
            ultimo = x;
        }

        Assert.Equal(6, suma);
        Assert.Equal(3, ultimo);
    }

    [Fact]
    public void Predicado_Nulo_LanzaExcepcion()
    {
        var lista = new ListaEnlazada<int>();

        Assert.Throws<ArgumentNullException>(() => lista.Eliminar(null!));
        Assert.Throws<ArgumentNullException>(() => lista.TryBuscar(null!, out _));
    }
}