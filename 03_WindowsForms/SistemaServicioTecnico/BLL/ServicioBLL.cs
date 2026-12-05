using System;
using System.Data;
using SistemaServicioTecnico.DAL;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public class ServicioBLL
    {
        private readonly ServicioDAL _servicioDAL = new ServicioDAL();

        public DataTable ObtenerCategorias()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _servicioDAL.ObtenerCategorias();
        }

        public DataTable ObtenerServicios()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _servicioDAL.ObtenerServicios();
        }

        public int GuardarServicio(Servicio servicio)
        {
            if (servicio == null)
                throw new ArgumentNullException(nameof(servicio));

            return GuardarServicio(
                servicio.IdServicio,
                servicio.IdCategoriaServicio,
                servicio.Nombre,
                servicio.Descripcion,
                servicio.PrecioBase,
                servicio.Activo);
        }

        public int GuardarServicio(int idServicio, int idCategoriaServicio, string nombre, string descripcion, decimal precioBase, bool activo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            ValidacionesBLL.ValidarIdNoNegativo(idServicio, nameof(idServicio));
            ValidacionesBLL.ValidarIdPositivo(idCategoriaServicio, "Debe seleccionar una categoría válida.");

            string nombreLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombre, 160, "Nombre del servicio");
            string descripcionLimpia = ValidacionesBLL.NormalizarTextoOpcional(descripcion, 400, "Descripción");

            if (precioBase < 0)
                throw new ArgumentException("El precio base no puede ser negativo.");

            if (idServicio > 0 && !activo && _servicioDAL.ServicioTieneOrdenesActivas(idServicio))
                throw new InvalidOperationException("No se puede desactivar el servicio porque tiene órdenes activas pendientes o en proceso.");

            return _servicioDAL.GuardarServicio(
                idServicio,
                idCategoriaServicio,
                nombreLimpio,
                descripcionLimpia,
                precioBase,
                activo,
                sesion.IdUsuario);
        }
    }
}
