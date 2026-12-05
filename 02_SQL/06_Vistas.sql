USE ServicioTecnicoBD;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Vistas operativas

-- Alimenta el tablero principal del taller con ordenes en curso, dias transcurridos y tecnico responsable.
CREATE OR ALTER VIEW dbo.vw_OrdenesTallerActivas
AS
SELECT 
    o.IdOrdenServicio,
    o.Folio,
    LTRIM(RTRIM(c.Nombre + N' ' + ISNULL(c.Apellidos, N''))) AS Cliente,
    c.Telefono,
    te.Nombre AS TipoDispositivo,
    m.Nombre + N' ' + eq.Modelo AS Dispositivo,
    eq.NumeroSerie,
    eo.Nombre AS EstadoActual,
    o.FallaReportada,
    o.Presupuesto,
    o.FechaRecepcion,
    DATEDIFF(DAY, o.FechaRecepcion, SYSDATETIME()) AS DiasEnTaller,
    ISNULL((
        SELECT TOP 1 LTRIM(RTRIM(emp.Nombre + N' ' + ISNULL(emp.Apellidos, N'')))
        FROM dbo.OrdenTecnico ot
        INNER JOIN dbo.Empleado emp ON ot.IdEmpleado = emp.IdEmpleado
        WHERE ot.IdOrdenServicio = o.IdOrdenServicio
          AND ot.EsResponsable = 1
          AND ot.FechaFin IS NULL
        ORDER BY ot.FechaAsignacion DESC, ot.IdOrdenTecnico DESC
    ), N'Sin asignar') AS TecnicoAsignado
FROM dbo.OrdenServicio o
INNER JOIN dbo.Cliente c ON o.IdCliente = c.IdCliente
INNER JOIN dbo.Equipo eq ON o.IdEquipo = eq.IdEquipo
INNER JOIN dbo.TipoEquipo te ON eq.IdTipoEquipo = te.IdTipoEquipo
INNER JOIN dbo.Marca m ON eq.IdMarca = m.IdMarca
INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
WHERE eo.EsFinal = 0;
GO

-- Alimenta la pantalla de almacen y compras mostrando existencias con semaforo de alerta de stock.
CREATE OR ALTER VIEW dbo.vw_InventarioStockAlerta
AS
SELECT 
    r.IdRefaccion,
    r.SKU,
    r.Nombre AS Refaccion,
    c.Nombre AS Categoria,
    r.CostoReferencia,
    r.PrecioVenta,
    ISNULL(i.Existencia, 0) AS Existencia,
    r.StockMinimo,
    CASE 
        WHEN i.IdInventario IS NULL THEN N'SIN REGISTRO'
        WHEN i.Existencia <= 0 THEN N'AGOTADO'
        WHEN i.Existencia <= r.StockMinimo THEN N'CRITICO'
        WHEN i.Existencia <= (r.StockMinimo + 2) THEN N'BAJO'
        ELSE N'NORMAL'
    END AS EstadoStock,
    CAST(r.PrecioVenta * ISNULL(i.Existencia, 0) AS DECIMAL(14,2)) AS ValorInventario
FROM dbo.Refaccion r
INNER JOIN dbo.CategoriaRefaccion c ON c.IdCategoriaRefaccion = r.IdCategoriaRefaccion
LEFT JOIN dbo.Inventario i ON i.IdRefaccion = r.IdRefaccion
WHERE r.Activo = 1;
GO

-- Proyeccion tecnica de ordenes sin datos financieros (costos, pagos ni saldos) para minimo privilegio de Rol_Tecnico/Rol_Consulta.
CREATE OR ALTER VIEW dbo.vw_HistorialTecnicoOrdenes
AS
SELECT 
    o.IdOrdenServicio,
    o.IdCliente,
    o.Folio,
    LTRIM(RTRIM(c.Nombre + N' ' + ISNULL(c.Apellidos, N''))) AS Cliente,
    m.Nombre + N' ' + eq.Modelo AS Dispositivo,
    eq.NumeroSerie,
    eo.Nombre AS EstadoOrden,
    o.FechaRecepcion,
    o.FechaPrometida,
    o.FechaEntrega,
    o.FallaReportada,
    o.DiagnosticoGeneral,
    ISNULL((
        SELECT TOP 1 LTRIM(RTRIM(emp.Nombre + N' ' + ISNULL(emp.Apellidos, N'')))
        FROM dbo.OrdenTecnico ot
        INNER JOIN dbo.Empleado emp ON ot.IdEmpleado = emp.IdEmpleado
        WHERE ot.IdOrdenServicio = o.IdOrdenServicio
          AND ot.EsResponsable = 1
          AND ot.FechaFin IS NULL
        ORDER BY ot.FechaAsignacion DESC, ot.IdOrdenTecnico DESC
    ), N'Sin asignar') AS TecnicoAsignado,
    CASE 
        WHEN o.IdEstadoOrden = 8 AND o.FechaEntrega IS NOT NULL THEN
            CASE 
                WHEN (ISNULL(TRY_CAST(cfg.Valor AS INT), 30) - DATEDIFF(DAY, o.FechaEntrega, SYSDATETIME())) > 0
                    THEN (ISNULL(TRY_CAST(cfg.Valor AS INT), 30) - DATEDIFF(DAY, o.FechaEntrega, SYSDATETIME()))
                ELSE 0
            END
        ELSE 0
    END AS DiasGarantia
FROM dbo.OrdenServicio o
INNER JOIN dbo.Cliente c ON o.IdCliente = c.IdCliente
INNER JOIN dbo.Equipo eq ON o.IdEquipo = eq.IdEquipo
INNER JOIN dbo.Marca m ON eq.IdMarca = m.IdMarca
INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
LEFT JOIN dbo.Configuracion cfg ON cfg.Clave = N'DIAS_GARANTIA_DEFAULT';
GO

-- 2. Vistas relacionales

-- Alimenta el expediente de clientes mostrando datos de contacto, total de equipos, reparaciones y gasto historico (ordenes + ventas).
CREATE OR ALTER VIEW dbo.vw_ExpedienteCliente
AS
SELECT 
    c.IdCliente,
    LTRIM(RTRIM(c.Nombre + N' ' + ISNULL(c.Apellidos, N''))) AS Cliente,
    c.Telefono,
    c.Correo,
    c.Direccion,
    c.FechaRegistro,
    c.Activo,
    ISNULL(eqCnt.TotalEquipos, 0) AS TotalEquiposRegistrados,
    ISNULL(ordCnt.TotalOrdenes, 0) AS TotalOrdenesServicio,
    ISNULL(pgTot.TotalPagado, CAST(0.00 AS DECIMAL(12,2))) AS TotalPagadoHistorico
FROM dbo.Cliente c
OUTER APPLY (
    SELECT COUNT(*) AS TotalEquipos
    FROM dbo.Equipo eq
    WHERE eq.IdCliente = c.IdCliente
) eqCnt
OUTER APPLY (
    SELECT COUNT(*) AS TotalOrdenes
    FROM dbo.OrdenServicio o
    WHERE o.IdCliente = c.IdCliente
) ordCnt
OUTER APPLY (
    SELECT SUM(p.Importe) AS TotalPagado
    FROM dbo.Pago p
    LEFT JOIN dbo.OrdenServicio o ON p.IdOrdenServicio = o.IdOrdenServicio
    LEFT JOIN dbo.VentaRefaccion v ON p.IdVentaRefaccion = v.IdVentaRefaccion
    WHERE p.Estado = N'Aplicado'
      AND (o.IdCliente = c.IdCliente OR v.IdCliente = c.IdCliente)
) pgTot;
GO

-- Alimenta la pantalla de cobro y emision de recibos desglosando servicios activos, refacciones usadas y saldo pendiente.
-- Las ordenes canceladas (Estado = 'Cancelada') reportan 0.00 en costos y saldo pendiente y excluyen servicios con EstadoActividad = 'Cancelada'.
CREATE OR ALTER VIEW dbo.vw_TicketOrdenCompleto
AS
SELECT 
    o.IdOrdenServicio,
    o.Folio,
    LTRIM(RTRIM(c.Nombre + N' ' + ISNULL(c.Apellidos, N''))) AS Cliente,
    c.Telefono,
    m.Nombre + N' ' + eq.Modelo AS Dispositivo,
    eq.NumeroSerie,
    eo.Nombre AS EstadoOrden,
    o.FechaRecepcion,
    o.FechaEntrega,
    o.DiagnosticoGeneral,
    CASE 
        WHEN o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada' THEN CAST(0.00 AS DECIMAL(12,2))
        ELSE ISNULL(srv.TotalServicios, CAST(0.00 AS DECIMAL(12,2)))
    END AS TotalServicios,
    CASE 
        WHEN o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada' THEN CAST(0.00 AS DECIMAL(12,2))
        ELSE ISNULL(ref.TotalRefacciones, CAST(0.00 AS DECIMAL(12,2)))
    END AS TotalRefacciones,
    CASE 
        WHEN o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada' THEN CAST(0.00 AS DECIMAL(12,2))
        ELSE (ISNULL(srv.TotalServicios, CAST(0.00 AS DECIMAL(12,2))) + ISNULL(ref.TotalRefacciones, CAST(0.00 AS DECIMAL(12,2))))
    END AS TotalCostoCalculado,
    ISNULL(pg.TotalPagado, CAST(0.00 AS DECIMAL(12,2))) AS TotalPagado,
    CASE 
        WHEN o.IdEstadoOrden = 9 OR eo.Nombre = N'Cancelada' THEN CAST(0.00 AS DECIMAL(12,2))
        ELSE (
            (ISNULL(srv.TotalServicios, CAST(0.00 AS DECIMAL(12,2))) + ISNULL(ref.TotalRefacciones, CAST(0.00 AS DECIMAL(12,2))))
            - ISNULL(pg.TotalPagado, CAST(0.00 AS DECIMAL(12,2)))
        )
    END AS SaldoPendiente
FROM dbo.OrdenServicio o
INNER JOIN dbo.Cliente c ON o.IdCliente = c.IdCliente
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
) pg;
GO

-- Alimenta la consulta de caja diaria de ventas en mostrador agregando correctamente pagos multiples y metodo determinista.
CREATE OR ALTER VIEW dbo.vw_VentasMostradorDetalladas
AS
SELECT 
    v.IdVentaRefaccion,
    v.Folio,
    v.FechaVenta,
    LTRIM(RTRIM(c.Nombre + N' ' + ISNULL(c.Apellidos, N''))) AS Cliente,
    u.NombreUsuario AS Vendedor,
    v.Estado,
    ISNULL(det.PartidasVendidas, 0) AS PartidasVendidas,
    ISNULL(det.TotalPiezas, 0) AS TotalPiezas,
    ISNULL(det.TotalVenta, CAST(0.00 AS DECIMAL(12,2))) AS TotalVenta,
    ISNULL(pg.MontoPagado, CAST(0.00 AS DECIMAL(12,2))) AS MontoPagado,
    CASE 
        WHEN ISNULL(pg.CantidadPagos, 0) = 0 THEN N'Pendiente'
        WHEN pg.MetodosDistintos > 1 THEN N'Mixto'
        ELSE ISNULL(pg.MetodoUnico, N'Pendiente')
    END AS MetodoPago
FROM dbo.VentaRefaccion v
INNER JOIN dbo.Cliente c ON v.IdCliente = c.IdCliente
LEFT JOIN dbo.Usuario u ON u.IdUsuario = v.IdUsuario
OUTER APPLY (
    SELECT 
        COUNT(*) AS PartidasVendidas,
        SUM(dv.Cantidad) AS TotalPiezas,
        SUM(dv.Cantidad * dv.PrecioUnitario) AS TotalVenta
    FROM dbo.DetalleVenta dv
    WHERE dv.IdVentaRefaccion = v.IdVentaRefaccion
) det
OUTER APPLY (
    SELECT 
        COUNT(*) AS CantidadPagos,
        COUNT(DISTINCT p.IdMetodoPago) AS MetodosDistintos,
        SUM(p.Importe) AS MontoPagado,
        MAX(mp.Nombre) AS MetodoUnico
    FROM dbo.Pago p
    INNER JOIN dbo.MetodoPago mp ON p.IdMetodoPago = mp.IdMetodoPago
    WHERE p.IdVentaRefaccion = v.IdVentaRefaccion
      AND p.Estado = N'Aplicado'
) pg;
GO

-- 3. Vistas analiticas para reportes

-- Alimenta el Reporte Gerencial 1 mostrando ingresos mensuales con nombre de mes determinista en español.
CREATE OR ALTER VIEW dbo.vw_ReporteIngresosMensuales
AS
SELECT 
    YEAR(FechaPago) AS Anio,
    MONTH(FechaPago) AS MesNumero,
    CHOOSE(MONTH(FechaPago),
        N'enero', N'febrero', N'marzo', N'abril', N'mayo', N'junio',
        N'julio', N'agosto', N'septiembre', N'octubre', N'noviembre', N'diciembre'
    ) AS MesNombre,
    COUNT(IdPago) AS TotalTransacciones,
    SUM(CASE WHEN IdOrdenServicio IS NOT NULL THEN Importe ELSE 0 END) AS IngresosServiciosTaller,
    SUM(CASE WHEN IdVentaRefaccion IS NOT NULL THEN Importe ELSE 0 END) AS IngresosVentasMostrador,
    SUM(Importe) AS IngresoTotal
FROM dbo.Pago
WHERE Estado = N'Aplicado'
GROUP BY YEAR(FechaPago), MONTH(FechaPago);
GO

-- Alimenta el Reporte Gerencial 2 identificando los servicios mas demandados excluyendo actividades y ordenes canceladas.
CREATE OR ALTER VIEW dbo.vw_TopServiciosSolicitados
AS
SELECT 
    s.IdServicio,
    s.Nombre AS Servicio,
    cs.Nombre AS Categoria,
    s.PrecioBase,
    ISNULL(agg.VecesSolicitado, 0) AS VecesSolicitado,
    ISNULL(agg.CantidadTotal, 0) AS CantidadTotal,
    ISNULL(agg.TotalRecaudado, CAST(0.00 AS DECIMAL(12,2))) AS TotalRecaudado
FROM dbo.Servicio s
INNER JOIN dbo.CategoriaServicio cs ON cs.IdCategoriaServicio = s.IdCategoriaServicio
OUTER APPLY (
    SELECT 
        COUNT(*) AS VecesSolicitado,
        SUM(dos.Cantidad) AS CantidadTotal,
        SUM(dos.Cantidad * dos.PrecioUnitario) AS TotalRecaudado
    FROM dbo.DetalleOrdenServicio dos
    INNER JOIN dbo.OrdenServicio o ON dos.IdOrdenServicio = o.IdOrdenServicio
    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
    WHERE dos.IdServicio = s.IdServicio
      AND dos.EstadoActividad <> N'Cancelada'
      AND o.IdEstadoOrden <> 9
      AND eo.Nombre <> N'Cancelada'
) agg;
GO

-- Alimenta el Reporte Gerencial 3 midiendo la productividad de tecnicos sin duplicar entre co-tecnicos/reasignaciones y excluyendo canceladas.
CREATE OR ALTER VIEW dbo.vw_RendimientoTecnicos
AS
WITH OrdenesPorTecnico AS (
    SELECT DISTINCT
        ot.IdEmpleado,
        o.IdOrdenServicio,
        o.IdEstadoOrden,
        eo.EsFinal
    FROM dbo.OrdenTecnico ot
    INNER JOIN dbo.OrdenServicio o ON ot.IdOrdenServicio = o.IdOrdenServicio
    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
    WHERE o.IdEstadoOrden <> 9
      AND eo.Nombre <> N'Cancelada'
),
PresupuestoUnicoOrden AS (
    SELECT 
        ot.IdEmpleado,
        ot.IdOrdenServicio,
        ISNULL(o.Presupuesto, CAST(0.00 AS DECIMAL(12,2))) AS Presupuesto,
        ROW_NUMBER() OVER (
            PARTITION BY ot.IdOrdenServicio
            ORDER BY ot.EsResponsable DESC,
                     CASE WHEN ot.FechaFin IS NULL THEN 0 ELSE 1 END,
                     ot.FechaAsignacion DESC,
                     ot.IdOrdenTecnico DESC
        ) AS rn
    FROM dbo.OrdenTecnico ot
    INNER JOIN dbo.OrdenServicio o ON ot.IdOrdenServicio = o.IdOrdenServicio
    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
    WHERE o.IdEstadoOrden <> 9
      AND eo.Nombre <> N'Cancelada'
)
SELECT 
    e.IdEmpleado,
    LTRIM(RTRIM(e.Nombre + N' ' + ISNULL(e.Apellidos, N''))) AS Tecnico,
    e.Puesto,
    ISNULL(ord.TotalOrdenesAsignadas, 0) AS TotalOrdenesAsignadas,
    ISNULL(ord.OrdenesEntregadas, 0) AS OrdenesEntregadas,
    ISNULL(ord.OrdenesEnProceso, 0) AS OrdenesEnProceso,
    ISNULL(ppto.MontoTotalPresupuestado, CAST(0.00 AS DECIMAL(12,2))) AS MontoTotalPresupuestado
FROM dbo.Empleado e
OUTER APPLY (
    SELECT 
        COUNT(DISTINCT opt.IdOrdenServicio) AS TotalOrdenesAsignadas,
        COUNT(DISTINCT CASE WHEN opt.IdEstadoOrden = 8 THEN opt.IdOrdenServicio END) AS OrdenesEntregadas,
        COUNT(DISTINCT CASE WHEN opt.EsFinal = 0 THEN opt.IdOrdenServicio END) AS OrdenesEnProceso
    FROM OrdenesPorTecnico opt
    WHERE opt.IdEmpleado = e.IdEmpleado
) ord
OUTER APPLY (
    SELECT SUM(puo.Presupuesto) AS MontoTotalPresupuestado
    FROM PresupuestoUnicoOrden puo
    WHERE puo.IdEmpleado = e.IdEmpleado
      AND puo.rn = 1
) ppto
WHERE e.Puesto = N'Tecnico';
GO
