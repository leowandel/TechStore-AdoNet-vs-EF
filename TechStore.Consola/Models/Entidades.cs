namespace TechStore.Consola.Models;

public class Categoria
{
    public int IdCategoria { get; set; }
    public string Nombre { get; set; } = "";
    public List<Producto> Productos { get; set; } = new();
}

public class Cliente
{
    public int IdCliente { get; set; }
    public string Cedula { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = "";
    public List<Venta> Ventas { get; set; } = new();
}

public class Producto
{
    public int IdProducto { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public decimal Precio { get; set; }
    public int Stock { get; set; }
    public int IdCategoria { get; set; }
    public Categoria? Categoria { get; set; }
}

public class Venta
{
    public int IdVenta { get; set; }
    public int IdCliente { get; set; }
    public DateTime Fecha { get; set; }
    public decimal Total { get; set; }
    public Cliente? Cliente { get; set; }
    public List<DetalleVenta> Detalles { get; set; } = new();
}

public class DetalleVenta
{
    public int IdDetalle { get; set; }
    public int IdVenta { get; set; }
    public int IdProducto { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public Venta? Venta { get; set; }
    public Producto? Producto { get; set; }
}

public class ReporteCategoria
{
    public string Categoria { get; set; } = "";
    public int UnidadesVendidas { get; set; }
    public decimal TotalVendido { get; set; }
}
