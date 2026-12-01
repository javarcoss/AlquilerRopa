using System.Text.RegularExpressions;

namespace AlquilerRopa.Services;

public static partial class ValidadorPassword
{
    // Contraseña de usuario: alfanumérica, exactamente 8 caracteres.
    public static bool EsPasswordUsuarioValida(string valor) => RegexPasswordUsuario().IsMatch(valor ?? "");

    // Contraseña de confirmación: solo dígitos, exactamente 4.
    public static bool EsPasswordConfirmacionValida(string valor) => RegexPasswordConfirmacion().IsMatch(valor ?? "");

    [GeneratedRegex("^[a-zA-Z0-9]{8}$")]
    private static partial Regex RegexPasswordUsuario();

    [GeneratedRegex("^[0-9]{4}$")]
    private static partial Regex RegexPasswordConfirmacion();
}
