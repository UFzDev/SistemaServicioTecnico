using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Catalogos
{
    public partial class FrmRefacciones : Form
    {
        private readonly RefaccionBLL _refaccionBLL = new RefaccionBLL();
        private readonly bool _soloLectura;
        private DataTable _dtRefacciones;
        private int _idSeleccionado = 0;
        private Button _btnNuevo;
        private Button _btnEditar;
        private Button _btnAjustarStock;

        public FrmRefacciones() : this(
            AutorizacionBLL.ValidarSesionActiva().IdUsuario,
            AutorizacionBLL.ValidarSesionActiva().Rol)
        {
        }

        public FrmRefacciones(int idUsuarioActual) : this(
            idUsuarioActual,
            AutorizacionBLL.ValidarSesionActiva().Rol)
        {
        }

        public FrmRefacciones(int idUsuarioActual, string rolActual)
        {
            AutorizacionBLL.ValidarRol(AutorizacionBLL.RolesTodos);
            _soloLectura = !AutorizacionBLL.TieneAlgunRol(AutorizacionBLL.RolAdministrador, AutorizacionBLL.RolSupervisor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvRefacciones);
            UiHelpers.AplicarMaxLengths(
                Tuple.Create(txtSKU, 60),
                Tuple.Create(txtNombre, 160),
                Tuple.Create(txtDescripcion, 500),
                Tuple.Create(txtCosto, 18),
                Tuple.Create(txtPrecioVenta, 18),
                Tuple.Create(txtExistencia, 7),
                Tuple.Create(txtStockMinimo, 7),
                Tuple.Create(txtBuscar, 100));

            if (_soloLectura)
            {
                btnGuardar.Enabled = false;
                btnLimpiar.Enabled = false;
                cboCategoria.Enabled = false;
                chkActivo.Enabled = false;
                txtSKU.ReadOnly = true;
                txtNombre.ReadOnly = true;
                txtCosto.ReadOnly = true;
                txtPrecioVenta.ReadOnly = true;
                txtExistencia.ReadOnly = true;
                txtStockMinimo.ReadOnly = true;
                txtDescripcion.ReadOnly = true;
            }

            pnlFormulario.Visible = false;
            _btnNuevo = TemaVisual.BotonAccion("+ Nueva Refacción");
            _btnEditar = TemaVisual.BotonAccion("Editar Seleccionada", false);
            _btnAjustarStock = TemaVisual.BotonAccion("Ajustar Stock", false);

            _btnNuevo.Enabled = !_soloLectura;
            _btnEditar.Enabled = !_soloLectura;
            _btnAjustarStock.Enabled = !_soloLectura;

            _btnNuevo.Click += (s, e) =>
            {
                if (_soloLectura) return;
                Limpiar();
                txtExistencia.ReadOnly = false;
                btnLimpiar.Visible = true;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Nueva Refacción", btnGuardar) != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            _btnEditar.Click += (s, e) =>
            {
                if (_soloLectura || _idSeleccionado <= 0) return;
                SincronizarDesdeFilaActual();
                txtExistencia.ReadOnly = true;
                btnLimpiar.Visible = false;
                if (TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Editar Refacción", btnGuardar) != DialogResult.OK)
                {
                    SincronizarDesdeFilaActual();
                }
            };

            _btnAjustarStock.Click += BtnAjustarStock_Click;
            TemaVisual.CrearBarraAcciones(this, pnlListado, _btnNuevo, _btnEditar, _btnAjustarStock);
        }

        private void BtnAjustarStock_Click(object sender, EventArgs e)
        {
            if (_soloLectura || _idSeleccionado <= 0) return;

            using (var modal = new Form())
            {
                modal.Text = "Ajustar Stock · " + txtNombre.Text;
                modal.ClientSize = new System.Drawing.Size(400, 195);
                modal.StartPosition = FormStartPosition.CenterParent;
                modal.FormBorderStyle = FormBorderStyle.FixedDialog;
                modal.MaximizeBox = false;
                modal.MinimizeBox = false;

                var lblCant = new Label { Text = "Cantidad (+ entrada / - salida):", Location = new System.Drawing.Point(20, 18), AutoSize = true };
                var txtCant = new TextBox { Location = new System.Drawing.Point(20, 40), Size = new System.Drawing.Size(360, 25), MaxLength = 7 };
                var lblMotivo = new Label { Text = "Motivo obligatorio:", Location = new System.Drawing.Point(20, 76), AutoSize = true };
                var txtMotivo = new TextBox { Location = new System.Drawing.Point(20, 98), Size = new System.Drawing.Size(360, 25), MaxLength = 300 };
                var btnAplicar = new Button { Name = "btnAplicarStockRapido", Text = "Aplicar Ajuste", Location = new System.Drawing.Point(130, 142), Size = new System.Drawing.Size(140, 34) };
                var btnCancelar = new Button { Name = "btnCancelarStockRapido", Text = "Cancelar", Location = new System.Drawing.Point(280, 142), Size = new System.Drawing.Size(100, 34) };

                btnAplicar.Click += (s, ev) =>
                {
                    UiHelpers.EjecutarSinReentrada(btnAplicar, () =>
                    {
                        int cant;
                        if (!UiHelpers.IntentarParsearEntero(txtCant.Text, out cant) || cant == 0 || string.IsNullOrWhiteSpace(txtMotivo.Text))
                        {
                            MessageBox.Show("Ingrese una cantidad entera distinta de cero y un motivo obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        try
                        {
                            new OperacionesTallerBLL().AjustarInventario(_idSeleccionado, cant, txtMotivo.Text);
                            int idActual = _idSeleccionado;
                            CargarRefacciones();
                            TemaVisual.SeleccionarFilaPorId(dgvRefacciones, "IdRefaccion", idActual);
                            modal.DialogResult = DialogResult.OK;
                            modal.Close();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Error al ajustar stock: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    });
                };

                btnCancelar.Click += (s, ev) => { modal.DialogResult = DialogResult.Cancel; modal.Close(); };

                modal.Controls.AddRange(new Control[] { lblCant, txtCant, lblMotivo, txtMotivo, btnAplicar, btnCancelar });
                modal.AcceptButton = btnAplicar;
                modal.CancelButton = btnCancelar;
                TemaVisual.Aplicar(modal);
                modal.ShowDialog(this);
            }
        }

        private void FrmRefacciones_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(this, AutorizacionBLL.RolesTodos))
                return;

            try
            {
                CargarCategorias();
                CargarRefacciones();
                if (_dtRefacciones == null || _dtRefacciones.Rows.Count == 0)
                    Limpiar();
                else
                    SincronizarDesdeFilaActual();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar refacciones: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarCategorias()
        {
            DataTable dtCats = _refaccionBLL.ObtenerCategorias();
            cboCategoria.DataSource = dtCats;
            cboCategoria.DisplayMember = "Nombre";
            cboCategoria.ValueMember = "IdCategoriaRefaccion";

            DataTable dtFiltro = dtCats.Copy();
            DataRow filaTodas = dtFiltro.NewRow();
            filaTodas["IdCategoriaRefaccion"] = 0;
            filaTodas["Nombre"] = "Todas las Categorías";
            dtFiltro.Rows.InsertAt(filaTodas, 0);

            cboFiltroCategoria.DataSource = dtFiltro;
            cboFiltroCategoria.DisplayMember = "Nombre";
            cboFiltroCategoria.ValueMember = "IdCategoriaRefaccion";
            cboFiltroCategoria.SelectedIndex = 0;
        }

        private void CargarRefacciones()
        {
            _dtRefacciones = _refaccionBLL.ObtenerRefacciones();
            dgvRefacciones.DataSource = _dtRefacciones;

            if (dgvRefacciones.Columns["IdRefaccion"] != null) dgvRefacciones.Columns["IdRefaccion"].Visible = false;
            if (dgvRefacciones.Columns["IdCategoriaRefaccion"] != null) dgvRefacciones.Columns["IdCategoriaRefaccion"].Visible = false;
            if (dgvRefacciones.Columns["Descripcion"] != null) dgvRefacciones.Columns["Descripcion"].Visible = false;
            if (dgvRefacciones.Columns["Costo"] != null) dgvRefacciones.Columns["Costo"].DefaultCellStyle.Format = "C2";
            if (dgvRefacciones.Columns["PrecioVenta"] != null)
            {
                dgvRefacciones.Columns["PrecioVenta"].HeaderText = "Precio Venta";
                dgvRefacciones.Columns["PrecioVenta"].DefaultCellStyle.Format = "C2";
            }
            if (dgvRefacciones.Columns["StockMinimo"] != null) dgvRefacciones.Columns["StockMinimo"].HeaderText = "Mínimo";

            Filtro_Changed(null, EventArgs.Empty);
        }

        private void dgvRefacciones_SelectionChanged(object sender, EventArgs e)
        {
            SincronizarDesdeFilaActual();
        }

        private void SincronizarDesdeFilaActual()
        {
            DataRowView rowView = dgvRefacciones.CurrentRow != null ? dgvRefacciones.CurrentRow.DataBoundItem as DataRowView : null;
            if (rowView != null)
            {
                DataRow fila = rowView.Row;
                _idSeleccionado = Convert.ToInt32(fila["IdRefaccion"]);
                txtSKU.Text = fila["SKU"].ToString();
                if (fila["IdCategoriaRefaccion"] != DBNull.Value)
                {
                    cboCategoria.SelectedValue = Convert.ToInt32(fila["IdCategoriaRefaccion"]);
                }
                txtNombre.Text = fila["Nombre"].ToString();
                txtCosto.Text = UiHelpers.FormatearDecimalInvariante(Convert.ToDecimal(fila["Costo"]));
                txtPrecioVenta.Text = UiHelpers.FormatearDecimalInvariante(Convert.ToDecimal(fila["PrecioVenta"]));
                txtExistencia.Text = fila["Existencia"].ToString();
                txtStockMinimo.Text = fila["StockMinimo"].ToString();
                txtDescripcion.Text = fila["Descripcion"].ToString();
                chkActivo.Checked = Convert.ToBoolean(fila["Activo"]);

                _btnEditar.Enabled = !_soloLectura;
                _btnAjustarStock.Enabled = !_soloLectura;
            }
            else
            {
                _idSeleccionado = 0;
                _btnEditar.Enabled = false;
                _btnAjustarStock.Enabled = false;
            }
        }

        private void Filtro_Changed(object sender, EventArgs e)
        {
            if (_dtRefacciones == null) return;

            string texto = UiHelpers.EscaparLikeRowFilter(txtBuscar.Text.Trim());
            string cat = cboFiltroCategoria.Text;

            string filtro = "";
            if (!string.IsNullOrEmpty(texto))
                filtro = string.Format("(SKU LIKE '%{0}%' OR Nombre LIKE '%{0}%')", texto);

            if (!string.IsNullOrEmpty(cat) && cat != "Todas las Categorías")
            {
                if (!string.IsNullOrEmpty(filtro)) filtro += " AND ";
                filtro += string.Format("Categoria = '{0}'", UiHelpers.EscaparIgualRowFilter(cat));
            }

            _dtRefacciones.DefaultView.RowFilter = filtro;
        }

        private void Limpiar()
        {
            _idSeleccionado = 0;
            txtSKU.Clear();
            txtNombre.Clear();
            txtCosto.Text = "0.00";
            txtPrecioVenta.Text = "0.00";
            txtExistencia.Text = "0";
            txtStockMinimo.Text = "0";
            txtDescripcion.Clear();
            chkActivo.Checked = true;
            txtSKU.Focus();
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
                if (string.IsNullOrWhiteSpace(txtSKU.Text) || string.IsNullOrWhiteSpace(txtNombre.Text))
                {
                    MessageBox.Show("El SKU y el Nombre de la refacción son obligatorios.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (cboCategoria.SelectedValue == null || cboCategoria.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Seleccione una categoría.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                decimal costo, precio;
                if (!UiHelpers.IntentarParsearDecimal(txtCosto.Text, out costo) || costo < 0m)
                {
                    MessageBox.Show("Ingrese un costo de referencia numérico válido mayor o igual a cero (use punto decimal).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCosto.Focus();
                    return;
                }

                if (!UiHelpers.IntentarParsearDecimal(txtPrecioVenta.Text, out precio) || precio < 0m)
                {
                    MessageBox.Show("Ingrese un precio de venta numérico válido mayor o igual a cero (use punto decimal).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPrecioVenta.Focus();
                    return;
                }

                int minimo;
                if (!UiHelpers.IntentarParsearEntero(txtStockMinimo.Text, out minimo) || minimo < 0)
                {
                    MessageBox.Show("Ingrese un stock mínimo entero mayor o igual a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtStockMinimo.Focus();
                    return;
                }

                bool esNuevo = (_idSeleccionado == 0);
                int stockInicial = 0;
                if (esNuevo)
                {
                    if (!UiHelpers.IntentarParsearEntero(txtExistencia.Text, out stockInicial) || stockInicial < 0)
                    {
                        MessageBox.Show("Ingrese un stock inicial entero mayor o igual a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtExistencia.Focus();
                        return;
                    }
                }

                try
                {
                    int idCat = Convert.ToInt32(cboCategoria.SelectedValue);
                    var refaccion = new Refaccion
                    {
                        IdRefaccion = _idSeleccionado,
                        IdCategoriaRefaccion = idCat,
                        SKU = txtSKU.Text,
                        Nombre = txtNombre.Text,
                        Descripcion = txtDescripcion.Text,
                        CostoReferencia = costo,
                        PrecioVenta = precio,
                        StockMinimo = minimo,
                        Activo = chkActivo.Checked
                    };

                    int idGuardado = _refaccionBLL.GuardarRefaccion(refaccion, stockInicial);

                    CargarRefacciones();
                    TemaVisual.SeleccionarFilaPorId(dgvRefacciones, "IdRefaccion", idGuardado);

                    MessageBox.Show(
                        esNuevo ? "Refacción agregada al inventario exitosamente." : "Datos de la refacción actualizados correctamente.",
                        "Inventario",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    UiHelpers.CerrarModalConExito(btnGuardar);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar refacción: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }
    }
}
