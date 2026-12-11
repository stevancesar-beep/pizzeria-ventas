using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Core.Services
{
    // MÓDULO 4: Menú (catálogo de pizzas). Solo el administrador lo modifica.
    //
    // Reglas:
    //  - el nombre tiene entre 3 y 40 caracteres y no se repite (sin importar mayúsculas).
    //  - el recargo va de S/ 0 a S/ 20.
    //  - una pizza no disponible no se puede pedir, pero sigue en el historial.
    public class CatalogoService
    {
        public const decimal RecargoMaximo = 20m;

        private readonly IRepositorio<Pizza> _repositorio;

        public CatalogoService(IRepositorio<Pizza> repositorio)
        {
            _repositorio = repositorio;
        }

        public (string Mensaje, Pizza? Pizza) AgregarPizza(string nombre, string descripcion, decimal recargo)
        {
            if (!Validaciones.LongitudEntre(nombre, 3, 40))
                return ("Error: el nombre debe tener entre 3 y 40 caracteres", null);

            if (recargo < 0 || recargo > RecargoMaximo)
                return ("Error: recargo fuera de rango", null);

            var limpio = nombre.Trim();
            if (_repositorio.ObtenerTodos().Any(p => p.Nombre.Equals(limpio, StringComparison.OrdinalIgnoreCase)))
                return ("Error: ya existe una pizza con ese nombre", null);

            var pizza = new Pizza { Nombre = limpio, Descripcion = descripcion?.Trim() ?? "", Recargo = recargo, Disponible = true };
            _repositorio.Agregar(pizza);
            return ("Pizza agregada", pizza);
        }

        public string CambiarRecargo(int pizzaId, decimal nuevoRecargo)
        {
            var pizza = _repositorio.ObtenerPorId(pizzaId);
            if (pizza is null)
                return "Error: pizza no encontrada";

            if (nuevoRecargo < 0 || nuevoRecargo > RecargoMaximo)
                return "Error: recargo fuera de rango";

            pizza.Recargo = nuevoRecargo;
            _repositorio.Actualizar(pizza);
            return "Recargo actualizado";
        }

        public string CambiarDisponibilidad(int pizzaId, bool disponible)
        {
            var pizza = _repositorio.ObtenerPorId(pizzaId);
            if (pizza is null)
                return "Error: pizza no encontrada";

            pizza.Disponible = disponible;
            _repositorio.Actualizar(pizza);
            return disponible ? "Pizza disponible" : "Pizza agotada";
        }

        public IReadOnlyList<Pizza> ListarTodas() => _repositorio.ObtenerTodos().OrderBy(p => p.Nombre).ToList();

        public IReadOnlyList<Pizza> ListarDisponibles() =>
            _repositorio.ObtenerTodos().Where(p => p.Disponible).OrderBy(p => p.Nombre).ToList();

        // Devuelve la pizza solo si existe y está disponible para pedir.
        public Pizza? ObtenerParaPedido(int pizzaId)
        {
            var pizza = _repositorio.ObtenerPorId(pizzaId);
            return pizza is { Disponible: true } ? pizza : null;
        }
    }
}
