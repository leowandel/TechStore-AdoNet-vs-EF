using TechStore.DatabaseFirst.Models;

using var db = new TechStoreDbContext();
var top = db.Productos.OrderBy(p => p.IdProducto).Take(5).ToList();
foreach (var p in top) Console.WriteLine($"{p.IdProducto} | {p.Nombre} | {p.Precio:N2} | stock {p.Stock}");
Console.WriteLine($"Total de productos: {db.Productos.Count()}");
