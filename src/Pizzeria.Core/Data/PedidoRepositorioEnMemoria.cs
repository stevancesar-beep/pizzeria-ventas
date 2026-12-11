using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Core.Data
{
    // FAKE (Sesión 7): implementación real pero simplificada, guarda las entidades en una lista.
    public class RepositorioEnMemoria<T> : IRepositorio<T> where T : class, IEntidad
    {
        private readonly List<T> _items = new();
        private readonly object _lock = new();
        private int _siguienteId = 1;

        public void Agregar(T entidad)
        {
            lock (_lock)
            {
                entidad.Id = _siguienteId++;
                _items.Add(entidad);
            }
        }

        // Los objetos ya están en la lista por referencia: no hay nada que copiar.
        public void Actualizar(T entidad)
        {
            lock (_lock)
            {
                if (!_items.Any(i => i.Id == entidad.Id))
                    throw new InvalidOperationException($"No existe la entidad con Id {entidad.Id}");
            }
        }

        public T? ObtenerPorId(int id)
        {
            lock (_lock)
            {
                return _items.FirstOrDefault(i => i.Id == id);
            }
        }

        public IReadOnlyList<T> ObtenerTodos()
        {
            lock (_lock)
            {
                return _items.ToList();
            }
        }
    }

    public class PedidoRepositorioEnMemoria : RepositorioEnMemoria<Pedido>, IPedidoRepositorio
    {
    }
}
