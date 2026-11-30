using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using TechStore.Consola.Models;

namespace TechStore.Consola.Ef;

public class TechStoreContext : DbContext
{
    public TechStoreContext(DbContextOptions<TechStoreContext> options) : base(options) { }

    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> DetallesVenta => Set<DetalleVenta>();

    public static TechStoreContext Crear(string cadena) =>
        new(new DbContextOptionsBuilder<TechStoreContext>().UseSqlServer(cadena).Options);

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Categoria>(e =>
        {
            e.ToTable("Categoria"); e.HasKey(x => x.IdCategoria);
            e.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Nombre).IsUnique();
        });
        mb.Entity<Cliente>(e =>
        {
            e.ToTable("Cliente"); e.HasKey(x => x.IdCliente);
            e.Property(x => x.Cedula).HasMaxLength(20).IsRequired();
            e.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.HasIndex(x => x.Cedula).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
        });
        mb.Entity<Producto>(e =>
        {
            e.ToTable("Producto", t =>
            {
                t.HasCheckConstraint("CK_Producto_Precio", "[Precio] > 0");
                t.HasCheckConstraint("CK_Producto_Stock", "[Stock] >= 0");
            });
            e.HasKey(x => x.IdProducto);
            e.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
            e.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
            e.Property(x => x.Precio).HasPrecision(10, 2);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.Categoria).WithMany(c => c.Productos)
             .HasForeignKey(x => x.IdCategoria).OnDelete(DeleteBehavior.Restrict);
        });
        mb.Entity<Venta>(e =>
        {
            e.ToTable("Venta"); e.HasKey(x => x.IdVenta);
            e.Property(x => x.Fecha).HasColumnType("datetime2").HasDefaultValueSql("GETDATE()");
            e.Property(x => x.Total).HasPrecision(12, 2);
            e.HasOne(x => x.Cliente).WithMany(c => c.Ventas)
             .HasForeignKey(x => x.IdCliente).OnDelete(DeleteBehavior.Restrict);
        });
        mb.Entity<DetalleVenta>(e =>
        {
            e.ToTable("DetalleVenta", t => t.HasCheckConstraint("CK_Detalle_Cantidad", "[Cantidad] > 0"));
            e.HasKey(x => x.IdDetalle);
            e.Property(x => x.PrecioUnitario).HasPrecision(10, 2);
            e.HasOne(x => x.Venta).WithMany(v => v.Detalles)
             .HasForeignKey(x => x.IdVenta).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Producto).WithMany()
             .HasForeignKey(x => x.IdProducto).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

// Permite que "dotnet ef migrations add" encuentre la cadena de conexión.
public class TechStoreContextFactory : IDesignTimeDbContextFactory<TechStoreContext>
{
    public TechStoreContext CreateDbContext(string[] args) => TechStoreContext.Crear(Config.CadenaEf);
}
