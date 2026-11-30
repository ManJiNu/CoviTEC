using System;

namespace Backend.Algorithms;


public class Dijkstra
{
    private int[,] matrizAdyacencia;
    private int[] distancias;
    private bool[] visitados;
    private int[] anteriores;
    private int cantidadVertices;
    private bool calculado = false;

    // Constructor de la clase Dijkstra
    public Dijkstra(int[,] matrizAdyacencia)
    {
        this.matrizAdyacencia = matrizAdyacencia;

        // Obtiene la cantidad de vertices de la matriz
        cantidadVertices = matrizAdyacencia.GetLength(0);

        // Se crean los arreglos necesarios para el algoritmo
        distancias = new int[cantidadVertices];
        visitados = new bool[cantidadVertices];
        anteriores = new int[cantidadVertices];
    }

    // Inicializa los arreglos antes de ejecutar el algoritmo
    private void inicializar(int origen)
    {
        for (int i = 0; i < cantidadVertices; i++)
        {
            // Inicialmente no conocemos la distancia a los vertices
            distancias[i] = int.MaxValue;

            // Ningun vertice ha sido visitado
            visitados[i] = false;

            // Ningun vertice tiene un predecesor
            anteriores[i] = -1;
        }

        // La distancia del origen hacia si mismo es cero
        distancias[origen] = 0;
    }

    // Busca el vertice no visitado con la menor distancia
    private int buscarMenorDistancia()
    {
        int menorDistancia = int.MaxValue;
        int indiceMenor = -1;

        for (int i = 0; i < cantidadVertices; i++)
        {
            // Comprueba si el vertice no ha sido visitado
            // y si su distancia es menor que la encontrada
            if (!visitados[i] && distancias[i] < menorDistancia)
            {
                menorDistancia = distancias[i];
                indiceMenor = i;
            }
        }

        return indiceMenor;
    }

    // Actualiza las distancias de los vecinos del vertice actual
    private void actualizarVecinos(int actual)
    {
        for (int vecino = 0; vecino < cantidadVertices; vecino++)
        {
            // Obtiene el peso de la conexion entre ambos vertices
            int peso = matrizAdyacencia[actual, vecino];

            // Comprueba que exista una conexion,
            // que el vecino no haya sido visitado
            // y que la distancia no sea infinita
            if (peso > 0 &&
                !visitados[vecino] &&
                distancias[actual] != int.MaxValue)
            {
                // Calcula la distancia pasando por el vertice actual
                long nuevaDistancia = (long)distancias[actual] + peso;

                // Si encontramos un camino mas corto,
                // actualizamos la distancia y el vertice anterior
                if (nuevaDistancia < distancias[vecino])
                {
                    distancias[vecino] = (int)nuevaDistancia;
                    anteriores[vecino] = actual;
                }
            }
        }
    }

    // Metodo principal del algoritmo de Dijkstra
    public void calcularDijkstra(int origen)
    {
        // Comprueba que el origen sea valido
        if (origen < 0 || origen >= cantidadVertices)
        {
            throw new ArgumentOutOfRangeException(nameof(origen));
        }


        // Prepara los arreglos
        inicializar(origen);

        for (int i = 0; i < cantidadVertices; i++)
        {
            // Selecciona el vertice con la menor distancia
            int actual = buscarMenorDistancia();

            // Si no existen mas vertices alcanzables,
            // termina el algoritmo
            if (actual == -1)
            {
                break;
            }

            // Marca el vertice como visitado
            visitados[actual] = true;

            // Actualiza las distancias de sus vecinos
            actualizarVecinos(actual);
        }
        calculado = true;
    }

    // Devuelve la distancia minima hacia un destino
    // Se debe ejecutar calcularDijkstra primero
    public int obtenerDistancia(int destino)
    {
        // Comprueba que el destino sea valido
        if (destino < 0 || destino >= cantidadVertices)
        {
            throw new ArgumentOutOfRangeException(nameof(destino));
        }
        // Comprueba que Dijkstra haya sido ejecutado
        if (!calculado)
        {
            throw new InvalidOperationException(
                "Primero debe ejecutar calcularDijkstra.");
        }

        return distancias[destino];
    }

    // Reconstruye el camino mas corto hacia un destino
    // Se debe ejecutar calcularDijkstra primero
    public int[] obtenerCamino(int destino)
    {

        // Comprueba que el destino sea valido
        if (destino < 0 || destino >= cantidadVertices)
        {
            throw new ArgumentOutOfRangeException(nameof(destino));
        }
        // Comprueba que Dijkstra haya sido ejecutado
        if (!calculado)
        {
            throw new InvalidOperationException(
                "Primero debe ejecutar calcularDijkstra.");
        }

        // Si el destino no es alcanzable,
        // devuelve un arreglo vacio
        if (distancias[destino] == int.MaxValue)
        {
            return new int[0];
        }
        
        int cantidad = 0;
        int actual = destino;

        // Cuenta cuantos vertices contiene el camino
        while (actual != -1)
        {
            cantidad++;
            actual = anteriores[actual];
        }

        // Crea un arreglo con el tamaño exacto del camino
        int[] camino = new int[cantidad];

        actual = destino;

        // Guarda los vertices en orden inverso,
        // para obtener el camino desde el origen al destino
        for (int i = cantidad - 1; i >= 0; i--)
        {
            camino[i] = actual;
            actual = anteriores[actual];
        }

        return camino;
    }

    // Imprime las distancias minimas hacia todas las ciudades
    public void imprimirDistancias(string[] vertices)
    {
        for (int i = 0; i < cantidadVertices; i++)
        {
            if (distancias[i] == int.MaxValue)
            {
                Console.WriteLine(vertices[i] + ": Sin conexion");
            }
            else
            {
                Console.WriteLine(vertices[i] + ": " +
                                  distancias[i] + " minutos");
            }
        }
    }
}