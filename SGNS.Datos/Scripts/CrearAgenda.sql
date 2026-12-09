-- agrega las tablas de atención sin borrar el catálogo ni las ventas
IF OBJECT_ID('dbo.Clientes','U') IS NULL
BEGIN
CREATE TABLE dbo.Clientes (
 Id int IDENTITY PRIMARY KEY,
 Nombre nvarchar(100) NOT NULL,
 Telefono nvarchar(25) NOT NULL,
 Correo nvarchar(120) NOT NULL,
 Membresia bit NOT NULL DEFAULT 0,
 Activo bit NOT NULL DEFAULT 1
);
CREATE TABLE dbo.Elementos (
 Id int IDENTITY PRIMARY KEY,
 ClienteId int NOT NULL REFERENCES dbo.Clientes(Id),
 Nombre nvarchar(100) NOT NULL,
 Observaciones nvarchar(500) NOT NULL,
 Activo bit NOT NULL DEFAULT 1
);
CREATE TABLE dbo.Ordenes (
 Id int IDENTITY PRIMARY KEY,
 ClienteId int NOT NULL REFERENCES dbo.Clientes(Id),
 ElementoId int NOT NULL REFERENCES dbo.Elementos(Id),
 EmpleadoId int NOT NULL REFERENCES dbo.Empleados(Id),
 Inicio datetime2 NOT NULL,
 Fin datetime2 NOT NULL,
 Diagnostico nvarchar(500) NOT NULL,
 Tipo nvarchar(20) NOT NULL CHECK (Tipo IN ('Estandar','Urgente','Garantia')),
 Estado nvarchar(20) NOT NULL CHECK (Estado IN ('Pendiente','EnProceso','Finalizada','Cancelada')),
 Moneda char(3) NOT NULL,
 TasaImpuesto decimal(5,4) NOT NULL,
 Descuento decimal(18,2) NOT NULL,
 Subtotal decimal(18,2) NOT NULL,
 Impuesto decimal(18,2) NOT NULL,
 Total decimal(18,2) NOT NULL CHECK (Total >= 0),
 CHECK (Inicio < Fin)
);
CREATE INDEX IX_Ordenes_Agenda ON dbo.Ordenes(EmpleadoId, Inicio, Fin, Estado);
CREATE TABLE dbo.DetallesOrden (
 Id int IDENTITY PRIMARY KEY,
 OrdenId int NOT NULL REFERENCES dbo.Ordenes(Id),
 ArticuloId int NOT NULL REFERENCES dbo.Articulos(Id),
 Codigo nvarchar(20) NOT NULL,
 Nombre nvarchar(100) NOT NULL,
 Cantidad decimal(10,2) NOT NULL CHECK (Cantidad > 0),
 Precio decimal(10,2) NOT NULL CHECK (Precio > 0),
 EsServicio bit NOT NULL,
 UNIQUE (OrdenId, ArticuloId)
);
END;
