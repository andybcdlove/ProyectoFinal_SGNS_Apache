-- crea el catálogo y las notas sin modificar registros ya existentes
IF OBJECT_ID('dbo.Articulos','U') IS NULL
BEGIN
CREATE TABLE dbo.Articulos (
 Id int IDENTITY PRIMARY KEY,
 Codigo nvarchar(20) NOT NULL UNIQUE,
 Nombre nvarchar(100) NOT NULL CHECK (LEN(LTRIM(RTRIM(Nombre))) > 0),
 Ubicacion nvarchar(20) NOT NULL DEFAULT '',
 Precio decimal(10,2) NOT NULL CHECK (Precio > 0),
 Existencia decimal(10,2) NOT NULL CHECK (Existencia >= 0),
 EsServicio bit NOT NULL DEFAULT 0,
 Activo bit NOT NULL DEFAULT 1,
 CHECK (EsServicio = 0 OR Existencia = 0)
);
CREATE TABLE dbo.Empleados (
 Id int IDENTITY PRIMARY KEY,
 Nombre nvarchar(100) NOT NULL CHECK (LEN(LTRIM(RTRIM(Nombre))) > 0),
 Puesto nvarchar(50) NOT NULL,
 Activo bit NOT NULL DEFAULT 1
);
CREATE TABLE dbo.NotasVenta (
 Id int IDENTITY PRIMARY KEY,
 Fecha datetime2 NOT NULL DEFAULT SYSDATETIME(),
 EmpleadoId int NOT NULL REFERENCES dbo.Empleados(Id),
 Estatus nvarchar(20) NOT NULL CHECK (Estatus IN ('Pendiente','Cobrado','Cancelado')),
 Moneda char(3) NOT NULL CHECK (Moneda IN ('MXN','USD')),
 TasaImpuesto decimal(5,4) NOT NULL CHECK (TasaImpuesto BETWEEN 0 AND 1),
 Subtotal decimal(18,2) NOT NULL,
 Impuesto decimal(18,2) NOT NULL,
 Total decimal(18,2) NOT NULL CHECK (Total > 0)
);
CREATE TABLE dbo.DetallesVenta (
 Id int IDENTITY PRIMARY KEY,
 NotaId int NOT NULL REFERENCES dbo.NotasVenta(Id),
 ArticuloId int NOT NULL REFERENCES dbo.Articulos(Id),
 Codigo nvarchar(20) NOT NULL,
 Nombre nvarchar(100) NOT NULL,
 Cantidad decimal(10,2) NOT NULL CHECK (Cantidad > 0),
 Precio decimal(10,2) NOT NULL CHECK (Precio > 0),
 EsServicio bit NOT NULL,
 UNIQUE (NotaId, ArticuloId)
);
CREATE TABLE dbo.MovimientosStock (
 Id int IDENTITY PRIMARY KEY,
 ArticuloId int NOT NULL REFERENCES dbo.Articulos(Id),
 Fecha datetime2 NOT NULL DEFAULT SYSDATETIME(),
 Cantidad decimal(10,2) NOT NULL CHECK (Cantidad <> 0),
 Motivo nvarchar(200) NOT NULL,
 NotaId int NULL REFERENCES dbo.NotasVenta(Id)
);
END;

