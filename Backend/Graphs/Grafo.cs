
public class Grafo
{
    public string[] vertices;
    public int[,] matrizAdyacencia;

    public Grafo()
    {
        vertices = new string[0];
        matrizAdyacencia = new int[0, 0];
    }

    //Esta Funcion obtiene los vertices del grafo(Ciudades)
    public string[] obtenerCiudades(Ruta[] ruta)
    {
        vertices = new string[ruta.Length * 2];
        int contador = 0;

        for(int i = 0; i < ruta.Length; i++)
        {
            if(!existeCiudad(ruta[i].origen))
            {
                vertices[contador] = ruta[i].origen;
                contador++;
            }

            if(!existeCiudad(ruta[i].destino))
            {
                vertices[contador] = ruta[i].destino;
                contador++;
            }
        }

        //Se crea un arreglo temporal para almacenar las ciudades sin dejar espacios vacios
        string[] temporal = new string[contador];

        for(int i = 0; i < contador; i++)
        {
            temporal[i] = vertices[i];
        }

        vertices = temporal;

        return vertices;
    }

    //Esta funcion es para comprobar si la ciudad está en el arreglo de los vertices y asi evitar repetirse

    public bool existeCiudad(string ciudad)
    {
        for(int i = 0; i < vertices.Length; i++)
        {
            if(vertices[i] == ciudad)
            {
                return true;
            }
        }
        return false;
    }
    public int buscarIndice(string ciudad)
    {
        for(int i = 0; i < vertices.Length; i++)
        {
            if(vertices[i] == ciudad)
            {
                return i;
            }
        }
        return -1;
    }

    public void crearMatriz(Ruta[] rutas)
    {
    // Se crea una matriz temporal para evitar guardar
    // una matriz incompleta si ocurre un error
    int[,] temporal = new int[vertices.Length, vertices.Length];

    for (int i = 0; i < rutas.Length; i++)
    {
        int origen = buscarIndice(rutas[i].origen);
        int destino = buscarIndice(rutas[i].destino);
        int tiempo = rutas[i].tiempo;

        // Comprueba que ambas ciudades existan
        if (origen == -1 || destino == -1)
        {
            throw new ArgumentException(
                "Ciudad inexistente en la ruta: " + rutas[i].CodigoRuta);
        }

        // Comprueba que el tiempo de la ruta sea valido
        if (tiempo <= 0)
        {
            throw new ArgumentException(
                "Tiempo invalido en la ruta: " + rutas[i].CodigoRuta);
        }

        // El grafo es no dirigido, por eso se guarda
        // el tiempo en ambas direcciones
        temporal[origen, destino] = tiempo;
        temporal[destino, origen] = tiempo;
    }

    // Guarda la matriz una vez que todas las rutas son validas
    matrizAdyacencia = temporal;
    }

    //Esta funcion permite imprimir la matriz de adyacencia
    public void imprimirMatriz()
    {
        Console.Write("     ");

        for(int i = 0; i < vertices.Length; i++)
        {
            Console.Write($"{i,5}");
        }

        Console.WriteLine();

        for(int i = 0; i < vertices.Length; i++)
        {
            Console.Write($"{i,5}");

            for(int j = 0; j < vertices.Length; j++)
            {
                Console.Write($"{matrizAdyacencia[i,j],5}");
            }

            Console.WriteLine();
        }
    }
    // Devuelve la matriz de adyacencia del grafo
    public int[,] obtenerMatriz()
    {
        return matrizAdyacencia;
    }

    // Devuelve el arreglo de ciudades del grafo
    public string[] obtenerVertices()
    {
        return vertices;
    }
}

//Matriz de Adyacencia Inicial
/*

         0    1    2    3    4    5    6    7    8    9   10   11   12
    0 |  0   65    0    0    0    0    0    0    0    0    0    0    0
    1 | 65    0    0    0    0    0    0    0    0    0    0    0    0
    2 |  0   80    0   45   80    0    0    0    0    0    0    0    0
    3 |  0    0   45    0   55    0    0    0    0    0    0    0    0
    4 |  0    0   80   55    0   35   20    0    0    0    0    0    0
    5 |  0    0    0    0   35    0   20   45    0    0   70    0    0
    6 |  0    0    0    0   20   20    0    0    0    0    0    0    0
    7 |  0    0    0    0    0   45    0    0   15    0    0    0    0
    8 |  0    0    0    0    0    0    0   15    0   45    0    0    0
    9 |  0    0    0    0    0    0    0    0   45    0   80    0   75
   10 |  0    0    0    0    0   70    0    0    0   80    0   55    0
   11 |  0    0    0    0    0    0    0    0    0    0   55    0   65
   12 |  0    0    0    0    0    0    0    0    0   75    0   65    0
    
    0  = Liberia
    1  = Cañas
    2  = Puntarenas
    3  = Orotina
    4  = Alajuela
    5  = San José
    6  = Heredia
    7  = Cartago
    8  = Paraíso
    9  = Turrialba
    10 = Guápiles
    11 = Siquirres
    12 = Limón
*/

