using System;
using System.Data;
using SistemaServicioTecnico.DAL;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public class OrdenServicioBLL
    {
        private readonly OrdenServicioDAL _ordenDAL = new OrdenServicioDAL();

        public DataTable ObtenerClientesCombo()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _ordenDAL.ObtenerClientesCombo();
        }

        public DataTable ObtenerEquiposPorClienteCombo(int idCliente)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            ValidacionesBLL.ValidarIdPositivo(idCliente, "Debe seleccionar un cliente válido.");
            return _ordenDAL.ObtenerEquiposPorClienteCombo(idCliente);
        }

        public DataTable ObtenerEstadosOrden(bool soloNoFinales = false)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _ordenDAL.ObtenerEstadosOrden(soloNoFinales);
        }

        public DataTable ObtenerServiciosRapidos()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _ordenDAL.ObtenerServiciosRapidos();
        }

        public DataTable ObtenerTecnicosActivos()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _ordenDAL.ObtenerTecnicosActivos();
        }

        public DataTable ObtenerOrdenes()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            return _ordenDAL.ObtenerOrdenes();
        }

        public string ObtenerSiguienteFolio()
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            return _ordenDAL.ObtenerSiguienteFolio();
        }

        public ResultadoOperacionFolio RegistrarOrden(
            OrdenServicio orden,
            int? idTecnicoResponsable = null,
            int? idServicio = null)
        {
            if (orden == null)
                throw new ArgumentNullException(nameof(orden));

            string folioGenerado;
            int idOrden = RegistrarOrden(
                orden.IdCliente,
                orden.IdEquipo,
                idTecnicoResponsable,
                orden.FallaReportada,
                orden.Observaciones,
                orden.DiagnosticoGeneral,
                orden.Presupuesto ?? 0m,
                orden.FechaPrometida,
                idServicio,
                out folioGenerado);

            return new ResultadoOperacionFolio
            {
                IdGenerado = idOrden,
                FolioGenerado = folioGenerado
            };
        }

        public int RegistrarOrden(
            int idCliente,
            int idEquipo,
            int? idTecnicoResponsable,
            string falla,
            string observaciones,
            string diagnostico,
            decimal presupuesto,
            DateTime? fechaPrometida,
            int? idServicio,
            out string folioGenerado)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            ValidacionesBLL.ValidarIdPositivo(idCliente, "Debe seleccionar un cliente válido.");
            ValidacionesBLL.ValidarIdPositivo(idEquipo, "Debe seleccionar un equipo del cliente.");

            string fallaLimpia = ValidacionesBLL.ValidarTextoObligatorio(falla, 1000, "Falla reportada");
            string observacionesLimpias = ValidacionesBLL.NormalizarTextoOpcional(observaciones, 1000, "Observaciones");
            string diagnosticoLimpio = ValidacionesBLL.NormalizarTextoOpcional(diagnostico, 1000, "Diagnóstico general");

            if (presupuesto < 0)
                throw new ArgumentException("El presupuesto no puede ser negativo.");

            if (idTecnicoResponsable.HasValue && idTecnicoResponsable.Value < 0)
                throw new ArgumentException("El técnico responsable seleccionado no es válido.");

            if (idServicio.HasValue && idServicio.Value < 0)
                throw new ArgumentException("El servicio seleccionado no es válido.");

            DateTime? fechaPrometidaValidada = ValidarFechaPrometida(fechaPrometida);

            int? tecnicoNormalizado = idTecnicoResponsable.HasValue && idTecnicoResponsable.Value > 0
                ? idTecnicoResponsable
                : null;
            int? servicioNormalizado = idServicio.HasValue && idServicio.Value > 0
                ? idServicio
                : null;

            return _ordenDAL.RegistrarOrden(
                idCliente,
                idEquipo,
                sesion.IdUsuario,
                tecnicoNormalizado,
                fallaLimpia,
                observacionesLimpias,
                diagnosticoLimpio,
                presupuesto,
                fechaPrometidaValidada,
                servicioNormalizado,
                out folioGenerado);
        }

        public ResultadoRecepcionRapida RegistrarRecepcionRapida(
            Cliente cliente,
            Equipo equipo,
            OrdenServicio orden,
            int? idTecnicoResponsable = null,
            int? idServicio = null)
        {
            if (cliente == null) throw new ArgumentNullException(nameof(cliente));
            if (equipo == null) throw new ArgumentNullException(nameof(equipo));
            if (orden == null) throw new ArgumentNullException(nameof(orden));

            return RegistrarRecepcionRapida(
                cliente.Nombre,
                cliente.Apellidos,
                cliente.Telefono,
                cliente.Correo,
                cliente.Direccion,
                equipo.IdTipoEquipo,
                equipo.IdMarca,
                equipo.Modelo,
                equipo.NumeroSerie,
                equipo.Caracteristicas,
                idTecnicoResponsable,
                idServicio,
                orden.FallaReportada,
                orden.Observaciones,
                orden.Presupuesto ?? 0m,
                orden.FechaPrometida);
        }

        public ResultadoRecepcionRapida RegistrarRecepcionRapida(
            string nombreCliente,
            string apellidosCliente,
            string telefonoCliente,
            string correoCliente,
            string direccionCliente,
            int idTipoEquipo,
            int idMarca,
            string modelo,
            string numeroSerie,
            string caracteristicas,
            int? idTecnicoResponsable,
            int? idServicio,
            string fallaReportada,
            string observaciones,
            decimal presupuesto,
            DateTime? fechaPrometida)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            string nombreLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombreCliente, 120, "Nombre del cliente");
            string apellidosLimpios = ValidacionesBLL.NormalizarTextoOpcional(apellidosCliente, 150, "Apellidos del cliente");
            string telefonoLimpio = ValidacionesBLL.NormalizarTextoOpcional(telefonoCliente, 25, "Teléfono");
            string correoLimpio = ValidacionesBLL.ValidarCorreoOpcional(correoCliente);
            string direccionLimpia = ValidacionesBLL.NormalizarTextoOpcional(direccionCliente, 300, "Dirección");

            ValidacionesBLL.ValidarIdPositivo(idTipoEquipo, "Debe seleccionar un tipo de equipo válido.");
            ValidacionesBLL.ValidarIdPositivo(idMarca, "Debe seleccionar una marca válida.");
            string modeloLimpio = ValidacionesBLL.ValidarTextoObligatorio(modelo, 130, "Modelo del equipo");
            string serieLimpia = ValidacionesBLL.NormalizarTextoOpcional(numeroSerie, 120, "Número de serie");
            string caracteristicasLimpias = ValidacionesBLL.NormalizarTextoOpcional(caracteristicas, 500, "Características");

            string fallaLimpia = ValidacionesBLL.ValidarTextoObligatorio(fallaReportada, 1000, "Falla reportada");
            string observacionesLimpias = ValidacionesBLL.NormalizarTextoOpcional(observaciones, 1000, "Observaciones");

            if (presupuesto < 0)
                throw new ArgumentException("El presupuesto no puede ser negativo.");

            if (idTecnicoResponsable.HasValue && idTecnicoResponsable.Value < 0)
                throw new ArgumentException("El técnico responsable seleccionado no es válido.");

            if (idServicio.HasValue && idServicio.Value < 0)
                throw new ArgumentException("El servicio seleccionado no es válido.");

            DateTime? fechaPrometidaValidada = ValidarFechaPrometida(fechaPrometida);

            int? tecnicoNormalizado = idTecnicoResponsable.HasValue && idTecnicoResponsable.Value > 0
                ? idTecnicoResponsable
                : null;
            int? servicioNormalizado = idServicio.HasValue && idServicio.Value > 0
                ? idServicio
                : null;

            return _ordenDAL.RegistrarRecepcionRapida(
                nombreLimpio,
                apellidosLimpios,
                telefonoLimpio,
                correoLimpio,
                direccionLimpia,
                idTipoEquipo,
                idMarca,
                modeloLimpio,
                serieLimpia,
                caracteristicasLimpias,
                sesion.IdUsuario,
                tecnicoNormalizado,
                servicioNormalizado,
                fallaLimpia,
                observacionesLimpias,
                presupuesto,
                fechaPrometidaValidada);
        }

        public void ActualizarOrden(OrdenServicio orden, string motivo = null)
        {
            if (orden == null)
                throw new ArgumentNullException(nameof(orden));

            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolTecnico);

            ValidacionesBLL.ValidarIdPositivo(orden.IdOrdenServicio, "Seleccione una orden de servicio válida.");
            ValidacionesBLL.ValidarIdPositivo(orden.IdEstadoOrden, "Seleccione un estado válido.");

            string fallaLimpia = ValidacionesBLL.ValidarTextoObligatorio(orden.FallaReportada, 1000, "Falla reportada");
            string diagnosticoLimpio = ValidacionesBLL.NormalizarTextoOpcional(orden.DiagnosticoGeneral, 1000, "Diagnóstico general");
            string motivoLimpio = ValidacionesBLL.NormalizarTextoOpcional(motivo, 400, "Motivo");

            if (orden.Presupuesto.HasValue && orden.Presupuesto.Value < 0)
                throw new ArgumentException("El presupuesto no puede ser negativo.");

            DataTable dtEstados = _ordenDAL.ObtenerEstadosOrden(soloNoFinales: false);
            DataRow[] filasEstado = dtEstados.Select($"IdEstadoOrden = {orden.IdEstadoOrden}");
            if (filasEstado.Length == 0)
                throw new ArgumentException("El estado seleccionado no existe o no está activo.");

            if (Convert.ToBoolean(filasEstado[0]["EsFinal"]) || orden.IdEstadoOrden == 8 || orden.IdEstadoOrden == 9)
                throw new InvalidOperationException("No se permite cambiar a un estado final (Entregada o Cancelada) desde la edición; utilice el módulo de cierre o cancelación.");

            DataTable dtOrdenes = _ordenDAL.ObtenerOrdenes();
            DataRow[] filasOrden = dtOrdenes.Select($"IdOrdenServicio = {orden.IdOrdenServicio}");
            if (filasOrden.Length == 0)
                throw new InvalidOperationException("No se encontró la orden de servicio seleccionada.");

            if (Convert.ToBoolean(filasOrden[0]["EsFinal"]))
                throw new InvalidOperationException("La orden ya se encuentra en un estado final (Entregada o Cancelada) y no puede modificarse.");

            decimal? presupuestoFinal = orden.Presupuesto;
            DateTime? fechaPrometidaFinal = orden.FechaPrometida;
            if (AutorizacionBLL.EsRol(AutorizacionBLL.RolTecnico))
            {
                decimal presupuestoActual = filasOrden[0]["Presupuesto"] != DBNull.Value
                    ? Convert.ToDecimal(filasOrden[0]["Presupuesto"])
                    : 0m;

                if (orden.Presupuesto.HasValue && Math.Round(orden.Presupuesto.Value, 2) != Math.Round(presupuestoActual, 2))
                    throw new UnauthorizedAccessException("El rol Técnico no tiene autorización para modificar el presupuesto de la orden.");

                presupuestoFinal = presupuestoActual;
                orden.Presupuesto = presupuestoActual;

                DateTime? fechaPrometidaActual = filasOrden[0]["FechaPrometida"] == DBNull.Value
                    ? (DateTime?)null
                    : Convert.ToDateTime(filasOrden[0]["FechaPrometida"]);

                if (orden.FechaPrometida == null)
                {
                    orden.FechaPrometida = fechaPrometidaActual;
                    fechaPrometidaFinal = fechaPrometidaActual;
                }
                else if (!fechaPrometidaActual.HasValue || orden.FechaPrometida.Value != fechaPrometidaActual.Value)
                {
                    throw new UnauthorizedAccessException("El rol Tecnico no tiene permiso para modificar la fecha prometida de la orden.");
                }
            }

            _ordenDAL.ActualizarOrden(
                orden.IdOrdenServicio,
                orden.IdEstadoOrden,
                sesion.IdUsuario,
                fallaLimpia,
                diagnosticoLimpio,
                presupuestoFinal,
                fechaPrometidaFinal,
                motivoLimpio);
        }

        public void ActualizarOrden(
            int idOrdenServicio,
            int idNuevoEstado,
            string falla,
            string diagnostico,
            decimal? presupuesto,
            DateTime? fechaPrometida,
            string motivo = null)
        {
            var orden = new OrdenServicio
            {
                IdOrdenServicio = idOrdenServicio,
                IdEstadoOrden = idNuevoEstado,
                FallaReportada = falla,
                DiagnosticoGeneral = diagnostico,
                Presupuesto = presupuesto,
                FechaPrometida = fechaPrometida
            };

            ActualizarOrden(orden, motivo);
        }

        public void AsignarTecnico(OrdenTecnico asignacion)
        {
            if (asignacion == null)
                throw new ArgumentNullException(nameof(asignacion));

            AsignarTecnico(asignacion.IdOrdenServicio, asignacion.IdEmpleado, asignacion.EsResponsable);
        }

        public void AsignarTecnico(int idOrdenServicio, int idEmpleadoTecnico, bool esResponsable = true)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            ValidacionesBLL.ValidarIdPositivo(idOrdenServicio, "Seleccione una orden de servicio válida.");
            ValidacionesBLL.ValidarIdPositivo(idEmpleadoTecnico, "Seleccione un técnico válido.");

            _ordenDAL.AsignarTecnico(idOrdenServicio, idEmpleadoTecnico, esResponsable, sesion.IdUsuario);
        }

        private static DateTime? ValidarFechaPrometida(DateTime? fechaPrometida)
        {
            if (!fechaPrometida.HasValue)
                return null;

            if (fechaPrometida.Value.Date < DateTime.Today)
                throw new ArgumentException("La fecha prometida no puede ser anterior a la fecha actual.");

            if (fechaPrometida.Value.Date == DateTime.Today && fechaPrometida.Value.TimeOfDay == TimeSpan.Zero)
                return fechaPrometida.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

            return fechaPrometida.Value;
        }
    }
}
