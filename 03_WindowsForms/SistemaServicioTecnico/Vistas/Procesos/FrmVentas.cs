using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Procesos
{
    public partial class FrmVentas : Form
    {
        private readonly VentaBLL _ventaBLL = new VentaBLL();
        private readonly OrdenServicioBLL _ordenBLL = new OrdenServicioBLL();
        private readonly RefaccionBLL _refaccionBLL = new RefaccionBLL();
        private readonly bool _esAuditor;
        private DataTable _dtVentas;
        private Label _lblTotalVenta;
        private Label _lblStockDisponible;
        private Button _btnNuevaVenta;

        public FrmVentas() : this(AutorizacionBLL.ValidarSesionActiva().IdUsuario)
        {
        }

        public FrmVentas(int idUsuarioActual)
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor);

            _esAuditor = AutorizacionBLL.EsRol(AutorizacionBLL.RolAuditor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvVentas);
            UiHelpers.AplicarMaxLengths(
                Tuple.Create(txtCantidad, 6),
                Tuple.Create(txtObservaciones, 500),
                Tuple.Create(txtBuscar, 100));

            txtPrecioUnitario.ReadOnly = true;
            txtCantidad.TextChanged += (s, e) => ActualizarTotalEnVivo();

            _lblTotalVenta = new Label
            {
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold),
                ForeColor = TemaVisual.Primario,
                Location = new System.Drawing.Point(btnRegistrar.Left, btnRegistrar.Top - 26),
                Text = "Total a cobrar: $0.00"
            };
            pnlFormulario.Controls.Add(_lblTotalVenta);
            _lblTotalVenta.BringToFront();

            _lblStockDisponible = new Label
            {
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold),
                ForeColor = TemaVisual.Texto,
                Location = new System.Drawing.Point(btnRegistrar.Left + 215, btnRegistrar.Top - 24),
                Text = "Stock: -"
            };
            pnlFormulario.Controls.Add(_lblStockDisponible);
            _lblStockDisponible.BringToFront();

            pnlFormulario.Visible = false;
            _btnNuevaVenta = TemaVisual.BotonAccion("+ Nueva Venta en Mostrador");
            _btnNuevaVenta.Enabled = !_esAuditor;
            btnRegistrar.Enabled = !_esAuditor;
            btnLimpiar.Enabled = !_esAuditor;

            _btnNuevaVenta.Click += (s, e) =>
            {
                if (_esAuditor) return;
                CargarCombos();
                Limpiar();
                TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Nueva Venta en Mostrador", btnRegistrar);
            };
            TemaVisual.CrearBarraAcciones(this, pnlListado, _btnNuevaVenta);
        }

        private void ActualizarTotalEnVivo()
        {
            int cant;
            decimal precio;
            if (!UiHelpers.IntentarParsearEntero(txtCantidad.Text, out cant)) cant = 0;
            if (!UiHelpers.IntentarParsearDecimal(txtPrecioUnitario.Text, out precio)) precio = 0m;
            decimal total = (cant > 0 && precio > 0) ? cant * precio : 0m;
            if (_lblTotalVenta != null)
                _lblTotalVenta.Text = string.Format("Total a cobrar: {0:C2}", total);
        }

        private void FrmVentas_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(
                this,
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista,
                AutorizacionBLL.RolAuditor))
            {
                return;
            }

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

            ActualizarVistaRefaccionSeleccionada();
        }

        private void CargarVentas()
        {
            _dtVentas = _ventaBLL.ObtenerVentas();
            dgvVentas.DataSource = _dtVentas;
            if (dgvVentas.Columns["IdVentaRefaccion"] != null) dgvVentas.Columns["IdVentaRefaccion"].Visible = false;
            if (dgvVentas.Columns["Total"] != null) dgvVentas.Columns["Total"].DefaultCellStyle.Format = "C2";
            if (dgvVentas.Columns["MetodoPago"] != null) dgvVentas.Columns["MetodoPago"].HeaderText = "Método Pago";
            UiHelpers.FormatearColumnasFecha(dgvVentas, "dd/MM/yyyy HH:mm", "Fecha");
            txtBuscar_TextChanged(null, EventArgs.Empty);
        }

        private void cboRefaccion_SelectedIndexChanged(object sender, EventArgs e)
        {
            ActualizarVistaRefaccionSeleccionada();
        }

        private void ActualizarVistaRefaccionSeleccionada()
        {
            DataRowView drv = cboRefaccion.SelectedItem as DataRowView;
            if (drv != null && drv.Row["PrecioVenta"] != DBNull.Value)
            {
                decimal precio = Convert.ToDecimal(drv.Row["PrecioVenta"]);
                txtPrecioUnitario.Text = UiHelpers.FormatearDecimalInvariante(precio);
                int existencia = drv.Row["Existencia"] != DBNull.Value ? Convert.ToInt32(drv.Row["Existencia"]) : 0;
                int minimo = drv.Row["StockMinimo"] != DBNull.Value ? Convert.ToInt32(drv.Row["StockMinimo"]) : 0;
                if (_lblStockDisponible != null)
                {
                    _lblStockDisponible.Text = precio <= 0m
                        ? string.Format("Stock: {0} pzas (Sin precio venta)", existencia)
                        : string.Format("Stock: {0} pzas", existencia);
                    _lblStockDisponible.ForeColor = (existencia <= minimo || precio <= 0m)
                        ? System.Drawing.Color.FromArgb(185, 48, 60)
                        : TemaVisual.Primario;
                }
                ActualizarTotalEnVivo();
            }
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            if (_dtVentas == null) return;
            string filtro = UiHelpers.EscaparLikeRowFilter(txtBuscar.Text.Trim());
            _dtVentas.DefaultView.RowFilter = string.IsNullOrEmpty(filtro)
                ? ""
                : string.Format("Folio LIKE '%{0}%' OR Cliente LIKE '%{0}%' OR Refaccion LIKE '%{0}%'", filtro);
        }

        private void Limpiar()
        {
            txtFolio.Text = "(Se generará al confirmar)";
            txtCantidad.Text = "1";
            txtObservaciones.Clear();
            ActualizarVistaRefaccionSeleccionada();
            ActualizarTotalEnVivo();
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            Limpiar();
        }

        private void btnRegistrar_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnRegistrar, () =>
            {
                if (_esAuditor) return;
                if (cboCliente.SelectedValue == null || cboCliente.SelectedValue is DataRowView ||
                    cboRefaccion.SelectedValue == null || cboRefaccion.SelectedValue is DataRowView ||
                    cboMetodoPago.SelectedValue == null || cboMetodoPago.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione cliente, refacción y método de pago.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int cantidad;
                if (!UiHelpers.IntentarParsearEntero(txtCantidad.Text, out cantidad) || cantidad <= 0)
                {
                    MessageBox.Show("La cantidad debe ser un entero mayor a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCantidad.Focus();
                    return;
                }

                decimal precio;
                if (!UiHelpers.IntentarParsearDecimal(txtPrecioUnitario.Text, out precio) || precio <= 0m)
                {
                    MessageBox.Show("La refacción seleccionada no tiene un precio de venta válido mayor a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                decimal total = cantidad * precio;

                try
                {
                    int idCliente = Convert.ToInt32(cboCliente.SelectedValue);
                    int idRefaccion = Convert.ToInt32(cboRefaccion.SelectedValue);
                    int idMetodo = Convert.ToInt32(cboMetodoPago.SelectedValue);

                    string folioGenerado;
                    _ventaBLL.RegistrarVenta(idCliente, idRefaccion, cantidad, idMetodo, txtObservaciones.Text, out folioGenerado);
                    txtFolio.Text = folioGenerado;

                    CargarCombos();
                    CargarVentas();

                    MessageBox.Show(
                        string.Format("Venta [{0}] registrada por un total de {1:C2}.", folioGenerado, total),
                        "Venta Confirmada",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    Limpiar();
                    UiHelpers.CerrarModalConExito(btnRegistrar);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al registrar venta: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }
    }
}
