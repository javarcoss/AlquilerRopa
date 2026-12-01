using AlquilerRopa.Data;
using AlquilerRopa.Models;

namespace AlquilerRopa.Services;

public class CategoriaService
{
    private readonly DatabaseStore<Categoria> _store;

    public CategoriaService(DatabaseStore<Categoria> store)
    {
        _store = store;
    }

    public Task<List<Categoria>> ObtenerTodasAsync() => _store.ObtenerTodosAsync();

    public async Task<(bool ok, string mensaje)> CrearAsync(string nombre)
    {
        nombre = (nombre ?? "").Trim();
        if (string.IsNullOrWhiteSpace(nombre)) return (false, "El nombre de la categoría no puede estar vacío.");

        var existentes = await _store.ObtenerTodosAsync();
        if (existentes.Any(c => c.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
            return (false, "Ya existe una categoría con ese nombre.");

        await _store.AgregarAsync(new Categoria { Nombre = nombre });
        return (true, "Categoría creada.");
    }

    public Task EliminarAsync(int id) => _store.EliminarAsync(id);
}
