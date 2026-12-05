using System;
using System.Data;
using SistemaServicioTecnico.DAL;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public class VentaBLL
    {
        private readonly VentaDAL _ventaDAL = new VentaDAL();
        private readonly RefaccionDAL _refaccionDAL = new RefaccionDAL();

        public DataTable ObtenerMetodosPago()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _ventaDAL.ObtenerMetodosPago();
        }

        public DataTable ObtenerVentas()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            return _ventaDAL.ObtenerVentas();
        }

        public string ObtenerSiguienteFolio()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            return _ventaDAL.ObtenerSiguienteFolio();
        }

        public ResultadoOperacionFolio RegistrarVentaConFolio(
            int idCliente,
            int idRefaccion,
            int cantidad,
            int idMetodoPago,
            string observaciones = null)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            ValidacionesBLL.ValidarIdPositivo(idCliente, "Debe seleccionar un cliente válido.");
            ValidacionesBLL.ValidarIdPositivo(idRefaccion, "Debe seleccionar una refacción válida.");

            if (cantidad <= 0)
                throw new ArgumentException("La cantidad vendida debe ser mayor a cero.");

            ValidacionesBLL.ValidarIdPositivo(idMetodoPago, "Seleccione un método de pago válido.");

            string observacionesLimpias = ValidacionesBLL.NormalizarTextoOpcional(observaciones, 500, "Observaciones");

            decimal precioVenta = _refaccionDAL.ObtenerPrecioVenta(idRefaccion);
            if (precioVenta <= 0m)
                throw new InvalidOperationException("La refacción seleccionada no tiene un precio de venta configurado mayor a cero.");

            return _ventaDAL.RegistrarVentaConFolio(
                idCliente,
                sesion.IdUsuario,
                idRefaccion,
                cantidad,
                idMetodoPago,
                observacionesLimpias);
        }

        public int RegistrarVenta(
            int idCliente,
            int idRefaccion,
            int cantidad,
            int idMetodoPago,
            string observaciones,
            out string folioGenerado)
        {
            ResultadoOperacionFolio resultado = RegistrarVentaConFolio(
                idCliente,
                idRefaccion,
                cantidad,
                idMetodoPago,
                observaciones);

            folioGenerado = resultado.FolioGenerado;
            return resultado.IdGenerado;
        }
    }
}
