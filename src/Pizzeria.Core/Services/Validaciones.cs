using System.Text.RegularExpressions;

namespace Pizzeria.Core.Services
{
    // Reglas de formato que comparten varios módulos.
    public static class Validaciones
    {
        // Celular peruano: 9 dígitos y empieza con 9.
        public static bool TelefonoValido(string? telefono) =>
            telefono != null && Regex.IsMatch(telefono, "^9[0-9]{8}$");

        public static bool LongitudEntre(string? texto, int min, int max)
        {
            var limpio = texto?.Trim() ?? "";
            return limpio.Length >= min && limpio.Length <= max;
        }
    }
}
