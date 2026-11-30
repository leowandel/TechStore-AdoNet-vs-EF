-- Carga de datos para TechStoreDB_EF (ejecutar DESPUÉS de 'dotnet ef database update')
USE TechStoreDB_EF;
GO
-- ===== CARGA DE DATOS: 5 categorías, 100 clientes, 50,000 productos, 1,000 ventas =====
-- Técnica: INSERT...SELECT con una "tabla de números" generada con ROW_NUMBER() sobre
-- sys.all_objects (producto cruzado). Es una sola sentencia en bloque, mucho más rápida
-- que un WHILE con 50,000 INSERT individuales.
INSERT INTO Categoria (Nombre) VALUES (N'Laptops'),(N'Mouse'),(N'Teclados'),(N'Monitores'),(N'Audio');
GO
;WITH N AS (SELECT TOP (100) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects)
INSERT INTO Cliente (Cedula, Nombre, Email)
SELECT RIGHT('00000000000' + CAST(n AS VARCHAR(11)), 11),
       N'Cliente ' + CAST(n AS NVARCHAR(10)),
       'cliente' + CAST(n AS VARCHAR(10)) + '@techstore.com'
FROM N;
GO
;WITH N AS (
    SELECT TOP (50000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Producto (Codigo, Nombre, Precio, Stock, IdCategoria)
SELECT 'PRD-' + RIGHT('000000' + CAST(n AS VARCHAR(10)), 6),
       CHOOSE(1 + n % 5, N'Laptop', N'Mouse', N'Teclado', N'Monitor', N'Audífonos') + N' modelo ' + CAST(n AS NVARCHAR(10)),
       CAST(100 + (n * 37) % 49900 AS DECIMAL(10,2)),
       50 + (n * 13) % 450,
       1 + n % 5
FROM N;
GO
;WITH N AS (SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects)
INSERT INTO Venta (IdCliente, Fecha, Total)
SELECT 1 + (n % 100), DATEADD(DAY, -(n % 365), GETDATE()), 0 FROM N;
GO
INSERT INTO DetalleVenta (IdVenta, IdProducto, Cantidad, PrecioUnitario)
SELECT v.IdVenta, p.IdProducto, 1 + (k.num % 3), p.Precio
FROM Venta v
CROSS JOIN (VALUES (1),(2),(3)) AS k(num)
JOIN Producto p ON p.IdProducto = 1 + ((v.IdVenta * 7 + k.num * 1013) % 50000);
GO
UPDATE v SET Total = t.Suma
FROM Venta v JOIN (SELECT IdVenta, SUM(Cantidad * PrecioUnitario) AS Suma FROM DetalleVenta GROUP BY IdVenta) t
  ON t.IdVenta = v.IdVenta;
GO
SELECT (SELECT COUNT(*) FROM Categoria) Categorias, (SELECT COUNT(*) FROM Cliente) Clientes,
       (SELECT COUNT(*) FROM Producto) Productos, (SELECT COUNT(*) FROM Venta) Ventas,
       (SELECT COUNT(*) FROM DetalleVenta) Detalles;
GO
