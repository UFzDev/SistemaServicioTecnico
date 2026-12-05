USE ServicioTecnicoBD;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Transaccion para recepcion integral de orden de servicio (con tecnico y servicio opcionales)

CREATE OR ALTER PROCEDURE dbo.usp_Tx_RegistrarOrdenCompleta
    @IdCliente INT,
    @IdEquipo INT,
    @IdUsuarioRecepcion INT,
    @IdTecnicoResponsable INT = NULL,
    @FallaReportada NVARCHAR(1000),
    @Observaciones NVARCHAR(1000) = NULL,
    @DiagnosticoGeneral NVARCHAR(1000) = NULL,
    @Presupuesto DECIMAL(12,2) = 0.00,
    @FechaPrometida DATETIME2(0) = NULL,
    @IdServicio INT = NULL,
    @NuevoIdOrdenServicio INT OUTPUT,
    @FolioGenerado NVARCHAR(40) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        SET @FallaReportada = NULLIF(LTRIM(RTRIM(@FallaReportada)), N'');
        SET @Observaciones = NULLIF(LTRIM(RTRIM(@Observaciones)), N'');
        SET @DiagnosticoGeneral = NULLIF(LTRIM(RTRIM(@DiagnosticoGeneral)), N'');

        IF @FallaReportada IS NULL
            THROW 50005, N'La falla reportada es obligatoria.', 1;

        IF @Presupuesto IS NOT NULL AND @Presupuesto < 0
            THROW 50006, N'El presupuesto no puede ser negativo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Cliente WHERE IdCliente = @IdCliente AND Activo = 1)
            THROW 50001, N'El cliente especificado no existe o se encuentra inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Equipo WHERE IdEquipo = @IdEquipo AND IdCliente = @IdCliente AND Activo = 1)
            THROW 50002, N'El equipo no pertenece al cliente o se encuentra inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuarioRecepcion AND Activo = 1)
            THROW 50003, N'El usuario que recibe la orden no es válido o está inactivo.', 1;

        IF @IdTecnicoResponsable IS NOT NULL AND @IdTecnicoResponsable > 0
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Empleado WHERE IdEmpleado = @IdTecnicoResponsable AND Activo = 1 AND Puesto = N'Tecnico')
                THROW 50004, N'El técnico responsable asignado no es válido, está inactivo o no tiene puesto Técnico.', 1;
        END

        DECLARE @PrecioServicioBase DECIMAL(12,2) = NULL;
        DECLARE @NombreServicio NVARCHAR(160) = NULL;
        IF @IdServicio IS NOT NULL AND @IdServicio > 0
        BEGIN
            SELECT @NombreServicio = Nombre, @PrecioServicioBase = PrecioBase
            FROM dbo.Servicio
            WHERE IdServicio = @IdServicio AND Activo = 1;

            IF @NombreServicio IS NULL
                THROW 50007, N'El servicio inicial seleccionado no existe o está inactivo.', 1;
        END

        DECLARE @Ahora DATETIME2(0) = SYSDATETIME();
        IF @FechaPrometida IS NOT NULL AND @FechaPrometida < @Ahora
            THROW 50008, N'La fecha prometida no puede ser anterior a la fecha y hora actual del servidor.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuarioRecepcion;

        DECLARE @Seq INT = NEXT VALUE FOR dbo.seq_FolioOrden;
        SET @FolioGenerado = N'ORD-' + CAST(YEAR(@Ahora) AS NVARCHAR(4)) + N'-' +
            CASE WHEN @Seq < 10000 THEN RIGHT(N'0000' + CAST(@Seq AS NVARCHAR(12)), 4) ELSE CAST(@Seq AS NVARCHAR(12)) END;

        INSERT INTO dbo.OrdenServicio (
            Folio, IdCliente, IdEquipo, IdEstadoOrden, IdUsuarioRecepcion,
            FechaRecepcion, FechaPrometida, FallaReportada, Observaciones, Presupuesto, DiagnosticoGeneral
        )
        VALUES (
            @FolioGenerado, @IdCliente, @IdEquipo, 1, @IdUsuarioRecepcion,
            @Ahora, @FechaPrometida, @FallaReportada, @Observaciones, @Presupuesto, @DiagnosticoGeneral
        );

        SET @NuevoIdOrdenServicio = CAST(SCOPE_IDENTITY() AS INT);

        IF @IdTecnicoResponsable IS NOT NULL AND @IdTecnicoResponsable > 0
        BEGIN
            INSERT INTO dbo.OrdenTecnico (IdOrdenServicio, IdEmpleado, FechaAsignacion, EsResponsable)
            VALUES (@NuevoIdOrdenServicio, @IdTecnicoResponsable, @Ahora, 1);
        END

        IF @IdServicio IS NOT NULL AND @IdServicio > 0
        BEGIN
            INSERT INTO dbo.DetalleOrdenServicio (
                IdOrdenServicio, IdServicio, DescripcionTrabajo, Cantidad, PrecioUnitario, EstadoActividad, Obligatoria
            )
            VALUES (
                @NuevoIdOrdenServicio, @IdServicio, @NombreServicio, 1, @PrecioServicioBase, N'Pendiente', 1
            );
        END

        INSERT INTO dbo.HistorialEstadoOrden (IdOrdenServicio, IdEstadoAnterior, IdEstadoNuevo, IdUsuario, FechaCambio, Motivo)
        VALUES (@NuevoIdOrdenServicio, NULL, 1, @IdUsuarioRecepcion, @Ahora, N'Recepción de equipo y apertura de orden.');

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 1b. Transaccion atomica para Recepcion Rapida (Cliente + Equipo + OrdenServicio + Tecnico + Servicio)

CREATE OR ALTER PROCEDURE dbo.usp_Tx_RecepcionRapidaCompleta
    @NombreCliente NVARCHAR(120),
    @ApellidosCliente NVARCHAR(150) = NULL,
    @TelefonoCliente NVARCHAR(25) = NULL,
    @CorreoCliente NVARCHAR(254) = NULL,
    @DireccionCliente NVARCHAR(300) = NULL,
    @IdTipoEquipo INT,
    @IdMarca INT,
    @Modelo NVARCHAR(130),
    @NumeroSerie NVARCHAR(120) = NULL,
    @Caracteristicas NVARCHAR(500) = NULL,
    @IdUsuarioRecepcion INT,
    @IdTecnicoResponsable INT = NULL,
    @IdServicio INT = NULL,
    @FallaReportada NVARCHAR(1000),
    @Observaciones NVARCHAR(1000) = NULL,
    @Presupuesto DECIMAL(12,2) = 0.00,
    @FechaPrometida DATETIME2(0) = NULL,
    @NuevoIdCliente INT = NULL OUTPUT,
    @NuevoIdEquipo INT = NULL OUTPUT,
    @NuevoIdOrdenServicio INT = NULL OUTPUT,
    @FolioGenerado NVARCHAR(40) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        SET @NombreCliente = NULLIF(LTRIM(RTRIM(@NombreCliente)), N'');
        SET @ApellidosCliente = NULLIF(LTRIM(RTRIM(@ApellidosCliente)), N'');
        SET @TelefonoCliente = NULLIF(LTRIM(RTRIM(@TelefonoCliente)), N'');
        SET @CorreoCliente = NULLIF(LTRIM(RTRIM(@CorreoCliente)), N'');
        SET @DireccionCliente = NULLIF(LTRIM(RTRIM(@DireccionCliente)), N'');
        SET @Modelo = NULLIF(LTRIM(RTRIM(@Modelo)), N'');
        SET @NumeroSerie = NULLIF(LTRIM(RTRIM(@NumeroSerie)), N'');
        SET @Caracteristicas = NULLIF(LTRIM(RTRIM(@Caracteristicas)), N'');
        SET @FallaReportada = NULLIF(LTRIM(RTRIM(@FallaReportada)), N'');
        SET @Observaciones = NULLIF(LTRIM(RTRIM(@Observaciones)), N'');

        IF @NombreCliente IS NULL
            THROW 50001, N'El nombre del cliente es obligatorio.', 1;

        IF @Modelo IS NULL
            THROW 50002, N'El modelo del equipo es obligatorio.', 1;

        IF @FallaReportada IS NULL
            THROW 50005, N'La falla reportada es obligatoria.', 1;

        IF @Presupuesto IS NOT NULL AND @Presupuesto < 0
            THROW 50006, N'El presupuesto no puede ser negativo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.TipoEquipo WHERE IdTipoEquipo = @IdTipoEquipo AND Activo = 1)
            THROW 50002, N'El tipo de equipo seleccionado no existe o está inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Marca WHERE IdMarca = @IdMarca AND Activo = 1)
            THROW 50002, N'La marca seleccionada no existe o está inactiva.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuarioRecepcion AND Activo = 1)
            THROW 50003, N'El usuario de recepción no es válido o está inactivo.', 1;

        IF @IdTecnicoResponsable IS NOT NULL AND @IdTecnicoResponsable > 0
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Empleado WHERE IdEmpleado = @IdTecnicoResponsable AND Activo = 1 AND Puesto = N'Tecnico')
                THROW 50004, N'El técnico responsable asignado no es válido, está inactivo o no tiene puesto Técnico.', 1;
        END

        DECLARE @PrecioServicioBase DECIMAL(12,2) = NULL;
        DECLARE @NombreServicio NVARCHAR(160) = NULL;
        IF @IdServicio IS NOT NULL AND @IdServicio > 0
        BEGIN
            SELECT @NombreServicio = Nombre, @PrecioServicioBase = PrecioBase
            FROM dbo.Servicio
            WHERE IdServicio = @IdServicio AND Activo = 1;

            IF @NombreServicio IS NULL
                THROW 50007, N'El servicio seleccionado no existe o está inactivo.', 1;
        END

        DECLARE @Ahora DATETIME2(0) = SYSDATETIME();
        IF @FechaPrometida IS NOT NULL AND @FechaPrometida < @Ahora
            THROW 50008, N'La fecha prometida no puede ser anterior a la fecha y hora actual del servidor.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuarioRecepcion;

        INSERT INTO dbo.Cliente (Nombre, Apellidos, Telefono, Correo, Direccion, FechaRegistro, Activo)
        VALUES (@NombreCliente, @ApellidosCliente, @TelefonoCliente, @CorreoCliente, @DireccionCliente, @Ahora, 1);

        SET @NuevoIdCliente = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO dbo.Equipo (IdCliente, IdTipoEquipo, IdMarca, Modelo, NumeroSerie, Caracteristicas, FechaRegistro, Activo)
        VALUES (@NuevoIdCliente, @IdTipoEquipo, @IdMarca, @Modelo, @NumeroSerie, @Caracteristicas, @Ahora, 1);

        SET @NuevoIdEquipo = CAST(SCOPE_IDENTITY() AS INT);

        DECLARE @Seq INT = NEXT VALUE FOR dbo.seq_FolioOrden;
        SET @FolioGenerado = N'ORD-' + CAST(YEAR(@Ahora) AS NVARCHAR(4)) + N'-' +
            CASE WHEN @Seq < 10000 THEN RIGHT(N'0000' + CAST(@Seq AS NVARCHAR(12)), 4) ELSE CAST(@Seq AS NVARCHAR(12)) END;

        INSERT INTO dbo.OrdenServicio (
            Folio, IdCliente, IdEquipo, IdEstadoOrden, IdUsuarioRecepcion,
            FechaRecepcion, FechaPrometida, FallaReportada, Observaciones, Presupuesto
        )
        VALUES (
            @FolioGenerado, @NuevoIdCliente, @NuevoIdEquipo, 1, @IdUsuarioRecepcion,
            @Ahora, @FechaPrometida, @FallaReportada, @Observaciones, @Presupuesto
        );

        SET @NuevoIdOrdenServicio = CAST(SCOPE_IDENTITY() AS INT);

        IF @IdTecnicoResponsable IS NOT NULL AND @IdTecnicoResponsable > 0
        BEGIN
            INSERT INTO dbo.OrdenTecnico (IdOrdenServicio, IdEmpleado, FechaAsignacion, EsResponsable)
            VALUES (@NuevoIdOrdenServicio, @IdTecnicoResponsable, @Ahora, 1);
        END

        IF @IdServicio IS NOT NULL AND @IdServicio > 0
        BEGIN
            INSERT INTO dbo.DetalleOrdenServicio (
                IdOrdenServicio, IdServicio, DescripcionTrabajo, Cantidad, PrecioUnitario, EstadoActividad, Obligatoria
            )
            VALUES (
                @NuevoIdOrdenServicio, @IdServicio, @NombreServicio, 1, @PrecioServicioBase, N'Pendiente', 1
            );
        END

        INSERT INTO dbo.HistorialEstadoOrden (IdOrdenServicio, IdEstadoAnterior, IdEstadoNuevo, IdUsuario, FechaCambio, Motivo)
        VALUES (@NuevoIdOrdenServicio, NULL, 1, @IdUsuarioRecepcion, @Ahora, N'Recepción rápida integral en mostrador.');

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 2. Transaccion para consumo de refacciones con verificacion de stock disponible

CREATE OR ALTER PROCEDURE dbo.usp_Tx_ConsumirRefaccionEnOrden
    @IdOrdenServicio INT,
    @IdRefaccion INT,
    @Cantidad INT,
    @IdUsuario INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @Cantidad IS NULL OR @Cantidad <= 0
            THROW 50010, N'La cantidad de refacciones a consumir debe ser mayor a cero.', 1;

        IF @IdUsuario IS NOT NULL
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
                THROW 50014, N'El usuario ejecutor no existe o está inactivo.', 1;
            EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;
        END

        DECLARE @EsFinal BIT;
        SELECT @EsFinal = eo.EsFinal
        FROM dbo.OrdenServicio o WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE o.IdOrdenServicio = @IdOrdenServicio;

        IF @EsFinal IS NULL OR @EsFinal = 1
            THROW 50011, N'La orden de servicio no existe, ya fue entregada o está cancelada.', 1;

        DECLARE @PrecioUnitario DECIMAL(12,2);
        SELECT @PrecioUnitario = PrecioVenta
        FROM dbo.Refaccion
        WHERE IdRefaccion = @IdRefaccion AND Activo = 1;

        IF @PrecioUnitario IS NULL
            THROW 50015, N'La refacción no existe o se encuentra inactiva.', 1;

        DECLARE @StockActual INT;
        SELECT @StockActual = Existencia
        FROM dbo.Inventario WITH (UPDLOCK, HOLDLOCK)
        WHERE IdRefaccion = @IdRefaccion;

        IF @StockActual IS NULL
            THROW 50012, N'La refacción no tiene registro en el inventario.', 1;

        IF @StockActual < @Cantidad
            THROW 50013, N'Existencia insuficiente en inventario para cubrir la solicitud.', 1;

        INSERT INTO dbo.OrdenRefaccion (IdOrdenServicio, IdRefaccion, Cantidad, PrecioUnitario)
        VALUES (@IdOrdenServicio, @IdRefaccion, @Cantidad, @PrecioUnitario);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 2b. Transaccion para quitar una refaccion consumida en una orden no final (dispara reintegro y Kardex via trigger)

CREATE OR ALTER PROCEDURE dbo.usp_Tx_QuitarRefaccionOrden
    @IdOrdenRefaccion INT,
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50014, N'El usuario ejecutor no existe o está inactivo.', 1;

        DECLARE @EsFinal BIT;
        SELECT @EsFinal = eo.EsFinal
        FROM dbo.OrdenRefaccion orf WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.OrdenServicio o ON orf.IdOrdenServicio = o.IdOrdenServicio
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE orf.IdOrdenRefaccion = @IdOrdenRefaccion;

        IF @EsFinal IS NULL
            THROW 50016, N'La partida de refacción especificada no existe en la orden.', 1;

        IF @EsFinal = 1
            THROW 50011, N'No se pueden retirar refacciones de una orden ya entregada o cancelada.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        DELETE FROM dbo.OrdenRefaccion
        WHERE IdOrdenRefaccion = @IdOrdenRefaccion;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 3. Transaccion para compras a proveedor (inventario/Kardex delegados exclusivamente a trg_Stock_DetalleCompra)

CREATE OR ALTER PROCEDURE dbo.usp_Tx_RegistrarCompraProveedor
    @IdProveedor INT,
    @IdUsuario INT,
    @IdRefaccion INT,
    @Cantidad INT,
    @CostoUnitario DECIMAL(12,2),
    @Observaciones NVARCHAR(500) = NULL,
    @NuevoIdCompra INT OUTPUT,
    @FolioGenerado NVARCHAR(40) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @Cantidad IS NULL OR @Cantidad <= 0 OR @CostoUnitario IS NULL OR @CostoUnitario <= 0
            THROW 50020, N'La cantidad y el costo unitario de la compra deben ser mayores a cero.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Proveedor WHERE IdProveedor = @IdProveedor AND Activo = 1)
            THROW 50021, N'El proveedor especificado no existe o se encuentra inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50023, N'El usuario ejecutor no existe o se encuentra inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Refaccion WHERE IdRefaccion = @IdRefaccion AND Activo = 1)
            THROW 50022, N'La refacción especificada no existe o se encuentra inactiva.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        DECLARE @Ahora DATETIME2(0) = SYSDATETIME();
        DECLARE @Seq INT = NEXT VALUE FOR dbo.seq_FolioCompra;
        SET @FolioGenerado = N'COM-' + CAST(YEAR(@Ahora) AS NVARCHAR(4)) + N'-' +
            CASE WHEN @Seq < 10000 THEN RIGHT(N'0000' + CAST(@Seq AS NVARCHAR(12)), 4) ELSE CAST(@Seq AS NVARCHAR(12)) END;

        INSERT INTO dbo.Compra (Folio, IdProveedor, IdUsuario, FechaCompra, Estado, Observaciones)
        VALUES (@FolioGenerado, @IdProveedor, @IdUsuario, @Ahora, N'Confirmada', NULLIF(LTRIM(RTRIM(@Observaciones)), N''));

        SET @NuevoIdCompra = CAST(SCOPE_IDENTITY() AS INT);

        -- El trigger trg_Stock_DetalleCompra realiza el MERGE/UPSERT en Inventario y MovimientoInventario (unico dueno)
        INSERT INTO dbo.DetalleCompra (IdCompra, IdRefaccion, Cantidad, CostoUnitario)
        VALUES (@NuevoIdCompra, @IdRefaccion, @Cantidad, @CostoUnitario);

        UPDATE dbo.Refaccion
        SET CostoReferencia = @CostoUnitario
        WHERE IdRefaccion = @IdRefaccion;

        UPDATE dbo.RefaccionProveedor
        SET UltimoCosto = @CostoUnitario
        WHERE IdRefaccion = @IdRefaccion
          AND IdProveedor = @IdProveedor;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 4. Transaccion para venta directa de refaccion en mostrador

CREATE OR ALTER PROCEDURE dbo.usp_Tx_RegistrarVentaMostrador
    @IdCliente INT,
    @IdUsuario INT,
    @IdRefaccion INT,
    @Cantidad INT,
    @IdMetodoPago INT,
    @Observaciones NVARCHAR(500) = NULL,
    @NuevoIdVenta INT OUTPUT,
    @FolioGenerado NVARCHAR(40) = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @Cantidad IS NULL OR @Cantidad <= 0
            THROW 50030, N'La cantidad de refacciones a vender debe ser mayor a cero.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Cliente WHERE IdCliente = @IdCliente AND Activo = 1)
            THROW 50033, N'El cliente especificado no existe o se encuentra inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50034, N'El usuario vendedor no existe o se encuentra inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.MetodoPago WHERE IdMetodoPago = @IdMetodoPago AND Activo = 1)
            THROW 50035, N'El método de pago especificado no existe o se encuentra inactivo.', 1;

        DECLARE @PrecioUnitario DECIMAL(12,2);
        SELECT @PrecioUnitario = PrecioVenta
        FROM dbo.Refaccion
        WHERE IdRefaccion = @IdRefaccion AND Activo = 1;

        IF @PrecioUnitario IS NULL
            THROW 50036, N'La refacción especificada no existe o se encuentra inactiva.', 1;

        IF @PrecioUnitario <= 0
            THROW 50032, N'La refacción debe tener un precio de venta mayor a cero para poder venderse en mostrador.', 1;

        DECLARE @StockActual INT;
        SELECT @StockActual = Existencia
        FROM dbo.Inventario WITH (UPDLOCK, HOLDLOCK)
        WHERE IdRefaccion = @IdRefaccion;

        IF @StockActual IS NULL OR @StockActual < @Cantidad
            THROW 50031, N'Stock insuficiente para concretar la venta de mostrador.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        DECLARE @Ahora DATETIME2(0) = SYSDATETIME();
        DECLARE @Seq INT = NEXT VALUE FOR dbo.seq_FolioVenta;
        SET @FolioGenerado = N'VTA-' + CAST(YEAR(@Ahora) AS NVARCHAR(4)) + N'-' +
            CASE WHEN @Seq < 10000 THEN RIGHT(N'0000' + CAST(@Seq AS NVARCHAR(12)), 4) ELSE CAST(@Seq AS NVARCHAR(12)) END;

        INSERT INTO dbo.VentaRefaccion (Folio, IdCliente, IdUsuario, FechaVenta, Estado, Observaciones)
        VALUES (
            @FolioGenerado,
            @IdCliente,
            @IdUsuario,
            @Ahora,
            N'Confirmada',
            COALESCE(NULLIF(LTRIM(RTRIM(@Observaciones)), N''), N'Venta mostrador de refacción')
        );

        SET @NuevoIdVenta = CAST(SCOPE_IDENTITY() AS INT);

        INSERT INTO dbo.DetalleVenta (IdVentaRefaccion, IdRefaccion, Cantidad, PrecioUnitario)
        VALUES (@NuevoIdVenta, @IdRefaccion, @Cantidad, @PrecioUnitario);

        DECLARE @TotalVenta DECIMAL(12,2) = @Cantidad * @PrecioUnitario;

        INSERT INTO dbo.Pago (
            IdOrdenServicio, IdVentaRefaccion, IdMetodoPago, IdUsuario,
            Importe, FechaPago, Referencia, Estado
        )
        VALUES (
            NULL, @NuevoIdVenta, @IdMetodoPago, @IdUsuario,
            @TotalVenta, @Ahora, N'Pago en caja ' + @FolioGenerado, N'Aplicado'
        );

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 5. Transaccion para liquidacion y entrega de orden de servicio (con UPDLOCK, HOLDLOCK y sin doble historial)

CREATE OR ALTER PROCEDURE dbo.usp_Tx_FinalizarYEntregarOrden
    @IdOrdenServicio INT,
    @IdUsuario INT,
    @IdMetodoPago INT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50044, N'El usuario ejecutor no existe o se encuentra inactivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.MetodoPago WHERE IdMetodoPago = @IdMetodoPago AND Activo = 1)
            THROW 50045, N'El método de pago especificado no existe o se encuentra inactivo.', 1;

        DECLARE @EstadoActual INT, @EsFinal BIT;
        SELECT 
            @EstadoActual = o.IdEstadoOrden,
            @EsFinal = eo.EsFinal
        FROM dbo.OrdenServicio o WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE o.IdOrdenServicio = @IdOrdenServicio;

        IF @EstadoActual IS NULL
            THROW 50040, N'La orden de servicio especificada no existe.', 1;

        IF @EstadoActual = 8
            THROW 50041, N'La orden de servicio ya fue entregada anteriormente.', 1;

        IF @EstadoActual = 9 OR @EsFinal = 1
            THROW 50042, N'La orden de servicio está cancelada o en estado final.', 1;

        DECLARE @SaldoPendiente DECIMAL(12,2) = dbo.fn_SaldoPendienteOrden(@IdOrdenServicio);

        IF @SaldoPendiente < 0.00
            THROW 50043, N'La orden presenta un saldo pagado superior al costo calculado; revise los pagos antes de entregar.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        IF @SaldoPendiente > 0.00
        BEGIN
            INSERT INTO dbo.Pago (
                IdOrdenServicio, IdVentaRefaccion, IdMetodoPago, IdUsuario,
                Importe, FechaPago, Referencia, Estado
            )
            VALUES (
                @IdOrdenServicio, NULL, @IdMetodoPago, @IdUsuario,
                @SaldoPendiente, SYSDATETIME(), N'Finiquito de orden al entregar', N'Aplicado'
            );
        END

        UPDATE dbo.OrdenTecnico
        SET FechaFin = SYSDATETIME()
        WHERE IdOrdenServicio = @IdOrdenServicio
          AND FechaFin IS NULL;

        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 1;

        INSERT INTO dbo.HistorialEstadoOrden (
            IdOrdenServicio, IdEstadoAnterior, IdEstadoNuevo, IdUsuario, FechaCambio, Motivo
        )
        VALUES (
            @IdOrdenServicio, @EstadoActual, 8, @IdUsuario, SYSDATETIME(), N'Equipo liquidado y entregado al cliente satisfactoriamente.'
        );

        UPDATE dbo.OrdenServicio
        SET IdEstadoOrden = 8,
            FechaEntrega = SYSDATETIME()
        WHERE IdOrdenServicio = @IdOrdenServicio;

        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 0;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 0;
        THROW;
    END CATCH
END;
GO

-- 6. Transaccion para cancelacion de orden (reintegra refacciones, anula pagos, cancela servicios y cierra tecnicos)

CREATE OR ALTER PROCEDURE dbo.usp_Tx_CancelarOrdenServicio
    @IdOrdenServicio INT,
    @IdUsuario INT,
    @Motivo NVARCHAR(400) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        SET @Motivo = NULLIF(LTRIM(RTRIM(@Motivo)), N'');
        IF @Motivo IS NULL
            THROW 50053, N'Debe especificar un motivo de cancelación.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdUsuario AND Activo = 1)
            THROW 50054, N'El usuario ejecutor no existe o está inactivo.', 1;

        DECLARE @EstadoActual INT, @EsFinal BIT;
        SELECT 
            @EstadoActual = o.IdEstadoOrden,
            @EsFinal = eo.EsFinal
        FROM dbo.OrdenServicio o WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
        WHERE o.IdOrdenServicio = @IdOrdenServicio;

        IF @EstadoActual IS NULL
            THROW 50050, N'La orden de servicio especificada no existe.', 1;

        IF @EstadoActual = 8
            THROW 50051, N'No se puede cancelar una orden que ya fue entregada.', 1;

        IF @EstadoActual = 9 OR @EsFinal = 1
            THROW 50052, N'La orden de servicio ya se encuentra cancelada o en estado final.', 1;

        EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;

        IF EXISTS (SELECT 1 FROM dbo.OrdenRefaccion WHERE IdOrdenServicio = @IdOrdenServicio)
        BEGIN
            UPDATE inv
            SET inv.Existencia = inv.Existencia + orf.CantidadReintegrada,
                inv.FechaActualizacion = SYSDATETIME()
            FROM dbo.Inventario inv WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN (
                SELECT IdRefaccion, SUM(Cantidad) AS CantidadReintegrada
                FROM dbo.OrdenRefaccion
                WHERE IdOrdenServicio = @IdOrdenServicio
                GROUP BY IdRefaccion
            ) orf ON inv.IdRefaccion = orf.IdRefaccion;

            INSERT INTO dbo.MovimientoInventario (
                IdRefaccion, IdCompra, IdVentaRefaccion, IdOrdenServicio, IdUsuario,
                TipoMovimiento, Cantidad, Motivo, FechaMovimiento
            )
            SELECT
                orf.IdRefaccion,
                NULL,
                NULL,
                @IdOrdenServicio,
                @IdUsuario,
                N'Entrada',
                SUM(orf.Cantidad),
                N'Reingreso por cancelación de orden #' + CAST(@IdOrdenServicio AS NVARCHAR(20)),
                SYSDATETIME()
            FROM dbo.OrdenRefaccion orf
            WHERE orf.IdOrdenServicio = @IdOrdenServicio
            GROUP BY orf.IdRefaccion;
        END

        UPDATE dbo.DetalleOrdenServicio
        SET EstadoActividad = N'Cancelada',
            FechaFinalizacion = NULL
        WHERE IdOrdenServicio = @IdOrdenServicio
          AND EstadoActividad <> N'Cancelada';

        UPDATE dbo.Pago
        SET Estado = N'Anulado'
        WHERE IdOrdenServicio = @IdOrdenServicio
          AND Estado = N'Aplicado';

        UPDATE dbo.OrdenTecnico
        SET FechaFin = SYSDATETIME()
        WHERE IdOrdenServicio = @IdOrdenServicio
          AND FechaFin IS NULL;

        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 1;

        INSERT INTO dbo.HistorialEstadoOrden (
            IdOrdenServicio, IdEstadoAnterior, IdEstadoNuevo, IdUsuario, FechaCambio, Motivo
        )
        VALUES (
            @IdOrdenServicio, @EstadoActual, 9, @IdUsuario, SYSDATETIME(), @Motivo
        );

        UPDATE dbo.OrdenServicio
        SET IdEstadoOrden = 9
        WHERE IdOrdenServicio = @IdOrdenServicio;

        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 0;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        EXEC sys.sp_set_session_context @key = N'SkipHistorialTrigger', @value = 0;
        THROW;
    END CATCH
END;
GO

-- Permisos de procedimientos transaccionales cuando los roles de 07_Seguridad.sql ya existen
IF DATABASE_PRINCIPAL_ID('Rol_Tecnico') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Tecnico;
    GRANT EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_Tx_RegistrarOrdenCompleta TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_Tx_RecepcionRapidaCompleta TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_Tx_RegistrarCompraProveedor TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Tecnico;
    DENY EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Tecnico;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Operador') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_Tx_RegistrarOrdenCompleta TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_Tx_RecepcionRapidaCompleta TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Operador;
    GRANT EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Operador;
    DENY EXECUTE ON dbo.usp_Tx_RegistrarCompraProveedor TO Rol_Operador;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Recepcionista') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_Tx_RegistrarOrdenCompleta TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_Tx_RecepcionRapidaCompleta TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Recepcionista;
    GRANT EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Recepcionista;
    DENY EXECUTE ON dbo.usp_Tx_RegistrarCompraProveedor TO Rol_Recepcionista;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Supervisor') IS NOT NULL
BEGIN
    GRANT EXECUTE ON dbo.usp_Tx_RegistrarOrdenCompleta TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_Tx_RecepcionRapidaCompleta TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_Tx_RegistrarCompraProveedor TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Supervisor;
    GRANT EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Supervisor;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Auditor') IS NOT NULL
BEGIN
    DENY EXECUTE ON dbo.usp_Tx_RegistrarOrdenCompleta TO Rol_Auditor;
    DENY EXECUTE ON dbo.usp_Tx_RecepcionRapidaCompleta TO Rol_Auditor;
    DENY EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Auditor;
    DENY EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Auditor;
    DENY EXECUTE ON dbo.usp_Tx_RegistrarCompraProveedor TO Rol_Auditor;
    DENY EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Auditor;
    DENY EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Auditor;
    DENY EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Auditor;
END
GO

IF DATABASE_PRINCIPAL_ID('Rol_Consulta') IS NOT NULL
BEGIN
    DENY EXECUTE ON dbo.usp_Tx_RegistrarOrdenCompleta TO Rol_Consulta;
    DENY EXECUTE ON dbo.usp_Tx_RecepcionRapidaCompleta TO Rol_Consulta;
    DENY EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Consulta;
    DENY EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Consulta;
    DENY EXECUTE ON dbo.usp_Tx_RegistrarCompraProveedor TO Rol_Consulta;
    DENY EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Consulta;
    DENY EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Consulta;
    DENY EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Consulta;
END
GO
