using System;
using System.Data;
using System.Data.SqlClient;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.DAL
{
    public class OperacionesTallerDAL
    {
        public DataTable ObtenerOrdenesParaTaller()
        {
            const string sql = @"
                SELECT 
                    IdOrdenServicio, 
                    (Folio + N' - ' + Cliente + N' (' + Dispositivo + N')') AS DescripcionOrden, 
                    EstadoActual, 
                    IdOrdenServicio AS Id 
                FROM dbo.vw_OrdenesTallerActivas 
                ORDER BY IdOrdenServicio DESC;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public DataTable ObtenerEstadoOrden(int idOrdenServicio)
        {
            const string sql = @"
                SELECT
                    o.IdOrdenServicio,
                    o.Folio,
                    o.IdEstadoOrden,
                    eo.Nombre AS EstadoOrden,
                    eo.EsFinal,
                    dbo.fn_DiasGarantiaRestantes(o.IdOrdenServicio) AS DiasGarantia,
                    tec.IdEmpleado AS IdTecnicoResponsable,
                    ISNULL(tec.Tecnico, N'Sin asignar') AS TecnicoAsignado
                FROM dbo.OrdenServicio o
                INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
                OUTER APPLY (
                    SELECT TOP 1
                        ot.IdEmpleado,
                        LTRIM(RTRIM(emp.Nombre + N' ' + emp.Apellidos)) AS Tecnico
                    FROM dbo.OrdenTecnico ot
                    INNER JOIN dbo.Empleado emp ON ot.IdEmpleado = emp.IdEmpleado
                    WHERE ot.IdOrdenServicio = o.IdOrdenServicio
                      AND ot.EsResponsable = 1
                      AND ot.FechaFin IS NULL
                    ORDER BY ot.FechaAsignacion DESC
                ) tec
                WHERE o.IdOrdenServicio = @Id;";

            return ConexionBD.EjecutarConsultaTabla(
                sql,
                cmd => ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idOrdenServicio));
        }

        public void ObtenerTotalesOrden(int idOrdenServicio, out decimal costoTotal, out decimal saldoPendiente, out int diasGarantia)
        {
            const string sql = @"
                SELECT 
                    dbo.fn_CostoTotalOrden(@Id) AS Costo, 
                    dbo.fn_SaldoPendienteOrden(@Id) AS Saldo, 
                    dbo.fn_DiasGarantiaRestantes(@Id) AS Garantia;";

            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idOrdenServicio);

                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (!dr.Read())
                        throw new InvalidOperationException("No se pudieron consultar los totales de la orden.");

                    costoTotal = dr["Costo"] != DBNull.Value ? Convert.ToDecimal(dr["Costo"]) : 0m;
                    saldoPendiente = dr["Saldo"] != DBNull.Value ? Convert.ToDecimal(dr["Saldo"]) : 0m;
                    diasGarantia = dr["Garantia"] != DBNull.Value ? Convert.ToInt32(dr["Garantia"]) : 0;
                }
            }
        }

        public DataTable ObtenerRefaccionesOrden(int idOrdenServicio)
        {
            const string sql = @"
                SELECT 
                    orf.IdOrdenRefaccion, 
                    r.SKU, 
                    r.Nombre AS Refaccion, 
                    orf.Cantidad, 
                    orf.PrecioUnitario, 
                    (orf.Cantidad * orf.PrecioUnitario) AS Subtotal, 
                    orf.FechaConsumo 
                FROM dbo.OrdenRefaccion orf 
                INNER JOIN dbo.Refaccion r ON orf.IdRefaccion = r.IdRefaccion 
                WHERE orf.IdOrdenServicio = @Id 
                ORDER BY orf.IdOrdenRefaccion DESC;";

            return ConexionBD.EjecutarConsultaTabla(
                sql,
                cmd => ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idOrdenServicio));
        }

        public DataTable ObtenerDetalleOrdenServicios(int idOrdenServicio)
        {
            const string sql = @"
                SELECT
                    dos.IdDetalleOrdenServicio,
                    dos.IdServicio,
                    s.Nombre AS Servicio,
                    ISNULL(dos.DescripcionTrabajo, N'') AS DescripcionTrabajo,
                    dos.Cantidad,
                    dos.PrecioUnitario,
                    (dos.Cantidad * dos.PrecioUnitario) AS Subtotal,
                    dos.EstadoActividad,
                    dos.Obligatoria,
                    dos.FechaFinalizacion
                FROM dbo.DetalleOrdenServicio dos
                INNER JOIN dbo.Servicio s ON dos.IdServicio = s.IdServicio
                WHERE dos.IdOrdenServicio = @Id
                ORDER BY dos.IdDetalleOrdenServicio DESC;";

            return ConexionBD.EjecutarConsultaTabla(
                sql,
                cmd => ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idOrdenServicio));
        }

        public void AgregarServicioOrden(DetalleOrdenServicio detalle, int idUsuario)
        {
            if (detalle == null)
                throw new ArgumentNullException(nameof(detalle));

            AgregarServicioOrden(
                detalle.IdOrdenServicio,
                detalle.IdServicio,
                detalle.DescripcionTrabajo,
                detalle.Cantidad > 0 ? detalle.Cantidad : 1,
                detalle.PrecioUnitario > 0 ? (decimal?)detalle.PrecioUnitario : null,
                detalle.Obligatoria,
                idUsuario);
        }

        public void AgregarServicioOrden(
            int idOrdenServicio,
            int idServicio,
            string descripcionTrabajo,
            int cantidad,
            decimal? precioUnitario,
            bool obligatoria,
            int idUsuario)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_DetalleOrdenServicioAgregar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdOrdenServicio", SqlDbType.Int, idOrdenServicio);
                ConexionBD.AgregarParametro(cmd, "@IdServicio", SqlDbType.Int, idServicio);
                ConexionBD.AgregarParametro(cmd, "@DescripcionTrabajo", SqlDbType.NVarChar, ConexionBD.ValorONull(descripcionTrabajo), 600);
                ConexionBD.AgregarParametro(cmd, "@Cantidad", SqlDbType.Int, cantidad);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@PrecioUnitario",
                    SqlDbType.Decimal,
                    precioUnitario.HasValue ? (object)precioUnitario.Value : DBNull.Value,
                    precision: 12,
                    scale: 2);
                ConexionBD.AgregarParametro(cmd, "@Obligatoria", SqlDbType.Bit, obligatoria);

                cmd.ExecuteNonQuery();
            }
        }

        public void ActualizarEstadoServicioOrden(int idDetalleOrdenServicio, string nuevoEstadoActividad, int idUsuario)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_DetalleOrdenServicioActualizarEstado", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdDetalleOrdenServicio", SqlDbType.Int, idDetalleOrdenServicio);
                ConexionBD.AgregarParametro(cmd, "@EstadoActividad", SqlDbType.NVarChar, nuevoEstadoActividad?.Trim(), 20);

                cmd.ExecuteNonQuery();
            }
        }

        public void ConsumirRefaccionEnOrden(int idOrdenServicio, int idRefaccion, int cantidad, int idUsuario)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_Tx_ConsumirRefaccionEnOrden", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdOrdenServicio", SqlDbType.Int, idOrdenServicio);
                ConexionBD.AgregarParametro(cmd, "@IdRefaccion", SqlDbType.Int, idRefaccion);
                ConexionBD.AgregarParametro(cmd, "@Cantidad", SqlDbType.Int, cantidad);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);

                cmd.ExecuteNonQuery();
            }
        }

        public void QuitarRefaccionOrden(int idOrdenRefaccion, int idUsuario)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_Tx_QuitarRefaccionOrden", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdOrdenRefaccion", SqlDbType.Int, idOrdenRefaccion);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);

                cmd.ExecuteNonQuery();
            }
        }

        public int RegistrarPagoOrden(Pago pago, int idUsuario)
        {
            if (pago == null)
                throw new ArgumentNullException(nameof(pago));
            if (!pago.IdOrdenServicio.HasValue || pago.IdOrdenServicio.Value <= 0)
                throw new ArgumentException("El pago debe especificar un IdOrdenServicio válido.", nameof(pago));

            return RegistrarPagoOrden(
                pago.IdOrdenServicio.Value,
                pago.IdMetodoPago,
                idUsuario,
                pago.Importe,
                pago.Referencia);
        }

        public int RegistrarPagoOrden(int idOrdenServicio, int idMetodoPago, int idUsuario, decimal importe, string referencia = null)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_RegistrarPago", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdOrdenServicio", SqlDbType.Int, idOrdenServicio);
                ConexionBD.AgregarParametro(cmd, "@IdVentaRefaccion", SqlDbType.Int, DBNull.Value);
                ConexionBD.AgregarParametro(cmd, "@IdMetodoPago", SqlDbType.Int, idMetodoPago);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);
                ConexionBD.AgregarParametro(cmd, "@Importe", SqlDbType.Decimal, importe, precision: 12, scale: 2);
                ConexionBD.AgregarParametro(cmd, "@Referencia", SqlDbType.NVarChar, ConexionBD.ValorONull(referencia), 120);

                return ConexionBD.ObtenerEnteroEscalar(cmd, "usp_RegistrarPago");
            }
        }

        public void FinalizarYEntregarOrden(int idOrdenServicio, int idUsuario, int idMetodoPago)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_Tx_FinalizarYEntregarOrden", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdOrdenServicio", SqlDbType.Int, idOrdenServicio);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);
                ConexionBD.AgregarParametro(cmd, "@IdMetodoPago", SqlDbType.Int, idMetodoPago);

                cmd.ExecuteNonQuery();
            }
        }

        public void CancelarOrdenServicio(int idOrdenServicio, int idUsuario, string motivo)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_Tx_CancelarOrdenServicio", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdOrdenServicio", SqlDbType.Int, idOrdenServicio);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@Motivo",
                    SqlDbType.NVarChar,
                    string.IsNullOrWhiteSpace(motivo) ? "Cancelación desde módulo de ajustes" : motivo.Trim(),
                    400);

                cmd.ExecuteNonQuery();
            }
        }

        public void AjustarInventario(int idRefaccion, int cantidadAjuste, int idUsuario, string motivo)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_AjustarInventario", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdRefaccion", SqlDbType.Int, idRefaccion);
                ConexionBD.AgregarParametro(cmd, "@CantidadAjuste", SqlDbType.Int, cantidadAjuste);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);
                ConexionBD.AgregarParametro(cmd, "@Motivo", SqlDbType.NVarChar, motivo?.Trim(), 300);

                cmd.ExecuteNonQuery();
            }
        }

        public DataTable ObtenerMovimientosInventario()
        {
            const string sql = @"
                SELECT TOP 100 
                    m.IdMovimientoInventario AS ID, 
                    r.SKU, 
                    r.Nombre AS Refaccion, 
                    m.TipoMovimiento AS Tipo, 
                    m.Cantidad, 
                    m.Motivo, 
                    m.FechaMovimiento AS Fecha 
                FROM dbo.MovimientoInventario m 
                INNER JOIN dbo.Refaccion r ON m.IdRefaccion = r.IdRefaccion 
                ORDER BY m.IdMovimientoInventario DESC;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public DataTable ObtenerHistorialTickets()
        {
            const string sql = @"
                SELECT 
                    t.IdOrdenServicio, 
                    t.Folio, 
                    t.Cliente, 
                    t.Dispositivo, 
                    ISNULL(t.NumeroSerie, N'') AS NumeroSerie, 
                    t.EstadoOrden, 
                    t.FechaRecepcion AS Recepcion, 
                    t.FechaEntrega AS Entrega, 
                    t.TotalServicios, 
                    t.TotalRefacciones, 
                    t.TotalCostoCalculado AS Total, 
                    t.TotalPagado AS Pagado, 
                    t.SaldoPendiente AS Saldo, 
                    dbo.fn_DiasGarantiaRestantes(t.IdOrdenServicio) AS DiasGarantia 
                FROM dbo.vw_TicketOrdenCompleto t 
                ORDER BY t.IdOrdenServicio DESC;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public DataTable ObtenerHistorialTecnico()
        {
            const string sql = @"
                SELECT
                    IdOrdenServicio,
                    IdCliente,
                    Folio,
                    Cliente,
                    Dispositivo,
                    ISNULL(NumeroSerie, N'') AS NumeroSerie,
                    EstadoOrden,
                    FechaRecepcion AS Recepcion,
                    FechaPrometida,
                    FechaEntrega AS Entrega,
                    ISNULL(FallaReportada, N'') AS FallaReportada,
                    ISNULL(DiagnosticoGeneral, N'') AS DiagnosticoGeneral,
                    TecnicoAsignado,
                    DiasGarantia
                FROM dbo.vw_HistorialTecnicoOrdenes
                ORDER BY IdOrdenServicio DESC;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public string ObtenerClasificacionCliente(int idCliente)
        {
            const string sql = "SELECT dbo.fn_ClasificacionCliente(@Id);";
            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idCliente);

                con.Open();
                object res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                    throw new InvalidOperationException("No se pudo obtener la clasificación del cliente.");
                return res.ToString();
            }
        }

        public DataTable ObtenerHistorialPorCliente(int idCliente)
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT * FROM dbo.fn_HistorialOrdenesCliente(@Id) ORDER BY IdOrdenServicio DESC;",
                cmd => ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idCliente));
        }

        public DataTable ObtenerHistorialTecnicoPorCliente(int idCliente)
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT * FROM dbo.fn_HistorialTecnicoCliente(@Id) ORDER BY IdOrdenServicio DESC;",
                cmd => ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idCliente));
        }
    }
}
