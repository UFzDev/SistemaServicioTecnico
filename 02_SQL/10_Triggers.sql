USE ServicioTecnicoBD;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Disparadores de auditoria (todos leen SESSION_CONTEXT(N'IdUsuario'))

-- Registra en la tabla Auditoria los cambios de precio, costo o estado activo en el catalogo de refacciones.
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_Refaccion
ON dbo.Refaccion
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    IF UPDATE(PrecioVenta) OR UPDATE(CostoReferencia) OR UPDATE(Activo)
    BEGIN
        DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            @IdUsr,
            N'Refaccion',
            CAST(i.IdRefaccion AS NVARCHAR(100)),
            N'UPDATE',
            N'PrecioVenta: ' + CAST(d.PrecioVenta AS NVARCHAR(30)) + N', Costo: ' + CAST(d.CostoReferencia AS NVARCHAR(30)) + N', Activo: ' + CAST(d.Activo AS NVARCHAR(1)),
            N'PrecioVenta: ' + CAST(i.PrecioVenta AS NVARCHAR(30)) + N', Costo: ' + CAST(i.CostoReferencia AS NVARCHAR(30)) + N', Activo: ' + CAST(i.Activo AS NVARCHAR(1)),
            SYSDATETIME()
        FROM inserted i
        INNER JOIN deleted d ON i.IdRefaccion = d.IdRefaccion
        WHERE i.PrecioVenta <> d.PrecioVenta
           OR i.CostoReferencia <> d.CostoReferencia
           OR i.Activo <> d.Activo;
    END
END;
GO

-- Registra en Auditoria altas, bajas y cambios reales de Usuario (ignorando actualizaciones exclusivas de UltimoAcceso y protegiendo hashes).
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_Usuario
ON dbo.Usuario
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted) RETURN;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            @IdUsr,
            N'Usuario',
            CAST(i.IdUsuario AS NVARCHAR(100)),
            N'INSERT',
            NULL,
            N'Usuario: ' + i.NombreUsuario + N', IdEmpleado: ' + CAST(i.IdEmpleado AS NVARCHAR(20)) + N', Activo: ' + CAST(i.Activo AS NVARCHAR(1)),
            SYSDATETIME()
        FROM inserted i;
    END

    IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            @IdUsr,
            N'Usuario',
            CAST(i.IdUsuario AS NVARCHAR(100)),
            N'UPDATE',
            N'Usuario: ' + d.NombreUsuario + N', IdEmpleado: ' + CAST(d.IdEmpleado AS NVARCHAR(20)) + N', Activo: ' + CAST(d.Activo AS NVARCHAR(1)),
            N'Usuario: ' + i.NombreUsuario + N', IdEmpleado: ' + CAST(i.IdEmpleado AS NVARCHAR(20)) + N', Activo: ' + CAST(i.Activo AS NVARCHAR(1))
                + CASE WHEN i.HashContrasena <> d.HashContrasena THEN N', Cambio de credencial' ELSE N'' END,
            SYSDATETIME()
        FROM inserted i
        INNER JOIN deleted d ON i.IdUsuario = d.IdUsuario
        WHERE i.NombreUsuario <> d.NombreUsuario
           OR i.Activo <> d.Activo
           OR i.IdEmpleado <> d.IdEmpleado
           OR i.HashContrasena <> d.HashContrasena;
    END

    IF NOT EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            @IdUsr,
            N'Usuario',
            CAST(d.IdUsuario AS NVARCHAR(100)),
            N'DELETE',
            N'Usuario: ' + d.NombreUsuario,
            NULL,
            SYSDATETIME()
        FROM deleted d;
    END
END;
GO

-- Auditoria de pagos (cobros y anulaciones)
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_Pago
ON dbo.Pago
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    IF NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            COALESCE(@IdUsr, i.IdUsuario),
            N'Pago',
            CAST(i.IdPago AS NVARCHAR(100)),
            N'INSERT',
            NULL,
            CASE WHEN i.IdOrdenServicio IS NOT NULL THEN N'Orden=' + CAST(i.IdOrdenServicio AS NVARCHAR(20)) ELSE N'Venta=' + CAST(i.IdVentaRefaccion AS NVARCHAR(20)) END
                + N', Importe=' + CAST(i.Importe AS NVARCHAR(30)) + N', Estado=' + i.Estado,
            SYSDATETIME()
        FROM inserted i;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            COALESCE(@IdUsr, i.IdUsuario),
            N'Pago',
            CAST(i.IdPago AS NVARCHAR(100)),
            N'UPDATE',
            N'Importe=' + CAST(d.Importe AS NVARCHAR(30)) + N', Estado=' + d.Estado,
            N'Importe=' + CAST(i.Importe AS NVARCHAR(30)) + N', Estado=' + i.Estado,
            SYSDATETIME()
        FROM inserted i
        INNER JOIN deleted d ON i.IdPago = d.IdPago
        WHERE i.Estado <> d.Estado OR i.Importe <> d.Importe;
    END
END;
GO

-- Auditoria de compras a proveedores
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_Compra
ON dbo.Compra
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    IF NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            COALESCE(@IdUsr, i.IdUsuario),
            N'Compra',
            CAST(i.IdCompra AS NVARCHAR(100)),
            N'INSERT',
            NULL,
            N'Folio=' + i.Folio + N', IdProveedor=' + CAST(i.IdProveedor AS NVARCHAR(20)) + N', Estado=' + i.Estado,
            SYSDATETIME()
        FROM inserted i;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            COALESCE(@IdUsr, i.IdUsuario),
            N'Compra',
            CAST(i.IdCompra AS NVARCHAR(100)),
            N'UPDATE',
            N'Folio=' + d.Folio + N', Estado=' + d.Estado,
            N'Folio=' + i.Folio + N', Estado=' + i.Estado,
            SYSDATETIME()
        FROM inserted i
        INNER JOIN deleted d ON i.IdCompra = d.IdCompra
        WHERE i.Estado <> d.Estado OR i.IdProveedor <> d.IdProveedor;
    END
END;
GO

-- Auditoria de ventas en mostrador
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_VentaRefaccion
ON dbo.VentaRefaccion
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    IF NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            COALESCE(@IdUsr, i.IdUsuario),
            N'VentaRefaccion',
            CAST(i.IdVentaRefaccion AS NVARCHAR(100)),
            N'INSERT',
            NULL,
            N'Folio=' + i.Folio + N', IdCliente=' + CAST(i.IdCliente AS NVARCHAR(20)) + N', Estado=' + i.Estado,
            SYSDATETIME()
        FROM inserted i;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            COALESCE(@IdUsr, i.IdUsuario),
            N'VentaRefaccion',
            CAST(i.IdVentaRefaccion AS NVARCHAR(100)),
            N'UPDATE',
            N'Folio=' + d.Folio + N', Estado=' + d.Estado,
            N'Folio=' + i.Folio + N', Estado=' + i.Estado,
            SYSDATETIME()
        FROM inserted i
        INNER JOIN deleted d ON i.IdVentaRefaccion = d.IdVentaRefaccion
        WHERE i.Estado <> d.Estado;
    END
END;
GO

-- Auditoria de cambios relevantes en OrdenServicio (estado, presupuesto y autorizacion)
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_OrdenServicio
ON dbo.OrdenServicio
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    IF UPDATE(IdEstadoOrden) OR UPDATE(Presupuesto) OR UPDATE(PresupuestoAutorizado)
    BEGIN
        DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT 
            COALESCE(@IdUsr, i.IdUsuarioRecepcion),
            N'OrdenServicio',
            CAST(i.IdOrdenServicio AS NVARCHAR(100)),
            N'UPDATE',
            N'Estado=' + CAST(d.IdEstadoOrden AS NVARCHAR(10))
                + N', Presupuesto=' + ISNULL(CAST(d.Presupuesto AS NVARCHAR(30)), N'NULL')
                + N', Autorizado=' + ISNULL(CAST(d.PresupuestoAutorizado AS NVARCHAR(1)), N'NULL'),
            N'Estado=' + CAST(i.IdEstadoOrden AS NVARCHAR(10))
                + N', Presupuesto=' + ISNULL(CAST(i.Presupuesto AS NVARCHAR(30)), N'NULL')
                + N', Autorizado=' + ISNULL(CAST(i.PresupuestoAutorizado AS NVARCHAR(1)), N'NULL'),
            SYSDATETIME()
        FROM inserted i
        INNER JOIN deleted d ON i.IdOrdenServicio = d.IdOrdenServicio
        WHERE i.IdEstadoOrden <> d.IdEstadoOrden
           OR ISNULL(i.Presupuesto, -1) <> ISNULL(d.Presupuesto, -1)
           OR ISNULL(i.PresupuestoAutorizado, 0) <> ISNULL(d.PresupuestoAutorizado, 0);
    END
END;
GO

-- Auditoria de Rol
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_Rol
ON dbo.Rol
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted) RETURN;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT @IdUsr, N'Rol', CAST(i.IdRol AS NVARCHAR(100)), N'INSERT', NULL, N'Rol=' + i.Nombre + N', Activo=' + CAST(i.Activo AS NVARCHAR(1)), SYSDATETIME()
        FROM inserted i;
    END
    IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT @IdUsr, N'Rol', CAST(i.IdRol AS NVARCHAR(100)), N'UPDATE',
            N'Rol=' + d.Nombre + N', Activo=' + CAST(d.Activo AS NVARCHAR(1)),
            N'Rol=' + i.Nombre + N', Activo=' + CAST(i.Activo AS NVARCHAR(1)),
            SYSDATETIME()
        FROM inserted i INNER JOIN deleted d ON i.IdRol = d.IdRol
        WHERE i.Nombre <> d.Nombre OR i.Activo <> d.Activo;
    END
    IF NOT EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT @IdUsr, N'Rol', CAST(d.IdRol AS NVARCHAR(100)), N'DELETE', N'Rol=' + d.Nombre, NULL, SYSDATETIME()
        FROM deleted d;
    END
END;
GO

-- Auditoria de asignacion de roles a usuarios
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_UsuarioRol
ON dbo.UsuarioRol
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted) RETURN;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT @IdUsr, N'UsuarioRol', CAST(i.IdUsuarioRol AS NVARCHAR(100)), N'INSERT', NULL,
            N'IdUsuario=' + CAST(i.IdUsuario AS NVARCHAR(20)) + N', IdRol=' + CAST(i.IdRol AS NVARCHAR(20)), SYSDATETIME()
        FROM inserted i;
    END
    IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT @IdUsr, N'UsuarioRol', CAST(i.IdUsuarioRol AS NVARCHAR(100)), N'UPDATE',
            N'IdUsuario=' + CAST(d.IdUsuario AS NVARCHAR(20)) + N', IdRol=' + CAST(d.IdRol AS NVARCHAR(20)),
            N'IdUsuario=' + CAST(i.IdUsuario AS NVARCHAR(20)) + N', IdRol=' + CAST(i.IdRol AS NVARCHAR(20)), SYSDATETIME()
        FROM inserted i INNER JOIN deleted d ON i.IdUsuarioRol = d.IdUsuarioRol
        WHERE i.IdUsuario <> d.IdUsuario OR i.IdRol <> d.IdRol;
    END
    IF NOT EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT @IdUsr, N'UsuarioRol', CAST(d.IdUsuarioRol AS NVARCHAR(100)), N'DELETE',
            N'IdUsuario=' + CAST(d.IdUsuario AS NVARCHAR(20)) + N', IdRol=' + CAST(d.IdRol AS NVARCHAR(20)), NULL, SYSDATETIME()
        FROM deleted d;
    END
END;
GO

-- Auditoria de configuracion del sistema
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_Configuracion
ON dbo.Configuracion
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted) RETURN;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT COALESCE(@IdUsr, i.IdUsuarioModifico), N'Configuracion', CAST(i.IdConfiguracion AS NVARCHAR(100)), N'INSERT',
            NULL, N'Clave=' + i.Clave + N', Valor=' + i.Valor, SYSDATETIME()
        FROM inserted i;
    END
    IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT COALESCE(@IdUsr, i.IdUsuarioModifico), N'Configuracion', CAST(i.IdConfiguracion AS NVARCHAR(100)), N'UPDATE',
            N'Clave=' + d.Clave + N', Valor=' + d.Valor, N'Clave=' + i.Clave + N', Valor=' + i.Valor, SYSDATETIME()
        FROM inserted i INNER JOIN deleted d ON i.IdConfiguracion = d.IdConfiguracion
        WHERE i.Valor <> d.Valor OR i.Clave <> d.Clave;
    END
    IF NOT EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
        SELECT @IdUsr, N'Configuracion', CAST(d.IdConfiguracion AS NVARCHAR(100)), N'DELETE',
            N'Clave=' + d.Clave + N', Valor=' + d.Valor, NULL, SYSDATETIME()
        FROM deleted d;
    END
END;
GO

-- Auditoria de ajustes manuales de inventario
CREATE OR ALTER TRIGGER dbo.trg_Auditoria_MovimientoInventario_Ajuste
ON dbo.MovimientoInventario
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted WHERE TipoMovimiento = N'Ajuste') RETURN;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    INSERT INTO dbo.Auditoria (IdUsuario, TablaAfectada, IdRegistro, Operacion, ValorAnterior, ValorNuevo, FechaEvento)
    SELECT 
        COALESCE(@IdUsr, i.IdUsuario),
        N'MovimientoInventario',
        CAST(i.IdMovimientoInventario AS NVARCHAR(100)),
        N'INSERT',
        NULL,
        N'IdRefaccion=' + CAST(i.IdRefaccion AS NVARCHAR(20)) + N', Ajuste=' + CAST(i.Cantidad AS NVARCHAR(20)) + N', Motivo=' + i.Motivo,
        SYSDATETIME()
    FROM inserted i
    WHERE i.TipoMovimiento = N'Ajuste';
END;
GO

-- 2. Disparadores de automatizacion e inventario

-- Controla stock y Kardex en OrdenRefaccion (INSERT, UPDATE, DELETE) y bloquea mutaciones sobre ordenes finales.
CREATE OR ALTER TRIGGER dbo.trg_DescontarStock_OrdenRefaccion
ON dbo.OrdenRefaccion
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted) RETURN;

    IF EXISTS (
        SELECT 1
        FROM (
            SELECT IdOrdenServicio FROM inserted
            UNION
            SELECT IdOrdenServicio FROM deleted
        ) ord
        INNER JOIN dbo.OrdenServicio o ON ord.IdOrdenServicio = o.IdOrdenServicio
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE eo.EsFinal = 1
    )
        THROW 50060, N'No se pueden modificar ni eliminar refacciones de una orden en estado final.', 1;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    DECLARE @DeltasRefaccion TABLE (
        IdRefaccion INT PRIMARY KEY,
        DeltaStock INT NOT NULL
    );

    INSERT INTO @DeltasRefaccion (IdRefaccion, DeltaStock)
    SELECT 
        IdRefaccion,
        SUM(Delta)
    FROM (
        SELECT IdRefaccion, -Cantidad AS Delta FROM inserted
        UNION ALL
        SELECT IdRefaccion, Cantidad AS Delta FROM deleted
    ) x
    GROUP BY IdRefaccion
    HAVING SUM(Delta) <> 0;

    IF EXISTS (
        SELECT 1
        FROM @DeltasRefaccion dr
        LEFT JOIN dbo.Inventario inv ON dr.IdRefaccion = inv.IdRefaccion
        WHERE dr.DeltaStock < 0
          AND (inv.IdInventario IS NULL OR (inv.Existencia + dr.DeltaStock) < 0)
    )
        THROW 50067, N'Existencia insuficiente en inventario para cubrir el consumo de refacciones.', 1;

    UPDATE inv
    SET inv.Existencia = inv.Existencia + dr.DeltaStock,
        inv.FechaActualizacion = SYSDATETIME()
    FROM dbo.Inventario inv
    INNER JOIN @DeltasRefaccion dr ON inv.IdRefaccion = dr.IdRefaccion;

    INSERT INTO dbo.MovimientoInventario (
        IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario,
        TipoMovimiento, Cantidad, Motivo, FechaMovimiento
    )
    SELECT 
        m.IdRefaccion,
        NULL,
        NULL,
        m.IdOrdenServicio,
        @IdUsr,
        CASE WHEN m.Delta < 0 THEN N'Salida' ELSE N'Entrada' END,
        m.Delta,
        CASE WHEN m.Delta < 0 THEN N'Consumo en orden de servicio' ELSE N'Devolución de refacción en orden de servicio' END,
        SYSDATETIME()
    FROM (
        SELECT IdOrdenServicio, IdRefaccion, SUM(Delta) AS Delta
        FROM (
            SELECT IdOrdenServicio, IdRefaccion, -Cantidad AS Delta FROM inserted
            UNION ALL
            SELECT IdOrdenServicio, IdRefaccion, Cantidad AS Delta FROM deleted
        ) rawMov
        GROUP BY IdOrdenServicio, IdRefaccion
        HAVING SUM(Delta) <> 0
    ) m;
END;
GO

-- Impacta inventario y Kardex en DetalleVenta (INSERT, UPDATE, DELETE) unicamente cuando la venta esta Confirmada; bloquea Cancelada e ignora Borrador.
CREATE OR ALTER TRIGGER dbo.trg_DescontarStock_DetalleVenta
ON dbo.DetalleVenta
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted) RETURN;

    IF EXISTS (
        SELECT 1
        FROM (
            SELECT IdVentaRefaccion FROM inserted
            UNION
            SELECT IdVentaRefaccion FROM deleted
        ) vta
        INNER JOIN dbo.VentaRefaccion v ON vta.IdVentaRefaccion = v.IdVentaRefaccion
        WHERE v.Estado = N'Cancelada'
    )
        THROW 50061, N'No se pueden modificar partidas de una venta cancelada.', 1;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    DECLARE @MovsVenta TABLE (
        IdVentaRefaccion INT NOT NULL,
        IdRefaccion INT NOT NULL,
        DeltaStock INT NOT NULL
    );

    INSERT INTO @MovsVenta (IdVentaRefaccion, IdRefaccion, DeltaStock)
    SELECT 
        x.IdVentaRefaccion,
        x.IdRefaccion,
        SUM(x.Delta)
    FROM (
        SELECT i.IdVentaRefaccion, i.IdRefaccion, -i.Cantidad AS Delta
        FROM inserted i
        INNER JOIN dbo.VentaRefaccion v ON i.IdVentaRefaccion = v.IdVentaRefaccion
        WHERE v.Estado = N'Confirmada'
        UNION ALL
        SELECT d.IdVentaRefaccion, d.IdRefaccion, d.Cantidad AS Delta
        FROM deleted d
        INNER JOIN dbo.VentaRefaccion v ON d.IdVentaRefaccion = v.IdVentaRefaccion
        WHERE v.Estado = N'Confirmada'
    ) x
    GROUP BY x.IdVentaRefaccion, x.IdRefaccion
    HAVING SUM(x.Delta) <> 0;

    IF NOT EXISTS (SELECT 1 FROM @MovsVenta) RETURN;

    IF EXISTS (
        SELECT 1
        FROM (SELECT IdRefaccion, SUM(DeltaStock) AS NetDelta FROM @MovsVenta GROUP BY IdRefaccion) mv
        LEFT JOIN dbo.Inventario inv ON mv.IdRefaccion = inv.IdRefaccion
        WHERE mv.NetDelta < 0
          AND (inv.IdInventario IS NULL OR (inv.Existencia + mv.NetDelta) < 0)
    )
        THROW 50068, N'Stock insuficiente en inventario para confirmar partidas de venta.', 1;

    UPDATE inv
    SET inv.Existencia = inv.Existencia + mv.NetDelta,
        inv.FechaActualizacion = SYSDATETIME()
    FROM dbo.Inventario inv
    INNER JOIN (SELECT IdRefaccion, SUM(DeltaStock) AS NetDelta FROM @MovsVenta GROUP BY IdRefaccion) mv
        ON inv.IdRefaccion = mv.IdRefaccion;

    INSERT INTO dbo.MovimientoInventario (
        IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario,
        TipoMovimiento, Cantidad, Motivo, FechaMovimiento
    )
    SELECT 
        mv.IdRefaccion,
        NULL,
        mv.IdVentaRefaccion,
        NULL,
        @IdUsr,
        CASE WHEN mv.DeltaStock < 0 THEN N'Salida' ELSE N'Entrada' END,
        mv.DeltaStock,
        CASE WHEN mv.DeltaStock < 0 THEN N'Venta mostrador de refacción' ELSE N'Ajuste/Devolución en partida de venta' END,
        SYSDATETIME()
    FROM @MovsVenta mv;
END;
GO

-- Gestiona transiciones de estado en VentaRefaccion: Borrador->Confirmada descuenta, Confirmada->Cancelada reintegra y anula pagos, prohibe salir de Cancelada.
CREATE OR ALTER TRIGGER dbo.trg_Inventario_VentaRefaccion_Estado
ON dbo.VentaRefaccion
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE(Estado) OR NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    IF EXISTS (
        SELECT 1
        FROM deleted d
        INNER JOIN inserted i ON d.IdVentaRefaccion = i.IdVentaRefaccion
        WHERE d.Estado = N'Cancelada' AND i.Estado <> N'Cancelada'
    )
        THROW 50062, N'No se puede cambiar el estado de una venta ya cancelada.', 1;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    -- Borrador -> Confirmada: descontar stock
    IF EXISTS (
        SELECT 1 FROM deleted d INNER JOIN inserted i ON d.IdVentaRefaccion = i.IdVentaRefaccion
        WHERE d.Estado = N'Borrador' AND i.Estado = N'Confirmada'
    )
    BEGIN
        DECLARE @Salidas TABLE (IdVentaRefaccion INT, IdRefaccion INT, Cantidad INT, IdUsuario INT);
        INSERT INTO @Salidas
        SELECT i.IdVentaRefaccion, dv.IdRefaccion, SUM(dv.Cantidad), COALESCE(@IdUsr, i.IdUsuario)
        FROM inserted i
        INNER JOIN deleted d ON i.IdVentaRefaccion = d.IdVentaRefaccion
        INNER JOIN dbo.DetalleVenta dv ON i.IdVentaRefaccion = dv.IdVentaRefaccion
        WHERE d.Estado = N'Borrador' AND i.Estado = N'Confirmada'
        GROUP BY i.IdVentaRefaccion, dv.IdRefaccion, i.IdUsuario;

        IF EXISTS (
            SELECT 1
            FROM (SELECT IdRefaccion, SUM(Cantidad) AS Cant FROM @Salidas GROUP BY IdRefaccion) s
            LEFT JOIN dbo.Inventario inv ON s.IdRefaccion = inv.IdRefaccion
            WHERE inv.IdInventario IS NULL OR inv.Existencia < s.Cant
        )
            THROW 50068, N'Stock insuficiente para confirmar la venta de mostrador.', 1;

        UPDATE inv
        SET inv.Existencia = inv.Existencia - s.Cant,
            inv.FechaActualizacion = SYSDATETIME()
        FROM dbo.Inventario inv
        INNER JOIN (SELECT IdRefaccion, SUM(Cantidad) AS Cant FROM @Salidas GROUP BY IdRefaccion) s
            ON inv.IdRefaccion = s.IdRefaccion;

        INSERT INTO dbo.MovimientoInventario (
            IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario,
            TipoMovimiento, Cantidad, Motivo, FechaMovimiento
        )
        SELECT IdRefaccion, NULL, IdVentaRefaccion, NULL, IdUsuario,
            N'Salida', -Cantidad, N'Confirmación de venta mostrador', SYSDATETIME()
        FROM @Salidas;
    END

    -- Confirmada -> Cancelada o Borrador: reintegrar stock (y anular pagos si pasa a Cancelada)
    IF EXISTS (
        SELECT 1 FROM deleted d INNER JOIN inserted i ON d.IdVentaRefaccion = i.IdVentaRefaccion
        WHERE d.Estado = N'Confirmada' AND i.Estado IN (N'Cancelada', N'Borrador')
    )
    BEGIN
        DECLARE @Entradas TABLE (IdVentaRefaccion INT, IdRefaccion INT, Cantidad INT, IdUsuario INT);
        INSERT INTO @Entradas
        SELECT i.IdVentaRefaccion, dv.IdRefaccion, SUM(dv.Cantidad), COALESCE(@IdUsr, i.IdUsuario)
        FROM inserted i
        INNER JOIN deleted d ON i.IdVentaRefaccion = d.IdVentaRefaccion
        INNER JOIN dbo.DetalleVenta dv ON i.IdVentaRefaccion = dv.IdVentaRefaccion
        WHERE d.Estado = N'Confirmada' AND i.Estado IN (N'Cancelada', N'Borrador')
        GROUP BY i.IdVentaRefaccion, dv.IdRefaccion, i.IdUsuario;

        UPDATE inv
        SET inv.Existencia = inv.Existencia + e.Cant,
            inv.FechaActualizacion = SYSDATETIME()
        FROM dbo.Inventario inv
        INNER JOIN (SELECT IdRefaccion, SUM(Cantidad) AS Cant FROM @Entradas GROUP BY IdRefaccion) e
            ON inv.IdRefaccion = e.IdRefaccion;

        INSERT INTO dbo.MovimientoInventario (
            IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario,
            TipoMovimiento, Cantidad, Motivo, FechaMovimiento
        )
        SELECT IdRefaccion, NULL, IdVentaRefaccion, NULL, IdUsuario,
            N'Entrada', Cantidad, N'Reingreso por cancelación/reversión de venta', SYSDATETIME()
        FROM @Entradas;

        UPDATE p
        SET p.Estado = N'Anulado'
        FROM dbo.Pago p
        INNER JOIN inserted i ON p.IdVentaRefaccion = i.IdVentaRefaccion
        INNER JOIN deleted d ON i.IdVentaRefaccion = d.IdVentaRefaccion
        WHERE d.Estado = N'Confirmada'
          AND i.Estado = N'Cancelada'
          AND p.Estado = N'Aplicado';
    END
END;
GO

-- Unico dueno del MERGE/UPSERT en Inventario y Kardex para partidas de Compra Confirmada (INSERT, UPDATE, DELETE).
CREATE OR ALTER TRIGGER dbo.trg_Stock_DetalleCompra
ON dbo.DetalleCompra
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted) RETURN;

    IF EXISTS (
        SELECT 1
        FROM (
            SELECT IdCompra FROM inserted
            UNION
            SELECT IdCompra FROM deleted
        ) cmp
        INNER JOIN dbo.Compra c ON cmp.IdCompra = c.IdCompra
        WHERE c.Estado = N'Cancelada'
    )
        THROW 50063, N'No se pueden modificar partidas de una compra cancelada.', 1;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    DECLARE @MovsCompra TABLE (
        IdCompra INT NOT NULL,
        IdRefaccion INT NOT NULL,
        DeltaStock INT NOT NULL
    );

    INSERT INTO @MovsCompra (IdCompra, IdRefaccion, DeltaStock)
    SELECT 
        x.IdCompra,
        x.IdRefaccion,
        SUM(x.Delta)
    FROM (
        SELECT i.IdCompra, i.IdRefaccion, i.Cantidad AS Delta
        FROM inserted i
        INNER JOIN dbo.Compra c ON i.IdCompra = c.IdCompra
        WHERE c.Estado = N'Confirmada'
        UNION ALL
        SELECT d.IdCompra, d.IdRefaccion, -d.Cantidad AS Delta
        FROM deleted d
        INNER JOIN dbo.Compra c ON d.IdCompra = c.IdCompra
        WHERE c.Estado = N'Confirmada'
    ) x
    GROUP BY x.IdCompra, x.IdRefaccion
    HAVING SUM(x.Delta) <> 0;

    IF NOT EXISTS (SELECT 1 FROM @MovsCompra) RETURN;

    IF EXISTS (
        SELECT 1
        FROM (SELECT IdRefaccion, SUM(DeltaStock) AS NetDelta FROM @MovsCompra GROUP BY IdRefaccion) mc
        LEFT JOIN dbo.Inventario inv ON mc.IdRefaccion = inv.IdRefaccion
        WHERE mc.NetDelta < 0
          AND (inv.IdInventario IS NULL OR (inv.Existencia + mc.NetDelta) < 0)
    )
        THROW 50069, N'La modificación o reversión de compra dejaría inventario negativo.', 1;

    MERGE dbo.Inventario AS tgt
    USING (SELECT IdRefaccion, SUM(DeltaStock) AS NetDelta FROM @MovsCompra GROUP BY IdRefaccion) AS src
    ON tgt.IdRefaccion = src.IdRefaccion
    WHEN MATCHED THEN
        UPDATE SET tgt.Existencia = tgt.Existencia + src.NetDelta,
                   tgt.FechaActualizacion = SYSDATETIME()
    WHEN NOT MATCHED AND src.NetDelta > 0 THEN
        INSERT (IdRefaccion, Existencia, FechaActualizacion)
        VALUES (src.IdRefaccion, src.NetDelta, SYSDATETIME());

    INSERT INTO dbo.MovimientoInventario (
        IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario,
        TipoMovimiento, Cantidad, Motivo, FechaMovimiento
    )
    SELECT 
        mc.IdRefaccion,
        mc.IdCompra,
        NULL,
        NULL,
        COALESCE(@IdUsr, c.IdUsuario),
        CASE WHEN mc.DeltaStock > 0 THEN N'Entrada' ELSE N'Salida' END,
        mc.DeltaStock,
        CASE WHEN mc.DeltaStock > 0 THEN N'Compra a proveedor ' + c.Folio ELSE N'Ajuste/Reversión en compra ' + c.Folio END,
        SYSDATETIME()
    FROM @MovsCompra mc
    INNER JOIN dbo.Compra c ON mc.IdCompra = c.IdCompra;
END;
GO

-- Gestiona transiciones de estado en Compra: Borrador->Confirmada suma stock, Confirmada->Cancelada revierte stock, prohibe salir de Cancelada.
CREATE OR ALTER TRIGGER dbo.trg_Inventario_Compra_Estado
ON dbo.Compra
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE(Estado) OR NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    IF EXISTS (
        SELECT 1
        FROM deleted d
        INNER JOIN inserted i ON d.IdCompra = i.IdCompra
        WHERE d.Estado = N'Cancelada' AND i.Estado <> N'Cancelada'
    )
        THROW 50064, N'No se puede cambiar el estado de una compra ya cancelada.', 1;

    DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

    -- Borrador -> Confirmada: sumar stock via MERGE
    IF EXISTS (
        SELECT 1 FROM deleted d INNER JOIN inserted i ON d.IdCompra = i.IdCompra
        WHERE d.Estado = N'Borrador' AND i.Estado = N'Confirmada'
    )
    BEGIN
        DECLARE @EntradasCompra TABLE (IdCompra INT, Folio NVARCHAR(40), IdRefaccion INT, Cantidad INT, IdUsuario INT);
        INSERT INTO @EntradasCompra
        SELECT i.IdCompra, i.Folio, dc.IdRefaccion, SUM(dc.Cantidad), COALESCE(@IdUsr, i.IdUsuario)
        FROM inserted i
        INNER JOIN deleted d ON i.IdCompra = d.IdCompra
        INNER JOIN dbo.DetalleCompra dc ON i.IdCompra = dc.IdCompra
        WHERE d.Estado = N'Borrador' AND i.Estado = N'Confirmada'
        GROUP BY i.IdCompra, i.Folio, dc.IdRefaccion, i.IdUsuario;

        MERGE dbo.Inventario AS tgt
        USING (SELECT IdRefaccion, SUM(Cantidad) AS Cant FROM @EntradasCompra GROUP BY IdRefaccion) AS src
        ON tgt.IdRefaccion = src.IdRefaccion
        WHEN MATCHED THEN
            UPDATE SET tgt.Existencia = tgt.Existencia + src.Cant,
                       tgt.FechaActualizacion = SYSDATETIME()
        WHEN NOT MATCHED THEN
            INSERT (IdRefaccion, Existencia, FechaActualizacion)
            VALUES (src.IdRefaccion, src.Cant, SYSDATETIME());

        INSERT INTO dbo.MovimientoInventario (
            IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario,
            TipoMovimiento, Cantidad, Motivo, FechaMovimiento
        )
        SELECT IdRefaccion, IdCompra, NULL, NULL, IdUsuario,
            N'Entrada', Cantidad, N'Confirmación de compra ' + Folio, SYSDATETIME()
        FROM @EntradasCompra;
    END

    -- Confirmada -> Cancelada o Borrador: revertir stock
    IF EXISTS (
        SELECT 1 FROM deleted d INNER JOIN inserted i ON d.IdCompra = i.IdCompra
        WHERE d.Estado = N'Confirmada' AND i.Estado IN (N'Cancelada', N'Borrador')
    )
    BEGIN
        DECLARE @SalidasCompra TABLE (IdCompra INT, Folio NVARCHAR(40), IdRefaccion INT, Cantidad INT, IdUsuario INT);
        INSERT INTO @SalidasCompra
        SELECT i.IdCompra, i.Folio, dc.IdRefaccion, SUM(dc.Cantidad), COALESCE(@IdUsr, i.IdUsuario)
        FROM inserted i
        INNER JOIN deleted d ON i.IdCompra = d.IdCompra
        INNER JOIN dbo.DetalleCompra dc ON i.IdCompra = dc.IdCompra
        WHERE d.Estado = N'Confirmada' AND i.Estado IN (N'Cancelada', N'Borrador')
        GROUP BY i.IdCompra, i.Folio, dc.IdRefaccion, i.IdUsuario;

        IF EXISTS (
            SELECT 1
            FROM (SELECT IdRefaccion, SUM(Cantidad) AS Cant FROM @SalidasCompra GROUP BY IdRefaccion) sc
            LEFT JOIN dbo.Inventario inv ON sc.IdRefaccion = inv.IdRefaccion
            WHERE inv.IdInventario IS NULL OR inv.Existencia < sc.Cant
        )
            THROW 50069, N'No hay stock suficiente para revertir/cancelar la compra.', 1;

        UPDATE inv
        SET inv.Existencia = inv.Existencia - sc.Cant,
            inv.FechaActualizacion = SYSDATETIME()
        FROM dbo.Inventario inv
        INNER JOIN (SELECT IdRefaccion, SUM(Cantidad) AS Cant FROM @SalidasCompra GROUP BY IdRefaccion) sc
            ON inv.IdRefaccion = sc.IdRefaccion;

        INSERT INTO dbo.MovimientoInventario (
            IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario,
            TipoMovimiento, Cantidad, Motivo, FechaMovimiento
        )
        SELECT IdRefaccion, IdCompra, NULL, NULL, IdUsuario,
            N'Salida', -Cantidad, N'Reversa por cancelación de compra ' + Folio, SYSDATETIME()
        FROM @SalidasCompra;
    END
END;
GO

-- 3. Disparadores de integridad referencial de negocio

-- Impide eliminar un cliente si tiene ordenes, equipos o ventas asociadas usando THROW sin ROLLBACK interno.
CREATE OR ALTER TRIGGER dbo.trg_PrevenirEliminar_ClienteConOrdenes
ON dbo.Cliente
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) RETURN;

    IF EXISTS (SELECT 1 FROM deleted d INNER JOIN dbo.OrdenServicio o ON d.IdCliente = o.IdCliente)
       OR EXISTS (SELECT 1 FROM deleted d INNER JOIN dbo.Equipo eq ON d.IdCliente = eq.IdCliente)
       OR EXISTS (SELECT 1 FROM deleted d INNER JOIN dbo.VentaRefaccion v ON d.IdCliente = v.IdCliente)
        THROW 50065, N'No se puede eliminar el cliente porque tiene equipos, órdenes de servicio o ventas asociadas. Utilice baja lógica (Activo = 0).', 1;

    DELETE FROM dbo.Cliente
    WHERE IdCliente IN (SELECT IdCliente FROM deleted);
END;
GO

-- Impide eliminar un equipo si tiene ordenes de servicio asociadas usando THROW sin ROLLBACK interno.
CREATE OR ALTER TRIGGER dbo.trg_PrevenirEliminar_EquipoConOrdenes
ON dbo.Equipo
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) RETURN;

    IF EXISTS (SELECT 1 FROM deleted d INNER JOIN dbo.OrdenServicio o ON d.IdEquipo = o.IdEquipo)
        THROW 50066, N'No se puede eliminar el equipo porque tiene órdenes de servicio asociadas. Utilice baja lógica (Activo = 0).', 1;

    DELETE FROM dbo.Equipo
    WHERE IdEquipo IN (SELECT IdEquipo FROM deleted);
END;
GO

-- 4. Disparador de historial de estados

-- Registra en HistorialEstadoOrden cambios directos de estado respetando SkipHistorialTrigger y usando SESSION_CONTEXT(N'IdUsuario').
CREATE OR ALTER TRIGGER dbo.trg_HistorialEstado_OrdenServicio
ON dbo.OrdenServicio
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    IF TRY_CAST(SESSION_CONTEXT(N'SkipHistorialTrigger') AS INT) = 1
        RETURN;

    IF UPDATE(IdEstadoOrden)
    BEGIN
        DECLARE @IdUsr INT = TRY_CAST(SESSION_CONTEXT(N'IdUsuario') AS INT);

        INSERT INTO dbo.HistorialEstadoOrden (IdOrdenServicio, IdEstadoAnterior, IdEstadoNuevo, IdUsuario, FechaCambio, Motivo)
        SELECT 
            i.IdOrdenServicio,
            d.IdEstadoOrden,
            i.IdEstadoOrden,
            COALESCE(@IdUsr, i.IdUsuarioRecepcion),
            SYSDATETIME(),
            N'Actualización automática de estado'
        FROM inserted i
        INNER JOIN deleted d ON i.IdOrdenServicio = d.IdOrdenServicio
        WHERE i.IdEstadoOrden <> d.IdEstadoOrden
          AND NOT EXISTS (
              SELECT 1 
              FROM dbo.HistorialEstadoOrden h 
              WHERE h.IdOrdenServicio = i.IdOrdenServicio 
                AND h.IdEstadoAnterior = d.IdEstadoOrden 
                AND h.IdEstadoNuevo = i.IdEstadoOrden
                AND DATEDIFF(SECOND, h.FechaCambio, SYSDATETIME()) <= 2
          );
    END
END;
GO
