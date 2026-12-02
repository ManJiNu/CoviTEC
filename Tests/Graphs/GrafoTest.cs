using System;
using Xunit;

namespace ConviTEC.Tests;

public class GrafoTest
{
    // Crea las rutas necesarias para las pruebas
    private Ruta[] crearRutas()
    {
        return new Ruta[]
        {
            new Ruta
            {
                origen = "A",
                destino = "B",
                CodigoRuta = "R01",
                tiempo = 10
            },
            new Ruta
            {
                origen = "B",
                destino = "C",
                CodigoRuta = "R02",
                tiempo = 20
            },
            new Ruta
            {
                origen = "C",
                destino = "D",
                CodigoRuta = "R03",
                tiempo = 30
            }
        };
    }

    // Construye el grafo para realizar las pruebas
    private Grafo crearGrafo()
    {
        Ruta[] rutas = crearRutas();

        Grafo grafo = new Grafo();

        grafo.obtenerCiudades(rutas);
        grafo.crearMatriz(rutas);

        return grafo;
    }

    // Comprueba que las ciudades no se repitan
    [Fact]
    public void CiudadesSinDuplicados()
    {
        Grafo grafo = crearGrafo();

        string[] esperado = { "A", "B", "C", "D" };

        Assert.Equal(esperado, grafo.obtenerVertices());
    }

    // Comprueba que se encuentre una ciudad existente
    [Fact]
    public void CiudadExistente()
    {
        Grafo grafo = crearGrafo();

        Assert.True(grafo.existeCiudad("B"));
        Assert.Equal(1, grafo.buscarIndice("B"));
    }

    // Comprueba que se detecte una ciudad inexistente
    [Fact]
    public void CiudadInexistente()
    {
        Grafo grafo = crearGrafo();

        Assert.False(grafo.existeCiudad("X"));
        Assert.Equal(-1, grafo.buscarIndice("X"));
    }

    // Comprueba las dimensiones de la matriz
    [Fact]
    public void DimensionesMatriz()
    {
        Grafo grafo = crearGrafo();

        int[,] matriz = grafo.obtenerMatriz();

        Assert.Equal(4, matriz.GetLength(0));
        Assert.Equal(4, matriz.GetLength(1));
    }

    // Comprueba que los pesos sean correctos
    [Fact]
    public void PesosCorrectos()
    {
        Grafo grafo = crearGrafo();

        int[,] matriz = grafo.obtenerMatriz();

        Assert.Equal(10, matriz[0, 1]);
        Assert.Equal(20, matriz[1, 2]);
        Assert.Equal(30, matriz[2, 3]);
    }

    // Comprueba que el grafo sea no dirigido
    [Fact]
    public void MatrizSimetrica()
    {
        Grafo grafo = crearGrafo();

        int[,] matriz = grafo.obtenerMatriz();

        for (int i = 0; i < matriz.GetLength(0); i++)
        {
            for (int j = 0; j < matriz.GetLength(1); j++)
            {
                Assert.Equal(matriz[i, j], matriz[j, i]);
            }
        }
    }

    // Comprueba que las ciudades sin conexion directa
    // tengan un cero en la matriz
    [Fact]
    public void SinConexionDirecta()
    {
        Grafo grafo = crearGrafo();

        int[,] matriz = grafo.obtenerMatriz();

        Assert.Equal(0, matriz[0, 2]);
        Assert.Equal(0, matriz[0, 3]);
        Assert.Equal(0, matriz[1, 3]);
    }

    // Comprueba que se rechace una ruta con una
    // ciudad que no existe en el grafo
    [Fact]
    public void RutaInvalida()
    {
        Grafo grafo = crearGrafo();

        Ruta[] rutasInvalidas =
        {
            new Ruta
            {
                origen = "A",
                destino = "X",
                CodigoRuta = "R04",
                tiempo = 40
            }
        };

        Assert.Throws<ArgumentException>(
            () => grafo.crearMatriz(rutasInvalidas));
    }

    // Comprueba que se rechacen tiempos negativos o cero
    [Theory]
    [InlineData(-10)]
    [InlineData(0)]
    public void TiempoInvalido(int tiempo)
    {
        Grafo grafo = crearGrafo();

        Ruta[] rutasInvalidas =
        {
            new Ruta
            {
                origen = "A",
                destino = "B",
                CodigoRuta = "R05",
                tiempo = tiempo
            }
        };

        Assert.Throws<ArgumentException>(
            () => grafo.crearMatriz(rutasInvalidas));
    }

    // Comprueba el comportamiento de un grafo vacio
    [Fact]
    public void GrafoVacio()
    {
        Grafo grafo = new Grafo();

        Ruta[] rutas = new Ruta[0];

        grafo.obtenerCiudades(rutas);
        grafo.crearMatriz(rutas);

        Assert.Empty(grafo.obtenerVertices());

        Assert.Equal(0, grafo.obtenerMatriz().GetLength(0));
        Assert.Equal(0, grafo.obtenerMatriz().GetLength(1));
    }
    // Comprueba que una ruta invalida no modifique
    // la matriz de adyacencia original
    [Fact]
    public void ConservarMatrizAnteError()
    {
        Grafo grafo = crearGrafo();

        Ruta[] rutasInvalidas =
        {
            new Ruta
            {
                origen = "A",
                destino = "B",
                CodigoRuta = "R04",
                tiempo = 50
            },
            new Ruta
            {
                origen = "A",
                destino = "X",
                CodigoRuta = "R05",
                tiempo = 40
            }
        };

        Assert.Throws<ArgumentException>(
            () => grafo.crearMatriz(rutasInvalidas));

        int[,] matriz = grafo.obtenerMatriz();

        Assert.Equal(10, matriz[0, 1]);
        Assert.Equal(20, matriz[1, 2]);
        Assert.Equal(30, matriz[2, 3]);
    }
}