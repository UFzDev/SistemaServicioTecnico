using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace SistemaServicioTecnico.DAL
{
    public static class ConexionBD
    {
        public const int TimeoutNormalSegundos = 30;
        public const int TimeoutReportesSegundos = 60;

        private static readonly string _cadenaConexion;

        static ConexionBD()
        {
            var config = ConfigurationManager.ConnectionStrings["CadenaConexion"];
            if (config == null || string.IsNullOrWhiteSpace(config.ConnectionString))
            {
                throw new InvalidOperationException("No se encontró la cadena de conexión 'CadenaConexion' en App.config.");
            }
            _cadenaConexion = config.ConnectionString;
        }

        public static SqlConnection CrearConexion()
        {
            return new SqlConnection(_cadenaConexion);
        }

        public static SqlConnection CrearConexionConContexto(int idUsuario)
        {
            if (idUsuario <= 0)
                throw new ArgumentException("El IdUsuario para el contexto de sesión debe ser mayor a cero.", nameof(idUsuario));

            SqlConnection con = new SqlConnection(_cadenaConexion);
            try
            {
                con.Open();
                EstablecerContextoUsuario(con, null, idUsuario);
                return con;
            }
            catch
            {
                con.Dispose();
                throw;
            }
        }

        public static void EstablecerContextoUsuario(SqlConnection con, SqlTransaction tx, int idUsuario)
        {
            if (con == null)
                throw new ArgumentNullException(nameof(con));
            if (idUsuario <= 0)
                throw new ArgumentException("El IdUsuario para el contexto de sesión debe ser mayor a cero.", nameof(idUsuario));

            if (con.State != ConnectionState.Open)
                con.Open();

            using (SqlCommand cmd = new SqlCommand("EXEC sys.sp_set_session_context @key = N'IdUsuario', @value = @IdUsuario;", con, tx))
            {
                cmd.CommandTimeout = TimeoutNormalSegundos;
                AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);
                cmd.ExecuteNonQuery();
            }
        }

        public static SqlParameter AgregarParametro(
            SqlCommand cmd,
            string nombre,
            SqlDbType tipo,
            object valor,
            int? size = null,
            byte? precision = null,
            byte? scale = null,
            ParameterDirection direccion = ParameterDirection.Input)
        {
            if (cmd == null)
                throw new ArgumentNullException(nameof(cmd));
            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("El nombre del parámetro es obligatorio.", nameof(nombre));

            SqlParameter param = new SqlParameter(nombre, tipo)
            {
                Direction = direccion,
                Value = valor ?? DBNull.Value
            };

            if (size.HasValue)
            {
                param.Size = size.Value;
            }
            else if (direccion != ParameterDirection.Input &&
                     (tipo == SqlDbType.NVarChar || tipo == SqlDbType.VarChar || tipo == SqlDbType.VarBinary))
            {
                param.Size = 4000;
            }

            if (tipo == SqlDbType.Decimal)
            {
                param.Precision = precision ?? 12;
                param.Scale = scale ?? 2;
            }
            else
            {
                if (precision.HasValue) param.Precision = precision.Value;
                if (scale.HasValue) param.Scale = scale.Value;
            }

            cmd.Parameters.Add(param);
            return param;
        }

        public static object ValorONull(string texto)
        {
            return string.IsNullOrWhiteSpace(texto) ? (object)DBNull.Value : texto.Trim();
        }

        public static int ObtenerEnteroEscalar(SqlCommand cmd, string contexto = null)
        {
            if (cmd == null)
                throw new ArgumentNullException(nameof(cmd));

            object resultado = cmd.ExecuteScalar();
            if (resultado == null || resultado == DBNull.Value)
            {
                string origen = string.IsNullOrWhiteSpace(contexto) ? "la consulta" : contexto;
                throw new InvalidOperationException($"No se recibió un valor entero válido desde {origen}.");
            }

            return Convert.ToInt32(resultado);
        }

        public static int ObtenerEnteroOutput(SqlParameter param, string contexto = null)
        {
            if (param == null || param.Value == null || param.Value == DBNull.Value)
            {
                string origen = string.IsNullOrWhiteSpace(contexto) ? param?.ParameterName ?? "parámetro OUTPUT" : contexto;
                throw new InvalidOperationException($"El parámetro de salida '{origen}' devolvió nulo o DBNull.");
            }

            return Convert.ToInt32(param.Value);
        }

        public static string ObtenerCadenaOutput(SqlParameter param, string contexto = null)
        {
            if (param == null || param.Value == null || param.Value == DBNull.Value)
            {
                string origen = string.IsNullOrWhiteSpace(contexto) ? param?.ParameterName ?? "parámetro OUTPUT" : contexto;
                throw new InvalidOperationException($"El parámetro de salida '{origen}' devolvió nulo o DBNull.");
            }

            return param.Value.ToString();
        }

        public static int ObtenerEntero(SqlDataReader dr, string columna, string contexto = null)
        {
            object valor = dr[columna];
            if (valor == null || valor == DBNull.Value)
            {
                string origen = string.IsNullOrWhiteSpace(contexto) ? columna : $"{contexto}.{columna}";
                throw new InvalidOperationException($"La columna obligatoria '{origen}' devolvió nulo o DBNull.");
            }

            return Convert.ToInt32(valor);
        }

        public static decimal ObtenerDecimal(SqlDataReader dr, string columna, string contexto = null)
        {
            object valor = dr[columna];
            if (valor == null || valor == DBNull.Value)
            {
                string origen = string.IsNullOrWhiteSpace(contexto) ? columna : $"{contexto}.{columna}";
                throw new InvalidOperationException($"La columna obligatoria '{origen}' devolvió nulo o DBNull.");
            }

            return Convert.ToDecimal(valor);
        }

        public static string ObtenerCadena(SqlDataReader dr, string columna, bool requerida = true, string contexto = null)
        {
            object valor = dr[columna];
            if (valor == null || valor == DBNull.Value)
            {
                if (requerida)
                {
                    string origen = string.IsNullOrWhiteSpace(contexto) ? columna : $"{contexto}.{columna}";
                    throw new InvalidOperationException($"La columna obligatoria '{origen}' devolvió nulo o DBNull.");
                }
                return string.Empty;
            }

            return valor.ToString();
        }

        public static DataTable EjecutarConsultaTabla(
            string sql,
            Action<SqlCommand> configurarParams = null,
            int timeoutSegundos = TimeoutNormalSegundos,
            CommandType commandType = CommandType.Text)
        {
            DataTable dt = new DataTable();
            using (SqlConnection con = CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandType = commandType;
                cmd.CommandTimeout = timeoutSegundos;
                configurarParams?.Invoke(cmd);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }
    }
}
