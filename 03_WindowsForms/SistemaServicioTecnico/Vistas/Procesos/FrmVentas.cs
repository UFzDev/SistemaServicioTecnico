using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;

namespace SistemaServicioTecnico.Vistas.Procesos
{
    public partial class FrmVentas : Form
    {
        private readonly VentaBLL _ventaBLL = new VentaBLL();
        private readonly OrdenServicioBLL _ordenBLL = new OrdenServicioBLL();
        private readonly RefaccionBLL _refaccionBLL = new RefaccionBLL();
        private readonly int _idUsuarioActual;
        private DataTable _dtVentas;
        private Label _lblTotalVenta;
        private Label _lblStockDisponible;

        public FrmVentas() : this(1)
        {
        }

        public FrmVentas(int idUsuarioActual)
        {
            _idUsuarioActual = idUsuarioActual;
            InitializeComponent();
            SistemaServicioTecnico.Vistas.Estilos.TemaVisual.Aplicar(this);
            txtPrecioUnitario.ReadOnly = true;
            txtCantidad.TextChanged += (s, e) => ActualizarTotalEnVivo();

            _lblTotalVenta = new Label
            {
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold),
                ForeColor = SistemaServicioTecnico.Vistas.Estilos.TemaVisual.Primario,
                Location = new System.Drawing.Point(btnRegistrar.Left, btnRegistrar.Top - 26),
                Text = "Total a cobrar: $0.00"
            };
            pnlFormulario.Controls.Add(_lblTotalVenta);
            _lblTotalVenta.BringToFront();

            _lblStockDisponible = new Label
            {
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold),
                ForeColor = SistemaServicioTecnico.Vistas.Estilos.TemaVisual.Texto,
                Location = new System.Drawing.Point(btnRegistrar.Left + 215, btnRegistrar.Top - 24),
                Text = "Stock: -"
            };
            pnlFormulario.Controls.Add(_lblStockDisponible);
            _lblStockDisponible.BringToFront();

            pnlFormulario.Visible = false;
            var btnNuevaVenta = Estilos.TemaVisual.BotonAccion("+ Nueva Venta en Mostrador");
            btnNuevaVenta.Click += (s, e) => { Limpiar(); Estilos.TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Nueva Venta en Mostrador"); };
            Estilos.TemaVisual.CrearBarraAcciones(this, pnlListado, btnNuevaVenta);
        }

        private void ActualizarTotalEnVivo()
        {
            int cant = 0;
            decimal precio = 0m;
            int.TryParse(txtCantidad.Text, out cant);
            decimal.TryParse(txtPrecioUnitario.Text, out precio);
            decimal total = (cant > 0 && precio > 0) ? cant * precio : 0m;
            if (_lblTotalVenta != null)
                _lblTotalVenta.Text = string.Format("Total a cobrar: {0:C2}", total);
        }

        private void FrmVentas_Load(object sender, EventArgs e)
        {
            try
            {
                CargarCombos();
                CargarVentas();
                Limpiar();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar ventas: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarCombos()
        {
            DataTable dtClientes = _ordenBLL.ObtenerClientesCombo();
            cboCliente.DataSource = dtClientes;
            cboCliente.DisplayMember = "NombreCompleto";
            cboCliente.ValueMember = "IdCliente";

            DataTable dtRef = _refaccionBLL.ObtenerRefacciones();
            if (!dtRef.Columns.Contains("DisplayStock"))
                dtRef.Columns.Add("DisplayStock", typeof(string), "Nombre + ' (Stock: ' + Convert(Existencia, 'System.String') + ')'");

            DataView dvActivas = new DataView(dtRef);
            dvActivas.RowFilter = "Activo = true";

            cboRefaccion.DataSource = dvActivas;
            cboRefaccion.DisplayMember = "DisplayStock";
            cboRefaccion.ValueMember = "IdRefaccion";

            DataTable dtMetodos = _ventaBLL.ObtenerMetodosPago();
            cboMetodoPago.DataSource = dtMetodos;
            cboMetodoPago.DisplayMember = "Nombre";
            cboMetodoPago.ValueMember = "IdMetodoPago";
        }

        private void CargarVentas()
        {
            _dtVentas = _ventaBLL.ObtenerVentas();
            dgvVentas.DataSource = _dtVentas;
            if (dgvVentas.Columns["Total"] != null) dgvVentas.Columns["Total"].DefaultCellStyle.Format = "C2";
            if (dgvVentas.Columns["MetodoPago"] != null) dgvVentas.Columns["MetodoPago"].HeaderText = "Método Pago";
        }

        private void cboRefaccion_SelectedIndexChanged(object sender, EventArgs e)
        {
            DataRowView drv = cboRefaccion.SelectedItem as DataRowView;
            if (drv != null && drv.Row["PrecioVenta"] != DBNull.Value)
            {
                txtPrecioUnitario.Text = Convert.ToDecimal(drv.Row["PrecioVenta"]).ToString("0.00");
                int existencia = drv.Row["Existencia"] != DBNull.Value ? Convert.ToInt32(drv.Row["Existencia"]) : 0;
                int minimo = drv.Row["StockMinimo"] != DBNull.Value ? Convert.ToInt32(drv.Row["StockMinimo"]) : 0;
                if (_lblStockDisponible != null)
                {
                    _lblStockDisponible.Text = string.Format("Stock: {0} pzas", existencia);
                    _lblStockDisponible.ForeColor = existencia <= minimo
                        ? System.Drawing.Color.FromArgb(185, 48, 60)
                        : SistemaServicioTecnico.Vistas.Estilos.TemaVisual.Primario;
                }
                ActualizarTotalEnVivo();
            }
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            if (_dtVentas == null) return;
            string filtro = txtBuscar.Text.Trim().Replace("'", "''");
            _dtVentas.DefaultView.RowFilter = string.IsNullOrEmpty(filtro)
                ? ""
                : string.Format("Folio LIKE '%{0}%' OR Cliente LIKE '%{0}%' OR Refaccion LIKE '%{0}%'", filtro);
        }

        private void Limpiar()
        {
            txtFolio.Text = _ventaBLL.ObtenerSiguienteFolio();
            txtCantidad.Text = "1";
            txtObservaciones.Clear();
            ActualizarTotalEnVivo();
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            Limpiar();
        }

        private void btnRegistrar_Click(object sender, EventArgs e)
        {
            if (cboCliente.SelectedValue == null || cboRefaccion.SelectedValue == null || cboMetodoPago.SelectedValue == null)
            {
                MessageBox.Show("Seleccione cliente, refacción y método de pago.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int cantidad = 0;
            decimal precio = 0;
            if (!int.TryParse(txtCantidad.Text, out cantidad) || cantidad <= 0)
            {
                MessageBox.Show("La cantidad debe ser mayor a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            decimal.TryParse(txtPrecioUnitario.Text, out precio);
            decimal total = cantidad * precio;

            try
            {
                int idCliente = Convert.ToInt32(cboCliente.SelectedValue);
                int idRefaccion = Convert.ToInt32(cboRefaccion.SelectedValue);
                int idMetodo = Convert.ToInt32(cboMetodoPago.SelectedValue);
                string folioMostrado = txtFolio.Text;

                _ventaBLL.RegistrarVenta(idCliente, _idUsuarioActual, idRefaccion, cantidad, idMetodo);

                CargarCombos();
                CargarVentas();
                Limpiar();

                MessageBox.Show(
                    string.Format("Venta [{0}] registrada por un total de {1:C2} en SQL Server.", folioMostrado, total),
                    "Venta Confirmada",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al registrar venta: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
