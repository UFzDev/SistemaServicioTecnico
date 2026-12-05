using System;
using System.Data;
using SistemaServicioTecnico.DAL;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public class CompraBLL
    {
        private readonly CompraDAL _compraDAL = new CompraDAL();

        public DataTable ObtenerProveedores()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolAuditor);

            return _compraDAL.ObtenerProveedores();
        }

        public DataTable ObtenerTodosProveedores()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolAuditor);

            return _compraDAL.ObtenerTodosProveedores();
        }

        public int GuardarProveedor(Proveedor proveedor)
        {
            if (proveedor == null)
                throw new ArgumentNullException(nameof(proveedor));

            return GuardarProveedor(
                proveedor.IdProveedor,
                proveedor.Nombre,
                proveedor.RFC,
                proveedor.Contacto,
                proveedor.Telefono,
                proveedor.Correo,
                proveedor.Direccion,
                proveedor.Activo);
        }

        public int GuardarProveedor(
            int idProveedor,
            string nombre,
            string rfc,
            string contacto,
            string telefono,
            string correo,
            string direccion,
            bool activo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            ValidacionesBLL.ValidarIdNoNegativo(idProveedor, nameof(idProveedor));

            string nombreLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombre, 180, "Nombre del proveedor");
            string rfcLimpio = ValidacionesBLL.ValidarRfcOpcional(rfc);
            string contactoLimpio = ValidacionesBLL.NormalizarTextoOpcional(contacto, 120, "Contacto");
            string telefonoLimpio = ValidacionesBLL.NormalizarTextoOpcional(telefono, 25, "Teléfono");
            string correoLimpio = ValidacionesBLL.ValidarCorreoOpcional(correo);
            string direccionLimpia = ValidacionesBLL.NormalizarTextoOpcional(direccion, 300, "Dirección");

            return _compraDAL.GuardarProveedor(
                idProveedor,
                nombreLimpio,
                rfcLimpio,
                contactoLimpio,
                telefonoLimpio,
                correoLimpio,
                direccionLimpia,
                activo,
                sesion.IdUsuario);
        }

        public DataTable ObtenerCompras()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolAuditor);

            return _compraDAL.ObtenerCompras();
        }

        public string ObtenerSiguienteFolio()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            return _compraDAL.ObtenerSiguienteFolio();
        }

        public ResultadoOperacionFolio RegistrarCompraConFolio(
            int idProveedor,
            int idRefaccion,
            int cantidad,
            decimal costoUnitario,
            string observaciones = null)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            ValidacionesBLL.ValidarIdPositivo(idProveedor, "Seleccione un proveedor válido.");
            ValidacionesBLL.ValidarIdPositivo(idRefaccion, "Seleccione una refacción válida.");

            if (cantidad <= 0)
                throw new ArgumentException("La cantidad comprada debe ser mayor a cero.");

            if (costoUnitario <= 0)
                throw new ArgumentException("El costo unitario debe ser mayor a cero.");

            string observacionesLimpias = ValidacionesBLL.NormalizarTextoOpcional(observaciones, 500, "Observaciones");

            return _compraDAL.RegistrarCompraConFolio(
                idProveedor,
                sesion.IdUsuario,
                idRefaccion,
                cantidad,
                costoUnitario,
                observacionesLimpias);
        }

        public int RegistrarCompra(
            int idProveedor,
            int idRefaccion,
            int cantidad,
            decimal costoUnitario,
            out string folioGenerado,
            string observaciones = null)
        {
            ResultadoOperacionFolio resultado = RegistrarCompraConFolio(
                idProveedor,
                idRefaccion,
                cantidad,
                costoUnitario,
                observaciones);

            folioGenerado = resultado.FolioGenerado;
            return resultado.IdGenerado;
        }
    }
}
