using Pizzeria.Core.Models;

namespace Pizzeria.Core.Interfaces
{
    // Servicio externo: pasarela de pago para tarjeta o Yape.
    public interface IPasarelaPago
    {
        bool ProcesarPago(string medioDePago, decimal monto);
    }

    // Servicio externo: envía un SMS / WhatsApp al repartidor.
    public interface INotificacionService
    {
        bool NotificarRepartidor(string telefono, int pedidoId);
    }

    // Almacenamiento de pedidos. En las pruebas y en la demo usamos un fake en memoria.
    public interface IPedidoRepositorio
    {
        void Guardar(Pedido pedido);
        IReadOnlyList<Pedido> ObtenerTodos();
    }
}
