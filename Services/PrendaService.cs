using AlquilerRopa.Data;
using AlquilerRopa.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AlquilerRopa.Services;

public class PrendaService
{
    private readonly DatabaseStore<Prenda> _store;
    private readonly IDbContextFactory<ApplicationDbContext> _factory;

        public PrendaService(DatabaseStore<Prenda> store, IDbContextFactory<ApplicationDbContext> factory)
{
    _store = store; _factory = factory;
}

    public Task<List<Prenda>> ObtenerTodasAsync() => _store.ObtenerTodosAsync();

    public Task<Prenda?> ObtenerPorIdAsync(int id) => _store.ObtenerPorIdAsync(id);

    public async Task<List<Prenda>> BuscarAsync(string? texto, int? categoriaId, EstadoPrenda? estado, string? talla)
    {
        var lista = await _store.ObtenerTodosAsync();

        if (!string.IsNullOrWhiteSpace(texto))
        {
            texto = texto.Trim();
            lista = lista.Where(p =>
                p.Nombre.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                p.Codigo.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                p.Tipo.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                p.Color.Contains(texto, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        if (categoriaId.HasValue && categoriaId.Value > 0)
            lista = lista.Where(p => p.CategoriaId == categoriaId.Value).ToList();

        if (estado.HasValue)
            lista = lista.Where(p => p.Estado == estado.Value).ToList();

        if (!string.IsNullOrWhiteSpace(talla))
            lista = lista.Where(p => p.Talla.Equals(talla, StringComparison.OrdinalIgnoreCase)).ToList();

        return lista.OrderBy(p => p.Nombre).ToList();
    }

    public async Task<Prenda> CrearAsync(Prenda prenda)
    {
        prenda.Estado = EstadoPrenda.Disponible;
        prenda.Codigo = await GenerarCodigoAsync();
        prenda.FechaRegistro = DateTime.Now;
        return await _store.AgregarAsync(prenda);
    }

    public async Task ActualizarAsync(Prenda prenda) {
        await using var db = await _factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var actual = await db.Prendas.FindAsync(prenda.Id) ?? throw new InvalidOperationException("La prenda ya no existe.");
        var estado = actual.Estado;
        db.Entry(actual).CurrentValues.SetValues(prenda);
        actual.Estado = estado;
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    public Task EliminarAsync(int id) => _store.EliminarAsync(id);

    public async Task CambiarEstadoAsync(int prendaId, EstadoPrenda nuevoEstado)
    {
        var prenda = await _store.ObtenerPorIdAsync(prendaId);
        if (prenda is null) return;
        prenda.Estado = nuevoEstado;
        await _store.ActualizarAsync(prenda);
    }

    private async Task<string> GenerarCodigoAsync()
    {
        var lista = await _store.ObtenerTodosAsync();
        var siguiente = lista.Count == 0 ? 1 : lista.Max(p => p.Id) + 1;
        return $"PR-{siguiente:D4}";
    }
}
