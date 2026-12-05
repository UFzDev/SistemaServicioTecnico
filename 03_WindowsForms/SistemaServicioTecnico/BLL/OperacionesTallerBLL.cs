using System;
using System.Collections.Generic;
using System.Data;
using SistemaServicioTecnico.DAL;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public class OperacionesTallerBLL
    {
        private static readonly HashSet<string> _estadosActividadValidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Pendiente",
            "EnProceso",
            "Completada",
            "Cancelada"
        };

        private readonly OperacionesTallerDAL _dal = new OperacionesTallerDAL();

        public DataTable ObtenerOrdenesParaTaller()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _dal.ObtenerOrdenesParaTaller();
        }

        public DataTable ObtenerEstadoOrden(int idOrdenServicio)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio válida.");
            return _dal.ObtenerEstadoOrden(idOrdenServicio);
        }

        public void ObtenerTotalesOrden(int idOrdenServicio, out decimal costoTotal, out decimal saldoPendiente, out int diasGarantia)
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio válida.");
            _dal.ObtenerTotalesOrden(idOrdenServicio, out costoTotal, out saldoPendiente, out diasGarantia);
        }

        public DataTable ObtenerRefaccionesOrden(int idOrdenServicio)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio válida.");
            return _dal.ObtenerRefaccionesOrden(idOrdenServicio);
        }

        public DataTable ObtenerDetalleOrdenServicios(int idOrdenServicio)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio válida.");
            return _dal.ObtenerDetalleOrdenServicios(idOrdenServicio);
        }

        public void AgregarServicioOrden(DetalleOrdenServicio detalle)
        {
            if (detalle == null)
                throw new ArgumentNullException(nameof(detalle));

            AgregarServicioOrden(
                detalle.IdOrdenServicio,
                detalle.IdServicio,
                detalle.DescripcionTrabajo,
                detalle.Cantidad > 0 ? detalle.Cantidad : 1,
                detalle.PrecioUnitario > 0 ? (decimal?)detalle.PrecioUnitario : null,
                detalle.Obligatoria);
        }

        public void AgregarServicioOrden(
            int idOrdenServicio,
            int idServicio,
            string descripcionTrabajo,
            int cantidad = 1,
            decimal? precioUnitario = null,
            bool obligatoria = true)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolTecnico);

            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio activa.");
            ValidacionesBLL.ValidarIdPositivo(idServicio, "Seleccione un servicio válido.");

            if (cantidad <= 0)
                throw new ArgumentException("La cantidad del servicio debe ser mayor a cero.");

            if (precioUnitario.HasValue && precioUnitario.Value < 0)
                throw new ArgumentException("El precio unitario del servicio no puede ser negativo.");

            string descripcionLimpia = ValidacionesBLL.NormalizarTextoOpcional(descripcionTrabajo, 600, "Descripción del trabajo");

            _dal.AgregarServicioOrden(
                idOrdenServicio,
                idServicio,
                descripcionLimpia,
                cantidad,
                precioUnitario,
                obligatoria,
                sesion.IdUsuario);
        }

        public void ActualizarEstadoServicioOrden(int idDetalleOrdenServicio, string nuevoEstadoActividad)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolTecnico);

            ValidacionesBLL.ValidarIdPositivo(idDetalleOrdenServicio, "Seleccione un servicio de la orden válido.");

            string estadoLimpio = ValidacionesBLL.ValidarTextoObligatorio(nuevoEstadoActividad, 20, "Estado de actividad");
            if (!_estadosActividadValidos.Contains(estadoLimpio))
                throw new ArgumentException("El estado de actividad debe ser Pendiente, EnProceso, Completada o Cancelada.");

            string estadoCanonico = NormalizarEstadoActividad(estadoLimpio);

            _dal.ActualizarEstadoServicioOrden(idDetalleOrdenServicio, estadoCanonico, sesion.IdUsuario);
        }

        public void ConsumirRefaccionEnOrden(int idOrdenServicio, int idRefaccion, int cantidad)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolTecnico);

            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio activa.");
            ValidacionesBLL.ValidarIdPositivo(idRefaccion, "Seleccione una refacción válida.");

            if (cantidad <= 0)
                throw new ArgumentException("La cantidad debe ser mayor a cero.");

            _dal.ConsumirRefaccionEnOrden(idOrdenServicio, idRefaccion, cantidad, sesion.IdUsuario);
        }

        public void QuitarRefaccionOrden(int idOrdenRefaccion)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolTecnico);

            ValidacionesBLL.ValidarIdPositivo(idOrdenRefaccion, "Seleccione un consumo de refacción válido.");

            _dal.QuitarRefaccionOrden(idOrdenRefaccion, sesion.IdUsuario);
        }

        public int RegistrarPagoOrden(Pago pago)
        {
            if (pago == null)
                throw new ArgumentNullException(nameof(pago));
            if (!pago.IdOrdenServicio.HasValue)
                throw new ArgumentException("Debe especificar el identificador de la orden de servicio.", nameof(pago));

            return RegistrarPagoOrden(
                pago.IdOrdenServicio.Value,
                pago.IdMetodoPago,
                pago.Importe,
                pago.Referencia);
        }

        public int RegistrarPagoOrden(int idOrdenServicio, int idMetodoPago, decimal importe, string referencia = null)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio válida.");
            ValidacionesBLL.ValidarIdPositivo(idMetodoPago, "Seleccione un método de pago válido.");

            if (importe <= 0)
                throw new ArgumentException("El importe del pago debe ser mayor a cero.");

            string referenciaLimpia = ValidacionesBLL.NormalizarTextoOpcional(referencia, 120, "Referencia");

            return _dal.RegistrarPagoOrden(
                idOrdenServicio,
                idMetodoPago,
                sesion.IdUsuario,
                importe,
                referenciaLimpia);
        }

        public void FinalizarYEntregarOrden(int idOrdenServicio, int idMetodoPago)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio válida.");
            ValidacionesBLL.ValidarIdPositivo(idMetodoPago, "Seleccione un método de pago válido.");

            _dal.FinalizarYEntregarOrden(idOrdenServicio, sesion.IdUsuario, idMetodoPago);
        }

        public void CancelarOrdenServicio(int idOrdenServicio, string motivo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio activa.");
            string motivoLimpio = ValidacionesBLL.ValidarTextoObligatorio(motivo, 400, "Motivo de cancelación");

            _dal.CancelarOrdenServicio(idOrdenServicio, sesion.IdUsuario, motivoLimpio);
        }

        public void AjustarInventario(int idRefaccion, int cantidadAjuste, string motivo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            ValidacionesBLL.ValidarIdPositivo(idRefaccion, "Seleccione una refacción válida.");

            if (cantidadAjuste == 0)
                throw new ArgumentException("La cantidad de ajuste no puede ser cero.");

            string motivoLimpio = ValidacionesBLL.ValidarTextoObligatorio(motivo, 300, "Motivo del ajuste");

            _dal.AjustarInventario(idRefaccion, cantidadAjuste, sesion.IdUsuario, motivoLimpio);
        }

        public DataTable ObtenerMovimientosInventario()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _dal.ObtenerMovimientosInventario();
        }

        public DataTable ObtenerHistorialTickets()
        {
            if (AutorizacionBLL.EsRol(AutorizacionBLL.RolTecnico))
                return _dal.ObtenerHistorialTecnico();

            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            return _dal.ObtenerHistorialTickets();
        }

        public DataTable ObtenerHistorialTecnico()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _dal.ObtenerHistorialTecnico();
        }

        public string ObtenerClasificacionCliente(int idCliente)
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            return idCliente > 0 ? _dal.ObtenerClasificacionCliente(idCliente) : "ESTANDAR";
        }

        public DataTable ObtenerHistorialPorCliente(int idCliente)
        {
            ValidacionesBLL.ValidarIdPositivo(idCliente, "Seleccione un cliente válido.");

            if (AutorizacionBLL.EsRol(AutorizacionBLL.RolTecnico))
                return _dal.ObtenerHistorialTecnicoPorCliente(idCliente);

            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            return _dal.ObtenerHistorialPorCliente(idCliente);
        }

        public DataTable ObtenerHistorialTecnicoPorCliente(int idCliente)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            ValidacionesBLL.ValidarIdPositivo(idCliente, "Seleccione un cliente válido.");
            return _dal.ObtenerHistorialTecnicoPorCliente(idCliente);
        }

        private static string NormalizarEstadoActividad(string estado)
        {
            foreach (string valido in _estadosActividadValidos)
            {
                if (string.Equals(estado, valido, StringComparison.OrdinalIgnoreCase))
                    return valido;
            }
            return estado;
        }
    }
}
