USE ServicioTecnicoBD;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Funciones escalares de calculo

-- Calcula el importe total acumulado de una orden excluyendo actividades y ordenes canceladas.
CREATE OR ALTER FUNCTION dbo.fn_CostoTotalOrden (@IdOrdenServicio INT)
RETURNS DECIMAL(12,2)
AS
BEGIN
    IF EXISTS (
        SELECT 1
        FROM dbo.OrdenServicio o
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE o.IdOrdenServicio = @IdOrdenServicio
          AND (o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada')
    )
        RETURN CAST(0.00 AS DECIMAL(12,2));

    DECLARE @TotalServicios DECIMAL(12,2) = 0;
    DECLARE @TotalRefacciones DECIMAL(12,2) = 0;

    SELECT @TotalServicios = ISNULL(SUM(Cantidad * PrecioUnitario), 0)
    FROM dbo.DetalleOrdenServicio
    WHERE IdOrdenServicio = @IdOrdenServicio
      AND EstadoActividad <> N'Cancelada';

    SELECT @TotalRefacciones = ISNULL(SUM(Cantidad * PrecioUnitario), 0)
    FROM dbo.OrdenRefaccion
    WHERE IdOrdenServicio = @IdOrdenServicio;

    RETURN (@TotalServicios + @TotalRefacciones);
END;
GO

-- Calcula el saldo pendiente por pagar de una orden restando los pagos aplicados al costo total.
CREATE OR ALTER FUNCTION dbo.fn_SaldoPendienteOrden (@IdOrdenServicio INT)
RETURNS DECIMAL(12,2)
AS
BEGIN
    IF EXISTS (
        SELECT 1
        FROM dbo.OrdenServicio o
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE o.IdOrdenServicio = @IdOrdenServicio
          AND (o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada')
    )
        RETURN CAST(0.00 AS DECIMAL(12,2));

    DECLARE @CostoTotal DECIMAL(12,2) = dbo.fn_CostoTotalOrden(@IdOrdenServicio);
    DECLARE @TotalPagado DECIMAL(12,2) = 0;

    SELECT @TotalPagado = ISNULL(SUM(Importe), 0)
    FROM dbo.Pago
    WHERE IdOrdenServicio = @IdOrdenServicio
      AND Estado = N'Aplicado';

    RETURN (@CostoTotal - @TotalPagado);
END;
GO

-- Calcula los dias de garantia restantes de un equipo entregado comparando la fecha de entrega con la configuracion del taller.
CREATE OR ALTER FUNCTION dbo.fn_DiasGarantiaRestantes (@IdOrdenServicio INT)
RETURNS INT
AS
BEGIN
    DECLARE @FechaEntrega DATETIME2(0);
    DECLARE @DiasConfig INT = 30;

    SELECT @FechaEntrega = FechaEntrega
    FROM dbo.OrdenServicio
    WHERE IdOrdenServicio = @IdOrdenServicio
      AND IdEstadoOrden = 8;

    IF @FechaEntrega IS NULL
        RETURN 0;

    SET @DiasConfig = ISNULL(
        (SELECT TOP 1 TRY_CAST(Valor AS INT) FROM dbo.Configuracion WHERE Clave = N'DIAS_GARANTIA_DEFAULT'),
        30
    );

    DECLARE @DiasTranscurridos INT = DATEDIFF(DAY, @FechaEntrega, SYSDATETIME());
    DECLARE @Restantes INT = @DiasConfig - @DiasTranscurridos;

    RETURN CASE WHEN @Restantes > 0 THEN @Restantes ELSE 0 END;
END;
GO

-- Clasifica el nivel de un cliente segun su volumen historico de gasto en el taller y mostrador.
CREATE OR ALTER FUNCTION dbo.fn_ClasificacionCliente (@IdCliente INT)
RETURNS NVARCHAR(20)
AS
BEGIN
    DECLARE @GastoTotal DECIMAL(12,2) = 0;

    SELECT @GastoTotal = ISNULL(SUM(p.Importe), 0)
    FROM dbo.Pago p
    LEFT JOIN dbo.OrdenServicio o ON p.IdOrdenServicio = o.IdOrdenServicio
    LEFT JOIN dbo.VentaRefaccion v ON p.IdVentaRefaccion = v.IdVentaRefaccion
    WHERE p.Estado = N'Aplicado'
      AND (o.IdCliente = @IdCliente OR v.IdCliente = @IdCliente);

    RETURN CASE 
        WHEN @GastoTotal >= 3000.00 THEN N'VIP'
        WHEN @GastoTotal >= 1000.00 THEN N'FRECUENTE'
        WHEN @GastoTotal > 0 THEN N'REGULAR'
        ELSE N'NUEVO'
    END;
END;
GO

-- 2. Funciones de tabla (Inline Table-Valued Functions)

-- Devuelve la lista tabular de todas las ordenes registradas de un cliente calculando totales en una sola pasada.
CREATE OR ALTER FUNCTION dbo.fn_HistorialOrdenesCliente (@IdCliente INT)
RETURNS TABLE
AS
RETURN (
    SELECT 
        o.IdOrdenServicio,
        o.Folio,
        m.Nombre + N' ' + eq.Modelo AS Dispositivo,
        eq.NumeroSerie,
        eo.Nombre AS EstadoOrden,
        o.FechaRecepcion,
        o.FechaEntrega,
        CASE 
            WHEN o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada' THEN CAST(0.00 AS DECIMAL(12,2))
            ELSE (ISNULL(srv.TotalServicios, CAST(0.00 AS DECIMAL(12,2))) + ISNULL(ref.TotalRefacciones, CAST(0.00 AS DECIMAL(12,2))))
        END AS TotalCalculado,
        CASE 
            WHEN o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada' THEN CAST(0.00 AS DECIMAL(12,2))
            ELSE (
                (ISNULL(srv.TotalServicios, CAST(0.00 AS DECIMAL(12,2))) + ISNULL(ref.TotalRefacciones, CAST(0.00 AS DECIMAL(12,2))))
                - ISNULL(pg.TotalPagado, CAST(0.00 AS DECIMAL(12,2)))
            )
        END AS SaldoPendiente
    FROM dbo.OrdenServicio o
    INNER JOIN dbo.Equipo eq ON o.IdEquipo = eq.IdEquipo
    INNER JOIN dbo.Marca m ON eq.IdMarca = m.IdMarca
    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
    OUTER APPLY (
        SELECT SUM(dos.Cantidad * dos.PrecioUnitario) AS TotalServicios
        FROM dbo.DetalleOrdenServicio dos
        WHERE dos.IdOrdenServicio = o.IdOrdenServicio
          AND dos.EstadoActividad <> N'Cancelada'
    ) srv
    OUTER APPLY (
        SELECT SUM(orf.Cantidad * orf.PrecioUnitario) AS TotalRefacciones
        FROM dbo.OrdenRefaccion orf
        WHERE orf.IdOrdenServicio = o.IdOrdenServicio
    ) ref
    OUTER APPLY (
        SELECT SUM(p.Importe) AS TotalPagado
        FROM dbo.Pago p
        WHERE p.IdOrdenServicio = o.IdOrdenServicio
          AND p.Estado = N'Aplicado'
    ) pg
    WHERE o.IdCliente = @IdCliente
);
GO

-- Devuelve la lista tabular tecnica de ordenes de un cliente sin costos, pagos ni saldos (uso de Rol_Tecnico/Rol_Consulta).
CREATE OR ALTER FUNCTION dbo.fn_HistorialTecnicoCliente (@IdCliente INT)
RETURNS TABLE
AS
RETURN (
    SELECT 
        o.IdOrdenServicio,
        o.Folio,
        m.Nombre + N' ' + eq.Modelo AS Dispositivo,
        eq.NumeroSerie,
        eo.Nombre AS EstadoOrden,
        o.FechaRecepcion,
        o.FechaEntrega,
        o.FallaReportada,
        o.DiagnosticoGeneral
    FROM dbo.OrdenServicio o
    INNER JOIN dbo.Equipo eq ON o.IdEquipo = eq.IdEquipo
    INNER JOIN dbo.Marca m ON eq.IdMarca = m.IdMarca
    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
    WHERE o.IdCliente = @IdCliente
);
GO

-- Devuelve el listado tabular de refacciones con existencia actual y valor de inventario por categoria.
CREATE OR ALTER FUNCTION dbo.fn_RefaccionesPorCategoria (@IdCategoriaRefaccion INT)
RETURNS TABLE
AS
RETURN (
    SELECT 
        r.IdRefaccion,
        r.SKU,
        r.Nombre AS Refaccion,
        r.PrecioVenta,
        i.Existencia,
        (r.PrecioVenta * i.Existencia) AS ValorInventario
    FROM dbo.Refaccion r
    INNER JOIN dbo.Inventario i ON r.IdRefaccion = i.IdRefaccion
    WHERE r.Activo = 1
      AND (@IdCategoriaRefaccion IS NULL OR r.IdCategoriaRefaccion = @IdCategoriaRefaccion)
);
GO

-- Permisos de funciones cuando los roles de 07_Seguridad.sql ya existen en la BD
IF DATABASE_PRINCIPAL_ID('Rol_Consulta') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Consulta;
    GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Consulta;
    GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Consulta;
    DENY EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Consulta;
    DENY EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Consulta;
    DENY EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Consulta;
    DENY SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Consulta;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Tecnico') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Tecnico;
    GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Tecnico;
    GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Tecnico;
    DENY EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Tecnico;
    DENY EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Tecnico;
    DENY EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Tecnico;
    DENY SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Tecnico;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Auditor') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Auditor;
    GRANT EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Auditor;
    GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Auditor;
    GRANT EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Auditor;
    GRANT SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Auditor;
    GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Auditor;
    GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Auditor;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Operador') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Operador;
    GRANT EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Operador;
    GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Operador;
    GRANT EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Operador;
    GRANT SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Operador;
    GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Operador;
    GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Operador;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Recepcionista') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Recepcionista;
    GRANT SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Recepcionista;
    GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Recepcionista;
    GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Recepcionista;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Supervisor') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Supervisor;
    GRANT SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Supervisor;
    GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Supervisor;
    GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Supervisor;
END
GO
