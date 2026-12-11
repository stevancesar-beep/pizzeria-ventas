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
    //  - si es delivery, además se exige dirección y un celular válido (9 dígitos, empieza con 9).
    //  - con tarjeta o Yape se cobra en la pasarela antes de guardar; si el cobro falla, no se guarda.
    public class PedidoService
    {
        public const int MinPizzas = 1;
        public const int MaxPizzas = 10;
        public const decimal MaxDistanciaKm = 8m;

        private static readonly string[] TiposValidos = { "local", "delivery" };
        private static readonly string[] MediosValidos = { "efectivo", "tarjeta", "yape" };

        private readonly IPedidoRepositorio? _repositorio;
        private readonly IPasarelaPago? _pasarela;
        private readonly CalculadoraPrecios _calculadora = new CalculadoraPrecios();

        public PedidoService() { }

        public PedidoService(IPedidoRepositorio repositorio, IPasarelaPago? pasarela = null)
        {
            _repositorio = repositorio;
            _pasarela = pasarela;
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

        // Datos de contacto obligatorios solo para delivery.
        public string ValidarDatosDeEntrega(string tipoPedido, string direccion, string telefono)
        {
            if (tipoPedido != "delivery")
                return "OK";

            if (!Validaciones.LongitudEntre(direccion, 5, 120))
                return "Error: direccion de entrega obligatoria";

            if (!Validaciones.TelefonoValido(telefono))
                return "Error: telefono invalido";

            return "OK";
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

        // Calcula el pedido sin guardarlo (sirve para mostrar el total en pantalla antes de confirmar).
        public (string Mensaje, Pedido? Pedido) Cotizar(SolicitudPedido s) => Cotizar(s, exigirDatosDeEntrega: true);

        private (string Mensaje, Pedido? Pedido) Cotizar(SolicitudPedido s, bool exigirDatosDeEntrega)
        {
            var validacion = ValidarPedido(s.CantidadPizzas, s.UsuarioLogueado, s.TipoPedido, s.DistanciaKm, s.MedioDePago);
            if (validacion != "Pedido registrado")
                return (validacion, null);

            if (!CalculadoraPrecios.TamanoValido(s.Tamano))
                return ("Error: tamano de pizza invalido", null);

            if (exigirDatosDeEntrega)
            {
                var entrega = ValidarDatosDeEntrega(s.TipoPedido, s.Direccion, s.Telefono);
                if (entrega != "OK")
                    return (entrega, null);
            }

            var subtotal = _calculadora.CalcularSubtotal(s.Tamano, s.CantidadPizzas, s.RecargoSabor);
            var envio = _calculadora.CalcularCostoEnvio(s.TipoPedido, s.DistanciaKm);

            var pedido = new Pedido
            {
                Cliente = s.Cliente.Trim(),
                Telefono = s.Telefono,
                Direccion = s.TipoPedido == "delivery" ? s.Direccion.Trim() : "",
                Sabor = s.Sabor,
                CantidadPizzas = s.CantidadPizzas,
                Tamano = s.Tamano,
                TipoPedido = s.TipoPedido,
                DistanciaKm = s.TipoPedido == "delivery" ? s.DistanciaKm : 0,
                MedioDePago = s.MedioDePago,
                Subtotal = subtotal,
                CostoEnvio = envio,
                Total = subtotal + envio,
                Fecha = DateTime.Now,
                Estado = EstadoPedido.Recibido
            };

            return ("Pedido registrado", pedido);
        }

        // Flujo completo: valida, calcula, cobra (si corresponde) y guarda.
        public (string Mensaje, Pedido? Pedido) RegistrarPedido(SolicitudPedido solicitud) =>
            Registrar(solicitud, exigirDatosDeEntrega: true);

        private (string Mensaje, Pedido? Pedido) Registrar(SolicitudPedido solicitud, bool exigirDatosDeEntrega)
        {
            var (mensaje, pedido) = Cotizar(solicitud, exigirDatosDeEntrega);
            if (pedido is null)
                return (mensaje, null);

            if (_pasarela != null)
            {
                var pago = ConfirmarPedidoConPago(_pasarela, pedido.MedioDePago, pedido.Total);
                if (pago != "Pedido confirmado")
                    return (pago, null);
            }

            _repositorio?.Agregar(pedido);
            return ("Pedido registrado", pedido);
        }

        // Versión corta de la Unidad 1 (sin sabor ni datos de entrega): no exige dirección ni teléfono.
        public (string Mensaje, Pedido? Pedido) RegistrarPedido(string cliente, int cantidadPizzas, string tamano,
            bool usuarioLogueado, string tipoPedido, decimal distanciaKm, string medioDePago)
        {
            return Registrar(new SolicitudPedido
            {
                Cliente = cliente,
                CantidadPizzas = cantidadPizzas,
                Tamano = tamano,
                UsuarioLogueado = usuarioLogueado,
                TipoPedido = tipoPedido,
                DistanciaKm = distanciaKm,
                MedioDePago = medioDePago
            }, exigirDatosDeEntrega: false);
        }
    }
}
