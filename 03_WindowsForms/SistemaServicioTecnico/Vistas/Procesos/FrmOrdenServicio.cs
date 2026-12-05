using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Procesos
{
    public partial class FrmOrdenServicio : Form
    {
        private readonly OrdenServicioBLL _ordenBLL = new OrdenServicioBLL();
        private readonly int _idUsuarioActual;
        private readonly string _rolActual;
        private readonly bool _esTecnico;
        private readonly bool _esAuditor;

        private DataTable _dtOrdenes;
        private DataTable _dtServiciosRapidos;
        private DataTable _dtClientesActivos;
        private int _idOrdenSeleccionada = 0;
        private string _folioSeleccionado = null;
        private bool _ordenSeleccionadaEsFinal = false;
        private bool _cargando = false;

        private Button _btnRapida;
        private Button _btnNueva;
        private Button _btnEditar;
        private Button _btnPiezasCierre;

        public FrmOrdenServicio() : this(
            AutorizacionBLL.ValidarSesionActiva().IdUsuario,
            AutorizacionBLL.ValidarSesionActiva().Rol)
        {
        }

        public FrmOrdenServicio(int idUsuarioActual) : this(
            idUsuarioActual,
            AutorizacionBLL.ValidarSesionActiva().Rol)
        {
        }

        public FrmOrdenServicio(int idUsuarioActual, string rolActual)
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            _idUsuarioActual = sesion.IdUsuario;
            _rolActual = sesion.Rol;
            _esTecnico = AutorizacionBLL.EsRol(AutorizacionBLL.RolTecnico);
            _esAuditor = AutorizacionBLL.EsRol(AutorizacionBLL.RolAuditor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvOrdenes);
            UiHelpers.AplicarMaxLengths(
                Tuple.Create(txtPresupuesto, 18),
                Tuple.Create(txtFallaReportada, 1000),
                Tuple.Create(txtDiagnostico, 1000),
                Tuple.Create(txtBuscarOrden, 100));

            pnlCapturaOrden.Visible = false;
            _btnRapida = TemaVisual.BotonAccion("+ Recepción Rápida");
            _btnNueva = TemaVisual.BotonAccion("+ Nueva Orden", false);
            _btnEditar = TemaVisual.BotonAccion("Editar / Actualizar Orden", false);
            _btnPiezasCierre = TemaVisual.BotonAccion("Piezas / Cerrar Orden", false);

            AplicarPermisosBase();

            _btnRapida.Click += (s, e) =>
            {
                if (_esTecnico || _esAuditor) return;
                using (var modal = new FrmRecepcionRapida(_idUsuarioActual))
                {
                    if (modal.ShowDialog(this) == DialogResult.OK)
                    {
                        InicializarCatalogos();
                        CargarOrdenes();
                    }
                }
            };

            _btnNueva.Click += (s, e) =>
            {
                if (_esTecnico || _esAuditor) return;
                InicializarCatalogos();
                PrepararNuevaOrden();
                ConfigurarModoModal(esNueva: true);
                DialogResult res = TemaVisual.AbrirPanelEnModal(this, pnlCapturaOrden, "Nueva Orden de Servicio", btnRegistrarOrden);
                if (res != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            _btnEditar.Click += (s, e) =>
            {
                if (_esAuditor || _idOrdenSeleccionada <= 0 || _ordenSeleccionadaEsFinal) return;
                SincronizarDesdeFilaActual();
                ConfigurarModoModal(esNueva: false);
                DialogResult res = TemaVisual.AbrirPanelEnModal(this, pnlCapturaOrden, "Actualizar Orden " + _folioSeleccionado, btnActualizarOrden);
                if (res != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            _btnPiezasCierre.Click += (s, e) =>
            {
                if (_idOrdenSeleccionada <= 0) return;
                using (var modal = new FrmGestionOrden(_idOrdenSeleccionada, _folioSeleccionado, _idUsuarioActual, _rolActual))
                {
                    if (modal.ShowDialog(this) == DialogResult.OK)
                    {
                        int idActual = _idOrdenSeleccionada;
                        CargarOrdenes();
                        TemaVisual.SeleccionarFilaPorId(dgvOrdenes, "IdOrdenServicio", idActual);
                        SincronizarDesdeFilaActual();
                    }
                }
            };

            TemaVisual.CrearBarraAcciones(this, pnlListadoOrdenes, _btnRapida, _btnNueva, _btnEditar, _btnPiezasCierre);

            dgvOrdenes.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && _btnPiezasCierre.Enabled)
                    _btnPiezasCierre.PerformClick();
            };
        }

        private void AplicarPermisosBase()
        {
            if (_esAuditor)
            {
                _btnRapida.Enabled = false;
                _btnNueva.Enabled = false;
                _btnEditar.Enabled = false;
                btnRegistrarOrden.Enabled = false;
                btnActualizarOrden.Enabled = false;
                btnLimpiarOrden.Enabled = false;
                _btnPiezasCierre.Text = "Ver Detalle Orden";
            }
            else if (_esTecnico)
            {
                _btnRapida.Enabled = false;
                _btnNueva.Enabled = false;
                btnRegistrarOrden.Enabled = false;
                cboCliente.Enabled = false;
                cboEquipo.Enabled = false;
                cboServicioRapido.Enabled = false;
                cboTecnico.Enabled = false;
                dtpFechaPrometida.Enabled = false;
                txtPresupuesto.ReadOnly = true;
            }
        }

        private void ConfigurarModoModal(bool esNueva)
        {
            btnRegistrarOrden.Visible = esNueva;
            btnActualizarOrden.Visible = !esNueva;
            btnLimpiarOrden.Visible = esNueva;

            if (_esTecnico)
            {
                btnRegistrarOrden.Enabled = false;
                btnActualizarOrden.Enabled = !esNueva && !_ordenSeleccionadaEsFinal;
                cboCliente.Enabled = false;
                cboEquipo.Enabled = false;
                cboServicioRapido.Enabled = false;
                cboTecnico.Enabled = false;
                cboEstado.Enabled = !esNueva && !_ordenSeleccionadaEsFinal;
                dtpFechaPrometida.Enabled = false;
                txtPresupuesto.ReadOnly = true;
                txtFallaReportada.ReadOnly = _ordenSeleccionadaEsFinal;
                txtDiagnostico.ReadOnly = _ordenSeleccionadaEsFinal;
            }
            else
            {
                bool bloqueada = _esAuditor || (!esNueva && _ordenSeleccionadaEsFinal);
                cboCliente.Enabled = esNueva && !bloqueada;
                cboEquipo.Enabled = esNueva && !bloqueada;
                cboServicioRapido.Enabled = esNueva && !bloqueada;
                cboTecnico.Enabled = esNueva && !bloqueada;
                cboEstado.Enabled = !esNueva && !bloqueada;
                dtpFechaPrometida.Enabled = !bloqueada;
                txtPresupuesto.ReadOnly = bloqueada;
                txtFallaReportada.ReadOnly = bloqueada;
                txtDiagnostico.ReadOnly = bloqueada;
                btnRegistrarOrden.Enabled = esNueva && !_esAuditor;
                btnActualizarOrden.Enabled = !esNueva && !bloqueada;
            }
        }

        private void FrmOrdenServicio_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(this, AutorizacionBLL.RolesTodos))
                return;

            try
            {
                InicializarCatalogos();
                CargarOrdenes();
                if (_dtOrdenes == null || _dtOrdenes.Rows.Count == 0)
                    PrepararNuevaOrden();
                else
                    SincronizarDesdeFilaActual();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar órdenes de servicio: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InicializarCatalogos()
        {
            _cargando = true;
            try
            {
                _dtClientesActivos = _ordenBLL.ObtenerClientesCombo();
                cboCliente.DataSource = _dtClientesActivos.Copy();
                cboCliente.DisplayMember = "NombreCompleto";
                cboCliente.ValueMember = "IdCliente";

                if (cboCliente.SelectedValue != null && !(cboCliente.SelectedValue is DataRowView))
                {
                    CargarEquiposCliente(Convert.ToInt32(cboCliente.SelectedValue), null, null);
                }
                else
                {
                    cboEquipo.DataSource = null;
                }

                DataTable dtEstadosNoFinales = _ordenBLL.ObtenerEstadosOrden(soloNoFinales: true);
                cboEstado.DataSource = dtEstadosNoFinales;
                cboEstado.DisplayMember = "Nombre";
                cboEstado.ValueMember = "IdEstadoOrden";

                DataTable dtFiltroEstados = _ordenBLL.ObtenerEstadosOrden(soloNoFinales: false);
                DataRow filaTodos = dtFiltroEstados.NewRow();
                filaTodos["IdEstadoOrden"] = 0;
                filaTodos["Nombre"] = "Todos los Estados";
                filaTodos["EsFinal"] = false;
                dtFiltroEstados.Rows.InsertAt(filaTodos, 0);

                cboFiltroEstado.DataSource = dtFiltroEstados;
                cboFiltroEstado.DisplayMember = "Nombre";
                cboFiltroEstado.ValueMember = "IdEstadoOrden";
                cboFiltroEstado.SelectedIndex = 0;

                _dtServiciosRapidos = _ordenBLL.ObtenerServiciosRapidos();
                DataRow filaSinServicio = _dtServiciosRapidos.NewRow();
                filaSinServicio["IdServicio"] = 0;
                filaSinServicio["Nombre"] = "(Sin servicio inicial)";
                filaSinServicio["PrecioBase"] = 0m;
                _dtServiciosRapidos.Rows.InsertAt(filaSinServicio, 0);

                cboServicioRapido.DataSource = _dtServiciosRapidos;
                cboServicioRapido.DisplayMember = "Nombre";
                cboServicioRapido.ValueMember = "IdServicio";
                cboServicioRapido.SelectedIndex = 0;

                DataTable dtTecnicos = _ordenBLL.ObtenerTecnicosActivos();
                DataRow filaSinTec = dtTecnicos.NewRow();
                filaSinTec["IdEmpleado"] = 0;
                filaSinTec["Tecnico"] = "(Sin asignar)";
                dtTecnicos.Rows.InsertAt(filaSinTec, 0);

                cboTecnico.DataSource = dtTecnicos;
                cboTecnico.DisplayMember = "Tecnico";
                cboTecnico.ValueMember = "IdEmpleado";
                cboTecnico.SelectedIndex = 0;
            }
            finally
            {
                _cargando = false;
            }
        }

        private void CargarEquiposCliente(int idCliente, int? idEquipoHistorico, string textoEquipoHistorico)
        {
            DataTable dtEquipos = _ordenBLL.ObtenerEquiposPorClienteCombo(idCliente);

            if (idEquipoHistorico.HasValue && idEquipoHistorico.Value > 0)
            {
                bool existe = false;
                foreach (DataRow row in dtEquipos.Rows)
                {
                    if (Convert.ToInt32(row["IdEquipo"]) == idEquipoHistorico.Value)
                    {
                        existe = true;
                        break;
                    }
                }

                if (!existe)
                {
                    DataRow historica = dtEquipos.NewRow();
                    historica["IdEquipo"] = idEquipoHistorico.Value;
                    historica["DescripcionEquipo"] = string.IsNullOrWhiteSpace(textoEquipoHistorico)
                        ? "Equipo histórico #" + idEquipoHistorico.Value
                        : textoEquipoHistorico + " [Inactivo]";
                    dtEquipos.Rows.InsertAt(historica, 0);
                }
            }

            cboEquipo.DataSource = dtEquipos;
            cboEquipo.DisplayMember = "DescripcionEquipo";
            cboEquipo.ValueMember = "IdEquipo";

            if (idEquipoHistorico.HasValue && idEquipoHistorico.Value > 0)
                cboEquipo.SelectedValue = idEquipoHistorico.Value;
        }

        private void CargarOrdenes()
        {
            _dtOrdenes = _ordenBLL.ObtenerOrdenes();
            dgvOrdenes.DataSource = _dtOrdenes;

            string[] ocultar = { "IdOrdenServicio", "IdCliente", "ClienteActivo", "IdEquipo", "EquipoActivo", "IdEstadoOrden", "EsFinal", "IdTecnicoResponsable", "Diagnostico", "Observaciones" };
            foreach (string col in ocultar)
            {
                if (dgvOrdenes.Columns[col] != null) dgvOrdenes.Columns[col].Visible = false;
            }

            if (dgvOrdenes.Columns["Folio"] != null) dgvOrdenes.Columns["Folio"].FillWeight = 65;
            if (dgvOrdenes.Columns["FechaRecepcion"] != null)
            {
                dgvOrdenes.Columns["FechaRecepcion"].HeaderText = "Recepción";
                dgvOrdenes.Columns["FechaRecepcion"].FillWeight = 55;
            }
            if (dgvOrdenes.Columns["FechaPrometida"] != null)
            {
                dgvOrdenes.Columns["FechaPrometida"].HeaderText = "Prometida";
                dgvOrdenes.Columns["FechaPrometida"].FillWeight = 55;
            }
            if (dgvOrdenes.Columns["FechaEntrega"] != null)
            {
                dgvOrdenes.Columns["FechaEntrega"].HeaderText = "Entrega";
                dgvOrdenes.Columns["FechaEntrega"].FillWeight = 55;
            }
            if (dgvOrdenes.Columns["Presupuesto"] != null)
            {
                dgvOrdenes.Columns["Presupuesto"].DefaultCellStyle.Format = "C2";
                dgvOrdenes.Columns["Presupuesto"].FillWeight = 55;
            }

            UiHelpers.FormatearColumnasFecha(dgvOrdenes, "dd/MM/yyyy", "FechaRecepcion", "FechaPrometida", "FechaEntrega");
            FiltroOrdenes_Changed(null, EventArgs.Empty);
        }

        private void cboCliente_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cargando || cboCliente.SelectedValue == null || cboCliente.SelectedValue is DataRowView)
                return;

            int idCliente = Convert.ToInt32(cboCliente.SelectedValue);
            CargarEquiposCliente(idCliente, null, null);
        }

        private void cboServicioRapido_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cargando) return;
            DataRowView drv = cboServicioRapido.SelectedItem as DataRowView;
            if (drv != null && drv.Row["PrecioBase"] != DBNull.Value)
            {
                txtPresupuesto.Text = UiHelpers.FormatearDecimalInvariante(Convert.ToDecimal(drv.Row["PrecioBase"]));
            }
        }

        private void dgvOrdenes_SelectionChanged(object sender, EventArgs e)
        {
            SincronizarDesdeFilaActual();
        }

        private void SincronizarDesdeFilaActual()
        {
            DataRowView rowView = dgvOrdenes.CurrentRow != null ? dgvOrdenes.CurrentRow.DataBoundItem as DataRowView : null;
            if (rowView != null)
            {
                _cargando = true;
                try
                {
                    DataRow fila = rowView.Row;
                    _idOrdenSeleccionada = Convert.ToInt32(fila["IdOrdenServicio"]);
                    _folioSeleccionado = fila["Folio"].ToString();
                    _ordenSeleccionadaEsFinal = fila.Table.Columns.Contains("EsFinal") &&
                                                fila["EsFinal"] != DBNull.Value &&
                                                Convert.ToBoolean(fila["EsFinal"]);

                    txtFolio.Text = _folioSeleccionado;

                    int idCliente = fila["IdCliente"] != DBNull.Value ? Convert.ToInt32(fila["IdCliente"]) : 0;
                    if (idCliente > 0)
                    {
                        DataTable dtClientesVista = _dtClientesActivos != null ? _dtClientesActivos.Copy() : _ordenBLL.ObtenerClientesCombo();
                        bool clienteExiste = false;
                        foreach (DataRow r in dtClientesVista.Rows)
                        {
                            if (Convert.ToInt32(r["IdCliente"]) == idCliente)
                            {
                                clienteExiste = true;
                                break;
                            }
                        }

                        if (!clienteExiste)
                        {
                            DataRow histCli = dtClientesVista.NewRow();
                            histCli["IdCliente"] = idCliente;
                            histCli["NombreCompleto"] = fila["Cliente"].ToString() + " [Inactivo]";
                            dtClientesVista.Rows.InsertAt(histCli, 0);
                        }

                        cboCliente.DataSource = dtClientesVista;
                        cboCliente.DisplayMember = "NombreCompleto";
                        cboCliente.ValueMember = "IdCliente";
                        cboCliente.SelectedValue = idCliente;

                        int? idEquipo = fila["IdEquipo"] != DBNull.Value ? (int?)Convert.ToInt32(fila["IdEquipo"]) : null;
                        CargarEquiposCliente(idCliente, idEquipo, fila["Equipo"].ToString());
                    }
                    else
                    {
                        cboEquipo.DataSource = null;
                    }

                    if (fila["IdEstadoOrden"] != DBNull.Value)
                    {
                        int idEstado = Convert.ToInt32(fila["IdEstadoOrden"]);
                        if (_ordenSeleccionadaEsFinal)
                        {
                            cboEstado.SelectedIndex = -1;
                        }
                        else
                        {
                            cboEstado.SelectedValue = idEstado;
                        }
                    }

                    if (fila.Table.Columns.Contains("IdTecnicoResponsable") && fila["IdTecnicoResponsable"] != DBNull.Value)
                        cboTecnico.SelectedValue = Convert.ToInt32(fila["IdTecnicoResponsable"]);
                    else if (cboTecnico.Items.Count > 0)
                        cboTecnico.SelectedIndex = 0;

                    txtFallaReportada.Text = fila["FallaReportada"].ToString();
                    txtDiagnostico.Text = fila["Diagnostico"].ToString();
                    txtPresupuesto.Text = UiHelpers.FormatearDecimalInvariante(Convert.ToDecimal(fila["Presupuesto"]));

                    if (fila["FechaPrometida"] != DBNull.Value)
                        dtpFechaPrometida.Value = Convert.ToDateTime(fila["FechaPrometida"]);
                    else
                        dtpFechaPrometida.Value = DateTime.Today.AddDays(2);

                    _btnEditar.Enabled = !_esAuditor && !_ordenSeleccionadaEsFinal;
                    _btnPiezasCierre.Enabled = _idOrdenSeleccionada > 0;
                    _btnPiezasCierre.Text = (_esAuditor || _ordenSeleccionadaEsFinal) ? "Ver Detalle Orden" : "Piezas / Cerrar Orden";
                }
                finally
                {
                    _cargando = false;
                }
            }
            else
            {
                _idOrdenSeleccionada = 0;
                _folioSeleccionado = null;
                _ordenSeleccionadaEsFinal = false;
                _btnEditar.Enabled = false;
                _btnPiezasCierre.Enabled = false;
            }
        }

        private void FiltroOrdenes_Changed(object sender, EventArgs e)
        {
            if (_dtOrdenes == null) return;

            string texto = UiHelpers.EscaparLikeRowFilter(txtBuscarOrden.Text.Trim());
            string estado = cboFiltroEstado.Text;

            string filtro = "";
            if (!string.IsNullOrEmpty(texto))
            {
                filtro = string.Format("(Folio LIKE '%{0}%' OR Cliente LIKE '%{0}%' OR Equipo LIKE '%{0}%')", texto);
            }

            if (!string.IsNullOrEmpty(estado) && estado != "Todos los Estados")
            {
                if (!string.IsNullOrEmpty(filtro)) filtro += " AND ";
                filtro += string.Format("Estado = '{0}'", UiHelpers.EscaparIgualRowFilter(estado));
            }

            _dtOrdenes.DefaultView.RowFilter = filtro;
        }

        private void PrepararNuevaOrden()
        {
            _idOrdenSeleccionada = 0;
            _folioSeleccionado = null;
            _ordenSeleccionadaEsFinal = false;
            txtFolio.Text = "(Se generará al guardar)";
            if (cboEstado.Items.Count > 0) cboEstado.SelectedIndex = 0;
            if (cboServicioRapido.Items.Count > 0) cboServicioRapido.SelectedIndex = 0;
            if (cboTecnico.Items.Count > 0) cboTecnico.SelectedIndex = 0;
            dtpFechaPrometida.Value = DateTime.Today.AddDays(2);
            txtFallaReportada.Clear();
            txtDiagnostico.Clear();
            txtPresupuesto.Text = "0.00";
            txtFallaReportada.Focus();
        }

        private void btnLimpiarOrden_Click(object sender, EventArgs e)
        {
            PrepararNuevaOrden();
        }

        private void btnRegistrarOrden_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnRegistrarOrden, () =>
            {
                if (cboCliente.SelectedValue == null || cboCliente.SelectedValue is DataRowView ||
                    cboEquipo.SelectedValue == null || cboEquipo.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Debe seleccionar un cliente y un equipo asociado.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtFallaReportada.Text))
                {
                    MessageBox.Show("Debe capturar la falla reportada por el cliente.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtFallaReportada.Focus();
                    return;
                }

                decimal presupuesto;
                if (!UiHelpers.IntentarParsearDecimal(txtPresupuesto.Text, out presupuesto) || presupuesto < 0)
                {
                    MessageBox.Show("Ingrese un presupuesto numérico válido mayor o igual a cero (use punto decimal).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPresupuesto.Focus();
                    return;
                }

                try
                {
                    int idCliente = Convert.ToInt32(cboCliente.SelectedValue);
                    int idEquipo = Convert.ToInt32(cboEquipo.SelectedValue);
                    int? idServicio = (cboServicioRapido.SelectedValue != null && !(cboServicioRapido.SelectedValue is DataRowView) && Convert.ToInt32(cboServicioRapido.SelectedValue) > 0)
                        ? (int?)Convert.ToInt32(cboServicioRapido.SelectedValue)
                        : null;
                    int? idTecnico = (cboTecnico.SelectedValue != null && !(cboTecnico.SelectedValue is DataRowView) && Convert.ToInt32(cboTecnico.SelectedValue) > 0)
                        ? (int?)Convert.ToInt32(cboTecnico.SelectedValue)
                        : null;

                    DateTime fechaPrometida = dtpFechaPrometida.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

                    var orden = new OrdenServicio
                    {
                        IdCliente = idCliente,
                        IdEquipo = idEquipo,
                        FallaReportada = txtFallaReportada.Text,
                        DiagnosticoGeneral = txtDiagnostico.Text,
                        Presupuesto = presupuesto,
                        FechaPrometida = fechaPrometida
                    };

                    ResultadoOperacionFolio resultado = _ordenBLL.RegistrarOrden(orden, idTecnico, idServicio);
                    txtFolio.Text = resultado.FolioGenerado;

                    CargarOrdenes();
                    TemaVisual.SeleccionarFilaPorId(dgvOrdenes, "IdOrdenServicio", resultado.IdGenerado);

                    MessageBox.Show(
                        string.Format("Orden de Servicio [{0}] registrada exitosamente.", resultado.FolioGenerado),
                        "Orden Creada",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    UiHelpers.CerrarModalConExito(btnRegistrarOrden);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al registrar orden: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void btnActualizarOrden_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnActualizarOrden, () =>
            {
                if (_idOrdenSeleccionada <= 0 || string.IsNullOrEmpty(_folioSeleccionado))
                {
                    MessageBox.Show("Seleccione primero una orden de la bitácora inferior para actualizar su estado o diagnóstico.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (_ordenSeleccionadaEsFinal)
                {
                    MessageBox.Show("La orden ya está cerrada (Entregada o Cancelada) y no puede modificarse.", "Orden Cerrada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (cboEstado.SelectedValue == null || cboEstado.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione un estado no final válido.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtFallaReportada.Text))
                {
                    MessageBox.Show("La falla reportada es obligatoria.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtFallaReportada.Focus();
                    return;
                }

                decimal? presupuesto = null;
                if (!_esTecnico)
                {
                    decimal p;
                    if (!UiHelpers.IntentarParsearDecimal(txtPresupuesto.Text, out p) || p < 0)
                    {
                        MessageBox.Show("Ingrese un presupuesto numérico válido mayor o igual a cero (use punto decimal).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtPresupuesto.Focus();
                        return;
                    }
                    presupuesto = p;
                }

                try
                {
                    int idNuevoEstado = Convert.ToInt32(cboEstado.SelectedValue);
                    DateTime? fechaPrometida = _esTecnico
                        ? (DateTime?)null
                        : dtpFechaPrometida.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

                    var orden = new OrdenServicio
                    {
                        IdOrdenServicio = _idOrdenSeleccionada,
                        IdEstadoOrden = idNuevoEstado,
                        FallaReportada = txtFallaReportada.Text,
                        DiagnosticoGeneral = txtDiagnostico.Text,
                        Presupuesto = presupuesto,
                        FechaPrometida = fechaPrometida
                    };

                    _ordenBLL.ActualizarOrden(orden, "Actualización desde módulo de órdenes");

                    string folioActualizado = _folioSeleccionado;
                    string estadoTexto = cboEstado.Text;
                    int idActualizado = _idOrdenSeleccionada;

                    CargarOrdenes();
                    TemaVisual.SeleccionarFilaPorId(dgvOrdenes, "IdOrdenServicio", idActualizado);

                    MessageBox.Show(
                        string.Format("Orden [{0}] actualizada al estado: {1}", folioActualizado, estadoTexto),
                        "Actualización Exitosa",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    UiHelpers.CerrarModalConExito(btnActualizarOrden);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al actualizar orden: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }
    }
}
