using Moq;
using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;
using Pizzeria.Core.Services;
using Xunit;

public class AuthServiceTests
{
    [Fact]
    public void IniciarSesion_CredencialesCorrectas_DevuelveSesionIniciada()
    {
        var auth = new AuthService();

        var resultado = auth.IniciarSesion("cajero1", "Pizza2026");

        Assert.Equal("Sesion iniciada", resultado);
    }

    [Fact]
    public void IniciarSesion_ContrasenaIncorrecta_DevuelveError()
    {
        var auth = new AuthService();

        var resultado = auth.IniciarSesion("cajero1", "Incorrecta1");

        Assert.Equal("Error: credenciales incorrectas", resultado);
    }

    [Theory]
    [InlineData("", "Pizza2026")]
    [InlineData("cajero1", "")]
    public void IniciarSesion_CamposVacios_DevuelveError(string usuario, string contrasena)
    {
        var auth = new AuthService();

        Assert.Equal("Error: usuario y contrasena son obligatorios", auth.IniciarSesion(usuario, contrasena));
    }

    // Valores límite de la longitud de la contraseña: válido de 8 a 20.
    [Theory]
    [InlineData("1234567", "Error: la contrasena debe tener entre 8 y 20 caracteres")]
    [InlineData("12345678", "Error: credenciales incorrectas")]
    [InlineData("12345678901234567890", "Error: credenciales incorrectas")]
    [InlineData("123456789012345678901", "Error: la contrasena debe tener entre 8 y 20 caracteres")]
    public void IniciarSesion_ValoresLimiteDeContrasena(string contrasena, string esperado)
    {
        var auth = new AuthService();

        Assert.Equal(esperado, auth.IniciarSesion("cajero1", contrasena));
    }

    [Fact]
    public void IniciarSesion_TresIntentosFallidos_BloqueaLaCuenta()
    {
        var auth = new AuthService();

        auth.IniciarSesion("cajero1", "Malamala1");
        auth.IniciarSesion("cajero1", "Malamala2");
        var tercero = auth.IniciarSesion("cajero1", "Malamala3");
        var conClaveCorrecta = auth.IniciarSesion("cajero1", "Pizza2026");

        Assert.Equal("Error: cuenta bloqueada", tercero);
        Assert.Equal("Error: cuenta bloqueada", conClaveCorrecta);
        Assert.True(auth.EstaBloqueado("cajero1"));
    }
}

// Reportes: el repositorio se reemplaza por un stub de Moq que devuelve pedidos fijos.
public class ReporteVentasServiceTests
{
    private static Mock<IPedidoRepositorio> RepoConPedidos(params Pedido[] pedidos)
    {
        var repo = new Mock<IPedidoRepositorio>();
        repo.Setup(r => r.ObtenerTodos()).Returns(pedidos.ToList());
        return repo;
    }

    [Fact]
    public void TotalVendidoDelDia_SumaSoloLosPedidosDeEseDia()
    {
        var hoy = new DateTime(2026, 12, 11, 20, 0, 0);
        var repo = RepoConPedidos(
            new Pedido { Total = 50m, Fecha = hoy, TipoPedido = "local", Cliente = "Ana" },
            new Pedido { Total = 30m, Fecha = hoy.AddHours(-2), TipoPedido = "delivery", Cliente = "Luis" },
            new Pedido { Total = 99m, Fecha = hoy.AddDays(-1), TipoPedido = "local", Cliente = "Ana" });
        var reportes = new ReporteVentasService(repo.Object);

        Assert.Equal(80m, reportes.TotalVendidoDelDia(hoy));
    }

    [Fact]
    public void VentasPorTipo_SeparaLocalYDelivery()
    {
        var repo = RepoConPedidos(
            new Pedido { Total = 40m, TipoPedido = "local" },
            new Pedido { Total = 25m, TipoPedido = "delivery" },
            new Pedido { Total = 35m, TipoPedido = "delivery" });
        var reportes = new ReporteVentasService(repo.Object);

        var resumen = reportes.VentasPorTipo();

        Assert.Equal(40m, resumen["local"]);
        Assert.Equal(60m, resumen["delivery"]);
    }

    [Fact]
    public void TicketPromedio_SinPedidos_DevuelveCero()
    {
        var reportes = new ReporteVentasService(RepoConPedidos().Object);

        Assert.Equal(0m, reportes.TicketPromedio());
    }

    [Fact]
    public void TicketPromedio_YPizzasVendidas_ConPedidos()
    {
        var repo = RepoConPedidos(
            new Pedido { Total = 40m, CantidadPizzas = 1 },
            new Pedido { Total = 50m, CantidadPizzas = 3 });
        var reportes = new ReporteVentasService(repo.Object);

        Assert.Equal(45m, reportes.TicketPromedio());
        Assert.Equal(4, reportes.PizzasVendidas());
    }

    [Fact]
    public void HistorialCliente_FiltraPorClienteSinImportarMayusculas()
    {
        var repo = RepoConPedidos(
            new Pedido { Cliente = "Ana", Fecha = new DateTime(2026, 12, 1) },
            new Pedido { Cliente = "Luis", Fecha = new DateTime(2026, 12, 2) },
            new Pedido { Cliente = "ana", Fecha = new DateTime(2026, 12, 3) });
        var reportes = new ReporteVentasService(repo.Object);

        var historial = reportes.HistorialCliente("ANA");

        Assert.Equal(2, historial.Count);
        Assert.Equal(new DateTime(2026, 12, 3), historial[0].Fecha);   // el más reciente primero
    }
}
