using Moq;
using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Services;
using Xunit;

// Unidad 2: pruebas con Moq sobre las dependencias externas (pasarela de pago y notificación al repartidor).
public class PedidoMockTests
{
    [Fact]
    public void ConfirmarPedidoConPago_PagoExitoso_DevuelveConfirmado()
    {
        // Arrange
        var pasarelaMock = new Mock<IPasarelaPago>();
        pasarelaMock.Setup(p => p.ProcesarPago(It.IsAny<string>(), It.IsAny<decimal>())).Returns(true);
        var servicio = new PedidoService();

        // Act
        var resultado = servicio.ConfirmarPedidoConPago(pasarelaMock.Object, "tarjeta", 64m);

        // Assert
        Assert.Equal("Pedido confirmado", resultado);
        pasarelaMock.Verify(p => p.ProcesarPago("tarjeta", 64m), Times.Once);
    }

    [Fact]
    public void ConfirmarPedidoConPago_PagoRechazado_DevuelveError()
    {
        var pasarelaMock = new Mock<IPasarelaPago>();
        pasarelaMock.Setup(p => p.ProcesarPago(It.IsAny<string>(), It.IsAny<decimal>())).Returns(false);
        var servicio = new PedidoService();

        var resultado = servicio.ConfirmarPedidoConPago(pasarelaMock.Object, "yape", 45m);

        Assert.Equal("Error: el pago no pudo procesarse", resultado);
    }

    [Fact]
    public void ConfirmarPedidoConPago_Efectivo_NoLlamaALaPasarela()
    {
        var pasarelaMock = new Mock<IPasarelaPago>();
        var servicio = new PedidoService();

        var resultado = servicio.ConfirmarPedidoConPago(pasarelaMock.Object, "efectivo", 36m);

        Assert.Equal("Pedido confirmado", resultado);
        pasarelaMock.Verify(p => p.ProcesarPago(It.IsAny<string>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public void ConfirmarPedidoConPago_MontoCero_DevuelveErrorSinCobrar()
    {
        var pasarelaMock = new Mock<IPasarelaPago>();
        var servicio = new PedidoService();

        var resultado = servicio.ConfirmarPedidoConPago(pasarelaMock.Object, "tarjeta", 0m);

        Assert.Equal("Error: monto invalido", resultado);
        pasarelaMock.Verify(p => p.ProcesarPago(It.IsAny<string>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public void AsignarDelivery_NotificacionEnviada_DevuelveNotificado()
    {
        var notificadorMock = new Mock<INotificacionService>();
        notificadorMock.Setup(n => n.NotificarRepartidor(It.IsAny<string>(), It.IsAny<int>())).Returns(true);
        var servicio = new PedidoService();

        var resultado = servicio.AsignarDelivery(notificadorMock.Object, "987654321", 15);

        Assert.Equal("Repartidor notificado", resultado);
        notificadorMock.Verify(n => n.NotificarRepartidor("987654321", 15), Times.Once);
    }

    [Fact]
    public void AsignarDelivery_NotificacionFalla_DevuelveError()
    {
        var notificadorMock = new Mock<INotificacionService>();
        notificadorMock.Setup(n => n.NotificarRepartidor(It.IsAny<string>(), It.IsAny<int>())).Returns(false);
        var servicio = new PedidoService();

        var resultado = servicio.AsignarDelivery(notificadorMock.Object, "987654321", 15);

        Assert.Equal("Error: no se pudo notificar al repartidor", resultado);
    }

    [Fact]
    public void AsignarDelivery_SinTelefono_NoNotifica()
    {
        var notificadorMock = new Mock<INotificacionService>();
        var servicio = new PedidoService();

        var resultado = servicio.AsignarDelivery(notificadorMock.Object, "", 15);

        Assert.Equal("Error: repartidor sin telefono", resultado);
        notificadorMock.Verify(n => n.NotificarRepartidor(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
    }
}
