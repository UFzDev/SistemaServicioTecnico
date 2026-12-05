using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Procesos
{
    public class FrmGestionOrden : Form
    {
        private readonly OperacionesTallerBLL _tallerBLL = new OperacionesTallerBLL();
        private readonly OrdenServicioBLL _ordenBLL = new OrdenServicioBLL();
        private readonly RefaccionBLL _refaccionBLL = new RefaccionBLL();
        private readonly VentaBLL _ventaBLL = new VentaBLL();

        private readonly int _idOrden;
        private readonly string _folio;
        private readonly bool _esTecnico;
        private readonly bool _esAuditor;

        private bool _esFinal = false;
        private bool _huboCambios = false;
        private decimal _saldoActual = 0m;

        private Label lblTitulo, lblEstadoBanner, lblCosto, lblSaldo;
        private GroupBox grpTecnico, grpServicios, grpPiezas, grpCobroCierre;
        private ComboBox cboTecnico, cboServicio, cboRefaccion, cboMetodoPago;
        private TextBox txtDescripcionServicio, txtCantidad, txtAnticipo, txtReferenciaAnticipo;
        private DataGridView dgvServicios, dgvPiezas;
        private Button btnAsignarTecnico, btnAgregarServicio, btnCompletarServicio, btnCancelarServicio;
        private Button btnAgregarPieza, btnQuitarPieza, btnRegistrarAnticipo, btnEntregar, btnCancelarOrden, btnCerrar;

        public FrmGestionOrden(int idOrdenServicio, string folio, int idUsuarioActual, string rolActual)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            _idOrden = idOrdenServicio;
            _folio = folio;
            _esTecnico = AutorizacionBLL.EsRol(AutorizacionBLL.RolTecnico);
            _esAuditor = AutorizacionBLL.EsRol(AutorizacionBLL.RolAuditor);

            ConstruirUI();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvServicios);
            UiHelpers.ConfigurarGridSoloLectura(dgvPiezas);
            AplicarPermisosIniciales();
            Load += FrmGestionOrden_Load;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_huboCambios && DialogResult != DialogResult.OK)
            {
                DialogResult = DialogResult.OK;
            }
            base.OnFormClosing(e);
        }

        private void ConstruirUI()
        {
            Text = "Gestión Integral de Orden · " + _folio;
            ClientSize = new Size(920, _esTecnico ? 580 : 695);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = TemaVisual.Fondo;

            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White, Padding = new Padding(16, 8, 16, 8) };
            lblTitulo = new Label { Text = "Orden " + _folio, Location = new Point(16, 10), AutoSize = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold) };
            lblEstadoBanner = new Label { Text = "Estado: Cargando...", Location = new Point(16, 36), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = TemaVisual.Primario };
            lblCosto = new Label { Text = "Costo Total: $0.00", Location = new Point(520, 12), AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            lblSaldo = new Label { Text = "Saldo Pendiente: $0.00", Location = new Point(710, 12), AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            pnlHeader.Controls.AddRange(new Control[] { lblTitulo, lblEstadoBanner, lblCosto, lblSaldo });

            int y = 74;

            // 1. Técnico responsable
            grpTecnico = new GroupBox { Text = "1. Técnico Responsable", Location = new Point(16, y), Size = new Size(888, 62) };
            cboTecnico = new ComboBox { Location = new Point(14, 24), Size = new Size(460, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            btnAsignarTecnico = new Button { Name = "btnAsignarTecnico", Text = "Asignar Técnico", Location = new Point(490, 22), Size = new Size(180, 30) };
            btnAsignarTecnico.Click += BtnAsignarTecnico_Click;
            grpTecnico.Controls.AddRange(new Control[] { cboTecnico, btnAsignarTecnico });

            if (!_esTecnico)
            {
                y += 70;
            }
            else
            {
                grpTecnico.Visible = false;
            }

            // 2. Servicios de la orden
            grpServicios = new GroupBox { Text = "Servicios de la Orden", Location = new Point(16, y), Size = new Size(888, 210) };
            cboServicio = new ComboBox { Location = new Point(14, 26), Size = new Size(290, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            txtDescripcionServicio = new TextBox { Location = new Point(316, 26), Size = new Size(340, 26), MaxLength = 600 };
            grpServicios.Controls.Add(new Label { Text = "Trabajo / nota (opcional):", Location = new Point(316, 10), AutoSize = true, Font = new Font("Segoe UI", 8F) });
            btnAgregarServicio = new Button { Name = "btnAgregarServicio", Text = "+ Agregar Servicio", Location = new Point(668, 24), Size = new Size(204, 30) };
            btnAgregarServicio.Click += BtnAgregarServicio_Click;

            dgvServicios = new DataGridView { Location = new Point(14, 62), Size = new Size(694, 134), AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            btnCompletarServicio = new Button { Name = "btnCompletarServicio", Text = "Marcar Completada", Location = new Point(720, 62), Size = new Size(152, 34) };
            btnCancelarServicio = new Button { Name = "btnCancelarServicio", Text = "Cancelar Servicio", Location = new Point(720, 104), Size = new Size(152, 34) };
            btnCompletarServicio.Click += (s, e) => ActualizarEstadoServicioSeleccionado("Completada");
            btnCancelarServicio.Click += (s, e) => ActualizarEstadoServicioSeleccionado("Cancelada");
            grpServicios.Controls.AddRange(new Control[] { cboServicio, txtDescripcionServicio, btnAgregarServicio, dgvServicios, btnCompletarServicio, btnCancelarServicio });
            y += 218;

            // 3. Refacciones consumidas
            grpPiezas = new GroupBox { Text = "Refacciones Consumidas", Location = new Point(16, y), Size = new Size(888, 210) };
            cboRefaccion = new ComboBox { Location = new Point(14, 26), Size = new Size(420, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            grpPiezas.Controls.Add(new Label { Text = "Cant.", Location = new Point(446, 10), AutoSize = true, Font = new Font("Segoe UI", 8F) });
            txtCantidad = new TextBox { Location = new Point(446, 26), Size = new Size(66, 26), Text = "1", MaxLength = 6 };
            btnAgregarPieza = new Button { Name = "btnAgregarPieza", Text = "+ Agregar Pieza", Location = new Point(524, 24), Size = new Size(184, 30) };
            btnQuitarPieza = new Button { Name = "btnEliminarPieza", Text = "Quitar Seleccionada", Location = new Point(720, 62), Size = new Size(152, 34) };
            btnAgregarPieza.Click += BtnAgregarPieza_Click;
            btnQuitarPieza.Click += BtnQuitarPieza_Click;

            dgvPiezas = new DataGridView { Location = new Point(14, 62), Size = new Size(694, 134), AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            grpPiezas.Controls.AddRange(new Control[] { cboRefaccion, txtCantidad, btnAgregarPieza, dgvPiezas, btnQuitarPieza });
            y += 218;

            // 4. Cobro de anticipos y cierre
            grpCobroCierre = new GroupBox { Text = "Anticipos, Liquidación y Cierre", Location = new Point(16, y), Size = new Size(888, 114) };
            grpCobroCierre.Controls.Add(new Label { Text = "Método de Pago", Location = new Point(14, 20), AutoSize = true });
            cboMetodoPago = new ComboBox { Location = new Point(14, 40), Size = new Size(200, 26), DropDownStyle = ComboBoxStyle.DropDownList };

            grpCobroCierre.Controls.Add(new Label { Text = "Anticipo ($)", Location = new Point(226, 20), AutoSize = true });
            txtAnticipo = new TextBox { Location = new Point(226, 40), Size = new Size(100, 26), Text = "0.00", MaxLength = 18 };

            grpCobroCierre.Controls.Add(new Label { Text = "Referencia (opcional)", Location = new Point(338, 20), AutoSize = true });
            txtReferenciaAnticipo = new TextBox { Location = new Point(338, 40), Size = new Size(170, 26), MaxLength = 120 };

            btnRegistrarAnticipo = new Button { Name = "btnRegistrarAnticipo", Text = "Registrar Anticipo", Location = new Point(520, 36), Size = new Size(165, 32) };
            btnEntregar = new Button { Name = "btnEntregarGestion", Text = "Cobrar y Entregar", Location = new Point(698, 24), Size = new Size(174, 34) };
            btnCancelarOrden = new Button { Name = "btnEliminarOrdenGestion", Text = "Cancelar Orden", Location = new Point(698, 66), Size = new Size(174, 34) };

            btnRegistrarAnticipo.Click += BtnRegistrarAnticipo_Click;
            btnEntregar.Click += BtnEntregar_Click;
            btnCancelarOrden.Click += BtnCancelarOrden_Click;

            grpCobroCierre.Controls.AddRange(new Control[]
            {
                cboMetodoPago, txtAnticipo, txtReferenciaAnticipo,
                btnRegistrarAnticipo, btnEntregar, btnCancelarOrden
            });

            btnCerrar = new Button { Name = "btnCancelarCerrar", Text = "Cerrar", Location = new Point(794, _esTecnico ? y + 10 : y + 124), Size = new Size(110, 32) };
            btnCerrar.Click += (s, e) =>
            {
                DialogResult = _huboCambios ? DialogResult.OK : DialogResult.Cancel;
                Close();
            };

            if (_esTecnico)
            {
                lblCosto.Visible = false;
                lblSaldo.Visible = false;
                grpCobroCierre.Visible = false;
            }

            Controls.AddRange(new Control[] { pnlHeader, grpTecnico, grpServicios, grpPiezas, grpCobroCierre, btnCerrar });
            CancelButton = btnCerrar;
        }

        private void AplicarPermisosIniciales()
        {
            if (_esTecnico)
            {
                grpTecnico.Enabled = false;
                grpCobroCierre.Enabled = false;
            }
            else if (_esAuditor)
            {
                BloquearMutaciones(true);
            }
        }

        private void BloquearMutaciones(bool bloquear)
        {
            bool habilitar = !bloquear;
            if (!_esTecnico && !_esAuditor)
            {
                cboTecnico.Enabled = habilitar;
                btnAsignarTecnico.Enabled = habilitar;
                cboMetodoPago.Enabled = habilitar;
                txtAnticipo.ReadOnly = !habilitar;
                txtReferenciaAnticipo.ReadOnly = !habilitar;
                btnRegistrarAnticipo.Enabled = habilitar;
                btnEntregar.Enabled = habilitar;
                btnCancelarOrden.Enabled = habilitar;
            }

            bool puedeEditarTaller = habilitar && !_esAuditor;
            cboServicio.Enabled = puedeEditarTaller;
            txtDescripcionServicio.ReadOnly = !puedeEditarTaller;
            btnAgregarServicio.Enabled = puedeEditarTaller;
            btnCompletarServicio.Enabled = puedeEditarTaller;
            btnCancelarServicio.Enabled = puedeEditarTaller;

            cboRefaccion.Enabled = puedeEditarTaller;
            txtCantidad.ReadOnly = !puedeEditarTaller;
            btnAgregarPieza.Enabled = puedeEditarTaller;
            btnQuitarPieza.Enabled = puedeEditarTaller;
        }

        private void FrmGestionOrden_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(this, AutorizacionBLL.RolesTodos))
                return;

            try
            {
                CargarCatalogos();
                ActualizarDatosOrden();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar detalle de orden: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarCatalogos()
        {
            if (!_esTecnico)
            {
                DataTable dtTecnicos = _ordenBLL.ObtenerTecnicosActivos();
                cboTecnico.DataSource = dtTecnicos;
                cboTecnico.DisplayMember = "Tecnico";
                cboTecnico.ValueMember = "IdEmpleado";

                cboMetodoPago.DataSource = _ventaBLL.ObtenerMetodosPago();
                cboMetodoPago.DisplayMember = "Nombre";
                cboMetodoPago.ValueMember = "IdMetodoPago";
            }

            DataTable dtServicios = _ordenBLL.ObtenerServiciosRapidos();
            cboServicio.DataSource = dtServicios;
            cboServicio.DisplayMember = "Nombre";
            cboServicio.ValueMember = "IdServicio";

            DataTable dtRef = _refaccionBLL.ObtenerRefacciones();
            if (!dtRef.Columns.Contains("DisplayStock"))
                dtRef.Columns.Add("DisplayStock", typeof(string), "Nombre + ' (Stock: ' + Convert(Existencia, 'System.String') + ')'");
            var dv = new DataView(dtRef) { RowFilter = "Activo = true" };
            cboRefaccion.DataSource = dv;
            cboRefaccion.DisplayMember = "DisplayStock";
            cboRefaccion.ValueMember = "IdRefaccion";
        }

        private void ActualizarDatosOrden()
        {
            DataTable dtEstado = _tallerBLL.ObtenerEstadoOrden(_idOrden);
            if (dtEstado.Rows.Count > 0)
            {
                DataRow row = dtEstado.Rows[0];
                string estadoOrden = row["EstadoOrden"].ToString();
                string tecnico = row["TecnicoAsignado"].ToString();
                _esFinal = row["EsFinal"] != DBNull.Value && Convert.ToBoolean(row["EsFinal"]);

                if (_esFinal)
                {
                    lblEstadoBanner.Text = string.Format("ORDEN CERRADA ({0}) — SOLO LECTURA · Técnico: {1}", estadoOrden, tecnico);
                    lblEstadoBanner.ForeColor = Color.FromArgb(185, 48, 60);
                }
                else
                {
                    lblEstadoBanner.Text = string.Format("Estado: {0} · Técnico: {1}", estadoOrden, tecnico);
                    lblEstadoBanner.ForeColor = TemaVisual.Primario;
                }

                if (!_esTecnico && row["IdTecnicoResponsable"] != DBNull.Value)
                {
                    cboTecnico.SelectedValue = Convert.ToInt32(row["IdTecnicoResponsable"]);
                }
            }

            BloquearMutaciones(_esFinal || _esAuditor);

            if (!_esTecnico)
            {
                decimal costo, saldo;
                int garantia;
                _tallerBLL.ObtenerTotalesOrden(_idOrden, out costo, out saldo, out garantia);
                _saldoActual = saldo;
                lblCosto.Text = string.Format("Costo Total: {0:C2}", costo);
                lblSaldo.Text = string.Format("Saldo Pendiente: {0:C2}", saldo);
            }

            dgvServicios.DataSource = _tallerBLL.ObtenerDetalleOrdenServicios(_idOrden);
            if (dgvServicios.Columns["IdDetalleOrdenServicio"] != null) dgvServicios.Columns["IdDetalleOrdenServicio"].Visible = false;
            if (dgvServicios.Columns["IdServicio"] != null) dgvServicios.Columns["IdServicio"].Visible = false;
            if (dgvServicios.Columns["PrecioUnitario"] != null) dgvServicios.Columns["PrecioUnitario"].DefaultCellStyle.Format = "C2";
            if (dgvServicios.Columns["Subtotal"] != null) dgvServicios.Columns["Subtotal"].DefaultCellStyle.Format = "C2";
            UiHelpers.FormatearColumnasFecha(dgvServicios, "dd/MM/yyyy HH:mm", "FechaFinalizacion");

            dgvPiezas.DataSource = _tallerBLL.ObtenerRefaccionesOrden(_idOrden);
            if (dgvPiezas.Columns["IdOrdenRefaccion"] != null) dgvPiezas.Columns["IdOrdenRefaccion"].Visible = false;
            if (dgvPiezas.Columns["PrecioUnitario"] != null) dgvPiezas.Columns["PrecioUnitario"].DefaultCellStyle.Format = "C2";
            if (dgvPiezas.Columns["Subtotal"] != null) dgvPiezas.Columns["Subtotal"].DefaultCellStyle.Format = "C2";
            UiHelpers.FormatearColumnasFecha(dgvPiezas, "dd/MM/yyyy HH:mm", "FechaConsumo");
        }

        private void BtnAsignarTecnico_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnAsignarTecnico, () =>
            {
                if (_esFinal || _esTecnico || _esAuditor) return;
                if (cboTecnico.SelectedValue == null || cboTecnico.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione un técnico válido.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    var asignacion = new OrdenTecnico
                    {
                        IdOrdenServicio = _idOrden,
                        IdEmpleado = Convert.ToInt32(cboTecnico.SelectedValue),
                        EsResponsable = true
                    };
                    _ordenBLL.AsignarTecnico(asignacion);
                    _huboCambios = true;
                    ActualizarDatosOrden();
                    MessageBox.Show("Técnico responsable asignado correctamente.", "Taller", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al asignar técnico: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void BtnAgregarServicio_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnAgregarServicio, () =>
            {
                if (_esFinal || _esAuditor) return;
                if (cboServicio.SelectedValue == null || cboServicio.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione un servicio válido.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    var detalle = new DetalleOrdenServicio
                    {
                        IdOrdenServicio = _idOrden,
                        IdServicio = Convert.ToInt32(cboServicio.SelectedValue),
                        DescripcionTrabajo = txtDescripcionServicio.Text,
                        Cantidad = 1,
                        Obligatoria = true
                    };
                    _tallerBLL.AgregarServicioOrden(detalle);
                    _huboCambios = true;
                    txtDescripcionServicio.Clear();
                    ActualizarDatosOrden();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al agregar servicio: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void ActualizarEstadoServicioSeleccionado(string nuevoEstado)
        {
            Button btnOrigen = nuevoEstado == "Completada" ? btnCompletarServicio : btnCancelarServicio;
            UiHelpers.EjecutarSinReentrada(btnOrigen, () =>
            {
                if (_esFinal || _esAuditor) return;
                var rowView = dgvServicios.CurrentRow != null ? dgvServicios.CurrentRow.DataBoundItem as DataRowView : null;
                if (rowView == null)
                {
                    MessageBox.Show("Seleccione un servicio de la lista para actualizar su estado.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    int idDetalle = Convert.ToInt32(rowView.Row["IdDetalleOrdenServicio"]);
                    _tallerBLL.ActualizarEstadoServicioOrden(idDetalle, nuevoEstado);
                    _huboCambios = true;
                    ActualizarDatosOrden();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al actualizar estado del servicio: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void BtnAgregarPieza_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnAgregarPieza, () =>
            {
                if (_esFinal || _esAuditor) return;
                int cant;
                if (cboRefaccion.SelectedValue == null || cboRefaccion.SelectedValue is DataRowView ||
                    !UiHelpers.IntentarParsearEntero(txtCantidad.Text, out cant) || cant <= 0)
                {
                    MessageBox.Show("Seleccione una refacción y una cantidad entera mayor a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    _tallerBLL.ConsumirRefaccionEnOrden(_idOrden, Convert.ToInt32(cboRefaccion.SelectedValue), cant);
                    _huboCambios = true;
                    CargarCatalogos();
                    ActualizarDatosOrden();
                    txtCantidad.Text = "1";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al agregar pieza: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void BtnQuitarPieza_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnQuitarPieza, () =>
            {
                if (_esFinal || _esAuditor) return;
                var rowView = dgvPiezas.CurrentRow != null ? dgvPiezas.CurrentRow.DataBoundItem as DataRowView : null;
                if (rowView == null)
                {
                    MessageBox.Show("Seleccione una refacción consumida para retirarla de la orden.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (MessageBox.Show("¿Quitar esta refacción de la orden y reintegrarla al inventario?", "Confirmar Retiro", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                try
                {
                    int idOrdenRefaccion = Convert.ToInt32(rowView.Row["IdOrdenRefaccion"]);
                    _tallerBLL.QuitarRefaccionOrden(idOrdenRefaccion);
                    _huboCambios = true;
                    CargarCatalogos();
                    ActualizarDatosOrden();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al quitar pieza: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void BtnRegistrarAnticipo_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnRegistrarAnticipo, () =>
            {
                if (_esFinal || _esTecnico || _esAuditor) return;
                if (cboMetodoPago.SelectedValue == null || cboMetodoPago.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione un método de pago válido.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (_saldoActual <= 0m)
                {
                    MessageBox.Show(
                        "La orden no tiene saldo pendiente calculado; agregue al menos un servicio o refacción antes de registrar un anticipo.",
                        "Sin Saldo Pendiente",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                decimal importe;
                if (!UiHelpers.IntentarParsearDecimal(txtAnticipo.Text, out importe) || importe <= 0m)
                {
                    MessageBox.Show("Ingrese un importe de anticipo válido mayor a cero (use punto decimal).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtAnticipo.Focus();
                    return;
                }

                if (importe > _saldoActual)
                {
                    MessageBox.Show(
                        string.Format("El anticipo ({0:C2}) no puede superar el saldo pendiente ({1:C2}).", importe, _saldoActual),
                        "Importe Excedido",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    txtAnticipo.Focus();
                    return;
                }

                try
                {
                    var pago = new Pago
                    {
                        IdOrdenServicio = _idOrden,
                        IdMetodoPago = Convert.ToInt32(cboMetodoPago.SelectedValue),
                        Importe = importe,
                        Referencia = txtReferenciaAnticipo.Text
                    };

                    _tallerBLL.RegistrarPagoOrden(pago);
                    _huboCambios = true;
                    txtAnticipo.Text = "0.00";
                    txtReferenciaAnticipo.Clear();
                    ActualizarDatosOrden();
                    MessageBox.Show(string.Format("Anticipo de {0:C2} registrado correctamente.", importe), "Pago Registrado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al registrar anticipo: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void BtnEntregar_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnEntregar, () =>
            {
                if (_esFinal || _esTecnico || _esAuditor) return;
                if (cboMetodoPago.SelectedValue == null || cboMetodoPago.SelectedValue is DataRowView) return;
                if (MessageBox.Show("¿Liquidar saldo pendiente y marcar como Entregada?", "Confirmar Entrega", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                try
                {
                    _tallerBLL.FinalizarYEntregarOrden(_idOrden, Convert.ToInt32(cboMetodoPago.SelectedValue));
                    _huboCambios = true;
                    MessageBox.Show("Orden liquidada y entregada.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al entregar orden: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void BtnCancelarOrden_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnCancelarOrden, () =>
            {
                if (_esFinal || _esTecnico || _esAuditor) return;
                string motivo = SolicitarMotivoCancelacion();
                if (motivo == null) return;

                if (MessageBox.Show("¿Cancelar la orden, anular pagos aplicados y reintegrar refacciones al inventario?", "Confirmar Cancelación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                try
                {
                    _tallerBLL.CancelarOrdenServicio(_idOrden, motivo);
                    _huboCambios = true;
                    MessageBox.Show("Orden cancelada y stock reintegrado.", "Cancelación Completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al cancelar orden: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private string SolicitarMotivoCancelacion()
        {
            using (var dlg = new Form())
            {
                dlg.Text = "Motivo de Cancelación";
                dlg.ClientSize = new Size(440, 175);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;

                var lbl = new Label { Text = "Especifique el motivo obligatorio de la cancelación:", Location = new Point(16, 16), AutoSize = true };
                var txt = new TextBox { Location = new Point(16, 42), Size = new Size(408, 60), Multiline = true, MaxLength = 400, Text = "Cancelación solicitada en mostrador" };
                var btnOk = new Button { Name = "btnConfirmarMotivo", Text = "Continuar", Location = new Point(220, 118), Size = new Size(100, 34) };
                var btnCan = new Button { Name = "btnCancelarMotivo", Text = "Volver", Location = new Point(328, 118), Size = new Size(96, 34) };

                string resultado = null;
                btnOk.Click += (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(txt.Text))
                    {
                        MessageBox.Show("El motivo de cancelación es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txt.Focus();
                        return;
                    }
                    resultado = txt.Text.Trim();
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };
                btnCan.Click += (s, e) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };

                dlg.Controls.AddRange(new Control[] { lbl, txt, btnOk, btnCan });
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCan;
                TemaVisual.Aplicar(dlg);

                return dlg.ShowDialog(this) == DialogResult.OK ? resultado : null;
            }
        }
    }
}
