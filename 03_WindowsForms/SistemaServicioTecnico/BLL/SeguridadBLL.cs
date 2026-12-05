using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using SistemaServicioTecnico.DAL;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public class SeguridadBLL
    {
        private const int LongitudMinimaContrasena = 8;
        private const int LongitudMaximaContrasena = 256;

        private static readonly HashSet<string> _puestosValidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            AutorizacionBLL.RolAdministrador,
            AutorizacionBLL.RolSupervisor,
            AutorizacionBLL.RolRecepcionista,
            AutorizacionBLL.RolTecnico,
            AutorizacionBLL.RolAuditor
        };

        private readonly UsuarioDAL _usuarioDAL = new UsuarioDAL();

        public UsuarioSesion IniciarSesion(string usuario, string contrasena)
        {
            SesionActual.Limpiar();

            string usuarioLimpio = ValidacionesBLL.ValidarTextoObligatorio(usuario, 80, "Usuario");

            if (string.IsNullOrEmpty(contrasena) || string.IsNullOrWhiteSpace(contrasena))
                throw new ArgumentException("La contraseña es obligatoria.");

            if (contrasena.Length > LongitudMaximaContrasena)
                throw new ArgumentException($"La contraseña no puede exceder los {LongitudMaximaContrasena} caracteres.");

            UsuarioSesion sesion = _usuarioDAL.ValidarLogin(usuarioLimpio, contrasena);
            if (sesion == null || sesion.IdUsuario <= 0)
            {
                SesionActual.Limpiar();
                return null;
            }

            SesionActual.Establecer(sesion);
            return sesion;
        }

        public void CerrarSesion()
        {
            SesionActual.Limpiar();
        }

        public DataTable ObtenerUsuarios()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolAdministrador);
            return _usuarioDAL.ObtenerUsuarios();
        }

        public void GuardarUsuario(Usuario usuario, Empleado empleado, string rolNombre, string contrasenaPlano)
        {
            if (usuario == null)
                throw new ArgumentNullException(nameof(usuario));
            if (empleado == null)
                throw new ArgumentNullException(nameof(empleado));

            GuardarUsuario(
                usuario.IdUsuario,
                empleado.Nombre,
                empleado.Apellidos,
                empleado.Puesto,
                usuario.NombreUsuario,
                contrasenaPlano,
                rolNombre,
                empleado.Correo,
                usuario.Activo && empleado.Activo);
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
            bool activo)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(AutorizacionBLL.RolAdministrador);

            ValidacionesBLL.ValidarIdNoNegativo(idUsuario, nameof(idUsuario));

            string nombreLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombre, 120, "Nombre");
            string apellidosLimpios = ValidacionesBLL.ValidarTextoObligatorio(apellidos, 150, "Apellidos");
            string puestoLimpio = ValidacionesBLL.ValidarTextoObligatorio(puesto, 25, "Puesto");
            string rolLimpio = ValidacionesBLL.ValidarTextoObligatorio(rolNombre, 70, "Rol");
            string usuarioLimpio = ValidacionesBLL.ValidarTextoObligatorio(nombreUsuario, 80, "Nombre de usuario");
            string correoLimpio = ValidacionesBLL.ValidarCorreoOpcional(correo);

            if (usuarioLimpio.Length < 3)
                throw new ArgumentException("El nombre de usuario debe tener al menos 3 caracteres.");

            if (usuarioLimpio.Any(char.IsWhiteSpace))
                throw new ArgumentException("El nombre de usuario no puede contener espacios en blanco.");

            puestoLimpio = AutorizacionBLL.NormalizarRol(puestoLimpio);
            if (!_puestosValidos.Contains(puestoLimpio))
                throw new ArgumentException("El puesto seleccionado no es válido.");

            rolLimpio = AutorizacionBLL.NormalizarRol(rolLimpio);
            if (!AutorizacionBLL.EsRolSistemaValido(rolLimpio))
                throw new ArgumentException("El rol seleccionado no es válido.");

            string contrasenaFinal = null;
            if (idUsuario == 0)
            {
                if (string.IsNullOrWhiteSpace(contrasena))
                    throw new ArgumentException("La contraseña es obligatoria al registrar un usuario nuevo.");

                if (contrasena.Length < LongitudMinimaContrasena || contrasena.Length > LongitudMaximaContrasena)
                    throw new ArgumentException($"La contraseña debe tener entre {LongitudMinimaContrasena} y {LongitudMaximaContrasena} caracteres.");

                contrasenaFinal = contrasena;
            }
            else if (!string.IsNullOrEmpty(contrasena))
            {
                if (string.IsNullOrWhiteSpace(contrasena))
                    throw new ArgumentException("La contraseña no puede contener únicamente espacios en blanco.");

                if (contrasena.Length < LongitudMinimaContrasena || contrasena.Length > LongitudMaximaContrasena)
                    throw new ArgumentException($"La contraseña debe tener entre {LongitudMinimaContrasena} y {LongitudMaximaContrasena} caracteres.");

                contrasenaFinal = contrasena;
            }

            if (idUsuario > 0 && idUsuario == sesion.IdUsuario && !activo)
                throw new InvalidOperationException("No puede desactivar su propia cuenta mientras mantiene una sesión activa.");

            if (idUsuario > 0)
            {
                bool esRolAdmin = string.Equals(rolLimpio, AutorizacionBLL.RolAdministrador, StringComparison.OrdinalIgnoreCase);
                if (!activo || !esRolAdmin)
                {
                    int otrosAdminsActivos = _usuarioDAL.ContarAdministradoresActivos(idUsuario);
                    if (otrosAdminsActivos == 0)
                        throw new InvalidOperationException("No se puede desactivar ni degradar al último Administrador activo del sistema.");
                }
            }

            _usuarioDAL.GuardarUsuario(
                idUsuario,
                nombreLimpio,
                apellidosLimpios,
                puestoLimpio,
                usuarioLimpio,
                contrasenaFinal,
                rolLimpio,
                correoLimpio,
                activo,
                sesion.IdUsuario);
        }
    }
}
