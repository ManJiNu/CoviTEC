using System;
using Backend.Algorithms;
using Xunit;

namespace ConviTEC.Tests;

public class DijkstraTest
{
    // Crea una matriz de adyacencia para realizar las pruebas
    private int[,] crearMatriz()
    {
        return new int[,]
        {
            { 0, 4, 10, 0 },
            { 4, 0,  3, 0 },
            {10, 3,  0, 0 },
            { 0, 0,  0, 0 }
        };
    }

    // Comprueba la distancia entre dos vertices conectados
    [Fact]
    public void DistanciaDirecta()
    {
        Dijkstra dijkstra = new Dijkstra(crearMatriz());

        dijkstra.calcularDijkstra(0);

        Assert.Equal(4, dijkstra.obtenerDistancia(1));
    }

    // Comprueba que Dijkstra seleccione el camino de menor costo
    [Fact]
    public void DistanciaMinima()
    {
        Dijkstra dijkstra = new Dijkstra(crearMatriz());

        dijkstra.calcularDijkstra(0);

        Assert.Equal(7, dijkstra.obtenerDistancia(2));
    }

    // Comprueba que el camino se reconstruya correctamente
    [Fact]
    public void ReconstruccionCamino()
    {
        Dijkstra dijkstra = new Dijkstra(crearMatriz());

        dijkstra.calcularDijkstra(0);

        int[] esperado = { 0, 1, 2 };

        Assert.Equal(esperado, dijkstra.obtenerCamino(2));
    }

    // Comprueba el comportamiento con un vertice aislado
    [Fact]
    public void DestinoInalcanzable()
    {
        Dijkstra dijkstra = new Dijkstra(crearMatriz());

        dijkstra.calcularDijkstra(0);

        Assert.Equal(int.MaxValue, dijkstra.obtenerDistancia(3));
        Assert.Empty(dijkstra.obtenerCamino(3));
    }

    // La distancia de un vertice hacia si mismo debe ser cero
    [Fact]
    public void OrigenIgualDestino()
    {
        Dijkstra dijkstra = new Dijkstra(crearMatriz());

        dijkstra.calcularDijkstra(0);

        Assert.Equal(0, dijkstra.obtenerDistancia(0));
        Assert.Equal(new int[] { 0 }, dijkstra.obtenerCamino(0));
    }

    // Comprueba que se rechacen los origenes invalidos
    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void OrigenInvalido(int origen)
    {
        Dijkstra dijkstra = new Dijkstra(crearMatriz());

        Assert.Throws<ArgumentOutOfRangeException>(
            () => dijkstra.calcularDijkstra(origen));
    }

    // Comprueba que se rechacen los destinos invalidos
    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void DestinoInvalido(int destino)
    {
        Dijkstra dijkstra = new Dijkstra(crearMatriz());

        dijkstra.calcularDijkstra(0);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => dijkstra.obtenerDistancia(destino));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => dijkstra.obtenerCamino(destino));
    }

    // Comprueba que no se puedan consultar resultados
    // antes de ejecutar el algoritmo
    [Fact]
    public void AlgoritmoNoEjecutado()
    {
        Dijkstra dijkstra = new Dijkstra(crearMatriz());

        Assert.Throws<InvalidOperationException>(
            () => dijkstra.obtenerDistancia(0));

        Assert.Throws<InvalidOperationException>(
            () => dijkstra.obtenerCamino(0));
    }

    // Comprueba que los arreglos se reinicien correctamente
    // cuando se ejecuta Dijkstra desde otro origen
    [Fact]
    public void EjecucionesConsecutivas()
    {
        Dijkstra dijkstra = new Dijkstra(crearMatriz());

        dijkstra.calcularDijkstra(0);

        Assert.Equal(7, dijkstra.obtenerDistancia(2));

        dijkstra.calcularDijkstra(2);

        Assert.Equal(0, dijkstra.obtenerDistancia(2));
        Assert.Equal(7, dijkstra.obtenerDistancia(0));

        Assert.Equal(
            new int[] { 2, 1, 0 },
            dijkstra.obtenerCamino(0));
    }
}