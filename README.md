# TechStore: ADO.NET vs. EF Core

Mismo módulo de inventario y ventas implementado dos veces (ADO.NET y EF Core) sobre las mismas interfaces
(`IProductoRepositorio`, `IVentaRepositorio`), con pruebas de rendimiento y métricas de desarrollo.

## Requisitos
- .NET 8 SDK o superior
- SQL Server (LocalDB, Express o Developer) y SSMS / Azure Data Studio
- Herramienta EF: `dotnet tool install --global dotnet-ef`

## Estructura
- `TechStoreDB.sql` crea `TechStoreDB` (restricciones + 50,000 productos, 5 categorías, 100 clientes, 1,000 ventas)
- `Datos_TechStoreDB_EF.sql` carga los mismos datos en `TechStoreDB_EF`
- `TechStore.Consola/` solución principal (Ado/, Ef/, Models/, menú y pruebas)
- `TechStore.DatabaseFirst/` proyecto aparte con el modelo generado por scaffolding

## Pasos para ejecutar
1. **Cadena de conexión:** por defecto `Server=.`. Si usas Express: `setx TECHSTORE_SERVER ".\SQLEXPRESS"` (reabre la terminal)
   o edita `TechStore.Consola/Config.cs`.
2. **Base ADO.NET:** ejecuta `TechStoreDB.sql` completo en SSMS.
3. **Base EF Core (Code First):**
   ```
   cd TechStore.Consola
   dotnet ef migrations add Inicial
   dotnet ef database update
   ```
   Luego ejecuta `Datos_TechStoreDB_EF.sql` en SSMS (carga el mismo volumen de datos).
4. **Database First:**
   ```
   cd TechStore.DatabaseFirst
   dotnet ef dbcontext scaffold "Server=.;Database=TechStoreDB;Trusted_Connection=True;TrustServerCertificate=True" Microsoft.EntityFrameworkCore.SqlServer -o Models --context TechStoreDbContext --namespace TechStore.DatabaseFirst.Models --force
   dotnet run
   ```
5. **Aplicación:**
   ```
   cd TechStore.Consola
   dotnet run -c Release
   ```
   Las pruebas de rendimiento (opción 5) siempre deben correrse en **Release**. Los resultados se guardan en `resultados.csv`.
6. Para repetir las pruebas con datos limpios, vuelve a ejecutar los dos scripts SQL.

## Decisiones de diseño
- `RegistrarVenta` lanza `InvalidOperationException` si falta stock; la transacción hace Rollback completo.
- `Eliminar` devuelve `false` (con mensaje) si el producto tiene ventas, en ambas tecnologías.
- Carga de 50,000 filas con `INSERT...SELECT` sobre una tabla de números (`ROW_NUMBER()` + `sys.all_objects`), una sola sentencia.
- Métodos extra en las interfaces: `ObtenerTop` y `ContarVentas` (permitido por la práctica).
