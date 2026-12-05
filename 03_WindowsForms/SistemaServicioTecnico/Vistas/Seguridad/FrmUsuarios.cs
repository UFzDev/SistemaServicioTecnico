using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Seguridad
{
    public partial class FrmUsuarios : Form
    {
        private readonly SeguridadBLL _seguridadBLL = new SeguridadBLL();
        private readonly int _idUsuarioSesion;
        private DataTable _dtUsuarios;
        private int _idSeleccionado = 0;
        private Button _btnNuevo;
        private Button _btnEditar;

        public FrmUsuarios()
        {
            UsuarioSesion sesion = AutorizacionBLL.ValidarRol(AutorizacionBLL.RolAdministrador);
            _idUsuarioSesion = sesion.IdUsuario;

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvUsuarios);
            UiHelpers.AplicarMaxLengths(
                Tuple.Create(txtNombre, 120),
                Tuple.Create(txtApellidos, 150),
                Tuple.Create(txtUsuario, 80),
                Tuple.Create(txtContrasena, 256),
                Tuple.Create(txtCorreo, 254),
                Tuple.Create(txtBuscar, 100));

            pnlFormulario.Visible = false;
            _btnNuevo = TemaVisual.BotonAccion("+ Nuevo Usuario");
            _btnEditar = TemaVisual.BotonAccion("Editar Seleccionado", false);

            _btnNuevo.Click += (s, e) =>
            {
                Limpiar();
                btnLimpiar.Visible = true;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Nuevo Usuario", btnGuardar) != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            _btnEditar.Click += (s, e) =>
            {
                if (_idSeleccionado <= 0) return;
                SincronizarDesdeFilaActual();
                btnLimpiar.Visible = false;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Editar Usuario", btnGuardar) != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            TemaVisual.CrearBarraAcciones(this, pnlListado, _btnNuevo, _btnEditar);
        }

        private void FrmUsuarios_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(this, AutorizacionBLL.RolAdministrador))
                return;

            try
            {
                cboPuesto.Items.Clear();
                cboPuesto.Items.AddRange(new object[] {
                    AutorizacionBLL.RolAdministrador,
                    AutorizacionBLL.RolSupervisor,
                    AutorizacionBLL.RolRecepcionista,
                    AutorizacionBLL.RolTecnico,
                    AutorizacionBLL.RolAuditor
                });
                cboPuesto.SelectedIndex = 3;

                cboRol.Items.Clear();
                cboRol.Items.AddRange(new object[] {
                    AutorizacionBLL.RolAdministrador,
                    AutorizacionBLL.RolSupervisor,
                    AutorizacionBLL.RolRecepcionista,
                    AutorizacionBLL.RolTecnico,
                    AutorizacionBLL.RolAuditor
                });
                cboRol.SelectedIndex = 3;

                CargarUsuarios();
                if (_dtUsuarios == null || _dtUsuarios.Rows.Count == 0)
                    Limpiar();
                else
                    SincronizarDesdeFilaActual();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar usuarios: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarUsuarios()
        {
            _dtUsuarios = _seguridadBLL.ObtenerUsuarios();
            dgvUsuarios.DataSource = _dtUsuarios;
            if (dgvUsuarios.Columns["IdUsuario"] != null)
            {
                dgvUsuarios.Columns["IdUsuario"].HeaderText = "ID";
                dgvUsuarios.Columns["IdUsuario"].FillWeight = 30;
            }
            if (dgvUsuarios.Columns["Nombre"] != null) dgvUsuarios.Columns["Nombre"].Visible = false;
            if (dgvUsuarios.Columns["Apellidos"] != null) dgvUsuarios.Columns["Apellidos"].Visible = false;
            txtBuscar_TextChanged(null, EventArgs.Empty);
        }

        private void dgvUsuarios_SelectionChanged(object sender, EventArgs e)
        {
            SincronizarDesdeFilaActual();
        }

        private void SincronizarDesdeFilaActual()
        {
            DataRowView rowView = dgvUsuarios.CurrentRow != null ? dgvUsuarios.CurrentRow.DataBoundItem as DataRowView : null;
            if (rowView != null)
            {
                DataRow fila = rowView.Row;
                _idSeleccionado = Convert.ToInt32(fila["IdUsuario"]);
                txtNombre.Text = fila["Nombre"].ToString();
                txtApellidos.Text = fila["Apellidos"].ToString();
                string puesto = fila["Puesto"].ToString();
                if (cboPuesto.Items.Contains(puesto)) cboPuesto.SelectedItem = puesto;
                txtUsuario.Text = fila["Usuario"].ToString();
                string rol = fila["Rol"].ToString();
                if (cboRol.Items.Contains(rol)) cboRol.SelectedItem = rol;
                txtCorreo.Text = fila["Correo"].ToString();
                txtContrasena.Clear();
                chkActivo.Checked = Convert.ToBoolean(fila["Activo"]);
                chkActivo.Enabled = (_idSeleccionado != _idUsuarioSesion);
                _btnEditar.Enabled = true;
            }
            else
            {
                _idSeleccionado = 0;
                chkActivo.Enabled = true;
                _btnEditar.Enabled = false;
            }
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            if (_dtUsuarios == null) return;
            string filtro = UiHelpers.EscaparLikeRowFilter(txtBuscar.Text.Trim());
            _dtUsuarios.DefaultView.RowFilter = string.IsNullOrEmpty(filtro)
                ? ""
                : string.Format("Empleado LIKE '%{0}%' OR Usuario LIKE '%{0}%' OR Rol LIKE '%{0}%'", filtro);
        }

        private void Limpiar()
        {
            _idSeleccionado = 0;
            txtNombre.Clear();
            txtApellidos.Clear();
            txtUsuario.Clear();
            txtCorreo.Clear();
            txtContrasena.Clear();
            chkActivo.Checked = true;
            chkActivo.Enabled = true;
            txtNombre.Focus();
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            Limpiar();
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnGuardar, () =>
            {
                if (string.IsNullOrWhiteSpace(txtNombre.Text) ||
                    string.IsNullOrWhiteSpace(txtApellidos.Text) ||
                    string.IsNullOrWhiteSpace(txtUsuario.Text))
                {
                    MessageBox.Show("Nombre, apellidos y usuario de acceso son obligatorios.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (_idSeleccionado == _idUsuarioSesion && !chkActivo.Checked)
                {
                    MessageBox.Show("No puede desactivar su propia cuenta mientras mantiene una sesión activa.", "Validación de Seguridad", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    chkActivo.Checked = true;
                    return;
                }

                try
                {
                    bool esNuevo = (_idSeleccionado == 0);
                    string puesto = cboPuesto.SelectedItem != null ? cboPuesto.SelectedItem.ToString() : AutorizacionBLL.RolTecnico;
                    string rol = cboRol.SelectedItem != null ? cboRol.SelectedItem.ToString() : AutorizacionBLL.RolTecnico;

                    _seguridadBLL.GuardarUsuario(
                        _idSeleccionado,
                        txtNombre.Text,
                        txtApellidos.Text,
                        puesto,
                        txtUsuario.Text,
                        txtContrasena.Text,
                        rol,
                        txtCorreo.Text,
                        chkActivo.Checked);

                    int idActual = _idSeleccionado;
                    CargarUsuarios();
                    if (idActual > 0)
                        TemaVisual.SeleccionarFilaPorId(dgvUsuarios, "IdUsuario", idActual);

                    MessageBox.Show(
                        esNuevo ? "Usuario y rol registrados correctamente." : "Datos del usuario actualizados correctamente.",
                        "Seguridad",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    UiHelpers.CerrarModalConExito(btnGuardar);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar usuario: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }
    }
}
