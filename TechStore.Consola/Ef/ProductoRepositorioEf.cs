using Microsoft.EntityFrameworkCore;
using TechStore.Consola.Models;

namespace TechStore.Consola.Ef;

public class ProductoRepositorioEf : IProductoRepositorio
{
    private readonly string _cs;
    public ProductoRepositorioEf(string cadena) => _cs = cadena;
    private TechStoreContext Ctx() => TechStoreContext.Crear(_cs);

    public List<Producto> ObtenerTodos() { using var db = Ctx(); return db.Productos.ToList(); }

    public List<Producto> ObtenerTodosSinSeguimiento() { using var db = Ctx(); return db.Productos.AsNoTracking().ToList(); }

    public List<Producto> ObtenerTop(int n) { using var db = Ctx(); return db.Productos.OrderBy(p => p.IdProducto).Take(n).ToList(); }

    public List<Producto> ObtenerTopSinSeguimiento(int n)
    { using var db = Ctx(); return db.Productos.AsNoTracking().OrderBy(p => p.IdProducto).Take(n).ToList(); }

    public Producto? ObtenerPorId(int id) { using var db = Ctx(); return db.Productos.Find(id); }

    public List<Producto> Buscar(string texto, int? idCategoria)
    {
        using var db = Ctx();
        var q = db.Productos.AsNoTracking().Where(p => p.Nombre.Contains(texto));
        if (idCategoria.HasValue) q = q.Where(p => p.IdCategoria == idCategoria.Value);
        return q.ToList();
    }

    public int Agregar(Producto producto)
    {
        using var db = Ctx();
        db.Productos.Add(producto);
        db.SaveChanges();
        return producto.IdProducto;
    }

    // Extra: inserción en bloque (EF agrupa los INSERT en lotes)
    public void AgregarEnBloque(List<Producto> productos)
    {
        using var db = Ctx();
        db.Productos.AddRange(productos);
        db.SaveChanges();
    }

    public bool Actualizar(Producto p)
    {
        using var db = Ctx();
        var actual = db.Productos.Find(p.IdProducto);
        if (actual == null) return false;
        actual.Codigo = p.Codigo; actual.Nombre = p.Nombre; actual.Precio = p.Precio;
        actual.Stock = p.Stock; actual.IdCategoria = p.IdCategoria;
        db.SaveChanges();
        return true;
    }

    public bool Eliminar(int id)
    {
        using var db = Ctx();
        if (db.DetallesVenta.Any(d => d.IdProducto == id))
        {
            Console.WriteLine($"No se puede eliminar el producto {id}: tiene ventas asociadas.");
            return false;
        }
        var p = db.Productos.Find(id);
        if (p == null) return false;
        db.Productos.Remove(p);
        db.SaveChanges();
        return true;
    }

    // Versión 1: cargando y modificando las entidades
    public int AjustarPrecios(int idCategoria, decimal porcentaje)
    {
        using var db = Ctx();
        var f = 1 + porcentaje / 100m;
        var lista = db.Productos.Where(p => p.IdCategoria == idCategoria).ToList();
        foreach (var p in lista) p.Precio = Math.Round(p.Precio * f, 2);
        return db.SaveChanges();
    }

    // Versión 2: ExecuteUpdate (un solo UPDATE en el servidor)
    public int AjustarPreciosExecuteUpdate(int idCategoria, decimal porcentaje)
    {
        using var db = Ctx();
        var f = 1 + porcentaje / 100m;
        return db.Productos.Where(p => p.IdCategoria == idCategoria)
                 .ExecuteUpdate(s => s.SetProperty(p => p.Precio, p => Math.Round(p.Precio * f, 2)));
    }

    private static IQueryable<ReporteCategoria> ConsultaReporte(TechStoreContext db, DateTime desde, DateTime hasta) =>
        db.DetallesVenta
          .Where(d => d.Venta!.Fecha >= desde && d.Venta.Fecha <= hasta)
          .GroupBy(d => d.Producto!.Categoria!.Nombre)
          .Select(g => new ReporteCategoria
          {
              Categoria = g.Key,
              UnidadesVendidas = g.Sum(x => x.Cantidad),
              TotalVendido = g.Sum(x => x.Cantidad * x.PrecioUnitario)
          })
          .OrderBy(r => r.Categoria);

    public List<ReporteCategoria> ReporteVentasPorCategoria(DateTime desde, DateTime hasta)
    { using var db = Ctx(); return ConsultaReporte(db, desde, hasta).ToList(); }

    // Para incluir en el informe el SQL que genera EF
    public string ReporteSql(DateTime desde, DateTime hasta)
    { using var db = Ctx(); return ConsultaReporte(db, desde, hasta).ToQueryString(); }
}
