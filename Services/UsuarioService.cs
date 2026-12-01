using AlquilerRopa.Data;
using AlquilerRopa.Models;

namespace AlquilerRopa.Services;

public class UsuarioService
{
    private readonly DatabaseStore<Usuario> _store;

    public UsuarioService(DatabaseStore<Usuario> store)
    {
        _store = store;
    }

    public async Task<Usuario?> ValidarLoginAsync(string nombreUsuario, string password)
    {
        var usuarios = await _store.ObtenerTodosAsync();
        var usuario = usuarios.FirstOrDefault(u =>
            u.NombreUsuario.Equals(nombreUsuario, StringComparison.OrdinalIgnoreCase));

        if (usuario is null) return null;
        return PasswordHasher.Verificar(password, usuario.PasswordHash, usuario.PasswordSalt) ? usuario : null;
    }

    // Verifica la contraseña de confirmación (4 dígitos) de un usuario, usada para
    // finalizar un alquiler, eliminar un alquiler o crear/guardar una prenda.
    public async Task<bool> ValidarConfirmacionAsync(int usuarioId, string codigoConfirmacion)
    {
        var usuario = await _store.ObtenerPorIdAsync(usuarioId);
        if (usuario is null) return false;
        return PasswordHasher.Verificar(codigoConfirmacion, usuario.ConfirmacionHash, usuario.ConfirmacionSalt);
    }

    public Task<Usuario?> ObtenerPorIdAsync(int id) => _store.ObtenerPorIdAsync(id);

    public async Task<Usuario?> ObtenerPorNombreAsync(string nombreUsuario)
    {
        var usuarios = await _store.ObtenerTodosAsync();
        return usuarios.FirstOrDefault(u => u.NombreUsuario.Equals(nombreUsuario, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<Usuario> CrearAsync(string nombreUsuario, string nombreCompleto, string email, string password, string confirmacion)
    {
        var (hashPass, saltPass) = PasswordHasher.Crear(password);
        var (hashConf, saltConf) = PasswordHasher.Crear(confirmacion);

        var usuario = new Usuario
        {
            NombreUsuario = nombreUsuario,
            NombreCompleto = nombreCompleto,
            Email = email,
            PasswordHash = hashPass,
            PasswordSalt = saltPass,
            ConfirmacionHash = hashConf,
            ConfirmacionSalt = saltConf
        };

        return await _store.AgregarAsync(usuario);
    }

    // Editar perfil exige AMBAS contraseñas (usuario y confirmación) para autorizar el cambio.
    public async Task<(bool ok, string mensaje)> ActualizarPerfilAsync(
        int id, string nombreCompleto, string email,
        string passwordActual, string confirmacionActual,
        string? nuevaPassword, string? nuevaConfirmacion)
    {
        var usuario = await _store.ObtenerPorIdAsync(id);
        if (usuario is null) return (false, "Usuario no encontrado.");

        if (!PasswordHasher.Verificar(passwordActual, usuario.PasswordHash, usuario.PasswordSalt))
            return (false, "La contraseña de usuario actual es incorrecta.");

        if (!PasswordHasher.Verificar(confirmacionActual, usuario.ConfirmacionHash, usuario.ConfirmacionSalt))
            return (false, "La contraseña de confirmación actual es incorrecta.");

        if (!string.IsNullOrWhiteSpace(nuevaPassword))
        {
            if (!ValidadorPassword.EsPasswordUsuarioValida(nuevaPassword))
                return (false, "La nueva contraseña de usuario debe ser alfanumérica de 8 caracteres.");
            var (hash, salt) = PasswordHasher.Crear(nuevaPassword);
            usuario.PasswordHash = hash;
            usuario.PasswordSalt = salt;
        }

        if (!string.IsNullOrWhiteSpace(nuevaConfirmacion))
        {
            if (!ValidadorPassword.EsPasswordConfirmacionValida(nuevaConfirmacion))
                return (false, "La nueva contraseña de confirmación debe ser numérica de 4 dígitos.");
            var (hash, salt) = PasswordHasher.Crear(nuevaConfirmacion);
            usuario.ConfirmacionHash = hash;
            usuario.ConfirmacionSalt = salt;
        }

        usuario.NombreCompleto = nombreCompleto;
        usuario.Email = email;

        await _store.ActualizarAsync(usuario);
        return (true, "Perfil actualizado correctamente.");
    }
}
