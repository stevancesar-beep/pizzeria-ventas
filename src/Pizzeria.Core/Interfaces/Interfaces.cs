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

    // Almacenamiento genérico. En producción: SQLite con Entity Framework.
    // En las pruebas: un fake en memoria o un mock de Moq.
    public interface IRepositorio<T> where T : class, IEntidad
    {
        void Agregar(T entidad);
        void Actualizar(T entidad);
        T? ObtenerPorId(int id);
        IReadOnlyList<T> ObtenerTodos();
    }

    public interface IPedidoRepositorio : IRepositorio<Pedido>
    {
    }
}
