using Pizzeria.Core.Interfaces;

namespace Pizzeria.Api.Servicios
{
    // Pasarela de pago simulada: en un sistema real aquí se llamaría a la API de Niubiz, Culqi o Yape.
    // Simula una tarjeta con límite de S/ 400: rechaza montos mayores para poder demostrar
    // el caso de pago fallido en la demo (por ejemplo, 10 familiares "Especial de la casa" = S/ 459).
    public class PasarelaPagoSimulada : IPasarelaPago
    {
        public const decimal LimiteAprobacion = 400m;
        private readonly ILogger<PasarelaPagoSimulada> _logger;

        public PasarelaPagoSimulada(ILogger<PasarelaPagoSimulada> logger)
        {
            _logger = logger;
        }

        public bool ProcesarPago(string medioDePago, decimal monto)
        {
            var aprobado = monto <= LimiteAprobacion;
            _logger.LogInformation("Pago {Medio} por S/ {Monto}: {Resultado}", medioDePago, monto, aprobado ? "aprobado" : "rechazado");
            return aprobado;
        }
    }

    // Envío de SMS simulado: deja el mensaje en el registro de la aplicación.
    public class NotificacionSimulada : INotificacionService
    {
        private readonly ILogger<NotificacionSimulada> _logger;

        public NotificacionSimulada(ILogger<NotificacionSimulada> logger)
        {
            _logger = logger;
        }

        public bool NotificarRepartidor(string telefono, int pedidoId)
        {
            _logger.LogInformation("SMS a {Telefono}: recoger pedido #{Pedido}", telefono, pedidoId);
            return true;
        }
    }
}
