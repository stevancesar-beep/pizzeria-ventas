using Moq;
using Pizzeria.Core.Data;
using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;
using Pizzeria.Core.Services;
using Xunit;

// Flujo completo del módulo central: datos de entrega, recargo del sabor y cobro con la pasarela (mock).
public class RegistroCompletoTests
{
    private static SolicitudPedido SolicitudDelivery(string medio = "tarjeta") => new()
    {
        Cliente = "Ana Torres",
        Telefono = "987654321",
        Direccion = "Av. Ejército 123",
        Sabor = "Pepperoni",
        RecargoSabor = 3m,
        CantidadPizzas = 2,
        Tamano = "familiar",
        UsuarioLogueado = true,
        TipoPedido = "delivery",
        DistanciaKm = 4.5m,
        MedioDePago = medio
    };

    [Fact]
    public void Cotizar_SumaRecargoDelSaborYEnvio_SinGuardar()
    {
        var repo = new PedidoRepositorioEnMemoria();
        var servicio = new PedidoService(repo);

        var (mensaje, pedido) = servicio.Cotizar(SolicitudDelivery());

        Assert.Equal("Pedido registrado", mensaje);
        Assert.Equal(96m, pedido!.Subtotal);   // (45 + 3) x 2
        Assert.Equal(8m, pedido.CostoEnvio);
        Assert.Equal(104m, pedido.Total);
        Assert.Empty(repo.ObtenerTodos());     // cotizar no guarda
    }

    [Fact]
    public void RegistrarPedido_PagoAprobado_CobraElTotalYGuarda()
    {
        var repo = new PedidoRepositorioEnMemoria();
        var pasarela = new Mock<IPasarelaPago>();
        pasarela.Setup(p => p.ProcesarPago(It.IsAny<string>(), It.IsAny<decimal>())).Returns(true);
        var servicio = new PedidoService(repo, pasarela.Object);

        var (mensaje, pedido) = servicio.RegistrarPedido(SolicitudDelivery());

        Assert.Equal("Pedido registrado", mensaje);
        Assert.Equal(EstadoPedido.Recibido, pedido!.Estado);
        Assert.Single(repo.ObtenerTodos());
        pasarela.Verify(p => p.ProcesarPago("tarjeta", 104m), Times.Once);
    }

    [Fact]
    public void RegistrarPedido_PagoRechazado_NoGuardaElPedido()
    {
        var repo = new PedidoRepositorioEnMemoria();
        var pasarela = new Mock<IPasarelaPago>();
        pasarela.Setup(p => p.ProcesarPago(It.IsAny<string>(), It.IsAny<decimal>())).Returns(false);
        var servicio = new PedidoService(repo, pasarela.Object);

        var (mensaje, pedido) = servicio.RegistrarPedido(SolicitudDelivery("yape"));

        Assert.Equal("Error: el pago no pudo procesarse", mensaje);
        Assert.Null(pedido);
        Assert.Empty(repo.ObtenerTodos());
    }

    [Fact]
    public void RegistrarPedido_EnEfectivo_NoLlamaALaPasarela()
    {
        var pasarela = new Mock<IPasarelaPago>();
        var servicio = new PedidoService(new PedidoRepositorioEnMemoria(), pasarela.Object);

        var (mensaje, _) = servicio.RegistrarPedido(SolicitudDelivery("efectivo"));

        Assert.Equal("Pedido registrado", mensaje);
        pasarela.Verify(p => p.ProcesarPago(It.IsAny<string>(), It.IsAny<decimal>()), Times.Never);
    }

    [Theory]
    [InlineData("", "987654321", "Error: direccion de entrega obligatoria")]
    [InlineData("Av", "987654321", "Error: direccion de entrega obligatoria")]
    [InlineData("Av. Ejército 123", "12345", "Error: telefono invalido")]
    [InlineData("Av. Ejército 123", "987654321", "OK")]
    public void ValidarDatosDeEntrega_Delivery(string direccion, string telefono, string esperado)
    {
        Assert.Equal(esperado, new PedidoService().ValidarDatosDeEntrega("delivery", direccion, telefono));
    }

    [Fact]
    public void ValidarDatosDeEntrega_Local_NoExigeNada()
    {
        Assert.Equal("OK", new PedidoService().ValidarDatosDeEntrega("local", "", ""));
    }

    [Fact]
    public void RegistrarPedido_DeliverySinTelefono_DevuelveError()
    {
        var solicitud = SolicitudDelivery("efectivo");
        solicitud.Telefono = "";

        var (mensaje, pedido) = new PedidoService(new PedidoRepositorioEnMemoria()).RegistrarPedido(solicitud);

        Assert.Equal("Error: telefono invalido", mensaje);
        Assert.Null(pedido);
    }

    [Fact]
    public void Cotizar_TamanoInvalido_DevuelveError()
    {
        var solicitud = SolicitudDelivery();
        solicitud.Tamano = "gigante";

        Assert.Equal("Error: tamano de pizza invalido", new PedidoService().Cotizar(solicitud).Mensaje);
    }

    [Fact]
    public void Cotizar_PedidoLocal_NoGuardaDireccionNiDistancia()
    {
        var solicitud = SolicitudDelivery("efectivo");
        solicitud.TipoPedido = "local";

        var (_, pedido) = new PedidoService().Cotizar(solicitud);

        Assert.Equal("", pedido!.Direccion);
        Assert.Equal(0m, pedido.DistanciaKm);
        Assert.Equal(0m, pedido.CostoEnvio);
    }
}

public class CalculadoraRecargoTests
{
    [Fact]
    public void CalcularSubtotal_ConRecargoYDescuento()
    {
        // (32 + 6) x 5 = 190, menos 10 % = 171
        Assert.Equal(171m, new CalculadoraPrecios().CalcularSubtotal("mediana", 5, 6m));
    }

    [Fact]
    public void CalcularSubtotal_RecargoNegativo_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => new CalculadoraPrecios().CalcularSubtotal("mediana", 1, -1m));
    }
}

public class AuthSesionTests
{
    [Fact]
    public void Login_Correcto_DevuelveTokenYRol()
    {
        var auth = new AuthService();

        var (mensaje, token, rol) = auth.Login("admin", "Admin12345");

        Assert.Equal("Sesion iniciada", mensaje);
        Assert.False(string.IsNullOrEmpty(token));
        Assert.Equal("admin", rol);
        Assert.Equal("admin", auth.ObtenerSesion(token)!.Usuario);
    }

    [Fact]
    public void Login_Incorrecto_NoEntregaToken()
    {
        var (mensaje, token, _) = new AuthService().Login("cajero1", "Equivocada1");

        Assert.Equal("Error: credenciales incorrectas", mensaje);
        Assert.Null(token);
    }

    [Fact]
    public void ObtenerSesion_TokenDesconocidoOVacio_DevuelveNull()
    {
        var auth = new AuthService();

        Assert.Null(auth.ObtenerSesion("token-inventado"));
        Assert.Null(auth.ObtenerSesion(""));
        Assert.Null(auth.ObtenerSesion(null));
    }

    [Fact]
    public void ObtenerSesion_DespuesDeOchoHoras_LaSesionVence()
    {
        var ahora = new DateTime(2026, 12, 11, 8, 0, 0);
        var auth = new AuthService(() => ahora);
        var (_, token, _) = auth.Login("cajero1", "Pizza2026");

        ahora = ahora.AddHours(7).AddMinutes(59);
        Assert.NotNull(auth.ObtenerSesion(token));

        ahora = ahora.AddMinutes(1);   // justo 8 horas
        Assert.Null(auth.ObtenerSesion(token));
    }

    [Fact]
    public void CerrarSesion_InvalidaElToken()
    {
        var auth = new AuthService();
        var (_, token, _) = auth.Login("cajero1", "Pizza2026");

        Assert.True(auth.CerrarSesion(token!));
        Assert.Null(auth.ObtenerSesion(token));
        Assert.False(auth.CerrarSesion(token!));
    }

    [Fact]
    public void Desbloquear_PermiteVolverAIngresar()
    {
        var auth = new AuthService();
        for (var i = 0; i < AuthService.MaxIntentos; i++)
            auth.IniciarSesion("cajero1", "Equivocada1");

        Assert.Equal("Cuenta desbloqueada", auth.Desbloquear("cajero1"));
        Assert.Equal("Sesion iniciada", auth.IniciarSesion("cajero1", "Pizza2026"));
        Assert.Equal("Error: usuario no existe", auth.Desbloquear("nadie"));
    }

    [Fact]
    public void ConstructorConUsuariosPropios_LosUsaComoCajeros()
    {
        var auth = new AuthService(new Dictionary<string, string> { { "maria", "Clave12345" } });

        var (mensaje, _, rol) = auth.Login("maria", "Clave12345");

        Assert.Equal("Sesion iniciada", mensaje);
        Assert.Equal("cajero", rol);
        Assert.Equal("Error: credenciales incorrectas", auth.IniciarSesion("noexiste", "Clave12345"));
    }
}

public class ReporteCanceladosTests
{
    private static ReporteVentasService Con(params Pedido[] pedidos)
    {
        var repo = new Mock<IPedidoRepositorio>();
        repo.Setup(r => r.ObtenerTodos()).Returns(pedidos.ToList());
        return new ReporteVentasService(repo.Object);
    }

    [Fact]
    public void Reportes_NoCuentanLosPedidosCancelados()
    {
        var hoy = DateTime.Now;
        var reportes = Con(
            new Pedido { Total = 50m, Fecha = hoy, TipoPedido = "local", CantidadPizzas = 2 },
            new Pedido { Total = 80m, Fecha = hoy, TipoPedido = "local", CantidadPizzas = 3, Estado = EstadoPedido.Cancelado });

        Assert.Equal(50m, reportes.TotalVendidoDelDia(hoy));
        Assert.Equal(2, reportes.PizzasVendidas());
        Assert.Equal(50m, reportes.TicketPromedio());
        Assert.Equal(1, reportes.PedidosCancelados());
    }

    [Fact]
    public void SaboresMasVendidos_OrdenaPorCantidadYRespetaElTop()
    {
        var reportes = Con(
            new Pedido { Sabor = "Hawaiana", CantidadPizzas = 2 },
            new Pedido { Sabor = "Americana", CantidadPizzas = 5 },
            new Pedido { Sabor = "Hawaiana", CantidadPizzas = 4 },
            new Pedido { Sabor = "Pepperoni", CantidadPizzas = 1 },
            new Pedido { Sabor = "", CantidadPizzas = 9 });   // pedidos antiguos sin sabor no cuentan

        var top = reportes.SaboresMasVendidos(2);

        Assert.Equal(2, top.Count);
        Assert.Equal(("Hawaiana", 6), top[0]);
        Assert.Equal(("Americana", 5), top[1]);
    }

    [Fact]
    public void SaboresMasVendidos_TopCero_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => Con().SaboresMasVendidos(0));
    }
}
