using System;
using System.Data;
using System.Windows.Forms;
using SistemaServicioTecnico.BLL;

namespace SistemaServicioTecnico.Vistas.Catalogos
{
    public partial class FrmCategoriaServicio : Form
    {
        private readonly CatalogosBaseBLL _bll = new CatalogosBaseBLL();
        private DataTable _dtDatos;
        private int _idSeleccionado = 0;

        public FrmCategoriaServicio()
        {
            InitializeComponent();
            SistemaServicioTecnico.Vistas.Estilos.TemaVisual.Aplicar(this);
            pnlFormulario.Visible = false;
            var btnNuevo = Estilos.TemaVisual.BotonAccion("+ Nueva Categoría");
            var btnEditar = Estilos.TemaVisual.BotonAccion("Editar Seleccionada", false);
            btnNuevo.Click += (s, e) => { Limpiar(); Estilos.TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Nueva Categoría"); };
            btnEditar.Click += (s, e) => { if (_idSeleccionado > 0) Estilos.TemaVisual.AbrirPanelEnModal(this, pnlFormulario, "Editar Categoría"); };
            Estilos.TemaVisual.CrearBarraAcciones(this, pnlListado, btnNuevo, btnEditar);
        }

        private void FrmCategoriaServicio_Load(object sender, EventArgs e)
        {
            try
            {
                CargarDatos();
                Limpiar();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar categorías: " + ex.Message, "Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarDatos()
        {
            _dtDatos = _bll.ObtenerCategoriasServicio();
            dgvDatos.DataSource = _dtDatos;
            if (dgvDatos.Columns["IdCategoriaServicio"] != null)
            {
                dgvDatos.Columns["IdCategoriaServicio"].HeaderText = "ID";
                dgvDatos.Columns["IdCategoriaServicio"].FillWeight = 25;
            }
        }

        private void dgvDatos_SelectionChanged(object sender, EventArgs e)
        {
            DataRowView rowView = dgvDatos.CurrentRow != null ? dgvDatos.CurrentRow.DataBoundItem as DataRowView : null;
            if (rowView != null)
            {
                DataRow fila = rowView.Row;
                _idSeleccionado = Convert.ToInt32(fila["IdCategoriaServicio"]);
                txtNombre.Text = fila["Nombre"].ToString();
                chkActivo.Checked = Convert.ToBoolean(fila["Activo"]);
            }
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            if (_dtDatos == null) return;
            string filtro = txtBuscar.Text.Trim().Replace("'", "''");
            _dtDatos.DefaultView.RowFilter = string.IsNullOrEmpty(filtro)
                ? ""
                : string.Format("Nombre LIKE '%{0}%'", filtro);
        }

        private void Limpiar()
        {
            _idSeleccionado = 0;
            txtNombre.Clear();
            chkActivo.Checked = true;
            txtNombre.Focus();
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            Limpiar();
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                bool esNuevo = (_idSeleccionado == 0);
                _bll.GuardarCategoriaServicio(_idSeleccionado, txtNombre.Text, chkActivo.Checked);
                CargarDatos();
                if (esNuevo) Limpiar();
                MessageBox.Show(
                    esNuevo ? "Categoría registrada correctamente." : "Categoría actualizada correctamente.",
                    "Catálogo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar: " + ex.Message, "Validación / Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
