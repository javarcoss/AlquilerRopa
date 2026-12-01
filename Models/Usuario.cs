using AlquilerRopa.Data;

namespace AlquilerRopa.Models;

public class Usuario : IEntidadConId
{
    public int Id { get; set; }
    public string NombreUsuario { get; set; } = "";
    public string NombreCompleto { get; set; } = "";
    public string Email { get; set; } = "";

    // Contraseña de usuario: alfanumérica, 8 caracteres (para iniciar sesión)
    public string PasswordHash { get; set; } = "";
    public string PasswordSalt { get; set; } = "";

    // Contraseña de confirmación: numérica, 4 dígitos (para acciones sensibles)
    public string ConfirmacionHash { get; set; } = "";
    public string ConfirmacionSalt { get; set; } = "";
}
