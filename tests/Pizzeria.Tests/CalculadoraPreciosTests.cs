using Pizzeria.Core.Services;
using Xunit;

// Unidad 5: pruebas escritas con TDD (red-green-refactor), una por regla.
public class CalculadoraPreciosTests
{
    private readonly CalculadoraPrecios _calculadora = new CalculadoraPrecios();

    // Regla 1: precio por tamaño
    [Theory]
    [InlineData("personal", 18)]
    [InlineData("mediana", 32)]
    [InlineData("familiar", 45)]
    public void PrecioUnitario_SegunTamano(string tamano, decimal esperado)
    {
        Assert.Equal(esperado, _calculadora.PrecioUnitario(tamano));
    }

    [Fact]
    public void PrecioUnitario_TamanoDesconocido_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => _calculadora.PrecioUnitario("gigante"));
    }

    // Regla 2: descuento desde 5 pizzas (valores límite 4 y 5)
    [Fact]
    public void CalcularSubtotal_CuatroPizzas_SinDescuento()
    {
        Assert.Equal(72m, _calculadora.CalcularSubtotal("personal", 4));   // 4 x 18
    }

    [Fact]
    public void CalcularSubtotal_CincoPizzas_ConDiezPorCientoDeDescuento()
    {
        Assert.Equal(81m, _calculadora.CalcularSubtotal("personal", 5));   // 90 - 9
    }

    // Regla 4: cantidad cero
    [Fact]
    public void CalcularSubtotal_CantidadCero_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => _calculadora.CalcularSubtotal("mediana", 0));
    }

    // Regla 3: costo de envío
    [Theory]
    [InlineData("local", 0, 0)]
    [InlineData("delivery", 3, 5)]     // límite del primer tramo
    [InlineData("delivery", 3.1, 8)]   // apenas pasa el primer tramo
    [InlineData("delivery", 8, 8)]     // límite de la zona de reparto
    public void CalcularCostoEnvio_SegunDistancia(string tipo, double distancia, decimal esperado)
    {
        Assert.Equal(esperado, _calculadora.CalcularCostoEnvio(tipo, (decimal)distancia));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8.5)]
    public void CalcularCostoEnvio_FueraDeZona_LanzaExcepcion(double distancia)
    {
        Assert.Throws<ArgumentException>(() => _calculadora.CalcularCostoEnvio("delivery", (decimal)distancia));
    }
}
