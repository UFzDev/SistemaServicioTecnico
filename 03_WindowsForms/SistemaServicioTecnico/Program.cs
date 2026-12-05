using System;
using System.Threading;
using System.Windows.Forms;
using SistemaServicioTecnico.Vistas.Seguridad;

namespace SistemaServicioTecnico
{
    internal static class Program
    {
        /// <summary>
        /// Punto de entrada principal para la aplicación.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            Application.Run(new FrmLogin());
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            MostrarErrorAmigable(e != null ? e.Exception : null);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            MostrarErrorAmigable(e != null ? e.ExceptionObject as Exception : null);
        }

        private static void MostrarErrorAmigable(Exception ex)
        {
            if (ex is UnauthorizedAccessException)
            {
                MessageBox.Show(
                    ex.Message,
                    "Acceso Restringido",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string detalle = ex != null && !string.IsNullOrWhiteSpace(ex.Message)
                ? ex.Message
                : "Ocurrió un error inesperado en la aplicación.";

            MessageBox.Show(
                "No se pudo completar la operación.\n\nDetalle: " + detalle,
                "Aviso del Sistema",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
