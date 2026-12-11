using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Core.Services
{
    // MÓDULO 3: Reportes de ventas (historial y resúmenes).
    public class ReporteVentasService
    {
        private readonly IPedidoRepositorio _repositorio;

        public ReporteVentasService(IPedidoRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        public decimal TotalVendidoDelDia(DateTime dia)
        {
            return _repositorio.ObtenerTodos()
                .Where(p => p.Fecha.Date == dia.Date)
                .Sum(p => p.Total);
        }

        // Cuánto se vendió en local y cuánto en delivery.
        public Dictionary<string, decimal> VentasPorTipo()
        {
            var resumen = new Dictionary<string, decimal> { { "local", 0m }, { "delivery", 0m } };

            foreach (var pedido in _repositorio.ObtenerTodos())
                resumen[pedido.TipoPedido] += pedido.Total;

            return resumen;
        }

        public int PizzasVendidas() => _repositorio.ObtenerTodos().Sum(p => p.CantidadPizzas);

        public decimal TicketPromedio()
        {
            var pedidos = _repositorio.ObtenerTodos();
            if (pedidos.Count == 0)
                return 0m;

            return Math.Round(pedidos.Average(p => p.Total), 2);
        }

        public IReadOnlyList<Pedido> HistorialCliente(string cliente)
        {
            return _repositorio.ObtenerTodos()
                .Where(p => p.Cliente.Equals(cliente, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p => p.Fecha)
                .ToList();
        }
    }
}
