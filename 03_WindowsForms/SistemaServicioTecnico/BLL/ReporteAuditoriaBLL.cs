using System;
using System.Data;
using SistemaServicioTecnico.DAL;

namespace SistemaServicioTecnico.BLL
{
    public class ReporteAuditoriaBLL
    {
        private readonly ReporteAuditoriaDAL _dal = new ReporteAuditoriaDAL();

        public DataTable ObtenerReporteIngresosMensuales()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            return _dal.ObtenerReporteIngresosMensuales();
        }

        public DataTable ObtenerReporteIngresosPeriodo(DateTime fechaInicio, DateTime fechaFin, int? idMetodoPago = null)
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            if (fechaFin.Date < fechaInicio.Date)
                throw new ArgumentException("La fecha final no puede ser menor a la fecha inicial.");

            if (idMetodoPago.HasValue && idMetodoPago.Value < 0)
                throw new ArgumentException("El filtro de método de pago no es válido.");

            int? filtroMetodo = idMetodoPago.HasValue && idMetodoPago.Value > 0 ? idMetodoPago : null;
            return _dal.ObtenerReporteIngresosPeriodo(fechaInicio.Date, fechaFin.Date, filtroMetodo);
        }

        public DataTable ObtenerReporteOrdenesPeriodo(DateTime fechaInicio, DateTime fechaFin, int? idEstadoOrden = null)
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            if (fechaFin.Date < fechaInicio.Date)
                throw new ArgumentException("La fecha final no puede ser menor a la fecha inicial.");

            if (idEstadoOrden.HasValue && idEstadoOrden.Value < 0)
                throw new ArgumentException("El filtro de estado de orden no es válido.");

            int? filtroEstado = idEstadoOrden.HasValue && idEstadoOrden.Value > 0 ? idEstadoOrden : null;
            return _dal.ObtenerReporteOrdenesPeriodo(fechaInicio.Date, fechaFin.Date, filtroEstado);
        }

        public DataTable ObtenerTopServicios()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            return _dal.ObtenerTopServicios();
        }

        public DataTable ObtenerRendimientoTecnicos()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            return _dal.ObtenerRendimientoTecnicos();
        }

        public DataTable ObtenerStockAlerta()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            return _dal.ObtenerStockAlerta();
        }

        public DataTable ObtenerExpedienteClientes()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            return _dal.ObtenerExpedienteClientes();
        }

        public DataTable ObtenerAuditoria()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolAuditor);

            return _dal.ObtenerAuditoria();
        }
    }
}
