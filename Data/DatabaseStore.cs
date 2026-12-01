
using AlquilerRopa.Models;
using Microsoft.EntityFrameworkCore;

namespace AlquilerRopa.Data;

public class DatabaseStore<T> where T : class, IEntidadConId
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;

    public DatabaseStore(
        IDbContextFactory<ApplicationDbContext> factory)
    {
        _factory = factory;
    }

    private IQueryable<T> Consultar(ApplicationDbContext context)
    {
        IQueryable<T> consulta = context.Set<T>().AsNoTracking();

        // Cargar también los detalles de cada alquiler.
        if (typeof(T) == typeof(Alquiler))
        {
            consulta = (IQueryable<T>)(object)
                context.Alquileres
                    .Include(a => a.Items)
                    .AsNoTracking();
        }

        return consulta;
    }

    public async Task<List<T>> ObtenerTodosAsync()
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        return await Consultar(context).ToListAsync();
    }

    public async Task<T?> ObtenerPorIdAsync(int id)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        return await Consultar(context)
            .FirstOrDefaultAsync(x =>
                EF.Property<int>(x, "Id") == id);
    }

    public async Task<T> AgregarAsync(T entidad)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        context.Set<T>().Add(entidad);

        await context.SaveChangesAsync();

        return entidad;
    }

    public async Task ActualizarAsync(T entidad)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        context.Set<T>().Update(entidad);

        await context.SaveChangesAsync();
    }

    public async Task EliminarAsync(int id)
    {
        await using var context =
            await _factory.CreateDbContextAsync();

        var entidad = await context.Set<T>().FindAsync(id);

        if (entidad is null)
            return;

        context.Set<T>().Remove(entidad);

        await context.SaveChangesAsync();
    }
}
