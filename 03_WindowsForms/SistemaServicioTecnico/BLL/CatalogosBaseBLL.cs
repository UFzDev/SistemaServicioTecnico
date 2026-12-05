using System;
using System.Data;
using SistemaServicioTecnico.DAL;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public class CatalogosBaseBLL
    {
        private readonly CatalogosBaseDAL _dal = new CatalogosBaseDAL();

        public DataTable ObtenerTiposEquipo()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _dal.ObtenerTiposEquipo();
        }

        public int GuardarTipoEquipo(TipoEquipo tipoEquipo)
        {
            if (tipoEquipo == null)
                throw new ArgumentNullException(nameof(tipoEquipo));

            return GuardarTipoEquipo(
                tipoEquipo.IdTipoEquipo,
                tipoEquipo.Nombre,
                tipoEquipo.Descripcion,
                tipoEquipo.Activo);
        }

        public int GuardarTipoEquipo(int id, string nombre, string descripcion, bool activo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            ValidacionesBLL.ValidarIdNoNegativo(id, nameof(id));
            string nombreLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombre, 80, "Nombre del tipo de equipo");
            string descripcionLimpia = ValidacionesBLL.NormalizarTextoOpcional(descripcion, 250, "Descripción");

            if (id > 0 && !activo && _dal.TipoEquipoTieneEquiposActivos(id))
                throw new InvalidOperationException("No se puede desactivar el tipo de equipo porque tiene equipos activos asociados.");

            return _dal.GuardarTipoEquipo(id, nombreLimpio, descripcionLimpia, activo, sesion.IdUsuario);
        }

        public DataTable ObtenerMarcas()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _dal.ObtenerMarcas();
        }

        public int GuardarMarca(Marca marca)
        {
            if (marca == null)
                throw new ArgumentNullException(nameof(marca));

            return GuardarMarca(marca.IdMarca, marca.Nombre, marca.Activo);
        }

        public int GuardarMarca(int id, string nombre, bool activo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            ValidacionesBLL.ValidarIdNoNegativo(id, nameof(id));
            string nombreLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombre, 100, "Nombre de la marca");

            if (id > 0 && !activo && _dal.MarcaTieneEquiposActivos(id))
                throw new InvalidOperationException("No se puede desactivar la marca porque tiene equipos activos asociados.");

            return _dal.GuardarMarca(id, nombreLimpio, activo, sesion.IdUsuario);
        }

        public DataTable ObtenerCategoriasServicio()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _dal.ObtenerCategoriasServicio();
        }

        public int GuardarCategoriaServicio(CategoriaServicio categoria)
        {
            if (categoria == null)
                throw new ArgumentNullException(nameof(categoria));

            return GuardarCategoriaServicio(categoria.IdCategoriaServicio, categoria.Nombre, categoria.Activo);
        }

        public int GuardarCategoriaServicio(int id, string nombre, bool activo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor);

            ValidacionesBLL.ValidarIdNoNegativo(id, nameof(id));
            string nombreLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombre, 100, "Nombre de la categoría");

            if (id > 0 && !activo && _dal.CategoriaServicioTieneServiciosActivos(id))
                throw new InvalidOperationException("No se puede desactivar la categoría porque tiene servicios activos asociados.");

            return _dal.GuardarCategoriaServicio(id, nombreLimpio, activo, sesion.IdUsuario);
        }
    }
}
