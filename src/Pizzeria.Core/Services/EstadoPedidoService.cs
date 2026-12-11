using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Core.Services
{
    // MÓDULO 6: Seguimiento del pedido en cocina y reparto.
    //
    // Flujo permitido:
    //   Recibido -> EnPreparacion -> Listo -> Entregado            (local)
    //   Recibido -> EnPreparacion -> Listo -> EnCamino -> Entregado (delivery)
    // Cancelar: solo en Recibido o EnPreparacion, con motivo de al menos 5 caracteres.
    // Entregado y Cancelado son estados finales.
    public class EstadoPedidoService
    {
        private readonly IPedidoRepositorio _repositorio;

        public EstadoPedidoService(IPedidoRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        public static bool TransicionValida(string tipoPedido, EstadoPedido actual, EstadoPedido nuevo)
        {
            return (actual, nuevo) switch
            {
                (EstadoPedido.Recibido, EstadoPedido.EnPreparacion) => true,
                (EstadoPedido.EnPreparacion, EstadoPedido.Listo) => true,
                (EstadoPedido.Listo, EstadoPedido.Entregado) => tipoPedido == "local",
                (EstadoPedido.Listo, EstadoPedido.EnCamino) => tipoPedido == "delivery",
                (EstadoPedido.EnCamino, EstadoPedido.Entregado) => true,
                _ => false
            };
        }

        // El paso a EnCamino lo hace RepartidorService (porque además asigna un repartidor).
        public string CambiarEstado(int pedidoId, EstadoPedido nuevo)
        {
            var pedido = _repositorio.ObtenerPorId(pedidoId);
            if (pedido is null)
                return "Error: pedido no encontrado";

            if (nuevo == EstadoPedido.EnCamino)
                return "Error: use la asignacion de repartidor";

            if (!TransicionValida(pedido.TipoPedido, pedido.Estado, nuevo))
                return $"Error: no se puede pasar de {pedido.Estado} a {nuevo}";

            pedido.Estado = nuevo;
            _repositorio.Actualizar(pedido);
            return $"Pedido {pedido.Id} ahora esta {nuevo}";
        }

        public string Cancelar(int pedidoId, string motivo)
        {
            var pedido = _repositorio.ObtenerPorId(pedidoId);
            if (pedido is null)
                return "Error: pedido no encontrado";

            if (pedido.Estado != EstadoPedido.Recibido && pedido.Estado != EstadoPedido.EnPreparacion)
                return "Error: el pedido ya no se puede cancelar";

            if (!Validaciones.LongitudEntre(motivo, 5, 200))
                return "Error: indique el motivo de la cancelacion";

            pedido.Estado = EstadoPedido.Cancelado;
            pedido.MotivoCancelacion = motivo.Trim();
            _repositorio.Actualizar(pedido);
            return "Pedido cancelado";
        }

        public IReadOnlyList<Pedido> PedidosActivos() =>
            _repositorio.ObtenerTodos()
                .Where(p => p.Estado != EstadoPedido.Entregado && p.Estado != EstadoPedido.Cancelado)
                .OrderBy(p => p.Fecha)
                .ToList();
    }
}
