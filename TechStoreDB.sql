-- =====================================================================
-- TechStoreDB.sql  |  Creación, restricciones y carga de datos
-- =====================================================================
IF DB_ID('TechStoreDB') IS NOT NULL
BEGIN
    ALTER DATABASE TechStoreDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE TechStoreDB;
END
GO
CREATE DATABASE TechStoreDB;
GO
USE TechStoreDB;
GO
CREATE TABLE Categoria (
    IdCategoria INT IDENTITY(1,1) CONSTRAINT PK_Categoria PRIMARY KEY,
    Nombre NVARCHAR(100) NOT NULL CONSTRAINT UQ_Categoria_Nombre UNIQUE
);
CREATE TABLE Cliente (
    IdCliente INT IDENTITY(1,1) CONSTRAINT PK_Cliente PRIMARY KEY,
    Cedula NVARCHAR(20) NOT NULL CONSTRAINT UQ_Cliente_Cedula UNIQUE,
    Nombre NVARCHAR(150) NOT NULL,
    Email NVARCHAR(150) NOT NULL CONSTRAINT UQ_Cliente_Email UNIQUE
);
CREATE TABLE Producto (
    IdProducto INT IDENTITY(1,1) CONSTRAINT PK_Producto PRIMARY KEY,
    Codigo NVARCHAR(30) NOT NULL CONSTRAINT UQ_Producto_Codigo UNIQUE,
    Nombre NVARCHAR(150) NOT NULL,
    Precio DECIMAL(10,2) NOT NULL CONSTRAINT CK_Producto_Precio CHECK (Precio > 0),
    Stock INT NOT NULL CONSTRAINT CK_Producto_Stock CHECK (Stock >= 0),
    IdCategoria INT NOT NULL CONSTRAINT FK_Producto_Categoria REFERENCES Categoria(IdCategoria)
);
CREATE INDEX IX_Producto_IdCategoria ON Producto(IdCategoria);
CREATE TABLE Venta (
    IdVenta INT IDENTITY(1,1) CONSTRAINT PK_Venta PRIMARY KEY,
    IdCliente INT NOT NULL CONSTRAINT FK_Venta_Cliente REFERENCES Cliente(IdCliente),
    Fecha DATETIME2 NOT NULL CONSTRAINT DF_Venta_Fecha DEFAULT GETDATE(),
    Total DECIMAL(12,2) NOT NULL CONSTRAINT DF_Venta_Total DEFAULT 0
);
CREATE TABLE DetalleVenta (
    IdDetalle INT IDENTITY(1,1) CONSTRAINT PK_DetalleVenta PRIMARY KEY,
    IdVenta INT NOT NULL CONSTRAINT FK_Detalle_Venta REFERENCES Venta(IdVenta),
    IdProducto INT NOT NULL CONSTRAINT FK_Detalle_Producto REFERENCES Producto(IdProducto),
    Cantidad INT NOT NULL CONSTRAINT CK_Detalle_Cantidad CHECK (Cantidad > 0),
    PrecioUnitario DECIMAL(10,2) NOT NULL
);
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
