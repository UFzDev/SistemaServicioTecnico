using System;
using System.Data;
using System.Data.SqlClient;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.DAL
{
    public class CompraDAL
    {
        public DataTable ObtenerProveedores()
        {
            const string sql = @"
                SELECT 
                    IdProveedor, 
                    Nombre AS Empresa, 
                    ISNULL(RFC, N'') AS RFC, 
                    ISNULL(Contacto, N'') AS Contacto, 
                    ISNULL(Telefono, N'') AS Telefono,
                    ISNULL(Correo, N'') AS Correo,
                    ISNULL(Direccion, N'') AS Direccion,
                    Activo
                FROM dbo.Proveedor 
                WHERE Activo = 1 
                ORDER BY IdProveedor DESC;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public DataTable ObtenerTodosProveedores()
        {
            const string sql = @"
                SELECT 
                    IdProveedor, 
                    Nombre AS Empresa, 
                    ISNULL(RFC, N'') AS RFC, 
                    ISNULL(Contacto, N'') AS Contacto, 
                    ISNULL(Telefono, N'') AS Telefono,
                    ISNULL(Correo, N'') AS Correo,
                    ISNULL(Direccion, N'') AS Direccion,
                    Activo
                FROM dbo.Proveedor 
                ORDER BY IdProveedor DESC;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public int GuardarProveedor(Proveedor proveedor, int idUsuario)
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
                proveedor.Activo,
                idUsuario);
        }

        public int GuardarProveedor(
            int idProveedor,
            string nombre,
            string rfc,
            string contacto,
            string telefono,
            string correo,
            string direccion,
            bool activo,
            int idUsuario)
        {
            if (idProveedor < 0)
                throw new ArgumentException("El IdProveedor no puede ser negativo.", nameof(idProveedor));

            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_ProveedorGuardar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdProveedor", SqlDbType.Int, idProveedor);
                ConexionBD.AgregarParametro(cmd, "@Nombre", SqlDbType.NVarChar, nombre?.Trim(), 180);
                ConexionBD.AgregarParametro(cmd, "@RFC", SqlDbType.NVarChar, ConexionBD.ValorONull(rfc?.ToUpperInvariant()), 13);
                ConexionBD.AgregarParametro(cmd, "@Contacto", SqlDbType.NVarChar, ConexionBD.ValorONull(contacto), 120);
                ConexionBD.AgregarParametro(cmd, "@Telefono", SqlDbType.NVarChar, ConexionBD.ValorONull(telefono), 25);
                ConexionBD.AgregarParametro(cmd, "@Correo", SqlDbType.NVarChar, ConexionBD.ValorONull(correo), 254);
                ConexionBD.AgregarParametro(cmd, "@Direccion", SqlDbType.NVarChar, ConexionBD.ValorONull(direccion), 300);
                ConexionBD.AgregarParametro(cmd, "@Activo", SqlDbType.Bit, activo);

                return ConexionBD.ObtenerEnteroEscalar(cmd, "usp_ProveedorGuardar");
            }
        }

        public DataTable ObtenerCompras()
        {
            const string sql = @"
                SELECT 
                    c.IdCompra,
                    c.Folio,
                    c.FechaCompra AS Fecha,
                    p.Nombre AS Proveedor,
                    r.Nombre AS Refaccion,
                    dc.Cantidad AS Cant,
                    (dc.Cantidad * dc.CostoUnitario) AS Total,
                    c.Estado,
                    ISNULL(c.Observaciones, N'') AS Observaciones
                FROM dbo.Compra c
                INNER JOIN dbo.Proveedor p ON c.IdProveedor = p.IdProveedor
                INNER JOIN dbo.DetalleCompra dc ON c.IdCompra = dc.IdCompra
                INNER JOIN dbo.Refaccion r ON dc.IdRefaccion = r.IdRefaccion
                ORDER BY c.IdCompra DESC;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public string ObtenerSiguienteFolio()
        {
            const string sql = "SELECT ISNULL(MAX(IdCompra), 0) + 1 FROM dbo.Compra;";
            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                con.Open();
                int sig = ConexionBD.ObtenerEnteroEscalar(cmd, "Compra.ObtenerSiguienteFolio");
                return sig < 10000
                    ? string.Format("COM-{0}-{1:D4}", DateTime.Now.Year, sig)
                    : string.Format("COM-{0}-{1}", DateTime.Now.Year, sig);
            }
        }

        public ResultadoOperacionFolio RegistrarCompraConFolio(
            int idProveedor,
            int idUsuario,
            int idRefaccion,
            int cantidad,
            decimal costoUnitario,
            string observaciones = null)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_Tx_RegistrarCompraProveedor", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdProveedor", SqlDbType.Int, idProveedor);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);
                ConexionBD.AgregarParametro(cmd, "@IdRefaccion", SqlDbType.Int, idRefaccion);
                ConexionBD.AgregarParametro(cmd, "@Cantidad", SqlDbType.Int, cantidad);
                ConexionBD.AgregarParametro(cmd, "@CostoUnitario", SqlDbType.Decimal, costoUnitario, precision: 12, scale: 2);
                ConexionBD.AgregarParametro(
                    cmd,
                    "@Observaciones",
                    SqlDbType.NVarChar,
                    string.IsNullOrWhiteSpace(observaciones) ? "Compra registrada desde aplicación WinForms" : observaciones.Trim(),
                    500);

                SqlParameter outId = ConexionBD.AgregarParametro(cmd, "@NuevoIdCompra", SqlDbType.Int, DBNull.Value, direccion: ParameterDirection.Output);
                SqlParameter outFolio = ConexionBD.AgregarParametro(cmd, "@FolioGenerado", SqlDbType.NVarChar, DBNull.Value, size: 40, direccion: ParameterDirection.Output);

                cmd.ExecuteNonQuery();

                return new ResultadoOperacionFolio
                {
                    IdGenerado = ConexionBD.ObtenerEnteroOutput(outId, "usp_Tx_RegistrarCompraProveedor.@NuevoIdCompra"),
                    FolioGenerado = ConexionBD.ObtenerCadenaOutput(outFolio, "usp_Tx_RegistrarCompraProveedor.@FolioGenerado")
                };
            }
        }

        public int RegistrarCompra(
            int idProveedor,
            int idUsuario,
            int idRefaccion,
            int cantidad,
            decimal costoUnitario,
            out string folioGenerado,
            string observaciones = null)
        {
            ResultadoOperacionFolio resultado = RegistrarCompraConFolio(
                idProveedor,
                idUsuario,
                idRefaccion,
                cantidad,
                costoUnitario,
                observaciones);

            folioGenerado = resultado.FolioGenerado;
            return resultado.IdGenerado;
        }
    }
}
