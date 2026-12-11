namespace Pizzeria.Core.Services
{
    // Clase construida con TDD (Sesión 19): cada regla nació de una prueba en rojo.
    //
    // Reglas:
    //  1. Precio por tamaño: personal S/ 18, mediana S/ 32, familiar S/ 45.
    //  2. Desde 5 pizzas en un mismo pedido hay 10 % de descuento sobre el subtotal.
    //  3. Envío: local S/ 0; delivery hasta 3 km S/ 5; de más de 3 hasta 8 km S/ 8.
    //  4. Cantidad cero o negativa, tamaño desconocido o distancia fuera de zona lanzan excepción.
    //  5. El recargo del sabor se suma a cada pizza antes de aplicar el descuento.
    public class CalculadoraPrecios
    {
        private static readonly Dictionary<string, decimal> Precios = new()
        {
            { "personal", 18m },
            { "mediana", 32m },
            { "familiar", 45m }
        };

        public const int PizzasParaDescuento = 5;
        public const decimal PorcentajeDescuento = 0.10m;

        public static bool TamanoValido(string tamano) => tamano != null && Precios.ContainsKey(tamano);

        public decimal PrecioUnitario(string tamano)
        {
            if (!TamanoValido(tamano))
                throw new ArgumentException("Tamano de pizza no valido");

            return Precios[tamano];
        }

        public decimal CalcularSubtotal(string tamano, int cantidad) => CalcularSubtotal(tamano, cantidad, 0m);

        // Regla 5: el recargo del sabor (pizza del menú) se suma al precio de cada pizza, antes del descuento.
        public decimal CalcularSubtotal(string tamano, int cantidad, decimal recargoSabor)
        {
            if (cantidad <= 0)
                throw new ArgumentException("La cantidad debe ser mayor a cero");

            if (recargoSabor < 0)
                throw new ArgumentException("El recargo no puede ser negativo");

            var subtotal = (PrecioUnitario(tamano) + recargoSabor) * cantidad;

            if (cantidad >= PizzasParaDescuento)
                subtotal -= subtotal * PorcentajeDescuento;

            return subtotal;
        }

        public decimal CalcularCostoEnvio(string tipoPedido, decimal distanciaKm)
        {
            if (tipoPedido == "local")
                return 0m;

            if (distanciaKm <= 0 || distanciaKm > 8)
                throw new ArgumentException("Distancia fuera de la zona de reparto");

            return distanciaKm <= 3 ? 5m : 8m;
        }
    }
}
