using System;
using System.Data;
using System.Data.SqlClient;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.DAL
{
    public class ServicioDAL
    {
        public DataTable ObtenerCategorias()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdCategoriaServicio, Nombre FROM dbo.CategoriaServicio WHERE Activo = 1 ORDER BY IdCategoriaServicio;");
        }

        public DataTable ObtenerServicios()
        {
            const string sql = @"
                SELECT 
                    s.IdServicio, 
                    cs.Nombre AS Categoria, 
                    s.IdCategoriaServicio, 
                    s.Nombre, 
                    ISNULL(s.Descripcion, N'') AS Descripcion, 
                    s.PrecioBase, 
                    s.Activo 
                FROM dbo.Servicio s 
                INNER JOIN dbo.CategoriaServicio cs ON s.IdCategoriaServicio = cs.IdCategoriaServicio 
                ORDER BY s.IdServicio;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public int GuardarServicio(Servicio servicio, int idUsuario)
        {
            if (servicio == null)
                throw new ArgumentNullException(nameof(servicio));

            return GuardarServicio(
                servicio.IdServicio,
                servicio.IdCategoriaServicio,
                servicio.Nombre,
                servicio.Descripcion,
                servicio.PrecioBase,
                servicio.Activo,
                idUsuario);
        }

        public int GuardarServicio(
            int idServicio,
            int idCategoriaServicio,
            string nombre,
            string descripcion,
            decimal precioBase,
            bool activo,
            int idUsuario)
        {
            if (idServicio < 0)
                throw new ArgumentException("El IdServicio no puede ser negativo.", nameof(idServicio));

            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_ServicioGuardar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdServicio", SqlDbType.Int, idServicio);
                ConexionBD.AgregarParametro(cmd, "@IdCategoriaServicio", SqlDbType.Int, idCategoriaServicio);
                ConexionBD.AgregarParametro(cmd, "@Nombre", SqlDbType.NVarChar, nombre?.Trim(), 160);
                ConexionBD.AgregarParametro(cmd, "@Descripcion", SqlDbType.NVarChar, ConexionBD.ValorONull(descripcion), 400);
                ConexionBD.AgregarParametro(cmd, "@PrecioBase", SqlDbType.Decimal, precioBase, precision: 12, scale: 2);
                ConexionBD.AgregarParametro(cmd, "@Activo", SqlDbType.Bit, activo);

                return ConexionBD.ObtenerEnteroEscalar(cmd, "usp_ServicioGuardar");
            }
        }

        public bool ServicioTieneOrdenesActivas(int idServicio)
        {
            const string sql = @"
                SELECT CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.DetalleOrdenServicio dos
                    INNER JOIN dbo.OrdenServicio o ON dos.IdOrdenServicio = o.IdOrdenServicio
                    INNER JOIN dbo.EstadoOrden eo ON o.IdEstadoOrden = eo.IdEstadoOrden
                    WHERE dos.IdServicio = @IdServicio
                      AND eo.EsFinal = 0
                      AND dos.EstadoActividad IN (N'Pendiente', N'EnProceso')
                ) THEN 1 ELSE 0 END;";

            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@IdServicio", SqlDbType.Int, idServicio);
                con.Open();
                return ConexionBD.ObtenerEnteroEscalar(cmd, "ServicioTieneOrdenesActivas") == 1;
            }
        }
    }
}
