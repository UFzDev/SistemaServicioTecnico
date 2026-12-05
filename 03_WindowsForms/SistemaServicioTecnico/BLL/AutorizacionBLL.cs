using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Text.RegularExpressions;
using SistemaServicioTecnico.Entidades;

namespace SistemaServicioTecnico.BLL
{
    public static class AutorizacionBLL
    {
        public const string RolAdministrador = "Administrador";
        public const string RolSupervisor = "Supervisor";
        public const string RolRecepcionista = "Recepcionista";
        public const string RolTecnico = "Tecnico";
        public const string RolAuditor = "Auditor";

        private static readonly HashSet<string> _rolesSistema = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            RolAdministrador,
            RolSupervisor,
            RolRecepcionista,
            RolTecnico,
            RolAuditor
        };

        private static readonly string[] _todosLosRoles =
        {
            RolAdministrador,
            RolSupervisor,
            RolRecepcionista,
            RolTecnico,
            RolAuditor
        };

        public static string[] RolesTodos => (string[])_todosLosRoles.Clone();

        public static UsuarioSesion ValidarSesionActiva()
        {
            UsuarioSesion sesion = SesionActual.Actual;
            if (sesion == null || sesion.IdUsuario <= 0 || string.IsNullOrWhiteSpace(sesion.Rol))
            {
                throw new UnauthorizedAccessException("No hay una sesión de usuario activa. Inicie sesión para continuar.");
            }

            string rolNormalizado = NormalizarRol(sesion.Rol);
            if (!_rolesSistema.Contains(rolNormalizado))
            {
                throw new UnauthorizedAccessException($"El rol '{sesion.Rol}' no está reconocido en la política de seguridad del sistema.");
            }

            return sesion;
        }

        public static UsuarioSesion ValidarRol(params string[] rolesPermitidos)
        {
            UsuarioSesion sesion = ValidarSesionActiva();

            if (rolesPermitidos == null || rolesPermitidos.Length == 0)
            {
                throw new UnauthorizedAccessException("No se especificaron roles permitidos para esta operación.");
            }

            string rolActual = NormalizarRol(sesion.Rol);
            for (int i = 0; i < rolesPermitidos.Length; i++)
            {
                string rolPermitido = NormalizarRol(rolesPermitidos[i]);
                if (!string.IsNullOrEmpty(rolPermitido) &&
                    _rolesSistema.Contains(rolPermitido) &&
                    string.Equals(rolActual, rolPermitido, StringComparison.OrdinalIgnoreCase))
                {
                    return sesion;
                }
            }

            throw new UnauthorizedAccessException($"El rol '{sesion.Rol}' no tiene autorización para ejecutar esta operación.");
        }

        public static bool EsRol(string rol)
        {
            if (string.IsNullOrWhiteSpace(rol))
                return false;

            UsuarioSesion sesion = SesionActual.Actual;
            if (sesion == null || sesion.IdUsuario <= 0 || string.IsNullOrWhiteSpace(sesion.Rol))
                return false;

            string rolActual = NormalizarRol(sesion.Rol);
            string rolBuscado = NormalizarRol(rol);
            return _rolesSistema.Contains(rolActual) &&
                   string.Equals(rolActual, rolBuscado, StringComparison.OrdinalIgnoreCase);
        }

        public static bool TieneAlgunRol(params string[] rolesPermitidos)
        {
            if (rolesPermitidos == null || rolesPermitidos.Length == 0)
                return false;

            UsuarioSesion sesion = SesionActual.Actual;
            if (sesion == null || sesion.IdUsuario <= 0 || string.IsNullOrWhiteSpace(sesion.Rol))
                return false;

            string rolActual = NormalizarRol(sesion.Rol);
            if (!_rolesSistema.Contains(rolActual))
                return false;

            for (int i = 0; i < rolesPermitidos.Length; i++)
            {
                string rolPermitido = NormalizarRol(rolesPermitidos[i]);
                if (!string.IsNullOrEmpty(rolPermitido) &&
                    string.Equals(rolActual, rolPermitido, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool EsRolSistemaValido(string rol)
        {
            return !string.IsNullOrWhiteSpace(rol) && _rolesSistema.Contains(NormalizarRol(rol));
        }

        internal static string NormalizarRol(string rol)
        {
            if (string.IsNullOrWhiteSpace(rol))
                return string.Empty;

            string limpio = rol.Trim();
            if (string.Equals(limpio, "Técnico", StringComparison.OrdinalIgnoreCase))
                return RolTecnico;

            foreach (string rolCanonico in _todosLosRoles)
            {
                if (string.Equals(limpio, rolCanonico, StringComparison.OrdinalIgnoreCase))
                    return rolCanonico;
            }

            return limpio;
        }
    }

    internal static class ValidacionesBLL
    {
        private static readonly Regex _regexCorreo = new Regex(
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex _regexRfc = new Regex(
            @"^[A-ZÑ&]{3,4}\d{6}[A-Z0-9]{3}$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public static void ValidarIdNoNegativo(int id, string nombreCampo)
        {
            if (id < 0)
                throw new ArgumentException($"El identificador '{nombreCampo}' no puede ser negativo.", nombreCampo);
        }

        public static void ValidarIdPositivo(int id, string mensajeError)
        {
            if (id <= 0)
                throw new ArgumentException(mensajeError);
        }

        public static string ValidarTextoObligatorio(string valor, int maxLongitud, string nombreCampo)
        {
            if (string.IsNullOrWhiteSpace(valor))
                throw new ArgumentException($"El campo '{nombreCampo}' es obligatorio.");

            string limpio = valor.Trim();
            if (limpio.Length > maxLongitud)
                throw new ArgumentException($"El campo '{nombreCampo}' no puede exceder los {maxLongitud} caracteres.");

            return limpio;
        }

        public static string NormalizarTextoOpcional(string valor, int maxLongitud, string nombreCampo)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return null;

            string limpio = valor.Trim();
            if (limpio.Length > maxLongitud)
                throw new ArgumentException($"El campo '{nombreCampo}' no puede exceder los {maxLongitud} caracteres.");

            return limpio;
        }

        public static string ValidarCorreoOpcional(string correo)
        {
            string limpio = NormalizarTextoOpcional(correo, 254, "Correo");
            if (limpio == null)
                return null;

            if (!_regexCorreo.IsMatch(limpio))
                throw new ArgumentException("El formato del correo electrónico no es válido.");

            try
            {
                var mail = new MailAddress(limpio);
                if (!string.Equals(mail.Address, limpio, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("El formato del correo electrónico no es válido.");
            }
            catch (FormatException)
            {
                throw new ArgumentException("El formato del correo electrónico no es válido.");
            }

            return limpio;
        }

        public static string ValidarRfcOpcional(string rfc)
        {
            if (string.IsNullOrWhiteSpace(rfc))
                return null;

            string limpio = rfc.Trim().ToUpperInvariant();
            if (limpio.Length > 13 || !_regexRfc.IsMatch(limpio))
                throw new ArgumentException("El RFC no tiene un formato válido (12 o 13 caracteres alfanuméricos, p. ej. ABC010203XYZ).");

            return limpio;
        }
    }
}
