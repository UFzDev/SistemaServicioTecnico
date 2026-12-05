using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SistemaServicioTecnico.Vistas.Estilos
{
    public static class TemaVisual
    {
        public static readonly Color Fondo = Color.FromArgb(243, 246, 250);
        public static readonly Color Texto = Color.FromArgb(25, 42, 62);
        public static readonly Color Primario = Color.FromArgb(15, 118, 110);
        public static readonly Color Borde = Color.FromArgb(216, 225, 234);
        public static readonly Color Suave = Color.FromArgb(232, 245, 242);

        public static void Aplicar(Control raiz)
        {
            raiz.SuspendLayout();
            if (raiz is Form) { raiz.BackColor = Fondo; raiz.ForeColor = Texto; }
            foreach (Control c in raiz.Controls)
            {
                var boton = c as Button;
                if (boton != null)
                {
                    boton.FlatStyle = FlatStyle.Flat;
                    boton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                    boton.Cursor = Cursors.Hand;
                    boton.UseVisualStyleBackColor = false;
                    string nombre = boton.Name.ToLowerInvariant();
                    bool secundario = nombre.Contains("limpiar") || nombre.Contains("cancelar") || nombre.Contains("salir") || nombre.Contains("buscar") || nombre.Contains("actualizar");
                    boton.FlatAppearance.BorderSize = secundario ? 1 : 0;
                    boton.FlatAppearance.BorderColor = Borde;
                    boton.BackColor = secundario ? Color.White : Primario;
                    boton.ForeColor = secundario ? Texto : Color.White;
                    boton.FlatAppearance.MouseOverBackColor = secundario ? Suave : Color.FromArgb(13, 98, 92);
                    boton.FlatAppearance.MouseDownBackColor = secundario ? Borde : Color.FromArgb(10, 79, 74);
                    if (nombre.Contains("eliminar")) { boton.BackColor = Color.FromArgb(185, 48, 60); boton.ForeColor = Color.White; }
                }
                else if (c is TextBox)
                {
                    var campo = (TextBox)c;
                    campo.BorderStyle = BorderStyle.FixedSingle;
                    campo.Font = new Font("Segoe UI", 9F);
                    campo.ForeColor = Texto;
                    campo.BackColor = campo.ReadOnly ? Fondo : Color.White;
                    if (campo.Multiline) campo.AcceptsReturn = true;
                    campo.Enter += (s, e) => { if (!campo.ReadOnly) campo.BackColor = Suave; };
                    campo.Leave += (s, e) => campo.BackColor = campo.ReadOnly ? Fondo : Color.White;
                }
                else if (c is ComboBox)
                {
                    var combo = (ComboBox)c;
                    combo.FlatStyle = FlatStyle.Flat;
                    combo.BackColor = Color.White;
                    combo.ForeColor = Texto;
                    combo.Font = new Font("Segoe UI", 9F);
                }
                else if (c is DataGridView) AplicarTabla((DataGridView)c);
                else if (c is Label)
                {
                    c.ForeColor = Texto;
                    c.Font = new Font("Segoe UI", c.Font.Size >= 12 ? c.Font.Size : 9F, c.Font.Style);
                }
                else if (c is GroupBox || c is TabPage) { c.BackColor = Color.White; c.ForeColor = Texto; }
                else if (c is DateTimePicker || c is NumericUpDown || c is CheckBox)
                { c.Font = new Font("Segoe UI", 9F); c.ForeColor = Texto; }
                Aplicar(c);
            }
            raiz.ResumeLayout(true);
        }

        public static void AplicarTabla(DataGridView tabla)
        {
            tabla.BackgroundColor = Color.White;
            tabla.BorderStyle = BorderStyle.None;
            tabla.EnableHeadersVisualStyles = false;
            tabla.GridColor = Borde;
            tabla.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            tabla.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            tabla.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(232, 239, 245);
            tabla.ColumnHeadersDefaultCellStyle.ForeColor = Texto;
            tabla.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            tabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 239, 245);
            tabla.ColumnHeadersHeight = 38;
            tabla.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            tabla.DefaultCellStyle.ForeColor = Texto;
            tabla.DefaultCellStyle.BackColor = Color.White;
            tabla.DefaultCellStyle.SelectionBackColor = Color.FromArgb(211, 237, 232);
            tabla.DefaultCellStyle.SelectionForeColor = Texto;
            tabla.DefaultCellStyle.Padding = new Padding(5, 2, 5, 2);
            tabla.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 250, 252);
            tabla.RowTemplate.Height = 34;
            tabla.RowHeadersVisible = false;
        }

        public static void SeleccionarFilaPorId(DataGridView tabla, string columnaId, int id)
        {
            if (tabla == null || id <= 0 || !tabla.Columns.Contains(columnaId)) return;
            foreach (DataGridViewRow fila in tabla.Rows)
            {
                if (fila.Cells[columnaId].Value != null && fila.Cells[columnaId].Value != DBNull.Value &&
                    Convert.ToInt32(fila.Cells[columnaId].Value) == id)
                {
                    tabla.ClearSelection();
                    foreach (DataGridViewCell celda in fila.Cells)
                    {
                        if (celda.Visible)
                        {
                            tabla.CurrentCell = celda;
                            break;
                        }
                    }
                    fila.Selected = true;
                    if (fila.Index >= 0 && fila.Index < tabla.RowCount)
                        tabla.FirstDisplayedScrollingRowIndex = fila.Index;
                    break;
                }
            }
        }

        public static Button BotonAccion(string texto, bool primario = true)
        {
            var btn = new Button
            {
                Text = texto,
                AutoSize = true,
                MinimumSize = new Size(130, 34),
                Height = 34,
                Padding = new Padding(12, 0, 12, 0),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = primario ? Primario : Color.White,
                ForeColor = primario ? Color.White : Texto,
                UseVisualStyleBackColor = false,
                Margin = new Padding(0, 0, 10, 0)
            };
            btn.FlatAppearance.BorderSize = primario ? 0 : 1;
            btn.FlatAppearance.BorderColor = Borde;
            btn.BackColor = primario ? Primario : Color.White;
            btn.FlatAppearance.MouseOverBackColor = primario ? Color.FromArgb(13, 98, 92) : Suave;
            return btn;
        }

        public static GraphicsPath CrearRutaRedondeada(Rectangle rect, int radio)
        {
            var path = new GraphicsPath();
            int d = radio * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void AplicarBordesRedondeados(Control control, int radio)
        {
            if (control == null) return;
            Action actualizar = () =>
            {
                if (control.Width > radio * 2 && control.Height > radio * 2)
                {
                    using (var ruta = CrearRutaRedondeada(new Rectangle(0, 0, control.Width, control.Height), radio))
                    {
                        var anterior = control.Region;
                        control.Region = new Region(ruta);
                        if (anterior != null) anterior.Dispose();
                    }
                }
            };
            actualizar();
            control.SizeChanged += (s, e) => actualizar();
        }

        public static void CrearBarraAcciones(Form vista, Control panelTabla, params Button[] botones)
        {
            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 54,
                BackColor = Color.White,
                Padding = new Padding(16, 10, 16, 8),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            barra.Paint += (s, e) =>
            {
                using (var pen = new Pen(Borde))
                    e.Graphics.DrawLine(pen, 0, barra.Height - 1, barra.Width, barra.Height - 1);
            };
            foreach (var b in botones)
                if (b != null) barra.Controls.Add(b);

            panelTabla.Dock = DockStyle.Fill;
            vista.Controls.Add(barra);
            panelTabla.BringToFront();
        }

        public static DialogResult AbrirPanelEnModal(
            Form propietario,
            Panel panelContenido,
            string titulo,
            IButtonControl acceptButton = null,
            IButtonControl cancelButton = null)
        {
            if (panelContenido == null) return DialogResult.Cancel;
            var padreOriginal = panelContenido.Parent;
            var dockOriginal = panelContenido.Dock;
            var locOriginal = panelContenido.Location;
            var sizeOriginal = panelContenido.Size;

            using (var modal = new Form())
            {
                modal.Text = titulo;
                modal.StartPosition = FormStartPosition.CenterParent;
                modal.FormBorderStyle = FormBorderStyle.FixedDialog;
                modal.MaximizeBox = false;
                modal.MinimizeBox = false;
                modal.BackColor = Fondo;
                modal.Padding = new Padding(18);
                modal.ClientSize = new Size(Math.Max(sizeOriginal.Width + 36, 540), Math.Max(sizeOriginal.Height + 92, 300));
                modal.KeyPreview = true;

                var header = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.White, Padding = new Padding(14, 0, 14, 0) };
                header.Controls.Add(new Label { Text = titulo, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 11.5F, FontStyle.Bold), ForeColor = Texto });
                header.Paint += (s, e) => { using (var pen = new Pen(Borde)) e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1); };

                panelContenido.Dock = DockStyle.Fill;
                panelContenido.BackColor = Color.White;
                panelContenido.Visible = true;
                modal.Controls.Add(panelContenido);
                modal.Controls.Add(header);
                panelContenido.BringToFront();

                if (acceptButton != null)
                {
                    modal.AcceptButton = acceptButton;
                }

                if (cancelButton != null)
                {
                    modal.CancelButton = cancelButton;
                }
                else
                {
                    var btnCerrarEscape = new Button
                    {
                        Name = "btnCerrarModalEscape",
                        Size = new Size(0, 0),
                        Location = new Point(-100, -100),
                        TabStop = false
                    };
                    btnCerrarEscape.Click += (s, e) =>
                    {
                        modal.DialogResult = DialogResult.Cancel;
                        modal.Close();
                    };
                    modal.Controls.Add(btnCerrarEscape);
                    modal.CancelButton = btnCerrarEscape;
                }

                DialogResult resultado = modal.ShowDialog(propietario);

                modal.Controls.Remove(panelContenido);
                panelContenido.Visible = false;
                panelContenido.Dock = dockOriginal;
                panelContenido.Location = locOriginal;
                panelContenido.Size = sizeOriginal;
                if (padreOriginal != null) padreOriginal.Controls.Add(panelContenido);

                return resultado;
            }
        }
    }

    public class TarjetaPanel : Panel
    {
        public Color Acento { get; set; }
        private bool resaltado;
        public TarjetaPanel() {
            DoubleBuffered = true; BackColor = Color.White; Padding = new Padding(18);
        }
        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            RegistrarHover(e.Control);
        }
        private void RegistrarHover(Control control)
        {
            control.MouseEnter += (s,e) => Resaltar(true);
            control.MouseLeave += (s,e) => Resaltar(ClientRectangle.Contains(PointToClient(Cursor.Position)));
            foreach (Control hijo in control.Controls) RegistrarHover(hijo);
        }
        private void Resaltar(bool valor)
        {
            if (resaltado == valor) return;
            resaltado = valor;
            BackColor = valor ? Color.FromArgb(248,252,251) : Color.White;
            Invalidate();
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Resaltar(true); }
        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e); Resaltar(ClientRectangle.Contains(PointToClient(Cursor.Position)));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var lapiz = new Pen(resaltado ? TemaVisual.Primario : TemaVisual.Borde, 1))
                e.Graphics.DrawRectangle(lapiz, 0, 0, Width - 1, Height - 1);
        }
    }
}
