using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Catalogos
{
    public partial class FrmClientes : Form
    {
        private readonly ClienteBLL _clienteBLL = new ClienteBLL();
        private readonly bool _soloLectura;
        private DataTable _dtClientes;
        private DataTable _dtEquipos;
        private int _idClienteSeleccionado = 0;
        private int _idEquipoSeleccionado = 0;

        private Button _btnNuevoCli;
        private Button _btnEditarCli;
        private Button _btnNuevoEq;
        private Button _btnEditarEq;

        public FrmClientes() : this(AutorizacionBLL.ValidarSesionActiva().Rol)
        {
        }

        public FrmClientes(string rolActual)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            _soloLectura = !AutorizacionBLL.TieneAlgunRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolRecepcionista);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvClientes);
            UiHelpers.ConfigurarGridSoloLectura(dgvEquipos);
            UiHelpers.AplicarMaxLengths(
                Tuple.Create(txtNombre, 120),
                Tuple.Create(txtApellidos, 150),
                Tuple.Create(txtTelefono, 25),
                Tuple.Create(txtCorreo, 254),
                Tuple.Create(txtDireccion, 300),
                Tuple.Create(txtModelo, 130),
                Tuple.Create(txtSerie, 120),
                Tuple.Create(txtCaracteristicas, 500),
                Tuple.Create(txtBuscar, 100));

            if (_soloLectura)
            {
                btnGuardarCliente.Enabled = false;
                btnLimpiarCliente.Enabled = false;
                btnGuardarEquipo.Enabled = false;
                chkClienteActivo.Enabled = false;
                chkEquipoActivo.Enabled = false;
                cboTipoEquipo.Enabled = false;
                cboMarca.Enabled = false;
                txtNombre.ReadOnly = true;
                txtApellidos.ReadOnly = true;
                txtTelefono.ReadOnly = true;
                txtCorreo.ReadOnly = true;
                txtDireccion.ReadOnly = true;
                txtModelo.ReadOnly = true;
                txtSerie.ReadOnly = true;
                txtCaracteristicas.ReadOnly = true;
            }

            pnlFormularioCliente.Visible = false;
            pnlFormularioEquipo.Visible = false;

            _btnNuevoCli = TemaVisual.BotonAccion("+ Nuevo Cliente");
            _btnEditarCli = TemaVisual.BotonAccion("Editar Cliente", false);
            _btnNuevoEq = TemaVisual.BotonAccion("+ Agregar Equipo", false);
            _btnEditarEq = TemaVisual.BotonAccion("Editar Equipo", false);

            _btnNuevoCli.Enabled = !_soloLectura;
            _btnEditarCli.Enabled = !_soloLectura;
            _btnNuevoEq.Enabled = !_soloLectura;
            _btnEditarEq.Enabled = !_soloLectura;

            _btnNuevoCli.Click += (s, e) =>
            {
                if (_soloLectura) return;
                LimpiarCamposCliente();
                btnLimpiarCliente.Visible = true;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormularioCliente, "Nuevo Cliente", btnGuardarCliente) != DialogResult.OK)
                {
                    SincronizarClienteDesdeFilaActual();
                }
            };

            _btnEditarCli.Click += (s, e) =>
            {
                if (_soloLectura || _idClienteSeleccionado <= 0) return;
                SincronizarClienteDesdeFilaActual();
                btnLimpiarCliente.Visible = false;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormularioCliente, "Editar Cliente", btnGuardarCliente) != DialogResult.OK)
                {
                    SincronizarClienteDesdeFilaActual();
                }
            };

            _btnNuevoEq.Click += (s, e) =>
            {
                if (_soloLectura || _idClienteSeleccionado <= 0) return;
                PrepararNuevoEquipo();
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormularioEquipo, "Agregar Equipo a Cliente", btnGuardarEquipo) != DialogResult.OK)
                {
                    SincronizarEquipoDesdeFilaActual();
                }
            };

            _btnEditarEq.Click += (s, e) =>
            {
                if (_soloLectura || _idClienteSeleccionado <= 0 || _idEquipoSeleccionado <= 0) return;
                SincronizarEquipoDesdeFilaActual();
                btnGuardarEquipo.Text = "💾 Actualizar Equipo";
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormularioEquipo, "Editar Equipo del Cliente", btnGuardarEquipo) != DialogResult.OK)
                {
                    SincronizarEquipoDesdeFilaActual();
                }
            };

            TemaVisual.CrearBarraAcciones(this, pnlTablas, _btnNuevoCli, _btnEditarCli, _btnNuevoEq, _btnEditarEq);
        }

        private void FrmClientes_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(this, AutorizacionBLL.RolesTodos))
                return;

            try
            {
                CargarCatalogosCombo();
                CargarDatosBD();
                SincronizarClienteDesdeFilaActual();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar datos de clientes: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarCatalogosCombo()
        {
            DataTable dtTipos = _clienteBLL.ObtenerTiposEquipo();
            cboTipoEquipo.DataSource = dtTipos;
            cboTipoEquipo.DisplayMember = "Nombre";
            cboTipoEquipo.ValueMember = "IdTipoEquipo";

            DataTable dtMarcas = _clienteBLL.ObtenerMarcas();
            cboMarca.DataSource = dtMarcas;
            cboMarca.DisplayMember = "Nombre";
            cboMarca.ValueMember = "IdMarca";
        }

        private void CargarDatosBD()
        {
            int idPreservado = _idClienteSeleccionado;
            _dtClientes = _clienteBLL.ObtenerClientes();
            _dtEquipos = _clienteBLL.ObtenerEquipos();

            dgvClientes.DataSource = _dtClientes;
            if (dgvClientes.Columns["IdCliente"] != null)
            {
                dgvClientes.Columns["IdCliente"].HeaderText = "ID";
                dgvClientes.Columns["IdCliente"].FillWeight = 35;
            }
            if (dgvClientes.Columns["Direccion"] != null) dgvClientes.Columns["Direccion"].Visible = false;
            if (dgvClientes.Columns["Correo"] != null) dgvClientes.Columns["Correo"].Visible = false;

            txtBuscar_TextChanged(null, EventArgs.Empty);

            if (idPreservado > 0)
            {
                TemaVisual.SeleccionarFilaPorId(dgvClientes, "IdCliente", idPreservado);
            }
        }

        private void dgvClientes_SelectionChanged(object sender, EventArgs e)
        {
            SincronizarClienteDesdeFilaActual();
        }

        private void SincronizarClienteDesdeFilaActual()
        {
            DataRowView rowView = dgvClientes.CurrentRow != null ? dgvClientes.CurrentRow.DataBoundItem as DataRowView : null;
            if (rowView != null)
            {
                DataRow fila = rowView.Row;
                _idClienteSeleccionado = Convert.ToInt32(fila["IdCliente"]);
                txtNombre.Text = fila["Nombre"].ToString();
                txtApellidos.Text = fila["Apellidos"].ToString();
                txtTelefono.Text = fila["Telefono"].ToString();
                txtCorreo.Text = fila["Correo"].ToString();
                txtDireccion.Text = fila["Direccion"].ToString();
                chkClienteActivo.Checked = Convert.ToBoolean(fila["Activo"]);

                lblClienteSeleccionadoEquipo.Text = string.Format("Para: {0} {1}", txtNombre.Text, txtApellidos.Text);
                FiltrarEquiposCliente(_idClienteSeleccionado);

                _btnEditarCli.Enabled = !_soloLectura;
                _btnNuevoEq.Enabled = !_soloLectura;
            }
            else
            {
                _idClienteSeleccionado = 0;
                _idEquipoSeleccionado = 0;
                dgvEquipos.DataSource = null;
                lblClienteSeleccionadoEquipo.Text = "(Seleccione un cliente abajo)";
                _btnEditarCli.Enabled = false;
                _btnNuevoEq.Enabled = false;
                _btnEditarEq.Enabled = false;
            }
        }

        private void FiltrarEquiposCliente(int idCliente)
        {
            if (_dtEquipos == null) return;

            DataView dv = new DataView(_dtEquipos);
            dv.RowFilter = string.Format("IdCliente = {0}", idCliente);
            dgvEquipos.DataSource = dv;

            string[] ocultar = { "IdEquipo", "IdCliente", "IdTipoEquipo", "IdMarca" };
            foreach (string col in ocultar)
            {
                if (dgvEquipos.Columns[col] != null) dgvEquipos.Columns[col].Visible = false;
            }

            SincronizarEquipoDesdeFilaActual();
        }

        private void dgvEquipos_SelectionChanged(object sender, EventArgs e)
        {
            SincronizarEquipoDesdeFilaActual();
        }

        private void SincronizarEquipoDesdeFilaActual()
        {
            DataRowView rowView = dgvEquipos.CurrentRow != null ? dgvEquipos.CurrentRow.DataBoundItem as DataRowView : null;
            if (rowView != null)
            {
                DataRow fila = rowView.Row;
                _idEquipoSeleccionado = Convert.ToInt32(fila["IdEquipo"]);
                if (fila["IdTipoEquipo"] != DBNull.Value)
                    cboTipoEquipo.SelectedValue = Convert.ToInt32(fila["IdTipoEquipo"]);
                if (fila["IdMarca"] != DBNull.Value)
                    cboMarca.SelectedValue = Convert.ToInt32(fila["IdMarca"]);
                txtModelo.Text = fila["Modelo"].ToString();
                txtSerie.Text = fila["Serie"].ToString();
                txtCaracteristicas.Text = fila["Caracteristicas"].ToString();
                chkEquipoActivo.Checked = Convert.ToBoolean(fila["Activo"]);
                _btnEditarEq.Enabled = !_soloLectura;
            }
            else
            {
                _idEquipoSeleccionado = 0;
                _btnEditarEq.Enabled = false;
            }
        }

        private void PrepararNuevoEquipo()
        {
            _idEquipoSeleccionado = 0;
            if (cboTipoEquipo.Items.Count > 0) cboTipoEquipo.SelectedIndex = 0;
            if (cboMarca.Items.Count > 0) cboMarca.SelectedIndex = 0;
            txtModelo.Clear();
            txtSerie.Clear();
            txtCaracteristicas.Clear();
            chkEquipoActivo.Checked = true;
            btnGuardarEquipo.Text = "➕ Agregar Equipo";
            txtModelo.Focus();
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            if (_dtClientes == null) return;

            string filtro = UiHelpers.EscaparLikeRowFilter(txtBuscar.Text.Trim());
            DataView dv = _dtClientes.DefaultView;

            if (string.IsNullOrEmpty(filtro))
            {
                dv.RowFilter = string.Empty;
            }
            else
            {
                dv.RowFilter = string.Format(
                    "Nombre LIKE '%{0}%' OR Apellidos LIKE '%{0}%' OR Telefono LIKE '%{0}%'",
                    filtro);
            }
        }

        private void LimpiarCamposCliente()
        {
            _idClienteSeleccionado = 0;
            txtNombre.Clear();
            txtApellidos.Clear();
            txtTelefono.Clear();
            txtCorreo.Clear();
            txtDireccion.Clear();
            chkClienteActivo.Checked = true;
            lblClienteSeleccionadoEquipo.Text = "(Nuevo cliente en captura)";
            txtNombre.Focus();
        }

        private void btnLimpiarCliente_Click(object sender, EventArgs e)
        {
            LimpiarCamposCliente();
        }

        private void btnGuardarCliente_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnGuardarCliente, () =>
            {
                if (_soloLectura) return;
                if (string.IsNullOrWhiteSpace(txtNombre.Text))
                {
                    MessageBox.Show("El nombre del cliente es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNombre.Focus();
                    return;
                }

                try
                {
                    bool esNuevo = (_idClienteSeleccionado == 0);
                    var cliente = new Cliente
                    {
                        IdCliente = _idClienteSeleccionado,
                        Nombre = txtNombre.Text,
                        Apellidos = txtApellidos.Text,
                        Telefono = txtTelefono.Text,
                        Correo = txtCorreo.Text,
                        Direccion = txtDireccion.Text,
                        Activo = chkClienteActivo.Checked
                    };

                    int idGenerado = _clienteBLL.GuardarCliente(cliente);
                    _idClienteSeleccionado = idGenerado;
                    CargarDatosBD();

                    MessageBox.Show(
                        esNuevo ? "Cliente registrado correctamente." : "Datos del cliente actualizados correctamente.",
                        "Éxito",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    UiHelpers.CerrarModalConExito(btnGuardarCliente);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar cliente: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void btnGuardarEquipo_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnGuardarEquipo, () =>
            {
                if (_soloLectura) return;
                if (_idClienteSeleccionado <= 0)
                {
                    MessageBox.Show("Primero seleccione un cliente de la lista inferior para asociarle el equipo.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (cboTipoEquipo.SelectedValue == null || cboTipoEquipo.SelectedValue is DataRowView ||
                    cboMarca.SelectedValue == null || cboMarca.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione tipo de equipo y marca.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtModelo.Text))
                {
                    MessageBox.Show("El modelo del equipo es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtModelo.Focus();
                    return;
                }

                try
                {
                    bool esNuevo = (_idEquipoSeleccionado == 0);
                    var equipo = new Equipo
                    {
                        IdEquipo = _idEquipoSeleccionado,
                        IdCliente = _idClienteSeleccionado,
                        IdTipoEquipo = Convert.ToInt32(cboTipoEquipo.SelectedValue),
                        IdMarca = Convert.ToInt32(cboMarca.SelectedValue),
                        Modelo = txtModelo.Text,
                        NumeroSerie = txtSerie.Text,
                        Caracteristicas = txtCaracteristicas.Text,
                        Activo = chkEquipoActivo.Checked
                    };

                    int idEquipoGuardado = _clienteBLL.GuardarEquipo(equipo);

                    _dtEquipos = _clienteBLL.ObtenerEquipos();
                    FiltrarEquiposCliente(_idClienteSeleccionado);
                    TemaVisual.SeleccionarFilaPorId(dgvEquipos, "IdEquipo", idEquipoGuardado);

                    MessageBox.Show(
                        esNuevo ? "Equipo vinculado al cliente exitosamente." : "Datos del equipo actualizados correctamente.",
                        esNuevo ? "Equipo Registrado" : "Equipo Actualizado",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    UiHelpers.CerrarModalConExito(btnGuardarEquipo);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar equipo: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }
    }
}
