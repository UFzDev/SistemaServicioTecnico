using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Catalogos
{
    public partial class FrmTipoEquipo : Form
    {
        private readonly CatalogosBaseBLL _bll = new CatalogosBaseBLL();
        private readonly bool _soloLectura;
        private DataTable _dtDatos;
        private int _idSeleccionado = 0;
        private Button _btnNuevo;
        private Button _btnEditar;

        public FrmTipoEquipo()
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            _soloLectura = !AutorizacionBLL.TieneAlgunRol(AutorizacionBLL.RolAdministrador, AutorizacionBLL.RolSupervisor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvDatos);
            UiHelpers.AplicarMaxLengths(
                Tuple.Create(txtNombre, 80),
                Tuple.Create(txtDescripcion, 250),
                Tuple.Create(txtBuscar, 100));

            pnlFormulario.Visible = false;
            _btnNuevo = TemaVisual.BotonAccion("+ Nuevo Tipo");
            _btnEditar = TemaVisual.BotonAccion("Editar Seleccionado", false);

            if (_soloLectura)
            {
                _btnNuevo.Enabled = false;
                _btnEditar.Enabled = false;
                btnGuardar.Enabled = false;
                btnLimpiar.Enabled = false;
                txtNombre.ReadOnly = true;
                txtDescripcion.ReadOnly = true;
                chkActivo.Enabled = false;
            }

            _btnNuevo.Click += (s, e) =>
            {
                if (_soloLectura) return;
                Limpiar();
                btnLimpiar.Visible = true;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Nuevo Tipo de Equipo", btnGuardar) != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            _btnEditar.Click += (s, e) =>
            {
                if (_soloLectura || _idSeleccionado <= 0) return;
                SincronizarDesdeFilaActual();
                btnLimpiar.Visible = false;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Editar Tipo de Equipo", btnGuardar) != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            TemaVisual.CrearBarraAcciones(this, pnlListado, _btnNuevo, _btnEditar);
        }

        private void FrmTipoEquipo_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(this, AutorizacionBLL.RolesTodos))
                return;

            try
            {
                CargarDatos();
                if (_dtDatos == null || _dtDatos.Rows.Count == 0)
                    Limpiar();
                else
                    SincronizarDesdeFilaActual();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar tipos de equipo: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarDatos()
        {
            _dtDatos = _bll.ObtenerTiposEquipo();
            dgvDatos.DataSource = _dtDatos;
            if (dgvDatos.Columns["IdTipoEquipo"] != null)
            {
                dgvDatos.Columns["IdTipoEquipo"].HeaderText = "ID";
                dgvDatos.Columns["IdTipoEquipo"].FillWeight = 25;
            }
            txtBuscar_TextChanged(null, EventArgs.Empty);
        }

        private void dgvDatos_SelectionChanged(object sender, EventArgs e)
        {
            SincronizarDesdeFilaActual();
        }

        private void SincronizarDesdeFilaActual()
        {
            DataRowView rowView = dgvDatos.CurrentRow != null ? dgvDatos.CurrentRow.DataBoundItem as DataRowView : null;
            if (rowView != null)
            {
                DataRow fila = rowView.Row;
                _idSeleccionado = Convert.ToInt32(fila["IdTipoEquipo"]);
                txtNombre.Text = fila["Nombre"].ToString();
                txtDescripcion.Text = fila["Descripcion"].ToString();
                chkActivo.Checked = Convert.ToBoolean(fila["Activo"]);
                _btnEditar.Enabled = !_soloLectura;
            }
            else
            {
                _idSeleccionado = 0;
                _btnEditar.Enabled = false;
            }
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            if (_dtDatos == null) return;
            string filtro = UiHelpers.EscaparLikeRowFilter(txtBuscar.Text.Trim());
            _dtDatos.DefaultView.RowFilter = string.IsNullOrEmpty(filtro)
                ? ""
                : string.Format("Nombre LIKE '%{0}%' OR Descripcion LIKE '%{0}%'", filtro);
        }

        private void Limpiar()
        {
            _idSeleccionado = 0;
            txtNombre.Clear();
            txtDescripcion.Clear();
            chkActivo.Checked = true;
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
                if (_soloLectura) return;
                try
                {
                    bool esNuevo = (_idSeleccionado == 0);
                    var tipo = new TipoEquipo
                    {
                        IdTipoEquipo = _idSeleccionado,
                        Nombre = txtNombre.Text,
                        Descripcion = txtDescripcion.Text,
                        Activo = chkActivo.Checked
                    };

                    int idGuardado = _bll.GuardarTipoEquipo(tipo);
                    CargarDatos();
                    TemaVisual.SeleccionarFilaPorId(dgvDatos, "IdTipoEquipo", idGuardado);

                    MessageBox.Show(
                        esNuevo ? "Tipo de equipo registrado correctamente." : "Tipo de equipo actualizado correctamente.",
                        "Catálogo",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    UiHelpers.CerrarModalConExito(btnGuardar);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar: " + ex.Message, "Validación / Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            });
        }
    }
}
