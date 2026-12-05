using System;
using System.Data;
using System.Data.SqlClient;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.DAL
{
    public class VentaDAL
    {
        public DataTable ObtenerMetodosPago()
        {
            return ConexionBD.EjecutarConsultaTabla(
                "SELECT IdMetodoPago, Nombre FROM dbo.MetodoPago WHERE Activo = 1 ORDER BY IdMetodoPago;");
        }

        public DataTable ObtenerVentas()
        {
            const string sql = @"
                SELECT 
                    v.IdVentaRefaccion,
                    v.Folio,
                    v.FechaVenta AS Fecha,
                    LTRIM(RTRIM(c.Nombre + N' ' + ISNULL(c.Apellidos, N''))) AS Cliente,
                    r.Nombre AS Refaccion,
                    dv.Cantidad,
                    (dv.Cantidad * dv.PrecioUnitario) AS Total,
                    ISNULL((
                        SELECT CASE
                            WHEN COUNT(DISTINCT p.IdMetodoPago) > 1 THEN N'Mixto'
                            ELSE MAX(mp.Nombre)
                        END
                        FROM dbo.Pago p
                        INNER JOIN dbo.MetodoPago mp ON p.IdMetodoPago = mp.IdMetodoPago
                        WHERE p.IdVentaRefaccion = v.IdVentaRefaccion
                          AND p.Estado = N'Aplicado'
                    ), N'Pendiente') AS MetodoPago,
                    v.Estado,
                    ISNULL(v.Observaciones, N'') AS Observaciones
                FROM dbo.VentaRefaccion v
                INNER JOIN dbo.Cliente c ON v.IdCliente = c.IdCliente
                INNER JOIN dbo.DetalleVenta dv ON v.IdVentaRefaccion = dv.IdVentaRefaccion
                INNER JOIN dbo.Refaccion r ON dv.IdRefaccion = r.IdRefaccion
                ORDER BY v.IdVentaRefaccion DESC;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public string ObtenerSiguienteFolio()
        {
            const string sql = "SELECT ISNULL(MAX(IdVentaRefaccion), 0) + 1 FROM dbo.VentaRefaccion;";
            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                con.Open();
                int sig = ConexionBD.ObtenerEnteroEscalar(cmd, "Venta.ObtenerSiguienteFolio");
                return sig < 10000
                    ? string.Format("VTA-{0}-{1:D4}", DateTime.Now.Year, sig)
                    : string.Format("VTA-{0}-{1}", DateTime.Now.Year, sig);
            }
        }

        public ResultadoOperacionFolio RegistrarVentaConFolio(
            int idCliente,
            int idUsuario,
            int idRefaccion,
            int cantidad,
            int idMetodoPago,
            string observaciones = null)
        {
            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuario))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_Tx_RegistrarVentaMostrador", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdCliente", SqlDbType.Int, idCliente);
                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);
                ConexionBD.AgregarParametro(cmd, "@IdRefaccion", SqlDbType.Int, idRefaccion);
                ConexionBD.AgregarParametro(cmd, "@Cantidad", SqlDbType.Int, cantidad);
                ConexionBD.AgregarParametro(cmd, "@IdMetodoPago", SqlDbType.Int, idMetodoPago);
                ConexionBD.AgregarParametro(cmd, "@Observaciones", SqlDbType.NVarChar, ConexionBD.ValorONull(observaciones), 500);

                SqlParameter outId = ConexionBD.AgregarParametro(cmd, "@NuevoIdVenta", SqlDbType.Int, DBNull.Value, direccion: ParameterDirection.Output);
                SqlParameter outFolio = ConexionBD.AgregarParametro(cmd, "@FolioGenerado", SqlDbType.NVarChar, DBNull.Value, size: 40, direccion: ParameterDirection.Output);

                cmd.ExecuteNonQuery();

                return new ResultadoOperacionFolio
                {
                    IdGenerado = ConexionBD.ObtenerEnteroOutput(outId, "usp_Tx_RegistrarVentaMostrador.@NuevoIdVenta"),
                    FolioGenerado = ConexionBD.ObtenerCadenaOutput(outFolio, "usp_Tx_RegistrarVentaMostrador.@FolioGenerado")
                };
            }
        }

        public int RegistrarVenta(
            int idCliente,
            int idUsuario,
            int idRefaccion,
            int cantidad,
            int idMetodoPago,
            string observaciones,
            out string folioGenerado)
        {
            ResultadoOperacionFolio resultado = RegistrarVentaConFolio(
                idCliente,
                idUsuario,
                idRefaccion,
                cantidad,
                idMetodoPago,
                observaciones);

            folioGenerado = resultado.FolioGenerado;
            return resultado.IdGenerado;
        }
    }
}
