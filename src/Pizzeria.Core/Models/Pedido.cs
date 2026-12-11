namespace Pizzeria.Core.Models
{
    // Todo lo que se guarda en un repositorio tiene un Id.
    public interface IEntidad
    {
        int Id { get; set; }
    }

    public enum EstadoPedido
    {
        Recibido,
        EnPreparacion,
        Listo,
        EnCamino,
        Entregado,
        Cancelado
    }

    // Un pedido de la pizzería: puede ser para consumir en el local o para delivery.
    public class Pedido : IEntidad
    {
        public int Id { get; set; }
        public string Cliente { get; set; } = "";
        public string Telefono { get; set; } = "";
        public string Direccion { get; set; } = "";
        public string TipoPedido { get; set; } = "";   // "local" o "delivery"
        public string Sabor { get; set; } = "";        // nombre de la pizza del menú
        public int CantidadPizzas { get; set; }
        public string Tamano { get; set; } = "";       // "personal", "mediana", "familiar"
        public string MedioDePago { get; set; } = "";  // "efectivo", "tarjeta", "yape"
        public decimal DistanciaKm { get; set; }       // solo aplica a delivery
        public decimal Subtotal { get; set; }
        public decimal CostoEnvio { get; set; }
        public decimal Total { get; set; }
        public DateTime Fecha { get; set; }
        public EstadoPedido Estado { get; set; } = EstadoPedido.Recibido;
        public int? RepartidorId { get; set; }
        public string MotivoCancelacion { get; set; } = "";
    }

    // Pizza del menú. El recargo se suma al precio base del tamaño (p. ej. "Especial de la casa" +S/ 6).
    public class Pizza : IEntidad
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Descripcion { get; set; } = "";
        public decimal Recargo { get; set; }
        public bool Disponible { get; set; } = true;
    }

    public class Cliente : IEntidad
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Telefono { get; set; } = "";
        public string Direccion { get; set; } = "";
    }

    public class Repartidor : IEntidad
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Telefono { get; set; } = "";
        public bool Activo { get; set; } = true;
        public int PedidosEnRuta { get; set; }
    }

    // Datos que llegan desde la caja o la web para crear un pedido.
    public class SolicitudPedido
    {
        public string Cliente { get; set; } = "";
        public string Telefono { get; set; } = "";
        public string Direccion { get; set; } = "";
        public string Sabor { get; set; } = "";
        public decimal RecargoSabor { get; set; }
        public int CantidadPizzas { get; set; }
        public string Tamano { get; set; } = "";
        public bool UsuarioLogueado { get; set; }
        public string TipoPedido { get; set; } = "";
        public decimal DistanciaKm { get; set; }
        public string MedioDePago { get; set; } = "";
    }
}
