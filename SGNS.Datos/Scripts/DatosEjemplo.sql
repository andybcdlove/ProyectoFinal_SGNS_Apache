-- guarda la carga inicial para no repetir ventas ni descontar existencias otra vez
IF OBJECT_ID('dbo.CargasIniciales','U') IS NULL
CREATE TABLE dbo.CargasIniciales (Nombre nvarchar(50) PRIMARY KEY);

IF NOT EXISTS (SELECT 1 FROM dbo.CargasIniciales WHERE Nombre = N'PapeleriaInicial')
BEGIN
    UPDATE dbo.Empleados SET Nombre = CASE Nombre
        WHEN N'Ernesto Gallegos' THEN N'Carlos Pérez'
        WHEN N'Mónica Valle' THEN N'Laura García'
        WHEN N'Andrea Valle' THEN N'Ana López'
        WHEN N'Martín Gallegos' THEN N'Luis Hernández'
        WHEN N'Leonardo Torres' THEN N'Sofía Martínez'
        ELSE Nombre END;

    -- las notas se cargan únicamente cuando todavía no hay ventas registradas
    IF NOT EXISTS (SELECT 1 FROM dbo.NotasVenta)
       AND EXISTS (SELECT 1 FROM dbo.Empleados WHERE Activo = 1)
    BEGIN
        DECLARE @numero int = 1, @nota int, @empleado int;
        DECLARE @articulo int, @codigo nvarchar(20), @cantidad decimal(10,2);
        DECLARE @precio decimal(10,2), @total decimal(18,2), @subtotal decimal(18,2);
        DECLARE @estado nvarchar(20), @servicio bit;
        SELECT @empleado = MIN(Id) FROM dbo.Empleados WHERE Activo = 1;
        WHILE @numero <= 5
        BEGIN
            SET @codigo = CASE @numero WHEN 1 THEN N'7501122334451'
                WHEN 2 THEN N'7501122334474' WHEN 3 THEN N'COPIA-BN'
                WHEN 4 THEN N'ENGARGOLADO' ELSE N'ENMICADO' END;
            SET @cantidad = CASE @numero WHEN 1 THEN 3 WHEN 2 THEN 2 WHEN 3 THEN 20 ELSE 1 END;
            SET @estado = CASE WHEN @numero = 4 THEN N'Pendiente' ELSE N'Cobrado' END;
            SET @articulo = NULL;
            SELECT @articulo = Id, @precio = Precio, @servicio = EsServicio
            FROM dbo.Articulos WHERE Codigo = @codigo AND Activo = 1
                AND (EsServicio = 1 OR Existencia >= @cantidad);
            IF @articulo IS NOT NULL
            BEGIN
                SET @total = @precio * @cantidad;
                SET @subtotal = ROUND(@total / 1.16, 2);
                INSERT dbo.NotasVenta (Fecha, EmpleadoId, Estatus, Moneda, TasaImpuesto, Subtotal, Impuesto, Total)
                VALUES (DATEADD(hour, 10 + @numero, CAST(CAST(GETDATE() AS date) AS datetime2)),
                    @empleado, @estado, 'MXN', 0.16, @subtotal, @total - @subtotal, @total);
                SET @nota = SCOPE_IDENTITY();
                INSERT dbo.DetallesVenta (NotaId, ArticuloId, Codigo, Nombre, Cantidad, Precio, EsServicio)
                SELECT @nota, Id, Codigo, Nombre, @cantidad, Precio, EsServicio FROM dbo.Articulos WHERE Id = @articulo;
                IF @servicio = 0
                BEGIN
                    UPDATE dbo.Articulos SET Existencia = Existencia - @cantidad WHERE Id = @articulo;
                    INSERT dbo.MovimientosStock (ArticuloId, Cantidad, Motivo, NotaId)
                    VALUES (@articulo, -@cantidad, N'Venta de mostrador', @nota);
                END;
            END;
            SET @numero = @numero + 1;
        END;
    END;

    -- prepara algunas atenciones sencillas sin modificar una agenda que ya tenga registros
    IF NOT EXISTS (SELECT 1 FROM dbo.Ordenes)
       AND EXISTS (SELECT 1 FROM dbo.Empleados WHERE Activo = 1)
       AND NOT EXISTS (SELECT 1 FROM dbo.Clientes)
    BEGIN
        DECLARE @cliente int, @elemento int, @orden int, @inicio datetime2;
        SET @numero = 1;
        SELECT @empleado = MIN(Id) FROM dbo.Empleados WHERE Activo = 1;
        WHILE @numero <= 3
        BEGIN
            SET @codigo = CASE @numero WHEN 1 THEN N'ENGARGOLADO' WHEN 2 THEN N'ENMICADO' ELSE N'COPIA-BN' END;
            SET @cantidad = CASE WHEN @numero = 3 THEN 30 ELSE 2 END;
            SET @articulo = NULL;
            SELECT @articulo = Id, @precio = Precio FROM dbo.Articulos WHERE Codigo = @codigo AND Activo = 1 AND EsServicio = 1;
            IF @articulo IS NOT NULL
            BEGIN
                INSERT dbo.Clientes (Nombre, Telefono, Correo, Membresia)
                VALUES (CASE @numero WHEN 1 THEN N'María López' WHEN 2 THEN N'José García' ELSE N'Elena Ramírez' END, '', '', 0);
                SET @cliente = SCOPE_IDENTITY();
                INSERT dbo.Elementos (ClienteId, Nombre, Observaciones)
                VALUES (@cliente, CASE @numero WHEN 1 THEN N'Hojas para engargolado' WHEN 2 THEN N'Hojas para enmicado' ELSE N'Hojas para copias' END, N'Material completo');
                SET @elemento = SCOPE_IDENTITY();
                SET @inicio = DATEADD(hour, 9 + @numero, CAST(CAST(GETDATE() AS date) AS datetime2));
                SET @total = @precio * @cantidad;
                SET @subtotal = ROUND(@total / 1.16, 2);
                INSERT dbo.Ordenes (ClienteId, ElementoId, EmpleadoId, Inicio, Fin, Diagnostico, Tipo, Estado, Moneda, TasaImpuesto, Descuento, Subtotal, Impuesto, Total)
                VALUES (@cliente, @elemento, @empleado, @inicio, DATEADD(minute, 30, @inicio),
                    N'Material en buen estado', 'Estandar',
                    CASE @numero WHEN 1 THEN 'Pendiente' WHEN 2 THEN 'EnProceso' ELSE 'Finalizada' END,
                    'MXN', 0.16, 0, @subtotal, @total - @subtotal, @total);
                SET @orden = SCOPE_IDENTITY();
                INSERT dbo.DetallesOrden (OrdenId, ArticuloId, Codigo, Nombre, Cantidad, Precio, EsServicio)
                SELECT @orden, Id, Codigo, Nombre, @cantidad, Precio, EsServicio FROM dbo.Articulos WHERE Id = @articulo;
            END;
            SET @numero = @numero + 1;
        END;
    END;
    INSERT dbo.CargasIniciales (Nombre) VALUES (N'PapeleriaInicial');
END;
