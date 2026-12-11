using System.Security.Cryptography;

namespace Pizzeria.Core.Services
{
    public record Sesion(string Usuario, string Rol, DateTime Expira);

    // MÓDULO 1: Login de cajeros y administradores.
    //
    // Reglas:
    //  - usuario y contraseña no pueden estar vacíos.
    //  - la contraseña debe tener entre 8 y 20 caracteres.
    //  - después de 3 intentos fallidos seguidos, la cuenta se bloquea.
    //  - al iniciar sesión se entrega un token que vence a las 8 horas (un turno).
    //  - roles: "admin" (todo) y "cajero" (no puede modificar el menú).
    public class AuthService
    {
        public const int MaxIntentos = 3;
        public static readonly TimeSpan DuracionSesion = TimeSpan.FromHours(8);

        private readonly Dictionary<string, (string Clave, string Rol)> _usuarios;
        private readonly Dictionary<string, int> _intentosFallidos = new();
        private readonly Dictionary<string, Sesion> _sesiones = new();
        private readonly Func<DateTime> _ahora;
        private readonly object _lock = new();

        public AuthService() : this(() => DateTime.Now) { }

        // Permite fijar la hora en las pruebas para probar el vencimiento de la sesión.
        public AuthService(Func<DateTime> reloj)
        {
            // Usuarios de demostración (no son credenciales reales).
            _usuarios = new Dictionary<string, (string, string)>
            {
                { "cajero1", ("Pizza2026", "cajero") },
                { "admin", ("Admin12345", "admin") }
            };
            _ahora = reloj;
        }

        public AuthService(Dictionary<string, string> usuarios)
        {
            _usuarios = usuarios.ToDictionary(u => u.Key, u => (u.Value, "cajero"));
            _ahora = () => DateTime.Now;
        }

        public string IniciarSesion(string usuario, string contrasena)
        {
            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(contrasena))
                return "Error: usuario y contrasena son obligatorios";

            if (contrasena.Length < 8 || contrasena.Length > 20)
                return "Error: la contrasena debe tener entre 8 y 20 caracteres";

            lock (_lock)
            {
                if (EstaBloqueado(usuario))
                    return "Error: cuenta bloqueada";

                if (_usuarios.TryGetValue(usuario, out var datos) && datos.Clave == contrasena)
                {
                    _intentosFallidos[usuario] = 0;
                    return "Sesion iniciada";
                }

                _intentosFallidos[usuario] = _intentosFallidos.GetValueOrDefault(usuario) + 1;
                return EstaBloqueado(usuario) ? "Error: cuenta bloqueada" : "Error: credenciales incorrectas";
            }
        }

        // Igual que IniciarSesion, pero si es correcto devuelve también el token de la sesión.
        public (string Mensaje, string? Token, string? Rol) Login(string usuario, string contrasena)
        {
            var mensaje = IniciarSesion(usuario, contrasena);
            if (mensaje != "Sesion iniciada")
                return (mensaje, null, null);

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var rol = _usuarios[usuario].Rol;
            lock (_lock)
            {
                _sesiones[token] = new Sesion(usuario, rol, _ahora() + DuracionSesion);
            }
            return (mensaje, token, rol);
        }

        public Sesion? ObtenerSesion(string? token)
        {
            if (string.IsNullOrEmpty(token))
                return null;

            lock (_lock)
            {
                if (!_sesiones.TryGetValue(token, out var sesion))
                    return null;

                if (sesion.Expira <= _ahora())
                {
                    _sesiones.Remove(token);
                    return null;
                }

                return sesion;
            }
        }

        public bool CerrarSesion(string token)
        {
            lock (_lock)
            {
                return _sesiones.Remove(token);
            }
        }

        public bool EstaBloqueado(string usuario) => _intentosFallidos.GetValueOrDefault(usuario) >= MaxIntentos;

        // El administrador puede desbloquear a un cajero.
        public string Desbloquear(string usuario)
        {
            lock (_lock)
            {
                if (!_usuarios.ContainsKey(usuario))
                    return "Error: usuario no existe";

                _intentosFallidos[usuario] = 0;
                return "Cuenta desbloqueada";
            }
        }
    }
}
