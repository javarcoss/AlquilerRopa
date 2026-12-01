using AlquilerRopa.Models;
using AlquilerRopa.Services;

namespace AlquilerRopa.Data;

// Se ejecuta una sola vez al iniciar la aplicación: si no existe ningún usuario,
// crea un usuario administrador inicial y algunas categorías de ejemplo.
public static class SembradorInicial
{
    public const string UsuarioPorDefecto = "admin";

    public static async Task EjecutarAsync(IServiceProvider servicios)
    {
        using var alcance = servicios.CreateScope();
        var usuarioService = alcance.ServiceProvider.GetRequiredService<UsuarioService>();
        var categoriaService = alcance.ServiceProvider.GetRequiredService<CategoriaService>();

        var admin = await usuarioService.ObtenerPorNombreAsync(UsuarioPorDefecto);
        if (admin is null)
        {
            var configuration = alcance.ServiceProvider.GetRequiredService<IConfiguration>();
            var password = configuration["AdminInicial:Password"];
            var confirmacion = configuration["AdminInicial:CodigoConfirmacion"];
            if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(confirmacion))
                throw new InvalidOperationException("Configura AdminInicial__Password y AdminInicial__CodigoConfirmacion para crear el administrador.");

            await usuarioService.CrearAsync(
                nombreUsuario: UsuarioPorDefecto,
                nombreCompleto: "Administrador",
                email: "admin@tunegocio.com",
                password: password,
                confirmacion: confirmacion);
        }

        var categorias = await categoriaService.ObtenerTodasAsync();
        if (categorias.Count == 0)
        {
            string[] categoriasIniciales =
            {
                "Camisas", "Pantalones", "Zapatos", "Vestidos de matrimonio", "Vestidos de quinceañero", "Trajes"
            };

            foreach (var nombre in categoriasIniciales)
            {
                await categoriaService.CrearAsync(nombre);
            }
        }
    }
}
