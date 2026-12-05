using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Catalogos
{
    public partial class FrmServicios : Form
    {
        private readonly ServicioBLL _servicioBLL = new ServicioBLL();
        private readonly bool _soloLectura;
        private DataTable _dtServicios;
        private int _idServicioSeleccionado = 0;
        private Button _btnNuevo;
        private Button _btnEditar;

        public FrmServicios() : this(AutorizacionBLL.ValidarSesionActiva().Rol)
        {
        }

        public FrmServicios(string rolActual)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            _soloLectura = !AutorizacionBLL.TieneAlgunRol(AutorizacionBLL.RolAdministrador, AutorizacionBLL.RolSupervisor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvServicios);
            UiHelpers.AplicarMaxLengths(
                Tuple.Create(txtNombreServicio, 160),
                Tuple.Create(txtDescripcion, 400),
                Tuple.Create(txtPrecioBase, 18),
                Tuple.Create(txtBuscarServicio, 100));

            if (_soloLectura)
            {
                btnGuardarServicio.Enabled = false;
                btnLimpiarServicio.Enabled = false;
                txtNombreServicio.ReadOnly = true;
                txtDescripcion.ReadOnly = true;
                txtPrecioBase.ReadOnly = true;
                cboCategoria.Enabled = false;
                chkServicioActivo.Enabled = false;
                lblEstadoEdicion.Text = "(Modo: Solo consulta)";
            }

            pnlFormularioServicio.Visible = false;
            _btnNuevo = TemaVisual.BotonAccion("+ Nuevo Servicio");
            _btnEditar = TemaVisual.BotonAccion("Editar Seleccionado", false);
            _btnNuevo.Enabled = !_soloLectura;
            _btnEditar.Enabled = !_soloLectura;

            _btnNuevo.Click += (s, e) =>
            {
                if (_soloLectura) return;
                LimpiarFormulario();
                btnLimpiarServicio.Visible = true;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormularioServicio, "Nuevo Servicio", btnGuardarServicio) != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            _btnEditar.Click += (s, e) =>
            {
                if (_soloLectura || _idServicioSeleccionado <= 0) return;
                SincronizarDesdeFilaActual();
                btnLimpiarServicio.Visible = false;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormularioServicio, "Editar Servicio", btnGuardarServicio) != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            TemaVisual.CrearBarraAcciones(this, pnlListadoServicios, _btnNuevo, _btnEditar);
        }

        private void FrmServicios_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(this, AutorizacionBLL.RolesTodos))
                return;

            try
            {
                CargarCategorias();
                CargarServicios();
                if (_dtServicios == null || _dtServicios.Rows.Count == 0)
                    LimpiarFormulario();
                else
                    SincronizarDesdeFilaActual();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar servicios: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarCategorias()
        {
            DataTable dtCats = _servicioBLL.ObtenerCategorias();
            cboCategoria.DataSource = dtCats;
            cboCategoria.DisplayMember = "Nombre";
            cboCategoria.ValueMember = "IdCategoriaServicio";

            DataTable dtFiltro = dtCats.Copy();
            DataRow filaTodas = dtFiltro.NewRow();
            filaTodas["IdCategoriaServicio"] = 0;
            filaTodas["Nombre"] = "Todas las Categorías";
            dtFiltro.Rows.InsertAt(filaTodas, 0);

            cboFiltroCategoria.DataSource = dtFiltro;
            cboFiltroCategoria.DisplayMember = "Nombre";
            cboFiltroCategoria.ValueMember = "IdCategoriaServicio";
            cboFiltroCategoria.SelectedIndex = 0;
        }

        private void CargarServicios()
        {
            _dtServicios = _servicioBLL.ObtenerServicios();
            dgvServicios.DataSource = _dtServicios;

            if (dgvServicios.Columns["IdCategoriaServicio"] != null)
                dgvServicios.Columns["IdCategoriaServicio"].Visible = false;
            if (dgvServicios.Columns["IdServicio"] != null)
            {
                dgvServicios.Columns["IdServicio"].HeaderText = "ID";
                dgvServicios.Columns["IdServicio"].FillWeight = 30;
            }
            if (dgvServicios.Columns["Categoria"] != null)
            {
                dgvServicios.Columns["Categoria"].HeaderText = "Categoría";
                dgvServicios.Columns["Categoria"].FillWeight = 90;
            }
            if (dgvServicios.Columns["Nombre"] != null)
            {
                dgvServicios.Columns["Nombre"].HeaderText = "Servicio";
                dgvServicios.Columns["Nombre"].FillWeight = 115;
            }
            if (dgvServicios.Columns["Descripcion"] != null)
            {
                dgvServicios.Columns["Descripcion"].HeaderText = "Descripción";
                dgvServicios.Columns["Descripcion"].FillWeight = 130;
            }
            if (dgvServicios.Columns["PrecioBase"] != null)
            {
                dgvServicios.Columns["PrecioBase"].HeaderText = "Precio Base";
                dgvServicios.Columns["PrecioBase"].DefaultCellStyle.Format = "C2";
                dgvServicios.Columns["PrecioBase"].FillWeight = 55;
            }
            if (dgvServicios.Columns["Activo"] != null)
                dgvServicios.Columns["Activo"].FillWeight = 35;

            FiltroServicios_Changed(null, EventArgs.Empty);
        }

        private void dgvServicios_SelectionChanged(object sender, EventArgs e)
        {
            SincronizarDesdeFilaActual();
        }

        private void SincronizarDesdeFilaActual()
        {
            DataRowView rowView = dgvServicios.CurrentRow != null ? dgvServicios.CurrentRow.DataBoundItem as DataRowView : null;
            if (rowView != null)
            {
                DataRow fila = rowView.Row;
                _idServicioSeleccionado = Convert.ToInt32(fila["IdServicio"]);

                if (fila["IdCategoriaServicio"] != DBNull.Value)
                {
                    cboCategoria.SelectedValue = Convert.ToInt32(fila["IdCategoriaServicio"]);
                }

                txtNombreServicio.Text = fila["Nombre"].ToString();
                txtDescripcion.Text = fila["Descripcion"].ToString();
                txtPrecioBase.Text = UiHelpers.FormatearDecimalInvariante(Convert.ToDecimal(fila["PrecioBase"]));
                chkServicioActivo.Checked = Convert.ToBoolean(fila["Activo"]);

                lblEstadoEdicion.Text = string.Format("(Editando Servicio ID #{0})", _idServicioSeleccionado);
                _btnEditar.Enabled = !_soloLectura;
            }
            else
            {
                _idServicioSeleccionado = 0;
                _btnEditar.Enabled = false;
            }
        }

        private void FiltroServicios_Changed(object sender, EventArgs e)
        {
            if (_dtServicios == null) return;

            string texto = UiHelpers.EscaparLikeRowFilter(txtBuscarServicio.Text.Trim());
            string categoria = cboFiltroCategoria.Text;

            string filtro = "";
            if (!string.IsNullOrEmpty(texto))
            {
                filtro = string.Format("(Nombre LIKE '%{0}%' OR Descripcion LIKE '%{0}%')", texto);
            }

            if (!string.IsNullOrEmpty(categoria) && categoria != "Todas las Categorías")
            {
                if (!string.IsNullOrEmpty(filtro)) filtro += " AND ";
                filtro += string.Format("Categoria = '{0}'", UiHelpers.EscaparIgualRowFilter(categoria));
            }

            _dtServicios.DefaultView.RowFilter = filtro;
        }

        private void LimpiarFormulario()
        {
            _idServicioSeleccionado = 0;
            if (cboCategoria.Items.Count > 0) cboCategoria.SelectedIndex = 0;
            txtNombreServicio.Clear();
            txtDescripcion.Clear();
            txtPrecioBase.Text = "0.00";
            chkServicioActivo.Checked = true;
            lblEstadoEdicion.Text = "(Modo: Nuevo Servicio)";
            txtNombreServicio.Focus();
        }

        private void btnLimpiarServicio_Click(object sender, EventArgs e)
        {
            LimpiarFormulario();
        }

        private void btnGuardarServicio_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnGuardarServicio, () =>
            {
                if (_soloLectura) return;
                if (string.IsNullOrWhiteSpace(txtNombreServicio.Text))
                {
                    MessageBox.Show("El nombre del servicio es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNombreServicio.Focus();
                    return;
                }

                if (cboCategoria.SelectedValue == null || cboCategoria.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione una categoría.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                decimal precio;
                if (!UiHelpers.IntentarParsearDecimal(txtPrecioBase.Text, out precio) || precio < 0m)
                {
                    MessageBox.Show("Ingrese un precio base numérico válido mayor o igual a cero (use punto decimal).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPrecioBase.Focus();
                    return;
                }

                try
                {
                    bool esNuevo = (_idServicioSeleccionado == 0);
                    int idCat = Convert.ToInt32(cboCategoria.SelectedValue);

                    var servicio = new Servicio
                    {
                        IdServicio = _idServicioSeleccionado,
                        IdCategoriaServicio = idCat,
                        Nombre = txtNombreServicio.Text,
                        Descripcion = txtDescripcion.Text,
                        PrecioBase = precio,
                        Activo = chkServicioActivo.Checked
                    };

                    int idGuardado = _servicioBLL.GuardarServicio(servicio);

                    CargarServicios();
                    TemaVisual.SeleccionarFilaPorId(dgvServicios, "IdServicio", idGuardado);

                    MessageBox.Show(
                        esNuevo ? "Servicio agregado al catálogo correctamente." : "Datos del servicio actualizados correctamente.",
                        esNuevo ? "Servicio Registrado" : "Servicio Actualizado",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    UiHelpers.CerrarModalConExito(btnGuardarServicio);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar servicio: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }
    }
}
