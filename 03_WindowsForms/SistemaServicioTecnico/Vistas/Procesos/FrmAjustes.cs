using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Procesos
{
    public partial class FrmAjustes : Form
    {
        private readonly OperacionesTallerBLL _tallerBLL = new OperacionesTallerBLL();
        private readonly RefaccionBLL _refaccionBLL = new RefaccionBLL();
        private readonly VentaBLL _ventaBLL = new VentaBLL();
        private readonly bool _esTecnico;
        private readonly bool _esRecepcionista;
        private readonly bool _esAuditor;
        private bool _cargando = false;

        public FrmAjustes() : this(
            AutorizacionBLL.ValidarSesionActiva().IdUsuario,
            AutorizacionBLL.ValidarSesionActiva().Rol)
        {
        }

        public FrmAjustes(int idUsuarioActual) : this(
            idUsuarioActual,
            AutorizacionBLL.ValidarSesionActiva().Rol)
        {
        }

        public FrmAjustes(int idUsuarioActual, string rolActual)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            _esTecnico = AutorizacionBLL.EsRol(AutorizacionBLL.RolTecnico);
            _esRecepcionista = AutorizacionBLL.EsRol(AutorizacionBLL.RolRecepcionista);
            _esAuditor = AutorizacionBLL.EsRol(AutorizacionBLL.RolAuditor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvRefaccionesOrden);
            UiHelpers.ConfigurarGridSoloLectura(dgvKardex);
            UiHelpers.AplicarMaxLengths(
                Tuple.Create(txtCantidad, 6),
                Tuple.Create(txtCantidadAjuste, 7),
                Tuple.Create(txtMotivoAjuste, 300));

            if (_esAuditor)
            {
                btnConsumirRefaccion.Enabled = false;
                cboRefaccion.Enabled = false;
                txtCantidad.ReadOnly = true;
                btnEntregarOrden.Enabled = false;
                btnCancelarOrden.Enabled = false;
                cboMetodoPago.Enabled = false;
                btnAplicarAjuste.Enabled = false;
                cboRefaccionAjuste.Enabled = false;
                txtCantidadAjuste.ReadOnly = true;
                txtMotivoAjuste.ReadOnly = true;
            }
            else if (_esTecnico)
            {
                lblCostoTotal.Visible = false;
                lblSaldoPendiente.Visible = false;
                btnEntregarOrden.Enabled = false;
                btnCancelarOrden.Enabled = false;
                cboMetodoPago.Enabled = false;
                btnAplicarAjuste.Enabled = false;
                cboRefaccionAjuste.Enabled = false;
                txtCantidadAjuste.ReadOnly = true;
                txtMotivoAjuste.ReadOnly = true;
            }
            else if (_esRecepcionista)
            {
                btnAplicarAjuste.Enabled = false;
                cboRefaccionAjuste.Enabled = false;
                txtCantidadAjuste.ReadOnly = true;
                txtMotivoAjuste.ReadOnly = true;
            }

            tpTaller.Text = "Taller y Entregas";
            tpInventario.Text = "Kardex de Almacén";
            pnlInvTop.Visible = false;
            pnlInvGrid.Dock = DockStyle.Fill;
            var barraInv = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = System.Drawing.Color.White,
                Padding = new Padding(12, 9, 12, 8)
            };
            var btnAbrirAjuste = TemaVisual.BotonAccion("+ Ajuste Manual de Inventario");
            btnAbrirAjuste.Enabled = AutorizacionBLL.TieneAlgunRol(AutorizacionBLL.RolAdministrador, AutorizacionBLL.RolSupervisor);
            btnAbrirAjuste.Click += (s, e) =>
            {
                txtCantidadAjuste.Clear();
                txtMotivoAjuste.Clear();
                TemaVisual.AbrirPanelEnModal(this, pnlInvTop, "Ajuste Manual de Inventario", btnAplicarAjuste);
            };
            barraInv.Controls.Add(btnAbrirAjuste);
            tpInventario.Controls.Add(barraInv);
            pnlInvGrid.BringToFront();
        }

        private void FrmAjustes_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(this, AutorizacionBLL.RolesTodos))
                return;

            _cargando = true;
            try
            {
                CargarCatalogos();
                CargarOrdenesActivas();
                CargarKardex();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar módulo de ajustes: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _cargando = false;
            }

            if (cboOrdenActiva.SelectedValue != null && !(cboOrdenActiva.SelectedValue is DataRowView))
            {
                ActualizarDetalleOrden();
            }
        }

        private void CargarCatalogos()
        {
            DataTable dtRef = _refaccionBLL.ObtenerRefacciones();
            if (!dtRef.Columns.Contains("DisplayStock"))
                dtRef.Columns.Add("DisplayStock", typeof(string), "Nombre + ' (Stock: ' + Convert(Existencia, 'System.String') + ')'");

            DataView dvActivas1 = new DataView(dtRef);
            dvActivas1.RowFilter = "Activo = true";

            cboRefaccion.DataSource = dvActivas1;
            cboRefaccion.DisplayMember = "DisplayStock";
            cboRefaccion.ValueMember = "IdRefaccion";

            DataView dvActivas2 = new DataView(dtRef.Copy());
            dvActivas2.RowFilter = "Activo = true";

            cboRefaccionAjuste.DataSource = dvActivas2;
            cboRefaccionAjuste.DisplayMember = "DisplayStock";
            cboRefaccionAjuste.ValueMember = "IdRefaccion";

            if (!_esTecnico)
            {
                cboMetodoPago.DataSource = _ventaBLL.ObtenerMetodosPago();
                cboMetodoPago.DisplayMember = "Nombre";
                cboMetodoPago.ValueMember = "IdMetodoPago";
            }
        }

        private void CargarOrdenesActivas()
        {
            bool prev = _cargando;
            _cargando = true;
            try
            {
                DataTable dtOrdenes = _tallerBLL.ObtenerOrdenesParaTaller();
                cboOrdenActiva.DisplayMember = "DescripcionOrden";
                cboOrdenActiva.ValueMember = "IdOrdenServicio";
                cboOrdenActiva.DataSource = dtOrdenes;

                if (dtOrdenes.Rows.Count == 0)
                {
                    lblCostoTotal.Text = "Costo Total: $0.00";
                    lblSaldoPendiente.Text = "Saldo Pendiente: $0.00";
                    dgvRefaccionesOrden.DataSource = null;
                }
            }
            finally
            {
                _cargando = prev;
            }

            if (!_cargando && cboOrdenActiva.SelectedValue != null && !(cboOrdenActiva.SelectedValue is DataRowView))
            {
                ActualizarDetalleOrden();
            }
        }

        private void cboOrdenActiva_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cargando || cboOrdenActiva.SelectedValue == null || cboOrdenActiva.SelectedValue is DataRowView)
                return;

            ActualizarDetalleOrden();
        }

        private void ActualizarDetalleOrden()
        {
            if (cboOrdenActiva.SelectedValue == null || cboOrdenActiva.SelectedValue is DataRowView)
                return;

            int idOrden = Convert.ToInt32(cboOrdenActiva.SelectedValue);

            if (!_esTecnico)
            {
                decimal costoTotal;
                decimal saldoPendiente;
                int diasGarantia;
                _tallerBLL.ObtenerTotalesOrden(idOrden, out costoTotal, out saldoPendiente, out diasGarantia);
                lblCostoTotal.Text = string.Format("Costo Total: {0:C2}", costoTotal);
                lblSaldoPendiente.Text = string.Format("Saldo Pendiente: {0:C2}", saldoPendiente);
            }

            DataTable dtRefOrd = _tallerBLL.ObtenerRefaccionesOrden(idOrden);
            dgvRefaccionesOrden.DataSource = dtRefOrd;
            if (dgvRefaccionesOrden.Columns["IdOrdenRefaccion"] != null)
                dgvRefaccionesOrden.Columns["IdOrdenRefaccion"].Visible = false;
            if (dgvRefaccionesOrden.Columns["PrecioUnitario"] != null)
                dgvRefaccionesOrden.Columns["PrecioUnitario"].DefaultCellStyle.Format = "C2";
            if (dgvRefaccionesOrden.Columns["Subtotal"] != null)
                dgvRefaccionesOrden.Columns["Subtotal"].DefaultCellStyle.Format = "C2";
            UiHelpers.FormatearColumnasFecha(dgvRefaccionesOrden, "dd/MM/yyyy HH:mm", "FechaConsumo");
        }

        private void CargarKardex()
        {
            dgvKardex.DataSource = _tallerBLL.ObtenerMovimientosInventario();
            UiHelpers.FormatearColumnasFecha(dgvKardex, "dd/MM/yyyy HH:mm", "Fecha");
        }

        private void btnConsumirRefaccion_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnConsumirRefaccion, () =>
            {
                if (_esAuditor) return;
                if (cboOrdenActiva.SelectedValue == null || cboOrdenActiva.SelectedValue is DataRowView ||
                    cboRefaccion.SelectedValue == null || cboRefaccion.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione una orden activa y una refacción.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int cantidad;
                if (!UiHelpers.IntentarParsearEntero(txtCantidad.Text, out cantidad) || cantidad <= 0)
                {
                    MessageBox.Show("Ingrese una cantidad entera válida mayor a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    int idOrden = Convert.ToInt32(cboOrdenActiva.SelectedValue);
                    int idRef = Convert.ToInt32(cboRefaccion.SelectedValue);

                    _tallerBLL.ConsumirRefaccionEnOrden(idOrden, idRef, cantidad);
                    CargarCatalogos();
                    ActualizarDetalleOrden();
                    CargarKardex();
                    txtCantidad.Text = "1";

                    MessageBox.Show("Refacción agregada a la orden y descontada de inventario.", "Consumo Registrado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al consumir refacción: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void btnEntregarOrden_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnEntregarOrden, () =>
            {
                if (_esTecnico || _esAuditor) return;
                if (cboOrdenActiva.SelectedValue == null || cboOrdenActiva.SelectedValue is DataRowView ||
                    cboMetodoPago.SelectedValue == null || cboMetodoPago.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione una orden activa y método de pago.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult confirm = MessageBox.Show(
                    "¿Desea liquidar el saldo pendiente (si existe) y marcar la orden como Entregada?",
                    "Confirmar Entrega",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirm != DialogResult.Yes) return;

                try
                {
                    int idOrden = Convert.ToInt32(cboOrdenActiva.SelectedValue);
                    int idMetodo = Convert.ToInt32(cboMetodoPago.SelectedValue);

                    _tallerBLL.FinalizarYEntregarOrden(idOrden, idMetodo);
                    CargarOrdenesActivas();
                    CargarKardex();

                    MessageBox.Show("Orden liquidada y entregada exitosamente.", "Entrega Completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al finalizar y entregar orden: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void btnCancelarOrden_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnCancelarOrden, () =>
            {
                if (_esTecnico || _esAuditor) return;
                if (cboOrdenActiva.SelectedValue == null || cboOrdenActiva.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione una orden activa para cancelar.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult confirm = MessageBox.Show(
                    "¿Desea cancelar esta orden de servicio? Las refacciones consumidas se reintegrarán al inventario.",
                    "Confirmar Cancelación",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (confirm != DialogResult.Yes) return;

                try
                {
                    int idOrden = Convert.ToInt32(cboOrdenActiva.SelectedValue);
                    _tallerBLL.CancelarOrdenServicio(idOrden, "Cancelación desde módulo de ajustes");
                    CargarCatalogos();
                    CargarOrdenesActivas();
                    CargarKardex();

                    MessageBox.Show("Orden cancelada y refacciones reintegradas al inventario.", "Cancelación Completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al cancelar orden: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void btnAplicarAjuste_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnAplicarAjuste, () =>
            {
                if (_esTecnico || _esRecepcionista || _esAuditor) return;
                if (cboRefaccionAjuste.SelectedValue == null || cboRefaccionAjuste.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione una refacción.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int cantidad;
                if (!UiHelpers.IntentarParsearEntero(txtCantidadAjuste.Text, out cantidad) || cantidad == 0)
                {
                    MessageBox.Show("Ingrese un ajuste entero distinto de cero (ej. 5 o -2).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtMotivoAjuste.Text))
                {
                    MessageBox.Show("El motivo del ajuste es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtMotivoAjuste.Focus();
                    return;
                }

                try
                {
                    int idRef = Convert.ToInt32(cboRefaccionAjuste.SelectedValue);
                    _tallerBLL.AjustarInventario(idRef, cantidad, txtMotivoAjuste.Text);

                    txtCantidadAjuste.Clear();
                    txtMotivoAjuste.Clear();
                    CargarCatalogos();
                    CargarKardex();

                    MessageBox.Show("Ajuste de inventario aplicado y registrado en kardex.", "Ajuste Exitoso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    UiHelpers.CerrarModalConExito(btnAplicarAjuste);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al aplicar ajuste: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }
    }
}
