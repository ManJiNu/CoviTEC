using System;
using System.Text.Json.Serialization;
using System.IO;

using System.Text.Json;

public class Ruta
{
    public string origen {get; set;} = "";
    public string destino {get; set;} = "";
    [JsonPropertyName("ruta")]
    public string CodigoRuta {get; set;} = "";
    public int tiempo {get; set;}
    public Ruta()
    {
    }
    public Ruta[] obtenerRuta(string path)
    {
        string ConetenidoRuta = File.ReadAllText(path); //permite leer el arrchivo Json
        return JsonSerializer.Deserialize<Ruta[]>(ConetenidoRuta) //devuelve el contenido en un arreglo
         ?? throw new JsonException("No se pudieron cargar las rutas."); //Maneja los casos en la que son null
    }
    public void imprimirRutas(Ruta[] rutas)
    {
        for (int i = 0; i < rutas.Length; i++)
    {
        Console.WriteLine(rutas[i].origen);
        Console.WriteLine(rutas[i].destino);
        Console.WriteLine(rutas[i].CodigoRuta);
        Console.WriteLine(rutas[i].tiempo);
        Console.WriteLine("----------------");
    }
    }
}