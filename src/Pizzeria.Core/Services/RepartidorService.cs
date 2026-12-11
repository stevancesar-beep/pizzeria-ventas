using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Core.Services
{
    // MÓDULO 7: Reparto. Asigna el pedido al repartidor activo con menos pedidos en ruta.
    //
    // Reglas:
    //  - solo pedidos delivery en estado Listo.
    //  - un repartidor lleva como máximo 3 pedidos a la vez.
    //  - si el SMS al repartidor falla, el pedido NO se asigna (sigue en Listo).
    //  - al entregar, el repartidor libera un cupo.
    public class RepartidorService
    {
        public const int MaxPedidosEnRuta = 3;

        private readonly IRepositorio<Repartidor> _repartidores;
        private readonly IPedidoRepositorio _pedidos;
        private readonly INotificacionService _notificador;

        public RepartidorService(IRepositorio<Repartidor> repartidores, IPedidoRepositorio pedidos, INotificacionService notificador)
        {
            _repartidores = repartidores;
            _pedidos = pedidos;
            _notificador = notificador;
        }

        public Repartidor? ElegirRepartidor() =>
            _repartidores.ObtenerTodos()
                .Where(r => r.Activo && r.PedidosEnRuta < MaxPedidosEnRuta)
                .OrderBy(r => r.PedidosEnRuta)
                .ThenBy(r => r.Id)
                .FirstOrDefault();

        public string AsignarRepartidor(int pedidoId)
        {
            var pedido = _pedidos.ObtenerPorId(pedidoId);
            if (pedido is null)
                return "Error: pedido no encontrado";

            if (pedido.TipoPedido != "delivery")
                return "Error: el pedido no es delivery";

            if (pedido.Estado != EstadoPedido.Listo)
                return "Error: el pedido aun no esta listo";

            var repartidor = ElegirRepartidor();
            if (repartidor is null)
                return "Error: no hay repartidores disponibles";

            if (!_notificador.NotificarRepartidor(repartidor.Telefono, pedido.Id))
                return "Error: no se pudo notificar al repartidor";

            repartidor.PedidosEnRuta++;
            _repartidores.Actualizar(repartidor);

            pedido.RepartidorId = repartidor.Id;
            pedido.Estado = EstadoPedido.EnCamino;
            _pedidos.Actualizar(pedido);

            return $"Pedido asignado a {repartidor.Nombre}";
        }

        public string RegistrarEntrega(int pedidoId)
        {
            var pedido = _pedidos.ObtenerPorId(pedidoId);
            if (pedido is null)
                return "Error: pedido no encontrado";

            if (pedido.Estado != EstadoPedido.EnCamino)
                return "Error: el pedido no esta en camino";

            pedido.Estado = EstadoPedido.Entregado;
            _pedidos.Actualizar(pedido);

            var repartidor = pedido.RepartidorId is int id ? _repartidores.ObtenerPorId(id) : null;
            if (repartidor != null && repartidor.PedidosEnRuta > 0)
            {
                repartidor.PedidosEnRuta--;
                _repartidores.Actualizar(repartidor);
            }

            return "Pedido entregado";
        }

        public IReadOnlyList<Repartidor> ListarTodos() => _repartidores.ObtenerTodos();
    }
}
