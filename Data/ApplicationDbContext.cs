using AlquilerRopa.Models;
using Microsoft.EntityFrameworkCore;

namespace AlquilerRopa.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Prenda> Prendas => Set<Prenda>();
    public DbSet<Alquiler> Alquileres => Set<Alquiler>();
    public DbSet<ItemAlquiler> ItemsAlquiler => Set<ItemAlquiler>();

    public DbSet<Pago> Pagos => Set<Pago>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Pago>(entity =>
        {
            entity.ToTable("pagos");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Monto).HasPrecision(12, 2);
            entity.Property(p => p.Metodo).HasMaxLength(50);
            entity.Property(p => p.Usuario).HasMaxLength(150);
            entity.HasOne<Alquiler>().WithMany().HasForeignKey(p => p.AlquilerId).OnDelete(DeleteBehavior.Restrict);
        });

        // Usuarios
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("usuarios");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.NombreUsuario)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(u => u.NombreUsuario)
                .IsUnique();
        });

        // Categorías
        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.ToTable("categorias");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.HasIndex(c => c.Nombre)
                .IsUnique();
        });

        // Prendas
        modelBuilder.Entity<Prenda>(entity =>
        {
            entity.ToTable("prendas");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Codigo)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(p => p.Codigo)
                .IsUnique();

            entity.Property(p => p.PrecioAlquiler)
                .HasPrecision(12, 2);

            entity.HasOne<Categoria>()
                .WithMany()
                .HasForeignKey(p => p.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Alquileres
        modelBuilder.Entity<Alquiler>(entity =>
        {
            entity.ToTable("alquileres");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.MontoTotal)
                .HasPrecision(12, 2);

            entity.Property(a => a.Abono)
                .HasPrecision(12, 2);

            entity.Ignore(a => a.DiasRestantes);

            entity.HasMany(a => a.Items)
                .WithOne()
                .HasForeignKey(i => i.AlquilerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Detalles de alquiler
        modelBuilder.Entity<ItemAlquiler>(entity =>
        {
            entity.ToTable("items_alquiler");
            entity.HasKey(i => i.Id);

            entity.Property(i => i.Precio)
                .HasPrecision(12, 2);

            entity.HasOne<Prenda>()
                .WithMany()
                .HasForeignKey(i => i.PrendaId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
