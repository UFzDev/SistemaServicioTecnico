using System;
using System.Data;
using System.Data.SqlClient;

namespace SistemaServicioTecnico.DAL
{
    public class ReporteAuditoriaDAL
    {
        public DataTable ObtenerReporteIngresosMensuales()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT * FROM dbo.vw_ReporteIngresosMensuales ORDER BY Anio DESC, MesNumero DESC;",
                timeoutSegundos: ConexionBD.TimeoutReportesSegundos);
        }

        public DataTable ObtenerReporteIngresosPeriodo(DateTime fechaInicio, DateTime fechaFin, int? idMetodoPago = null)
        {
            return ConexionBD.EjecutarConsultaTabla(
                "dbo.usp_ReporteIngresosPeriodo",
                cmd =>
                {
                    ConexionBD.AgregarParametro(cmd, "@FechaInicio", SqlDbType.DateTime2, fechaInicio.Date);
                    ConexionBD.AgregarParametro(cmd, "@FechaFin", SqlDbType.DateTime2, fechaFin.Date);
                    ConexionBD.AgregarParametro(
                        cmd,
                        "@IdMetodoPago",
                        SqlDbType.Int,
                        idMetodoPago.HasValue && idMetodoPago.Value > 0 ? (object)idMetodoPago.Value : DBNull.Value);
                },
                timeoutSegundos: ConexionBD.TimeoutReportesSegundos,
                commandType: CommandType.StoredProcedure);
        }

        public DataTable ObtenerReporteOrdenesPeriodo(DateTime fechaInicio, DateTime fechaFin, int? idEstadoOrden = null)
        {
            return ConexionBD.EjecutarConsultaTabla(
                "dbo.usp_ReporteOrdenesPeriodo",
                cmd =>
                {
                    ConexionBD.AgregarParametro(cmd, "@FechaInicio", SqlDbType.DateTime2, fechaInicio.Date);
                    ConexionBD.AgregarParametro(cmd, "@FechaFin", SqlDbType.DateTime2, fechaFin.Date);
                    ConexionBD.AgregarParametro(
                        cmd,
                        "@IdEstadoOrden",
                        SqlDbType.Int,
                        idEstadoOrden.HasValue && idEstadoOrden.Value > 0 ? (object)idEstadoOrden.Value : DBNull.Value);
                },
                timeoutSegundos: ConexionBD.TimeoutReportesSegundos,
                commandType: CommandType.StoredProcedure);
        }

        public DataTable ObtenerTopServicios()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT * FROM dbo.vw_TopServiciosSolicitados ORDER BY TotalRecaudado DESC;",
                timeoutSegundos: ConexionBD.TimeoutReportesSegundos);
        }

        public DataTable ObtenerRendimientoTecnicos()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT * FROM dbo.vw_RendimientoTecnicos ORDER BY OrdenesEntregadas DESC;",
                timeoutSegundos: ConexionBD.TimeoutReportesSegundos);
        }

        public DataTable ObtenerStockAlerta()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT * FROM dbo.vw_InventarioStockAlerta ORDER BY Existencia ASC;",
                timeoutSegundos: ConexionBD.TimeoutReportesSegundos);
        }

        public DataTable ObtenerExpedienteClientes()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT * FROM dbo.vw_ExpedienteCliente ORDER BY TotalPagadoHistorico DESC;",
                timeoutSegundos: ConexionBD.TimeoutReportesSegundos);
        }

        public DataTable ObtenerAuditoria()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "dbo.usp_ObtenerAuditoria",
                timeoutSegundos: ConexionBD.TimeoutReportesSegundos,
                commandType: CommandType.StoredProcedure);
        }
    }
}
