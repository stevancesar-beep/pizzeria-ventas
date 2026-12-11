using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Core.Services
{
    // MÓDULO CENTRAL: registro de pedidos (local y delivery).
    //
    // Reglas de negocio (de aquí salen los casos de prueba de la Unidad 1):
    //  - cantidadPizzas entre 1 y 10 (inclusive).            -> partición de equivalencia + valores límite
    //  - el usuario (cajero o cliente web) debe tener sesión iniciada.
    //  - tipoPedido debe ser "local" o "delivery".
    //  - si es delivery, la distancia debe ser mayor a 0 y hasta 8 km (zona de reparto).
    //  - medioDePago debe ser "efectivo", "tarjeta" o "yape".
    //  - si todo es válido: "Pedido registrado".               -> tabla de decisión
    public class PedidoService
    {
        public const int MinPizzas = 1;
        public const int MaxPizzas = 10;
        public const decimal MaxDistanciaKm = 8m;

        private static readonly string[] TiposValidos = { "local", "delivery" };
        private static readonly string[] MediosValidos = { "efectivo", "tarjeta", "yape" };

        private readonly IPedidoRepositorio? _repositorio;
        private readonly CalculadoraPrecios _calculadora = new CalculadoraPrecios();

        public PedidoService() { }

        public PedidoService(IPedidoRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        public string ValidarPedido(int cantidadPizzas, bool usuarioLogueado, string tipoPedido, decimal distanciaKm, string medioDePago)
        {
            if (cantidadPizzas < MinPizzas || cantidadPizzas > MaxPizzas)
                return "Error: cantidad de pizzas invalida";

            if (!usuarioLogueado)
                return "Error: sesion no iniciada";

            if (!TiposValidos.Contains(tipoPedido))
                return "Error: tipo de pedido invalido";

            if (tipoPedido == "delivery" && (distanciaKm <= 0 || distanciaKm > MaxDistanciaKm))
                return "Error: direccion fuera de la zona de reparto";

            if (!MediosValidos.Contains(medioDePago))
                return "Error: medio de pago invalido";

            return "Pedido registrado";
        }

        // Dependencia externa 1: la pasarela de pago (tarjeta / yape).
        // Recibe la interfaz como parámetro para poder pasarle un mock en las pruebas (Sesión 7).
        public string ConfirmarPedidoConPago(IPasarelaPago pasarela, string medioDePago, decimal monto)
        {
            if (monto <= 0)
                return "Error: monto invalido";

            // En efectivo se cobra en caja o al repartidor: no se llama a la pasarela.
            if (medioDePago == "efectivo")
                return "Pedido confirmado";

            if (!pasarela.ProcesarPago(medioDePago, monto))
                return "Error: el pago no pudo procesarse";

            return "Pedido confirmado";
        }

        // Dependencia externa 2: el servicio que avisa al repartidor (SMS / WhatsApp).
        public string AsignarDelivery(INotificacionService notificador, string telefonoRepartidor, int pedidoId)
        {
            if (string.IsNullOrWhiteSpace(telefonoRepartidor))
                return "Error: repartidor sin telefono";

            if (!notificador.NotificarRepartidor(telefonoRepartidor, pedidoId))
                return "Error: no se pudo notificar al repartidor";

            return "Repartidor notificado";
        }

        // Flujo completo: valida, calcula el total y guarda el pedido.
        public (string Mensaje, Pedido? Pedido) RegistrarPedido(string cliente, int cantidadPizzas, string tamano,
            bool usuarioLogueado, string tipoPedido, decimal distanciaKm, string medioDePago)
        {
            var validacion = ValidarPedido(cantidadPizzas, usuarioLogueado, tipoPedido, distanciaKm, medioDePago);
            if (validacion != "Pedido registrado")
                return (validacion, null);

            if (!CalculadoraPrecios.TamanoValido(tamano))
                return ("Error: tamano de pizza invalido", null);

            var subtotal = _calculadora.CalcularSubtotal(tamano, cantidadPizzas);
            var envio = _calculadora.CalcularCostoEnvio(tipoPedido, distanciaKm);

            var pedido = new Pedido
            {
                Cliente = cliente,
                CantidadPizzas = cantidadPizzas,
                Tamano = tamano,
                TipoPedido = tipoPedido,
                DistanciaKm = tipoPedido == "delivery" ? distanciaKm : 0,
                MedioDePago = medioDePago,
                Subtotal = subtotal,
                CostoEnvio = envio,
                Total = subtotal + envio,
                Fecha = DateTime.Now
            };

            _repositorio?.Guardar(pedido);
            return ("Pedido registrado", pedido);
        }
    }
}
