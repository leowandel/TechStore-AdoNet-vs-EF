using System.Data;
using Microsoft.Data.SqlClient;

namespace TechStore.Consola.Ado;

public class VentaRepositorioAdo : IVentaRepositorio
{
    private readonly string _cs;
    public VentaRepositorioAdo(string cadena) => _cs = cadena;

    public int RegistrarVenta(int idCliente, List<(int IdProducto, int Cantidad)> items)
    {
        using var cn = new SqlConnection(_cs); cn.Open();
        using var tx = cn.BeginTransaction();
        try
        {
            int idVenta;
            using (var c = new SqlCommand("INSERT INTO Venta (IdCliente, Total) OUTPUT INSERTED.IdVenta VALUES (@cli, 0)", cn, tx))
            {
                c.Parameters.Add("@cli", SqlDbType.Int).Value = idCliente;
                idVenta = (int)c.ExecuteScalar()!;
            }

            decimal total = 0;
            foreach (var (idProd, cant) in items)
            {
                // Verifica y descuenta el stock en una sola sentencia atómica.
                decimal precio;
                using (var c = new SqlCommand(
                    "UPDATE Producto SET Stock = Stock - @cant OUTPUT INSERTED.Precio " +
                    "WHERE IdProducto = @id AND Stock >= @cant", cn, tx))
                {
                    c.Parameters.Add("@cant", SqlDbType.Int).Value = cant;
                    c.Parameters.Add("@id", SqlDbType.Int).Value = idProd;
                    var r = c.ExecuteScalar();
                    if (r == null)
                        throw new InvalidOperationException($"Stock insuficiente o producto inexistente (Id {idProd}).");
                    precio = (decimal)r;
                }

                using (var c = new SqlCommand(
                    "INSERT INTO DetalleVenta (IdVenta, IdProducto, Cantidad, PrecioUnitario) VALUES (@v, @p, @c, @pu)", cn, tx))
                {
                    c.Parameters.Add("@v", SqlDbType.Int).Value = idVenta;
                    c.Parameters.Add("@p", SqlDbType.Int).Value = idProd;
                    c.Parameters.Add("@c", SqlDbType.Int).Value = cant;
                    var pu = c.Parameters.Add("@pu", SqlDbType.Decimal); pu.Precision = 10; pu.Scale = 2; pu.Value = precio;
                    c.ExecuteNonQuery();
                }
                total += precio * cant;
            }

            using (var c = new SqlCommand("UPDATE Venta SET Total = @t WHERE IdVenta = @v", cn, tx))
            {
                var t = c.Parameters.Add("@t", SqlDbType.Decimal); t.Precision = 12; t.Scale = 2; t.Value = total;
                c.Parameters.Add("@v", SqlDbType.Int).Value = idVenta;
                c.ExecuteNonQuery();
            }
            tx.Commit();
            return idVenta;
        }
        catch
        {
            tx.Rollback();   // ante cualquier fallo no se guarda nada
            throw;
        }
    }

    public int ContarVentas()
    {
        using var cn = new SqlConnection(_cs); cn.Open();
        using var cmd = new SqlCommand("SELECT COUNT(*) FROM Venta", cn);
        return (int)cmd.ExecuteScalar()!;
    }
}
