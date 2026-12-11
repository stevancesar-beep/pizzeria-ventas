using Pizzeria.Core.Data;
using Pizzeria.Core.Services;
using Xunit;

// Unidad 1 y 2: casos diseñados con partición de equivalencia, valores límite y tabla de decisión,
// automatizados con xUnit siguiendo Arrange-Act-Assert.
public class PedidoServiceTests
{
    [Fact]
    public void ValidarPedido_ConDatosValidos_DevuelveRegistrado()
    {
        // Arrange
        var servicio = new PedidoService();

        // Act
        var resultado = servicio.ValidarPedido(2, true, "delivery", 2.5m, "yape");

        // Assert
        Assert.Equal("Pedido registrado", resultado);
    }

    [Fact]
    public void ValidarPedido_CantidadInvalida_DevuelveError()
    {
        var servicio = new PedidoService();

        var resultado = servicio.ValidarPedido(0, true, "local", 0, "efectivo");

        Assert.Equal("Error: cantidad de pizzas invalida", resultado);
    }

    [Fact]
    public void ValidarPedido_UsuarioNoLogueado_DevuelveError()
    {
        var servicio = new PedidoService();

        var resultado = servicio.ValidarPedido(2, false, "local", 0, "efectivo");

        Assert.Equal("Error: sesion no iniciada", resultado);
    }

    [Fact]
    public void ValidarPedido_TipoPedidoInvalido_DevuelveError()
    {
        var servicio = new PedidoService();

        var resultado = servicio.ValidarPedido(2, true, "para llevar", 0, "efectivo");

        Assert.Equal("Error: tipo de pedido invalido", resultado);
    }

    [Fact]
    public void ValidarPedido_MedioDePagoInvalido_DevuelveError()
    {
        var servicio = new PedidoService();

        var resultado = servicio.ValidarPedido(2, true, "local", 0, "bitcoin");

        Assert.Equal("Error: medio de pago invalido", resultado);
    }

    [Fact]
    public void ValidarPedido_LocalIgnoraLaDistancia_DevuelveRegistrado()
    {
        var servicio = new PedidoService();

        var resultado = servicio.ValidarPedido(1, true, "local", 0, "tarjeta");

        Assert.Equal("Pedido registrado", resultado);
    }

    // Valores límite de la cantidad de pizzas: válido de 1 a 10.
    [Theory]
    [InlineData(0, "Error: cantidad de pizzas invalida")]   // un paso antes del límite inferior
    [InlineData(1, "Pedido registrado")]                    // límite inferior
    [InlineData(10, "Pedido registrado")]                   // límite superior
    [InlineData(11, "Error: cantidad de pizzas invalida")]  // un paso después del límite superior
    public void ValidarPedido_ValoresLimiteDeCantidad(int cantidad, string esperado)
    {
        var servicio = new PedidoService();

        var resultado = servicio.ValidarPedido(cantidad, true, "local", 0, "efectivo");

        Assert.Equal(esperado, resultado);
    }

    // Valores límite de la distancia de delivery: válido de más de 0 hasta 8 km.
    [Theory]
    [InlineData(0, "Error: direccion fuera de la zona de reparto")]
    [InlineData(0.1, "Pedido registrado")]
    [InlineData(8, "Pedido registrado")]
    [InlineData(8.1, "Error: direccion fuera de la zona de reparto")]
    public void ValidarPedido_ValoresLimiteDeDistancia(double distancia, string esperado)
    {
        var servicio = new PedidoService();

        var resultado = servicio.ValidarPedido(2, true, "delivery", (decimal)distancia, "efectivo");

        Assert.Equal(esperado, resultado);
    }

    // Tabla de decisión: sesión iniciada × tipo de pedido × dentro de zona × medio de pago.
    [Theory]
    [InlineData(true, "local", 0, "efectivo", "Pedido registrado")]                                 // R1
    [InlineData(true, "delivery", 5, "tarjeta", "Pedido registrado")]                               // R2
    [InlineData(false, "delivery", 5, "tarjeta", "Error: sesion no iniciada")]                      // R3
    [InlineData(true, "delivery", 12, "tarjeta", "Error: direccion fuera de la zona de reparto")]   // R4
    [InlineData(true, "delivery", 5, "cheque", "Error: medio de pago invalido")]                    // R5
    [InlineData(true, "recojo", 0, "efectivo", "Error: tipo de pedido invalido")]                   // R6
    public void ValidarPedido_TablaDeDecision(bool logueado, string tipo, double distancia, string medio, string esperado)
    {
        var servicio = new PedidoService();

        var resultado = servicio.ValidarPedido(3, logueado, tipo, (decimal)distancia, medio);

        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void RegistrarPedido_Delivery_CalculaTotalYGuarda()
    {
        // Arrange
        var repo = new PedidoRepositorioEnMemoria();   // fake
        var servicio = new PedidoService(repo);

        // Act
        var (mensaje, pedido) = servicio.RegistrarPedido("Ana", 2, "mediana", true, "delivery", 4, "yape");

        // Assert
        Assert.Equal("Pedido registrado", mensaje);
        Assert.NotNull(pedido);
        Assert.Equal(64m, pedido!.Subtotal);   // 2 x 32
        Assert.Equal(8m, pedido.CostoEnvio);   // más de 3 km
        Assert.Equal(72m, pedido.Total);
        Assert.Single(repo.ObtenerTodos());
    }

    [Fact]
    public void RegistrarPedido_DatosInvalidos_NoGuarda()
    {
        var repo = new PedidoRepositorioEnMemoria();
        var servicio = new PedidoService(repo);

        var (mensaje, pedido) = servicio.RegistrarPedido("Ana", 0, "mediana", true, "local", 0, "efectivo");

        Assert.Equal("Error: cantidad de pizzas invalida", mensaje);
        Assert.Null(pedido);
        Assert.Empty(repo.ObtenerTodos());
    }

    [Fact]
    public void RegistrarPedido_TamanoInvalido_DevuelveError()
    {
        var servicio = new PedidoService(new PedidoRepositorioEnMemoria());

        var (mensaje, pedido) = servicio.RegistrarPedido("Luis", 1, "gigante", true, "local", 0, "efectivo");

        Assert.Equal("Error: tamano de pizza invalido", mensaje);
        Assert.Null(pedido);
    }
}
