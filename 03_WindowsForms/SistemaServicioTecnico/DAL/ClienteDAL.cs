using System;
using System.Data;
using System.Data.SqlClient;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.DAL
{
    public class ClienteDAL
    {
        public DataTable ObtenerTiposEquipo()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdTipoEquipo, Nombre FROM dbo.TipoEquipo WHERE Activo = 1 ORDER BY IdTipoEquipo;");
        }

        public DataTable ObtenerMarcas()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdMarca, Nombre FROM dbo.Marca WHERE Activo = 1 ORDER BY IdMarca;");
        }

        public DataTable ObtenerClientes()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdCliente, Nombre, ISNULL(Apellidos, N'') AS Apellidos, ISNULL(Telefono, N'') AS Telefono, ISNULL(Correo, N'') AS Correo, ISNULL(Direccion, N'') AS Direccion, Activo FROM dbo.Cliente ORDER BY IdCliente;");
        }

        public DataTable ObtenerEquipos()
        {
            const string sql = @"
                SELECT 
                    eq.IdEquipo, 
                    eq.IdCliente,
                    eq.IdTipoEquipo,
                    eq.IdMarca,
                    te.Nombre AS Tipo, 
                    m.Nombre AS Marca, 
                    eq.Modelo, 
                    ISNULL(eq.NumeroSerie, N'') AS Serie, 
                    ISNULL(eq.Caracteristicas, N'') AS Caracteristicas,
                    eq.Activo
                FROM dbo.Equipo eq 
                INNER JOIN dbo.TipoEquipo te ON eq.IdTipoEquipo = te.IdTipoEquipo 
                INNER JOIN dbo.Marca m ON eq.IdMarca = m.IdMarca 
                WHERE eq.Activo = 1 
                ORDER BY eq.IdEquipo;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public int GuardarCliente(Cliente cliente, int idUsuario)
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
                cliente.Activo,
                idUsuario);
        }

        public int GuardarCliente(
            int idCliente,
            string nombre,
            string apellidos,
            string telefono,
            string correo,
            string direccion,
            bool activo,
            int idUsuario)
        {
            if (idCliente < 0)
                throw new ArgumentException("El IdCliente no puede ser negativo.", nameof(idCliente));

            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_ClienteGuardar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdCliente", SqlDbType.Int, idCliente);
                ConexionBD.AgregarParametro(cmd, "@Nombre", SqlDbType.NVarChar, nombre?.Trim(), 120);
                ConexionBD.AgregarParametro(cmd, "@Apellidos", SqlDbType.NVarChar, ConexionBD.ValorONull(apellidos), 150);
                ConexionBD.AgregarParametro(cmd, "@Telefono", SqlDbType.NVarChar, ConexionBD.ValorONull(telefono), 25);
                ConexionBD.AgregarParametro(cmd, "@Correo", SqlDbType.NVarChar, ConexionBD.ValorONull(correo), 254);
                ConexionBD.AgregarParametro(cmd, "@Direccion", SqlDbType.NVarChar, ConexionBD.ValorONull(direccion), 300);
                ConexionBD.AgregarParametro(cmd, "@Activo", SqlDbType.Bit, activo);

                return ConexionBD.ObtenerEnteroEscalar(cmd, "usp_ClienteGuardar");
            }
        }

        public int GuardarEquipo(Equipo equipo, int idUsuario)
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
                equipo.Activo,
                idUsuario);
        }

        public int GuardarEquipo(
            int idEquipo,
            int idCliente,
            int idTipoEquipo,
            int idMarca,
            string modelo,
            string numeroSerie,
            string caracteristicas,
            bool activo,
            int idUsuario)
        {
            if (idEquipo < 0)
                throw new ArgumentException("El IdEquipo no puede ser negativo.", nameof(idEquipo));

            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_EquipoGuardar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdEquipo", SqlDbType.Int, idEquipo);
                ConexionBD.AgregarParametro(cmd, "@IdCliente", SqlDbType.Int, idCliente);
                ConexionBD.AgregarParametro(cmd, "@IdTipoEquipo", SqlDbType.Int, idTipoEquipo);
                ConexionBD.AgregarParametro(cmd, "@IdMarca", SqlDbType.Int, idMarca);
                ConexionBD.AgregarParametro(cmd, "@Modelo", SqlDbType.NVarChar, modelo?.Trim(), 130);
                ConexionBD.AgregarParametro(cmd, "@NumeroSerie", SqlDbType.NVarChar, ConexionBD.ValorONull(numeroSerie), 120);
                ConexionBD.AgregarParametro(cmd, "@Caracteristicas", SqlDbType.NVarChar, ConexionBD.ValorONull(caracteristicas), 500);
                ConexionBD.AgregarParametro(cmd, "@Activo", SqlDbType.Bit, activo);

                return ConexionBD.ObtenerEnteroEscalar(cmd, "usp_EquipoGuardar");
            }
        }

        public bool ClienteTieneDependenciasActivas(int idCliente)
        {
            const string sql = @"
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.OrdenServicio o
                    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
                    WHERE o.IdCliente = @IdCliente AND eo.EsFinal = 0
                ) THEN 1 ELSE 0 END;";

            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@IdCliente", SqlDbType.Int, idCliente);
                con.Open();
                return ConexionBD.ObtenerEnteroEscalar(cmd, "ClienteTieneDependenciasActivas") == 1;
            }
        }

        public bool EquipoTieneOrdenes(int idEquipo)
        {
            const string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.OrdenServicio WHERE IdEquipo = @IdEquipo) THEN 1 ELSE 0 END;";
            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@IdEquipo", SqlDbType.Int, idEquipo);
                con.Open();
                return ConexionBD.ObtenerEnteroEscalar(cmd, "EquipoTieneOrdenes") == 1;
            }
        }

        public bool EquipoTieneOrdenesActivas(int idEquipo)
        {
            const string sql = @"
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.OrdenServicio o
                    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
                    WHERE o.IdEquipo = @IdEquipo AND eo.EsFinal = 0
                ) THEN 1 ELSE 0 END;";

            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@IdEquipo", SqlDbType.Int, idEquipo);
                con.Open();
                return ConexionBD.ObtenerEnteroEscalar(cmd, "EquipoTieneOrdenesActivas") == 1;
            }
        }
    }
}
