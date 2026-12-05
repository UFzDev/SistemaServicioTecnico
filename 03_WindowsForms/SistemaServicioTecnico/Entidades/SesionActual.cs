using System;

namespace SistemaServicioTecnico.Entidades
{
    public static class SesionActual
    {
        private static readonly object _sync = new object();
        private static UsuarioSesion _actual;

        public static UsuarioSesion Actual
        {
            get
            {
                lock (_sync)
                {
                    return _actual;
                }
            }
        }

        public static bool HaySesionActiva
        {
            get
            {
                lock (_sync)
                {
                    return _actual != null && _actual.IdUsuario > 0;
                }
            }
        }

        internal static void Establecer(UsuarioSesion sesion)
        {
            if (sesion == null || sesion.IdUsuario <= 0)
                throw new ArgumentException("La sesión de usuario proporcionada no es válida.", nameof(sesion));

            lock (_sync)
            {
                _actual = sesion;
            }
        }

        public static void Limpiar()
        {
            lock (_sync)
            {
                _actual = null;
            }
        }
    }
}
