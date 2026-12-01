using AlquilerRopa.Data;
using AlquilerRopa.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AlquilerRopa.Services;

public class AlquilerService
{
    private readonly DatabaseStore<Alquiler> _store;
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private static readonly SemaphoreSlim Gate = new(1, 1);
    public AlquilerService(DatabaseStore<Alquiler> store, IDbContextFactory<ApplicationDbContext> factory)
    { _store = store; _factory = factory; }
    public Task<List<Alquiler>> ObtenerTodosAsync() => _store.ObtenerTodosAsync();
    public Task<Alquiler?> ObtenerPorIdAsync(int id) => _store.ObtenerPorIdAsync(id);
    public async Task<List<Alquiler>> ObtenerActivosOrdenadosPorVencimientoAsync() => (await ObtenerTodosAsync()).Where(a => a.Estado == EstadoAlquiler.Activo || a.Estado == EstadoAlquiler.Vencido).OrderBy(a => a.FechaDevolucionPactada).ToList();
    public async Task<List<Alquiler>> ObtenerReservasAsync() => (await ObtenerTodosAsync()).Where(a => a.Estado == EstadoAlquiler.Reservado).OrderBy(a => a.FechaAlquiler).ToList();

    private static bool Activo(Alquiler a) => a.Estado == EstadoAlquiler.Activo || a.Estado == EstadoAlquiler.Vencido;
    private static bool Bloquea(Alquiler a, DateTime inicio, DateTime fin) =>
        (a.Estado == EstadoAlquiler.Reservado || Activo(a)) &&
        a.FechaAlquiler.Date <= fin.Date &&
        (a.FechaDevolucionPactada.Date >= inicio.Date || (Activo(a) && a.FechaDevolucionPactada.Date < DateTime.Today));
    private static bool Disponible(Prenda p, List<Alquiler> lista, DateTime inicio, DateTime fin, int excluir = 0) =>
        (p.Estado == EstadoPrenda.Disponible || p.Estado == EstadoPrenda.Alquilada) &&
        (p.Estado != EstadoPrenda.Alquilada || (inicio.Date > DateTime.Today && lista.Any(a => Activo(a) && a.Items.Any(i => i.PrendaId == p.Id)))) &&
        !lista.Any(a => a.Id != excluir && Bloquea(a, inicio, fin) && a.Items.Any(i => i.PrendaId == p.Id));
    public async Task<List<Prenda>> ConsultarDisponiblesAsync(DateTime inicio, DateTime fin)
    {
        if (inicio.Date < DateTime.Today || fin.Date < inicio.Date) throw new InvalidOperationException("Selecciona fechas válidas desde hoy.");
        await using var db = await _factory.CreateDbContextAsync();
        var lista = await db.Alquileres.Include(a => a.Items).AsNoTracking().ToListAsync();
        return (await db.Prendas.AsNoTracking().ToListAsync()).Where(p => Disponible(p, lista, inicio, fin)).OrderBy(p => p.Nombre).ToList();
    }
    private async Task<T> Transaccion<T>(Func<ApplicationDbContext, Task<T>> accion)
    {
        await Gate.WaitAsync();
        try {
            await using var db = await _factory.CreateDbContextAsync();
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var resultado = await accion(db);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return resultado;
        } finally { Gate.Release(); }
    }
    public Task<Alquiler> CrearAsync(Alquiler alquiler, string usuarioRegistro) => CrearInterno(alquiler, usuarioRegistro, false);
    public Task<Alquiler> ReservarAsync(Alquiler alquiler, string usuarioRegistro) => CrearInterno(alquiler, usuarioRegistro, true);
    private Task<Alquiler> CrearInterno(Alquiler a, string usuario, bool reserva) => Transaccion(async db => {
        var inicio = reserva ? a.FechaAlquiler.Date : DateTime.Today;
        var fin = a.FechaDevolucionPactada.Date;
        if (inicio < DateTime.Today || fin < inicio || string.IsNullOrWhiteSpace(a.ClienteNombre) || a.Items.Count == 0 || a.Items.Select(i => i.PrendaId).Distinct().Count() != a.Items.Count || a.MontoTotal < 0 || a.Abono < 0 || a.Abono > a.MontoTotal)
            throw new InvalidOperationException("Revisa las fechas, los datos del cliente, las prendas y los valores.");
        var lista = await db.Alquileres.Include(x => x.Items).ToListAsync();
        var ids = a.Items.Select(i => i.PrendaId).ToList();
        var prendas = await db.Prendas.Where(p => ids.Contains(p.Id)).ToListAsync();
        if (prendas.Count != ids.Count || prendas.Any(p => !Disponible(p, lista, inicio, fin))) throw new InvalidOperationException("Una o más prendas ya no están disponibles para esas fechas. Consulta nuevamente.");
        var nuevo = new Alquiler { ClienteNombre = a.ClienteNombre, ClienteDocumento = a.ClienteDocumento, ClienteTelefono = a.ClienteTelefono, ClienteDireccion = a.ClienteDireccion, MontoTotal = a.MontoTotal, Abono = a.Abono, Notas = a.Notas, FechaAlquiler = reserva ? inicio : DateTime.Now, FechaDevolucionPactada = fin, UsuarioRegistro = usuario, Estado = reserva ? EstadoAlquiler.Reservado : EstadoAlquiler.Activo };
        foreach (var p in prendas) { nuevo.Items.Add(new ItemAlquiler { PrendaId = p.Id, Codigo = p.Codigo, NombrePrenda = p.Nombre, Precio = p.PrecioAlquiler }); if (!reserva) p.Estado = EstadoPrenda.Alquilada; }
        db.Alquileres.Add(nuevo);
        if (nuevo.Abono > 0) {
            await db.SaveChangesAsync();
            db.Pagos.Add(new Pago { AlquilerId = nuevo.Id, Monto = nuevo.Abono, Fecha = DateTime.Now, Metodo = "No especificado", Usuario = usuario });
        }
        return nuevo;
    });
    public Task<bool> RegistrarPagoAsync(int id, decimal monto, string metodo, string usuario) => Transaccion(async db => {
        var a = await db.Alquileres.FindAsync(id);
        if (a is null || a.Estado == EstadoAlquiler.Cancelado) throw new InvalidOperationException("La operación no admite pagos.");
        if (monto <= 0 || monto != decimal.Round(monto, 2) || monto > a.MontoTotal - a.Abono) throw new InvalidOperationException("El pago debe ser positivo y no superar el saldo pendiente.");
        if (metodo is not ("Efectivo" or "Transferencia" or "Tarjeta" or "Otro")) throw new InvalidOperationException("Selecciona un método válido.");
        db.Pagos.Add(new Pago { AlquilerId = id, Monto = monto, Metodo = metodo, Fecha = DateTime.Now, Usuario = usuario });
        a.Abono += monto;
        return true;
    });
    public async Task<List<Pago>> ObtenerPagosAsync() {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Pagos.AsNoTracking().OrderByDescending(p => p.Fecha).ToListAsync();
    }
    public Task<bool> EntregarReservaAsync(int id) => Transaccion(async db => {
        var lista = await db.Alquileres.Include(a => a.Items).ToListAsync();
        var a = lista.FirstOrDefault(x => x.Id == id && x.Estado == EstadoAlquiler.Reservado);
        if (a is null) return false;
        if (DateTime.Today != a.FechaAlquiler.Date) throw new InvalidOperationException("La entrega debe realizarse el día reservado. Cancela y registra otra reserva si cambian las fechas.");
        var ids = a.Items.Select(i => i.PrendaId).ToList();
        var prendas = await db.Prendas.Where(p => ids.Contains(p.Id)).ToListAsync();
        if (prendas.Count != ids.Count || prendas.Any(p => !Disponible(p, lista, DateTime.Today, a.FechaDevolucionPactada, id))) throw new InvalidOperationException("Hay prendas que todavía no se pueden entregar.");
        foreach (var p in prendas) p.Estado = EstadoPrenda.Alquilada;
        a.Estado = EstadoAlquiler.Activo; a.FechaAlquiler = DateTime.Now; return true;
    });
    public Task<bool> CancelarReservaAsync(int id) => Transaccion(async db => { var a = await db.Alquileres.FindAsync(id); if (a is null || a.Estado != EstadoAlquiler.Reservado) return false; a.Estado = EstadoAlquiler.Cancelado; return true; });
    public static bool EsMantenimiento(EstadoPrenda estado) => estado is EstadoPrenda.Mantenimiento or EstadoPrenda.Limpieza or EstadoPrenda.Reparacion;
    public Task<bool> CambiarMantenimientoAsync(int id, EstadoPrenda destino) => Transaccion(async db => {
        if (destino != EstadoPrenda.Disponible && !EsMantenimiento(destino)) throw new InvalidOperationException("Estado inválido.");
        var p = await db.Prendas.FindAsync(id);
        if (p is null || p.Estado == EstadoPrenda.Alquilada || await db.Alquileres.AnyAsync(a => (a.Estado == EstadoAlquiler.Activo || a.Estado == EstadoAlquiler.Vencido) && a.Items.Any(i => i.PrendaId == id))) throw new InvalidOperationException("La prenda no existe o sigue alquilada.");
        p.Estado = destino; return true;
    });
    public Task<bool> MarcarDevueltaAsync(int id) => MarcarDevueltaAsync(id, null);
    public Task<bool> MarcarDevueltaAsync(int id, Dictionary<int, EstadoPrenda>? condiciones) => Transaccion(async db => {
        var a = await db.Alquileres.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (a is null || !Activo(a)) return false;
        a.Estado = EstadoAlquiler.Devuelto; a.FechaDevolucionReal = DateTime.Now;
        var ids = a.Items.Select(i => i.PrendaId).ToList();
        var prendas = await db.Prendas.Where(p => ids.Contains(p.Id)).ToListAsync();
        if (prendas.Count != ids.Distinct().Count() || prendas.Any(p => p.Estado != EstadoPrenda.Alquilada)) throw new InvalidOperationException("Revisa el estado de las prendas antes de devolver.");
        foreach (var p in prendas) {
            var destino = condiciones is null ? EstadoPrenda.Disponible : condiciones.TryGetValue(p.Id, out var estado) ? estado : throw new InvalidOperationException("Falta indicar el estado de una prenda.");
            if (destino != EstadoPrenda.Disponible && !EsMantenimiento(destino)) throw new InvalidOperationException("Estado de devolución inválido.");
            p.Estado = destino;
        }
        return true;
    });
    public async Task EliminarAsync(int id) { await Transaccion(async db => {
        var a = await db.Alquileres.FindAsync(id);
        if (a is null) return false;
        if (Activo(a)) throw new InvalidOperationException("Registra la devolución física antes de cerrar un alquiler activo.");
        if (a.Estado != EstadoAlquiler.Reservado) return false;
        a.Estado = EstadoAlquiler.Cancelado; return true;
    }); }
}
