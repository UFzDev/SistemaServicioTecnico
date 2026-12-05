using System;
using System.Data;
using System.Data.SqlClient;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.DAL
{
    public class OrdenServicioDAL
    {
        public DataTable ObtenerClientesCombo()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdCliente, LTRIM(RTRIM(Nombre + N' ' + ISNULL(Apellidos, N''))) AS NombreCompleto FROM dbo.Cliente WHERE Activo = 1 ORDER BY Nombre;");
        }

        public DataTable ObtenerEquiposPorClienteCombo(int idCliente)
        {
            const string sql = @"
                SELECT 
                    eq.IdEquipo, 
                    (m.Nombre + N' ' + eq.Modelo + CASE WHEN eq.NumeroSerie IS NOT NULL AND eq.NumeroSerie <> N'' THEN N' (S/N: ' + eq.NumeroSerie + N')' ELSE N'' END) AS DescripcionEquipo 
                FROM dbo.Equipo eq 
                INNER JOIN dbo.Marca m ON eq.IdMarca = m.IdMarca 
                WHERE eq.IdCliente = @IdCliente AND eq.Activo = 1 
                ORDER BY eq.IdEquipo;";

            return ConexionBD.EjecutarConsultaTabla(
                sql,
                cmd => ConexionBD.AgregarParametro(cmd, "@IdCliente", SqlDbType.Int, idCliente));
        }

        public DataTable ObtenerEstadosOrden(bool soloNoFinales = false)
        {
            const string sql = @"
                SELECT IdEstadoOrden, Nombre, EsFinal
                FROM dbo.EstadoOrden
                WHERE Activo = 1
                  AND (@SoloNoFinales = 0 OR EsFinal = 0)
                ORDER BY IdEstadoOrden;";

            return ConexionBD.EjecutarConsultaTabla(
                sql,
                cmd => ConexionBD.AgregarParametro(cmd, "@SoloNoFinales", SqlDbType.Bit, soloNoFinales));
        }

        public DataTable ObtenerServiciosRapidos()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdServicio, Nombre, PrecioBase FROM dbo.Servicio WHERE Activo = 1 ORDER BY Nombre;");
        }

        public DataTable ObtenerTecnicosActivos()
        {
            const string sql = @"
                SELECT 
                    IdEmpleado,
                    LTRIM(RTRIM(Nombre + N' ' + Apellidos)) AS Tecnico
                FROM dbo.Empleado
                WHERE Activo = 1 AND Puesto = N'Tecnico'
                ORDER BY Nombre, Apellidos;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public DataTable ObtenerOrdenes()
        {
            const string sql = @"
                SELECT 
                    o.IdOrdenServicio,
                    o.Folio,
                    o.FechaRecepcion,
                    LTRIM(RTRIM(c.Nombre + N' ' + ISNULL(c.Apellidos, N''))) AS Cliente,
                    o.IdCliente,
                    c.Activo AS ClienteActivo,
                    (m.Nombre + N' ' + eq.Modelo + CASE WHEN eq.NumeroSerie IS NOT NULL AND eq.NumeroSerie <> N'' THEN N' (S/N: ' + eq.NumeroSerie + N')' ELSE N'' END) AS Equipo,
                    o.IdEquipo,
                    eq.Activo AS EquipoActivo,
                    o.FallaReportada,
                    ISNULL(o.DiagnosticoGeneral, N'') AS Diagnostico,
                    ISNULL(o.Observaciones, N'') AS Observaciones,
                    eo.Nombre AS Estado,
                    o.IdEstadoOrden,
                    eo.EsFinal,
                    ISNULL(o.Presupuesto, 0) AS Presupuesto,
                    o.FechaPrometida,
                    o.FechaEntrega,
                    tec.IdEmpleado AS IdTecnicoResponsable,
                    ISNULL(tec.Tecnico, N'Sin asignar') AS Tecnico
                FROM dbo.OrdenServicio o
                INNER JOIN dbo.Cliente c ON o.IdCliente = c.IdCliente
                INNER JOIN dbo.Equipo eq ON o.IdEquipo = eq.IdEquipo
                INNER JOIN dbo.Marca m ON eq.IdMarca = m.IdMarca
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
                ORDER BY o.IdOrdenServicio DESC;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public string ObtenerSiguienteFolio()
        {
            const string sql = "SELECT ISNULL(MAX(IdOrdenServicio), 0) + 1 FROM dbo.OrdenServicio;";
            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                con.Open();
                int siguiente = ConexionBD.ObtenerEnteroEscalar(cmd, "OrdenServicio.ObtenerSiguienteFolio");
                return siguiente < 10000
                    ? string.Format("ORD-{0}-{1:D4}", DateTime.Now.Year, siguiente)
                    : string.Format("ORD-{0}-{1}", DateTime.Now.Year, siguiente);
            }
        }

        public ResultadoOperacionFolio RegistrarOrden(OrdenServicio orden, int? idTecnicoResponsable, int? idServicio, int idUsuario)
        {
            if (orden == null)
                throw new ArgumentNullException(nameof(orden));

            string folioGenerado;
            int idOrden = RegistrarOrden(
                orden.IdCliente,
                orden.IdEquipo,
                idUsuario,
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
            int idUsuario,
            int? idTecnicoResponsable,
            string falla,
            string observaciones,
            string diagnostico,
            decimal presupuesto,
            DateTime? fechaPrometida,
            int? idServicio,
            out string folioGenerado)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_Tx_RegistrarOrdenCompleta", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdCliente", SqlDbType.Int, idCliente);
                ConexionBD.AgregarParametro(cmd, "@IdEquipo", SqlDbType.Int, idEquipo);
                ConexionBD.AgregarParametro(cmd, "@IdUsuarioRecepcion", SqlDbType.Int, idUsuario);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@IdTecnicoResponsable",
                    SqlDbType.Int,
                    idTecnicoResponsable.HasValue && idTecnicoResponsable.Value > 0 ? (object)idTecnicoResponsable.Value : DBNull.Value);
                ConexionBD.AgregarParametro(cmd, "@FallaReportada", SqlDbType.NVarChar, falla?.Trim(), 1000);
                ConexionBD.AgregarParametro(cmd, "@Observaciones", SqlDbType.NVarChar, ConexionBD.ValorONull(observaciones), 1000);
                ConexionBD.AgregarParametro(cmd, "@DiagnosticoGeneral", SqlDbType.NVarChar, ConexionBD.ValorONull(diagnostico), 1000);
                ConexionBD.AgregarParametro(cmd, "@Presupuesto", SqlDbType.Decimal, presupuesto, precision: 12, scale: 2);
                ConexionBD.AgregarParametro(cmd, "@FechaPrometida", SqlDbType.DateTime2, fechaPrometida.HasValue ? (object)fechaPrometida.Value : DBNull.Value);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@IdServicio",
                    SqlDbType.Int,
                    idServicio.HasValue && idServicio.Value > 0 ? (object)idServicio.Value : DBNull.Value);

                SqlParameter outId = ConexionBD.AgregarParametro(cmd, "@NuevoIdOrdenServicio", SqlDbType.Int, DBNull.Value, direccion: ParameterDirection.Output);
                SqlParameter outFolio = ConexionBD.AgregarParametro(cmd, "@FolioGenerado", SqlDbType.NVarChar, DBNull.Value, size: 40, direccion: ParameterDirection.Output);

                cmd.ExecuteNonQuery();

                folioGenerado = ConexionBD.ObtenerCadenaOutput(outFolio, "usp_Tx_RegistrarOrdenCompleta.@FolioGenerado");
                return ConexionBD.ObtenerEnteroOutput(outId, "usp_Tx_RegistrarOrdenCompleta.@NuevoIdOrdenServicio");
            }
        }

        public ResultadoRecepcionRapida RegistrarRecepcionRapida(
            Cliente cliente,
            Equipo equipo,
            OrdenServicio orden,
            int? idTecnicoResponsable,
            int? idServicio,
            int idUsuario)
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
                idUsuario,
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
            int idUsuarioRecepcion,
            int? idTecnicoResponsable,
            int? idServicio,
            string fallaReportada,
            string observaciones,
            decimal presupuesto,
            DateTime? fechaPrometida)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuarioRecepcion))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_Tx_RecepcionRapidaCompleta", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@NombreCliente", SqlDbType.NVarChar, nombreCliente?.Trim(), 120);
                ConexionBD.AgregarParametro(cmd, "@ApellidosCliente", SqlDbType.NVarChar, ConexionBD.ValorONull(apellidosCliente), 150);
                ConexionBD.AgregarParametro(cmd, "@TelefonoCliente", SqlDbType.NVarChar, ConexionBD.ValorONull(telefonoCliente), 25);
                ConexionBD.AgregarParametro(cmd, "@CorreoCliente", SqlDbType.NVarChar, ConexionBD.ValorONull(correoCliente), 254);
                ConexionBD.AgregarParametro(cmd, "@DireccionCliente", SqlDbType.NVarChar, ConexionBD.ValorONull(direccionCliente), 300);

                ConexionBD.AgregarParametro(cmd, "@IdTipoEquipo", SqlDbType.Int, idTipoEquipo);
                ConexionBD.AgregarParametro(cmd, "@IdMarca", SqlDbType.Int, idMarca);
                ConexionBD.AgregarParametro(cmd, "@Modelo", SqlDbType.NVarChar, modelo?.Trim(), 130);
                ConexionBD.AgregarParametro(cmd, "@NumeroSerie", SqlDbType.NVarChar, ConexionBD.ValorONull(numeroSerie), 120);
                ConexionBD.AgregarParametro(cmd, "@Caracteristicas", SqlDbType.NVarChar, ConexionBD.ValorONull(caracteristicas), 500);

                ConexionBD.AgregarParametro(cmd, "@IdUsuarioRecepcion", SqlDbType.Int, idUsuarioRecepcion);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@IdTecnicoResponsable",
                    SqlDbType.Int,
                    idTecnicoResponsable.HasValue && idTecnicoResponsable.Value > 0 ? (object)idTecnicoResponsable.Value : DBNull.Value);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@IdServicio",
                    SqlDbType.Int,
                    idServicio.HasValue && idServicio.Value > 0 ? (object)idServicio.Value : DBNull.Value);

                ConexionBD.AgregarParametro(cmd, "@FallaReportada", SqlDbType.NVarChar, fallaReportada?.Trim(), 1000);
                ConexionBD.AgregarParametro(cmd, "@Observaciones", SqlDbType.NVarChar, ConexionBD.ValorONull(observaciones), 1000);
                ConexionBD.AgregarParametro(cmd, "@Presupuesto", SqlDbType.Decimal, presupuesto, precision: 12, scale: 2);
                ConexionBD.AgregarParametro(cmd, "@FechaPrometida", SqlDbType.DateTime2, fechaPrometida.HasValue ? (object)fechaPrometida.Value : DBNull.Value);

                SqlParameter outCliente = ConexionBD.AgregarParametro(cmd, "@NuevoIdCliente", SqlDbType.Int, DBNull.Value, direccion: ParameterDirection.Output);
                SqlParameter outEquipo = ConexionBD.AgregarParametro(cmd, "@NuevoIdEquipo", SqlDbType.Int, DBNull.Value, direccion: ParameterDirection.Output);
                SqlParameter outOrden = ConexionBD.AgregarParametro(cmd, "@NuevoIdOrdenServicio", SqlDbType.Int, DBNull.Value, direccion: ParameterDirection.Output);
                SqlParameter outFolio = ConexionBD.AgregarParametro(cmd, "@FolioGenerado", SqlDbType.NVarChar, DBNull.Value, size: 40, direccion: ParameterDirection.Output);

                cmd.ExecuteNonQuery();

                return new ResultadoRecepcionRapida
                {
                    IdCliente = ConexionBD.ObtenerEnteroOutput(outCliente, "usp_Tx_RecepcionRapidaCompleta.@NuevoIdCliente"),
                    IdEquipo = ConexionBD.ObtenerEnteroOutput(outEquipo, "usp_Tx_RecepcionRapidaCompleta.@NuevoIdEquipo"),
                    IdOrdenServicio = ConexionBD.ObtenerEnteroOutput(outOrden, "usp_Tx_RecepcionRapidaCompleta.@NuevoIdOrdenServicio"),
                    FolioGenerado = ConexionBD.ObtenerCadenaOutput(outFolio, "usp_Tx_RecepcionRapidaCompleta.@FolioGenerado")
                };
            }
        }

        public void ActualizarOrden(OrdenServicio orden, int idUsuario, string motivo = null)
        {
            if (orden == null)
                throw new ArgumentNullException(nameof(orden));

            ActualizarOrden(
                orden.IdOrdenServicio,
                orden.IdEstadoOrden,
                idUsuario,
                orden.FallaReportada,
                orden.DiagnosticoGeneral,
                orden.Presupuesto,
                orden.FechaPrometida,
                motivo);
        }

        public void ActualizarOrden(
            int idOrdenServicio,
            int idNuevoEstado,
            int idUsuario,
            string falla,
            string diagnostico,
            decimal? presupuesto,
            DateTime? fechaPrometida,
            string motivo = null)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_OrdenServicioActualizar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdOrdenServicio", SqlDbType.Int, idOrdenServicio);
                ConexionBD.AgregarParametro(cmd, "@IdNuevoEstado", SqlDbType.Int, idNuevoEstado);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);
                ConexionBD.AgregarParametro(cmd, "@FallaReportada", SqlDbType.NVarChar, falla?.Trim(), 1000);
                ConexionBD.AgregarParametro(cmd, "@DiagnosticoGeneral", SqlDbType.NVarChar, ConexionBD.ValorONull(diagnostico), 1000);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@Presupuesto",
                    SqlDbType.Decimal,
                    presupuesto.HasValue ? (object)presupuesto.Value : DBNull.Value,
                    precision: 12,
                    scale: 2);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@FechaPrometida",
                    SqlDbType.DateTime2,
                    fechaPrometida.HasValue ? (object)fechaPrometida.Value : DBNull.Value);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@Motivo",
                    SqlDbType.NVarChar,
                    string.IsNullOrWhiteSpace(motivo) ? "Actualización desde módulo de órdenes" : motivo.Trim(),
                    400);

                cmd.ExecuteNonQuery();
            }
        }

        public void AsignarTecnico(OrdenTecnico asignacion, int idUsuario)
        {
            if (asignacion == null)
                throw new ArgumentNullException(nameof(asignacion));

            AsignarTecnico(
                asignacion.IdOrdenServicio,
                asignacion.IdEmpleado,
                asignacion.EsResponsable,
                idUsuario);
        }

        public void AsignarTecnico(int idOrdenServicio, int idEmpleadoTecnico, bool esResponsable, int idUsuario)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_OrdenTecnicoAsignar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdOrdenServicio", SqlDbType.Int, idOrdenServicio);
                ConexionBD.AgregarParametro(cmd, "@IdEmpleadoTecnico", SqlDbType.Int, idEmpleadoTecnico);
                ConexionBD.AgregarParametro(cmd, "@EsResponsable", SqlDbType.Bit, esResponsable);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);

                cmd.ExecuteNonQuery();
            }
        }
    }
}
