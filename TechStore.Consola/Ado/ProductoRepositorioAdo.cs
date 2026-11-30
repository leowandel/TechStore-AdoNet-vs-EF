using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;
using TechStore.Consola.Models;

namespace TechStore.Consola.Ado;

public class ProductoRepositorioAdo : IProductoRepositorio
{
    private readonly string _cs;
    public ProductoRepositorioAdo(string cadena) => _cs = cadena;

    private const string Cols = "IdProducto, Codigo, Nombre, Precio, Stock, IdCategoria";

    private static Producto Leer(SqlDataReader r) => new()
    {
        IdProducto = r.GetInt32(0), Codigo = r.GetString(1), Nombre = r.GetString(2),
        Precio = r.GetDecimal(3), Stock = r.GetInt32(4), IdCategoria = r.GetInt32(5)
    };

    private static List<Producto> Consultar(SqlCommand cmd)
    {
        var lista = new List<Producto>();
        using var r = cmd.ExecuteReader();
        while (r.Read()) lista.Add(Leer(r));
        return lista;
    }

    public List<Producto> ObtenerTodos()
    {
        using var cn = new SqlConnection(_cs); cn.Open();
        using var cmd = new SqlCommand($"SELECT {Cols} FROM Producto", cn);
        return Consultar(cmd);
    }

    public List<Producto> ObtenerTop(int cantidad)
    {
        using var cn = new SqlConnection(_cs); cn.Open();
        using var cmd = new SqlCommand($"SELECT TOP (@n) {Cols} FROM Producto ORDER BY IdProducto", cn);
        cmd.Parameters.Add("@n", SqlDbType.Int).Value = cantidad;
        return Consultar(cmd);
    }

    public Producto? ObtenerPorId(int id)
    {
        using var cn = new SqlConnection(_cs); cn.Open();
        using var cmd = new SqlCommand($"SELECT {Cols} FROM Producto WHERE IdProducto = @id", cn);
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
        return Consultar(cmd).FirstOrDefault();
    }

    public List<Producto> Buscar(string texto, int? idCategoria)
    {
        // El SQL se arma por partes FIJAS (nunca con texto del usuario); los valores van en parámetros.
        var sql = new StringBuilder($"SELECT {Cols} FROM Producto WHERE Nombre LIKE @texto");
        if (idCategoria.HasValue) sql.Append(" AND IdCategoria = @cat");
        using var cn = new SqlConnection(_cs); cn.Open();
        using var cmd = new SqlCommand(sql.ToString(), cn);
        cmd.Parameters.Add("@texto", SqlDbType.NVarChar, 150).Value = "%" + texto + "%";
        if (idCategoria.HasValue) cmd.Parameters.Add("@cat", SqlDbType.Int).Value = idCategoria.Value;
        return Consultar(cmd);
    }

    public int Agregar(Producto p)
    {
        using var cn = new SqlConnection(_cs); cn.Open();
        using var cmd = new SqlCommand(
            "INSERT INTO Producto (Codigo, Nombre, Precio, Stock, IdCategoria) " +
            "OUTPUT INSERTED.IdProducto VALUES (@cod, @nom, @pre, @stk, @cat)", cn);
        cmd.Parameters.Add("@cod", SqlDbType.NVarChar, 30).Value = p.Codigo;
        cmd.Parameters.Add("@nom", SqlDbType.NVarChar, 150).Value = p.Nombre;
        var pre = cmd.Parameters.Add("@pre", SqlDbType.Decimal); pre.Precision = 10; pre.Scale = 2; pre.Value = p.Precio;
        cmd.Parameters.Add("@stk", SqlDbType.Int).Value = p.Stock;
        cmd.Parameters.Add("@cat", SqlDbType.Int).Value = p.IdCategoria;
        p.IdProducto = (int)cmd.ExecuteScalar()!;
        return p.IdProducto;
    }

    // Extra: inserción en bloque con SqlBulkCopy
    public void AgregarEnBloque(List<Producto> productos)
    {
        var tabla = new DataTable();
        tabla.Columns.Add("Codigo", typeof(string)); tabla.Columns.Add("Nombre", typeof(string));
        tabla.Columns.Add("Precio", typeof(decimal)); tabla.Columns.Add("Stock", typeof(int));
        tabla.Columns.Add("IdCategoria", typeof(int));
        foreach (var p in productos) tabla.Rows.Add(p.Codigo, p.Nombre, p.Precio, p.Stock, p.IdCategoria);
        using var cn = new SqlConnection(_cs); cn.Open();
        using var bulk = new SqlBulkCopy(cn) { DestinationTableName = "Producto" };
        foreach (DataColumn c in tabla.Columns) bulk.ColumnMappings.Add(c.ColumnName, c.ColumnName);
        bulk.WriteToServer(tabla);
    }

    public bool Actualizar(Producto p)
    {
        using var cn = new SqlConnection(_cs); cn.Open();
        using var cmd = new SqlCommand(
            "UPDATE Producto SET Codigo=@cod, Nombre=@nom, Precio=@pre, Stock=@stk, IdCategoria=@cat WHERE IdProducto=@id", cn);
        cmd.Parameters.Add("@cod", SqlDbType.NVarChar, 30).Value = p.Codigo;
        cmd.Parameters.Add("@nom", SqlDbType.NVarChar, 150).Value = p.Nombre;
        var pre = cmd.Parameters.Add("@pre", SqlDbType.Decimal); pre.Precision = 10; pre.Scale = 2; pre.Value = p.Precio;
        cmd.Parameters.Add("@stk", SqlDbType.Int).Value = p.Stock;
        cmd.Parameters.Add("@cat", SqlDbType.Int).Value = p.IdCategoria;
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = p.IdProducto;
        return cmd.ExecuteNonQuery() > 0;
    }

    public bool Eliminar(int id)
    {
        try
        {
            using var cn = new SqlConnection(_cs); cn.Open();
            using var cmd = new SqlCommand("DELETE FROM Producto WHERE IdProducto = @id", cn);
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (SqlException ex) when (ex.Number == 547) // violación de FK
        {
            Console.WriteLine($"No se puede eliminar el producto {id}: tiene ventas asociadas.");
            return false;
        }
    }

    public int AjustarPrecios(int idCategoria, decimal porcentaje)
    {
        using var cn = new SqlConnection(_cs); cn.Open();
        using var cmd = new SqlCommand(
            "UPDATE Producto SET Precio = ROUND(Precio * (1 + @pct / 100.0), 2) WHERE IdCategoria = @cat", cn);
        var pct = cmd.Parameters.Add("@pct", SqlDbType.Decimal); pct.Precision = 10; pct.Scale = 4; pct.Value = porcentaje;
        cmd.Parameters.Add("@cat", SqlDbType.Int).Value = idCategoria;
        return cmd.ExecuteNonQuery();
    }

    public List<ReporteCategoria> ReporteVentasPorCategoria(DateTime desde, DateTime hasta)
    {
        const string sql = @"
            SELECT c.Nombre, SUM(d.Cantidad) AS Unidades, SUM(d.Cantidad * d.PrecioUnitario) AS Total
            FROM DetalleVenta d
            JOIN Venta v ON v.IdVenta = d.IdVenta
            JOIN Producto p ON p.IdProducto = d.IdProducto
            JOIN Categoria c ON c.IdCategoria = p.IdCategoria
            WHERE v.Fecha BETWEEN @desde AND @hasta
            GROUP BY c.Nombre ORDER BY c.Nombre";
        using var cn = new SqlConnection(_cs); cn.Open();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@desde", SqlDbType.DateTime2).Value = desde;
        cmd.Parameters.Add("@hasta", SqlDbType.DateTime2).Value = hasta;
        var lista = new List<ReporteCategoria>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            lista.Add(new ReporteCategoria { Categoria = r.GetString(0), UnidadesVendidas = r.GetInt32(1), TotalVendido = r.GetDecimal(2) });
        return lista;
    }
}
