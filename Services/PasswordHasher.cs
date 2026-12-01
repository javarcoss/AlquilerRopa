using System.Security.Cryptography;

namespace AlquilerRopa.Services;

// Genera y verifica hashes de contraseñas usando PBKDF2 (incluido en .NET, sin paquetes externos).
public static class PasswordHasher
{
    private const int TamanoSalt = 16;
    private const int TamanoHash = 32;
    private const int Iteraciones = 100_000;

    public static (string hash, string salt) Crear(string valorPlano)
    {
        var saltBytes = RandomNumberGenerator.GetBytes(TamanoSalt);
        var hashBytes = Rfc2898DeriveBytes.Pbkdf2(valorPlano, saltBytes, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);
        return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
    }

    public static bool Verificar(string valorPlano, string hashGuardado, string saltGuardado)
    {
        if (string.IsNullOrEmpty(hashGuardado) || string.IsNullOrEmpty(saltGuardado)) return false;
        var saltBytes = Convert.FromBase64String(saltGuardado);
        var hashCalculado = Rfc2898DeriveBytes.Pbkdf2(valorPlano, saltBytes, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);
        var hashGuardadoBytes = Convert.FromBase64String(hashGuardado);
        return CryptographicOperations.FixedTimeEquals(hashCalculado, hashGuardadoBytes);
    }
}
