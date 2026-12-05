using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;
using SistemaServicioTecnico.Entidades;
using SistemaServicioTecnico.Vistas.Estilos;

namespace SistemaServicioTecnico.Vistas.Procesos
{
    public partial class FrmCompras : Form
    {
        private readonly CompraBLL _compraBLL = new CompraBLL();
        private readonly RefaccionBLL _refaccionBLL = new RefaccionBLL();
        private readonly bool _esAuditor;
        private DataTable _dtProveedores;
        private DataTable _dtCompras;
        private int _idProveedorSeleccionado = 0;
        private Button _btnNuevoProv;
        private Button _btnEditarProv;
        private Button _btnNuevaCompra;

        public FrmCompras() : this(AutorizacionBLL.ValidarSesionActiva().IdUsuario)
        {
        }

        public FrmCompras(int idUsuarioActual)
        {
            AutorizacionBLL.ValidarRol(
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolAuditor);

            _esAuditor = AutorizacionBLL.EsRol(AutorizacionBLL.RolAuditor);

            InitializeComponent();
            TemaVisual.Aplicar(this);
            UiHelpers.ConfigurarGridSoloLectura(dgvProveedores);
            UiHelpers.ConfigurarGridSoloLectura(dgvCompras);
            UiHelpers.AplicarMaxLengths(
                Tuple.Create(txtNombreProv, 180),
                Tuple.Create(txtRFCProv, 13),
                Tuple.Create(txtContactoProv, 120),
                Tuple.Create(txtTelProv, 25),
                Tuple.Create(txtCorreoProv, 254),
                Tuple.Create(txtDireccionProv, 300),
                Tuple.Create(txtCantidadCompra, 6),
                Tuple.Create(txtCostoUnitario, 18),
                Tuple.Create(txtObservacionesCompra, 500));

            pnlProveedor.Visible = false;
            pnlCompra.Visible = false;

            _btnNuevaCompra = TemaVisual.BotonAccion("+ Registrar Compra");
            _btnNuevoProv = TemaVisual.BotonAccion("+ Nuevo Proveedor", false);
            _btnEditarProv = TemaVisual.BotonAccion("Editar Proveedor", false);

            if (_esAuditor)
            {
                _btnNuevaCompra.Enabled = false;
                _btnNuevoProv.Enabled = false;
                _btnEditarProv.Enabled = false;
                btnGuardarProveedor.Enabled = false;
                btnRegistrarCompra.Enabled = false;
            }

            _btnNuevoProv.Click += (s, e) =>
            {
                if (_esAuditor) return;
                PrepararNuevoProveedor();
                if (TemaVisual.AbrirPanelEnModal(this, pnlProveedor, "Nuevo Proveedor", btnGuardarProveedor) != DialogResult.OK)
                {
                    SincronizarProveedorDesdeFilaActual();
                }
            };

            _btnEditarProv.Click += (s, e) =>
            {
                if (_esAuditor || _idProveedorSeleccionado <= 0) return;
                SincronizarProveedorDesdeFilaActual();
                if (TemaVisual.AbrirPanelEnModal(this, pnlProveedor, "Editar Proveedor", btnGuardarProveedor) != DialogResult.OK)
                {
                    SincronizarProveedorDesdeFilaActual();
                }
            };

            _btnNuevaCompra.Click += (s, e) =>
            {
                if (_esAuditor) return;
                CargarProveedores();
                CargarRefaccionesCombo();
                PrepararNuevaCompra();
                TemaVisual.AbrirPanelEnModal(this, pnlCompra, "Registrar Compra a Proveedor", btnRegistrarCompra);
            };

            TemaVisual.CrearBarraAcciones(this, pnlTablas, _btnNuevaCompra, _btnNuevoProv, _btnEditarProv);
        }

        private void FrmCompras_Load(object sender, EventArgs e)
        {
            if (!UiHelpers.ValidarAccesoFormulario(
                this,
                AutorizacionBLL.RolAdministrador,
                AutorizacionBLL.RolSupervisor,
                AutorizacionBLL.RolAuditor))
            {
                return;
            }

            try
            {
                CargarProveedores();
                CargarRefaccionesCombo();
                CargarCompras();
                PrepararNuevaCompra();
                SincronizarProveedorDesdeFilaActual();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar compras y proveedores: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarProveedores()
        {
            _dtProveedores = _compraBLL.ObtenerTodosProveedores();
            dgvProveedores.DataSource = _dtProveedores;
            if (dgvProveedores.Columns["IdProveedor"] != null)
                dgvProveedores.Columns["IdProveedor"].Visible = false;
            if (dgvProveedores.Columns["Direccion"] != null)
                dgvProveedores.Columns["Direccion"].Visible = false;

            DataTable dtActivos = _compraBLL.ObtenerProveedores();
            cboProveedorCompra.DataSource = dtActivos;
            cboProveedorCompra.DisplayMember = "Empresa";
            cboProveedorCompra.ValueMember = "IdProveedor";
        }

        private void CargarRefaccionesCombo()
        {
            DataTable dtRef = _refaccionBLL.ObtenerRefacciones();
            DataView dvActivas = new DataView(dtRef);
            dvActivas.RowFilter = "Activo = true";

            cboRefaccionCompra.DataSource = dvActivas;
            cboRefaccionCompra.DisplayMember = "Nombre";
            cboRefaccionCompra.ValueMember = "IdRefaccion";
        }

        private void CargarCompras()
        {
            _dtCompras = _compraBLL.ObtenerCompras();
            dgvCompras.DataSource = _dtCompras;
            if (dgvCompras.Columns["IdCompra"] != null)
                dgvCompras.Columns["IdCompra"].Visible = false;
            if (dgvCompras.Columns["Total"] != null)
                dgvCompras.Columns["Total"].DefaultCellStyle.Format = "C2";
            UiHelpers.FormatearColumnasFecha(dgvCompras, "dd/MM/yyyy HH:mm", "Fecha");
        }

        private void dgvProveedores_SelectionChanged(object sender, EventArgs e)
        {
            SincronizarProveedorDesdeFilaActual();
        }

        private void SincronizarProveedorDesdeFilaActual()
        {
            DataRowView rowView = dgvProveedores.CurrentRow != null ? dgvProveedores.CurrentRow.DataBoundItem as DataRowView : null;
            if (rowView != null)
            {
                DataRow fila = rowView.Row;
                _idProveedorSeleccionado = Convert.ToInt32(fila["IdProveedor"]);
                txtNombreProv.Text = fila["Empresa"].ToString();
                txtRFCProv.Text = fila["RFC"].ToString();
                txtContactoProv.Text = fila["Contacto"].ToString();
                txtTelProv.Text = fila["Telefono"].ToString();
                txtCorreoProv.Text = fila["Correo"].ToString();
                txtDireccionProv.Text = fila["Direccion"].ToString();
                chkActivoProv.Checked = Convert.ToBoolean(fila["Activo"]);
                _btnEditarProv.Enabled = !_esAuditor;
            }
            else
            {
                _idProveedorSeleccionado = 0;
                _btnEditarProv.Enabled = false;
            }
        }

        private void PrepararNuevoProveedor()
        {
            _idProveedorSeleccionado = 0;
            txtNombreProv.Clear();
            txtRFCProv.Clear();
            txtContactoProv.Clear();
            txtTelProv.Clear();
            txtCorreoProv.Clear();
            txtDireccionProv.Clear();
            chkActivoProv.Checked = true;
            txtNombreProv.Focus();
        }

        private void PrepararNuevaCompra()
        {
            txtFolioCompra.Text = "(Se generará al registrar)";
            txtCantidadCompra.Text = "1";
            txtCostoUnitario.Text = "0.00";
            txtObservacionesCompra.Clear();
        }

        private void btnGuardarProveedor_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnGuardarProveedor, () =>
            {
                if (_esAuditor) return;
                if (string.IsNullOrWhiteSpace(txtNombreProv.Text))
                {
                    MessageBox.Show("El nombre de la empresa proveedora es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtNombreProv.Focus();
                    return;
                }

                try
                {
                    bool esNuevo = (_idProveedorSeleccionado == 0);
                    var proveedor = new Proveedor
                    {
                        IdProveedor = _idProveedorSeleccionado,
                        Nombre = txtNombreProv.Text,
                        RFC = txtRFCProv.Text,
                        Contacto = txtContactoProv.Text,
                        Telefono = txtTelProv.Text,
                        Correo = txtCorreoProv.Text,
                        Direccion = txtDireccionProv.Text,
                        Activo = chkActivoProv.Checked
                    };

                    int idGuardado = _compraBLL.GuardarProveedor(proveedor);
                    CargarProveedores();
                    TemaVisual.SeleccionarFilaPorId(dgvProveedores, "IdProveedor", idGuardado);

                    MessageBox.Show(
                        esNuevo ? "Proveedor registrado exitosamente." : "Proveedor actualizado exitosamente.",
                        "Proveedores",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    UiHelpers.CerrarModalConExito(btnGuardarProveedor);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar proveedor: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }

        private void btnRegistrarCompra_Click(object sender, EventArgs e)
        {
            UiHelpers.EjecutarSinReentrada(btnRegistrarCompra, () =>
            {
                if (_esAuditor) return;
                if (cboProveedorCompra.SelectedValue == null || cboProveedorCompra.SelectedValue is DataRowView ||
                    cboRefaccionCompra.SelectedValue == null || cboRefaccionCompra.SelectedValue is DataRowView)
                {
                    MessageBox.Show("Debe seleccionar proveedor y refacción.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int cant;
                if (!UiHelpers.IntentarParsearEntero(txtCantidadCompra.Text, out cant) || cant <= 0)
                {
                    MessageBox.Show("La cantidad comprada debe ser un entero mayor a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCantidadCompra.Focus();
                    return;
                }

                decimal costo;
                if (!UiHelpers.IntentarParsearDecimal(txtCostoUnitario.Text, out costo) || costo <= 0m)
                {
                    MessageBox.Show("El costo unitario debe ser un número válido mayor a cero (use punto decimal).", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCostoUnitario.Focus();
                    return;
                }

                try
                {
                    int idProveedor = Convert.ToInt32(cboProveedorCompra.SelectedValue);
                    int idRefaccion = Convert.ToInt32(cboRefaccionCompra.SelectedValue);

                    string folioGenerado;
                    _compraBLL.RegistrarCompra(
                        idProveedor,
                        idRefaccion,
                        cant,
                        costo,
                        out folioGenerado,
                        txtObservacionesCompra.Text);

                    txtFolioCompra.Text = folioGenerado;
                    CargarCompras();
                    CargarRefaccionesCombo();

                    decimal total = cant * costo;
                    MessageBox.Show(
                        string.Format("Orden de compra [{0}] registrada por {1:C2} (stock actualizado).", folioGenerado, total),
                        "Compra Registrada",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    PrepararNuevaCompra();
                    UiHelpers.CerrarModalConExito(btnRegistrarCompra);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al registrar compra: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            });
        }
    }
}
