using System.Diagnostics;
using System.Globalization;
using Microsoft.Data.SqlClient;
using TechStore.Consola.Ado;
using TechStore.Consola.Ef;
using TechStore.Consola.Models;

namespace TechStore.Consola;

public static class Rendimiento
{
    // Ejecuta 'repeticiones' veces, descarta la primera (calentamiento) y devuelve el promedio en ms.
    static double Medir(Action accion, int repeticiones = 5)
    {
        var tiempos = new List<double>();
        for (int i = 0; i < repeticiones; i++)
        {
            var reloj = Stopwatch.StartNew();
            accion();
            reloj.Stop();
            if (i > 0) tiempos.Add(reloj.Elapsed.TotalMilliseconds);
        }
        return tiempos.Average();
    }

    static void Ejecutar(string cadena, string sql)
    {
        using var cn = new SqlConnection(cadena); cn.Open();
        using var cmd = new SqlCommand(sql, cn);
        cmd.ExecuteNonQuery();
    }

    static List<Producto> Nuevos(int n) => Enumerable.Range(0, n).Select(i => new Producto
    {
        Codigo = "BNCH-" + Guid.NewGuid().ToString("N")[..12],
        Nombre = "Producto de prueba " + i, Precio = 100m, Stock = 10, IdCategoria = 1
    }).ToList();

    public static void Correr()
    {
        var ado = new ProductoRepositorioAdo(Config.CadenaAdo);
        var ef = new ProductoRepositorioEf(Config.CadenaEf);
        var vAdo = new VentaRepositorioAdo(Config.CadenaAdo);
        var vEf = new VentaRepositorioEf(Config.CadenaEf);
        var rnd = new Random(42);   // semilla fija: ambas tecnologías usan los mismos Ids
        var filas = new List<(string Esc, double Ado, double Ef, string Extra)>();
        void Add(string e, double a, double f, string x = "") { filas.Add((e, a, f, x)); Console.WriteLine($"  listo: {e}"); }

        Console.WriteLine("Calentando conexiones...");
        ado.ObtenerPorId(1); ef.ObtenerPorId(1);

        // 1. Leer todos
        foreach (var n in new[] { 1000, 10000, 50000 })
            Add($"1. Leer {n:N0} productos", Medir(() => ado.ObtenerTop(n)), Medir(() => ef.ObtenerTop(n)),
                $"EF AsNoTracking: {Medir(() => ef.ObtenerTopSinSeguimiento(n)):F1} ms");

        // 2. Buscar por Id
        var ids = Enumerable.Range(0, 1000).Select(_ => rnd.Next(1, 50001)).ToArray();
        Add("2. 1,000 búsquedas por Id", Medir(() => { foreach (var id in ids) ado.ObtenerPorId(id); }),
                                          Medir(() => { foreach (var id in ids) ef.ObtenerPorId(id); }));

        // 3. Buscar con filtros
        Add("3. 100 búsquedas con filtros", Medir(() => { for (int i = 0; i < 100; i++) ado.Buscar("modelo 1", 1 + i % 5); }),
                                            Medir(() => { for (int i = 0; i < 100; i++) ef.Buscar("modelo 1", 1 + i % 5); }));

        // 4. Insertar 1,000 uno a uno (y en bloque como extra)
        double tAdo4 = Medir(() => { foreach (var p in Nuevos(1000)) ado.Agregar(p); });
        double tEf4 = Medir(() => { foreach (var p in Nuevos(1000)) ef.Agregar(p); });
        double bAdo = Medir(() => ado.AgregarEnBloque(Nuevos(1000)));
        double bEf = Medir(() => ef.AgregarEnBloque(Nuevos(1000)));
        Add("4. Insertar 1,000 uno a uno", tAdo4, tEf4, $"En bloque -> ADO(BulkCopy): {bAdo:F1} ms | EF(AddRange): {bEf:F1} ms");
        Ejecutar(Config.CadenaAdo, "DELETE FROM Producto WHERE Codigo LIKE 'BNCH-%'");
        Ejecutar(Config.CadenaEf, "DELETE FROM Producto WHERE Codigo LIKE 'BNCH-%'");

        // 5. Actualización masiva
        Add("5. Ajustar precios (categoría 1)", Medir(() => ado.AjustarPrecios(1, 1m)), Medir(() => ef.AjustarPrecios(1, 1m)),
            $"EF ExecuteUpdate: {Medir(() => ef.AjustarPreciosExecuteUpdate(1, 1m)):F1} ms");

        // 6. Reporte
        var hasta = DateTime.Now; var desde = hasta.AddYears(-1);
        Add("6. Reporte ventas por categoría", Medir(() => ado.ReporteVentasPorCategoria(desde, hasta)),
                                                Medir(() => ef.ReporteVentasPorCategoria(desde, hasta)));

        // 7. Venta transaccional: 100 ventas de 3 productos
        var lotes = Enumerable.Range(0, 100).Select(_ =>
            Enumerable.Range(0, 3).Select(_ => (rnd.Next(1, 50001), 1)).Distinct().ToList()).ToList();
        Add("7. 100 ventas de 3 productos", Medir(() => { for (int i = 0; i < 100; i++) vAdo.RegistrarVenta(1 + i % 100, lotes[i]); }),
                                            Medir(() => { for (int i = 0; i < 100; i++) vEf.RegistrarVenta(1 + i % 100, lotes[i]); }));

        // Tabla + CSV
        Console.WriteLine();
        Console.WriteLine($"{"Escenario",-36}{"ADO.NET (ms)",14}{"EF Core (ms)",14}   Extra");
        Console.WriteLine(new string('-', 100));
        foreach (var f in filas) Console.WriteLine($"{f.Esc,-36}{f.Ado,14:F1}{f.Ef,14:F1}   {f.Extra}");
        var csv = new List<string> { "Escenario;ADO_ms;EF_ms;Extra" };
        csv.AddRange(filas.Select(f => string.Join(';', f.Esc, f.Ado.ToString("F1", CultureInfo.InvariantCulture),
                                                    f.Ef.ToString("F1", CultureInfo.InvariantCulture), f.Extra)));
        File.WriteAllLines("resultados.csv", csv);
        Console.WriteLine("\nResultados guardados en resultados.csv (carpeta de ejecución).");
        Console.WriteLine("Tip: Reinicia los datos con TechStoreDB.sql antes de repetir (las pruebas 5 y 7 modifican datos).");
    }

    // Métrica F: líneas de código (sin vacías ni comentarios de línea)
    public static void ContarLineas()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Ado"))) dir = dir.Parent;
        if (dir == null) { Console.WriteLine("No se encontró la carpeta del código fuente."); return; }
        foreach (var carpeta in new[] { "Ado", "Ef" })
            foreach (var f in Directory.GetFiles(Path.Combine(dir.FullName, carpeta), "*.cs"))
            {
                int n = File.ReadLines(f).Count(l => l.Trim().Length > 0 && !l.Trim().StartsWith("//"));
                Console.WriteLine($"{carpeta,-4} {Path.GetFileName(f),-32} {n,5} líneas");
            }
    }
}
