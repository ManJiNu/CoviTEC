using ConviTEC.Services.Inventory;
using Xunit;

namespace ConviTEC.Tests;

public class InventarioGlobalTests
{
    [Fact]
    public void SinDatos_LaExistenciaEsCero()
    {
        var global = new InventarioGlobal();

        Assert.Equal(0, global.Existencia("SanJose", "A001"));
    }

    [Fact]
    public void Actualizar_YConsultar_DevuelveLaCantidad()
    {
        var global = new InventarioGlobal();

        global.Actualizar("SanJose", "A001", 25);

        Assert.Equal(25, global.Existencia("SanJose", "A001"));
    }

    [Fact]
    public void Actualizar_EsAbsoluto_ReemplazaYNoSuma()
    {
        var global = new InventarioGlobal();
        global.Actualizar("SanJose", "A001", 25);

        global.Actualizar("SanJose", "A001", 10);

        Assert.Equal(10, global.Existencia("SanJose", "A001"));
    }

    [Fact]
    public void Actualizar_RepetirElMismoMensaje_NoCambiaElResultado()
    {
        var global = new InventarioGlobal();

        global.Actualizar("Limon", "A002", 7);
        global.Actualizar("Limon", "A002", 7);

        Assert.Equal(7, global.Existencia("Limon", "A002"));
    }

    [Fact]
    public void Actualizar_ConCantidadCero_EsValido()
    {
        var global = new InventarioGlobal();
        global.Actualizar("Alajuela", "A001", 5);

        global.Actualizar("Alajuela", "A001", 0);

        Assert.Equal(0, global.Existencia("Alajuela", "A001"));
    }

    [Fact]
    public void LasSedesSonIndependientes()
    {
        var global = new InventarioGlobal();

        global.Actualizar("SanJose", "A001", 10);
        global.Actualizar("Limon", "A001", 3);

        Assert.Equal(10, global.Existencia("SanJose", "A001"));
        Assert.Equal(3, global.Existencia("Limon", "A001"));
        Assert.Equal(0, global.Existencia("Alajuela", "A001"));
    }

    [Fact]
    public void ProductoDesconocido_EnSedeConocida_DevuelveCero()
    {
        var global = new InventarioGlobal();
        global.Actualizar("SanJose", "A001", 10);

        Assert.Equal(0, global.Existencia("SanJose", "ZZZ"));
    }

    [Theory]
    [InlineData(null, "A001")]
    [InlineData("", "A001")]
    [InlineData("SanJose", null)]
    [InlineData("SanJose", "  ")]
    public void Existencia_ConDatosVacios_DevuelveCeroSinExcepcion(string? sede, string? codigo)
    {
        var global = new InventarioGlobal();
        global.Actualizar("SanJose", "A001", 10);

        Assert.Equal(0, global.Existencia(sede!, codigo!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Actualizar_SinSede_LanzaExcepcion(string? sede)
    {
        var global = new InventarioGlobal();

        Assert.Throws<ArgumentException>(() => global.Actualizar(sede!, "A001", 1));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Actualizar_SinCodigo_LanzaExcepcion(string? codigo)
    {
        var global = new InventarioGlobal();

        Assert.Throws<ArgumentException>(() => global.Actualizar("SanJose", codigo!, 1));
    }

    [Fact]
    public void Actualizar_ConCantidadNegativa_LanzaExcepcion()
    {
        var global = new InventarioGlobal();

        Assert.Throws<ArgumentOutOfRangeException>(() => global.Actualizar("SanJose", "A001", -1));
    }

    [Fact]
    public void ActualizacionesConcurrentes_NoSePierdenDatos()
    {
        var global = new InventarioGlobal();

        Parallel.For(0, 200, i => global.Actualizar("SanJose", "P" + i, i));

        for (int i = 0; i < 200; i++)
        {
            Assert.Equal(i, global.Existencia("SanJose", "P" + i));
        }
    }
}