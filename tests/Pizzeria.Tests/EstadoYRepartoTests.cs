using Moq;
using Pizzeria.Core.Data;
using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;
using Pizzeria.Core.Services;
using Xunit;

public class EstadoPedidoServiceTests
{
    private static (EstadoPedidoService Servicio, PedidoRepositorioEnMemoria Repo, Pedido Pedido) ConPedido(string tipo, EstadoPedido estado)
    {
        var repo = new PedidoRepositorioEnMemoria();
        var pedido = new Pedido { TipoPedido = tipo, Estado = estado, Fecha = DateTime.Now };
        repo.Agregar(pedido);
        return (new EstadoPedidoService(repo), repo, pedido);
    }

    // Tabla de transiciones de estado.
    [Theory]
    [InlineData("local", EstadoPedido.Recibido, EstadoPedido.EnPreparacion, true)]
    [InlineData("local", EstadoPedido.EnPreparacion, EstadoPedido.Listo, true)]
    [InlineData("local", EstadoPedido.Listo, EstadoPedido.Entregado, true)]
    [InlineData("delivery", EstadoPedido.Listo, EstadoPedido.Entregado, false)]  // delivery debe pasar por EnCamino
    [InlineData("delivery", EstadoPedido.Listo, EstadoPedido.EnCamino, true)]
    [InlineData("local", EstadoPedido.Listo, EstadoPedido.EnCamino, false)]      // local no sale a reparto
    [InlineData("delivery", EstadoPedido.EnCamino, EstadoPedido.Entregado, true)]
    [InlineData("local", EstadoPedido.Recibido, EstadoPedido.Listo, false)]      // no se salta pasos
    [InlineData("local", EstadoPedido.Entregado, EstadoPedido.Recibido, false)]  // estado final
    [InlineData("local", EstadoPedido.Cancelado, EstadoPedido.EnPreparacion, false)]
    public void TransicionValida_SegunTabla(string tipo, EstadoPedido actual, EstadoPedido nuevo, bool esperado)
    {
        Assert.Equal(esperado, EstadoPedidoService.TransicionValida(tipo, actual, nuevo));
    }

    [Fact]
    public void CambiarEstado_TransicionValida_ActualizaElPedido()
    {
        var (servicio, _, pedido) = ConPedido("local", EstadoPedido.Recibido);

        var mensaje = servicio.CambiarEstado(pedido.Id, EstadoPedido.EnPreparacion);

        Assert.Equal($"Pedido {pedido.Id} ahora esta EnPreparacion", mensaje);
        Assert.Equal(EstadoPedido.EnPreparacion, pedido.Estado);
    }

    [Fact]
    public void CambiarEstado_TransicionInvalida_NoCambia()
    {
        var (servicio, _, pedido) = ConPedido("local", EstadoPedido.Recibido);

        var mensaje = servicio.CambiarEstado(pedido.Id, EstadoPedido.Entregado);

        Assert.Equal("Error: no se puede pasar de Recibido a Entregado", mensaje);
        Assert.Equal(EstadoPedido.Recibido, pedido.Estado);
    }

    [Fact]
    public void CambiarEstado_AEnCamino_ExigeUsarLaAsignacion()
    {
        var (servicio, _, pedido) = ConPedido("delivery", EstadoPedido.Listo);

        Assert.Equal("Error: use la asignacion de repartidor", servicio.CambiarEstado(pedido.Id, EstadoPedido.EnCamino));
    }

    [Fact]
    public void CambiarEstado_PedidoInexistente_DevuelveError()
    {
        var (servicio, _, _) = ConPedido("local", EstadoPedido.Recibido);

        Assert.Equal("Error: pedido no encontrado", servicio.CambiarEstado(99, EstadoPedido.Listo));
        Assert.Equal("Error: pedido no encontrado", servicio.Cancelar(99, "motivo largo"));
    }

    [Theory]
    [InlineData(EstadoPedido.Recibido, "Pedido cancelado")]
    [InlineData(EstadoPedido.EnPreparacion, "Pedido cancelado")]
    [InlineData(EstadoPedido.Listo, "Error: el pedido ya no se puede cancelar")]
    [InlineData(EstadoPedido.Entregado, "Error: el pedido ya no se puede cancelar")]
    public void Cancelar_SoloAntesDeEstarListo(EstadoPedido estado, string esperado)
    {
        var (servicio, _, pedido) = ConPedido("local", estado);

        Assert.Equal(esperado, servicio.Cancelar(pedido.Id, "Cliente se retiró"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abcd")]   // 4 caracteres: un paso antes del mínimo
    public void Cancelar_SinMotivoSuficiente_DevuelveError(string motivo)
    {
        var (servicio, _, pedido) = ConPedido("local", EstadoPedido.Recibido);

        Assert.Equal("Error: indique el motivo de la cancelacion", servicio.Cancelar(pedido.Id, motivo));
        Assert.Equal(EstadoPedido.Recibido, pedido.Estado);
    }

    [Fact]
    public void PedidosActivos_ExcluyeEntregadosYCancelados()
    {
        var repo = new PedidoRepositorioEnMemoria();
        repo.Agregar(new Pedido { Estado = EstadoPedido.Recibido, Fecha = DateTime.Now });
        repo.Agregar(new Pedido { Estado = EstadoPedido.Entregado, Fecha = DateTime.Now });
        repo.Agregar(new Pedido { Estado = EstadoPedido.Cancelado, Fecha = DateTime.Now });
        repo.Agregar(new Pedido { Estado = EstadoPedido.EnCamino, Fecha = DateTime.Now });

        var activos = new EstadoPedidoService(repo).PedidosActivos();

        Assert.Equal(2, activos.Count);
    }
}

public class RepartidorServiceTests
{
    private readonly RepositorioEnMemoria<Repartidor> _repartidores = new();
    private readonly PedidoRepositorioEnMemoria _pedidos = new();
    private readonly Mock<INotificacionService> _notificador = new();

    private RepartidorService Crear() => new RepartidorService(_repartidores, _pedidos, _notificador.Object);

    private Pedido PedidoListo(string tipo = "delivery")
    {
        var pedido = new Pedido { TipoPedido = tipo, Estado = EstadoPedido.Listo, Fecha = DateTime.Now };
        _pedidos.Agregar(pedido);
        return pedido;
    }

    [Fact]
    public void AsignarRepartidor_ConRepartidorLibre_NotificaYPoneEnCamino()
    {
        _repartidores.Agregar(new Repartidor { Nombre = "Carlos", Telefono = "987111222" });
        _notificador.Setup(n => n.NotificarRepartidor(It.IsAny<string>(), It.IsAny<int>())).Returns(true);
        var pedido = PedidoListo();

        var mensaje = Crear().AsignarRepartidor(pedido.Id);

        Assert.Equal("Pedido asignado a Carlos", mensaje);
        Assert.Equal(EstadoPedido.EnCamino, pedido.Estado);
        Assert.Equal(1, _repartidores.ObtenerPorId(1)!.PedidosEnRuta);
        _notificador.Verify(n => n.NotificarRepartidor("987111222", pedido.Id), Times.Once);
    }

    [Fact]
    public void AsignarRepartidor_EligeAlQueTieneMenosPedidos()
    {
        _repartidores.Agregar(new Repartidor { Nombre = "Carlos", Telefono = "987111222", PedidosEnRuta = 2 });
        _repartidores.Agregar(new Repartidor { Nombre = "Lucía", Telefono = "987333444", PedidosEnRuta = 1 });
        _repartidores.Agregar(new Repartidor { Nombre = "Inactivo", Telefono = "987555666", Activo = false });

        Assert.Equal("Lucía", Crear().ElegirRepartidor()!.Nombre);
    }

    [Fact]
    public void AsignarRepartidor_TodosConTresPedidos_NoHayDisponibles()
    {
        _repartidores.Agregar(new Repartidor { Nombre = "Carlos", Telefono = "987111222", PedidosEnRuta = RepartidorService.MaxPedidosEnRuta });
        var pedido = PedidoListo();

        Assert.Equal("Error: no hay repartidores disponibles", Crear().AsignarRepartidor(pedido.Id));
        _notificador.Verify(n => n.NotificarRepartidor(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public void AsignarRepartidor_SiFallaElSms_NoAsigna()
    {
        _repartidores.Agregar(new Repartidor { Nombre = "Carlos", Telefono = "987111222" });
        _notificador.Setup(n => n.NotificarRepartidor(It.IsAny<string>(), It.IsAny<int>())).Returns(false);
        var pedido = PedidoListo();

        var mensaje = Crear().AsignarRepartidor(pedido.Id);

        Assert.Equal("Error: no se pudo notificar al repartidor", mensaje);
        Assert.Equal(EstadoPedido.Listo, pedido.Estado);
        Assert.Equal(0, _repartidores.ObtenerPorId(1)!.PedidosEnRuta);
    }

    [Fact]
    public void AsignarRepartidor_PedidoLocal_DevuelveError()
    {
        var pedido = PedidoListo("local");

        Assert.Equal("Error: el pedido no es delivery", Crear().AsignarRepartidor(pedido.Id));
    }

    [Fact]
    public void AsignarRepartidor_PedidoNoListo_DevuelveError()
    {
        var pedido = new Pedido { TipoPedido = "delivery", Estado = EstadoPedido.EnPreparacion };
        _pedidos.Agregar(pedido);

        Assert.Equal("Error: el pedido aun no esta listo", Crear().AsignarRepartidor(pedido.Id));
        Assert.Equal("Error: pedido no encontrado", Crear().AsignarRepartidor(99));
    }

    [Fact]
    public void RegistrarEntrega_LiberaElCupoDelRepartidor()
    {
        _repartidores.Agregar(new Repartidor { Nombre = "Carlos", Telefono = "987111222" });
        _notificador.Setup(n => n.NotificarRepartidor(It.IsAny<string>(), It.IsAny<int>())).Returns(true);
        var servicio = Crear();
        var pedido = PedidoListo();
        servicio.AsignarRepartidor(pedido.Id);

        var mensaje = servicio.RegistrarEntrega(pedido.Id);

        Assert.Equal("Pedido entregado", mensaje);
        Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
        Assert.Equal(0, _repartidores.ObtenerPorId(1)!.PedidosEnRuta);
    }

    [Fact]
    public void RegistrarEntrega_PedidoQueNoEstaEnCamino_DevuelveError()
    {
        var pedido = PedidoListo();

        Assert.Equal("Error: el pedido no esta en camino", Crear().RegistrarEntrega(pedido.Id));
        Assert.Equal("Error: pedido no encontrado", Crear().RegistrarEntrega(99));
    }
}
