namespace Pizzeria.Core.Models
{
    // Un pedido de la pizzería: puede ser para consumir en el local o para delivery.
    public class Pedido
    {
        public int Id { get; set; }
        public string Cliente { get; set; } = "";
        public string TipoPedido { get; set; } = "";   // "local" o "delivery"
        public int CantidadPizzas { get; set; }
        public string Tamano { get; set; } = "";       // "personal", "mediana", "familiar"
        public string MedioDePago { get; set; } = "";  // "efectivo", "tarjeta", "yape"
        public decimal DistanciaKm { get; set; }       // solo aplica a delivery
        public decimal Subtotal { get; set; }
        public decimal CostoEnvio { get; set; }
        public decimal Total { get; set; }
        public DateTime Fecha { get; set; }
    }
}
