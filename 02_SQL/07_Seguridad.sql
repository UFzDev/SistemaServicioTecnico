USE ServicioTecnicoBD;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Crear roles de base de datos en SQL Server
IF DATABASE_PRINCIPAL_ID('Rol_Administrador') IS NULL CREATE ROLE Rol_Administrador;
IF DATABASE_PRINCIPAL_ID('Rol_Supervisor') IS NULL CREATE ROLE Rol_Supervisor;
IF DATABASE_PRINCIPAL_ID('Rol_Operador') IS NULL CREATE ROLE Rol_Operador;
IF DATABASE_PRINCIPAL_ID('Rol_Recepcionista') IS NULL CREATE ROLE Rol_Recepcionista;
IF DATABASE_PRINCIPAL_ID('Rol_Tecnico') IS NULL CREATE ROLE Rol_Tecnico;
IF DATABASE_PRINCIPAL_ID('Rol_Consulta') IS NULL CREATE ROLE Rol_Consulta;
IF DATABASE_PRINCIPAL_ID('Rol_Auditor') IS NULL CREATE ROLE Rol_Auditor;
GO

-- 2. Permisos para Rol_Administrador (Control total del esquema dbo)
GRANT CONTROL ON SCHEMA::dbo TO Rol_Administrador;
GO

-- 3. Permisos para Rol_Consulta (Solo lectura minima no financiera)
GRANT SELECT ON dbo.TipoEquipo TO Rol_Consulta;
GRANT SELECT ON dbo.Marca TO Rol_Consulta;
GRANT SELECT ON dbo.EstadoOrden TO Rol_Consulta;
GRANT SELECT ON dbo.CategoriaServicio TO Rol_Consulta;
GRANT SELECT ON dbo.CategoriaRefaccion TO Rol_Consulta;
GRANT SELECT ON dbo.Servicio TO Rol_Consulta;
GRANT SELECT ON dbo.Refaccion TO Rol_Consulta;
GRANT SELECT ON dbo.Inventario TO Rol_Consulta;
GRANT SELECT ON dbo.Cliente TO Rol_Consulta;
GRANT SELECT ON dbo.Equipo TO Rol_Consulta;
GRANT SELECT ON dbo.OrdenServicio TO Rol_Consulta;
GRANT SELECT ON dbo.DetalleOrdenServicio TO Rol_Consulta;
GRANT SELECT ON dbo.vw_OrdenesTallerActivas TO Rol_Consulta;
GRANT SELECT ON dbo.vw_InventarioStockAlerta TO Rol_Consulta;
GRANT SELECT ON dbo.vw_TopServiciosSolicitados TO Rol_Consulta;
GRANT SELECT ON dbo.vw_RendimientoTecnicos TO Rol_Consulta;
GRANT SELECT ON dbo.vw_HistorialTecnicoOrdenes TO Rol_Consulta;

DENY SELECT ON dbo.Usuario TO Rol_Consulta;
DENY SELECT ON dbo.UsuarioRol TO Rol_Consulta;
DENY SELECT ON dbo.Auditoria TO Rol_Consulta;
DENY SELECT ON dbo.Pago TO Rol_Consulta;
DENY SELECT ON dbo.Configuracion TO Rol_Consulta;
DENY SELECT ON dbo.vw_ReporteIngresosMensuales TO Rol_Consulta;
DENY SELECT ON dbo.vw_VentasMostradorDetalladas TO Rol_Consulta;
DENY SELECT ON dbo.vw_ExpedienteCliente TO Rol_Consulta;
DENY SELECT ON dbo.vw_TicketOrdenCompleto TO Rol_Consulta;
DENY INSERT, UPDATE, DELETE ON SCHEMA::dbo TO Rol_Consulta;

IF OBJECT_ID('dbo.fn_HistorialTecnicoCliente', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Consulta;
IF OBJECT_ID('dbo.fn_RefaccionesPorCategoria', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Consulta;
IF OBJECT_ID('dbo.fn_HistorialOrdenesCliente', 'IF') IS NOT NULL DENY SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Consulta;
IF OBJECT_ID('dbo.usp_ValidarLogin', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Consulta;
IF OBJECT_ID('dbo.usp_ObtenerSaltUsuario', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Consulta;
IF OBJECT_ID('dbo.fn_DiasGarantiaRestantes', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Consulta;
IF OBJECT_ID('dbo.fn_CostoTotalOrden', 'FN') IS NOT NULL DENY EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Consulta;
IF OBJECT_ID('dbo.fn_SaldoPendienteOrden', 'FN') IS NOT NULL DENY EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Consulta;
IF OBJECT_ID('dbo.fn_ClasificacionCliente', 'FN') IS NOT NULL DENY EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Consulta;
GO

-- 4. Permisos para Rol_Auditor (Lectura analitica y bitacora sin acceso a tablas de credenciales ni escrituras)
GRANT SELECT ON SCHEMA::dbo TO Rol_Auditor;
DENY SELECT ON dbo.Usuario TO Rol_Auditor;
DENY SELECT ON dbo.UsuarioRol TO Rol_Auditor;
DENY INSERT, UPDATE, DELETE ON SCHEMA::dbo TO Rol_Auditor;

IF OBJECT_ID('dbo.usp_ValidarLogin', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Auditor;
IF OBJECT_ID('dbo.usp_ObtenerSaltUsuario', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Auditor;
IF OBJECT_ID('dbo.usp_ObtenerAuditoria', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Auditor;
IF OBJECT_ID('dbo.usp_ReporteIngresosPeriodo', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ReporteIngresosPeriodo TO Rol_Auditor;
IF OBJECT_ID('dbo.usp_ReporteOrdenesPeriodo', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ReporteOrdenesPeriodo TO Rol_Auditor;
IF OBJECT_ID('dbo.fn_CostoTotalOrden', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Auditor;
IF OBJECT_ID('dbo.fn_SaldoPendienteOrden', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Auditor;
IF OBJECT_ID('dbo.fn_DiasGarantiaRestantes', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Auditor;
IF OBJECT_ID('dbo.fn_ClasificacionCliente', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Auditor;
IF OBJECT_ID('dbo.fn_HistorialOrdenesCliente', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Auditor;
IF OBJECT_ID('dbo.fn_HistorialTecnicoCliente', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Auditor;
IF OBJECT_ID('dbo.fn_RefaccionesPorCategoria', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Auditor;
GO

-- 5. Permisos para Rol_Tecnico (Diagnostico, taller tecnico y consumo/retiro via SPs; sin finanzas, compras ni credenciales)
GRANT SELECT ON SCHEMA::dbo TO Rol_Tecnico;

DENY SELECT ON dbo.Usuario TO Rol_Tecnico;
DENY SELECT ON dbo.UsuarioRol TO Rol_Tecnico;
DENY SELECT ON dbo.Auditoria TO Rol_Tecnico;
DENY SELECT ON dbo.Pago TO Rol_Tecnico;
DENY SELECT ON dbo.Compra TO Rol_Tecnico;
DENY SELECT ON dbo.DetalleCompra TO Rol_Tecnico;
DENY SELECT ON dbo.vw_ReporteIngresosMensuales TO Rol_Tecnico;
DENY SELECT ON dbo.vw_VentasMostradorDetalladas TO Rol_Tecnico;
DENY SELECT ON dbo.vw_ExpedienteCliente TO Rol_Tecnico;
DENY SELECT ON dbo.vw_TicketOrdenCompleto TO Rol_Tecnico;

DENY INSERT, UPDATE, DELETE ON dbo.OrdenRefaccion TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.OrdenServicio TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleOrdenServicio TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.OrdenTecnico TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Pago TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.VentaRefaccion TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleVenta TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Compra TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleCompra TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Inventario TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.MovimientoInventario TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.HistorialEstadoOrden TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Cliente TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Equipo TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Refaccion TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Servicio TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Proveedor TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Rol TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Usuario TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.UsuarioRol TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Configuracion TO Rol_Tecnico;
DENY INSERT, UPDATE, DELETE ON dbo.Auditoria TO Rol_Tecnico;

GRANT SELECT ON dbo.vw_HistorialTecnicoOrdenes TO Rol_Tecnico;
IF OBJECT_ID('dbo.fn_HistorialTecnicoCliente', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Tecnico;
IF OBJECT_ID('dbo.fn_RefaccionesPorCategoria', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Tecnico;
IF OBJECT_ID('dbo.fn_HistorialOrdenesCliente', 'IF') IS NOT NULL DENY SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Tecnico;

IF OBJECT_ID('dbo.usp_ValidarLogin', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_ObtenerSaltUsuario', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_OrdenServicioActualizar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_OrdenServicioActualizar TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_CambiarEstadoOrden', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_CambiarEstadoOrden TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_Tx_ConsumirRefaccionEnOrden', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_Tx_QuitarRefaccionOrden', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_DetalleOrdenServicioAgregar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioAgregar TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_DetalleOrdenServicioActualizarEstado', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioActualizarEstado TO Rol_Tecnico;
IF OBJECT_ID('dbo.fn_DiasGarantiaRestantes', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Tecnico;

IF OBJECT_ID('dbo.fn_CostoTotalOrden', 'FN') IS NOT NULL DENY EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Tecnico;
IF OBJECT_ID('dbo.fn_SaldoPendienteOrden', 'FN') IS NOT NULL DENY EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Tecnico;
IF OBJECT_ID('dbo.fn_ClasificacionCliente', 'FN') IS NOT NULL DENY EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_Tx_FinalizarYEntregarOrden', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_Tx_CancelarOrdenServicio', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_RegistrarPago', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_RegistrarPago TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_Tx_RegistrarVentaMostrador', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_Tx_RegistrarCompraProveedor', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_Tx_RegistrarCompraProveedor TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_AjustarInventario', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_AjustarInventario TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_UsuarioGuardar', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Tecnico;
IF OBJECT_ID('dbo.usp_ObtenerAuditoria', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Tecnico;
GO

-- 6. Permisos para Rol_Operador y Rol_Recepcionista (Mostrador, clientes, ordenes, cobros, ventas y reportes via SPs)
GRANT SELECT ON SCHEMA::dbo TO Rol_Operador;
DENY SELECT ON dbo.Usuario TO Rol_Operador;
DENY SELECT ON dbo.UsuarioRol TO Rol_Operador;
DENY SELECT ON dbo.Auditoria TO Rol_Operador;

DENY INSERT, UPDATE, DELETE ON dbo.OrdenServicio TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.OrdenRefaccion TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleOrdenServicio TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.OrdenTecnico TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Pago TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.VentaRefaccion TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleVenta TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Compra TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleCompra TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Inventario TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.MovimientoInventario TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.HistorialEstadoOrden TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Rol TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Usuario TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.UsuarioRol TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Configuracion TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Auditoria TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Refaccion TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Servicio TO Rol_Operador;
DENY INSERT, UPDATE, DELETE ON dbo.Proveedor TO Rol_Operador;

GRANT SELECT ON SCHEMA::dbo TO Rol_Recepcionista;
DENY SELECT ON dbo.Usuario TO Rol_Recepcionista;
DENY SELECT ON dbo.UsuarioRol TO Rol_Recepcionista;
DENY SELECT ON dbo.Auditoria TO Rol_Recepcionista;

DENY INSERT, UPDATE, DELETE ON dbo.OrdenServicio TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.OrdenRefaccion TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleOrdenServicio TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.OrdenTecnico TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Pago TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.VentaRefaccion TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleVenta TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Compra TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleCompra TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Inventario TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.MovimientoInventario TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.HistorialEstadoOrden TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Rol TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Usuario TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.UsuarioRol TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Configuracion TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Auditoria TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Refaccion TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Servicio TO Rol_Recepcionista;
DENY INSERT, UPDATE, DELETE ON dbo.Proveedor TO Rol_Recepcionista;

-- Permisos de SPs/Funciones para Rol_Operador y Rol_Recepcionista (se replican tambien al final de 08, 09 y 11)
IF OBJECT_ID('dbo.fn_HistorialOrdenesCliente', 'IF') IS NOT NULL BEGIN GRANT SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Operador; GRANT SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.fn_HistorialTecnicoCliente', 'IF') IS NOT NULL BEGIN GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Operador; GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.fn_RefaccionesPorCategoria', 'IF') IS NOT NULL BEGIN GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Operador; GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.fn_CostoTotalOrden', 'FN') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Operador; GRANT EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.fn_SaldoPendienteOrden', 'FN') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Operador; GRANT EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.fn_DiasGarantiaRestantes', 'FN') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Operador; GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.fn_ClasificacionCliente', 'FN') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Operador; GRANT EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Recepcionista; END

IF OBJECT_ID('dbo.usp_ValidarLogin', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Operador; GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_ObtenerSaltUsuario', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Operador; GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_ClienteGuardar', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_ClienteGuardar TO Rol_Operador; GRANT EXECUTE ON dbo.usp_ClienteGuardar TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_EquipoGuardar', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_EquipoGuardar TO Rol_Operador; GRANT EXECUTE ON dbo.usp_EquipoGuardar TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_Tx_RegistrarOrdenCompleta', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_Tx_RegistrarOrdenCompleta TO Rol_Operador; GRANT EXECUTE ON dbo.usp_Tx_RegistrarOrdenCompleta TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_Tx_RecepcionRapidaCompleta', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_Tx_RecepcionRapidaCompleta TO Rol_Operador; GRANT EXECUTE ON dbo.usp_Tx_RecepcionRapidaCompleta TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_RegistrarOrdenServicio', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_RegistrarOrdenServicio TO Rol_Operador; GRANT EXECUTE ON dbo.usp_RegistrarOrdenServicio TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_OrdenServicioActualizar', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_OrdenServicioActualizar TO Rol_Operador; GRANT EXECUTE ON dbo.usp_OrdenServicioActualizar TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_CambiarEstadoOrden', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_CambiarEstadoOrden TO Rol_Operador; GRANT EXECUTE ON dbo.usp_CambiarEstadoOrden TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_OrdenTecnicoAsignar', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_OrdenTecnicoAsignar TO Rol_Operador; GRANT EXECUTE ON dbo.usp_OrdenTecnicoAsignar TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_Tx_ConsumirRefaccionEnOrden', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Operador; GRANT EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_Tx_QuitarRefaccionOrden', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Operador; GRANT EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_DetalleOrdenServicioAgregar', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioAgregar TO Rol_Operador; GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioAgregar TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_DetalleOrdenServicioActualizarEstado', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioActualizarEstado TO Rol_Operador; GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioActualizarEstado TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_RegistrarPago', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_RegistrarPago TO Rol_Operador; GRANT EXECUTE ON dbo.usp_RegistrarPago TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_Tx_FinalizarYEntregarOrden', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Operador; GRANT EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_Tx_CancelarOrdenServicio', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Operador; GRANT EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_Tx_RegistrarVentaMostrador', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Operador; GRANT EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_ReporteIngresosPeriodo', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_ReporteIngresosPeriodo TO Rol_Operador; GRANT EXECUTE ON dbo.usp_ReporteIngresosPeriodo TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_ReporteOrdenesPeriodo', 'P') IS NOT NULL BEGIN GRANT EXECUTE ON dbo.usp_ReporteOrdenesPeriodo TO Rol_Operador; GRANT EXECUTE ON dbo.usp_ReporteOrdenesPeriodo TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_UsuarioGuardar', 'P') IS NOT NULL BEGIN DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Operador; DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Recepcionista; END
IF OBJECT_ID('dbo.usp_ObtenerAuditoria', 'P') IS NOT NULL BEGIN DENY EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Operador; DENY EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Recepcionista; END
GO

-- 7. Permisos para Rol_Supervisor
GRANT SELECT ON SCHEMA::dbo TO Rol_Supervisor;
DENY SELECT ON dbo.Usuario TO Rol_Supervisor;
DENY SELECT ON dbo.UsuarioRol TO Rol_Supervisor;
DENY SELECT ON dbo.Auditoria TO Rol_Supervisor;

DENY INSERT, UPDATE, DELETE ON dbo.Usuario TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.UsuarioRol TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.Rol TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.Auditoria TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.Configuracion TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.OrdenServicio TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.OrdenRefaccion TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.Pago TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.VentaRefaccion TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleVenta TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.Compra TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.DetalleCompra TO Rol_Supervisor;
DENY INSERT, UPDATE, DELETE ON dbo.Inventario TO Rol_Supervisor;

IF OBJECT_ID('dbo.fn_HistorialOrdenesCliente', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_HistorialOrdenesCliente TO Rol_Supervisor;
IF OBJECT_ID('dbo.fn_HistorialTecnicoCliente', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_HistorialTecnicoCliente TO Rol_Supervisor;
IF OBJECT_ID('dbo.fn_RefaccionesPorCategoria', 'IF') IS NOT NULL GRANT SELECT ON dbo.fn_RefaccionesPorCategoria TO Rol_Supervisor;
IF OBJECT_ID('dbo.fn_CostoTotalOrden', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_CostoTotalOrden TO Rol_Supervisor;
IF OBJECT_ID('dbo.fn_SaldoPendienteOrden', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_SaldoPendienteOrden TO Rol_Supervisor;
IF OBJECT_ID('dbo.fn_DiasGarantiaRestantes', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_DiasGarantiaRestantes TO Rol_Supervisor;
IF OBJECT_ID('dbo.fn_ClasificacionCliente', 'FN') IS NOT NULL GRANT EXECUTE ON dbo.fn_ClasificacionCliente TO Rol_Supervisor;

IF OBJECT_ID('dbo.usp_ValidarLogin', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ValidarLogin TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_ObtenerSaltUsuario', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ObtenerSaltUsuario TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_ClienteGuardar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ClienteGuardar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_EquipoGuardar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_EquipoGuardar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_Tx_RegistrarOrdenCompleta', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_RegistrarOrdenCompleta TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_Tx_RecepcionRapidaCompleta', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_RecepcionRapidaCompleta TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_RegistrarOrdenServicio', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_RegistrarOrdenServicio TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_OrdenServicioActualizar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_OrdenServicioActualizar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_CambiarEstadoOrden', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_CambiarEstadoOrden TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_OrdenTecnicoAsignar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_OrdenTecnicoAsignar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_Tx_ConsumirRefaccionEnOrden', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_ConsumirRefaccionEnOrden TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_Tx_QuitarRefaccionOrden', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_QuitarRefaccionOrden TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_DetalleOrdenServicioAgregar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioAgregar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_DetalleOrdenServicioActualizarEstado', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_DetalleOrdenServicioActualizarEstado TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_RegistrarPago', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_RegistrarPago TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_Tx_FinalizarYEntregarOrden', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_FinalizarYEntregarOrden TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_Tx_CancelarOrdenServicio', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_CancelarOrdenServicio TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_Tx_RegistrarVentaMostrador', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_RegistrarVentaMostrador TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_ReporteIngresosPeriodo', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ReporteIngresosPeriodo TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_ReporteOrdenesPeriodo', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ReporteOrdenesPeriodo TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_ServicioGuardar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ServicioGuardar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_RefaccionGuardar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_RefaccionGuardar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_ProveedorGuardar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_ProveedorGuardar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_AjustarInventario', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_AjustarInventario TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_Tx_RegistrarCompraProveedor', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_Tx_RegistrarCompraProveedor TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_CatalogoBaseGuardar', 'P') IS NOT NULL GRANT EXECUTE ON dbo.usp_CatalogoBaseGuardar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_UsuarioGuardar', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_UsuarioGuardar TO Rol_Supervisor;
IF OBJECT_ID('dbo.usp_ObtenerAuditoria', 'P') IS NOT NULL DENY EXECUTE ON dbo.usp_ObtenerAuditoria TO Rol_Supervisor;
GO

-- 8. Usuarios de prueba WITHOUT LOGIN
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'usr_consulta')
    CREATE USER usr_consulta WITHOUT LOGIN;
ALTER ROLE Rol_Consulta ADD MEMBER usr_consulta;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'usr_auditor')
    CREATE USER usr_auditor WITHOUT LOGIN;
ALTER ROLE Rol_Auditor ADD MEMBER usr_auditor;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'usr_tecnico')
    CREATE USER usr_tecnico WITHOUT LOGIN;
ALTER ROLE Rol_Tecnico ADD MEMBER usr_tecnico;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'usr_operador')
    CREATE USER usr_operador WITHOUT LOGIN;
ALTER ROLE Rol_Operador ADD MEMBER usr_operador;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'usr_recepcionista')
    CREATE USER usr_recepcionista WITHOUT LOGIN;
ALTER ROLE Rol_Recepcionista ADD MEMBER usr_recepcionista;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'usr_supervisor')
    CREATE USER usr_supervisor WITHOUT LOGIN;
ALTER ROLE Rol_Supervisor ADD MEMBER usr_supervisor;
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'usr_admin')
    CREATE USER usr_admin WITHOUT LOGIN;
ALTER ROLE Rol_Administrador ADD MEMBER usr_admin;
GO

-- 9. Demostracion de REVOKE y comprobacion rapida de permisos con EXECUTE AS USER / REVERT
GRANT INSERT ON dbo.Marca TO Rol_Operador;
GO
REVOKE INSERT ON dbo.Marca FROM Rol_Operador;
GO

EXECUTE AS USER = 'usr_consulta';
SELECT TOP 3 IdTipoEquipo, Nombre FROM dbo.TipoEquipo;
BEGIN TRY
    SELECT TOP 1 * FROM dbo.Auditoria;
END TRY
BEGIN CATCH
    SELECT ERROR_NUMBER() AS ErrorPermisoConsulta, ERROR_MESSAGE() AS MensajeBloqueoConsulta;
END CATCH;
REVERT;
GO
