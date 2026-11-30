using TechStore.Consola.Models;

namespace TechStore.Consola.Ef;

public class VentaRepositorioEf : IVentaRepositorio
{
    private readonly string _cs;
    public VentaRepositorioEf(string cadena) => _cs = cadena;

    public int RegistrarVenta(int idCliente, List<(int IdProducto, int Cantidad)> items)
    {
        using var db = TechStoreContext.Crear(_cs);
        using var tx = db.Database.BeginTransaction();
        try
        {
            var venta = new Venta { IdCliente = idCliente, Total = 0 };
            db.Ventas.Add(venta);
            db.SaveChanges();

            decimal total = 0;
            foreach (var (idProd, cant) in items)
            {
                var prod = db.Productos.Find(idProd);
                if (prod == null || prod.Stock < cant)
                    throw new InvalidOperationException($"Stock insuficiente o producto inexistente (Id {idProd}).");
                prod.Stock -= cant;
                db.DetallesVenta.Add(new DetalleVenta
                {
                    IdVenta = venta.IdVenta, IdProducto = idProd, Cantidad = cant, PrecioUnitario = prod.Precio
                });
                total += prod.Precio * cant;
            }
            venta.Total = total;
            db.SaveChanges();
            tx.Commit();
            return venta.IdVenta;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public int ContarVentas() { using var db = TechStoreContext.Crear(_cs); return db.Ventas.Count(); }
}
