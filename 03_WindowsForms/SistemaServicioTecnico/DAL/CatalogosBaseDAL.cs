using System;
using System.Data;
using System.Data.SqlClient;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.DAL
{
    public class CatalogosBaseDAL
    {
        private int GuardarCatalogoBase(
            string tipoCatalogo,
            int id,
            string nombre,
            string descripcion,
            bool activo,
            int idUsuario)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_CatalogoBaseGuardar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@TipoCatalogo", SqlDbType.NVarChar, tipoCatalogo, 40);
                ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, id);
                ConexionBD.AgregarParametro(cmd, "@Nombre", SqlDbType.NVarChar, nombre?.Trim(), 100);
                ConexionBD.AgregarParametro(cmd, "@Descripcion", SqlDbType.NVarChar, ConexionBD.ValorONull(descripcion), 250);
                ConexionBD.AgregarParametro(cmd, "@Activo", SqlDbType.Bit, activo);

                return ConexionBD.ObtenerEnteroEscalar(cmd, "usp_CatalogoBaseGuardar");
            }
        }

        public DataTable ObtenerTiposEquipo()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdTipoEquipo, Nombre, ISNULL(Descripcion, N'') AS Descripcion, Activo FROM dbo.TipoEquipo ORDER BY IdTipoEquipo;");
        }

        public int GuardarTipoEquipo(TipoEquipo tipoEquipo, int idUsuario)
        {
            if (tipoEquipo == null)
                throw new ArgumentNullException(nameof(tipoEquipo));

            return GuardarTipoEquipo(
                tipoEquipo.IdTipoEquipo,
                tipoEquipo.Nombre,
                tipoEquipo.Descripcion,
                tipoEquipo.Activo,
                idUsuario);
        }

        public int GuardarTipoEquipo(int id, string nombre, string descripcion, bool activo, int idUsuario)
        {
            if (id < 0)
                throw new ArgumentException("El IdTipoEquipo no puede ser negativo.", nameof(id));

            return GuardarCatalogoBase("TipoEquipo", id, nombre, descripcion, activo, idUsuario);
        }

        public DataTable ObtenerMarcas()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdMarca, Nombre, Activo FROM dbo.Marca ORDER BY IdMarca;");
        }

        public int GuardarMarca(Marca marca, int idUsuario)
        {
            if (marca == null)
                throw new ArgumentNullException(nameof(marca));

            return GuardarMarca(marca.IdMarca, marca.Nombre, marca.Activo, idUsuario);
        }

        public int GuardarMarca(int id, string nombre, bool activo, int idUsuario)
        {
            if (id < 0)
                throw new ArgumentException("El IdMarca no puede ser negativo.", nameof(id));

            return GuardarCatalogoBase("Marca", id, nombre, null, activo, idUsuario);
        }

        public DataTable ObtenerCategoriasServicio()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdCategoriaServicio, Nombre, Activo FROM dbo.CategoriaServicio ORDER BY IdCategoriaServicio;");
        }

        public int GuardarCategoriaServicio(CategoriaServicio categoria, int idUsuario)
        {
            if (categoria == null)
                throw new ArgumentNullException(nameof(categoria));

            return GuardarCategoriaServicio(categoria.IdCategoriaServicio, categoria.Nombre, categoria.Activo, idUsuario);
        }

        public int GuardarCategoriaServicio(int id, string nombre, bool activo, int idUsuario)
        {
            if (id < 0)
                throw new ArgumentException("El IdCategoriaServicio no puede ser negativo.", nameof(id));

            return GuardarCatalogoBase("CategoriaServicio", id, nombre, null, activo, idUsuario);
        }

        public bool TipoEquipoTieneEquiposActivos(int idTipoEquipo)
        {
            const string sql = "SELECT COUNT(1) FROM dbo.Equipo WHERE IdTipoEquipo = @Id AND Activo = 1;";
            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idTipoEquipo);
                con.Open();
                return ConexionBD.ObtenerEnteroEscalar(cmd, "TipoEquipoTieneEquiposActivos") > 0;
            }
        }

        public bool MarcaTieneEquiposActivos(int idMarca)
        {
            const string sql = "SELECT COUNT(1) FROM dbo.Equipo WHERE IdMarca = @Id AND Activo = 1;";
            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idMarca);
                con.Open();
                return ConexionBD.ObtenerEnteroEscalar(cmd, "MarcaTieneEquiposActivos") > 0;
            }
        }

        public bool CategoriaServicioTieneServiciosActivos(int idCategoriaServicio)
        {
            const string sql = "SELECT COUNT(1) FROM dbo.Servicio WHERE IdCategoriaServicio = @Id AND Activo = 1;";
            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@Id", SqlDbType.Int, idCategoriaServicio);
                con.Open();
                return ConexionBD.ObtenerEnteroEscalar(cmd, "CategoriaServicioTieneServiciosActivos") > 0;
            }
        }
    }
}
