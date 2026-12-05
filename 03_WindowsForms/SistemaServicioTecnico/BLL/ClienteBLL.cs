using System;
using System.Data;
using SistemaServicioTecnico.DAL;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public class ClienteBLL
    {
        private readonly ClienteDAL _clienteDAL = new ClienteDAL();

        public DataTable ObtenerTiposEquipo()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _clienteDAL.ObtenerTiposEquipo();
        }

        public DataTable ObtenerMarcas()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _clienteDAL.ObtenerMarcas();
        }

        public DataTable ObtenerClientes()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _clienteDAL.ObtenerClientes();
        }

        public DataTable ObtenerEquipos()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _clienteDAL.ObtenerEquipos();
        }

        public int GuardarCliente(Cliente cliente)
        {
            if (cliente == null)
                throw new ArgumentNullException(nameof(cliente));

            return GuardarCliente(
                cliente.IdCliente,
                cliente.Nombre,
                cliente.Apellidos,
                cliente.Telefono,
                cliente.Correo,
                cliente.Direccion,
                cliente.Activo);
        }

        public int GuardarCliente(int idCliente, string nombre, string apellidos, string telefono, string correo, string direccion, bool activo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            ValidacionesBLL.ValidarIdNoNegativo(idCliente, nameof(idCliente));
            string nombreLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombre, 120, "Nombre del cliente");
            string apellidosLimpios = ValidacionesBLL.NormalizarTextoOpcional(apellidos, 150, "Apellidos");
            string telefonoLimpio = ValidacionesBLL.NormalizarTextoOpcional(telefono, 25, "Teléfono");
            string correoLimpio = ValidacionesBLL.ValidarCorreoOpcional(correo);
            string direccionLimpia = ValidacionesBLL.NormalizarTextoOpcional(direccion, 300, "Dirección");

            if (idCliente > 0 && !activo && _clienteDAL.ClienteTieneDependenciasActivas(idCliente))
                throw new InvalidOperationException("No se puede desactivar el cliente porque tiene órdenes de servicio activas.");

            return _clienteDAL.GuardarCliente(
                idCliente,
                nombreLimpio,
                apellidosLimpios,
                telefonoLimpio,
                correoLimpio,
                direccionLimpia,
                activo,
                sesion.IdUsuario);
        }

        public int GuardarEquipo(Equipo equipo)
        {
            if (equipo == null)
                throw new ArgumentNullException(nameof(equipo));

            return GuardarEquipo(
                equipo.IdEquipo,
                equipo.IdCliente,
                equipo.IdTipoEquipo,
                equipo.IdMarca,
                equipo.Modelo,
                equipo.NumeroSerie,
                equipo.Caracteristicas,
                equipo.Activo);
        }

        public int GuardarEquipo(int idEquipo, int idCliente, int idTipoEquipo, int idMarca, string modelo, string numeroSerie, string caracteristicas, bool activo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            ValidacionesBLL.ValidarIdNoNegativo(idEquipo, nameof(idEquipo));
            ValidacionesBLL.ValidarIdPositivo(idCliente, "Debe seleccionar un cliente válido.");
            ValidacionesBLL.ValidarIdPositivo(idTipoEquipo, "Debe seleccionar un tipo de equipo válido.");
            ValidacionesBLL.ValidarIdPositivo(idMarca, "Debe seleccionar una marca válida.");

            string modeloLimpio = ValidacionesBLL.ValidarTextoObligatorio(modelo, 130, "Modelo del equipo");
            string serieLimpia = ValidacionesBLL.NormalizarTextoOpcional(numeroSerie, 120, "Número de serie");
            string caracteristicasLimpias = ValidacionesBLL.NormalizarTextoOpcional(caracteristicas, 500, "Características");

            if (idEquipo > 0)
            {
                if (!activo && _clienteDAL.EquipoTieneOrdenesActivas(idEquipo))
                    throw new InvalidOperationException("No se puede desactivar el equipo porque tiene órdenes de servicio activas.");

                if (_clienteDAL.EquipoTieneOrdenes(idEquipo))
                {
                    DataTable dtEquipos = _clienteDAL.ObtenerEquipos();
                    DataRow[] filas = dtEquipos.Select($"IdEquipo = {idEquipo}");
                    if (filas.Length > 0 && Convert.ToInt32(filas[0]["IdCliente"]) != idCliente)
                        throw new InvalidOperationException("No se puede cambiar el propietario de un equipo que ya tiene órdenes de servicio registradas.");
                }
            }

            return _clienteDAL.GuardarEquipo(
                idEquipo,
                idCliente,
                idTipoEquipo,
                idMarca,
                modeloLimpio,
                serieLimpia,
                caracteristicasLimpias,
                activo,
                sesion.IdUsuario);
        }
    }
}
