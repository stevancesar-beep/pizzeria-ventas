namespace Pizzeria.Core.Services
{
    // MÓDULO 1: Login de cajeros y administradores.
    //
    // Reglas:
    //  - usuario y contraseña no pueden estar vacíos.
    //  - la contraseña debe tener entre 8 y 20 caracteres.
    //  - después de 3 intentos fallidos seguidos, la cuenta se bloquea.
    public class AuthService
    {
        public const int MaxIntentos = 3;

        private readonly Dictionary<string, string> _usuarios;
        private readonly Dictionary<string, int> _intentosFallidos = new();

        public AuthService()
        {
            // Usuarios de demostración (no son credenciales reales).
            _usuarios = new Dictionary<string, string>
            {
                { "cajero1", "Pizza2026" },
                { "admin", "Admin12345" }
            };
        }

        public AuthService(Dictionary<string, string> usuarios)
        {
            _usuarios = usuarios;
        }

        public string IniciarSesion(string usuario, string contrasena)
        {
            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(contrasena))
                return "Error: usuario y contrasena son obligatorios";

            if (contrasena.Length < 8 || contrasena.Length > 20)
                return "Error: la contrasena debe tener entre 8 y 20 caracteres";

            if (EstaBloqueado(usuario))
                return "Error: cuenta bloqueada";

            if (_usuarios.TryGetValue(usuario, out var clave) && clave == contrasena)
            {
                _intentosFallidos[usuario] = 0;
                return "Sesion iniciada";
            }

            _intentosFallidos[usuario] = _intentosFallidos.GetValueOrDefault(usuario) + 1;
            return EstaBloqueado(usuario) ? "Error: cuenta bloqueada" : "Error: credenciales incorrectas";
        }

        public bool EstaBloqueado(string usuario) => _intentosFallidos.GetValueOrDefault(usuario) >= MaxIntentos;
    }
}
