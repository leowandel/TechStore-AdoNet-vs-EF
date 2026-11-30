using TechStore.Consola;
using TechStore.Consola.Ado;
using TechStore.Consola.Ef;
using TechStore.Consola.Models;

Console.OutputEncoding = System.Text.Encoding.UTF8;

IProductoRepositorio prod = new ProductoRepositorioAdo(Config.CadenaAdo);
IVentaRepositorio venta = new VentaRepositorioAdo(Config.CadenaAdo);
string tecnologia = "ADO.NET";

while (true)
{
    Console.WriteLine($"\n=== TechStore | Tecnología activa: {tecnologia} ===");
    Console.WriteLine("1. Cambiar tecnología (ADO.NET / EF Core)");
    Console.WriteLine("2. Demo CRUD y búsqueda");
    Console.WriteLine("3. Demo venta (éxito, eliminar con ventas y ROLLBACK por falta de stock)");
    Console.WriteLine("4. Reporte de ventas por categoría");
    Console.WriteLine("5. Pruebas de rendimiento");
    Console.WriteLine("6. Contar líneas de código (Ado vs Ef)");
    Console.WriteLine("7. Mostrar SQL que genera EF para el reporte");
    Console.WriteLine("0. Salir");
    Console.Write("Opción: ");
    var op = Console.ReadLine();
    try
    {
        switch (op)
        {
            case "1":
                if (tecnologia == "ADO.NET")
                { prod = new ProductoRepositorioEf(Config.CadenaEf); venta = new VentaRepositorioEf(Config.CadenaEf); tecnologia = "EF Core"; }
                else
                { prod = new ProductoRepositorioAdo(Config.CadenaAdo); venta = new VentaRepositorioAdo(Config.CadenaAdo); tecnologia = "ADO.NET"; }
                break;

            case "2":
                var nuevo = new Producto { Codigo = "DEMO-" + Guid.NewGuid().ToString("N")[..8], Nombre = "Mouse demo", Precio = 850m, Stock = 20, IdCategoria = 2 };
                int id = prod.Agregar(nuevo);
                Console.WriteLine($"Creado Id {id}");
                var leido = prod.ObtenerPorId(id)!;
                leido.Precio = 799m;
                Console.WriteLine($"Actualizado: {prod.Actualizar(leido)}");
                Console.WriteLine("Búsqueda 'Mouse' en categoría 2 (primeros 3):");
                foreach (var p in prod.Buscar("Mouse", 2).Take(3)) Console.WriteLine($"  {p.IdProducto} | {p.Nombre} | {p.Precio:N2}");
                Console.WriteLine($"Eliminado: {prod.Eliminar(id)}");
                break;

            case "3":
                var antes = venta.ContarVentas();
                int idV = venta.RegistrarVenta(1, new() { (1, 1), (2, 1), (3, 1) });
                Console.WriteLine($"Venta {idV} registrada correctamente.");
                Console.WriteLine($"Eliminar producto 1 (tiene ventas): {prod.Eliminar(1)}");
                var stockAntes = prod.ObtenerPorId(4)!.Stock;
                int ventasAntes = venta.ContarVentas();
                try { venta.RegistrarVenta(1, new() { (4, 1), (5, 999999) }); }
                catch (InvalidOperationException ex) { Console.WriteLine($"ROLLBACK -> {ex.Message}"); }
                Console.WriteLine($"Stock producto 4: antes={stockAntes}, después={prod.ObtenerPorId(4)!.Stock} (debe ser igual)");
                Console.WriteLine($"Ventas: antes={ventasAntes}, después={venta.ContarVentas()} (debe ser igual)");
                break;

            case "4":
                foreach (var r in prod.ReporteVentasPorCategoria(DateTime.Now.AddYears(-1), DateTime.Now))
                    Console.WriteLine($"{r.Categoria,-12} {r.UnidadesVendidas,8} uds  {r.TotalVendido,16:N2}");
                break;

            case "5": Rendimiento.Correr(); break;
            case "6": Rendimiento.ContarLineas(); break;
            case "7": Console.WriteLine(new ProductoRepositorioEf(Config.CadenaEf).ReporteSql(DateTime.Now.AddYears(-1), DateTime.Now)); break;
            case "0": return;
            default: Console.WriteLine("Opción no válida."); break;
        }
    }
    catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
}
