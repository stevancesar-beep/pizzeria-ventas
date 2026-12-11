using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Core.Services
{
    // MÓDULO 3: Reportes de ventas (historial y resúmenes).
    // Los pedidos cancelados no cuentan como venta.
    public class ReporteVentasService
    {
        private readonly IPedidoRepositorio _repositorio;

        public ReporteVentasService(IPedidoRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        private IEnumerable<Pedido> Vendidos() =>
            _repositorio.ObtenerTodos().Where(p => p.Estado != EstadoPedido.Cancelado);

        public decimal TotalVendidoDelDia(DateTime dia)
        {
            return Vendidos()
                .Where(p => p.Fecha.Date == dia.Date)
                .Sum(p => p.Total);
        }

        // Cuánto se vendió en local y cuánto en delivery.
        public Dictionary<string, decimal> VentasPorTipo()
        {
            var resumen = new Dictionary<string, decimal> { { "local", 0m }, { "delivery", 0m } };

            foreach (var pedido in Vendidos())
                resumen[pedido.TipoPedido] += pedido.Total;

            return resumen;
        }

        public int PizzasVendidas() => Vendidos().Sum(p => p.CantidadPizzas);

        public decimal TicketPromedio()
        {
            var pedidos = Vendidos().ToList();
            if (pedidos.Count == 0)
                return 0m;

            return Math.Round(pedidos.Average(p => p.Total), 2);
        }

        // Ranking de sabores por cantidad de pizzas vendidas.
        public IReadOnlyList<(string Sabor, int Cantidad)> SaboresMasVendidos(int top)
        {
            if (top <= 0)
                throw new ArgumentException("El top debe ser mayor a cero");

            return Vendidos()
                .Where(p => !string.IsNullOrWhiteSpace(p.Sabor))
                .GroupBy(p => p.Sabor)
                .Select(g => (Sabor: g.Key, Cantidad: g.Sum(p => p.CantidadPizzas)))
                .OrderByDescending(x => x.Cantidad)
                .ThenBy(x => x.Sabor)
                .Take(top)
                .ToList();
        }

        public int PedidosCancelados() =>
            _repositorio.ObtenerTodos().Count(p => p.Estado == EstadoPedido.Cancelado);

        public IReadOnlyList<Pedido> HistorialCliente(string cliente)
        {
            return _repositorio.ObtenerTodos()
                .Where(p => p.Cliente.Equals(cliente, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p => p.Fecha)
                .ToList();
        }
    }
}
