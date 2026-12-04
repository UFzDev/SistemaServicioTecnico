using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Procesos
{
    public class FrmGestionOrden : Form
    {
        private readonly OperacionesTallerBLL _tallerBLL = new OperacionesTallerBLL();
        private readonly RefaccionBLL _refaccionBLL = new RefaccionBLL();
        private readonly VentaBLL _ventaBLL = new VentaBLL();
        private readonly int _idOrden;
        private readonly string _folio;
        private readonly int _idUsuario;
        private readonly string _rol;

        private Label lblCosto, lblSaldo;
        private ComboBox cboRefaccion, cboMetodoPago;
        private TextBox txtCantidad;
        private DataGridView dgvPiezas;
        private Button btnAgregarPieza, btnEntregar, btnCancelarOrden;

        public FrmGestionOrden(int idOrdenServicio, string folio, int idUsuarioActual, string rolActual)
        {
            _idOrden = idOrdenServicio;
            _folio = folio;
            _idUsuario = idUsuarioActual;
            _rol = rolActual;
            ConstruirUI();
            TemaVisual.Aplicar(this);
            AplicarPermisos();
            Load += FrmGestionOrden_Load;
        }

        private void ConstruirUI()
        {
            Text = "Piezas y Cierre de Orden · " + _folio;
            Size = new Size(760, 520);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = TemaVisual.Fondo;

            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(18, 0, 18, 0) };
            var lblTitulo = new Label { Text = "Orden " + _folio, Location = new Point(18, 16), AutoSize = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold) };
            lblCosto = new Label { Text = "Costo Total: $0.00", Location = new Point(340, 18), AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            lblSaldo = new Label { Text = "Saldo Pendiente: $0.00", Location = new Point(535, 18), AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            pnlHeader.Controls.AddRange(new Control[] { lblTitulo, lblCosto, lblSaldo });

            var pnlPiezas = new GroupBox { Text = "1. Agregar Refacción a la Orden", Location = new Point(16, 68), Size = new Size(712, 74) };
            cboRefaccion = new ComboBox { Location = new Point(14, 30), Size = new Size(370, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            pnlPiezas.Controls.Add(new Label { Text = "Cant.", Location = new Point(396, 12), AutoSize = true });
            txtCantidad = new TextBox { Location = new Point(396, 30), Size = new Size(64, 26), Text = "1" };
            btnAgregarPieza = new Button { Name = "btnAgregarPieza", Text = "+ Agregar Pieza", Location = new Point(474, 28), Size = new Size(220, 30) };
            btnAgregarPieza.Click += BtnAgregarPieza_Click;
            pnlPiezas.Controls.AddRange(new Control[] { cboRefaccion, txtCantidad, btnAgregarPieza });

            dgvPiezas = new DataGridView
            {
                Location = new Point(16, 152),
                Size = new Size(712, 232),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            var pnlCierre = new GroupBox { Text = "2. Cierre de Orden", Location = new Point(16, 394), Size = new Size(712, 74) };
            pnlCierre.Controls.Add(new Label { Text = "Método de Pago", Location = new Point(14, 14), AutoSize = true });
            cboMetodoPago = new ComboBox { Location = new Point(14, 34), Size = new Size(210, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            btnEntregar = new Button { Name = "btnEntregarGestion", Text = "Cobrar y Entregar", Location = new Point(242, 30), Size = new Size(220, 32) };
            btnCancelarOrden = new Button { Name = "btnCancelarGestion", Text = "Cancelar Orden", Location = new Point(476, 30), Size = new Size(218, 32) };
            btnEntregar.Click += BtnEntregar_Click;
            btnCancelarOrden.Click += BtnCancelarOrden_Click;
            pnlCierre.Controls.AddRange(new Control[] { cboMetodoPago, btnEntregar, btnCancelarOrden });

            Controls.AddRange(new Control[] { pnlHeader, pnlPiezas, dgvPiezas, pnlCierre });
        }

        private void AplicarPermisos()
        {
            if (_rol == "Tecnico")
            {
                cboMetodoPago.Enabled = false;
                btnEntregar.Enabled = false;
                btnCancelarOrden.Enabled = false;
            }
        }

        private void FrmGestionOrden_Load(object sender, EventArgs e)
        {
            CargarCatalogos();
            ActualizarDatosOrden();
        }

        private void CargarCatalogos()
        {
            DataTable dtRef = _refaccionBLL.ObtenerRefacciones();
            if (!dtRef.Columns.Contains("DisplayStock"))
                dtRef.Columns.Add("DisplayStock", typeof(string), "Nombre + ' (Stock: ' + Convert(Existencia, 'System.String') + ')'");
            var dv = new DataView(dtRef) { RowFilter = "Activo = true" };
            cboRefaccion.DataSource = dv;
            cboRefaccion.DisplayMember = "DisplayStock";
            cboRefaccion.ValueMember = "IdRefaccion";

            cboMetodoPago.DataSource = _ventaBLL.ObtenerMetodosPago();
            cboMetodoPago.DisplayMember = "Nombre";
            cboMetodoPago.ValueMember = "IdMetodoPago";
        }

        private void ActualizarDatosOrden()
        {
            decimal costo, saldo;
            int garantia;
            _tallerBLL.ObtenerTotalesOrden(_idOrden, out costo, out saldo, out garantia);
            lblCosto.Text = string.Format("Costo Total: {0:C2}", costo);
            lblSaldo.Text = string.Format("Saldo Pendiente: {0:C2}", saldo);

            dgvPiezas.DataSource = _tallerBLL.ObtenerRefaccionesOrden(_idOrden);
            if (dgvPiezas.Columns["IdOrdenRefaccion"] != null) dgvPiezas.Columns["IdOrdenRefaccion"].Visible = false;
            if (dgvPiezas.Columns["PrecioUnitario"] != null) dgvPiezas.Columns["PrecioUnitario"].DefaultCellStyle.Format = "C2";
            if (dgvPiezas.Columns["Subtotal"] != null) dgvPiezas.Columns["Subtotal"].DefaultCellStyle.Format = "C2";
        }

        private void BtnAgregarPieza_Click(object sender, EventArgs e)
        {
            int cant;
            if (cboRefaccion.SelectedValue == null || !int.TryParse(txtCantidad.Text, out cant) || cant <= 0)
            {
                MessageBox.Show("Seleccione una refacción y una cantidad válida.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                _tallerBLL.ConsumirRefaccionEnOrden(_idOrden, Convert.ToInt32(cboRefaccion.SelectedValue), cant);
                CargarCatalogos();
                ActualizarDatosOrden();
                txtCantidad.Text = "1";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al agregar pieza: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnEntregar_Click(object sender, EventArgs e)
        {
            if (cboMetodoPago.SelectedValue == null) return;
            if (MessageBox.Show("¿Liquidar saldo pendiente y marcar como Entregada?", "Confirmar Entrega", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                _tallerBLL.FinalizarYEntregarOrden(_idOrden, _idUsuario, Convert.ToInt32(cboMetodoPago.SelectedValue));
                MessageBox.Show("Orden liquidada y entregada.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al entregar orden: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnCancelarOrden_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("¿Cancelar la orden y reintegrar refacciones al inventario?", "Confirmar Cancelación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                _tallerBLL.CancelarOrdenServicio(_idOrden, _idUsuario, "Cancelación desde gestión de orden");
                MessageBox.Show("Orden cancelada y stock reintegrado.", "Cancelación Completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cancelar orden: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
