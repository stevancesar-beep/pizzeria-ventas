using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Core.Data
{
    // FAKE (Sesión 7): implementación real pero simplificada, guarda los pedidos en una lista.
    public class PedidoRepositorioEnMemoria : IPedidoRepositorio
    {
        private readonly List<Pedido> _pedidos = new();
        private readonly object _lock = new();
        private int _siguienteId = 1;

        public void Guardar(Pedido pedido)
        {
            lock (_lock)
            {
                pedido.Id = _siguienteId++;
                _pedidos.Add(pedido);
            }
        }

        public IReadOnlyList<Pedido> ObtenerTodos()
        {
            lock (_lock)
            {
                return _pedidos.ToList();
            }
        }
    }
}
