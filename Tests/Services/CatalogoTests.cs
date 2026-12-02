using System.Text.Json;
using ConviTEC.Models;
using ConviTEC.Services.Inventory;
using Xunit;

namespace ConviTEC.Tests;

public class CatalogoTests
{
    private static Producto Crear(string codigo, string categoria = "Bebidas", decimal precio = 1000m) => new()
    {
        Codigo = codigo,
        Nombre = "Producto " + codigo,
        Descripcion = "Descripción de " + codigo,
        Categoria = categoria,
        Precio = precio
    };

    private static string CrearArchivo(string contenido)
    {
        string ruta = Path.GetTempFileName();
        File.WriteAllText(ruta, contenido);
        return ruta;
    }

    // ---------- Búsqueda ----------

    [Fact]
    public void CatalogoNuevo_EstaVacio()
    {
        var catalogo = new Catalogo();

        Assert.Equal(0, catalogo.Count);
        Assert.Empty(catalogo.ObtenerTodos());
        Assert.False(catalogo.TryObtenerPrecio("A001", out _));
    }

    [Fact]
    public void Agregar_YObtenerPrecio_Funciona()
    {
        var catalogo = new Catalogo();
        catalogo.Agregar(Crear("A001", precio: 1500m));

        Assert.True(catalogo.TryObtenerPrecio("A001", out decimal precio));
        Assert.Equal(1500m, precio);
    }

    [Fact]
    public void TryObtener_DevuelveElProductoCompleto()
    {
        var catalogo = new Catalogo();
        catalogo.Agregar(Crear("A001", "Snacks"));

        Assert.True(catalogo.TryObtener("A001", out Producto? producto));
        Assert.Equal("Snacks", producto.Categoria);
        Assert.Equal("Producto A001", producto.Nombre);
    }

    [Fact]
    public void ProductoInexistente_DevuelveFalseYPrecioCero()
    {
        var catalogo = new Catalogo();
        catalogo.Agregar(Crear("A001"));

        Assert.False(catalogo.TryObtener("ZZZ", out _));
        Assert.False(catalogo.TryObtenerPrecio("ZZZ", out decimal precio));
        Assert.Equal(0m, precio);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Busqueda_ConCodigoVacioONulo_DevuelveFalseSinExcepcion(string? codigo)
    {
        var catalogo = new Catalogo();
        catalogo.Agregar(Crear("A001"));

        Assert.False(catalogo.TryObtener(codigo!, out _));
        Assert.False(catalogo.TryObtenerPrecio(codigo!, out _));
    }

    // ---------- Duplicados y validación ----------

    [Fact]
    public void Agregar_CodigoDuplicado_DevuelveFalseYConservaElOriginal()
    {
        var catalogo = new Catalogo();
        Assert.True(catalogo.Agregar(Crear("A001", precio: 500m)));

        Assert.False(catalogo.Agregar(Crear("A001", precio: 999m)));

        Assert.Equal(1, catalogo.Count);
        catalogo.TryObtenerPrecio("A001", out decimal precio);
        Assert.Equal(500m, precio);
    }

    [Fact]
    public void Agregar_Nulo_LanzaExcepcion()
    {
        var catalogo = new Catalogo();

        Assert.Throws<ArgumentNullException>(() => catalogo.Agregar(null!));
    }

    [Fact]
    public void Agregar_SinCodigo_LanzaExcepcion()
    {
        var catalogo = new Catalogo();

        Assert.Throws<ArgumentException>(() => catalogo.Agregar(Crear("  ")));
    }

    [Fact]
    public void Agregar_PrecioNegativo_LanzaExcepcion()
    {
        var catalogo = new Catalogo();

        Assert.Throws<ArgumentException>(() => catalogo.Agregar(Crear("A001", precio: -1m)));
    }

    // ---------- Listados ----------

    [Fact]
    public void ObtenerTodos_DevuelveOrdenadoPorCodigo()
    {
        var catalogo = new Catalogo();
        catalogo.Agregar(Crear("C003"));
        catalogo.Agregar(Crear("A001"));
        catalogo.Agregar(Crear("B002"));

        Producto[] todos = catalogo.ObtenerTodos();

        Assert.Equal(new[] { "A001", "B002", "C003" }, new[] { todos[0].Codigo, todos[1].Codigo, todos[2].Codigo });
    }

    [Fact]
    public void ObtenerPorCategoria_FiltraSinDistinguirMayusculas()
    {
        var catalogo = new Catalogo();
        catalogo.Agregar(Crear("A001", "Bebidas"));
        catalogo.Agregar(Crear("A002", "Snacks"));
        catalogo.Agregar(Crear("A003", "bebidas"));

        Producto[] bebidas = catalogo.ObtenerPorCategoria("BEBIDAS");

        Assert.Equal(2, bebidas.Length);
        Assert.Equal("A001", bebidas[0].Codigo);
        Assert.Equal("A003", bebidas[1].Codigo);
    }

    [Fact]
    public void ObtenerPorCategoria_Inexistente_DevuelveArregloVacio()
    {
        var catalogo = new Catalogo();
        catalogo.Agregar(Crear("A001", "Bebidas"));

        Assert.Empty(catalogo.ObtenerPorCategoria("Limpieza"));
        Assert.Empty(catalogo.ObtenerPorCategoria(""));
    }

    // ---------- Carga desde JSON ----------

    [Fact]
    public void CargarDesdeJson_ArchivoValido_CargaLosProductos()
    {
        string ruta = CrearArchivo(
            "[{\"codigo\":\"A001\",\"nombre\":\"Agua\",\"descripcion\":\"500 ml\",\"categoria\":\"Bebidas\",\"precio\":600}," +
            "{\"codigo\":\"A002\",\"nombre\":\"Papas\",\"descripcion\":\"Bolsa\",\"categoria\":\"Snacks\",\"precio\":1200}]");
        try
        {
            Catalogo catalogo = Catalogo.CargarDesdeJson(ruta);

            Assert.Equal(2, catalogo.Count);
            Assert.True(catalogo.TryObtenerPrecio("A002", out decimal precio));
            Assert.Equal(1200m, precio);
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public void CargarDesdeJson_ArregloVacio_DevuelveCatalogoVacio()
    {
        string ruta = CrearArchivo("[]");
        try
        {
            Assert.Equal(0, Catalogo.CargarDesdeJson(ruta).Count);
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public void CargarDesdeJson_ConCodigoRepetido_ConservaElPrimero()
    {
        string ruta = CrearArchivo(
            "[{\"codigo\":\"A001\",\"nombre\":\"Primero\",\"precio\":100}," +
            "{\"codigo\":\"A001\",\"nombre\":\"Segundo\",\"precio\":200}]");
        try
        {
            Catalogo catalogo = Catalogo.CargarDesdeJson(ruta);

            Assert.Equal(1, catalogo.Count);
            catalogo.TryObtener("A001", out Producto? producto);
            Assert.Equal("Primero", producto!.Nombre);
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public void CargarDesdeJson_ArchivoInexistente_LanzaFileNotFound()
    {
        string ruta = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");

        Assert.Throws<FileNotFoundException>(() => Catalogo.CargarDesdeJson(ruta));
    }

    [Fact]
    public void CargarDesdeJson_JsonMalFormado_LanzaJsonException()
    {
        string ruta = CrearArchivo("{ esto no es json");
        try
        {
            Assert.ThrowsAny<JsonException>(() => Catalogo.CargarDesdeJson(ruta));
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public void CargarDesdeJson_ProductoInvalido_LanzaInvalidData()
    {
        string ruta = CrearArchivo("[{\"codigo\":\"\",\"nombre\":\"Sin código\",\"precio\":100}]");
        try
        {
            Assert.Throws<InvalidDataException>(() => Catalogo.CargarDesdeJson(ruta));
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public void CargarDesdeJson_RutaVacia_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => Catalogo.CargarDesdeJson(""));
    }
}