using Pizzeria.Core.Interfaces;
using Pizzeria.Core.Models;

namespace Pizzeria.Core.Services
{
    // MÓDULO 5: Clientes frecuentes (para no volver a pedir la dirección en cada llamada).
    //
    // Reglas:
    //  - nombre de 2 a 60 caracteres.
    //  - celular peruano válido (9 dígitos, empieza con 9) y único.
    //  - la dirección es opcional, pero si se da debe tener al menos 5 caracteres.
    public class ClienteService
    {
        private readonly IRepositorio<Cliente> _repositorio;

        public ClienteService(IRepositorio<Cliente> repositorio)
        {
            _repositorio = repositorio;
        }

        public (string Mensaje, Cliente? Cliente) Registrar(string nombre, string telefono, string direccion)
        {
            if (!Validaciones.LongitudEntre(nombre, 2, 60))
                return ("Error: nombre invalido", null);

            if (!Validaciones.TelefonoValido(telefono))
                return ("Error: telefono invalido", null);

            if (!string.IsNullOrWhiteSpace(direccion) && !Validaciones.LongitudEntre(direccion, 5, 120))
                return ("Error: direccion invalida", null);

            if (BuscarPorTelefono(telefono) != null)
                return ("Error: ya existe un cliente con ese telefono", null);

            var cliente = new Cliente { Nombre = nombre.Trim(), Telefono = telefono, Direccion = direccion?.Trim() ?? "" };
            _repositorio.Agregar(cliente);
            return ("Cliente registrado", cliente);
        }

        public Cliente? BuscarPorTelefono(string telefono) =>
            _repositorio.ObtenerTodos().FirstOrDefault(c => c.Telefono == telefono);

        public IReadOnlyList<Cliente> ListarTodos() => _repositorio.ObtenerTodos().OrderBy(c => c.Nombre).ToList();
    }
}
