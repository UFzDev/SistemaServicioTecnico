using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;

namespace SistemaServicioTecnico.Vistas.Estilos
{
    public static class UiHelpers
    {
        private static readonly HashSet<Control> _controlesEnEjecucion = new HashSet<Control>();

        public static string EscaparLikeRowFilter(string valor)
        {
            if (string.IsNullOrEmpty(valor))
                return string.Empty;

            var sb = new StringBuilder(valor.Length + 8);
            for (int i = 0; i < valor.Length; i++)
            {
                char c = valor[i];
                switch (c)
                {
                    case '[':
                        sb.Append("[[]");
                        break;
                    case ']':
                        sb.Append("[]]");
                        break;
                    case '*':
                        sb.Append("[*]");
                        break;
                    case '%':
                        sb.Append("[%]");
                        break;
                    case '\'':
                        sb.Append("''");
                        break;
                    default:
                        sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        public static string EscaparIgualRowFilter(string valor)
        {
            if (string.IsNullOrEmpty(valor))
                return string.Empty;

            return valor.Replace("'", "''");
        }

        public static bool IntentarParsearDecimal(string texto, out decimal valor)
        {
            valor = 0m;
            if (string.IsNullOrWhiteSpace(texto))
                return false;

            string limpio = texto.Trim();
            return decimal.TryParse(
                limpio,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out valor);
        }

        public static bool IntentarParsearEntero(string texto, out int valor)
        {
            valor = 0;
            if (string.IsNullOrWhiteSpace(texto))
                return false;

            return int.TryParse(
                texto.Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out valor);
        }

        public static string FormatearDecimalInvariante(decimal valor)
        {
            return valor.ToString("0.00", CultureInfo.InvariantCulture);
        }

        public static void EjecutarSinReentrada(Control boton, Action accion)
        {
            if (accion == null)
                return;

            if (boton == null)
            {
                accion();
                return;
            }

            if (_controlesEnEjecucion.Contains(boton) || !boton.Enabled)
                return;

            bool estadoPrevio = boton.Enabled;
            _controlesEnEjecucion.Add(boton);
            boton.Enabled = false;
            try
            {
                accion();
            }
            finally
            {
                _controlesEnEjecucion.Remove(boton);
                if (!boton.IsDisposed)
                    boton.Enabled = estadoPrevio;
            }
        }

        public static void AplicarMaxLengths(params Tuple<TextBox, int>[] campos)
        {
            if (campos == null) return;
            foreach (var par in campos)
            {
                if (par != null && par.Item1 != null && par.Item2 > 0)
                    par.Item1.MaxLength = par.Item2;
            }
        }

        public static bool ValidarAccesoFormulario(Form formulario, params string[] rolesPermitidos)
        {
            try
            {
                AutorizacionBLL.ValidarRol(rolesPermitidos);
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Acceso Denegado",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                if (formulario != null && !formulario.IsDisposed)
                {
                    formulario.BeginInvoke(new Action(() =>
                    {
                        if (!formulario.IsDisposed)
                            formulario.Close();
                    }));
                }
                return false;
            }
        }

        public static void ConfigurarGridSoloLectura(DataGridView grid)
        {
            if (grid == null) return;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }

        public static void FormatearColumnasFecha(DataGridView grid, string formato, params string[] nombresColumnas)
        {
            if (grid == null || nombresColumnas == null) return;
            foreach (string col in nombresColumnas)
            {
                if (!string.IsNullOrEmpty(col) && grid.Columns.Contains(col) && grid.Columns[col] != null)
                {
                    grid.Columns[col].DefaultCellStyle.Format = formato;
                }
            }
        }

        public static void CerrarModalConExito(Control controlEnModal)
        {
            Form form = controlEnModal != null ? controlEnModal.FindForm() : null;
            if (form != null && form.Modal)
            {
                form.DialogResult = DialogResult.OK;
                form.Close();
            }
        }
    }
}
