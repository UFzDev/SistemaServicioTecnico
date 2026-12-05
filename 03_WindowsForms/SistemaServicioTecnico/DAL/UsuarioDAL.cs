using System;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.DAL
{
    public class UsuarioDAL
    {
        public const int IteracionesHash = 1000;
        public const int TamanoSaltBytes = 32;

        public static byte[] GenerarSalt(int tamanoBytes = TamanoSaltBytes)
        {
            if (tamanoBytes <= 0)
                throw new ArgumentOutOfRangeException(nameof(tamanoBytes), "El tamaño del salt debe ser mayor a cero.");

            byte[] salt = new byte[tamanoBytes];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }
            return salt;
        }

        public static byte[] CalcularHashContrasena(string contrasena, byte[] salt)
        {
            if (contrasena == null)
                throw new ArgumentNullException(nameof(contrasena));
            if (salt == null || salt.Length == 0)
                throw new ArgumentException("El salt de contraseña no puede ser nulo ni vacío.", nameof(salt));

            byte[] passBytes = Encoding.Unicode.GetBytes(contrasena);

            using (var sha512 = SHA512.Create())
            {
                byte[] ronda0 = new byte[salt.Length + passBytes.Length];
                Buffer.BlockCopy(salt, 0, ronda0, 0, salt.Length);
                Buffer.BlockCopy(passBytes, 0, ronda0, salt.Length, passBytes.Length);
                byte[] hash = sha512.ComputeHash(ronda0);

                byte[] buffer = new byte[hash.Length + salt.Length];
                for (int i = 1; i < IteracionesHash; i++)
                {
                    Buffer.BlockCopy(hash, 0, buffer, 0, hash.Length);
                    Buffer.BlockCopy(salt, 0, buffer, hash.Length, salt.Length);
                    hash = sha512.ComputeHash(buffer);
                }

                return hash;
            }
        }

        public byte[] ObtenerSaltUsuario(string nombreUsuario)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario))
                return null;

            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand("dbo.usp_ObtenerSaltUsuario", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@NombreUsuario", SqlDbType.NVarChar, nombreUsuario.Trim(), 80);

                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        object saltObj = dr["SaltContrasena"];
                        if (saltObj != null && saltObj != DBNull.Value)
                        {
                            return (byte[])saltObj;
                        }
                    }
                }
            }

            return null;
        }

        public UsuarioSesion ValidarLogin(string nombreUsuario, string contrasena)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrEmpty(contrasena))
                return null;

            string usuarioLimpio = nombreUsuario.Trim();
            byte[] salt = ObtenerSaltUsuario(usuarioLimpio);
            if (salt == null || salt.Length == 0)
                return null;

            byte[] hash = CalcularHashContrasena(contrasena, salt);
            UsuarioSesion sesion = null;

            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand("dbo.usp_ValidarLogin", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@NombreUsuario", SqlDbType.NVarChar, usuarioLimpio, 80);
                ConexionBD.AgregarParametro(cmd, "@Contrasena", SqlDbType.NVarChar, DBNull.Value, 256);
                ConexionBD.AgregarParametro(cmd, "@HashContrasena", SqlDbType.VarBinary, hash, 256);

                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        sesion = new UsuarioSesion
                        {
                            IdUsuario = ConexionBD.ObtenerEntero(dr, "IdUsuario", "usp_ValidarLogin"),
                            NombreUsuario = ConexionBD.ObtenerCadena(dr, "NombreUsuario", true, "usp_ValidarLogin"),
                            IdEmpleado = ConexionBD.ObtenerEntero(dr, "IdEmpleado", "usp_ValidarLogin"),
                            NombreEmpleado = ConexionBD.ObtenerCadena(dr, "NombreEmpleado", true, "usp_ValidarLogin"),
                            Puesto = ConexionBD.ObtenerCadena(dr, "Puesto", true, "usp_ValidarLogin"),
                            IdRol = ConexionBD.ObtenerEntero(dr, "IdRol", "usp_ValidarLogin"),
                            Rol = ConexionBD.ObtenerCadena(dr, "Rol", true, "usp_ValidarLogin")
                        };
                    }
                }
            }

            return sesion;
        }

        public DataTable ObtenerUsuarios()
        {
            const string sql = @"
                SELECT 
                    u.IdUsuario,
                    e.Nombre,
                    e.Apellidos,
                    LTRIM(RTRIM(e.Nombre + N' ' + ISNULL(e.Apellidos, N''))) AS Empleado,
                    e.Puesto,
                    u.NombreUsuario AS Usuario,
                    ISNULL(rol.Rol, N'') AS Rol,
                    ISNULL(e.Correo, N'') AS Correo,
                    u.Activo
                FROM dbo.Usuario u
                INNER JOIN dbo.Empleado e ON u.IdEmpleado = e.IdEmpleado
                OUTER APPLY (
                    SELECT TOP 1 r.Nombre AS Rol
                    FROM dbo.UsuarioRol ur
                    INNER JOIN dbo.Rol r ON ur.IdRol = r.IdRol
                    WHERE ur.IdUsuario = u.IdUsuario
                    ORDER BY ur.IdUsuarioRol
                ) rol
                ORDER BY u.IdUsuario;";

            return ConexionBD.EjecutarConsultaTabla(sql);
        }

        public int ContarAdministradoresActivos(int idUsuarioExcluir = 0)
        {
            const string sql = @"
                SELECT COUNT(DISTINCT u.IdUsuario)
                FROM dbo.Usuario u
                INNER JOIN dbo.Empleado e ON u.IdEmpleado = e.IdEmpleado
                INNER JOIN dbo.UsuarioRol ur ON u.IdUsuario = ur.IdUsuario
                INNER JOIN dbo.Rol r ON ur.IdRol = r.IdRol
                WHERE u.Activo = 1
                  AND e.Activo = 1
                  AND r.Activo = 1
                  AND r.Nombre = N'Administrador'
                  AND (@IdExcluir = 0 OR u.IdUsuario <> @IdExcluir);";

            using (SqlConnection con = ConexionBD.CrearConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;
                ConexionBD.AgregarParametro(cmd, "@IdExcluir", SqlDbType.Int, idUsuarioExcluir);
                con.Open();
                return ConexionBD.ObtenerEnteroEscalar(cmd, "ContarAdministradoresActivos");
            }
        }

        public void GuardarUsuario(Usuario usuario, Empleado empleado, string rolNombre, string contrasenaPlano, int idUsuarioEjecutor)
        {
            if (usuario == null) throw new ArgumentNullException(nameof(usuario));
            if (empleado == null) throw new ArgumentNullException(nameof(empleado));

            GuardarUsuario(
                usuario.IdUsuario,
                empleado.Nombre,
                empleado.Apellidos,
                empleado.Puesto,
                usuario.NombreUsuario,
                contrasenaPlano,
                rolNombre,
                empleado.Correo,
                usuario.Activo && empleado.Activo,
                idUsuarioEjecutor);
        }

        public void GuardarUsuario(
            int idUsuario,
            string nombre,
            string apellidos,
            string puesto,
            string nombreUsuario,
            string contrasena,
            string rolNombre,
            string correo,
            bool activo,
            int idUsuarioEjecutor)
        {
            if (idUsuario < 0)
                throw new ArgumentException("El IdUsuario no puede ser negativo.", nameof(idUsuario));
            if (idUsuario == 0 && string.IsNullOrEmpty(contrasena))
                throw new ArgumentException("La contraseña es obligatoria al registrar un usuario nuevo.", nameof(contrasena));

            byte[] salt = null;
            byte[] hash = null;
            if (!string.IsNullOrEmpty(contrasena))
            {
                salt = GenerarSalt(TamanoSaltBytes);
                hash = CalcularHashContrasena(contrasena, salt);
            }

            using (SqlConnection con = ConexionBD.CrearConexionConContexto(idUsuarioEjecutor))
            using (SqlCommand cmd = new SqlCommand("dbo.usp_UsuarioGuardar", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = ConexionBD.TimeoutNormalSegundos;

                ConexionBD.AgregarParametro(cmd, "@IdUsuario", SqlDbType.Int, idUsuario);
                ConexionBD.AgregarParametro(cmd, "@Nombre", SqlDbType.NVarChar, nombre?.Trim(), 120);
                ConexionBD.AgregarParametro(cmd, "@Apellidos", SqlDbType.NVarChar, apellidos?.Trim(), 150);
                ConexionBD.AgregarParametro(cmd, "@Puesto", SqlDbType.NVarChar, puesto?.Trim(), 25);
                ConexionBD.AgregarParametro(cmd, "@NombreUsuario", SqlDbType.NVarChar, nombreUsuario?.Trim(), 80);
                ConexionBD.AgregarParametro(cmd, "@HashContrasena", SqlDbType.VarBinary, (object)hash ?? DBNull.Value, 256);
                ConexionBD.AgregarParametro(cmd, "@SaltContrasena", SqlDbType.VarBinary, (object)salt ?? DBNull.Value, 64);
                ConexionBD.AgregarParametro(cmd, "@RolNombre", SqlDbType.NVarChar, rolNombre?.Trim(), 70);
                ConexionBD.AgregarParametro(cmd, "@Correo", SqlDbType.NVarChar, ConexionBD.ValorONull(correo), 254);
                ConexionBD.AgregarParametro(cmd, "@Activo", SqlDbType.Bit, activo);
                ConexionBD.AgregarParametro(cmd, "@IdUsuarioEjecutor", SqlDbType.Int, idUsuarioEjecutor);

                cmd.ExecuteNonQuery();
            }
        }
    }
}
