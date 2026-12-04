using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Procesos
{
    public class FrmRecepcionRapida : Form
    {
        private readonly ClienteBLL _clienteBLL = new ClienteBLL();
        private readonly OrdenServicioBLL _ordenBLL = new OrdenServicioBLL();
        private readonly int _idUsuarioActual;

        private TextBox txtNombre, txtApellidos, txtTelefono, txtCorreo;
        private ComboBox cboTipoEquipo, cboMarca, cboServicio;
        private TextBox txtModelo, txtSerie, txtPresupuesto, txtFalla;
        private DateTimePicker dtpPrometida;
        private Button btnGuardar, btnCancelar;

        public FrmRecepcionRapida(int idUsuarioActual)
        {
            _idUsuarioActual = idUsuarioActual;
            ConstruirUI();
            TemaVisual.Aplicar(this);
            Load += FrmRecepcionRapida_Load;
        }

        private void ConstruirUI()
        {
            Text = "Recepción Rápida (Cliente + Equipo + Orden)";
            Size = new Size(740, 520);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var grpCli = new GroupBox { Text = "1. Datos del Cliente", Location = new Point(16, 12), Size = new Size(692, 110) };
            txtNombre = Campo(grpCli, "Nombre *", 14, 24, 155);
            txtApellidos = Campo(grpCli, "Apellidos", 180, 24, 165);
            txtTelefono = Campo(grpCli, "Teléfono", 356, 24, 145);
            txtCorreo = Campo(grpCli, "Correo", 512, 24, 165);

            var grpEq = new GroupBox { Text = "2. Datos del Equipo", Location = new Point(16, 132), Size = new Size(692, 110) };
            cboTipoEquipo = Combo(grpEq, "Tipo de Equipo *", 14, 24, 155);
            cboMarca = Combo(grpEq, "Marca *", 180, 24, 155);
            txtModelo = Campo(grpEq, "Modelo *", 346, 24, 175);
            txtSerie = Campo(grpEq, "Núm. Serie", 532, 24, 145);

            var grpOrd = new GroupBox { Text = "3. Orden de Servicio", Location = new Point(16, 252), Size = new Size(692, 165) };
            cboServicio = Combo(grpOrd, "Servicio Inicial", 14, 24, 260);
            txtPresupuesto = Campo(grpOrd, "Presupuesto", 286, 24, 120);
            txtPresupuesto.Text = "0.00";
            grpOrd.Controls.Add(new Label { Text = "Fecha Prometida", Location = new Point(418, 24), AutoSize = true });
            dtpPrometida = new DateTimePicker { Location = new Point(418, 44), Size = new Size(258, 25), Format = DateTimePickerFormat.Short, Value = DateTime.Now.AddDays(2) };
            grpOrd.Controls.Add(dtpPrometida);

            grpOrd.Controls.Add(new Label { Text = "Falla Reportada *", Location = new Point(14, 80), AutoSize = true });
            txtFalla = new TextBox { Location = new Point(14, 100), Size = new Size(662, 48), Multiline = true };
            grpOrd.Controls.Add(txtFalla);

            btnGuardar = new Button { Name = "btnGuardarRecepcion", Text = "Registrar Recepción Completa", Location = new Point(386, 430), Size = new Size(210, 36) };
            btnCancelar = new Button { Name = "btnCancelarRecepcion", Text = "Cancelar", Location = new Point(606, 430), Size = new Size(102, 36) };
            btnGuardar.Click += BtnGuardar_Click;
            btnCancelar.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { grpCli, grpEq, grpOrd, btnGuardar, btnCancelar });
        }

        private static TextBox Campo(Control padre, string etiqueta, int x, int y, int ancho)
        {
            padre.Controls.Add(new Label { Text = etiqueta, Location = new Point(x, y), AutoSize = true });
            var tb = new TextBox { Location = new Point(x, y + 20), Size = new Size(ancho, 25) };
            padre.Controls.Add(tb);
            return tb;
        }

        private static ComboBox Combo(Control padre, string etiqueta, int x, int y, int ancho)
        {
            padre.Controls.Add(new Label { Text = etiqueta, Location = new Point(x, y), AutoSize = true });
            var cb = new ComboBox { Location = new Point(x, y + 20), Size = new Size(ancho, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            padre.Controls.Add(cb);
            return cb;
        }

        private void FrmRecepcionRapida_Load(object sender, EventArgs e)
        {
            cboTipoEquipo.DataSource = _clienteBLL.ObtenerTiposEquipo();
            cboTipoEquipo.DisplayMember = "Nombre";
            cboTipoEquipo.ValueMember = "IdTipoEquipo";

            cboMarca.DataSource = _clienteBLL.ObtenerMarcas();
            cboMarca.DisplayMember = "Nombre";
            cboMarca.ValueMember = "IdMarca";

            cboServicio.DataSource = _ordenBLL.ObtenerServiciosRapidos();
            cboServicio.DisplayMember = "Nombre";
            cboServicio.ValueMember = "IdServicio";
            cboServicio.SelectedIndexChanged += (s, ev) =>
            {
                var drv = cboServicio.SelectedItem as DataRowView;
                if (drv != null && drv.Row["PrecioBase"] != DBNull.Value)
                    txtPresupuesto.Text = Convert.ToDecimal(drv.Row["PrecioBase"]).ToString("0.00");
            };
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(txtModelo.Text) || string.IsNullOrWhiteSpace(txtFalla.Text))
            {
                MessageBox.Show("Nombre del cliente, modelo del equipo y falla reportada son obligatorios.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int idCliente = _clienteBLL.GuardarCliente(0, txtNombre.Text, txtApellidos.Text, txtTelefono.Text, txtCorreo.Text, "", true);
                int idEquipo = _clienteBLL.GuardarEquipo(0, idCliente, Convert.ToInt32(cboTipoEquipo.SelectedValue), Convert.ToInt32(cboMarca.SelectedValue), txtModelo.Text, txtSerie.Text, "", true);

                decimal presupuesto = 0m;
                decimal.TryParse(txtPresupuesto.Text, out presupuesto);
                int idServicio = (cboServicio.SelectedValue != null && !(cboServicio.SelectedValue is DataRowView)) ? Convert.ToInt32(cboServicio.SelectedValue) : 0;
                string folio = _ordenBLL.ObtenerSiguienteFolio();

                _ordenBLL.RegistrarOrden(folio, idCliente, idEquipo, _idUsuarioActual, txtFalla.Text, "", presupuesto, dtpPrometida.Value, idServicio);

                MessageBox.Show("Recepción completa registrada con folio: " + folio, "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al registrar recepción: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
