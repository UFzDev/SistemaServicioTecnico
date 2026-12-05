USE ServicioTecnicoBD;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Pruebas de violacion de restricciones CHECK, UNIQUE y FOREIGN KEY (con aserciones THROW)

-- Prueba 01: Intentar registrar un cliente con nombre en blanco (viola CK_Cliente_Nombre).
BEGIN TRY
    INSERT INTO dbo.Cliente (Nombre, Apellidos, Telefono) VALUES (N'   ', N'Pérez', N'5550001111');
    THROW 59001, N'Fallo Prueba 01: Se permitió insertar un cliente con nombre en blanco.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 1 AS CasoPrueba, N'CK_Cliente_Nombre' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 02: Intentar registrar un cliente con correo duplicado (viola indice unico UX_Cliente_Correo).
BEGIN TRY
    DECLARE @CorreoExistente NVARCHAR(254) = (SELECT TOP 1 Correo FROM dbo.Cliente WHERE Correo IS NOT NULL);
    INSERT INTO dbo.Cliente (Nombre, Apellidos, Correo) VALUES (N'Duplicado', N'Test', @CorreoExistente);
    THROW 59001, N'Fallo Prueba 02: Se permitió insertar correo duplicado en Cliente.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 2 AS CasoPrueba, N'UX_Cliente_Correo' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 03: Intentar registrar un empleado con puesto no permitido (viola CK_Empleado_Puesto).
BEGIN TRY
    INSERT INTO dbo.Empleado (Nombre, Apellidos, Puesto) VALUES (N'Pedro', N'Gómez', N'GerenteGeneral');
    THROW 59001, N'Fallo Prueba 03: Se permitió insertar puesto inválido en Empleado.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 3 AS CasoPrueba, N'CK_Empleado_Puesto' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 04: Intentar registrar un servicio con precio base negativo (viola CK_Servicio_PrecioBase).
BEGIN TRY
    INSERT INTO dbo.Servicio (IdCategoriaServicio, Nombre, PrecioBase) VALUES (1, N'Servicio Inválido', -150.00);
    THROW 59001, N'Fallo Prueba 04: Se permitió insertar servicio con precio negativo.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 4 AS CasoPrueba, N'CK_Servicio_PrecioBase' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 05: Intentar registrar una refaccion con SKU duplicado (viola UQ_Refaccion_SKU).
BEGIN TRY
    DECLARE @SKUExistente NVARCHAR(60) = (SELECT TOP 1 SKU FROM dbo.Refaccion);
    INSERT INTO dbo.Refaccion (IdCategoriaRefaccion, SKU, Nombre, CostoReferencia, PrecioVenta)
    VALUES (1, @SKUExistente, N'Refacción Duplicada', 100, 200);
    THROW 59001, N'Fallo Prueba 05: Se permitió insertar SKU duplicado en Refaccion.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 5 AS CasoPrueba, N'UQ_Refaccion_SKU' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 06: Intentar insertar una orden con un equipo que pertenece a otro cliente (viola FK_Orden_EquipoCliente).
BEGIN TRY
    INSERT INTO dbo.OrdenServicio (Folio, IdCliente, IdEquipo, IdEstadoOrden, FallaReportada)
    VALUES (N'ORD-ERR-0001', 2, 1, 1, N'Falla de prueba con cliente cruzado');
    THROW 59001, N'Fallo Prueba 06: Se permitió asociar equipo de otro cliente en OrdenServicio.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 6 AS CasoPrueba, N'FK_Orden_EquipoCliente' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 07: Intentar insertar una orden con fecha de entrega anterior a la recepcion (viola CK_Orden_Fechas).
BEGIN TRY
    INSERT INTO dbo.OrdenServicio (Folio, IdCliente, IdEquipo, IdEstadoOrden, FechaRecepcion, FechaEntrega, FallaReportada)
    VALUES (N'ORD-ERR-0002', 1, 1, 1, '2026-05-10', '2026-05-01', N'Falla de prueba con fechas invertidas');
    THROW 59001, N'Fallo Prueba 07: Se permitió FechaEntrega anterior a FechaRecepcion.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 7 AS CasoPrueba, N'CK_Orden_Fechas' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 08: Intentar registrar un pago sin asociarlo ni a orden ni a venta (viola CK_Pago_Destino).
BEGIN TRY
    INSERT INTO dbo.Pago (IdOrdenServicio, IdVentaRefaccion, IdMetodoPago, Importe)
    VALUES (NULL, NULL, 1, 500.00);
    THROW 59001, N'Fallo Prueba 08: Se permitió Pago sin destino.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 8 AS CasoPrueba, N'CK_Pago_Destino' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 09: Intentar registrar un pago con importe cero o negativo (viola CK_Pago_Importe).
BEGIN TRY
    INSERT INTO dbo.Pago (IdOrdenServicio, IdVentaRefaccion, IdMetodoPago, Importe)
    VALUES (1, NULL, 1, -50.00);
    THROW 59001, N'Fallo Prueba 09: Se permitió Pago negativo.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 9 AS CasoPrueba, N'CK_Pago_Importe' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 10: Intentar dejar una existencia negativa en inventario directamente (viola CK_Inventario_Existencia).
BEGIN TRY
    UPDATE dbo.Inventario SET Existencia = -5 WHERE IdRefaccion = 1;
    THROW 59001, N'Fallo Prueba 10: Se permitió Inventario negativo.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 10 AS CasoPrueba, N'CK_Inventario_Existencia' AS RestriccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- 2. Pruebas de Funciones, Vistas y Procedimientos Almacenados

-- Prueba 11: Validar inicio de sesion con salt+SHA2_512 (admin/admin123), Unicode >100 chars y rechazo de empleado inactivo.
DECLARE @AuditAntesLogin INT = (SELECT COUNT(*) FROM dbo.Auditoria WHERE TablaAfectada = N'Usuario');
DECLARE @LoginAdmin TABLE (
    IdUsuario INT, NombreUsuario NVARCHAR(80), IdEmpleado INT,
    NombreEmpleado NVARCHAR(275), Puesto NVARCHAR(25), IdRol INT, Rol NVARCHAR(70)
);
INSERT INTO @LoginAdmin
EXEC dbo.usp_ValidarLogin @NombreUsuario = N'admin', @Contrasena = N'admin123';

IF (SELECT COUNT(*) FROM @LoginAdmin WHERE NombreUsuario = N'admin' AND Rol = N'Administrador') <> 1
    THROW 59002, N'Fallo Prueba 11: usp_ValidarLogin no autenticó a admin/admin123.', 1;

-- Verificar que UltimoAcceso no genero ruido en Auditoria (MED-08)
IF (SELECT COUNT(*) FROM dbo.Auditoria WHERE TablaAfectada = N'Usuario') <> @AuditAntesLogin
    THROW 59002, N'Fallo Prueba 11: UltimoAcceso disparó inserción ruidosa en Auditoria.', 1;

-- Verificar rechazo de usuario inactivo (fvega) en usp_ObtenerSaltUsuario y usp_ValidarLogin
DECLARE @SaltInactivo TABLE (IdUsuario INT, SaltContrasena VARBINARY(64), Activo BIT);
INSERT INTO @SaltInactivo EXEC dbo.usp_ObtenerSaltUsuario @NombreUsuario = N'fvega';
IF EXISTS (SELECT 1 FROM @SaltInactivo)
    THROW 59002, N'Fallo Prueba 11: usp_ObtenerSaltUsuario devolvió salt para usuario inactivo.', 1;

DECLARE @LoginInactivo TABLE (
    IdUsuario INT, NombreUsuario NVARCHAR(80), IdEmpleado INT,
    NombreEmpleado NVARCHAR(275), Puesto NVARCHAR(25), IdRol INT, Rol NVARCHAR(70)
);
INSERT INTO @LoginInactivo EXEC dbo.usp_ValidarLogin @NombreUsuario = N'fvega', @Contrasena = N'Tec#2026!Vega';
IF EXISTS (SELECT 1 FROM @LoginInactivo)
    THROW 59002, N'Fallo Prueba 11: Se permitió login de usuario inactivo.', 1;

-- Verificar Unicode (>100 caracteres) y rechazo de empleado inactivo con Usuario.Activo=1 en transaccion revertida
BEGIN TRANSACTION;
    DECLARE @PassLarga1 NVARCHAR(256) = REPLICATE(N'A', 100) + N'€Clave12345';
    DECLARE @PassLarga2 NVARCHAR(256) = REPLICATE(N'A', 100) + N'€Clave99999';
    DECLARE @SaltUni VARBINARY(64) = CRYPT_GEN_RANDOM(32);
    DECLARE @HashUni VARBINARY(64) = HASHBYTES('SHA2_512', @SaltUni + CAST(@PassLarga1 AS VARBINARY(MAX)));
    DECLARE @r INT = 1;
    WHILE @r <= 999 BEGIN SET @HashUni = HASHBYTES('SHA2_512', @HashUni + @SaltUni); SET @r += 1; END;

    EXEC dbo.usp_UsuarioGuardar
        @IdUsuario = 0,
        @Nombre = N'Prueba',
        @Apellidos = N'Unicode Largo',
        @Puesto = N'Tecnico',
        @NombreUsuario = N'pruebau',
        @HashContrasena = @HashUni,
        @SaltContrasena = @SaltUni,
        @RolNombre = N'Tecnico',
        @Correo = N'pruebau@serviciotecnico.com',
        @Activo = 1,
        @IdUsuarioEjecutor = 1;

    DECLARE @LoginUniOK TABLE (IdUsuario INT, NombreUsuario NVARCHAR(80), IdEmpleado INT, NombreEmpleado NVARCHAR(275), Puesto NVARCHAR(25), IdRol INT, Rol NVARCHAR(70));
    INSERT INTO @LoginUniOK EXEC dbo.usp_ValidarLogin @NombreUsuario = N'pruebau', @Contrasena = @PassLarga1;
    IF NOT EXISTS (SELECT 1 FROM @LoginUniOK)
        THROW 59002, N'Fallo Prueba 11: Falló login con contraseña Unicode > 100 caracteres.', 1;

    DECLARE @LoginUniFail TABLE (IdUsuario INT, NombreUsuario NVARCHAR(80), IdEmpleado INT, NombreEmpleado NVARCHAR(275), Puesto NVARCHAR(25), IdRol INT, Rol NVARCHAR(70));
    INSERT INTO @LoginUniFail EXEC dbo.usp_ValidarLogin @NombreUsuario = N'pruebau', @Contrasena = @PassLarga2;
    IF EXISTS (SELECT 1 FROM @LoginUniFail)
        THROW 59002, N'Fallo Prueba 11: Truncamiento aceptó contraseña distinta > 100 caracteres.', 1;

    -- Desactivar solo Empleado.Activo = 0 manteniendo Usuario.Activo = 1 -> debe bloquear login
    UPDATE dbo.Empleado SET Activo = 0 WHERE Correo = N'pruebau@serviciotecnico.com';
    DECLARE @LoginEmpInact TABLE (IdUsuario INT, NombreUsuario NVARCHAR(80), IdEmpleado INT, NombreEmpleado NVARCHAR(275), Puesto NVARCHAR(25), IdRol INT, Rol NVARCHAR(70));
    INSERT INTO @LoginEmpInact EXEC dbo.usp_ValidarLogin @NombreUsuario = N'pruebau', @Contrasena = @PassLarga1;
    IF EXISTS (SELECT 1 FROM @LoginEmpInact)
        THROW 59002, N'Fallo Prueba 11: Se permitió login con Empleado.Activo = 0.', 1;
ROLLBACK TRANSACTION;

SELECT * FROM @LoginAdmin;
GO

-- Prueba 12: Evaluar funciones escalares de costo total, saldo pendiente, garantia y clasificacion de cliente.
IF dbo.fn_CostoTotalOrden(1) <> 970.00 OR dbo.fn_SaldoPendienteOrden(1) <> 0.00
    THROW 59003, N'Fallo Prueba 12: Costo o saldo de Orden 1 inconsistente.', 1;

SELECT 
    1 AS IdOrdenEvaluada,
    dbo.fn_CostoTotalOrden(1) AS CostoTotalOrden,
    dbo.fn_SaldoPendienteOrden(1) AS SaldoPendiente,
    dbo.fn_DiasGarantiaRestantes(1) AS DiasGarantiaRestantes,
    dbo.fn_ClasificacionCliente(1) AS ClasificacionCliente1;
GO

-- Prueba 13: Consultar funciones con valores de tabla para historial de cliente, tecnico y catalogo por categoria.
SELECT TOP 3 * FROM dbo.fn_HistorialOrdenesCliente(1);
SELECT TOP 3 * FROM dbo.fn_HistorialTecnicoCliente(1);
SELECT TOP 3 * FROM dbo.fn_RefaccionesPorCategoria(1);
GO

-- Prueba 14: Consultar vistas operativas, relacionales, tecnicas y gerenciales.
SELECT TOP 3 IdOrdenServicio, Folio, Cliente, EstadoActual, TecnicoAsignado FROM dbo.vw_OrdenesTallerActivas;
SELECT TOP 3 SKU, Refaccion, Existencia, EstadoStock FROM dbo.vw_InventarioStockAlerta;
SELECT TOP 3 Anio, MesNombre, IngresoTotal FROM dbo.vw_ReporteIngresosMensuales;
SELECT TOP 3 IdOrdenServicio, Folio, TecnicoAsignado, DiasGarantia FROM dbo.vw_HistorialTecnicoOrdenes;
GO

-- 3. Pruebas de Triggers y Transacciones (Exito y Rollback)

-- Prueba 15: Verificar el disparo del trigger de auditoria al actualizar el precio de una refaccion con SESSION_CONTEXT.
BEGIN TRANSACTION;
    EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = 1;
    UPDATE dbo.Refaccion SET PrecioVenta = PrecioVenta + 10.00 WHERE IdRefaccion = 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Auditoria WHERE TablaAfectada = N'Refaccion' AND IdRegistro = N'1' AND IdUsuario = 1)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59004, N'Fallo Prueba 15: trg_Auditoria_Refaccion no registró auditoría con IdUsuario = 1.', 1;
    END

    SELECT TOP 1 IdAuditoria, IdUsuario, TablaAfectada, Operacion, ValorAnterior, ValorNuevo, FechaEvento
    FROM dbo.Auditoria
    WHERE TablaAfectada = N'Refaccion'
    ORDER BY IdAuditoria DESC;
ROLLBACK TRANSACTION;
GO

-- Prueba 16: Verificar que trg_PrevenirEliminar_ClienteConOrdenes bloquee borrado de cliente con historial, equipos o ventas, y trg_PrevenirEliminar_EquipoConOrdenes bloquee equipo con ordenes.
BEGIN TRY
    DELETE FROM dbo.Cliente WHERE IdCliente = 1;
    THROW 59001, N'Fallo Prueba 16a: Se permitió eliminar cliente con órdenes.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 16 AS CasoPrueba, N'trg_PrevenirEliminar_ClienteConOrdenes (Ordenes)' AS TriggerProbado, ERROR_MESSAGE() AS MensajeError;
END CATCH;

BEGIN TRY
    DELETE FROM dbo.Cliente WHERE IdCliente = 21;
    THROW 59001, N'Fallo Prueba 16b: Se permitió eliminar cliente con equipo sin órdenes.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 16 AS CasoPrueba, N'trg_PrevenirEliminar_ClienteConOrdenes (Equipo)' AS TriggerProbado, ERROR_MESSAGE() AS MensajeError;
END CATCH;

BEGIN TRY
    DELETE FROM dbo.Equipo WHERE IdEquipo = 1;
    THROW 59001, N'Fallo Prueba 16c: Se permitió eliminar equipo con órdenes.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 16 AS CasoPrueba, N'trg_PrevenirEliminar_EquipoConOrdenes' AS TriggerProbado, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 17: Ejecutar transaccion exitosa de recepcion completa de orden verificando folio secuencial y PrecioBase de servicio.
BEGIN TRANSACTION;
    DECLARE @IdOrdenNueva INT, @FolioOrdenNueva NVARCHAR(40);
    EXEC dbo.usp_Tx_RegistrarOrdenCompleta
        @IdCliente = 1,
        @IdEquipo = 1,
        @IdUsuarioRecepcion = 3,
        @IdTecnicoResponsable = 5,
        @FallaReportada = N'Prueba transaccional de apertura de orden completa',
        @Observaciones = N'Cargador incluido',
        @DiagnosticoGeneral = N'Revisión inicial',
        @Presupuesto = 850.00,
        @IdServicio = 1,
        @NuevoIdOrdenServicio = @IdOrdenNueva OUTPUT,
        @FolioGenerado = @FolioOrdenNueva OUTPUT;

    IF @IdOrdenNueva IS NULL OR @FolioOrdenNueva IS NULL
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59005, N'Fallo Prueba 17: No se generó Id o Folio de orden.', 1;
    END

    -- Verificar ALT-01: DetalleOrdenServicio debe usar PrecioBase (350.00), nunca Presupuesto (850.00)
    IF NOT EXISTS (SELECT 1 FROM dbo.DetalleOrdenServicio WHERE IdOrdenServicio = @IdOrdenNueva AND PrecioUnitario = 350.00)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59005, N'Fallo Prueba 17: DetalleOrdenServicio usó Presupuesto en lugar de PrecioBase.', 1;
    END

    SELECT @IdOrdenNueva AS IdOrdenCreadaEnTransaccion, Folio, IdEstadoOrden
    FROM dbo.OrdenServicio
    WHERE IdOrdenServicio = @IdOrdenNueva;
ROLLBACK TRANSACTION;
GO

-- Prueba 18: Provocar ROLLBACK en usp_Tx_ConsumirRefaccionEnOrden solicitando mas stock del existente.
BEGIN TRY
    EXEC dbo.usp_Tx_ConsumirRefaccionEnOrden @IdOrdenServicio = 11, @IdRefaccion = 1, @Cantidad = 99999, @IdUsuario = 5;
    THROW 59001, N'Fallo Prueba 18: Se permitió consumir más stock del existente.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 18 AS CasoPrueba, N'usp_Tx_ConsumirRefaccionEnOrden (Sin Stock)' AS TransaccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 19: Ejecutar transaccion exitosa de compra a proveedor verificando incremento unico de stock (sin doble conteo) y kardex.
BEGIN TRANSACTION;
    DECLARE @StockAntes INT = (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 2);
    DECLARE @IdCompraNueva INT, @FolioCompraNueva NVARCHAR(40);

    EXEC dbo.usp_Tx_RegistrarCompraProveedor
        @IdProveedor = 1,
        @IdUsuario = 1,
        @IdRefaccion = 2,
        @Cantidad = 5,
        @CostoUnitario = 320.00,
        @Observaciones = N'Abastecimiento de prueba transaccional',
        @NuevoIdCompra = @IdCompraNueva OUTPUT,
        @FolioGenerado = @FolioCompraNueva OUTPUT;

    DECLARE @StockDespues INT = (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 2);
    IF @StockDespues <> (@StockAntes + 5)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59006, N'Fallo Prueba 19: Desfase o doble conteo de inventario en compra a proveedor.', 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.MovimientoInventario WHERE IdCompra = @IdCompraNueva AND Cantidad = 5 AND IdUsuario = 1)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59006, N'Fallo Prueba 19: No se registró el movimiento de Kardex para la compra.', 1;
    END

    SELECT 19 AS CasoPrueba, @IdCompraNueva AS IdCompraGenerada, @FolioCompraNueva AS FolioCompra, @StockAntes AS StockAntes, @StockDespues AS StockDespues;
ROLLBACK TRANSACTION;
GO

-- Prueba 20: Provocar ROLLBACK en usp_Tx_FinalizarYEntregarOrden intentando entregar una orden ya entregada (Orden 1).
BEGIN TRY
    EXEC dbo.usp_Tx_FinalizarYEntregarOrden @IdOrdenServicio = 1, @IdUsuario = 3, @IdMetodoPago = 1;
    THROW 59001, N'Fallo Prueba 20: Se permitió re-entregar una orden ya entregada.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 20 AS CasoPrueba, N'usp_Tx_FinalizarYEntregarOrden (Orden ya entregada)' AS TransaccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- 4. Pruebas adicionales de reportes, cancelacion con reversa, triggers, concurrencia/integridad y seguridad

-- Prueba 21: Ejecutar usp_ReporteOrdenesPeriodo y usp_ReporteIngresosPeriodo validando rango inclusivo hasta 23:59:59 y 9999-12-31.
EXEC dbo.usp_ReporteOrdenesPeriodo @FechaInicio = '2026-01-01', @FechaFin = '2026-06-30', @IdEstadoOrden = NULL;
DECLARE @CntIngFeb3 TABLE (IdPago INT, FechaPago DATETIME2(0), MetodoPago NVARCHAR(70), Importe DECIMAL(12,2), Referencia NVARCHAR(120), Concepto NVARCHAR(100), CobradoPor NVARCHAR(80));
INSERT INTO @CntIngFeb3 EXEC dbo.usp_ReporteIngresosPeriodo @FechaInicio = '2026-02-03', @FechaFin = '2026-02-03', @IdMetodoPago = NULL;
IF NOT EXISTS (SELECT 1 FROM @CntIngFeb3)
    THROW 59007, N'Fallo Prueba 21: usp_ReporteIngresosPeriodo excluyó pagos dentro del último día del rango.', 1;
EXEC dbo.usp_ReporteIngresosPeriodo @FechaInicio = '2026-01-01', @FechaFin = '9999-12-31', @IdMetodoPago = NULL;
GO

-- Prueba 22: Ejecutar cancelacion transaccional usp_Tx_CancelarOrdenServicio sobre Orden 17 verificando reintegro de stock (Ref 7).
BEGIN TRANSACTION;
    DECLARE @StockAntesCancelacion INT = (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 7);

    EXEC dbo.usp_Tx_CancelarOrdenServicio
        @IdOrdenServicio = 17,
        @IdUsuario = 1,
        @Motivo = N'Prueba transaccional de cancelación y reintegro de inventario';

    DECLARE @StockDespuesCancelacion INT = (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 7);

    IF @StockDespuesCancelacion <> (@StockAntesCancelacion + 1)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59008, N'Fallo Prueba 22: El stock de IdRefaccion=7 no se reintegró correctamente al cancelar Orden 17.', 1;
    END

    SELECT
        22 AS CasoPrueba,
        o.Folio,
        o.IdEstadoOrden AS EstadoCancelado,
        @StockAntesCancelacion AS StockAntes,
        @StockDespuesCancelacion AS StockDespuesReintegro
    FROM dbo.OrdenServicio o
    WHERE o.IdOrdenServicio = 17;
ROLLBACK TRANSACTION;
GO

-- Prueba 23: Provocar ROLLBACK en usp_Tx_RegistrarVentaMostrador por stock insuficiente.
BEGIN TRY
    DECLARE @IdVentaErr INT, @FolioErr NVARCHAR(40);
    EXEC dbo.usp_Tx_RegistrarVentaMostrador
        @IdCliente = 1,
        @IdUsuario = 3,
        @IdRefaccion = 1,
        @Cantidad = 99999,
        @IdMetodoPago = 1,
        @NuevoIdVenta = @IdVentaErr OUTPUT,
        @FolioGenerado = @FolioErr OUTPUT;
    THROW 59001, N'Fallo Prueba 23: Se permitió venta mostrador sin stock.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 23 AS CasoPrueba, N'usp_Tx_RegistrarVentaMostrador (Sin Stock)' AS TransaccionProbada, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO

-- Prueba 24: Seguridad - Verificar que usr_consulta tiene denegado el acceso a dbo.Auditoria.
EXECUTE AS USER = 'usr_consulta';
BEGIN TRY
    SELECT TOP 1 * FROM dbo.Auditoria;
    REVERT;
    THROW 59001, N'Fallo Prueba 24: usr_consulta pudo leer dbo.Auditoria.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 24 AS CasoPrueba, N'Seguridad Rol_Consulta sobre dbo.Auditoria' AS PruebaSeguridad, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
    REVERT;
END CATCH;
GO

-- Prueba 25: Seguridad - Verificar que usr_tecnico tiene denegado el acceso a dbo.Pago.
EXECUTE AS USER = 'usr_tecnico';
BEGIN TRY
    SELECT TOP 1 * FROM dbo.Pago;
    REVERT;
    THROW 59001, N'Fallo Prueba 25: usr_tecnico pudo leer dbo.Pago.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 59001 THROW;
    SELECT 25 AS CasoPrueba, N'Seguridad Rol_Tecnico sobre dbo.Pago' AS PruebaSeguridad, ERROR_NUMBER() AS CodigoError, ERROR_MESSAGE() AS MensajeError;
    REVERT;
END CATCH;
GO

-- Prueba 26: Entrega exitosa (Orden 11) verificando finiquito exacto, cierre de tecnico y 1 sola fila nueva en HistorialEstadoOrden.
BEGIN TRANSACTION;
    DECLARE @HistAntes26 INT = (SELECT COUNT(*) FROM dbo.HistorialEstadoOrden WHERE IdOrdenServicio = 11);
    EXEC dbo.usp_Tx_FinalizarYEntregarOrden @IdOrdenServicio = 11, @IdUsuario = 3, @IdMetodoPago = 1;
    DECLARE @HistDespues26 INT = (SELECT COUNT(*) FROM dbo.HistorialEstadoOrden WHERE IdOrdenServicio = 11);

    IF (@HistDespues26 - @HistAntes26) <> 1
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59009, N'Fallo Prueba 26: Duplicación o ausencia de fila en HistorialEstadoOrden al entregar.', 1;
    END

    IF dbo.fn_SaldoPendienteOrden(11) <> 0.00
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59009, N'Fallo Prueba 26: La orden entregada quedó con saldo pendiente distinto de 0.', 1;
    END

    IF EXISTS (SELECT 1 FROM dbo.OrdenTecnico WHERE IdOrdenServicio = 11 AND FechaFin IS NULL)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59009, N'Fallo Prueba 26: No se cerró OrdenTecnico al entregar.', 1;
    END
ROLLBACK TRANSACTION;
GO

-- Prueba 27: Cancelacion con anticipo previo, refacciones y servicios (Orden 12): reversa de pagos, servicios Cancelada, costo/saldo 0.00 y 1 historial.
BEGIN TRANSACTION;
    EXEC dbo.usp_RegistrarPago @IdOrdenServicio = 12, @IdVentaRefaccion = NULL, @IdMetodoPago = 1, @IdUsuario = 3, @Importe = 200.00, @Referencia = N'Anticipo prueba 27';
    DECLARE @HistAntes27 INT = (SELECT COUNT(*) FROM dbo.HistorialEstadoOrden WHERE IdOrdenServicio = 12);
    DECLARE @StockAntes27 INT = (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 4);

    EXEC dbo.usp_Tx_CancelarOrdenServicio @IdOrdenServicio = 12, @IdUsuario = 3, @Motivo = N'Cancelación con anticipo previo';

    DECLARE @HistDespues27 INT = (SELECT COUNT(*) FROM dbo.HistorialEstadoOrden WHERE IdOrdenServicio = 12);
    DECLARE @StockDespues27 INT = (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 4);

    IF (@HistDespues27 - @HistAntes27) <> 1
       OR @StockDespues27 <> (@StockAntes27 + 1)
       OR EXISTS (SELECT 1 FROM dbo.Pago WHERE IdOrdenServicio = 12 AND Estado = N'Aplicado')
       OR EXISTS (SELECT 1 FROM dbo.DetalleOrdenServicio WHERE IdOrdenServicio = 12 AND EstadoActividad <> N'Cancelada')
       OR dbo.fn_CostoTotalOrden(12) <> 0.00
       OR dbo.fn_SaldoPendienteOrden(12) <> 0.00
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59010, N'Fallo Prueba 27: Cancelación con anticipo/servicios/refacciones no limpió o duplicó historial.', 1;
    END
ROLLBACK TRANSACTION;
GO

-- Prueba 28: Bloqueo de estados finales y transiciones directas a 8/9 en usp_CambiarEstadoOrden y usp_OrdenServicioActualizar, sin doble historial.
BEGIN TRY
    EXEC dbo.usp_CambiarEstadoOrden @IdOrdenServicio = 1, @IdNuevoEstado = 5, @IdUsuario = 3, @Motivo = N'Intento reapertura';
    THROW 59001, N'Fallo Prueba 28a: usp_CambiarEstadoOrden permitió reabrir orden final.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; END CATCH;

BEGIN TRY
    EXEC dbo.usp_CambiarEstadoOrden @IdOrdenServicio = 11, @IdNuevoEstado = 8, @IdUsuario = 5, @Motivo = N'Intento bypass';
    THROW 59001, N'Fallo Prueba 28b: usp_CambiarEstadoOrden permitió pasar directo a Entregada.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; END CATCH;

BEGIN TRY
    EXEC dbo.usp_OrdenServicioActualizar @IdOrdenServicio = 11, @IdNuevoEstado = 9, @IdUsuario = 5, @FallaReportada = N'Test', @Motivo = N'Bypass';
    THROW 59001, N'Fallo Prueba 28c: usp_OrdenServicioActualizar permitió pasar a Cancelada.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; END CATCH;

BEGIN TRANSACTION;
    DECLARE @HistAntes28 INT = (SELECT COUNT(*) FROM dbo.HistorialEstadoOrden WHERE IdOrdenServicio = 21);
    EXEC dbo.usp_OrdenServicioActualizar @IdOrdenServicio = 21, @IdNuevoEstado = 3, @IdUsuario = 5, @FallaReportada = N'Falla actualizada', @DiagnosticoGeneral = N'Diagnóstico actualizado', @Presupuesto = 500.00, @Motivo = N'Presupuesto generado';
    DECLARE @HistDespues28 INT = (SELECT COUNT(*) FROM dbo.HistorialEstadoOrden WHERE IdOrdenServicio = 21);
    IF (@HistDespues28 - @HistAntes28) <> 1
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59011, N'Fallo Prueba 28d: usp_OrdenServicioActualizar duplicó o omitió HistorialEstadoOrden.', 1;
    END
ROLLBACK TRANSACTION;
GO

-- Prueba 29: Triggers de VentaRefaccion/DetalleVenta (Borrador no descuenta, Borrador->Confirmada descuenta, UPDATE/DELETE en Confirmada reintegra, Confirmada->Cancelada reintegra y anula pagos).
BEGIN TRANSACTION;
    DECLARE @StockRef1 INT = (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 1);
    -- Venta 15 es Borrador: insertar partida nueva no debe descontar stock
    INSERT INTO dbo.DetalleVenta (IdVentaRefaccion, IdRefaccion, Cantidad, PrecioUnitario) VALUES (15, 1, 2, 680.00);
    IF (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 1) <> @StockRef1
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59012, N'Fallo Prueba 29a: DetalleVenta en estado Borrador descontó inventario.', 1;
    END

    -- Actualizar Venta 1 confirmada (Ref 1 Qty 1 -> 3 debe descontar 2)
    UPDATE dbo.DetalleVenta SET Cantidad = 3 WHERE IdVentaRefaccion = 1 AND IdRefaccion = 1;
    IF (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 1) <> (@StockRef1 - 2)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59012, N'Fallo Prueba 29b: UPDATE en DetalleVenta Confirmada no ajustó delta de stock.', 1;
    END

    -- Eliminar partida de Venta 1 confirmada debe reintegrar las 3 unidades
    DELETE FROM dbo.DetalleVenta WHERE IdVentaRefaccion = 1 AND IdRefaccion = 1;
    IF (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 1) <> (@StockRef1 + 1)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59012, N'Fallo Prueba 29c: DELETE en DetalleVenta Confirmada no reintegró stock.', 1;
    END

    -- Cancelar Venta 10 confirmada (Ref 1 Qty 1) debe reintegrar 1 unidad y anular su pago
    UPDATE dbo.VentaRefaccion SET Estado = N'Cancelada' WHERE IdVentaRefaccion = 10;
    IF (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 1) <> (@StockRef1 + 2)
       OR EXISTS (SELECT 1 FROM dbo.Pago WHERE IdVentaRefaccion = 10 AND Estado = N'Aplicado')
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59012, N'Fallo Prueba 29d: Cancelación de VentaRefaccion no reintegró stock o no anuló pago.', 1;
    END
ROLLBACK TRANSACTION;
GO

-- Prueba 30: Triggers de OrdenRefaccion (UPDATE/DELETE/bloqueo EsFinal=1), usp_Tx_QuitarRefaccionOrden y usp_Tx_RecepcionRapidaCompleta.
BEGIN TRANSACTION;
    DECLARE @StockRef10 INT = (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 10);
    DECLARE @IdOrdRef11 INT = (SELECT TOP 1 IdOrdenRefaccion FROM dbo.OrdenRefaccion WHERE IdOrdenServicio = 11 AND IdRefaccion = 10);

    EXEC dbo.usp_Tx_QuitarRefaccionOrden @IdOrdenRefaccion = @IdOrdRef11, @IdUsuario = 5;
    IF (SELECT Existencia FROM dbo.Inventario WHERE IdRefaccion = 10) <> (@StockRef10 + 1)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59013, N'Fallo Prueba 30a: usp_Tx_QuitarRefaccionOrden no reintegró stock.', 1;
    END

    DECLARE @NewCli INT, @NewEq INT, @NewOrd INT, @NewFol NVARCHAR(40);
    EXEC dbo.usp_Tx_RecepcionRapidaCompleta
        @NombreCliente = N'Cliente', @ApellidosCliente = N'Prueba Rapida', @TelefonoCliente = N'7719998877',
        @IdTipoEquipo = 1, @IdMarca = 1, @Modelo = N'ProBook 450', @IdUsuarioRecepcion = 3,
        @IdTecnicoResponsable = 5, @IdServicio = 1, @FallaReportada = N'Limpieza general',
        @Presupuesto = 999.00,
        @NuevoIdCliente = @NewCli OUTPUT, @NuevoIdEquipo = @NewEq OUTPUT,
        @NuevoIdOrdenServicio = @NewOrd OUTPUT, @FolioGenerado = @NewFol OUTPUT;

    IF @NewCli IS NULL OR @NewEq IS NULL OR @NewOrd IS NULL OR @NewFol IS NULL
       OR NOT EXISTS (SELECT 1 FROM dbo.DetalleOrdenServicio WHERE IdOrdenServicio = @NewOrd AND PrecioUnitario = 350.00)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 59013, N'Fallo Prueba 30b: usp_Tx_RecepcionRapidaCompleta no creó registro atómico con PrecioBase.', 1;
    END
ROLLBACK TRANSACTION;

BEGIN TRY
    DELETE FROM dbo.OrdenRefaccion WHERE IdOrdenServicio = 1;
    THROW 59001, N'Fallo Prueba 30c: Se permitió eliminar refacción de orden final.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; END CATCH;
GO

-- Prueba 31: Validaciones estrictas en usp_RegistrarPago (sobrepago, saldo 0, orden final, venta borrador).
BEGIN TRY
    EXEC dbo.usp_RegistrarPago @IdOrdenServicio = 4, @IdMetodoPago = 1, @IdUsuario = 3, @Importe = 100.00;
    THROW 59001, N'Fallo Prueba 31a: Se permitió pagar una orden entregada.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; END CATCH;

BEGIN TRY
    EXEC dbo.usp_RegistrarPago @IdOrdenServicio = 25, @IdMetodoPago = 1, @IdUsuario = 3, @Importe = 100.00;
    THROW 59001, N'Fallo Prueba 31b: Se permitió pagar una orden cancelada.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; END CATCH;

BEGIN TRY
    EXEC dbo.usp_RegistrarPago @IdOrdenServicio = 11, @IdMetodoPago = 1, @IdUsuario = 3, @Importe = 99999.00;
    THROW 59001, N'Fallo Prueba 31c: Se permitió sobrepago en orden activa.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; END CATCH;

BEGIN TRY
    EXEC dbo.usp_RegistrarPago @IdVentaRefaccion = 15, @IdMetodoPago = 1, @IdUsuario = 3, @Importe = 100.00;
    THROW 59001, N'Fallo Prueba 31d: Se permitió pagar venta en estado Borrador.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; END CATCH;
GO

-- Prueba 32: Proteccion de ultimo administrador activo en usp_UsuarioGuardar.
BEGIN TRY
    EXEC dbo.usp_UsuarioGuardar
        @IdUsuario = 1, @Nombre = N'Uriel', @Apellidos = N'Flores Zárate', @Puesto = N'Administrador',
        @NombreUsuario = N'admin', @RolNombre = N'Supervisor', @Correo = N'admin@serviciotecnico.com',
        @Activo = 1, @IdUsuarioEjecutor = 2;
    THROW 59001, N'Fallo Prueba 32: Se permitió degradar al último administrador activo.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; END CATCH;
GO

-- Prueba 33: Matriz de seguridad SQL por roles (positivos y negativos con error 229).
-- 33a: usr_tecnico
EXECUTE AS USER = 'usr_tecnico';
BEGIN TRY
    SELECT TOP 1 IdOrdenServicio, Folio, TecnicoAsignado FROM dbo.vw_HistorialTecnicoOrdenes;
    SELECT TOP 1 * FROM dbo.fn_HistorialTecnicoCliente(1);
    DECLARE @GarTec INT = dbo.fn_DiasGarantiaRestantes(1);
END TRY
BEGIN CATCH
    REVERT;
    THROW;
END CATCH;

BEGIN TRY
    SELECT TOP 1 HashContrasena FROM dbo.Usuario;
    REVERT;
    THROW 59001, N'Fallo Prueba 33a: usr_tecnico leyó dbo.Usuario.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; IF ERROR_NUMBER() <> 229 BEGIN REVERT; THROW; END END CATCH;

BEGIN TRY
    SELECT TOP 1 * FROM dbo.vw_ReporteIngresosMensuales;
    REVERT;
    THROW 59001, N'Fallo Prueba 33a: usr_tecnico leyó vw_ReporteIngresosMensuales.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; IF ERROR_NUMBER() <> 229 BEGIN REVERT; THROW; END END CATCH;

BEGIN TRY
    UPDATE dbo.OrdenRefaccion SET Cantidad = 999 WHERE IdOrdenRefaccion = 1;
    REVERT;
    THROW 59001, N'Fallo Prueba 33a: usr_tecnico modificó directamente dbo.OrdenRefaccion.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; IF ERROR_NUMBER() <> 229 BEGIN REVERT; THROW; END END CATCH;

BEGIN TRY
    EXEC dbo.usp_Tx_FinalizarYEntregarOrden @IdOrdenServicio = 11, @IdUsuario = 5, @IdMetodoPago = 1;
    REVERT;
    THROW 59001, N'Fallo Prueba 33a: usr_tecnico ejecutó usp_Tx_FinalizarYEntregarOrden.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; IF ERROR_NUMBER() <> 229 BEGIN REVERT; THROW; END END CATCH;
REVERT;
GO

-- 33b: usr_auditor
EXECUTE AS USER = 'usr_auditor';
BEGIN TRY
    EXEC dbo.usp_ObtenerAuditoria;
    EXEC dbo.usp_ReporteIngresosPeriodo @FechaInicio = '2026-01-01', @FechaFin = '2026-12-31';
END TRY
BEGIN CATCH
    REVERT;
    THROW;
END CATCH;

BEGIN TRY
    SELECT TOP 1 * FROM dbo.Usuario;
    REVERT;
    THROW 59001, N'Fallo Prueba 33b: usr_auditor leyó dbo.Usuario.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; IF ERROR_NUMBER() <> 229 BEGIN REVERT; THROW; END END CATCH;

BEGIN TRY
    INSERT INTO dbo.Cliente (Nombre, Apellidos) VALUES (N'Test', N'Auditor');
    REVERT;
    THROW 59001, N'Fallo Prueba 33b: usr_auditor insertó en dbo.Cliente.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; IF ERROR_NUMBER() <> 229 BEGIN REVERT; THROW; END END CATCH;
REVERT;
GO

-- 33c: usr_recepcionista y usr_operador
EXECUTE AS USER = 'usr_recepcionista';
BEGIN TRY
    SELECT TOP 1 * FROM dbo.vw_TicketOrdenCompleto;
    EXEC dbo.usp_ReporteOrdenesPeriodo @FechaInicio = '2026-01-01', @FechaFin = '2026-12-31';
END TRY
BEGIN CATCH
    REVERT;
    THROW;
END CATCH;

BEGIN TRY
    SELECT TOP 1 * FROM dbo.Usuario;
    REVERT;
    THROW 59001, N'Fallo Prueba 33c: usr_recepcionista leyó dbo.Usuario.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; IF ERROR_NUMBER() <> 229 BEGIN REVERT; THROW; END END CATCH;
REVERT;
GO

-- 33d: usr_supervisor
EXECUTE AS USER = 'usr_supervisor';
BEGIN TRY
    SELECT TOP 1 * FROM dbo.vw_InventarioStockAlerta;
END TRY
BEGIN CATCH
    REVERT;
    THROW;
END CATCH;

BEGIN TRY
    EXEC dbo.usp_ObtenerAuditoria;
    REVERT;
    THROW 59001, N'Fallo Prueba 33d: usr_supervisor ejecutó usp_ObtenerAuditoria.', 1;
END TRY
BEGIN CATCH IF ERROR_NUMBER() = 59001 THROW; IF ERROR_NUMBER() <> 229 BEGIN REVERT; THROW; END END CATCH;
REVERT;
GO

-- Prueba 34: Aserciones globales de integridad financiera, Kardex y seguridad sobre datos semilla.
IF EXISTS (SELECT 1 FROM dbo.vw_TicketOrdenCompleto WHERE EstadoOrden = N'Entregada' AND SaldoPendiente <> 0.00)
    THROW 59020, N'Fallo Prueba 34: Existen órdenes Entregadas con SaldoPendiente <> 0.00.', 1;

IF EXISTS (
    SELECT 1
    FROM dbo.vw_VentasMostradorDetalladas
    WHERE Estado = N'Confirmada' AND MontoPagado <> TotalVenta
)
    THROW 59021, N'Fallo Prueba 34: Existen ventas Confirmadas cuyo MontoPagado no coincide con TotalVenta.', 1;

IF EXISTS (
    SELECT 1
    FROM dbo.Inventario i
    LEFT JOIN (
        SELECT IdRefaccion, SUM(Cantidad) AS SaldoKardex
        FROM dbo.MovimientoInventario
        GROUP BY IdRefaccion
    ) k ON i.IdRefaccion = k.IdRefaccion
    WHERE i.Existencia <> ISNULL(k.SaldoKardex, 0)
)
    THROW 59022, N'Fallo Prueba 34: Desfase detectado entre Inventario.Existencia y MovimientoInventario.', 1;

IF EXISTS (
    SELECT 1
    FROM dbo.OrdenRefaccion orf
    INNER JOIN dbo.OrdenServicio o ON orf.IdOrdenServicio = o.IdOrdenServicio
    WHERE o.IdEstadoOrden = 4 AND ISNULL(o.PresupuestoAutorizado, 0) = 0
)
    THROW 59023, N'Fallo Prueba 34: Existen refacciones consumidas en órdenes no autorizadas (Esperando Aprobación).', 1;

IF EXISTS (
    SELECT 1
    FROM dbo.Usuario
    WHERE SaltContrasena IS NULL OR DATALENGTH(SaltContrasena) <> 32 OR DATALENGTH(HashContrasena) <> 64
)
    THROW 59024, N'Fallo Prueba 34: Existen usuarios sin salt de 32 bytes o hash SHA2_512 de 64 bytes.', 1;

IF NOT EXISTS (
    SELECT 1 FROM dbo.Usuario u
    INNER JOIN dbo.Empleado e ON u.IdEmpleado = e.IdEmpleado
    INNER JOIN dbo.UsuarioRol ur ON u.IdUsuario = ur.IdUsuario
    INNER JOIN dbo.Rol r ON ur.IdRol = r.IdRol
    WHERE e.Puesto = N'Auditor' AND r.Nombre = N'Auditor'
)
    THROW 59025, N'Fallo Prueba 34: El usuario Auditor no tiene asignado el rol Auditor.', 1;

SELECT N'TODAS LAS PRUEBAS SQL PASARON EXITOSAMENTE (34/34).' AS ResultadoSuitePruebas;
GO
